using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using HydroponicsExpanded.Core;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HydroponicsExpanded.Adapters;

/// <summary>
/// The Grow Rack's model. Every part an upgrade can add is on it from the start, and each placed rack shows the ones it
/// has. While a rack has power its fan, pump, mixer, sprinklers and weeding arms move and its lamps are lit.
/// </summary>
internal static class RackModel
{
    private const string BodyName = "GrowRack";
    private const string SpotName = "Spot_";
    private const string LightPrefix = "RackLight";
    private const string ParkedName = "GrowRack_FreeSpots";
    private const string IfMissed = "a Grow Rack may not show its upgrades or its plants the right way";

    // Lamps on the steps of the lights upgrade: warm bars, then pink panels.
    private static readonly Color WarmLight = new(1f, 0.83f, 0.6f);
    private static readonly Color PinkLight = new(1f, 0.5f, 0.88f);

    private static Action<string> _logError = _ => { };

    /// <summary>The racks in the world. Exiled's Toolkit shows their parts and turns their lights off without power.</summary>
    public static readonly UpgradeModel Placed = new(Rack.SetId, BodyName)
    {
        Switched = RackParts.Switched.Concat(RackParts.Layers.SelectMany(layer => new[] { LightName(1, layer), LightName(2, layer) })).ToArray(),
        IsShown = (part, levels) => Rack.IsShown(part.StartsWith(LightPrefix, StringComparison.Ordinal) ? "Lamp" + part[LightPrefix.Length..] : part, levels),
        SizeOf = levels => $"{Rack.LayerCount(levels)} layers{(levels[Rack.Lights] > 0 ? ", lamps" : "")}",
        KeepsColliders = name => name == ParkedName || name.StartsWith(StationModel.PlantSpotsPrefix, StringComparison.Ordinal),
        InView = "Bed_1",
        Create = (rack, body) => new PlacedRack(rack, body),
        WhileLit = Pulse,
        Failed = ex => _logError($"the Grow Rack's model stopped following its upgrades: {ex}"),
    };

    private static Task<Model>? _reading;
    private static float _nutrient;
    private static bool _isDrawing;

    public static void Apply(PatchKit hooks, Action<string> logError)
    {
        _logError = logError;
        _reading = Task.Run(() => Glb.Read(StationModel.Resource(Rack.Kind.ModelFile), RackParts.Split));

        Placed.Apply(hooks, IfMissed);
        hooks.Patch(typeof(RackModel), typeof(AgentModel), "OnPlantCreateVisual", new[] { typeof(string), typeof(int) }, prefix: nameof(SetSpots), postfix: nameof(FitPlants), consequence: IfMissed);
        hooks.Patch(typeof(RackModel), typeof(AgentModel), "ClearPlantModels", prefix: nameof(ResizePlants), consequence: IfMissed);
        hooks.Patch(typeof(RackModel), typeof(AgentModel), "ApplyMatureGlowToPlants", prefix: nameof(KeepGlow), consequence: IfMissed);
    }

    /// <summary>The model file, read in the background since the mod loaded.</summary>
    public static Model Read() => (_reading ??= Task.Run(() => Glb.Read(StationModel.Resource(Rack.Kind.ModelFile), RackParts.Split))).GetAwaiter().GetResult();

    // ---- The prefab ----

