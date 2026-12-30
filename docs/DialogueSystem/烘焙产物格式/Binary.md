# Binary 产物格式

> 状态：设计草案 v0.3（2026-12-30）
> 相关文档：[对话系统架构.md](../对话系统架构.md)、[对话数据结构.md](../对话数据结构.md)、[JSON.md](./JSON.md)、[SQLite.md](./SQLite.md)
> 用途：运行时直接加载的二进制格式。默认使用 `edge_set`（节点表 + 边集数组）；也可选择 `csr`，把同一组边预先存成 CSR。不替代 JSON/SQLite 的数据交换与调试用途。

## 1. 概述

所有章节都打包进同一个 `story.bin`。逻辑结构与其他烘焙产物一致，都是 **nodes + edges**（节点表 + 边集），Binary 只改变存储布局。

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

### 1.3 布局选择

`project.binary_layout` 决定 Binary 的边如何落盘，同时写入 Header 的 `binary_layout` 字段：

| 值 | 布局 | 说明 |
|---:|---|---|
| 0 | `edge_set` | **默认、推荐。** 章节数据块直接存节点数组和扁平边数组，运行时读取后构建邻接索引。 |
| 1 | `csr` | **可选优化。** 章节数据块直接存 CSR 的 `row_ptr` / `col_idx`，适合图非常大或加载构建索引已成为热点的场景。 |

- 两种布局表达的是同一组节点和边，业务语义、排序规则、运行时 `DialogueGraph` 完全一致。
- `csr` 是同一批边的预索引物理表示，不是新的逻辑模型；没有性能收益时统一使用 `edge_set`。
- Header 的 `binary_layout` 必须与 Global 段 `project.binary_layout` 一致。
- 本文后续章节默认描述 `edge_set`；仅在与 CSR 相关的位置单独说明。

## 2. Header（文件头）

| 偏移 | 类型 | 字段 | 说明 |
|---:|---|---|---|
| 0 | `u8[4]` | `magic` | `YNRB` |
| 4 | `u16` | `format_version` | 当前为 3 |
| 6 | `u16` | `schema_version` | 数据 schema 版本，当前为 2 |
| 8 | `u32` | `flags` | bit0 表示是否压缩，其余位保留 |
| 12 | `u32` | `crc32` | Header 之后至文件末尾数据的 CRC32 |
| 16 | `u32` | `string_table_offset` | 字符串表起始偏移 |
| 20 | `u32` | `string_table_size` | 字符串表字节数 |
| 24 | `u32` | `global_offset` | 全局段起始偏移 |
| 28 | `u32` | `global_size` | 全局段字节数 |
| 32 | `u32` | `chapter_directory_offset` | 章节目录起始偏移 |
| 36 | `u32` | `chapter_count` | 章节数 |
| 40 | `u32` | `binary_layout` | 0 = `edge_set`，1 = `csr` |
| 44 | `u32` | `uncompressed_size` | 压缩时解压后的字节数；未压缩时为 0 |

Header 固定为 48 字节。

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
- `project.binary_layout` 必须与 Header 的 `binary_layout` 一致：`edge_set` 对应 0，`csr` 对应 1。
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
u32 edge_count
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
- `text_start` 和 `text_count` 指向 6.5 节的 `line_texts`；工作语言文本也包含在其中。

### 6.3 Edges（边集，默认 `edge_set` 布局）

```text
entry[edge_count]:
    u64 uid
    u32 from_line_index
    u32 to_line_index
    u32 seq
    u32 reserved
```

- 章节的边集是一个扁平数组，每条边表示一条有向连接 `from_line_index -> to_line_index`；`edge_count` 就是本章边数，可以是 0。
- `uid` 保留编辑器/关系型产物中的稳定边 ID；运行时只使用起点、终点和顺序，可以不读取 `uid`。`reserved` 必须写 0。
- `from_line_index` 和 `to_line_index` 都是本章 `lines` 数组的 0 基下标，必须小于 `line_count`；不允许跨章节连线。
- `seq` 表示同一起点 `from_line_index` 下的出边顺序，从 1 开始连续递增，对应 JSON 中该起点 `to_lines` 数组的顺序（数组下标 0 对应 `seq = 1`）。
- 边按 `from_line_index` 升序、同一起点内按 `seq` 升序、再按 `uid` 升序排列。同一个起点的出边连续存放；没有出边的台词不写占位项。
- `once`、`visible_if` 和 `enabled_if` 已放在 `lines` 上，不存在边里。
- 编辑器的 `line_links.label`、`note` 不进入 Binary。
- `edge_set` 只负责存边，不规定运行时的邻接结构；加载后可以按需要构建 CSR、列表邻接表或其他索引。

