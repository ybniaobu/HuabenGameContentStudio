# 运行时（C#）

**TODO: 待更新文档**

这里的代码是示意性的，实际实现中可能会有更多细节。

``` C#
public sealed class DialogueGraph
{
    public readonly string[] Ids;
    public readonly int[] RowPtr;        // [N+1]
    public readonly int[] ColIdx;        // [E]
    public readonly int[] EdgeType;      // [E]
    public readonly bool[] NodeOnce;     // [N]

    readonly Dictionary<string, int> _index;

    public int IndexOf(string nodeId) => _index[nodeId];

    /// 取出该节点的所有后继，**零分配**
    public ReadOnlySpan<int> Successors(int node)
        => new ReadOnlySpan<int>(ColIdx, RowPtr[node], RowPtr[node + 1] - RowPtr[node]);

    public int OutDegree(int node) => RowPtr[node + 1] - RowPtr[node];   // O(1)
}

public sealed class DialogueRunner
{
    readonly DialogueGraph _graph;
    readonly IDialogueState _state;
    readonly IDialogueCommandSink _sink;
    readonly HashSet<int> _visited = new();   // 进过的节点，只为 once，不落盘

    int _current;

    public string CurrentId => _graph.Ids[_current];

    public void Start(string nodeId) => _current = _graph.IndexOf(nodeId);

    /// 进入节点：触发指令（批次 ② 才有）
    /// 返回 true 表示需要玩家操作（line 等点击、choice 等选择）
    public bool Enter() { /* … */ }

    /// 当前节点可选项（已过滤 once 节点和条件）
    public int CollectOptions(List<int> outEdges) { /* … */ }

    public void Choose(int edgeIndex) { /* 记录 to_node、走 to_node */ }

    /// 线性推进：唯一出边
    public void Advance() { /* … */ }
}
```

要点：

- **加载完就不可变**，对外只暴露只读属性和 `ReadOnlySpan`。CSR 一旦被改，`row_ptr` 和 `col_idx` 立刻不自洽
- `Successors` 返回 `ReadOnlySpan` 而不是数组——不产生 GC，这对移动端很关键
- `_visited` 只活在这个对象里，`Runner` 被丢弃就没了，符合"不做存档"
- **换用 `ch01.bin` 时只换 loader**：`LoadJson` / `LoadBinary` 吐出的是同一个 `DialogueGraph`，`DialogueRunner` 和业务层一行不改