    public static void Build(GameObject copy, Model model, Action<string> log)
    {
        var root = copy.transform;
        var (stock, layer, watering, kept) = StationModel.Strip(copy);
        var pictures = new Dictionary<int, Texture2D>();
        var materials = model.Materials.Select(source => MakeMaterial(stock, source, model, pictures)).ToArray();
        var scale = root.lossyScale;
        var body = new GameObject(BodyName) { layer = layer };

        body.transform.SetParent(root, false);
        // Turned before anything is placed on it, so the spots, lamps, moving parts and collider all come out turned with it.
        body.transform.localRotation = Quaternion.Euler(0f, Facing.Yaw, 0f);
        body.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        var made = new List<MeshRenderer>();
        var holders = StationModel.Pivots(body.transform, model, layer);

        foreach (var part in model.Parts)
            for (var i = 0; i < part.Meshes.Count; i++)
            {
                var mesh = part.Meshes[i];

                made.Add(StationModel.MakeMesh(holders[part.Name], $"{part.Name}_mesh{i}", mesh, materials[mesh.Material], layer, model.Materials[mesh.Material].Normals != null));
            }

        MakeSpots(root, body.transform, layer);
        HangLights(copy, body.transform, model, watering, log);

        if (copy.GetComponent<ModelAnimator>() is { } animator) StationModel.SetRenderers(animator, made.Concat(kept));

        // A copy the game shows before the mod gets to it looks like the rack as it is bought.
        var bought = RackUpgrades.NoUpgrades;

        foreach (var part in RackParts.Switched)
            if (bought != null && !Rack.IsShown(part, bought)) holders[part].gameObject.SetActive(false);

        foreach (var tier in RackParts.Layers)
        {
            holders[RackParts.Weed + tier].gameObject.SetActive(false);

            for (var frame = 0; frame < RackMotion.SprayFrames; frame++) holders[RackParts.Spray(frame, tier)].gameObject.SetActive(false);
        }

        // The rack comes in one colour.
        if (copy.GetComponent<FurnitureDyePalette>() is { } palette)
        {
            palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(0);
            palette.Targets = new Il2CppReferenceArray<Renderer>(0);
        }

        Placed.Measure(copy, body.transform, Sizes(model));
        log($"Grow Rack model built: {model.TriangleCount} triangles over every upgrade, {made.Count} meshes, {pictures.Count} pictures");
    }

    /// <summary>The box around a rack of each height, with the lamps and without. A single layer with no lamps is last, since the prefab keeps that size.</summary>
    private static IEnumerable<(UpgradeLevels Levels, Vector3 Low, Vector3 High)> Sizes(Model model)
    {
        var (min, max) = model.Bounds();
        var set = RackUpgrades.Upgrades ?? throw new InvalidOperationException("the rack's upgrades are not set up yet");

        foreach (var layers in RackParts.Layers.Reverse())
            foreach (var hasLamps in new[] { true, false })
            {
                var levels = set.With(new[] { new KeyValuePair<string, int>(Rack.Layers, layers - 1), new KeyValuePair<string, int>(Rack.Lights, hasLamps ? 1 : 0) });
                var top = Math.Max(RackParts.Height(model, levels), RackParts.Spots[(layers - 1) * Rack.SpacesPerLayer].Y + RackParts.CropRoom);

                yield return (levels, StationModel.Unity(min), new Vector3(max.X, top, max.Z));
            }
    }

    /// <summary>
    /// The game plants on the children of the first PlantPos group and spreads the plants evenly over them, so the group
    /// holds only the spots in use. The rest wait beside it.
    /// </summary>
    private static void MakeSpots(Transform root, Transform body, int layer)
    {
        var group = PlantGroup(root) ?? throw new InvalidOperationException("the stock prefab has no plant spots");

        for (var c = group.childCount - 1; c >= 0; c--) Object.DestroyImmediate(group.GetChild(c).gameObject);

        var parked = new GameObject(ParkedName) { layer = layer };

        parked.transform.SetParent(root, false);

        for (var i = 0; i < RackParts.Spots.Count; i++)
        {
            var spot = new GameObject(SpotName + i) { layer = layer };

            spot.transform.SetParent(i < Rack.SpacesPerLayer ? group : parked.transform, false);
            spot.transform.position = body.TransformPoint(StationModel.Unity(RackParts.Spots[i]));
        }
    }

    private static Transform? PlantGroup(Transform root)
    {
        for (var g = 0; g < root.childCount; g++)
            if (root.GetChild(g) is { } child && child.name.StartsWith(StationModel.PlantSpotsPrefix, StringComparison.Ordinal)) return child;

        return null;
    }