### 6.4 可选布局：CSR（`binary_layout = 1`）

当 Header 的 `binary_layout == 1` 时，本章不写 6.3 节的边集，改为写下面三个数组；其他章节数据块结构不变：

```text
u32 row_ptr[line_count + 1]
u32 col_idx[edge_count]
LinkMeta link_meta[edge_count]:
    u64 uid
    u32 seq
    u32 reserved
```

- `row_ptr[i]` 到 `row_ptr[i + 1]`（左闭右开）给出第 `i` 条台词的后继在 `col_idx` 和 `link_meta` 中的范围。
- `col_idx` 保存目标台词下标；顺序规则与 6.3 节一致（先 `from_line_index`，再 `seq`，再 `uid`），因此 `link_meta` 的第 `k` 项与 `col_idx[k]` 是同一条边。
- CSR 只是可选预索引，不改变节点表、文本表或其他段；运行时也可以选择不存 CSR，由 `edge_set` 在加载时构建。
- 本文其余校验、确定性排序和运行时说明如无特别注明，同时适用于两种布局。

### 6.5 Line Texts（台词文本）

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
  2. `format_version == 3`
  3. `schema_version` 与运行时期望一致
  4. `binary_layout` 只能是 0（`edge_set`）或 1（`csr`），且与 `project.binary_layout` 一致
  5. 所有偏移和长度都在文件范围内；Header 和 Global 段的 `chapter_count` 一致
  6. `string_ref` 在字符串表范围内
  7. 边数据按布局校验：
     - `edge_set`：每个 `from_line_index`、`to_line_index` 都小于 `line_count`；整体按 `from_line_index` 升序，同一起点内 `seq` 从 1 开始连续递增；`reserved` 为 0；
     - `csr`：`row_ptr[0] == 0`，`row_ptr` 单调不减，末项等于 `edge_count`；每个 `col_idx` 的值小于 `line_count`；`link_meta` 的 `seq` 和排序规则与 `edge_set` 一致；
  8. `line_index`、非空 `character_index` 和 `entry_line_index` 均在有效范围内
  9. 同一 `line_texts` 的 `(line_index, locale_id)` 不重复
- 任一项校验失败都直接抛错，不尝试修复。

## 9. 确定性

相同输入重复烘焙时，生成的 `story.bin` 必须逐字节一致。按以下规则排序和填充：

- 字符串按首次使用顺序去重。
- `chapters` 按 `id`，再按 `uid`。
- `characters` 按 `id`，再按 `uid`。
- `scenes` 按 `id`，再按 `uid`。
- `lines` 按 `uid`，再按 `id`。
- `line_links`（`edge_set` 的边数组，或 `csr` 的 `col_idx` / `link_meta`）按 `from_line_index`、`seq`、`uid`。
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
- `edge_set` 加载：读取章节边集数组，校验后按 `from_line_index` 构建 CSR、列表邻接表或其他索引；运行时使用 CSR 并不要求文件也存成 CSR。
- `csr` 加载：`row_ptr` / `col_idx` 已经按起点分好组，`DialogueGraph` 可以直接引用 `ReadOnlySpan<byte>` 上的数组视图，也可以拷贝为 `int[]` 或 `uint[]`。
- 章节按需加载：根据目录中的 offset 和 size 定位 blob，不解析其他章节。
- JSON/SQLite 加载器也返回同一个 `DialogueGraph`，Runner 不需要感知具体格式，也不需要感知 Binary 使用 `edge_set` 还是 `csr`。

## 11. 与 JSON/SQLite 的对应

| Binary | JSON | SQLite |
|---|---|---|
| Global 段 | `dialogue_global.json` | 全局表 |
| Chapter blob | `dialogue_{chapter_id}.json` | 共享内容表按 `chapter_uid` 过滤 |
| `edges`（默认 `edge_set`） | `line_links` 的 `from_line` + `to_lines` 展平为有向边 | `line_links` |
| `row_ptr` / `col_idx`（可选 `csr`） | 同一份 `line_links` 按起点分组后的预索引形式 | 同一份 `line_links` 的预索引形式 |
| `line_texts` | `lines.texts` | `lines.texts` |
| `global_texts` | `chapters.title` / `characters.name` | `chapters.title` / `characters.name` |
| `effects` | `effects` | `effects` |

字段语义以 [对话数据结构.md](../对话数据结构.md) 为准；Binary 仅改变存储布局，`edge_set` 和可选的 `csr` 表达的是同一张图。
