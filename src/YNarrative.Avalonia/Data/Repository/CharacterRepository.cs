using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 提供 <c>characters</c> 表的 SQLite 数据库增删改查操作。
/// </summary>
public static class CharacterRepository
{
    /// <summary>
    /// 从 <c>characters</c> 表读取全部角色，并按 <c>id</c> 排序，并加入对应的角色表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="characterData">接收数据的角色表内存数据。</param>
    /// <remarks>
    /// 调用前应保证 characterData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Load(SqliteConnection connection, KeyedTableData<CharacterInfo> characterData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                uid,
                id,
                name,
                portrait,
                type,
                color,
                description,
                note,
                created_at
            FROM characters
            ORDER BY id;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            characterData.Add(new CharacterInfo
            {
                Uid = reader.GetInt64(0),
                Id = reader.GetString(1),
                Name = reader.GetString(2),
                Portrait = reader.GetString(3),
                Type = CharacterTypeExtensions.Parse(reader.GetString(4)),
                Color = reader.GetString(5),
                Description = reader.GetString(6),
                Note = reader.GetString(7),
                CreatedAt = DateTimeOffsetExtensions.Parse(reader.GetString(8))
            });
        }
    }

    /// <summary>
    /// 将指定角色插入到 <c>characters</c> 表中。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="characterInfo">要插入的角色数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 要插入的角色数据不满足约束条件，则抛出该异常。
    /// </exception>
    public static void Insert(SqliteConnection connection, CharacterInfo characterInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO characters (
                uid,
                id,
                name,
                portrait,
                type,
                color,
                description,
                note,
                created_at
            )
            VALUES (
                $uid,
                $id,
                $name,
                $portrait,
                $type,
                $color,
                $description,
                $note,
                $createdAt
            )
            """;

        AddParameters(command, characterInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"角色插入失败, Uid={characterInfo.Uid} 的角色记录不满足约束条件。");
        }
    }

    /// <summary>
    /// 更新 <c>characters</c> 表中指定的角色记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="characterInfo">要更新的角色数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 数据库中不存在对应 <c>uid</c> 的角色记录。
    /// </exception>
    public static void Update(SqliteConnection connection, CharacterInfo characterInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE characters
            SET id = $id,
                name = $name,
                portrait = $portrait,
                type = $type,
                color = $color,
                description = $description,
                note = $note
            WHERE uid = $uid;
            """;

        AddParameters(command, characterInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException($"角色更新失败，不存在 Uid={characterInfo.Uid} 的角色记录。");
        }
    }

    /// <summary>
    /// 从 <c>characters</c> 表中删除指定的角色记录。
    /// </summary>
    /// <param name="connection">SQLite 数据库连接。</param>
    /// <param name="characterInfo">要删除的角色记录。</param>
    /// <remarks>
    /// 如果记录不存在，该方法不会抛出异常。
    /// </remarks>
    public static void Delete(SqliteConnection connection, CharacterInfo characterInfo)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            DELETE FROM characters
            WHERE uid = $uid;
            """;

        command.Parameters.AddWithValue("$uid", characterInfo.Uid);
        command.ExecuteNonQuery();
    }
    
    private static void AddParameters(SqliteCommand command, CharacterInfo characterInfo)
    {
        command.Parameters.AddWithValue("$uid", characterInfo.Uid);
        command.Parameters.AddWithValue("$id", characterInfo.Id);
        command.Parameters.AddWithValue("$name", characterInfo.Name);
        command.Parameters.AddWithValue("$portrait", characterInfo.Portrait);
        command.Parameters.AddWithValue("$type", characterInfo.Type.ToStorageValue());
        command.Parameters.AddWithValue("$color", characterInfo.Color);
        command.Parameters.AddWithValue("$description", characterInfo.Description);
        command.Parameters.AddWithValue("$note", characterInfo.Note);
        command.Parameters.AddWithValue("$createdAt", characterInfo.CreatedAt.ToStorageValue());
    }
}
