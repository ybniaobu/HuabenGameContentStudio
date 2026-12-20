# Binary 产物格式

> 状态：设计草案 v0.2（2026-11-28）
> 相关文档：[对话系统总体设计.md](../对话系统总体设计.md) 第 11 节
> 用途：作为运行时直接加载的二进制格式，章节使用 CSR；不替代 JSON/SQLite 的数据交换与调试用途。

## 1. 概述

所有章节都打包进同一个 `story.bin`。

### 1.1 文件布局

```text
story.bin
├── Header
├── String Table
├── Global Section
├── Chapter Directory
└── Chapter Blobs（按章连续存放）
```

### 1.2 通用约定

- 统一使用小端序（little-endian）。
- 每个段从 4 字节边界开始；包含 `u64` 的条目从 8 字节边界开始。
- 每个条目按字段自然对齐；`u8` 后补 3 字节，保证后续 `u32` 和 `string_ref` 对齐。
- 数组之间用 0 填充到 4 字节边界；包含 `u64` 的数组填充到 8 字节边界。
- 所有字符串统一存入字符串表，各段只保存 `string_ref`（u32，字符串表内偏移）。
- 所有数组索引均从 0 开始。
- `0xFFFFFFFF` 用作空字符串引用或空索引的标记，读取时映射为 `null`。
- 读取端不要依赖 C# 的 `StructLayout` 默认布局，应按文档中的显式偏移读取。

## 2. Header（文件头）

| 偏移 | 类型 | 字段 | 说明 |
|---:|---|---|---|
| 0 | `u8[4]` | `magic` | `YNRB` |
| 4 | `u16` | `format_version` | 当前为 2 |
| 6 | `u16` | `schema_version` | 数据 schema 版本，当前为 2 |
| 8 | `u32` | `flags` | bit0 表示是否压缩，其余位保留 |
| 12 | `u32` | `crc32` | Header 之后至文件末尾数据的 CRC32 |
| 16 | `u32` | `string_table_offset` | 字符串表起始偏移 |
| 20 | `u32` | `string_table_size` | 字符串表字节数 |
| 24 | `u32` | `global_offset` | 全局段起始偏移 |
| 28 | `u32` | `global_size` | 全局段字节数 |
| 32 | `u32` | `chapter_directory_offset` | 章节目录起始偏移 |
| 36 | `u32` | `chapter_count` | 章节数 |
| 40 | `u32` | `uncompressed_size` | 压缩时解压后的字节数；未压缩时为 0 |

Header 固定为 44 字节。

## 3. String Table（字符串表）

```text
u32 string_count
entry[string_count]:
    u32 byte_length
    u8[byte_length] utf8
```

- 字符串不要求以 NUL 结尾。
- 允许重复；烘焙时可以按首次使用顺序去重，去重顺序必须稳定。
- `string_ref` 指向条目的起始位置，也就是 `byte_length` 字段的偏移。
- `string_ref` 是相对于字符串表起始的偏移。读取时先把 `0xFFFFFFFF` 当作 `null`；对非空引用，先校验 `4 <= string_ref` 且 `(u64)string_ref + 4 <= string_table_size`，再读取长度，并校验 `(u64)string_ref + 4 + byte_length <= string_table_size`。
- 字符串表保存文本、业务 ID 和语言 ID（locale id），不保存 UID。

## 4. Global Section（全局段）

