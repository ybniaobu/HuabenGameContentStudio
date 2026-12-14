using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责将项目表内存数据写入数据库。
/// </summary>
/// <remarks>
/// 负责通过 <see cref="DatabaseFactory"/> 获取当前项目数据库连接，并调用 <see cref="ProjectRepository"/> 写入项目表。
/// 该服务只处理项目表数据的持久化操作，不负责维护 <see cref="ProjectSessionService.ProjectData"/> 中的内存数据。
/// </remarks>
public sealed class ProjectDataService
{
    private readonly DatabaseFactory _dbFactory;
    private readonly ProjectRepository _projectRepository;
    
    public ProjectDataService(ProjectStorage projectStorage)
    {
        _dbFactory = projectStorage.DbFactory;
        _projectRepository = projectStorage.ProjectRepository;
    }
    
    /// <summary>
    /// 将当前项目表数据保存到数据库。
    /// </summary>
    /// <param name="projectData">当前项目表数据。</param>
    /// <exception cref="InvalidOperationException">项目数据库缺少 project 记录</exception>
    public void SaveProjectData(TableData<ProjectInfo> projectData)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _projectRepository.Update(connection, projectData);
    }
}