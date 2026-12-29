using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using HydroponicsExpanded.Core;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// The Grow Rack's part of two of the game's windows. The planting window gets a count, so the player can sow part of
/// the rack and leave the rest for another crop. The details window gets arrows to go from crop to crop. The buttons
/// are drawn by page.js, which runs in the root document the game's pages sit in.
/// </summary>
internal static class RackPlantPages
{
    private const string Handle = "window.__slgrowrack";

    private static readonly PageWords Words = new(Handle + "Words", new[]
    {
        ("plants", Texts.Rack.Plants),
        ("uses", Texts.Rack.SpacesUsed),
        ("fewer", Texts.Rack.Fewer),
        ("more", Texts.Rack.More),
        ("crop", Texts.Rack.CropOf),
        ("last", Texts.Rack.LastCrop),
        ("next", Texts.Rack.NextCrop),
    });

    private static PatchKit? _hooks;
    private static WebPage? _page;
    private static Sowing? _sowing;
    private static long _detailsOf;
    private static bool _isCountShown;
    private static bool _areDetailsShown;

    /// <summary>The planting window that is open on a rack, and what the player asked for in it.</summary>
    private sealed class Sowing
    {
        public Sowing(State_Web_PlantPanel window, long rack)
        {
            Window = window;
            Rack = rack;
        }

        public State_Web_PlantPanel Window { get; }

        public long Rack { get; }

        public int Seed { get; set; } = -1;

        public int? Asked { get; set; }
    }

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _hooks = hooks;
        _page = new WebPage(typeof(RackPlantPages).Assembly, "HydroponicsExpanded.page.js", Handle, RackPageCommand.Prefix + "noscript", log)
        {
            Name = "Grow Rack windows",
            Words = Words.Script,
            ToolkitScripts = new[] { WebPage.Text },
        };
        PageInbox.Listen(RackPageCommand.Prefix, Take);

        hooks.Patch(typeof(RackPlantPages), typeof(Reducer_Web_PlantPanel), "RA_Open", prefix: nameof(BeforeOpen), finalizer: nameof(AfterOpen), consequence: "the planting window counts the whole Grow Rack");
        hooks.Patch(typeof(RackPlantPages), typeof(Reducer_Web_PlantPanel), "RecalcSelection", prefix: nameof(CountPlants), finalizer: nameof(PutBack), consequence: "a crop has to fill the rest of a Grow Rack");
    }

    public static void KeepInstalled(double now) => _page?.KeepInstalled(now);

    // ---- The planting window ----

    // The window reads how many spaces a planter has from its row, so the row says how many are free while it opens.
    private static void BeforeOpen(Ac_PlantPanel_Open __0, out RackPlantings.Scope? __state)
    {
        __state = null;

        try
        {
            _sowing = null;

            if (__0?.Data is { } data && RackPlantings.Of(data.FurnitureInstanceId) is { } rack) __state = RackPlantings.Enter(rack, rack.For(BedAction.OpenPlanting), rack.Free);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("opening the planting window of a Grow Rack", ex);
        }
    }

    private static void AfterOpen(RackPlantings.Scope? __state)
    {
        try
        {
            RackPlantings.Leave(__state);

            if (_sowing == null) ShowCount(null);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("opening the planting window of a Grow Rack", ex);
        }
    }

    /// <summary>What <see cref="CountPlants"/> changed on the window, for <see cref="PutBack"/>.</summary>
    private sealed record Counted(State_Web_PlantPanel Window, int Free);

    // The game asks for enough seeds to fill the spaces, so it is told only of the spaces this many plants take.
    private static void CountPlants(State_Web_PlantPanel __0, int __1, out Counted? __state)
    {
        __state = null;

        try
        {
            if (__0 == null || !RackPlantings.IsKnown(__0.FurnitureInstanceId)) return;

            if (_sowing == null || _sowing.Window.Pointer != __0.Pointer) _sowing = new Sowing(__0, __0.FurnitureInstanceId);

            if (_sowing.Seed != __1) (_sowing.Seed, _sowing.Asked) = (__1, null);

            var free = __0.Capacity.Value;

            if (__1 < 0 || __1 >= __0.Seeds.Count)
            {
                ShowCount(null);

                return;
            }

            var seed = __0.Seeds[__1];
            var size = seed.PlantSize.Value;
            var count = PlantCount.Of(_sowing.Asked, seed.OwnedCount.Value, size, free);

            if (count.Count == 0)
            {
                ShowCount(null);

                return;
            }

            __state = new Counted(__0, free);
            __0.Capacity.Value = count.Count * size;
            ShowCount(new { count = count.Count, most = count.Most, size, free });
        }
        catch (Exception ex)
        {
            _hooks?.Fail("counting the plants for a Grow Rack", ex);
        }
    }

    private static void PutBack(Counted? __state)
    {
        if (__state != null) __state.Window.Capacity.Value = __state.Free;
    }

    private static void ShowCount(object? view)
    {
        if (view == null && !_isCountShown) return;

        _isCountShown = view != null;
        _page?.Call($"planting({JsonSerializer.Serialize(view)})");
    }

    // ---- The details window ----

    /// <summary>The details window opened, on the rack with this id or on another planter.</summary>
    public static void DetailsOpened(long id)
    {
        _detailsOf = id;
        ShowDetails(false);
    }

    /// <summary>Tells the page which crop of how many it shows, and everything about it when the player went to another.</summary>
    private static void ShowDetails(bool hasTurned)
    {
        if (RackActions.DetailsOf(_detailsOf) is not { Count: > 1 } at)
        {
            if (_areDetailsShown) _page?.Call("details(null)");
            _areDetailsShown = false;

            return;
        }

        _areDetailsShown = true;
        _page?.Call($"details({JsonSerializer.Serialize(new { at = at.Shown + 1, count = at.Count, info = hasTurned ? Info() : null })})");
    }

    // The two messages the game sends its own page when the window opens.
    private static object? Info()
    {
        if (RackActions.ReadDetails(_detailsOf) is not { } data) return null;

        var problems = new List<object>();

        for (var i = 0; data.Anomalies != null && i < data.Anomalies.Count; i++)
        {
            var one = data.Anomalies[i];

            problems.Add(new { Index = i, iconKey = one.IconKey ?? "", label = one.Label ?? "", isDanger = one.IsDanger, remainSeconds = one.RemainSeconds });
        }

        return new
        {
            crop = new
            {
                containerName = data.ContainerName ?? "",
                plantName = data.PlantName ?? "",
                statusText = data.StatusText ?? "",
                isStalled = data.IsStalled,
                growthProgress = data.GrowthProgress,
                remainSeconds = data.RemainSeconds,
                effectiveTimeScale = data.EffectiveTimeScale,
                showEradicateBtn = data.ShowEradicateBtn,
            },
            problems,
        };
    }

    // ---- What the page asks for ----

    private static void Take(string message)
    {
        switch (RackPageCommand.Parse(message))
        {
            case RackPageCommand.NoScript:
                _page?.Install();
                break;
            case RackPageCommand.Sow { Count: var count } when _sowing is { Seed: >= 0 } sowing && RackPlantings.IsKnown(sowing.Rack):
                sowing.Asked = count;
                Reducer_Web_PlantPanel.RecalcSelection(sowing.Window, sowing.Seed, sowing.Window.SelectedFertIndex.Value);
                break;
            case RackPageCommand.Turn { By: var by }:
                RackActions.TurnDetails(_detailsOf, by);
                ShowDetails(true);
                break;
        }
    }
}
