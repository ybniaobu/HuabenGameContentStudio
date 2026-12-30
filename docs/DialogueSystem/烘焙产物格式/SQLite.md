# SQLite 产物

文件：`narrative.db`，**一个库装所有章**。章节内容通过 `chapter_uid` 过滤加载，不为每章建一套表。

**TODO：实现 SQLite 烘焙和运行时时，修改字段和表结构以确保一致性**

## 键约定

SQLite 产物与 JSON 产物不同：**SQLite 继续使用 UID 作为存储层主键，业务 ID 作为唯一业务键**。

| 用途 | 使用的键 |
| :--- | :--- |
| 主要实体表的主键 | `uid INTEGER PRIMARY KEY` |
| 表间关系、外键、JOIN | 整数 UID 列，如 `chapter_uid`、`character_uid`、`entry_line`、`from_line`、`to_line` |
| 业务查询、对外展示 | 业务 `id`，如 `chapters.id`、`lines.id`，通过 `WHERE id = ?` 定位 |

- `uid` 是 64 位正整数，稳定不变，供外键约束和表间 JOIN 使用；`id` 可读、可编辑，并在对应表中保持唯一。
- 运行时 loader 读取 SQLite 后，仍以业务 ID 建立对外的查找索引，图边使用节点下标；游戏业务层不需要直接使用 `uid`。
- `line_links` 没有业务 ID，也不额外定义 `line_id`：每条边仍以 `uid` 作为主键，`seq` 表示同一起点的顺序。它和 JSON 中的有序出边数组表达的是同一组边。
- `project` 是以固定 `id = 1` 标识的单例表；第二批规则表 `variables`、`conditions` 分别以 `var_name`、`condition_id` 作为主键，不使用 UID。

也就是说：**外键和 JOIN 用 `uid`，对外按业务 `id` 查询。**

## 烘焙写入阶段

### 命名

| 表 | 名字 |
| :--- | :--- |
| 全局表 | `project`、`chapters`、`characters`、`variables`、`conditions`、`effects` |
| 章节内容表 | `scenes`、`lines`、`line_links`，全部共享，用 `chapter_uid` 分章 |

### 表结构

