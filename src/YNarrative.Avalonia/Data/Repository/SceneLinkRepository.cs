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
                sl.uid,
                sl.chapter_uid,
                sl.from_scene,
                sl.to_scene,
                sl.label,
                sl.note,
                sl.color,
                sl.style
            FROM scene_links AS sl
            JOIN scenes AS fs ON sl.from_scene = fs.uid
            JOIN scenes AS ts ON ts.uid = sl.to_scene
            ORDER BY fs.id, ts.id;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            sceneLinkData.Add(new SceneLinkInfo
            {
                Uid = reader.GetInt64(0),
                ChapterUid = reader.GetInt64OrNull(1),
                FromScene = reader.GetInt64(2),
                ToScene = reader.GetInt64(3),
                Label = reader.GetString(4),
                Note = reader.GetString(5),
                Color = reader.GetString(6),
                Style = LinkStyleExtensions.Parse(reader.GetString(7))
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
                from_scene,
                to_scene,
                label,
                note,
                color,
                style
            )
            VALUES (
                $uid,
                $chapterUid,
                $fromScene,
                $toScene,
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
                from_scene = $fromScene,
                to_scene = $toScene,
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
        command.Parameters.AddWithValue("$fromScene", (object?) sceneLinkInfo.FromScene ?? DBNull.Value);
        command.Parameters.AddWithValue("$toScene", (object?) sceneLinkInfo.ToScene ?? DBNull.Value);
        command.Parameters.AddWithValue("$label", sceneLinkInfo.Label);
        command.Parameters.AddWithValue("$note", sceneLinkInfo.Note);
        command.Parameters.AddWithValue("$color", sceneLinkInfo.Color);
        command.Parameters.AddWithValue("$style", sceneLinkInfo.Style.ToStorageValue());
    }
}