    /// <summary>One of the stock prefab's lights goes under the lamp of every layer. The others and their beams go.</summary>
    private static void HangLights(GameObject copy, Transform body, Model model, Transform? watering, Action<string> log)
    {
        var root = copy.transform;
        var all = root.GetComponentsInChildren<Transform>(true);
        var plantLight = all.FirstOrDefault(part => part.name == StationModel.PlantLightName);

        if (plantLight == null)
        {
            plantLight = new GameObject(StationModel.PlantLightName).transform;
            plantLight.SetParent(root, false);
        }

        var sources = all.Where(part => !StationModel.IsUnder(part, watering) && Lamps.IsSource(part.GetComponents<Component>().Select(one => one.GetIl2CppType().FullName))).ToList();
        var stock = sources.Select(part => part.GetComponent<Light>()).FirstOrDefault(light => light != null);

        if (stock == null) log("the stock prefab has no light, so the Grow Rack's lamps glow but don't light the room");
        else
        {
            log($"the Grow Rack's lamps use {stock.name}: {stock.type}, range {stock.range:0.0}, intensity {stock.intensity:0.0}");

            foreach (var layer in RackParts.Layers)
                foreach (var kind in new[] { 1, 2 })
                {
                    if (RackParts.Lamp(model, $"Lamp{kind}_{layer}") is not { } lamp) continue;

                    var made = new GameObject(LightName(kind, layer));

                    made.transform.SetParent(plantLight, false);
                    made.transform.position = body.TransformPoint(StationModel.Unity(new System.Numerics.Vector3((lamp.Min.X + lamp.Max.X) / 2f, lamp.Min.Y - 0.05f, (lamp.Min.Z + lamp.Max.Z) / 2f)));
                    made.transform.rotation = Quaternion.LookRotation(Vector3.down);

                    var light = made.AddComponent<Light>();

                    light.type = UnityEngine.LightType.Spot;
                    light.spotAngle = 140f;
                    light.range = Math.Min(stock.range, 2.5f);
                    light.intensity = stock.intensity;
                    light.color = kind == 1 ? WarmLight : PinkLight;
                    light.cullingMask = stock.cullingMask;
                    light.renderingLayerMask = stock.renderingLayerMask;
                    light.shadows = LightShadows.None;
                    made.SetActive(false);
                }
        }

        foreach (var source in sources)
        {
            if (!StationModel.IsUnder(plantLight, source))
            {
                Object.DestroyImmediate(source.gameObject);

                continue;
            }

            // The game switches this one with the power, so it stays, unlit.
            foreach (var part in source.GetComponents<Behaviour>()) part.enabled = false;
        }
    }

    private static string LightName(int kind, int layer) => $"{LightPrefix}{kind}_{layer}";

    // ---- Materials ----

    private static Material MakeMaterial(Material stock, ModelMaterial source, Model model, Dictionary<int, Texture2D> pictures)
    {
        var colour = source.Image is int image ? Picture(image, isColour: true) : Texture2D.whiteTexture;
        Material material;

        if (source.Surface is int surface && source.Normals is int normals)
        {
            // The game's furniture keeps metal, gloss and shading in one picture, and so do ours.
            material = new Material(stock) { name = BodyName + "_" + source.Name };

            foreach (var (map, picture) in new[] { ("_BaseMap", colour), ("_MainTex", colour), ("_MetallicGlossMap", Picture(surface)), ("_OcclusionMap", Picture(surface)), ("_BumpMap", Picture(normals, isNormals: true)) })
            {
                if (!material.HasProperty(map)) continue;

                material.SetTexture(map, picture);
                material.SetTextureScale(map, Vector2.one);
                material.SetTextureOffset(map, Vector2.zero);
            }

            foreach (var keyword in new[] { "_METALLICSPECGLOSSMAP", "_NORMALMAP", "_OCCLUSIONMAP" }) material.EnableKeyword(keyword);

            var tint = new Color(source.BaseColor.X, source.BaseColor.Y, source.BaseColor.Z, 1f).gamma;

            foreach (var name in new[] { "_BaseColor", "_Color" })
                if (material.HasProperty(name)) material.SetColor(name, tint);
        }
        else material = StationModel.MakeMaterial(stock, source, colour);

        // Unity throws away what nothing in the world uses, and a rack may come later.
        material.hideFlags = HideFlags.DontUnloadUnusedAsset;

        if (source.Glow is int glow) material.SetTexture("_EmissionMap", Picture(glow, isColour: true));

        if (RackParts.Glowing.Contains(source.Name) && material.HasProperty("_EmissionColor"))
            Placed.AddGlow(source.Name, material, RackMotion.Glow(source.Name, hasPower: true, 0f), RackMotion.Glow(source.Name, hasPower: false, 0f));

        return material;

        Texture2D Picture(int index, bool isColour = false, bool isNormals = false)
        {
            if (pictures.TryGetValue(index, out var known)) return known;

            // DXT1 keeps a picture at an eighth of its size. Normals stay unpacked, because packing shows in the shine.
            var texture = new Texture2D(4, 4, isNormals ? TextureFormat.RGB24 : TextureFormat.DXT1, true, !isColour)
            {
                name = $"{BodyName}_{source.Name}_{index}",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };

            if (!ImageConversion.LoadImage(texture, new Il2CppStructArray<byte>(model.Images[index]), true)) throw new FormatException($"picture {index} of the Grow Rack could not be read");

            return pictures[index] = texture;
        }
    }

