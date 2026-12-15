using System;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;

namespace YNarrative.Avalonia.Data;

/// <summary>
/// 项目数据库工厂类，用于创建和管理 SQLite 数据库连接
/// </summary>
public static class EditorDatabaseFactory
{
    private static string? _projectDatabasePath;
    
    /// <summary>
    /// 设置项目数据库路径
    /// </summary>
    /// <param name="databasePath">数据库路径</param>
    public static void SetProjectDbPath(string? databasePath)
    {
        _projectDatabasePath = databasePath;
    }
    
    /// <summary>
    /// 打开 SQLite 数据库连接
    /// </summary>
    /// <param name="mode">打开模式</param>
    /// <returns>SQLite 连接对象</returns>
    /// <exception cref="InvalidOperationException">没有打开过项目数据库路径</exception>
    public static SqliteConnection OpenConnection(SqliteOpenMode mode)
    {
        if (string.IsNullOrWhiteSpace(_projectDatabasePath))
        {
            throw new InvalidOperationException("没有打开项目。");
        }
        
        return InternalOpenConnection(_projectDatabasePath, mode);
    }
    
    /// <summary>
    /// 打开 SQLite 数据库连接
    /// </summary>
    /// <param name="databasePath">数据库路径</param>
    /// <param name="mode">打开模式</param>
    /// <returns>SQLite 连接对象</returns>
    /// <exception cref="ArgumentException">数据库路径不能为空</exception>
    public static SqliteConnection OpenConnection(string? databasePath, SqliteOpenMode mode)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("数据库路径不能为空。", nameof(databasePath));
        }
        
        return InternalOpenConnection(databasePath, mode);
    }
    
    /// <summary>
    /// 内部方法：打开 SQLite 数据库连接
    /// </summary>
    /// <param name="databasePath">数据库路径</param>
    /// <param name="mode">打开模式</param>
    /// <returns>SQLite 连接对象</returns>
    private static SqliteConnection InternalOpenConnection(string databasePath, SqliteOpenMode mode)
    {
        SqliteConnection connection = SqliteDatabase.Open(databasePath, mode);
        ApplyPragmas(connection);
        return connection;
    }
    
    /// <summary>
    /// 应用 SQLite PRAGMA 设置以优化数据库性能和行为
    /// <br/> 1. 关闭外键约束，默认情况下 SQLite 不会启用外键约束检查
    /// <br/> 2. 设置同步模式为 NORMAL，以在性能和数据安全之间取得平衡
    /// <br/> 3. 设置锁冲突等待超时为 5 秒
    /// <br/> 4. 设置缓存大小为 32MB
    /// <br/> 5. 设置内存映射大小为 256MB
    /// <br/> 6. 设置 WAL 自动检查点为 1000 次写入（默认值为 1000）
    /// </summary>
    /// <param name="connection">SQLite 连接对象</param>
    private static void ApplyPragmas(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            -- PRAGMA foreign_keys = OFF;
            PRAGMA synchronous = NORMAL;
            PRAGMA busy_timeout = 5000;
            PRAGMA cache_size = -32000;
            PRAGMA mmap_size = 268435456;
            -- PRAGMA wal_autocheckpoint = 1000;
            """;
        command.ExecuteNonQuery();
    }
    
    /// <summary>
    /// 创建新项目数据库模式对象
    /// </summary>
    /// <param name="connection">SQLite 连接对象</param>
    public static void CreateSchema(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            PRAGMA journal_mode = WAL;
            PRAGMA application_id = 0x59474E45; -- "YGNE"，用来识别这是叙事编辑器工作库

            CREATE TABLE IF NOT EXISTS project (
                id              INTEGER PRIMARY KEY CHECK (id = 1),
                name            TEXT NOT NULL,
                author          TEXT NOT NULL,
                version         TEXT NOT NULL DEFAULT '0.0.0',
                default_locale  TEXT NOT NULL,
                locale          TEXT NOT NULL DEFAULT '[]' CHECK (json_valid(locale)),
                output_format   TEXT NOT NULL CHECK (output_format IN ('json', 'sqlite', 'binary')),
                runtime_layout  TEXT NOT NULL CHECK (runtime_layout IN ('adjacency', 'csr')),
                binary_layout   TEXT NOT NULL CHECK (binary_layout IN ('edge_set', 'csr')),
                description     TEXT NOT NULL,
                create_time     TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS chapters (
                uid           INTEGER PRIMARY KEY CHECK (uid > 0),
                id            TEXT NOT NULL UNIQUE,
                title         TEXT NOT NULL,
                title_locale  TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(title_locale)),
                description   TEXT NOT NULL,
                note          TEXT NOT NULL,
                status        TEXT NOT NULL DEFAULT 'draft' CHECK (status IN ('draft', 'review', 'pending', 'done')),
                updated_at    TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS characters (
                uid          INTEGER PRIMARY KEY CHECK (uid > 0),
                id           TEXT NOT NULL UNIQUE,
                name         TEXT NOT NULL,
                name_locale  TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(name_locale)),
                color        TEXT NOT NULL,
                description  TEXT NOT NULL,
                type         TEXT NOT NULL DEFAULT 'npc'
                             CHECK (type IN ('player', 'main', 'supporting', 'npc', 'extra', 'narrator', 'system')),
                note         TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS scenes (
                uid           INTEGER PRIMARY KEY CHECK (uid > 0),
                id            TEXT NOT NULL UNIQUE,
                chapter_uid   INTEGER REFERENCES chapters(uid) ON DELETE SET NULL,
                entry_line    INTEGER REFERENCES lines(uid) ON DELETE SET NULL,
                title         TEXT NOT NULL,
                type          TEXT NOT NULL DEFAULT 'main'
                              CHECK (type IN ('main', 'side', 'bond', 'event', 'ambient', 'passerby', 'shop', 'tutorial', 'cutscene')),
                description   TEXT NOT NULL,
                note          TEXT NOT NULL,
                color         TEXT NOT NULL,
                pos_x         REAL NOT NULL DEFAULT 0,
                pos_y         REAL NOT NULL DEFAULT 0,
                status        TEXT NOT NULL DEFAULT 'draft' CHECK (status IN ('draft', 'review', 'pending', 'done'))
            );

            CREATE TABLE IF NOT EXISTS scene_links (
                uid          INTEGER PRIMARY KEY CHECK (uid > 0),
                chapter_uid  INTEGER REFERENCES chapters(uid) ON DELETE SET NULL,
                from_scene   INTEGER REFERENCES scenes(uid) ON DELETE SET NULL,
                to_scene     INTEGER REFERENCES scenes(uid) ON DELETE SET NULL,
                label        TEXT NOT NULL,
                note         TEXT NOT NULL,
                color        TEXT NOT NULL,
                style        TEXT NOT NULL DEFAULT 'solid'
                             CHECK (style IN ('solid', 'dashed', 'dotted')),
                CHECK (from_scene <> to_scene)
            );

            CREATE TABLE IF NOT EXISTS lines (
                uid             INTEGER PRIMARY KEY CHECK (uid > 0),
                id              TEXT NOT NULL UNIQUE,
                chapter_uid     INTEGER REFERENCES chapters(uid) ON DELETE SET NULL,
                scene_uid       INTEGER REFERENCES scenes(uid) ON DELETE SET NULL,
                character_uid   INTEGER REFERENCES characters(uid) ON DELETE SET NULL,
                display_type    TEXT NOT NULL DEFAULT 'common'
                                CHECK (display_type IN ('common', 'option', 'stage', 'event', 'comment')),
                flow_type       TEXT NOT NULL DEFAULT 'next'
                                CHECK (flow_type IN ('next', 'choice', 'random', 'end')),
                default_text    TEXT NOT NULL,
                once            INTEGER NOT NULL DEFAULT 0 CHECK (once IN (0, 1)),
                visible_if      TEXT NOT NULL,
                enabled_if      TEXT NOT NULL,
                note            TEXT NOT NULL,
                color           TEXT NOT NULL,
                pos_x           REAL NOT NULL DEFAULT 0,
                pos_y           REAL NOT NULL DEFAULT 0,
                status          TEXT NOT NULL DEFAULT 'draft'
                                CHECK (status IN ('draft', 'review', 'pending', 'done'))
            );

            CREATE TABLE IF NOT EXISTS line_links (
                uid          INTEGER PRIMARY KEY CHECK (uid > 0),
                chapter_uid  INTEGER REFERENCES chapters(uid) ON DELETE SET NULL,
                scene_uid    INTEGER REFERENCES scenes(uid) ON DELETE SET NULL,
                from_line    INTEGER REFERENCES lines(uid) ON DELETE SET NULL,
                to_line      INTEGER REFERENCES lines(uid) ON DELETE SET NULL,
                seq          INTEGER NOT NULL CHECK (seq >= 1),
                label        TEXT NOT NULL,
                note         TEXT NOT NULL,
                style        TEXT NOT NULL DEFAULT 'solid'
                             CHECK (style IN ('solid', 'dashed', 'dotted')),
                UNIQUE (from_line, seq)
            );

            CREATE INDEX IF NOT EXISTS idx_scenes_chapter       ON scenes(chapter_uid);
            CREATE INDEX IF NOT EXISTS idx_scenes_entry         ON scenes(entry_line);
            CREATE INDEX IF NOT EXISTS idx_scene_links_chapter  ON scene_links(chapter_uid);
            CREATE INDEX IF NOT EXISTS idx_scene_links_from     ON scene_links(from_scene);
            CREATE INDEX IF NOT EXISTS idx_scene_links_to       ON scene_links(to_scene);

            CREATE INDEX IF NOT EXISTS idx_lines_chapter        ON lines(chapter_uid);
            CREATE INDEX IF NOT EXISTS idx_lines_scene          ON lines(scene_uid);
            CREATE INDEX IF NOT EXISTS idx_lines_character      ON lines(character_uid);
            -- CREATE INDEX IF NOT EXISTS idx_lines_visible        ON lines(visible_if);
            -- CREATE INDEX IF NOT EXISTS idx_lines_enabled        ON lines(enabled_if);
            CREATE INDEX IF NOT EXISTS idx_line_links_chapter   ON line_links(chapter_uid);
            CREATE INDEX IF NOT EXISTS idx_line_links_scene     ON line_links(scene_uid);
            CREATE INDEX IF NOT EXISTS idx_line_links_to        ON line_links(to_line);
            """;

        command.ExecuteNonQuery();
    }
    
    /// <summary>
    /// 验证数据库是否为项目数据库
    /// </summary>
    /// <param name="connection">SQLite 连接对象</param>
    /// <exception cref="InvalidOperationException">非项目数据库</exception>
    public static void ValidateDatabase(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA application_id;";

        object? result = command.ExecuteScalar();
        if (result is not long applicationId || applicationId != 0x59474E45)
        {
            throw new InvalidOperationException("非项目数据库。");
        }
    }
    
    /// <summary>
    /// 关闭项目前优化数据库。
    /// </summary>
    /// <remarks>
    /// 先截断 WAL，再执行 VACUUM 回收空间，最后执行 PRAGMA optimize 更新查询统计信息。
    /// </remarks>
    public static void OptimizeDatabase()
    {
        using SqliteConnection connection = OpenConnection(SqliteOpenMode.ReadWrite);
        using SqliteCommand command = connection.CreateCommand();

        command.CommandText =
            """
            PRAGMA wal_checkpoint(TRUNCATE); -- 把 WAL 内容合并回主库并截断 wal 文件
            VACUUM; -- 重建数据库文件以回收空间消除碎片
            PRAGMA optimize; -- 更新查询统计信息以优化查询计划
            """;

        command.ExecuteNonQuery();
    }
    
    /// <summary>
    /// 删除项目数据库文件及相关的 WAL、SHM、journal 文件
    /// </summary>
    /// <param name="databasePath">数据库文件路径</param>
    public static void DeleteDatabaseFiles(string databasePath)
    {
        SqliteConnection.ClearAllPools(); // 清除连接池，确保没有连接占用数据库文件
        File.Delete(databasePath);
        File.Delete($"{databasePath}-wal");
        File.Delete($"{databasePath}-shm");
        File.Delete($"{databasePath}-journal");
    }
}