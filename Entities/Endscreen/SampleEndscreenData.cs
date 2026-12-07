using System;
using System.Collections.Generic;
using System.Globalization;
using Celeste;
using Celeste.Mod.Meta;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;

namespace CorreWithCare.Entities.Endscreen;

public static class CheckScope
{
    public const int Chapter = 0;

    public const int Campaign = 1;
}

[exa.Credits("Xaphan for XaphanHelper Custom Endscreen Controller codes")]
public class SampleEndscreenData : IComparable<SampleEndscreenData>
{
    public const string DefaultAtlas = "EndScreens/CorreWithCare";

    public const float DefaultFrameRate = 6f;

    public string Atlas;

    public string Layers;

    public string Title;

    public bool ShowTitle;

    public string SubText1;

    public Color SubText1Color;

    public string SubText2;

    public Color SubText2Color;

    public string Music;

    public bool HideVanillaTimer;

    public float StartX;

    public float StartY;

    public float CenterX;

    public float CenterY;

    public float OffsetX;

    public float OffsetY;

    public float SlideDuration;

    public int RequiredTime;

    public bool ShowTime;

    public int RequiredStrawberries;

    public bool ShowStrawberries;

    public Color StrawberriesColor;

    public Color StrawberriesMaxColor;

    public int RequiredItemPercent;

    public bool ShowItemPercent;

    public Color ItemPercentColor;

    public Color ItemPercentMaxColor;

    public string RequiredFlags;

    public int RequirementsCheck;

    public int Priority;

    // 从实体属性读出整份配置。
    public static SampleEndscreenData FromEntityData(EntityData data)
    {
        return new SampleEndscreenData
        {
            Atlas = data.Attr("atlas", ""),
            Layers = data.Attr("layers", ""),
            Title = data.Attr("title", ""),
            ShowTitle = data.Bool("showTitle", true),
            SubText1 = data.Attr("subText1", ""),
            SubText1Color = data.PackColor("subText1Color", "FFFFFF").Parsed(),
            SubText2 = data.Attr("subText2", ""),
            SubText2Color = data.PackColor("subText2Color", "FFFFFF").Parsed(),
            Music = data.Attr("music", ""),
            HideVanillaTimer = data.Bool("hideVanillaTimer", false),
            StartX = data.Float("startX", 0f),
            StartY = data.Float("startY", 0f),
            CenterX = data.Float("centerX", 0f),
            CenterY = data.Float("centerY", 0f),
            OffsetX = data.Float("offsetX", 0f),
            OffsetY = data.Float("offsetY", 0f),
            SlideDuration = data.Float("slideDuration", 1.5f),
            RequiredTime = data.Int("requiredTime", 0),
            ShowTime = data.Bool("showTime", false),
            RequiredStrawberries = data.Int("requiredStrawberries", 0),
            ShowStrawberries = data.Bool("showStrawberries", false),
            StrawberriesColor = data.PackColor("strawberriesColor", "FFFFFF").Parsed(),
            StrawberriesMaxColor = data.PackColor("strawberriesMaxColor", "FFD700").Parsed(),
            RequiredItemPercent = data.Int("requiredItemPercent", 0),
            ShowItemPercent = data.Bool("showItemPercent", false),
            ItemPercentColor = data.PackColor("itemPercentColor", "FFFFFF").Parsed(),
            ItemPercentMaxColor = data.PackColor("itemPercentMaxColor", "FFD700").Parsed(),
            RequiredFlags = data.Attr("requiredFlags", ""),
            RequirementsCheck = data.Int("requirementsCheck", CheckScope.Chapter),
            Priority = data.Int("priority", 0)
        };
    }

    // 取图集目录（相对 Graphics/Atlases，去掉结尾斜杠）。
    public string GetAtlasPath()
    {
        string path = string.IsNullOrEmpty(Atlas) ? DefaultAtlas : Atlas.Trim();

        return path.TrimEnd('/');
    }