```sql
-- 项目
CREATE TABLE project (
    id              INTEGER PRIMARY KEY CHECK (id = 1),
    name            TEXT NOT NULL,
    author          TEXT NOT NULL DEFAULT '',
    version         TEXT NOT NULL DEFAULT '0.0.0',
    default_locale  TEXT NOT NULL,
    fallback_locale TEXT NOT NULL,
    output_format   TEXT NOT NULL CHECK (output_format IN ('json', 'sqlite', 'binary')),
    runtime_layout  TEXT NOT NULL CHECK (runtime_layout IN ('adjacency', 'csr')),
    binary_layout   TEXT NOT NULL CHECK (binary_layout IN ('edge_set', 'csr'))
);

-- locale 列表不进入运行时库，project 只保存 default_locale（工作语言）和 fallback_locale（回退语言）。
-- runtime_layout 只决定运行时加载后构建邻接表（adjacency）还是 CSR（csr），不改变本文件的表结构和键约定。

-- 全局资源
CREATE TABLE chapters (
    uid          INTEGER PRIMARY KEY CHECK (uid > 0), -- 64 位
    id           TEXT NOT NULL UNIQUE,
    title        TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(title))   -- {"zh_cn":"第一章 雨夜","en_us":"Chapter 1"}
);

CREATE TABLE characters (
    uid         INTEGER PRIMARY KEY CHECK (uid > 0), -- 64 位
    id          TEXT NOT NULL UNIQUE,
    name        TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(name)),   -- {"zh_cn":"琳","en_us":"Lin"}
    portrait    TEXT,
    type        TEXT NOT NULL DEFAULT 'npc'
                  CHECK (type IN ('player', 'main', 'supporting', 'npc', 'extra', 'narrator', 'system')),
    color       TEXT
);

-- variables / conditions / effects 属于第二批数据。
CREATE TABLE variables (
    var_name      TEXT NOT NULL PRIMARY KEY,
    type          TEXT NOT NULL CHECK (type IN ('int', 'bool', 'float')),
    default_value TEXT
);

CREATE TABLE conditions (
    condition_id TEXT NOT NULL PRIMARY KEY,
    expr         TEXT NOT NULL
);

CREATE TABLE effects (
    uid     INTEGER PRIMARY KEY CHECK (uid > 0), -- 64 位
    id      TEXT NOT NULL,                       -- 指令组 ID，同组多行
    seq     INTEGER NOT NULL CHECK (seq >= 1),
    op      TEXT NOT NULL
              CHECK (op IN ('var_add', 'var_set', 'flag_set', 'item_add', 'item_remove', 'unlock', 'audio', 'custom')),
    target  TEXT,
    value   TEXT,
    UNIQUE (id, seq)
);

-- 章节内容：line 先建，scene 的 entry_line 引用它
CREATE TABLE lines (
    uid           INTEGER PRIMARY KEY CHECK (uid > 0), -- 64 位
    id            TEXT NOT NULL UNIQUE,
    chapter_uid   INTEGER NOT NULL REFERENCES chapters(uid) ON DELETE CASCADE,
    display_type  TEXT NOT NULL
                    CHECK (display_type IN ('common', 'option', 'stage', 'event')),
    flow_type     TEXT NOT NULL
                    CHECK (flow_type IN ('next', 'choice', 'random', 'end')),
    character_uid INTEGER REFERENCES characters(uid) ON DELETE RESTRICT,
    texts         TEXT NOT NULL DEFAULT '{}' CHECK (json_valid(texts)),  -- 合并 default_text 与 line_locale，如 {"zh_cn":"你来了。","en_us":"You're here."}
    once          INTEGER NOT NULL DEFAULT 0 CHECK (once IN (0, 1)),
    visible_if    TEXT REFERENCES conditions(condition_id) ON DELETE RESTRICT,
    enabled_if    TEXT REFERENCES conditions(condition_id) ON DELETE RESTRICT
);

CREATE TABLE scenes (
    uid          INTEGER PRIMARY KEY CHECK (uid > 0), -- 64 位
    id           TEXT NOT NULL UNIQUE,
    chapter_uid  INTEGER NOT NULL REFERENCES chapters(uid) ON DELETE CASCADE,
    entry_line   INTEGER NOT NULL REFERENCES lines(uid) ON DELETE RESTRICT
);

CREATE TABLE line_links (
    uid          INTEGER PRIMARY KEY CHECK (uid > 0), -- 64 位
    chapter_uid  INTEGER NOT NULL REFERENCES chapters(uid) ON DELETE CASCADE,
    from_line    INTEGER NOT NULL REFERENCES lines(uid) ON DELETE CASCADE,
    to_line      INTEGER NOT NULL REFERENCES lines(uid) ON DELETE CASCADE,
    seq          INTEGER NOT NULL CHECK (seq >= 1),
    UNIQUE (from_line, seq)
);

-- 外键子表的列必须建索引
CREATE INDEX ix_lines_chapter      ON lines(chapter_uid);
CREATE INDEX ix_lines_character    ON lines(character_uid);
CREATE INDEX ix_lines_visible      ON lines(visible_if);
CREATE INDEX ix_lines_enabled      ON lines(enabled_if);
CREATE INDEX ix_scenes_chapter     ON scenes(chapter_uid);
CREATE INDEX ix_scenes_entry       ON scenes(entry_line);
CREATE INDEX ix_line_links_chapter ON line_links(chapter_uid);
CREATE INDEX ix_line_links_to      ON line_links(to_line);
```

`line_links` 的 `UNIQUE(from_line, seq)` 已自动生成 `from_line` 的索引，不需要再建。

