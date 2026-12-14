using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责将角色数据写入项目数据库。
/// </summary>
/// <remarks>
/// 负责通过 <see cref="DatabaseFactory"/> 获取当前项目数据库连接，并调用 <see cref="CharacterRepository"/> 写入角色表。
/// 该服务只处理角色的持久化操作，不负责维护 <see cref="ProjectSessionService.CharacterData"/> 中的内存数据。
/// </remarks>
public sealed class CharacterDataService
{
    private readonly DatabaseFactory _dbFactory;
    private readonly CharacterRepository _characterRepository;
    
    public CharacterDataService(ProjectStorage projectStorage)
    {
        _dbFactory = projectStorage.DbFactory;
        _characterRepository = projectStorage.CharacterRepository;
    }

    /// <summary>
    /// 将新角色写入项目数据库。
    /// </summary>
    /// <param name="characterInfo">要写入的角色数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 新角色不满足数据约束条件，则抛出该异常。
    /// </exception>
    public void AddCharacter(CharacterInfo characterInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _characterRepository.Insert(connection, characterInfo);
    }

    /// <summary>
    /// 将修改后的角色更新进项目数据库。
    /// </summary>
    /// <param name="characterInfo">要更新的角色数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的角色。
    /// </exception>
    public void UpdateCharacter(CharacterInfo characterInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _characterRepository.Update(connection, characterInfo);
    }

    /// <summary>
    /// 从项目数据库中删除指定角色。
    /// </summary>
    /// <param name="characterInfo">要删除的角色数据。</param>
    public void DeleteCharacter(CharacterInfo characterInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _characterRepository.Delete(connection, characterInfo);
    }
}
