namespace Huaben.Desktop.Models;

/// <summary>
/// 标记可以存入 <c>UidTableData&lt;T&gt;</c> 并具有 uid 的表格领域数据实体。
/// </summary>
public interface IUidEntity : IEntity
{
    long Uid { get; }
}