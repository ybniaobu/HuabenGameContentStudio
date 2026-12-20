# 错误输入示例

故意写满错误的示例数据，用来验证 `YDialogueValidator` 的报错输出。  
结构以 [输入文本参照](../../输入文本参照) 为准。

```text
错误输入格式/
├── global/
│   ├── project.csv         项目字段、语言、格式错误
│   ├── characters.csv      重复 UID/ID、空值、非法 JSON、非法 type
│   ├── variables.csv       重复/空变量名、非法类型
│   ├── conditions.csv      重复/空条件、空表达式、非法表达式
│   └── effects.csv         重复 UID、重复 (id,seq)、非法 op/seq
└── chapter/
    ├── chapter01/          大多数台词/连线/本地化错误
    ├── chapter02/          没有 end 节点
    ├── chapter03/          id 与 chapter01 重复
    ├── chapter04/          lines.csv 只有表头
    ├── chapter05/          meta 标题/JSON/status 错误
    └── chapter06/          章节 UID 与 chapter01 重复
```

每个章节目录都使用：

```text
meta.csv
lines.csv
line_links.csv
line_locale.csv
scenes.csv
scene_links.csv
```

## 期望结果

**读取**：通过（文件都能读、列都在）。

**校验**：应报出以下问题，且尽量一次收集全部问题，而不是遇到第一个错误就停止。

### 全局

| 来源 | 问题 |
|---|---|
| `project.csv` | `name` 为空 |
| `project.csv` | `default_locale` 不在 `locale` 列表中：`fr_fr` |
| `project.csv` | `locale` 中 `id` 重复：`zh_cn` |
| `project.csv` | `output_format` 非法：`xml` |
| `project.csv` | `runtime_layout` 非法：`tree` |
| `project.csv` | `binary_layout` 非法：`packed` |
| `project.csv` | `create_time` 不是合法时间：`not-a-time` |
| `characters.csv` | `uid` 重复：`10001` |
| `characters.csv` | `id` 重复：`char_001_lin` |
| `characters.csv` | `uid` 为空 |
| `characters.csv` | `id` 为空 |
| `characters.csv` | `name` 为空：`char_004_noname` |
| `characters.csv` | `name_locale` 不是合法 JSON：`char_005_badlocale` |
| `characters.csv` | `type` 非法：`hero`、`villain` |
| `characters.csv` | 警告：`char_003_unused` 没有被任何台词使用 |
| `variables.csv` | `var_name` 重复：`affection_lin` |
| `variables.csv` | `var_name` 为空 |
| `variables.csv` | `type` 非法：`string` |
| `conditions.csv` | `condition_id` 重复：`c_aff_lin_ge30` |
| `conditions.csv` | `condition_id` 为空 |
| `conditions.csv` | `expr` 为空 |
| `conditions.csv` | `expr` 语法非法：`affection_lin >=` |
| `effects.csv` | `uid` 重复：`70001` |
| `effects.csv` | `(id, seq)` 重复：`fx_open / 2` |
| `effects.csv` | `id` 为空 |
| `effects.csv` | `seq` 小于 1 |
| `effects.csv` | `op` 非法：`teleport` |

### chapter01

| 来源 | 问题 |
|---|---|
| `lines.csv` | `display_type` 非法：`line` |
| `lines.csv` | `uid` 重复：`5002` |
| `lines.csv` | `uid` 为空 |
| `lines.csv` | `id` 为空 |
| `lines.csv` | `id` 重复：`ch01_l000001` |
| `lines.csv` | `id` 前缀不是 `ch01`：`ch02_l000008` |
| `lines.csv` | `scene_uid` 为空 |
| `lines.csv` | `flow_type` 非法：`branch` |
| `lines.csv` | `character_uid` 不存在：`9999` |
| `lines.csv` | `option` 的 `default_text` 为空 |
| `lines.csv` | `common` 的 `default_text` 为空 |
| `lines.csv` | `end` 节点仍有出边：`5007` |
| `lines.csv` | `visible_if` 不存在：`c_missing` |
| `lines.csv` | `visible_if` / `enabled_if` 都不存在：`c_missing2`、`c_missing3` |
| `lines.csv` | `once` 不是布尔值：`MAYBE` |
| `lines.csv` | `choice` 只有一条出边：`5012` |
| `lines.csv` | `random` 只有一条出边：`5013` |
| `lines.csv` | `next` 有两条出边：`5014` |
| `line_links.csv` | `to_line` 不存在：`9999` |
| `line_links.csv` | `from_line` 不存在：`9999` |
| `line_links.csv` | 同一起点 `seq` 重复：`5001 / 1` |
| `line_links.csv` | 同一目标重复：`5001 -> 5002` |
| `line_links.csv` | 边 `uid` 重复：`7001` |
| `line_links.csv` | 自连接：`5001 -> 5001` |
| `line_links.csv` | `seq` 小于 1 |
| `line_locale.csv` | `line_uid` 不存在：`9999` |
| `line_locale.csv` | `(line_uid, locale_id)` 重复：`5001 / en_us` |
| `line_locale.csv` | 警告：`5011` 缺少 `en_us` |
| `line_locale.csv` | 警告：`5006` 缺少 `en_us` |

### 其他章节

| 来源 | 问题 |
|---|---|
| `chapter02/lines.csv` | 没有 `flow_type=end` 的节点 |
| `chapter03/meta.csv` | 章节 `id` 重复：`ch01` |
| `chapter04/lines.csv` | 章节没有任何台词 |
| `chapter05/meta.csv` | `title` 为空 |
| `chapter05/meta.csv` | `title_locale` 不是合法 JSON：`{bad json}` |
| `chapter05/meta.csv` | `status` 非法：`unknown` |
| `chapter05/meta.csv` | `updated_at` 不是合法时间：`非法时间` |
| `chapter06/meta.csv` | 章节 `uid` 重复：`1001` |

## 说明

`chapter01` 故意同时包含多类错误，用于验证校验器能否收集全部诊断。  
`chapter02` 到 `chapter06` 各自只保留一类章节级问题，方便单独定位。

所有 CSV 仍然保持可读取、表头完整；错误由校验器发现，而不是读取阶段失败。
