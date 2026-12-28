# Unity 对话系统 UI

本文档描述 Unity 侧对话系统 UGUI 的整体设计。目标是用轻量的 MVP 和分层 UIService，让对话 UI 能接入整个游戏的 UI 体系，而不是只做一个单独的演示脚本。

## 目标和原则

- 对话业务状态由纯 C# 的 `DialogueRunner` 负责；
- UGUI 只负责显示和接收用户操作；
- `DialoguePresenter` 负责把 `DialogueRunner` 的状态转换为 View 的显示；
- `UIService` 负责整个 UI 层面的打开、关闭、层级和输入互斥；
- 不使用全局事件总线，不引入重型 UI 框架；
- 刷新以事件和 dirty flag 为主，不在 `Update` 中每帧重建界面。

## 整体分层

```text
UIRoot
├─ ScreenCanvas                  Canvas + CanvasScaler + GraphicRaycaster
│  ├─ HUDLayer                   血条、任务提示、常驻 HUD
│  ├─ WindowLayer                背包、设置、地图等窗口
│  ├─ DialogueLayer
│  │  └─ DialoguePanel           DialogueView 挂这里
│  ├─ OverlayLayer               加载、模态确认、Toast、调试
│  └─ InputBlocker               全屏透明遮罩（需要时）
└─ EventSystem
```

层级顺序就是显示顺序，后面的覆盖前面的：

```text
HUD < 普通窗口 < Dialogue < 模态弹窗/加载
```

对话放在 `WindowLayer` 之上、`OverlayLayer` 之下，设置或确认弹窗可以覆盖对话。

`DialogueView` 挂在 `DialoguePanel` 上，不要挂在 `Canvas` 根节点上。Canvas 根只负责渲染容器、缩放和射线检测；`DialoguePanel` 持有对话专属的文本、按钮和 `CanvasGroup`。

## 角色分工

```text
DialogueController   Unity 入口：加载 JSON、持有 DialogueRunner、切章
DialogueRunner       纯 C# 对话状态机：当前台词、状态、选项、推进
DialoguePresenter    对话 Presenter：将 Runner 状态转到 View，并处理用户操作
DialogueView         UGUI 的 DialoguePanel：控件、布局、用户输入事件
UIService            全局 UI 管理：显示/隐藏、层级、弹窗栈、输入阻挡
UIView               MonoBehaviour 基类：CanvasGroup、显示隐藏、生命周期
```

职责边界：

- `DialogueController` 不负责具体 UI 布局；
- `DialogueRunner` 不引用任何 `UnityEngine`、`Button`、`Text` 或 `Canvas`；
- `DialogueView` 不直接读取 `DialogueRunner`，也不负责加载章节；
- `DialoguePresenter` 不负责文件路径和 JSON 加载；
- `UIService` 不负责对话业务状态，只知道哪个 View 显示在哪一层。

## UIService 与 UIView

`UIService` 管理所有 UI 的打开、关闭和层级：

```csharp
public interface IUIService
{
    T Show<T>() where T : UIView;
    void Hide<T>() where T : UIView;
    void HideAll();
    bool IsShowing<T>() where T : UIView;

    void PushModal(UIView view);
    void PopModal();
}
```

`UIView` 只处理 UI 自身的显示和隐藏：

```csharp
public abstract class UIView : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;

    public virtual void Show() { ... }
    public virtual void Hide() { ... }
}
```

`UIService` 负责：

- 打开和关闭 View；
- 把 View 放到对应 Layer；
- 管理弹窗栈；
- 控制底层界面是否接受输入；
- 可选：统一播放打开/关闭动画。

`UIService` 不负责对话数据加载和具体业务状态。

## DialogueView

`DialogueView` 挂在 `DialoguePanel` 上，是一个被动的 MVP View。

建议的职责：

- 显示项目名、章节标题、说话人、台词文本；
- 显示/隐藏“下一句”“开始”“重新播放”等按钮；
- 展示选项按钮列表；
- 将按钮和键盘操作转换为事件，交给 Presenter；
- 维护 `CanvasGroup` 的可见性、可交互性和射线阻挡。

建议的接口示例：

```csharp
public interface IDialogueView
{
    event Action AdvanceClicked;
    event Action<int> OptionClicked;

    // 以下开始/重播/重载属于当前演示 UI 可选事件
    event Action StartClicked;
    event Action RestartClicked;
    event Action ReloadClicked;

    void ShowNotStarted();
    void ShowLine(string speakerName, string text, bool isEnd);
    void ShowChoices(
        string speakerName,
        string prompt,
        IReadOnlyList<Line> options);
    void ShowCompleted();
    void ShowUnavailable();
}
```

注意：

- 选项数据直接使用 `DialogueRunner` 的 `IReadOnlyList<Line>`；
- 选项节点的文本是 `option.Text.Value`；
- `option` 节点只出现在选项列表中，不应当再作为正文显示；
- View 不保存 `DialogueRunner` 引用，只暴露事件和方法。

## DialoguePresenter

`DialoguePresenter` 是对话 UI 和 `DialogueRunner` 的协调者，可以是纯 C# 类，也可以放在 Unity 的 `MonoBehaviour` 引导层。

生命周期：

