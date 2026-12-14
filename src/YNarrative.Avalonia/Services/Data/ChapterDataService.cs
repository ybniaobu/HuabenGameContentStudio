using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责将章节表数据写入项目数据库。
/// </summary>
/// <remarks>
/// 负责通过 <see cref="DatabaseFactory"/> 获取当前项目数据库连接，并调用 <see cref="ChapterRepository"/> 写入章节表。
/// 该服务只处理章节表数据的持久化操作，不负责维护 <see cref="ProjectSessionService.ChapterData"/> 中的内存数据。
/// </remarks>
public sealed class ChapterDataService
{
    private readonly DatabaseFactory _dbFactory;
    private readonly ChapterRepository _chapterRepository;
    
    public ChapterDataService(ProjectStorage projectStorage)
    {
        _dbFactory = projectStorage.DbFactory;
        _chapterRepository = projectStorage.ChapterRepository;
    }
    
    /// <summary>
    /// 将新章节写入项目数据库。
    /// </summary>
    /// <param name="chapterInfo">要写入的章节数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 新章节不满足数据约束条件，则抛出该异常。
    /// </exception>
    public void AddChapter(ChapterInfo chapterInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _chapterRepository.Insert(connection, chapterInfo);
    }

    /// <summary>
    /// 将修改后的章节更新进项目数据库。
    /// </summary>
    /// <param name="chapterInfo">要更新的章节数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的章节。
    /// </exception>
    public void UpdateChapter(ChapterInfo chapterInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _chapterRepository.Update(connection, chapterInfo);
    }
    
    /// <summary>
    /// 从项目数据库中删除指定章节。
    /// </summary>
    /// <param name="chapterInfo">要删除的章节数据。</param>
    public void DeleteChapter(ChapterInfo chapterInfo)
    {
        using SqliteConnection connection = _dbFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        _chapterRepository.Delete(connection, chapterInfo);
    }
}