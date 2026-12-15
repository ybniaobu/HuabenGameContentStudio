using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Services;

/// <summary>
/// 负责将台词数据写入项目数据库。
/// </summary>
/// <remarks>
/// 负责通过 <see cref="EditorDatabaseFactory"/> 获取当前项目数据库连接，并调用 <see cref="LineRepository"/> 写入台词表。
/// 该服务只处理台词的持久化操作，不负责维护 <see cref="ProjectSessionService.LineData"/> 中的内存数据。
/// </remarks>
public sealed class LineDataService
{
    /// <summary>
    /// 将新台词写入项目数据库。
    /// </summary>
    /// <param name="lineInfo">要写入的台词数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 新台词不满足数据约束条件，则抛出该异常。
    /// </exception>
    public void AddLine(LineInfo lineInfo)
    {
        using SqliteConnection connection = EditorDatabaseFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        LineRepository.Insert(connection, lineInfo);
    }

    /// <summary>
    /// 将修改后的台词更新进项目数据库。
    /// </summary>
    /// <param name="lineInfo">要更新的台词数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的台词。
    /// </exception>
    public void UpdateLine(LineInfo lineInfo)
    {
        using SqliteConnection connection = EditorDatabaseFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        LineRepository.Update(connection, lineInfo);
    }

    /// <summary>
    /// 从项目数据库中删除指定台词。
    /// </summary>
    /// <param name="lineInfo">要删除的台词数据。</param>
    public void DeleteLine(LineInfo lineInfo)
    {
        using SqliteConnection connection = EditorDatabaseFactory.OpenConnection(SqliteOpenMode.ReadWrite);
        LineRepository.Delete(connection, lineInfo);
    }
}