    private static PlantComponent? PlantOf(AgentModel model) =>
        GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(model.logicInstanceId) is { } agent ? AgentTools.GetAgentComponent<PlantComponent>(agent) : null;

    // ---- Plants ----

    /// <summary>
    /// Draws every crop on a rack. The game draws one crop on a planter, so it is asked once for each crop, with only
    /// that crop's spots to plant on and an empty list of plants. The lists are put together again at the end, so the
    /// game clears all of them when it clears the rack.
    /// </summary>
    public static void DrawPlants(AgentModel model, IReadOnlyList<DrawnPlants> plants)
    {
        if (!Placed.IsBuilt) return;

        Placed.Try(() =>
        {
            _isDrawing = true;

            try
            {
                model.ApplyMatureGlowToPlants(false);
                model._isMatureReady = false;
                model.ClearPlantModels();

                if (Placed.PieceOf(model) is not PlacedRack { Group: { } group, Parked: { } parked } rack)
                {
                    // The game shows its own planter here, which has room for one crop.
                    if (plants.Count > 0) DrawOne(model, plants[0]);

                    return;
                }

                var all = new Il2CppSystem.Collections.Generic.List<GameObject>();
                var anchors = new Il2CppSystem.Collections.Generic.List<GameObject>();

                try
                {
                    foreach (var one in plants)
                    {
                        Park(group, parked);

                        for (var i = 0; i < rack.Spots.Length; i++)
                            if ((one.Spots & (1 << i)) != 0) rack.Spots[i].SetParent(group, true);

                        model._plantModels = new Il2CppSystem.Collections.Generic.List<GameObject>();
                        model._dynamicAnchors = new Il2CppSystem.Collections.Generic.List<GameObject>();
                        DrawOne(model, one);

                        for (var i = 0; i < model._plantModels.Count; i++) all.Add(model._plantModels[i]);
                        for (var i = 0; i < model._dynamicAnchors.Count; i++) anchors.Add(model._dynamicAnchors[i]);
                    }
                }
                finally
                {
                    model._plantModels = all;
                    model._dynamicAnchors = anchors;
                    model._isMatureReady = plants.Any(one => one.IsRipe);
                }
            }
            finally
            {
                _isDrawing = false;
            }
        });

        static void DrawOne(AgentModel model, DrawnPlants one)
        {
            model._isMatureReady = one.IsRipe;
            model.OnPlantCreateVisual(one.Path, one.Count);
        }
    }

    // The game's anchors from the last crop are only gone at the end of the frame, and it would count them.
    private static void Park(Transform group, Transform parked)
    {
        for (var c = group.childCount - 1; c >= 0; c--) group.GetChild(c).SetParent(parked, true);
    }

    /// <summary>A rack that is planted on is drawn on the next frame with all its crops, so the drawing the game does is skipped.</summary>
    private static bool IsOurs(AgentModel model)
    {
        if (_isDrawing || !RackPlantings.IsKnown(model.logicInstanceId)) return false;

        RackPlantings.Redraw(model.logicInstanceId);

        return true;
    }

