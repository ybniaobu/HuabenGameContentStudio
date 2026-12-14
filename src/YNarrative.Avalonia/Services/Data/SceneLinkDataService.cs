using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责将场景连线数据写入项目数据库。
/// </summary>
/// <remarks>
/// 负责通过 <see cref="DatabaseFactory"/> 获取当前项目数据库连接，并调用 <see cref="SceneLinkRepository"/> 写入场景连线表。
/// 该服务只处理场景连线的持久化操作，不负责维护 <see cref="ProjectSessionService.SceneLinkData"/> 中的内存数据。
/// </remarks>
public sealed class SceneLinkDataService
{
    private readonly DatabaseFactory _dbFactory;
    private readonly SceneLinkRepository _sceneLinkRepository;
    
    public SceneLinkDataService(ProjectStorage projectStorage)
    {
        _dbFactory = projectStorage.DbFactory;
        _sceneLinkRepository = projectStorage.SceneLinkRepository;
    }

    /// <summary>
    /// 将新场景连线写入项目数据库。
    /// </summary>
    /// <param name="sceneLinkInfo">要写入的场景连线。</param>
    /// <exception cref="InvalidOperationException">
    /// 新场景连线不满足数据约束条件，则抛出该异常。
    /// </exception>
    public void AddSceneLink(SceneLinkInfo sceneLinkInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _sceneLinkRepository.Insert(connection, sceneLinkInfo);
    }

    /// <summary>
    /// 将修改后的场景连线更新进项目数据库。
    /// </summary>
    /// <param name="sceneLinkInfo">要更新的场景连线。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的场景连线。
    /// </exception>
    public void UpdateSceneLink(SceneLinkInfo sceneLinkInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _sceneLinkRepository.Update(connection, sceneLinkInfo);
    }

    /// <summary>
    /// 从项目数据库中删除指定场景连线。
    /// </summary>
    /// <param name="sceneLinkInfo">要删除的场景连线。</param>
    public void DeleteSceneLink(SceneLinkInfo sceneLinkInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _sceneLinkRepository.Delete(connection, sceneLinkInfo);
    }
}