`lines.texts` 是本地化 JSON，将工作语言 `default_text` 和非默认语言 `line_locale` 合并存储；键为 locale id，缺少翻译时回退 `fallback_locale`。需要按语言统计时，可以用 `json_extract`，或由应用层解析。SQLite 需启用 JSON1 扩展（现代 SQLite 默认自带）。

外键只保证 UID 存在，不保证 `scenes.entry_line` 和 `scene` 属于同一章，也不保证 `line_links` 两端属于同一章，bake 需要额外校验这些章节一致性。

### 写入连接

烘焙器使用可写连接创建表和导入数据：

```csharp
using var conn = new SqliteConnection("Data Source=narrative.db");
conn.Open();

conn.ExecuteNonQuery("""
PRAGMA foreign_keys = ON;
PRAGMA journal_mode = DELETE;
PRAGMA synchronous = NORMAL;
PRAGMA busy_timeout = 5000;
-- PRAGMA application_id = ...;
-- PRAGMA user_version = ...;
"""u8);
```

烘焙需要执行 `PRAGMA foreign_key_check;`。`application_id` 和 `user_version` 由烘焙器写入：

| PRAGMA | 用途 |
|---|---|
| `application_id` | 4 字节标记“这是叙事系统的 SQLite 产物”，打开陌生 db 时能识别 |
| `user_version` | 4 字节整数，保存 schema 版本；烘焙器写入，运行时校验 |

`user_version` 相当于把版本号写进库文件本身，不需要额外的 sidecar 文件。

### 写入后检查

```sql
PRAGMA integrity_check;            -- 页面级自检
PRAGMA foreign_key_check;          -- 外键自检，返回空表示没有悬空引用
ANALYZE;                           -- 导入大量数据后更新统计信息
```

最终产物应只有一个 `narrative.db`，打包时不需要携带 `-wal` / `-shm`。如果烘焙过程中临时使用过 WAL，必须先完成：

```sql
PRAGMA wal_checkpoint(TRUNCATE);
PRAGMA journal_mode = DELETE;
```

然后关闭连接、确认目录中没有 `-wal` / `-shm`，再做上面的检查。

长期运行的库可以用 `PRAGMA optimize;` 替代 `ANALYZE`——它只在统计信息过期时才真正干活。

### 外键约束

`foreign_keys` 属于连接级设置，烘焙写入阶段需要显式开启。外键约束只在烘焙写入阶段生效；游戏运行时只读，不需要开启。

| 约束 | 能不能建成外键 |
|---|---|
| `lines.character_uid` → `characters.uid` | ✅ 目标表固定 |
| `scenes.chapter_uid` → `chapters.uid` | ✅ |
| `scenes.entry_line` → `lines.uid` | ✅ |
| `lines.chapter_uid` → `chapters.uid` | ✅ |
| `line_links.chapter_uid` → `chapters.uid` | ✅ |
| `line_links.from_line` / `to_line` → `lines.uid` | ✅ 同章内容表 |

`scene_links` 不进入烘焙产物，因此没有 `scene_links` 外键。

还有一个 SQLite 的坑：**文本主键不隐含 `NOT NULL`**。`conditions.condition_id TEXT PRIMARY KEY`、`chapters.id TEXT UNIQUE` 这类文本键仍要显式写 `NOT NULL`；本文件的 `TEXT` 主键都已经写了。`INTEGER PRIMARY KEY` 是 rowid 别名，不需要额外写 `NOT NULL`。

`lines.visible_if` / `enabled_if` 引用 `conditions.condition_id`；`conditions` 表当前已经建好，所以这两列有外键保护。

### 不建议碰

| PRAGMA | 原因 |
|---|---|
| `locking_mode = EXCLUSIVE` | 省一点锁开销，但多进程访问会卡死 |
| `temp_store = MEMORY` | 查询不建临时表，无收益 |
| `secure_delete` | 给敏感数据用的，拖慢写入 |
| `journal_mode = MEMORY` / `OFF` | 烘焙写入阶段崩溃可能损坏库；最终产物也应为 `DELETE` |

