using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Data.Utilities;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 提供 <c>scenes</c> 表的 SQLite 数据库增删改查操作。
/// </summary>
public static class SceneRepository
{
    /// <summary>
    /// 从 <c>scenes</c> 表读取全部场景，并按 <c>id</c> 排序，并加入对应的场景表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneData">接收数据的场景表内存数据。</param>
    /// <remarks>
    /// 调用前应保证 sceneData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Load(SqliteConnection connection, KeyedTableData<SceneInfo> sceneData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                uid,
                id,
                chapter_uid,
                chapter_id,
                entry_line_uid,
                entry_line_id,
                title,
                type,
                description,
                note,
                color,
                pos_x,
                pos_y,
                status,
                created_at,
                updated_at
            FROM scenes
            ORDER BY id;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            sceneData.Add(new SceneInfo
            {
                Uid = reader.GetInt64(0),
                Id = reader.GetString(1),
                ChapterUid = reader.GetInt64OrNull(2),
                ChapterId = reader.GetString(3),
                EntryLineUid = reader.GetInt64OrNull(4),
                EntryLineId = reader.GetString(5),
                Title = reader.GetString(6),
                Type = SceneTypeExtensions.Parse(reader.GetString(7)),
                Description = reader.GetString(8),
                Note = reader.GetString(9),
                Color = reader.GetString(10),
                PosX = reader.GetFloat(11),
                PosY = reader.GetFloat(12),
                Status = StatusExtensions.Parse(reader.GetString(13)),
                CreatedAt = DateTimeOffsetExtensions.Parse(reader.GetString(14)),
                UpdatedAt = DateTimeOffsetExtensions.Parse(reader.GetString(15))
            });
        }
    }

    /// <summary>
    /// 将指定场景插入到 <c>scenes</c> 表中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneInfo">要插入的场景数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 要插入的场景数据不满足约束条件，则抛出该异常。
    /// </exception>
    public static void Insert(SqliteConnection connection, SceneInfo sceneInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO scenes (
                uid,
                id,
                chapter_uid,
                chapter_id,
                entry_line_uid,
                entry_line_id,
                title,
                type,
                description,
                note,
                color,
                pos_x,
                pos_y,
                status,
                created_at,
                updated_at
            )
            VALUES (
                $uid,
                $id,
                $chapterUid,
                $chapterId,
                $entryLineUid,
                $entryLineId,
                $title,
                $type,
                $description,
                $note,
                $color,
                $posX,
                $posY,
                $status,
                $createdAt,
                $updatedAt
            )
            """;

        AddParameters(command, sceneInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"场景插入失败, Uid={sceneInfo.Uid} 的场景记录不满足约束条件。");
        }
    }

    /// <summary>
    /// 更新 <c>scenes</c> 表中指定的场景记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneInfo">要更新的场景数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的场景记录。
    /// </exception>
    public static void Update(SqliteConnection connection, SceneInfo sceneInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE scenes
            SET id = $id,
                chapter_uid = $chapterUid,
                chapter_id = $chapterId,
                entry_line_uid = $entryLineUid,
                entry_line_id = $entryLineId,
                title = $title,
                type = $type,
                description = $description,
                note = $note,
                color = $color,
                pos_x = $posX,
                pos_y = $posY,
                status = $status,
                created_at = $createdAt,
                updated_at = $updatedAt
            WHERE uid = $uid;
            """;

        AddParameters(command, sceneInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"场景更新失败，不存在 Uid={sceneInfo.Uid} 的场景记录。");
        }
    }

    /// <summary>
    /// 从 <c>scenes</c> 表中删除指定的场景记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="sceneInfo">要删除的场景记录。</param>
    /// <remarks>
    /// 如果记录不存在，该方法不会抛出异常。
    /// </remarks>
    public static void Delete(SqliteConnection connection, SceneInfo sceneInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            DELETE FROM scenes
            WHERE uid = $uid;
            """;

        command.Parameters.AddWithValue("$uid", sceneInfo.Uid);
        command.ExecuteNonQuery();
    }
    
    private static void AddParameters(SqliteCommand command, SceneInfo sceneInfo)
    {
        command.Parameters.AddWithValue("$uid", sceneInfo.Uid);
        command.Parameters.AddWithValue("$id", sceneInfo.Id);
        command.Parameters.AddWithValue("$chapterUid", (object?) sceneInfo.ChapterUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$chapterId", sceneInfo.ChapterId);
        command.Parameters.AddWithValue("$entryLineUid", (object?) sceneInfo.EntryLineUid ?? DBNull.Value);
        command.Parameters.AddWithValue("$entryLineId", sceneInfo.EntryLineId);
        command.Parameters.AddWithValue("$title", sceneInfo.Title);
        command.Parameters.AddWithValue("$type", sceneInfo.Type.ToStorageValue());
        command.Parameters.AddWithValue("$description", sceneInfo.Description);
        command.Parameters.AddWithValue("$note", sceneInfo.Note);
        command.Parameters.AddWithValue("$color", sceneInfo.Color);
        command.Parameters.AddWithValue("$posX", sceneInfo.PosX);
        command.Parameters.AddWithValue("$posY", sceneInfo.PosY);
        command.Parameters.AddWithValue("$status", sceneInfo.Status.ToStorageValue());
        command.Parameters.AddWithValue("$createdAt", sceneInfo.CreatedAt.ToStorageValue());
        command.Parameters.AddWithValue("$updatedAt", sceneInfo.UpdatedAt.ToStorageValue());
    }
}
