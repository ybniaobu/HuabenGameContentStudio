namespace Huaben.Desktop.Models;

/// <summary>
/// 标记可以存入 <c>KeyedTableData&lt;T&gt;</c> 并具有 uid 和业务键的表格领域数据实体。
/// </summary>
public interface IKeyedEntity : IUidEntity
{
    string Id { get; }
}