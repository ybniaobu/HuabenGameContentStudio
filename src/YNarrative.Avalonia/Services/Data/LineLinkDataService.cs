using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责将台词连线数据写入项目数据库。
/// </summary>
/// <remarks>
/// 负责通过 <see cref="DatabaseFactory"/> 获取当前项目数据库连接，并调用 <see cref="LineLinkRepository"/> 写入台词连线表。
/// 该服务只处理台词连线的持久化操作，不负责维护 <see cref="ProjectSessionService.LineLinkData"/> 中的内存数据。
/// </remarks>
public sealed class LineLinkDataService
{
    private readonly DatabaseFactory _dbFactory;
    private readonly LineLinkRepository _lineLinkRepository;
    
    public LineLinkDataService(ProjectStorage projectStorage)
    {
        _dbFactory = projectStorage.DbFactory;
        _lineLinkRepository = projectStorage.LineLinkRepository;
    }

    /// <summary>
    /// 将新台词连线写入项目数据库。
    /// </summary>
    /// <param name="lineLinkInfo">要写入的台词连线数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 新台词连线不满足数据约束条件，则抛出该异常。
    /// </exception>
    public void AddLineLink(LineLinkInfo lineLinkInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _lineLinkRepository.Insert(connection, lineLinkInfo);
    }

    /// <summary>
    /// 将修改后的台词连线更新进项目数据库。
    /// </summary>
    /// <param name="lineLinkInfo">要更新的台词连线数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的台词连线。
    /// </exception>
    public void UpdateLineLink(LineLinkInfo lineLinkInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _lineLinkRepository.Update(connection, lineLinkInfo);
    }

    /// <summary>
    /// 从项目数据库中删除指定台词连线。
    /// </summary>
    /// <param name="lineLinkInfo">要删除的台词连线数据。</param>
    public void DeleteLineLink(LineLinkInfo lineLinkInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _lineLinkRepository.Delete(connection, lineLinkInfo);
    }
}
