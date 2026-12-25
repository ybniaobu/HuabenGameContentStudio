# JSON 产物

| 文件 | 内容表 |
| :--- | :--- |
| `dialogue_global.json` | `project` `chapters` `characters` `variables` `conditions` `effects` |
| `dialogue_{chapter_id}.json` | `scenes` `lines` `line_links` |

JSON 产物的字段以 [对话数据结构.md](../对话数据结构.md) 为准，编辑器内部字段和 UID 不进入运行时，有些调试字段可能仍会保留。

## 结构

- 顶层是一个对象，内部按表划分。
- `chapters`、`characters`、`scenes`、`lines` 是对象列表，每个元素通过 `id` 字段保存**业务 ID**。
- `line_links` 是分组列表：每行用 `from_line` 保存起始台词业务 ID，用 `to_lines` 保存按显示顺序排列的目标台词业务 ID 数组。
- `variables`、`conditions`、`effects` 仍是对象，属于第二批数据，当前可输出空对象。

| 表 | 形式 | ID / 引用字段 |
| :---- | :---- | :---- |
| `chapters` | array | `id`，如 `ch01` |
| `characters` | array | `id`，如 `char0001` |
| `variables` | object | 待定（暂未实现） |
| `conditions` | object | 待定（暂未实现） |
| `effects` | object | 待定（暂未实现） |
| `scenes` | array | `id`，如 `ch01_s0001`，`entry_line` 引用 `lines` |
| `lines` | array | `id`，如 `ch01_s0001_l000001`，`character_id` 引用 `characters` |
| `line_links` | array | `from_line` / `to_lines` 引用 `lines` |

- 所有本地化字段统一为 `{locale_id: text}` 对象，工作语言也放在里面。运行时当前语言和回退语言由游戏层提供，`project.fallback_locale` 可作为默认配置。
- `project.locale` 不进入运行时产物，叙事系统只导出 `default_locale` 和 `fallback_locale`。

## 字段

### project

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `name` | string | 项目名称 |
| `author` | string | 项目开发者 |
| `version` | string | 项目版本 |
| `default_locale` | string | 工作语言，如 `zh_cn` |
| `fallback_locale` | string | 回退语言，如 `en_us` |
| `output_format` | string | `json` / `sqlite` / `binary` |
| `runtime_layout` | string | `adjacency` / `csr` |
| `binary_layout` | string | `edge_set` / `csr`，仅 `binary` 有效 |

### chapters

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `id` | string | 章节业务 ID |
| `title` | object | 所有语言标题，如 `{"zh_cn":"第一章 雨夜","en_us":"Chapter 1"}` |

### characters

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `id` | string | 角色业务 ID |
| `name` | object | 所有语言显示名，如 `{"zh_cn":"琳","en_us":"Lin"}` |
| `portrait` | string/null | 立绘资源地址 |
| `color` | string/null | 名字颜色，如 `#E8A0A0` |
| `type` | string | `player` / `main` / `supporting` / `npc` / `extra` / `narrator` / `system` |

### variables

> variables / conditions / effects 属于第二批数据，当前未实现时可以输出空对象。

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `type` | string | `int` / `bool` / `float` |
| `default` | number/boolean/null | 与 `type` 对应的默认值 |

### conditions

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `expr` | string | 受限 DSL 表达式 |

### effects

键是指令组的业务 ID，值是数组（第二批，当前可输出空对象），其中每个元素：

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `seq` | number | 组内执行顺序，从 1 开始 |
| `op` | string | `var_add` / `var_set` / `flag_set` / `item_add` / `item_remove` / `unlock` / `audio` / `custom` |
| `target` | string/null | 变量名、道具 ID、音效名等 |
| `value` | string/null | 操作值 |

### scenes

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `id` | string | 场景业务 ID |
| `entry_line` | string | 入口台词的业务 ID，如 `ch01_s0001_l000001` |

`scene_links` 是编辑器草图，不烘焙。

### lines

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `id` | string | 台词业务 ID |
| `character_id` | string/null | 引用 `characters` 的业务 ID，旁白可为 `null` |
| `display_type` | string | `common` / `option` / `stage` / `event`，`comment` 不烘焙 |
| `flow_type` | string | `next` / `choice` / `random` / `end`，`comment` 不烘焙|
| `texts` | object | 所有语言文本，如 `{"zh_cn":"你来了。","en_us":"You're here."}` |
| `once` | boolean | 是否只触发一次 |
| `visible_if` | string/null | 条件 ID，只适用于 option |
| `enabled_if` | string/null | 条件 ID，只适用于 option |