```text
u32 project_field_count
entry[project_field_count]:
    string_ref key
    string_ref value

u32 global_text_count
entry[global_text_count]:
    u8 owner_kind          // 0 chapter title, 1 character name
    u8[3] padding
    u32 owner_index
    string_ref locale_id
    string_ref text

u32 chapter_count
entry[chapter_count]:
    u64 uid                // 64 位
    string_ref id
    u32 title_text_start
    u32 title_text_count

u32 character_count
entry[character_count]:
    u64 uid                // 64 位
    string_ref id
    u8 type                // 0 player, 1 main, 2 supporting, 3 npc, 4 extra, 5 narrator, 6 system
    u8[3] padding
    u32 name_text_start
    u32 name_text_count
    string_ref portrait
    string_ref color

u32 variable_count
entry[variable_count]:
    string_ref var_name
    u8 type                // 0 int, 1 bool, 2 float
    u8[3] padding
    string_ref default_value

u32 condition_count
entry[condition_count]:
    string_ref condition_id
    string_ref expr

u32 effect_count
entry[effect_count]:
    u64 uid                // 64 位
    string_ref id          // 指令组 ID
    u32 seq
    u8 op                  // 0 var_add, 1 var_set, 2 flag_set, 3 item_add,
                           // 4 item_remove, 5 unlock, 6 audio, 7 custom
    u8[3] padding
    string_ref target
    string_ref value
```

- Header 和 Global 段中的 `chapter_count` 必须一致。
- `global_texts` 保存章节标题和角色名的全部语言文本；`owner_kind` 区分标题和角色名，`owner_index` 指向对应数组中的下标。
- 文本条目直接保存 `locale_id`，不再维护单独的 locale 表。工作语言由 `project.default_locale` 决定，缺少翻译时回退到 `project.fallback_locale`。
- `title_text_count` 或 `name_text_count` 为 0 时，表示没有文本。
- `chapter` 不保存入口台词，入口位于 `scenes.entry_line`。
- `project` 使用 key/value 列表保存 `name`、`author`、`version`、`default_locale`、`fallback_locale`、`output_format`、`runtime_layout` 和 `binary_layout`。
- `project.locale` 不写入 Binary；运行时当前语言由游戏层提供。
- `variables`、`conditions`、`effects` 只保留运行时字段，`note`、`description` 等编辑器字段不写入。

## 5. Chapter Directory（章节目录）

```text
u32 count
entry[count]:
    u64 chapter_uid
    string_ref chapter_id
    u32 blob_offset
    u32 blob_size
```

- 按 `chapters.id` 升序排列。
- 运行时可以按 `chapter_id` 或 `chapter_uid` 查询目录，只加载需要的章节。

## 6. Chapter Blob（章节数据块）

```text
u64 chapter_uid
string_ref chapter_id
u32 scene_count
u32 line_count
u32 link_count
u32 text_count
```

### 6.1 Scenes（场景）

```text
entry[scene_count]:
    u64 uid
    string_ref id
    u32 entry_line_index      // lines 数组下标
```

- `entry_line_index` 必须指向本章 `lines` 数组中的台词。
- `scene_links` 是编辑器草图，不进入 Binary。

### 6.2 Lines（台词）

```text
entry[line_count]:
    u64 uid
    string_ref id
    u8 display_type           // 0 common, 1 option, 2 stage, 3 event
    u8 flow_type              // 0 next, 1 choice, 2 random, 3 end
    u16 flags                 // bit0 once
    u32 character_index       // 0xFFFFFFFF 表示旁白/空
    u32 text_start            // line_texts 起始下标
    u32 text_count
    string_ref visible_if
    string_ref enabled_if
```

- `comment` 节点不烘焙。
- `character_index` 指向 Global 段的 `characters` 数组；为 `0xFFFFFFFF` 时表示旁白或没有角色。
- `visible_if` 和 `enabled_if` 是 `conditions.condition_id`；没有条件时为 `0xFFFFFFFF`。
- `text_start` 和 `text_count` 指向 6.4 节的 `line_texts`；工作语言文本也包含在其中。

### 6.3 Line Links（台词连线，CSR）

```text
u32 row_ptr[line_count + 1]
u32 col_idx[link_count]
LinkMeta link_meta[link_count]:
    u64 uid
    u32 seq
    u32 reserved
```