## 游戏运行时

游戏运行时只读取烘焙后的产物，产物保持单一 `.db` 文件，不使用 WAL，也不开启外键。运行时只读，所有写入都应被拒绝。

### 打开数据库

```csharp
var conn = new SqliteConnection("Data Source=narrative.db;Mode=ReadOnly");
conn.Open();

conn.ExecuteNonQuery("""
PRAGMA query_only = ON;           -- 只读，误写直接报错
PRAGMA cache_size = -32000;       -- 约 32MB 页缓存，负数是 KiB
PRAGMA mmap_size = 268435456;     -- 256MB 内存映射，读多时更快
"""u8);
```

收口成一个入口，避免某处漏掉：

```csharp
public static class Db
{
    public static SqliteConnection OpenReadOnly(string path)
    {
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly
        };

        var conn = new SqliteConnection(builder.ConnectionString);
        conn.Open();
        conn.ExecuteNonQuery("""
        PRAGMA query_only = ON;
        PRAGMA cache_size = -32000;
        PRAGMA mmap_size = 268435456;
        """u8);
        return conn;
    }
}
```

### 元数据校验

运行时在打开数据库后检查：

```sql
PRAGMA application_id;
PRAGMA user_version;
```

`application_id` 用于确认文件是叙事系统的 SQLite 产物，`user_version` 用于确认 schema 版本兼容。

### 查询

**按章节加载内容：**

```sql
-- 先用章节业务 ID 定位存储层的 uid
SELECT uid FROM chapters WHERE id = 'ch01';

-- 再用 uid 过滤章节内容
SELECT * FROM scenes     WHERE chapter_uid = ?;
SELECT * FROM lines      WHERE chapter_uid = ?;
SELECT * FROM line_links WHERE chapter_uid = ?;
```

**某个 choice 节点的选项，按显示顺序：**

```sql
SELECT e.seq, e.to_line,
       json_extract(n.texts, '$.' || (SELECT default_locale FROM project WHERE id = 1)) AS label,
       n.once
FROM line_links e
JOIN lines n ON n.uid = e.to_line
WHERE e.from_line = (SELECT uid FROM lines WHERE id = 'ch01_s0001_l000005')
ORDER BY e.seq;
```

**没写工作语言文案的节点：**

```sql
SELECT id FROM lines
WHERE display_type IN ('common', 'option')
  AND (
    json_extract(texts, '$.' || (SELECT default_locale FROM project WHERE id = 1)) IS NULL
    OR json_extract(texts, '$.' || (SELECT default_locale FROM project WHERE id = 1)) = ''
  );
```

**分支最密的节点：**

```sql
SELECT from_line, COUNT(*) AS n
FROM line_links
GROUP BY from_line
ORDER BY n DESC
LIMIT 5;
```

**某一章的不可达节点：**

```sql
WITH RECURSIVE reach(uid) AS (
  SELECT entry_line FROM scenes
  WHERE chapter_uid = (SELECT uid FROM chapters WHERE id = 'ch01')
  UNION
  SELECT e.to_line FROM line_links e
  JOIN reach r ON e.from_line = r.uid
)
SELECT id FROM lines
WHERE chapter_uid = (SELECT uid FROM chapters WHERE id = 'ch01')
  AND uid NOT IN (SELECT uid FROM reach);
```

**某个语言还缺翻译的台词：**

```sql
SELECT l.id
FROM lines l
WHERE l.chapter_uid = (SELECT uid FROM chapters WHERE id = 'ch01')
  AND l.display_type IN ('common', 'option')
  AND (
    json_extract(l.texts, '$.en_us') IS NULL
    OR json_extract(l.texts, '$.en_us') = ''
  );
```

**列出所有表：**

```sql
SELECT name FROM sqlite_master
WHERE type = 'table' AND name NOT LIKE 'sqlite_%'
ORDER BY name;
```