    private static bool KeepGlow(AgentModel __instance) => !IsOurs(__instance);

    /// <summary>Leaves only the spots the plants fill, so they stand on the lowest layers first. For a rack nothing follows yet, like one in a preview.</summary>
    private static bool SetSpots(AgentModel __instance, string __0, int __1)
    {
        if (!Placed.IsBuilt || _isDrawing) return true;
        if (IsOurs(__instance)) return false;
        if (string.IsNullOrEmpty(__0)) return true;

        Placed.Try(() =>
        {
            if (Placed.PieceOf(__instance) is not PlacedRack { Levels: { } levels, Group: { } group, Parked: { } parked } rack) return;

            var used = RackParts.SpotsUsed(__1, CropSize(__instance, __0), Rack.Capacity(levels));

            Park(group, parked);

            for (var i = 0; i < used && i < rack.Spots.Length; i++) rack.Spots[i].SetParent(group, true);
        });

        return true;
    }

    private static int CropSize(AgentModel model, string path)
    {
        var crops = GameSingleton.Existing<ConfigManager>()?._Config_Plant_Dict;

        if (crops == null) return 1;

        if (PlantOf(model) is { } plant && crops.ContainsKey(plant.PlantConfigId)) return crops[plant.PlantConfigId].Size;

        foreach (var pair in crops)
            if (pair.Value is { } crop && (crop.Modle1 == path || crop.Modle2 == path || crop.Modle3 == path || crop.Modle4 == path || crop.Modle5 == path)) return crop.Size;

        return 1;
    }

    /// <summary>Draws tall crops smaller, so they fit between the layers.</summary>
    private static void FitPlants(AgentModel __instance)
    {
        // The game drew nothing when its drawing was skipped.
        if (!Placed.IsBuilt || (!_isDrawing && RackPlantings.IsKnown(__instance.logicInstanceId))) return;

        Placed.Try(() =>
        {
            if (Placed.PieceOf(__instance) is not PlacedRack rack || __instance._plantModels is not { } plants) return;

            for (var i = 0; i < plants.Count; i++)
            {
                var plant = plants[i];

                if (plant == null) continue;

                var at = plant.transform;
                var scale = RackParts.CropScale(HeightOf(plant));

                if (scale >= 1f) continue;

                rack.Resized.Add((at, at.localScale));
                at.localScale *= scale;
            }
        });
    }

    private static float HeightOf(GameObject plant)
    {
        var foot = plant.transform.position.y;
        var top = foot;

        foreach (var renderer in plant.GetComponentsInChildren<Renderer>(true))
        {
            // Drifting pollen and the like is not part of its height.
            if (renderer.TryCast<MeshRenderer>() == null && renderer.TryCast<SkinnedMeshRenderer>() == null) continue;

            var box = renderer.localBounds;

            for (var i = 0; i < 8; i++)
                top = Math.Max(top, renderer.transform.TransformPoint(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).y);
        }

        return top - foot;
    }

    /// <summary>The plants go back to be used by other pots, so they get their own size back first.</summary>
    private static void ResizePlants(AgentModel __instance)
    {
        if (!Placed.IsBuilt) return;

        Placed.Try(() =>
        {
            if (Placed.PieceOf(__instance) is not PlacedRack rack) return;

            foreach (var (plant, scale) in rack.Resized)
                if (plant != null && !plant.WasCollected) plant.localScale = scale;

            rack.Resized.Clear();
        });
    }

    // ---- Moving parts ----

    /// <summary>The glowing materials are shared by every rack, so they change once a frame.</summary>
    private static void Pulse(float seconds)
    {
        foreach (var name in RackMotion.Pulsing) Placed.SetGlow(name, RackMotion.Glow(name, hasPower: true, Time.time));

        if (Placed.LitMaterial(RackParts.Nutrient) is not { } nutrient) return;

        _nutrient = (_nutrient + seconds * RackMotion.NutrientSpeed) % 1f;

        foreach (var map in new[] { "_BaseMap", "_MainTex", "_EmissionMap" })
            if (nutrient.HasProperty(map)) nutrient.SetTextureOffset(map, new Vector2(0f, _nutrient));
    }

