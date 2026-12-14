# 项目

- 彻底完成 Avalonia 中的烘焙（先 JSON 烘焙产物），注意有些代码放 core 里
- 完成部分 JSON 运行时（先邻接表），并完成点击下一句的功能示例
- 设计 Avalonia 叙事编辑器插件的节点查看器（编辑功能后面再说）
- 完成 sqlite 的烘焙
- 完成 sqlite 的运行时
- 完成 二进制 烘焙
- 完成 二进制 运行时
- 完成 CSR 相关
- 完成 Unity 叙事编辑器插件的节点编辑器

# 代码

书签：完善编译器存储 schema、书写数据校验规则文档。

1. 烘焙以及烘焙校验
    - 先 JSON、SQLite，二进制等编辑器功能差不多了再做
    - 烘焙产物的校验，烘焙产物的版本号
    - Unity 运行时，邻接表和 CSR

2. 独立的 SaveService
    - 保存时，考虑数据的连锁反应问题，以及数据验证
    - 数据库的级联删除问题

3. 编辑器表格的数据修改
    - 自定义表格 control 实现表格的编辑功能，虚拟化功能 【在 SaveService 之前做】，列规则功能（显示红、黄，表示 error 、warning），排序过滤搜索功能，下拉菜单选择功能
    - 完善编译器存储 schema，考虑到编辑时数据的连锁反应以及数据验证问题 【在 SaveService 之前做】
    - 撤销重做命令栈，UndoRedoService
    - 编辑器的 schema 版本号，迁移等问题
    - 导入 CSV/JSON 数据，导出 CSV/JSON 快照
    - 考虑项：DataTable 是否懒加载，表格数据在第一次访问时才加载
    - 增加表格 raw 数据模式的切换，raw 数据模式展示数据的原始样貌
    - LinkTable 考虑双 uid 字典，一个自身 uid 一个 from_*，去除 UidTableData 改为 LinkTableData 与 KeyedTableData 平级，都继承 TableData

4. 节点图优化
    - 节点端口、连线创建/删除

5. 本地化功能，和编辑器的中英文本地化

6. 项目数据信息的展示

7. UI 美观、性能问题