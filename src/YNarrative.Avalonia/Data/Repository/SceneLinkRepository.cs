using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data.Utilities;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 提供 <c>scene_links</c> 表的 SQLite 数据库增删改查操作。
/// </summary>
public static class SceneLinkRepository
{
    /// <summary>
    /// 从 <c>scene_links</c> 表读取全部场景连线，并按 <c>from_scene</c>、<c>to_scene</c> 的 id 排序，并加入对应的场景连线表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneLinkData">接收数据的场景连线表内存数据。</param>
    /// <remarks>
    /// 调用前应保证 sceneLinkData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Load(SqliteConnection connection, UidTableData<SceneLinkInfo> sceneLinkData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                uid,
                chapter_uid,
                chapter_id,
                from_scene_uid,
                from_scene_id,
                to_scene_uid,
                to_scene_id,
                label,
                note,
                color,
                style
            FROM scene_links
            ORDER BY from_scene_id, to_scene_id;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            sceneLinkData.Add(new SceneLinkInfo
            {
                Uid = reader.GetInt64(0),
                ChapterUid = reader.GetInt64OrNull(1),
                ChapterId = reader.GetString(2),
                FromSceneUid = reader.GetInt64OrNull(3),
                FromSceneId = reader.GetString(4),
                ToSceneUid = reader.GetInt64OrNull(5),
                ToSceneId = reader.GetString(6),
                Label = reader.GetString(7),
                Note = reader.GetString(8),
                Color = reader.GetString(9),
                Style = LinkStyleExtensions.Parse(reader.GetString(10))
            });
        }
    }

    /// <summary>
    /// 将指定场景连线插入到 <c>scene_links</c> 表中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneLinkInfo">要插入的场景连线数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 要插入的场景连线数据不满足约束条件，则抛出该异常。
    /// </exception>
    public static void Insert(SqliteConnection connection, SceneLinkInfo sceneLinkInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO scene_links (
                uid,
                chapter_uid,
                chapter_id,
                from_scene_uid,
                from_scene_id,
                to_scene_uid,
                to_scene_id,
                label,
                note,
                color,
                style
            )
            VALUES (
                $uid,
                $chapterUid,
                $chapterId,
                $fromSceneUid,
                $fromSceneId,
                $toSceneUid,
                $toSceneId,
                $label,
                $note,
                $color,
                $style
            )
            """;

        AddParameters(command, sceneLinkInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"场景连线插入失败, Uid={sceneLinkInfo.Uid} 的场景连线记录不满足约束条件。");
        }
    }

    /// <summary>
    /// 更新 <c>scene_links</c> 表中指定的场景连线记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneLinkInfo">要更新的场景连线数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的场景连线记录。
    /// </exception>
    public static void Update(SqliteConnection connection, SceneLinkInfo sceneLinkInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE scene_links
            SET chapter_uid = $chapterUid,
                chapter_id = $chapterId,
                from_scene_uid = $fromSceneUid,
                from_scene_id = $fromSceneId,
                to_scene_uid = $toSceneUid,
                to_scene_id = $toSceneId,
                label = $label,
                note = $note,
                color = $color,
                style = $style
            WHERE uid = $uid;
            """;

        AddParameters(command, sceneLinkInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"场景连线更新失败，不存在 Uid={sceneLinkInfo.Uid} 的场景连线记录。");
        }
    }

    /// <summary>
    /// 从 <c>scene_links</c> 表中删除指定的场景连线记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneLinkInfo">要删除的场景连线记录。</param>
    public static void Delete(SqliteConnection connection, SceneLinkInfo sceneLinkInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            DELETE FROM scene_links
            WHERE uid = $uid;
            """;

        command.Parameters.AddWithValue("$uid", sceneLinkInfo.Uid);
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// 为场景连线写入命令添加公共参数。
    /// </summary>
    /// <param name="command">目标 SQLite 命令。</param>
    /// <param name="sceneLinkInfo">提供字段值的场景连线。</param>
    private static void AddParameters(SqliteCommand command, SceneLinkInfo sceneLinkInfo)
    {
        command.Parameters.AddWithValue("$uid", sceneLinkInfo.Uid);
        command.Parameters.AddWithValue("$chapterUid", (object?) sceneLinkInfo.ChapterUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$chapterId", sceneLinkInfo.ChapterId);
        command.Parameters.AddWithValue("$fromSceneUid", (object?) sceneLinkInfo.FromSceneUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$fromSceneId", sceneLinkInfo.FromSceneId);
        command.Parameters.AddWithValue("$toSceneUid", (object?) sceneLinkInfo.ToSceneUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$toSceneId", sceneLinkInfo.ToSceneId);
        command.Parameters.AddWithValue("$label", sceneLinkInfo.Label);
        command.Parameters.AddWithValue("$note", sceneLinkInfo.Note);
        command.Parameters.AddWithValue("$color", sceneLinkInfo.Color);
        command.Parameters.AddWithValue("$style", sceneLinkInfo.Style.ToStorageValue());
    }
}