    /// <summary>One rack in the world and the parts of it that change.</summary>
    private sealed class PlacedRack : PlacedUpgrade
    {
        private readonly Transform? _plantLight;
        private readonly Arm?[] _arms;
        private float _clock;
        private int _spray = -1;

        public PlacedRack(GameObject rack, Transform body)
            : base(rack, body)
        {
            _plantLight = Part(StationModel.PlantLightName);
            _arms = RackParts.Layers.Select(layer => Part(RackParts.Cart + layer) is { } cart && Part(RackParts.Arm + layer) is { } arm ? new Arm(cart, arm, cart.localPosition, arm.localPosition, Part(RackParts.Weed + layer), Part(RackParts.JawA + layer), Part(RackParts.JawB + layer)) : null).ToArray();
            Group = PlantGroup(rack.transform);
            Parked = Part(ParkedName);
            Spots = Enumerable.Range(0, RackParts.Spots.Count).Select(i => Part(SpotName + i)).OfType<Transform>().ToArray();
        }

        public Transform? Group { get; }

        public Transform? Parked { get; }

        public Transform[] Spots { get; }

        public List<(Transform Plant, Vector3 Scale)> Resized { get; } = new();

        /// <summary>The game switches the plant light with the power.</summary>
        protected override bool HasPower => Levels is { } levels && Rack.IsPowered(levels) && (_plantLight == null || _plantLight.gameObject.activeSelf);

        protected override void Check(AgentModel model, UpgradeLevels levels)
        {
            if (Rack.IsPowered(levels) && PlantOf(model) is { } plant && _plantLight != null) _plantLight.gameObject.SetActive(plant.IsOwnerPowered());
        }

        protected override void Move(float seconds)
        {
            if (Levels is not { } levels) return;

            _clock += seconds;

            if (levels[Rack.Heat] > 0) Part(RackParts.Fan)?.Rotate(0f, 0f, RackMotion.FanSpeed * seconds, Space.Self);
            if (levels[Rack.Soil] == 3) Part(RackParts.Mixer)?.Rotate(0f, RackMotion.MixerSpeed * seconds, 0f, Space.Self);

            if (levels[Rack.Water] > 0)
            {
                Part(RackParts.Pump)?.Rotate(RackMotion.PumpSpeed * seconds, 0f, 0f, Space.Self);
                ShowSpray(RackMotion.SprayFrame(_clock));
            }

            if (levels[Rack.Weeding] > 0)
                for (var layer = 1; layer <= Rack.LayerCount(levels); layer++) _arms[layer - 1]?.Pose(RackMotion.Weeder(layer, _clock));
        }

        protected override void Stop() => ShowSpray(-1);

        private void ShowSpray(int frame)
        {
            if (_spray == frame) return;

            _spray = frame;

            foreach (var layer in RackParts.Layers)
                for (var i = 0; i < RackMotion.SprayFrames; i++) Part(RackParts.Spray(i, layer))?.gameObject.SetActive(i == frame);
        }
    }

    /// <summary>A layer's weeding arm. The model is mirrored for Unity, so turns about its y and z run the other way.</summary>
    private sealed record Arm(Transform Cart, Transform Lift, Vector3 CartAt, Vector3 LiftAt, Transform? Weed, Transform? JawA, Transform? JawB)
    {
        public void Pose(WeederPose pose)
        {
            Cart.localPosition = CartAt + new Vector3(-pose.Across, 0f, 0f);
            Lift.localPosition = LiftAt + new Vector3(0f, pose.Height - RackMotion.ArmRest, 0f);
            Lift.localRotation = Quaternion.Euler(0f, -90f * pose.Swing, 0f);

            if (Weed != null) Weed.gameObject.SetActive(pose.HoldsWeed);

            var open = RackMotion.JawAngle(pose.Shut);

            if (JawA != null) JawA.localRotation = Quaternion.Euler(0f, 0f, open);
            if (JawB != null) JawB.localRotation = Quaternion.Euler(0f, 0f, -open);
        }
    }
}
