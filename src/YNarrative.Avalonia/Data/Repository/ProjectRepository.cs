using System;
using Microsoft.Data.Sqlite;
using YNarrative.Avalonia.Models;
using YNarrative.Avalonia.Models.Utilities;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 提供 <c>project</c> 表的 SQLite 数据库增删改查操作。
/// </summary>
public static class ProjectRepository
{
    /// <summary>
    /// 初始化 <c>project</c> 表的单例记录，并加入对应的项目表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 连接对象。</param>
    /// <param name="projectData">接收数据的项目表内存数据。</param>
    /// <remarks>
    /// 调用前应保证 projectData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Initialize(SqliteConnection connection, TableData<ProjectInfo> projectData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO project (
                id,
                name,
                author,
                version,
                default_locale,
                fallback_locale,
                output_format,
                runtime_layout,
                binary_layout,
                description,
                note,
                created_at,
                updated_at
            )
            VALUES (
                1,
                $name,
                $author,
                $version,
                $defaultLocale,
                $fallbackLocale,
                $outputFormat,
                $runtimeLayout,
                $binaryLayout,
                $description,
                $note,
                $createdAt,
                $updatedAt
            );
            """;

        ProjectInfo projectInfo = new ProjectInfo();
        projectData.Add(projectInfo);
        AddCommonParameters(command, projectInfo);
        command.ExecuteNonQuery();
    }
    
    /// <summary>
    /// 从 <c>project</c> 表读取单例记录，并加入对应的项目表内存数据当中。
    /// </summary>
    /// <param name="connection">SQLite 连接对象。</param>
    /// <param name="projectData">接收数据的项目表内存数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 当项目数据库缺少 project 记录时抛出。
    /// </exception>
    /// <remarks>
    /// 调用前应保证 projectData 为空，该方法不会清空已有数据。
    /// </remarks>
    public static void Load(SqliteConnection connection, TableData<ProjectInfo> projectData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                name,
                author,
                version,
                default_locale,
                fallback_locale,
                output_format,
                runtime_layout,
                binary_layout,
                description,
                note,
                created_at,
                updated_at
            FROM project
            WHERE id = 1;
            """;

        using SqliteDataReader reader = command.ExecuteReader();

        if (!reader.Read())
        {
            throw new InvalidOperationException("项目数据库缺少 project 记录。");
        }

        ProjectInfo projectInfo = new ProjectInfo();
        projectData.Add(projectInfo);
        projectInfo.Name = reader.GetString(0);
        projectInfo.Author = reader.GetString(1);
        projectInfo.Version = reader.GetString(2);
        projectInfo.DefaultLocale = LocaleExtensions.Parse(reader.GetString(3));
        projectInfo.FallbackLocale = LocaleExtensions.Parse(reader.GetString(4));
        projectInfo.OutputFormat = OutputFormatExtensions.Parse(reader.GetString(5));
        projectInfo.RuntimeLayout = RuntimeLayoutExtensions.Parse(reader.GetString(6));
        projectInfo.BinaryLayout = BinaryLayoutExtensions.Parse(reader.GetString(7));
        projectInfo.Description = reader.GetString(8);
        projectInfo.Note = reader.GetString(9);
        projectInfo.CreatedAt = DateTimeOffsetExtensions.Parse(reader.GetString(10));
        projectInfo.UpdatedAt = DateTimeOffsetExtensions.Parse(reader.GetString(11));
    }
    
    /// <summary>
    /// 更新 <c>project</c> 表中单例记录，并同步更新对应的项目表内存数据。
    /// </summary>
    /// <param name="connection">SQLite 连接对象。</param>
    /// <param name="projectData">要更新的项目表内存数据。</param>
    /// <exception cref="InvalidOperationException">
    /// 当项目数据库缺少 project 记录时抛出。
    /// </exception>
    public static void Update(SqliteConnection connection, TableData<ProjectInfo> projectData)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE project
            SET name = $name,
                author = $author,
                version = $version,
                default_locale = $defaultLocale,
                fallback_locale = $fallbackLocale,
                output_format = $outputFormat,
                runtime_layout = $runtimeLayout,
                binary_layout = $binaryLayout,
                description = $description,
                note = $note,
                created_at = $createdAt,
                updated_at = $updatedAt
            WHERE id = 1;
            """;

        ProjectInfo projectInfo = projectData[0];
        AddCommonParameters(command, projectInfo);

        int affectedRows = command.ExecuteNonQuery();
        if (affectedRows == 0)
        {
            throw new InvalidOperationException("项目数据库缺少 project 记录。");
        }
    }
    
    /// <summary>
    /// 为指定的 <see cref="ProjectInfo"/> 添加通用参数到 <see cref="SqliteCommand"/>。
    /// </summary>
    /// <param name="command">要添加参数的 <see cref="SqliteCommand"/>。</param>
    /// <param name="projectInfo">包含要添加的参数值的 <see cref="ProjectInfo"/>。</param>
    private static void AddCommonParameters(SqliteCommand command, ProjectInfo projectInfo)
    {
        command.Parameters.AddWithValue("$name", projectInfo.Name);
        command.Parameters.AddWithValue("$author", projectInfo.Author);
        command.Parameters.AddWithValue("$version", projectInfo.Version);
        command.Parameters.AddWithValue("$defaultLocale", projectInfo.DefaultLocale.ToStorageValue());
        command.Parameters.AddWithValue("$fallbackLocale", projectInfo.FallbackLocale.ToStorageValue());
        command.Parameters.AddWithValue("$outputFormat", projectInfo.OutputFormat.ToStorageValue());
        command.Parameters.AddWithValue("$runtimeLayout", projectInfo.RuntimeLayout.ToStorageValue());
        command.Parameters.AddWithValue("$binaryLayout", projectInfo.BinaryLayout.ToStorageValue());
        command.Parameters.AddWithValue("$description", projectInfo.Description);
        command.Parameters.AddWithValue("$note", projectInfo.Note);
        command.Parameters.AddWithValue("$createdAt", projectInfo.CreatedAt.ToStorageValue());
        command.Parameters.AddWithValue("$updatedAt", projectInfo.UpdatedAt.ToStorageValue());
    }
}