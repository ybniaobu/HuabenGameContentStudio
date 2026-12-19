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
                uid,
                chapter_uid,
                chapter_id,
                scene_uid,
                scene_id,
                from_line_uid,
                from_line_id,
                to_line_uid,
                to_line_id,
                seq,
                label,
                note,
                color,
                style
            FROM line_links
            ORDER BY from_line_id, seq;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            lineLinkData.Add(new LineLinkInfo
            {
                Uid = reader.GetInt64(0),
                ChapterUid = reader.GetInt64OrNull(1),
                ChapterId = reader.GetString(2),
                SceneUid = reader.GetInt64OrNull(3),
                SceneId = reader.GetString(4),
                FromLineUid = reader.GetInt64(5),
                FromLineId = reader.GetString(6),
                ToLineUid = reader.GetInt64(7),
                ToLineId = reader.GetString(8),
                Seq = reader.GetInt32(9),
                Label = reader.GetString(10),
                Note = reader.GetString(11),
                Color = reader.GetString(12),
                Style = LinkStyleExtensions.Parse(reader.GetString(13))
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
                chapter_id,
                scene_uid,
                scene_id,
                from_line_uid,
                from_line_id,
                to_line_uid,
                to_line_id,
                seq,
                label,
                note,
                color,
                style
            )
            VALUES (
                $uid,
                $chapterUid,
                $chapterId,
                $sceneUid,
                $sceneId,
                $fromLineUid,
                $fromLineId,
                $toLineUid,
                $toLineId,
                $seq,
                $label,
                $note,
                $color,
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
                chapter_id = $chapterId,
                scene_uid = $sceneUid,
                scene_id = $sceneId,
                from_line_uid = $fromLineUid,
                from_line_id = $fromLineId,
                to_line_uid = $toLineUid,
                to_line_id = $toLineId,
                seq = $seq,
                label = $label,
                note = $note,
                color = $color,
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
        command.Parameters.AddWithValue("$chapterId", lineLinkInfo.ChapterId);
        command.Parameters.AddWithValue("$sceneUid", (object?) lineLinkInfo.SceneUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$sceneId", lineLinkInfo.SceneId);
        command.Parameters.AddWithValue("$fromLineUid", (object?) lineLinkInfo.FromLineUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$fromLineId", lineLinkInfo.FromLineId);
        command.Parameters.AddWithValue("$toLineUid", (object?) lineLinkInfo.ToLineUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$toLineId", lineLinkInfo.ToLineId);
        command.Parameters.AddWithValue("$seq", lineLinkInfo.Seq);
        command.Parameters.AddWithValue("$label", lineLinkInfo.Label);
        command.Parameters.AddWithValue("$note", lineLinkInfo.Note);
        command.Parameters.AddWithValue("$color", lineLinkInfo.Color);
        command.Parameters.AddWithValue("$style", lineLinkInfo.Style.ToStorageValue());
    }
}