```text
View 显示时：
    view 事件订阅
    runner.EnterChoice 订阅
    调用 Refresh() 刷新当前状态

View 隐藏时：
    取消 View 事件订阅
    取消 runner.EnterChoice 订阅
    清理选项显示
```

主要流程：

```text
玩家点击“下一句” / 按空格
    → View 发出 AdvanceClicked
    → Presenter 调用 runner.TryAdvance()
    → 如果 runner.State == WaitingForChoice
        → EnterChoice 事件携带 IReadOnlyList<Line>
        → Presenter 调用 view.ShowChoices(...)
    → 否则根据 State 调用 ShowLine / ShowCompleted

玩家点击选项 / 按数字键
    → View 发出 OptionClicked(index)
    → Presenter 调用 runner.TryChoose(index)
    → Presenter 根据新的 State 刷新 View
```

需要关注：

- `DialogueRunner.EnterChoice` 当前只在进入等待选择时触发；
- Presenter 每次调用 `TryAdvance` / `TryChoose` 后应主动刷新一次 View；
- 如果 View 被隐藏后重新打开，Presenter 应能重新刷新当前状态；
- 当前 `DialogueRunner` 不公开 `Options` 属性，Presenter 应在 `EnterChoice` 回调中缓存最新的选项列表；后续如果允许对话 UI 重新打开后恢复等待选择状态，建议在 Runner 上补充只读的 `Options` 或状态变化事件。

## DialogueController 的定位

`DialogueController` 继续作为 Unity 侧加载入口：

- 解析 StreamingAssets 下的 JSON；
- 初始化本地化 Converter；
- 创建 `DialogueRunner`；
- 提供章节切换；
- 把 `DialogueRunner` 交给上层 Presenter 或 UI 流程。

它不负责：

- 保存 `Text` / `Button` 引用；
- 拼 UI 字符串；
- 管理 UI 层级。

`DialogueController` 可以放在启动对象或全局对象上，不需要挂在 Canvas 上。

## 弹窗栈与输入互斥

模态弹窗由 `UIService` 管理：

```text
打开设置弹窗：
    保存当前顶层 View / Presenter
    新弹窗显示在 OverlayLayer
    下层界面的 CanvasGroup.interactable = false
    下层界面的 CanvasGroup.blocksRaycasts = false
    （是否暂停游戏由上层游戏逻辑决定）

关闭设置弹窗：
    恢复下层界面交互
    重新激活原来的顶层 View
```

对话面板被模态 UI 覆盖时，应保持状态不变但停止接收输入，而不是清空对话数据或销毁 Presenter。不要让 `DialogueView` 自己判断当前有没有弹窗。

## 输入分层

- UGUI `Button.onClick` 只触发 View 的意图事件；
- 键盘输入（Input System 或旧 Input）建议由 `UIInputRouter` 或 `DialoguePresenter` 统一处理；
- 输入前检查当前顶层 UI 是否接受对话操作；
- 对话等待选择时，`Advance` 不应再被触发，数字键/点击选择选项；
- `DialogueRunner.TryAdvance` / `TryChoose` 用于外部 UI 调用，避免非法状态下抛异常；`Advance` / `Choose` 留给明确需要抛异常的内部或测试代码。

## 刷新与性能

UGUI 的刷新原则：

- 不在 `Update()` 中每帧重建文本、重新 `SetActive` 所有控件；
- 使用事件、dirty flag 或 Presenter 的 `Refresh()` 按状态变化刷新；
- 选项按钮提前创建并复用，只更新文本和显隐；
- 对话文本更新频率低，不需要为每帧刷新分配临时字符串；
- 只在 profiler 证实需要时再拆分嵌套 Canvas；默认用统一的 `ScreenCanvas`，避免频繁的 Canvas 重建问题；
- 文本组件建议使用项目当前的 UGUI `Text` 或后续统一迁移到 TextMeshPro，但 `DialogueView` 不依赖具体文本组件类型。

## 文件组织建议

Unity 侧可按 UI 模块组织，避免把 UI 代码放进纯 C# 的对话核心：

```text
Assets/Scripts/UI/
├─ Core/
│  ├─ UIService.cs
│  ├─ UIView.cs
│  └─ UILayer.cs
└─ Dialogue/
   ├─ DialogueView.cs
   ├─ DialoguePresenter.cs
   └─ IDialogueView.cs
```

`DialogueRunner`、`DialogueGraph`、`DialogueGlobal`、`ILineAdjacency` 等仍放在纯 C# 的对话运行时目录，不依赖 UnityEngine。

## 从当前演示 UI 的演进步骤

1. 给 `DialoguePanel` 挂载 `DialogueView`，去掉 Canvas 自建逻辑或把现有自建逻辑只留在演示场景；
2. 把 `DialogueToolDevUGUI` 中的 `RefreshView`、按钮回调和键盘输入拆成 View 事件和 Presenter 操作；
3. 新增 `UIService`，管理 `DialoguePanel` 的显示、隐藏和层级；
4. 把 `DialogueRunner.EnterChoice` 接入 Presenter，缓存选项并调用 `view.ShowChoices`；
5. 游戏流程通过 `UIService.Show<DialogueView>()` 打开对话，通过 `DialogueController` 初始化/切换章节；
6. 后续再补全 HUD、普通窗口、模态弹窗和设置界面，逐步使用同一套 `UIService` / `UIView` / Presenter 结构。