    // 拼装交给原版 CompleteRenderer 的图层数据
    // Check XaphanHelper for meta builder source codes
    public MapMetaCompleteScreen BuildMeta()
    {
        List<MapMetaCompleteScreenLayer> layers = ParseLayers(Layers);

        if (ShowTitle && !layers.Exists(layer => layer.Type == "ui"))
        {
            layers.Add(new MapMetaCompleteScreenLayer
            {
                Type = "ui"
            });
        }

        return new MapMetaCompleteScreen
        {
            Atlas = GetAtlasPath(),
            StartArray = new float[] { StartX, StartY },
            CenterArray = new float[] { CenterX, CenterY },
            OffsetArray = new float[] { OffsetX, OffsetY },
            Layers = layers.ToArray()
        };
    }

    // 判断当前是否满足这份配置的条件
    public bool Matches(Session session)
    {
        if (!string.IsNullOrEmpty(RequiredFlags) && !EndscreenStats.CheckFlags(session, RequiredFlags))
        {
            return false;
        }

        if (RequiredTime != 0 && EndscreenStats.GetTime(RequirementsCheck, session) / 10000 > (long)RequiredTime * 1000)
        {
            return false;
        }

        if (EndscreenStats.GetStrawberries(RequirementsCheck, session) < RequiredStrawberries)
        {
            return false;
        }

        if (EndscreenStats.GetItemPercent(RequirementsCheck, session) < RequiredItemPercent)
        {
            return false;
        }

        return true;
    }

    // 实体比较
    public int CompareTo(SampleEndscreenData other)
    {
        if (other == null)
        {
            return 1;
        }

        return Priority.CompareTo(other.Priority);
    }

    // 用'|'和';'，','进行三层分解
    public static List<MapMetaCompleteScreenLayer> ParseLayers(string raw)
    {
        List<MapMetaCompleteScreenLayer> layers = new();

        if (string.IsNullOrWhiteSpace(raw))
        {
            return layers;
        }

        foreach (string chunk in raw.Split('|'))
        {
            if (string.IsNullOrWhiteSpace(chunk))
            {
                continue;
            }

            MapMetaCompleteScreenLayer layer = new()
            {
                Type = "layer",
                Images = Array.Empty<string>(),
                PositionArray = new float[] { 0f, 0f },
                ScrollArray = new float[] { 0f, 0f },
                SpeedArray = new float[] { 0f, 0f },
                FrameRate = DefaultFrameRate,
                Alpha = 1f,
                Scale = 1f,
                Loop = true
            };

            string[] images = Array.Empty<string>();

            foreach (string pair in chunk.Split(';'))
            {
                int split = pair.IndexOf('=');

                if (split <= 0)
                {
                    continue;
                }

                string key = pair[..split].Trim().ToLowerInvariant();
                string value = pair[(split + 1)..].Trim();

                switch (key)
                {
                    case "type":
                        layer.Type = value == "ui" ? "ui" : "layer";
                        break;

                    case "img":
                        images = SplitImages(value);
                        break;

                    case "pos":
                        layer.PositionArray = ParseVector(value);
                        break;

                    case "scroll":
                        layer.ScrollArray = ParseVector(value);
                        break;

                    case "speed":
                        layer.SpeedArray = ParseVector(value);
                        break;

                    case "fps":
                        layer.FrameRate = ParseFloat(value, DefaultFrameRate);
                        break;

                    case "alpha":
                        layer.Alpha = ParseFloat(value, 1f);
                        break;

                    case "scale":
                        layer.Scale = ParseFloat(value, 1f);
                        break;

                    case "loop":
                        layer.Loop = value != "false" && value != "0";
                        break;
                }
            }

            layer.Images = images;

            if (images.Length == 0 && layer.Type != "ui")
            {
                continue;
            }

            layers.Add(layer);
        }

        return layers;
    }

    // 把逗号分隔的图片名拆成数组
    private static string[] SplitImages(string value)
    {
        List<string> images = new();

        foreach (string image in value.Split(','))
        {
            string name = image.Trim();

            if (name.Length > 0)
            {
                images.Add(name);
            }
        }

        return images.ToArray();
    }

    // 解析坐标
    private static float[] ParseVector(string value)
    {
        string[] parts = value.Split(',');
        float x = parts.Length > 0 ? ParseFloat(parts[0], 0f) : 0f;
        float y = parts.Length > 1 ? ParseFloat(parts[1], 0f) : 0f;

        return new float[] { x, y };
    }

    // 按不变文化解析浮点数，失败回退默认值。
    private static float ParseFloat(string value, float defaultValue)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result) ? result : defaultValue;
    }
}