- `row_ptr[i]` 到 `row_ptr[i+1]`（左闭右开）给出了第 `i` 条台词的后继在 `col_idx` 和 `link_meta` 中的范围。
- `col_idx` 保存目标台词的下标。
- 边先按 `from_line_index` 升序排列，再按 `seq` 升序排列。
- `once`、`visible_if` 和 `enabled_if` 已移到 `lines` 上，不再存在边里。
- `line_links` 的 `label`、`note` 是编辑器字段，不进入 Binary。

### 6.4 Line Texts（台词文本）

```text
entry[text_count]:
    u32 line_index
    string_ref locale_id
    string_ref text
```

- 按 `line_index` 升序排列；同一条台词内按 `locale_id` 排序。
- 语言 id 直接保存在 `locale_id` 字段中。
- 工作语言文本也在其中，不再单独保存 `default_text`。
- 缺失翻译不写入条目；运行时按 `fallback_locale` 回退。

## 7. 压缩

`flags` bit0：

- 0：不压缩。
- 1：Header 之外的内容使用 LZ4 block 压缩；Header 的 `uncompressed_size` 保存解压后的字节数。
- 首版可以不实现压缩，只保留该标志位。

## 8. CRC 与校验

- `crc32` 覆盖 Header 之后到文件末尾的全部字节，Header 本身不参与计算。
- 加载时按以下顺序校验：
  1. `magic == "YNRB"`
  2. `format_version == 2`
  3. `schema_version` 与运行时期望一致
  4. 所有偏移和长度都在文件范围内
  5. `string_ref` 在字符串表范围内
  6. `row_ptr[0] == 0`，`row_ptr` 单调不减，末项等于 `link_count`
  7. 每个 `col_idx` 的值小于 `line_count`；`line_index`、非空 `character_index` 和 `entry_line_index` 均在有效范围内
  8. 同一 `line_texts` 的 `(line_index, locale_id)` 不重复
- 任一项校验失败都直接抛错，不尝试修复。

## 9. 确定性

相同输入重复烘焙时，生成的 `story.bin` 必须逐字节一致。按以下规则排序和填充：

- 字符串按首次使用顺序去重。
- `chapters` 按 `id`，再按 `uid`。
- `characters` 按 `id`，再按 `uid`。
- `scenes` 按 `id`，再按 `uid`。
- `lines` 按 `uid`，再按 `id`。
- `line_links` 按 `from_line_index`、`seq`、`uid`。
- `line_texts` 按 `line_index`、`locale_id`。
- `global_texts` 按 `owner_kind`、`owner_index`、`locale_id`。
- `effects` 按 `id`、`seq`、`uid`。
- 所有填充字节写 0。

## 10. 运行时加载

```csharp
public sealed class DialogueBinary
{
    public DialogueDatabase Database { get; }
    public DialogueGraph LoadChapter(string chapterId);
}
```

- 启动时用 mmap 映射或完整读入 `story.bin`，并做一次校验。
- `DialogueGraph` 可以直接引用 `ReadOnlySpan<byte>` 上的数组视图，也可以拷贝为 `int[]` 或 `uint[]`。
- 章节按需加载：根据目录中的 offset 和 size 定位 blob，不解析其他章节。
- JSON/SQLite 加载器也返回同一个 `DialogueGraph`，Runner 不需要感知具体格式。

## 11. 与 JSON/SQLite 的对应

| Binary | JSON | SQLite |
|---|---|---|
| Global 段 | `narrative.json` | 全局表 |
| Chapter blob | `{chapter_id}.json` | 共享内容表按 `chapter_uid` 过滤 |
| `row_ptr` / `col_idx` | `line_links` 分组 | `line_links` |
| `line_texts` | `lines.texts` | `lines.texts` |
| `global_texts` | `chapters.title` / `characters.name` | `chapters.title` / `characters.name` |
| `effects` | `effects` | `effects` |

字段语义以 [叙事数据结构.md](../叙事数据结构.md) 为准；Binary 仅改变存储布局。
