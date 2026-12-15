using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data.Utilities;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 提供 <c>line_links</c> 表的 SQLite 数据库增删改查操作。
/// </summary>
public static class LineLinkRepository
{
    /// <summary>
    /// 从 <c>line_links</c> 表读取全部台词连线，并按 <c>from_line</c> 和 <c>seq</c> 排序，并加入对应的台词连线表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineLinkData">接收数据的台词连线表内存数据。</param>
    /// <remarks>
    /// 调用前应保证 lineLinkData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Load(SqliteConnection connection, UidTableData<LineLinkInfo> lineLinkData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                ll.uid,
                ll.chapter_uid,
                ll.scene_uid,
                ll.from_line,
                ll.to_line,
                ll.seq,
                ll.label,
                ll.note,
                ll.style
            FROM line_links AS ll
            JOIN lines AS l ON ll.from_line = l.uid
            ORDER BY l.id, ll.seq;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            lineLinkData.Add(new LineLinkInfo
            {
                Uid = reader.GetInt64(0),
                ChapterUid = reader.GetInt64OrNull(1),
                SceneUid = reader.GetInt64OrNull(2),
                FromLine = reader.GetInt64(3),
                ToLine = reader.GetInt64(4),
                Seq = reader.GetInt32(5),
                Label = reader.GetString(6),
                Note = reader.GetString(7),
                Style = LinkStyleExtensions.Parse(reader.GetString(8))
            });
        }
    }

    /// <summary>
    /// 将指定台词连线插入到 <c>line_links</c> 表中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineLinkInfo">要插入的台词连线数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 要插入的台词连线数据不满足约束条件，则抛出该异常。
    /// </exception>
    public static void Insert(SqliteConnection connection, LineLinkInfo lineLinkInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO line_links (
                uid,
                chapter_uid,
                scene_uid,
                from_line,
                to_line,
                seq,
                label,
                note,
                style
            )
            VALUES (
                $uid,
                $chapterUid,
                $sceneUid,
                $fromLine,
                $toLine,
                $seq,
                $label,
                $note,
                $style
            )
            """;

        AddParameters(command, lineLinkInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"台词连线插入失败, Uid={lineLinkInfo.Uid} 的台词连线记录不满足约束条件。");
        }
    }

    /// <summary>
    /// 更新 <c>line_links</c> 表中指定的台词连线记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineLinkInfo">要更新的台词连线数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的台词连线记录。
    /// </exception>
    public static void Update(SqliteConnection connection, LineLinkInfo lineLinkInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE line_links
            SET chapter_uid = $chapterUid,
                scene_uid = $sceneUid,
                from_line = $fromLine,
                to_line = $toLine,
                seq = $seq,
                label = $label,
                note = $note,
                style = $style
            WHERE uid = $uid;
            """;

        AddParameters(command, lineLinkInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"台词连线不存在：{lineLinkInfo.Uid}");
        }
    }

    /// <summary>
    /// 从 <c>line_links</c> 表中删除指定的台词连线记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineLinkInfo">要删除的台词连线记录。</param>
    public static void Delete(SqliteConnection connection, LineLinkInfo lineLinkInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            DELETE FROM line_links
            WHERE uid = $uid;
            """;

        command.Parameters.AddWithValue("$uid", lineLinkInfo.Uid);
        command.ExecuteNonQuery();
    }

    private static void AddParameters(SqliteCommand command, LineLinkInfo lineLinkInfo)
    {
        command.Parameters.AddWithValue("$uid", lineLinkInfo.Uid);
        command.Parameters.AddWithValue("$chapterUid", (object?) lineLinkInfo.ChapterUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$sceneUid", (object?) lineLinkInfo.SceneUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$fromLine", (object?) lineLinkInfo.FromLine ?? DBNull.Value);
        command.Parameters.AddWithValue("$toLine", (object?) lineLinkInfo.ToLine ?? DBNull.Value);
        command.Parameters.AddWithValue("$seq", lineLinkInfo.Seq);
        command.Parameters.AddWithValue("$label", lineLinkInfo.Label);
        command.Parameters.AddWithValue("$note", lineLinkInfo.Note);
        command.Parameters.AddWithValue("$style", lineLinkInfo.Style.ToStorageValue());
    }
}
