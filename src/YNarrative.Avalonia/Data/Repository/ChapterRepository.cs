using System;
using System.Globalization;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 提供 <c>chapters</c> 表的 SQLite 数据库增删改查操作。
/// </summary>
public static class ChapterRepository
{
    /// <summary>
    /// 从 <c>chapters</c> 表读取全部章节，并按 <c>id</c> 排序，并加入对应的章节表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="chapterData">接收数据的章节表内存数据。</param>
    /// <remarks>
    /// 调用前应保证 chapterData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Load(SqliteConnection connection, KeyedTableData<ChapterInfo> chapterData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                uid,
                id,
                title,
                description,
                note,
                status,
                created_at,
                updated_at
            FROM chapters
            ORDER BY id;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            chapterData.Add(new ChapterInfo
            {
                Uid = reader.GetInt64(0),
                Id = reader.GetString(1),
                Title = reader.GetString(2),
                Description = reader.GetString(3),
                Note = reader.GetString(4),
                Status = StatusExtensions.Parse(reader.GetString(5)),
                CreatedAt = DateTimeOffsetExtensions.Parse(reader.GetString(6)),
                UpdatedAt = DateTimeOffsetExtensions.Parse(reader.GetString(7))
            });
        }
    }
    
    /// <summary>
    /// 将指定章节插入到 <c>chapters</c> 表中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="chapterInfo">要插入的章节数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 要插入的章节数据不满足约束条件，则抛出该异常。
    /// </exception>
    public static void Insert(SqliteConnection connection, ChapterInfo chapterInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO chapters (
                uid,
                id,
                title,
                title_locale,
                description,
                note,
                status,
                created_at,
                updated_at
            )
            VALUES (
                $uid,
                $id,
                $title,
                '{}',
                $description,
                $note,
                $status,
                $createdAt,
                $updatedAt
            )
            """;

        AddParameters(command, chapterInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"章节插入失败, Uid={chapterInfo.Uid} 的章节记录不满足约束条件。");
        }
    }
    
    /// <summary>
    /// 更新 <c>chapters</c> 表中指定的章节记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="chapterInfo">要更新的章节数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的章节记录。
    /// </exception>
    public static void Update(SqliteConnection connection, ChapterInfo chapterInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE chapters
            SET id = $id,
                title = $title,
                description = $description,
                note = $note,
                status = $status,
                updated_at = $updatedAt
            WHERE uid = $uid;
            """;

        AddParameters(command, chapterInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"章节保存失败，不存在 Uid={chapterInfo.Uid} 的章节记录。");
        }
    }
    
    /// <summary>
    /// 从 <c>chapters</c> 表中删除指定的章节记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="chapterInfo">要删除的章节数据。</param>
    /// <remarks>
    /// 如果记录不存在，该方法不会抛出异常。
    /// </remarks>
    public static void Delete(SqliteConnection connection, ChapterInfo chapterInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            DELETE FROM chapters
            WHERE uid = $uid;
            """;

        command.Parameters.AddWithValue("$uid", chapterInfo.Uid);
        command.ExecuteNonQuery();
    }
    
    private static void AddParameters(SqliteCommand command, ChapterInfo chapterInfo)
    {
        command.Parameters.AddWithValue("$uid", chapterInfo.Uid);
        command.Parameters.AddWithValue("$id", chapterInfo.Id);
        command.Parameters.AddWithValue("$title", chapterInfo.Title);
        command.Parameters.AddWithValue("$description", chapterInfo.Description);
        command.Parameters.AddWithValue("$note", chapterInfo.Note);
        command.Parameters.AddWithValue("$status", chapterInfo.Status.ToStorageValue());
        command.Parameters.AddWithValue("$createdAt", chapterInfo.CreatedAt.ToStorageValue());
        command.Parameters.AddWithValue("$updatedAt", chapterInfo.UpdatedAt.ToStorageValue());
    }
}