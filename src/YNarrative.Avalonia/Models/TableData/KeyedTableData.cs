using System.Collections.Generic;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表格数据类，提供对数据的增删改查操作，并支持通过 uid 和业务键进行快速索引。
/// </summary>
/// <typeparam name="T">表格数据的类型，必须实现 IKeyedEntity 接口。</typeparam>
public sealed class KeyedTableData<T> : UidTableData<T> where T : class, IKeyedEntity, new()
{
    private readonly Dictionary<string, T> _byId;
    
    public T this[string id] => _byId[id];
    
    public KeyedTableData() : base()
    {
        _byId = new Dictionary<string, T>();
    }
    
    public KeyedTableData(int capacity) : base(capacity)
    {
        _byId = new Dictionary<string, T>(capacity);
    }
    
    public override void Add(T item)
    {
        if (_byId.TryAdd(item.Id, item))
        {
            base.Add(item);
        }
    }

    public override bool Remove(T item)
    {
        if (_byId.Remove(item.Id))
        {
            base.Remove(item);
            return true;
        }
        return false;
    }

    public override void Clear()
    {
        base.Clear();
        _byId.Clear();
    }
    
    /// <summary>
    /// 更新指定业务键，并在内部字典中进行相应的更新。uid 是稳定主键，不应该变化。
    /// </summary>
    /// <param name="item">要更新的实体</param>
    /// <param name="oldId">旧的业务 id</param>
    public void UpdateKey(T item, string oldId)
    {
        _byId.Remove(oldId);
        _byId[item.Id] = item;
    }
    
    public bool ContainsId(string id)
    {
        return _byId.ContainsKey(id);
    }
    
    public bool TryGetById(string id, out T? item)
    {
        return _byId.TryGetValue(id, out item);
    }
}