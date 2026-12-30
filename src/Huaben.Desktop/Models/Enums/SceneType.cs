using System;

namespace Huaben.Desktop.Models;

public enum SceneType
{
    Main, // 主线
    Side, // 支线
    Bond, // 角色或羁绊
    Event, // 事件线
    Ambient, // 环境对话
    Passerby, // 路人或短对话
    Shop, // 商店
    Tutorial, // 教程
    Cutscene // 过场动画
}

public static class SceneTypeExtensions
{
    public static string ToStorageValue(this SceneType value)
    {
        return value switch
        {
            SceneType.Main => "main",
            SceneType.Side => "side",
            SceneType.Bond => "bond",
            SceneType.Event => "event",
            SceneType.Ambient => "ambient",
            SceneType.Passerby => "passerby",
            SceneType.Shop => "shop",
            SceneType.Tutorial => "tutorial",
            SceneType.Cutscene => "cutscene",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static string ToDisplayName(this SceneType value)
    {
        return value switch
        {
            SceneType.Main => "主线",
            SceneType.Side => "支线",
            SceneType.Bond => "羁绊",
            SceneType.Event => "事件",
            SceneType.Ambient => "环境",
            SceneType.Passerby => "路人",
            SceneType.Shop => "商店",
            SceneType.Tutorial => "教学",
            SceneType.Cutscene => "过场",
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
    }
    
    public static SceneType Parse(string value)
    {
        return value switch
        {
            "main" => SceneType.Main,
            "side" => SceneType.Side,
            "bond" => SceneType.Bond,
            "event" => SceneType.Event,
            "ambient" => SceneType.Ambient,
            "passerby" => SceneType.Passerby,
            "shop" => SceneType.Shop,
            "tutorial" => SceneType.Tutorial,
            "cutscene" => SceneType.Cutscene,
            _ => throw new InvalidOperationException($"无效的场景类型：{value}")
        };
    }
}
