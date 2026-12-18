using System.Collections.Generic;

namespace YNarrative.Avalonia.Models;

/// <summary>
/// 表格数据类，提供对数据的增删改查操作，并支持通过 uid 进行快速索引。
/// </summary>
/// <typeparam name="T">表格数据的类型，必须实现 IUidEntity 接口。</typeparam>
public class UidTableData<T> : TableData<T> where T : class, IUidEntity, new()
{
    private readonly Dictionary<long, T> _byUid;
    
    public new T this[int index] => base[index];
    public T this[long uid] => _byUid[uid];
    
    public UidTableData() : base()
    {
        _byUid = new Dictionary<long, T>();
    }
    
    public UidTableData(int capacity) : base(capacity)
    {
        _byUid = new Dictionary<long, T>(capacity);
    }
    
    public override void Add(T item)
    {
        if (_byUid.TryAdd(item.Uid, item))
        {
            base.Add(item);
        }
    }
    
    public override bool Remove(T item)
    {
        if (_byUid.Remove(item.Uid))
        {
            base.Remove(item);
            return true;
        }
        return false;
    }
    
    public override void Clear()
    {
        base.Clear();
        _byUid.Clear();
    }
    
    public bool ContainsUid(long uid)
    {
        return _byUid.ContainsKey(uid);
    }
    
    public bool TryGetByUid(long uid, out T? item)
    {
        return _byUid.TryGetValue(uid, out item);
    }
}