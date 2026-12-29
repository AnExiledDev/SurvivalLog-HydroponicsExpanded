using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Show;
using HydroponicsExpanded.Core;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using UiText = UnityEngine.UI.Text;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// The icons over a Grow Rack: one for each different crop on it, with how many there are. They are part of the head
/// bar the game keeps over the rack, so they move, shrink and hide with its name. The game names only one crop there.
/// </summary>
internal sealed class RackIcons
{
    private const float Size = 26f;
    private const float Gap = 6f;

    // Under the game's prompt in the middle of the bar, and over its power icons.
    private const float Top = -18f;

    private readonly GameObject _root;

    private RackIcons(GameObject root, string shows)
    {
        _root = root;
        Shows = shows;
    }

    /// <summary>The crops these icons are for, to tell when they have to change.</summary>
    public string Shows { get; }

    /// <summary>Shows a rack's crops over it. Nothing changes when they are the same as last time and the bar is still there.</summary>
    public static void Show(PlantedRack rack)
    {
        var icons = CropIcons.Of(rack.Beds.Where(bed => bed.State is BedState.Growing or BedState.Mature or BedState.Withered).Select(bed => (bed.Plant.PlantConfigId, bed.Count, bed.Spots)));
        var shows = string.Join(";", icons);

        if (!rack.NeedsDrawing && shows == (rack.Icons is { } now && now._root != null ? now.Shows : "")) return;
        if (BarOver(rack.Id) is not { _RectTransform_k__BackingField: { } root } bar || root == null) return;
        if (rack.Icons is { } old && old.Shows == shows && old.IsOn(root)) return;

        Remove(rack);
        if (icons.Count > 0) rack.Icons = Make(bar, root, icons, shows);
    }

    public static void Remove(PlantedRack rack)
    {
        if (rack.Icons is { } icons && icons._root != null) Object.Destroy(icons._root);
        rack.Icons = null;
    }

    private bool IsOn(RectTransform bar) => _root != null && _root.transform.parent == bar;

    private static FurnitureHeadBar? BarOver(long id) =>
        GameSingleton.Existing<BattleShowWorld>()?._AgentModelManager?.GetAgentModelByLogicInstanceId(id)?._headBar_k__BackingField?.TryCast<FurnitureHeadBar>();

    private static RackIcons Make(FurnitureHeadBar bar, RectTransform parent, IReadOnlyList<CropIcon> icons, string shows)
    {
        var root = Node("GrowRackCrops", parent, new Vector2(0f, Top), 0f);

        try
        {
            var places = CropIcons.SetOut(icons.Count, Size, Gap);
            var font = bar._Text_Name_k__BackingField?.font;

            root.SetAsFirstSibling();

            for (var i = 0; i < icons.Count; i++)
            {
                if (PictureOf(icons[i].Crop) is not { } picture || picture == null) continue;

                var cell = Node("Crop", root, new Vector2(places[i].X, places[i].Y), Size);
                var image = cell.gameObject.AddComponent<Image>();

                image.sprite = picture;
                image.preserveAspect = true;
                image.raycastTarget = false;

                if (icons[i].Count > 1 && font != null) Count(cell, font, icons[i].Count);
            }

            return new RackIcons(root.gameObject, shows);
        }
        catch
        {
            Object.Destroy(root.gameObject);
            throw;
        }
    }

    private static void Count(RectTransform cell, Font font, int count)
    {
        var node = Node("Count", cell, new Vector2(3f, -5f), Size);
        var text = node.gameObject.AddComponent<UiText>();

        text.font = font;
        text.fontSize = 14;
        text.alignment = TextAnchor.LowerRight;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = "\u00d7" + count;
        node.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
    }

    /// <summary>The picture of what a crop gives, which is the one the game shows for it in the planting details.</summary>
    private static Sprite? PictureOf(int crop)
    {
        var crops = GameSingleton.Existing<ConfigManager>()?._Config_Plant_Dict;

        return crops != null && crops.ContainsKey(crop) && crops[crop].Gain is { Count: > 0 } gives ? FurnitureHeadBar.LoadStoreDropSprite(gives[0]) : null;
    }

    private static RectTransform Node(string name, Transform parent, Vector2 at, float size)
    {
        var node = new GameObject(name);
        var rect = node.AddComponent<RectTransform>();

        node.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = at;

        return rect;
    }
}