- `comment` 台词不烘焙，因此与 `comment` 台词相连的 `line_links` 也不输出。

### line_links

`line_links` 是按 `from_line` 升序排列的数组，只包含有出边的台词。每行：

| 字段 | 类型 | 说明 |
| :--- | :--- | :--- |
| `from_line` | string | 起始台词的业务 ID |
| `to_lines` | string[] | 目标台词的业务 ID 数组，按 `seq` 从 1 开始排列 |

- `to_lines` 从下标 0 开始，对应业务上的 `seq` 从 1 开始。

## 示例
### dialogue_global.json

```json
{
  "project": {
    "name": "雨夜",
    "author": "YGame Narrative Team",
    "version": "0.4.0",
    "default_locale": "zh_cn",
    "fallback_locale": "en_us",
    "output_format": "json",
    "runtime_layout": "adjacency",
    "binary_layout": "edge_set"
  },
  "chapters": [
    {
      "id": "ch01",
      "title": {
        "zh_cn": "第一章 雨夜",
        "en_us": "Chapter 1: Rainy Night"
      }
    }
  ],
  "characters": [
    {
      "id": "char0001",
      "name": {
        "zh_cn": "琳",
        "en_us": "Lin",
        "ja_jp": "リン"
      },
      "portrait": "portrait_lin",
      "color": "#E8A0A0",
      "type": "main"
    }
  ],
  "variables": {},
  "conditions": {
    "c_aff_lin_ge30": { "expr": "affection_lin >= 30" }
  },
  "effects": {
    "fx_open_door": [
      { "seq": 1, "op": "audio", "target": "sfx_door", "value": "1" }
    ]
  }
}
```

## dialogue_{chapter_id}.json

```json
{
  "chapter_id": "ch01",
  "scenes": [
    {
      "id": "ch01_s0001",
      "entry_line": "ch01_s0001_l000001"
    }
  ],
  "lines": [
    {
      "id": "ch01_s0001_l000001",
      "display_type": "common",
      "flow_type": "next",
      "character_id": null,
      "once": false,
      "visible_if": null,
      "enabled_if": null,
      "texts": {
        "zh_cn": "雨下了一整夜。",
        "en_us": "It rained all night."
      }
    },
    {
      "id": "ch01_s0001_l000002",
      "display_type": "common",
      "flow_type": "choice",
      "character_id": "char0001",
      "once": false,
      "visible_if": null,
      "enabled_if": null,
      "texts": {
        "zh_cn": "你来了。",
        "en_us": "You're here.",
        "ja_jp": "来たね。"
      }
    },
    {
      "id": "ch01_s0001_l000003",
      "display_type": "option",
      "flow_type": "next",
      "character_id": null,
      "once": false,
      "visible_if": "c_aff_lin_ge30",
      "enabled_if": null,
      "texts": {
        "zh_cn": "我一直在等你。",
        "en_us": "I've been waiting."
      }
    },
    {
      "id": "ch01_s0001_l000004",
      "display_type": "option",
      "flow_type": "next",
      "character_id": null,
      "once": false,
      "visible_if": null,
      "enabled_if": null,
      "texts": {
        "zh_cn": "你是谁？",
        "en_us": "Who are you?"
      }
    },
    {
      "id": "ch01_s0001_l000005",
      "display_type": "common",
      "flow_type": "end",
      "character_id": null,
      "once": false,
      "visible_if": null,
      "enabled_if": null,
      "texts": {
        "zh_cn": "结束。",
        "en_us": "The end."
      }
    }
  ],
  "line_links": [
    {
      "from_line": "ch01_s0001_l000001",
      "to_lines": ["ch01_s0001_l000002"]
    },
    {
      "from_line": "ch01_s0001_l000002",
      "to_lines": ["ch01_s0001_l000003", "ch01_s0001_l000004"]
    },
    {
      "from_line": "ch01_s0001_l000003",
      "to_lines": ["ch01_s0001_l000005"]
    },
    {
      "from_line": "ch01_s0001_l000004",
      "to_lines": ["ch01_s0001_l000005"]
    }
  ]
}
```
