using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data.Utilities;
using YNarrative.Avalonia.Models;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 提供 <c>lines</c> 表的 SQLite 数据库增删改查操作。
/// </summary>
public static class LineRepository
{
    /// <summary>
    /// 从 <c>lines</c> 表读取全部台词，并按 <c>id</c> 排序，并加入对应的台词表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineData">接收数据的台词表内存数据。</param>
    /// <remarks>
    /// 调用前应保证 lineData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Load(SqliteConnection connection, KeyedTableData<LineInfo> lineData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                uid,
                id,
                chapter_uid,
                scene_uid,
                character_uid,
                display_type,
                flow_type,
                default_text,
                once,
                visible_if,
                enabled_if,
                note,
                color,
                pos_x,
                pos_y,
                status
            FROM lines
            ORDER BY id;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            lineData.Add(new LineInfo
            {
                Uid = reader.GetInt64(0),
                Id = reader.GetString(1),
                ChapterUid = reader.GetInt64OrNull(2),
                SceneUid = reader.GetInt64OrNull(3),
                CharacterUid = reader.GetInt64OrNull(4),
                DisplayType = LineDisplayTypeExtensions.Parse(reader.GetString(5)),
                FlowType = LineFlowTypeExtensions.Parse(reader.GetString(6)),
                DefaultText = reader.GetString(7),
                Once = reader.GetInt64(8) != 0,
                VisibleIf = reader.GetString(9),
                EnabledIf = reader.GetString(10),
                Note = reader.GetString(11),
                Color = reader.GetString(12),
                PosX = reader.GetFloat(13),
                PosY = reader.GetFloat(14),
                Status = StatusExtensions.Parse(reader.GetString(15))
            });
        }
    }

    /// <summary>
    /// 将指定台词插入到 <c>lines</c> 表中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineInfo">要插入的台词数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 要插入的台词数据不满足约束条件，则抛出该异常。
    /// </exception>
    public static void Insert(SqliteConnection connection, LineInfo lineInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO lines (
                uid,
                id,
                chapter_uid,
                scene_uid,
                character_uid,
                display_type,
                flow_type,
                default_text,
                once,
                visible_if,
                enabled_if,
                note,
                color,
                pos_x,
                pos_y,
                status
            )
            VALUES (
                $uid,
                $id,
                $chapterUid,
                $sceneUid,
                $characterUid,
                $displayType,
                $flowType,
                $defaultText,
                $once,
                $visibleIf,
                $enabledIf,
                $note,
                $color,
                $posX,
                $posY,
                $status
            )
            """;

        AddParameters(command, lineInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"台词插入失败, Uid={lineInfo.Uid} 的台词记录不满足约束条件。");
        }
    }

    /// <summary>
    /// 更新 <c>lines</c> 表中指定的台词记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineInfo">要更新的台词数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的台词。
    /// </exception>
    public static void Update(SqliteConnection connection, LineInfo lineInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE lines
            SET id = $id,
                chapter_uid = $chapterUid,
                scene_uid = $sceneUid,
                character_uid = $characterUid,
                display_type = $displayType,
                flow_type = $flowType,
                default_text = $defaultText,
                once = $once,
                visible_if = $visibleIf,
                enabled_if = $enabledIf,
                note = $note,
                color = $color,
                pos_x = $posX,
                pos_y = $posY,
                status = $status
            WHERE uid = $uid;
            """;

        AddParameters(command, lineInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"台词不存在：{lineInfo.Uid}");
        }
    }

    /// <summary>
    /// 从 <c>lines</c> 表中删除指定的台词记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="lineInfo">要删除的台词记录。</param>
    /// <remarks>
    /// 如果记录不存在，该方法不会抛出异常。
    /// </remarks>
    public static void Delete(SqliteConnection connection, LineInfo lineInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            DELETE FROM lines
            WHERE uid = $uid;
            """;

        command.Parameters.AddWithValue("$uid", lineInfo.Uid);
        command.ExecuteNonQuery();
    }
    
    private static void AddParameters(SqliteCommand command, LineInfo lineInfo)
    {
        command.Parameters.AddWithValue("$uid", lineInfo.Uid);
        command.Parameters.AddWithValue("$id", lineInfo.Id);
        command.Parameters.AddWithValue("$chapterUid", (object?) lineInfo.ChapterUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$sceneUid", (object?) lineInfo.SceneUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$characterUid", (object?) lineInfo.CharacterUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$displayType", lineInfo.DisplayType.ToStorageValue());
        command.Parameters.AddWithValue("$flowType", lineInfo.FlowType.ToStorageValue());
        command.Parameters.AddWithValue("$defaultText", lineInfo.DefaultText);
        command.Parameters.AddWithValue("$once", lineInfo.Once ? 1 : 0);
        command.Parameters.AddWithValue("$visibleIf", lineInfo.VisibleIf);
        command.Parameters.AddWithValue("$enabledIf", lineInfo.EnabledIf);
        command.Parameters.AddWithValue("$note", lineInfo.Note);
        command.Parameters.AddWithValue("$color", lineInfo.Color);
        command.Parameters.AddWithValue("$posX", lineInfo.PosX);
        command.Parameters.AddWithValue("$posY", lineInfo.PosY);
        command.Parameters.AddWithValue("$status", lineInfo.Status.ToStorageValue());
    }
}
