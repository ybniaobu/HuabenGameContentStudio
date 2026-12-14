using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责将场景表数据写入项目数据库。
/// </summary>
/// <remarks>
/// 负责通过 <see cref="DatabaseFactory"/> 获取当前项目数据库连接，并调用 <see cref="SceneRepository"/> 写入场景表。
/// 该服务只处理场景表数据的持久化操作，不负责维护 <see cref="ProjectSessionService.SceneData"/> 中的内存数据。
/// </remarks>
public sealed class SceneDataService
{
    private readonly DatabaseFactory _dbFactory;
    private readonly SceneRepository _sceneRepository;
    
    public SceneDataService(ProjectStorage projectStorage)
    {
        _dbFactory = projectStorage.DbFactory;
        _sceneRepository = projectStorage.SceneRepository;
    }

    /// <summary>
    /// 将新场景写入项目数据库。
    /// </summary>
    /// <param name="sceneInfo">要写入的场景数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 新场景不满足数据约束条件，则抛出该异常。
    /// </exception>
    public void AddScene(SceneInfo sceneInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _sceneRepository.Insert(connection, sceneInfo);
    }

    /// <summary>
    /// 将修改后的场景更新进项目数据库。
    /// </summary>
    /// <param name="sceneInfo">要更新的场景数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的场景。
    /// </exception>
    public void UpdateScene(SceneInfo sceneInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _sceneRepository.Update(connection, sceneInfo);
    }

    /// <summary>
    /// 从项目数据库中删除指定场景。
    /// </summary>
    /// <param name="sceneInfo">要删除的场景数据。</param>
    public void DeleteScene(SceneInfo sceneInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _sceneRepository.Delete(connection, sceneInfo);
    }
}
