using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the whole little village procedurally from primitives:
/// grassy ground with dirt roads and a stone plaza, a fountain, six varied
/// houses (pitched roofs, lit windows, porches, chimneys, flower boxes),
/// trees, fences, hedges, lamps, benches, crates, a well, a flower garden
/// and a shooting range with balloons / bottles / a paper target.
///
/// Called at runtime by <see cref="GameBootstrap"/> when the scene has no
/// village yet, or from the editor menu (Fizzled ▸ Build Village Scene) to
/// bake it into Assets/Scenes/Village.unity.
///
/// Layout (top-down, +X east, +Z south):
///   roads cross at the central plaza; houses line the roads facing them;
///   the shooting range sits in the south-east corner; the well and flower
///   garden are in the north-west; hedges close off the map edges.
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public static partial class VillageBuilder
{
    public const string RootName = "FizzledVillage";
    public static readonly Vector3 PlayerSpawnPosition = new Vector3(0f, 0.1f, 10.5f);
    public const float PlayerSpawnYaw = 180f; // facing -Z (north, toward the fountain)

    private static System.Random _rng;
    private static readonly List<Vector3> HouseCenters = new List<Vector3>();

    // Palette -----------------------------------------------------------------
    private static readonly Color Grass = new Color(0.36f, 0.62f, 0.30f);
    private static readonly Color GrassLight = new Color(0.44f, 0.70f, 0.34f);
    private static readonly Color GrassDark = new Color(0.28f, 0.53f, 0.26f);
    private static readonly Color Dirt = new Color(0.62f, 0.50f, 0.34f);
    private static readonly Color Stone = new Color(0.62f, 0.62f, 0.60f);
    private static readonly Color StoneLight = new Color(0.74f, 0.73f, 0.69f);
    private static readonly Color Wood = new Color(0.45f, 0.30f, 0.16f);
    private static readonly Color WoodDark = new Color(0.33f, 0.21f, 0.11f);
    private static readonly Color WhitePaint = new Color(0.94f, 0.92f, 0.88f);
    private static readonly Color TrunkBrown = new Color(0.40f, 0.27f, 0.15f);
    private static readonly Color Leaf = new Color(0.22f, 0.52f, 0.24f);
    private static readonly Color LeafLight = new Color(0.34f, 0.64f, 0.28f);
    private static readonly Color Pine = new Color(0.16f, 0.42f, 0.24f);
    private static readonly Color WaterBlue = new Color(0.35f, 0.65f, 0.85f);
    private static readonly Color Hay = new Color(0.82f, 0.68f, 0.32f);
    private static readonly Color MetalDark = new Color(0.16f, 0.17f, 0.19f);

    // -------------------------------------------------------------------- build
    public static GameObject BuildVillage()
    {
        GameObject existing = GameObject.Find(RootName);
        if (existing != null) return existing;

        _rng = new System.Random(20261231);
        HouseCenters.Clear();

        var root = new GameObject(RootName);
        Transform world = root.transform;

        BuildGroundAndRoads(world);
        BuildPlazaAndFountain(world);
        BuildHouses(world);
        BuildPerimeter(world);
        BuildTreesRocksAndGreenery(world);
        BuildWellAndGarden(world);
        BuildShootingRange(world);
        BuildProps(world);
        BuildClouds(world);

        return root;
    }

    // ------------------------------------------------------------- ground/plaza
    private static void BuildGroundAndRoads(Transform world)
    {
        Material grass = Mat(Grass, 0.85f);
        Box(world, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f), grass);

        // Rolling hills ringing the valley (outside the playable hedge line).
        Material hillMat = Mat(new Color(0.30f, 0.55f, 0.28f), 0.9f);
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f + 0.3f;
            var p = new Vector3(Mathf.Cos(a) * 66f, -2.2f, Mathf.Sin(a) * 66f);
            Sphere(world, "Hill", p, new Vector3(26f + (i % 3) * 7f, 9f + (i % 4) * 2f, 20f), hillMat, Vector3.zero, false);
        }

        // Dirt roads: one north-south, one east-west, meeting at the plaza.
        Material dirt = Mat(Dirt, 0.95f);
        Box(world, "RoadNS", new Vector3(0f, 0.02f, 0f), new Vector3(4.4f, 0.09f, 92f), dirt);
        Box(world, "RoadEW", new Vector3(0f, 0.025f, 0f), new Vector3(92f, 0.09f, 4.4f), dirt);
        // Slightly darker wheel tracks down the middle of each road.
        Material track = Mat(new Color(0.53f, 0.42f, 0.28f), 0.95f);
        foreach (float off in new[] { -1.1f, 1.1f })
        {
            Box(world, "Track", new Vector3(off, 0.075f, 0f), new Vector3(0.7f, 0.02f, 92f), track);
            Box(world, "Track", new Vector3(0f, 0.08f, off), new Vector3(92f, 0.02f, 0.7f), track);
        }

        // Grass patches for a hand-painted feel.
        Material[] patchMats = { Mat(GrassLight, 0.9f), Mat(GrassDark, 0.9f) };
        for (int i = 0; i < 42; i++)
        {
            float x = (float)(_rng.NextDouble() * 84 - 42);
            float z = (float)(_rng.NextDouble() * 84 - 42);
            if (Mathf.Abs(x) < 3.4f || Mathf.Abs(z) < 3.4f) continue;      // roads
            if (Mathf.Sqrt(x * x + z * z) < 8.5f) continue;                 // plaza
            float r = 1.2f + (float)_rng.NextDouble() * 2.4f;
            Cyl(world, "GrassPatch", new Vector3(x, 0.015f, z), r, 0.05f, patchMats[i % 2], Vector3.zero, false);
        }
    }

    private static void BuildPlazaAndFountain(Transform world)
    {
        Material stone = Mat(Stone, 0.8f);
        Material stoneLight = Mat(StoneLight, 0.8f);

        Cyl(world, "Plaza", new Vector3(0f, 0.06f, 0f), 7.0f, 0.14f, stone);
        Cyl(world, "PlazaInner", new Vector3(0f, 0.09f, 0f), 5.2f, 0.18f, stoneLight);

        // Fountain: basin, water, pillar, top bowl, falling streams.
        Transform f = Group(world, "Fountain", Vector3.zero, 0f);
        Cyl(f, "Basin", new Vector3(0f, 0.32f, 0f), 2.3f, 0.65f, stone);
        Cyl(f, "BasinRim", new Vector3(0f, 0.68f, 0f), 2.45f, 0.14f, stoneLight);
        Cyl(f, "Water", new Vector3(0f, 0.62f, 0f), 2.05f, 0.08f, Mat(WaterBlue, 0.15f, 0f, WaterBlue, 0.35f));
        Cyl(f, "Pillar", new Vector3(0f, 1.15f, 0f), 0.34f, 1.15f, stoneLight);
        Cyl(f, "TopBowl", new Vector3(0f, 1.82f, 0f), 0.95f, 0.22f, stone);
        Cyl(f, "TopWater", new Vector3(0f, 1.94f, 0f), 0.82f, 0.06f, Mat(WaterBlue, 0.15f, 0f, WaterBlue, 0.35f));
        Sphere(f, "Finial", new Vector3(0f, 2.15f, 0f), Vector3.one * 0.3f, stoneLight);
        Material streamMat = Mat(new Color(0.65f, 0.85f, 0.98f), 0.2f, 0f, new Color(0.5f, 0.75f, 0.95f), 0.5f);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            Vector3 from = new Vector3(Mathf.Cos(a) * 0.55f, 1.9f, Mathf.Sin(a) * 0.55f);
            Vector3 to = new Vector3(Mathf.Cos(a) * 1.55f, 0.68f, Mathf.Sin(a) * 1.55f);
            Vector3 mid = (from + to) * 0.5f;
            GameObject s = Cyl(f, "Stream", mid, 0.045f, Vector3.Distance(from, to), streamMat, Vector3.zero, false);
            s.transform.LookAt(f.TransformPoint(to));
            s.transform.Rotate(Vector3.right, 90f);
        }

        // Benches facing the fountain, east and west.
        BuildBench(world, new Vector3(4.6f, 0f, 0f), -90f);
        BuildBench(world, new Vector3(-4.6f, 0f, 0f), 90f);
        BuildBench(world, new Vector3(0f, 0f, -4.6f), 0f); // faces +Z (south, toward the fountain)

        // Plaza lamps (the four corners get real lights).
        BuildLamp(world, new Vector3(5.4f, 0f, 5.4f), true);
        BuildLamp(world, new Vector3(-5.4f, 0f, 5.4f), true);
        BuildLamp(world, new Vector3(5.4f, 0f, -5.4f), true);
        BuildLamp(world, new Vector3(-5.4f, 0f, -5.4f), true);

        // Fingerpost sign at the south-east of the plaza.
        BuildSignpost(world, new Vector3(4.9f, 0f, 6.4f));
    }

    private static void BuildBench(Transform parent, Vector3 pos, float yaw)
    {
        Transform g = Group(parent, "Bench", pos, yaw);
        Material wood = Mat(Wood, 0.75f);
        Material iron = Mat(MetalDark, 0.5f, 0.6f);
        Box(g, "Seat", new Vector3(0f, 0.48f, 0f), new Vector3(1.9f, 0.08f, 0.45f), wood);
        Box(g, "Back", new Vector3(0f, 0.82f, -0.24f), new Vector3(1.9f, 0.34f, 0.07f), wood, new Vector3(-10f, 0f, 0f));
        foreach (float x in new[] { -0.8f, 0.8f })
        {
            Box(g, "Leg", new Vector3(x, 0.24f, 0.12f), new Vector3(0.09f, 0.48f, 0.09f), iron);
            Box(g, "Leg", new Vector3(x, 0.24f, -0.14f), new Vector3(0.09f, 0.48f, 0.09f), iron);
        }
    }

    private static void BuildLamp(Transform parent, Vector3 pos, bool withLight)
    {
        Transform g = Group(parent, "Lamp", pos, 0f);
        Material iron = Mat(MetalDark, 0.45f, 0.7f);
        Cyl(g, "Pole", new Vector3(0f, 1.5f, 0f), 0.06f, 3f, iron);
        Cyl(g, "Base", new Vector3(0f, 0.18f, 0f), 0.16f, 0.36f, iron);
        Material bulb = Mat(new Color(1f, 0.85f, 0.55f), 0.3f, 0f, new Color(1f, 0.78f, 0.42f), 2.2f);
        Sphere(g, "Bulb", new Vector3(0f, 3.18f, 0f), Vector3.one * 0.34f, bulb, Vector3.zero, false);
        Cone(g, "Cap", new Vector3(0f, 3.48f, 0f), 0.34f, 0.3f, iron, Vector3.zero, false);
        if (withLight)
        {
            var lightGo = new GameObject("LampLight");
            lightGo.transform.SetParent(g, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.18f, 0f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.8f, 0.5f);
            l.intensity = 14f;
            l.range = 11f;
            l.shadows = LightShadows.None;
        }
    }

    private static void BuildSignpost(Transform parent, Vector3 pos)
    {
        Transform g = Group(parent, "Signpost", pos, 28f);
        Material wood = Mat(WoodDark, 0.8f);
        Cyl(g, "Post", new Vector3(0f, 1.15f, 0f), 0.07f, 2.3f, wood);
        Sphere(g, "PostTop", new Vector3(0f, 2.36f, 0f), Vector3.one * 0.18f, wood, Vector3.zero, false);
        // Direction boards (no text in 3D, but they read as signs).
        Box(g, "SignNorth", new Vector3(0f, 2.0f, 0.02f), new Vector3(1.25f, 0.22f, 0.05f), Mat(WhitePaint, 0.6f), new Vector3(0f, 0f, 0f));
        Box(g, "SignEast", new Vector3(0.03f, 1.66f, 0f), new Vector3(1.1f, 0.2f, 0.05f), Mat(WhitePaint, 0.6f), new Vector3(0f, 90f, 0f));
        Box(g, "SignWest", new Vector3(-0.03f, 1.34f, 0f), new Vector3(1.1f, 0.2f, 0.05f), Mat(WhitePaint, 0.6f), new Vector3(0f, -90f, 0f));
    }

    // ------------------------------------------------------------------- houses
    private static void BuildHouses(Transform world)
    {
        // Six houses lining the crossroads, doors facing the roads.
        BuildHouse(world, new Vector3(-10.5f, 0f, -8f), 90f,
            new Color(0.93f, 0.86f, 0.72f), new Color(0.62f, 0.30f, 0.20f), 6.4f, 5f, 3.1f, 0);
        BuildHouse(world, new Vector3(11f, 0f, -9.5f), -90f,
            new Color(0.72f, 0.80f, 0.70f), new Color(0.35f, 0.38f, 0.42f), 5.8f, 4.6f, 2.9f, 1);
        BuildHouse(world, new Vector3(-11f, 0f, 9.5f), 90f,
            new Color(0.88f, 0.72f, 0.58f), new Color(0.55f, 0.26f, 0.18f), 6.8f, 5.2f, 3.3f, 2);
        BuildHouse(world, new Vector3(10.5f, 0f, 10.5f), -90f,
            new Color(0.74f, 0.80f, 0.88f), new Color(0.42f, 0.30f, 0.24f), 5.6f, 4.4f, 2.8f, 3);
        BuildHouse(world, new Vector3(-9.5f, 0f, 18f), 90f,
            new Color(0.90f, 0.82f, 0.80f), new Color(0.30f, 0.42f, 0.46f), 6f, 4.8f, 3.0f, 4);
        BuildHouse(world, new Vector3(9.5f, 0f, -18.5f), -90f,
            new Color(0.86f, 0.88f, 0.74f), new Color(0.64f, 0.34f, 0.20f), 6.2f, 5f, 3.15f, 5);
    }

    private static void BuildHouse(Transform parent, Vector3 pos, float yaw,
                                   Color wallColor, Color roofColor,
                                   float w, float d, float h, int variant)
    {
        HouseCenters.Add(pos);
        Transform g = Group(parent, "House" + (variant + 1), pos, yaw);

        Material wall = Mat(wallColor, 0.8f);
        Material roof = Mat(roofColor, 0.7f);
        Material trim = Mat(WhitePaint, 0.6f);
        Material stone = Mat(Stone, 0.85f);
        Material doorMat = Mat(variant % 2 == 0 ? WoodDark : new Color(0.20f, 0.34f, 0.30f), 0.65f);

        float foundationH = 0.35f;
        Box(g, "Foundation", new Vector3(0f, foundationH * 0.5f, 0f), new Vector3(w + 0.35f, foundationH, d + 0.35f), stone);
        Box(g, "Walls", new Vector3(0f, foundationH + h * 0.5f, 0f), new Vector3(w, h, d), wall);

        // Corner boards.
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box(g, "CornerTrim", new Vector3(sx * w * 0.5f, foundationH + h * 0.5f, sz * d * 0.5f),
                    new Vector3(0.16f, h, 0.16f), trim);

        // Pitched roof (prism) with generous overhang.
        float roofH = 1.5f + (variant % 3) * 0.18f;
        float roofBaseY = foundationH + h;
        GameObject roofGo = CreatePrismRoof(g, w + 1.15f, roofH, d + 1.15f, roof);
        roofGo.transform.localPosition = new Vector3(0f, roofBaseY, 0f);

        // Chimney poking through the +X slope, with a cap.
        float chimX = w * 0.24f;
        float slopeH = roofH * (1f - Mathf.Abs(chimX) / ((w + 1.15f) * 0.5f));
        Box(g, "Chimney", new Vector3(chimX, roofBaseY + slopeH + 0.28f, -d * 0.18f), new Vector3(0.46f, 1.25f, 0.46f), stone);
        Box(g, "ChimneyCap", new Vector3(chimX, roofBaseY + slopeH + 0.95f, -d * 0.18f), new Vector3(0.62f, 0.12f, 0.62f), Mat(StoneLight, 0.8f));

        // Door (front = local +Z), frame, knob, porch roof, step.
        Box(g, "DoorFrame", new Vector3(0f, foundationH + 1.08f, d * 0.5f + 0.03f), new Vector3(1.12f, 2.2f, 0.10f), trim);
        Box(g, "Door", new Vector3(0f, foundationH + 1.02f, d * 0.5f + 0.09f), new Vector3(0.94f, 2.02f, 0.10f), doorMat);
        Box(g, "DoorPanel", new Vector3(0f, foundationH + 1.35f, d * 0.5f + 0.15f), new Vector3(0.62f, 0.7f, 0.03f), Mat(Wood, 0.7f));
        Sphere(g, "DoorKnob", new Vector3(0.34f, foundationH + 1.0f, d * 0.5f + 0.18f), Vector3.one * 0.09f,
            Mat(new Color(0.80f, 0.62f, 0.25f), 0.3f, 0.85f), Vector3.zero, false);
        Box(g, "PorchRoof", new Vector3(0f, foundationH + 2.42f, d * 0.5f + 0.48f), new Vector3(1.8f, 0.09f, 1.05f), roof, new Vector3(20f, 0f, 0f));
        Box(g, "Step", new Vector3(0f, 0.09f, d * 0.5f + 0.5f), new Vector3(1.4f, 0.18f, 0.7f), stone);

        // Windows: two on the front, one on each side, one at the back.
        float winY = foundationH + h * 0.58f;
        float winX = Mathf.Max(w * 0.5f - 1.15f, 1.7f);
        BuildWindow(g, new Vector3(-winX, winY, d * 0.5f), 0f);
        BuildWindow(g, new Vector3(winX, winY, d * 0.5f), 0f);
        BuildWindow(g, new Vector3(w * 0.5f, winY, 0f), 90f);
        BuildWindow(g, new Vector3(-w * 0.5f, winY, 0f), -90f);
        BuildWindow(g, new Vector3(-w * 0.18f, winY, -d * 0.5f), 180f);

        // Flower boxes under the front windows.
        BuildFlowerBox(g, new Vector3(-winX, winY - 0.72f, d * 0.5f + 0.16f), variant);
        BuildFlowerBox(g, new Vector3(winX, winY - 0.72f, d * 0.5f + 0.16f), variant + 1);

        // Stepping stones from the door toward the road.
        for (int i = 0; i < 4; i++)
        {
            float z = d * 0.5f + 1.15f + i * 0.95f;
            Cyl(g, "SteppingStone", new Vector3((i % 2 == 0 ? -0.18f : 0.18f), 0.04f, z), 0.36f, 0.08f, stone, Vector3.zero, false);
        }

        // Bushes flanking the front wall.
        Material bush = Mat(new Color(0.26f, 0.55f, 0.27f), 0.9f);
        Sphere(g, "Bush", new Vector3(-w * 0.5f + 0.55f, 0.42f, d * 0.5f + 0.35f), new Vector3(0.85f, 0.7f, 0.85f), bush);
        Sphere(g, "Bush", new Vector3(w * 0.5f - 0.6f, 0.38f, d * 0.5f + 0.32f), new Vector3(0.75f, 0.62f, 0.75f), bush);

        // Firewood stack on one side (even variants).
        if (variant % 2 == 0)
        {
            Transform pile = Group(g, "Firewood", new Vector3(w * 0.5f + 0.42f, 0f, -0.4f), 0f);
            Material logMat = Mat(TrunkBrown, 0.85f);
            for (int row = 0; row < 3; row++)
            {
                int count = 3 - row;
                for (int i = 0; i < count; i++)
                {
                    float x = (i - (count - 1) * 0.5f) * 0.21f;
                    Cyl(pile, "Log", new Vector3(x, 0.10f + row * 0.17f, 0f), 0.09f, 1.25f, logMat, new Vector3(90f, 0f, 0f));
                }
            }
        }
    }

    private static void BuildWindow(Transform parent, Vector3 pos, float yaw)
    {
        Transform g = Group(parent, "Window", pos, yaw);
        Material trim = Mat(WhitePaint, 0.6f);
        Material glass = Mat(new Color(0.98f, 0.82f, 0.45f), 0.15f, 0f, new Color(1f, 0.72f, 0.32f), 1.5f);
        Box(g, "Frame", Vector3.zero, new Vector3(1.02f, 1.18f, 0.10f), trim);
        Box(g, "Glass", new Vector3(0f, 0f, 0.03f), new Vector3(0.84f, 1.0f, 0.06f), glass, Vector3.zero, false);
        Box(g, "CrossV", new Vector3(0f, 0f, 0.07f), new Vector3(0.07f, 1.0f, 0.03f), trim, Vector3.zero, false);
        Box(g, "CrossH", new Vector3(0f, 0f, 0.07f), new Vector3(0.84f, 0.07f, 0.03f), trim, Vector3.zero, false);
        Box(g, "Sill", new Vector3(0f, -0.64f, 0.05f), new Vector3(1.16f, 0.09f, 0.20f), trim);
    }

    private static void BuildFlowerBox(Transform parent, Vector3 pos, int variant)
    {
        Transform g = Group(parent, "FlowerBox", pos, 0f);
        Box(g, "Box", Vector3.zero, new Vector3(1.0f, 0.18f, 0.24f), Mat(WoodDark, 0.8f));
        Material leaf = Mat(new Color(0.30f, 0.58f, 0.27f), 0.85f);
        Color[] blooms = { new Color(0.92f, 0.35f, 0.45f), new Color(0.95f, 0.70f, 0.25f), new Color(0.85f, 0.45f, 0.75f) };
        for (int i = 0; i < 3; i++)
        {
            float x = -0.32f + i * 0.32f;
            Sphere(g, "Leaves", new Vector3(x, 0.14f, 0f), Vector3.one * 0.24f, leaf, Vector3.zero, false);
            Sphere(g, "Bloom", new Vector3(x + 0.05f, 0.26f, 0.06f), Vector3.one * 0.11f, Mat(blooms[(variant + i) % 3], 0.6f), Vector3.zero, false);
        }
    }

    /// <summary>Triangular-prism roof mesh with flat shading and a MeshCollider.</summary>
    private static GameObject CreatePrismRoof(Transform parent, float w, float h, float d, Material mat)
    {
        var go = new GameObject("Roof");
        go.transform.SetParent(parent, false);

        Vector3 A = new Vector3(-w * 0.5f, 0f, -d * 0.5f);
        Vector3 B = new Vector3(w * 0.5f, 0f, -d * 0.5f);
        Vector3 C = new Vector3(0f, h, -d * 0.5f);
        Vector3 D = new Vector3(-w * 0.5f, 0f, d * 0.5f);
        Vector3 E = new Vector3(w * 0.5f, 0f, d * 0.5f);
        Vector3 F = new Vector3(0f, h, d * 0.5f);
        Vector3[] corners = { A, B, C, D, E, F };
        int[] tris =
        {
            0, 2, 1,   // front gable (-Z)
            3, 4, 5,   // back gable (+Z)
            0, 3, 5, 0, 5, 2, // left slope
            1, 2, 5, 1, 5, 4, // right slope
            0, 1, 4, 0, 4, 3  // underside
        };

        var verts = new Vector3[tris.Length];
        var uvs = new Vector2[tris.Length];
        for (int i = 0; i < tris.Length; i++) verts[i] = corners[tris[i]];

        var mesh = new Mesh();
        mesh.name = "PrismRoof";
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = new int[tris.Length];
        for (int i = 0; i < tris.Length; i++) mesh.triangles[i] = i;
        mesh.RecalculateNormals();

        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var rend = go.AddComponent<MeshRenderer>();
        rend.sharedMaterial = mat;
        var col = go.AddComponent<MeshCollider>();
        col.sharedMesh = mesh;
        return go;
    }

    // --------------------------------------------------------------- perimeter
    private static void BuildPerimeter(Transform world)
    {
        Material hedge = Mat(new Color(0.20f, 0.45f, 0.22f), 0.95f);
        const float edge = 42f;
        const float gap = 3.2f; // road openings

        // Hedge segments per side, leaving gaps where the roads exit.
        HedgeRun(world, hedge, new Vector3(-edge, 0.55f, -edge), new Vector3(-edge, 0.55f, -gap));
        HedgeRun(world, hedge, new Vector3(-edge, 0.55f, gap), new Vector3(-edge, 0.55f, edge));
        HedgeRun(world, hedge, new Vector3(edge, 0.55f, -edge), new Vector3(edge, 0.55f, -gap));
        HedgeRun(world, hedge, new Vector3(edge, 0.55f, gap), new Vector3(edge, 0.55f, edge));
        HedgeRun(world, hedge, new Vector3(-edge, 0.55f, -edge), new Vector3(-gap, 0.55f, -edge));
        HedgeRun(world, hedge, new Vector3(gap, 0.55f, -edge), new Vector3(edge, 0.55f, -edge));
        HedgeRun(world, hedge, new Vector3(-edge, 0.55f, edge), new Vector3(-gap, 0.55f, edge));
        HedgeRun(world, hedge, new Vector3(gap, 0.55f, edge), new Vector3(edge, 0.55f, edge));

        // Closed wooden gates where the roads meet the hedge, so the edge
        // of the world reads as a boundary rather than an invisible wall.
        Material gateWood = Mat(Wood, 0.85f);
        Box(world, "GateNorth", new Vector3(0f, 0.55f, -edge), new Vector3(gap * 2f + 0.4f, 1.05f, 0.14f), gateWood);
        Box(world, "GateSouth", new Vector3(0f, 0.55f, edge), new Vector3(gap * 2f + 0.4f, 1.05f, 0.14f), gateWood);
        Box(world, "GateEast", new Vector3(edge, 0.55f, 0f), new Vector3(0.14f, 1.05f, gap * 2f + 0.4f), gateWood);
        Box(world, "GateWest", new Vector3(-edge, 0.55f, 0f), new Vector3(0.14f, 1.05f, gap * 2f + 0.4f), gateWood);
        foreach (Vector2 gp in new[] { new Vector2(-gap, -edge), new Vector2(gap, -edge), new Vector2(-gap, edge), new Vector2(gap, edge),
                                       new Vector2(edge, -gap), new Vector2(edge, gap), new Vector2(-edge, -gap), new Vector2(-edge, gap) })
            Box(world, "GatePost", new Vector3(gp.x, 0.65f, gp.y), new Vector3(0.22f, 1.3f, 0.22f), Mat(WoodDark, 0.85f));

        // Simple post-and-rail fences along parts of the north road and yards.
        FenceRun(world, new Vector3(-3.4f, 0f, -14f), new Vector3(-3.4f, 0f, -26f));
        FenceRun(world, new Vector3(3.4f, 0f, 14f), new Vector3(3.4f, 0f, 26f));
        FenceRun(world, new Vector3(-14f, 0f, -3.4f), new Vector3(-26f, 0f, -3.4f));
        FenceRun(world, new Vector3(14f, 0f, 3.4f), new Vector3(26f, 0f, 3.4f));
    }

    private static void HedgeRun(Transform parent, Material mat, Vector3 from, Vector3 to)
    {
        Vector3 mid = (from + to) * 0.5f;
        float len = Vector3.Distance(from, to);
        float yaw = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        Transform g = Group(parent, "Hedge", mid, yaw);
        Box(g, "HedgeBody", Vector3.zero, new Vector3(0.9f, 1.1f, len), mat);
        // Bumpy top blobs.
        int blobs = Mathf.Max(2, Mathf.FloorToInt(len / 3.2f));
        for (int i = 0; i < blobs; i++)
        {
            float z = -len * 0.5f + (i + 0.5f) * (len / blobs);
            float s = 1.15f + (float)_rng.NextDouble() * 0.5f;
            Sphere(g, "HedgeTop", new Vector3(0f, 0.55f, z), new Vector3(s, s * 0.7f, s), mat, Vector3.zero, false);
        }
    }

    private static void FenceRun(Transform parent, Vector3 from, Vector3 to)
    {
        Vector3 mid = (from + to) * 0.5f;
        float len = Vector3.Distance(from, to);
        float yaw = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        Transform g = Group(parent, "Fence", mid, yaw);
        Material wood = Mat(Wood, 0.85f);

        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.9f) + 1);
        for (int i = 0; i < posts; i++)
        {
            float z = -len * 0.5f + len * i / (posts - 1);
            Box(g, "FencePost", new Vector3(0f, 0.5f, z), new Vector3(0.12f, 1.0f, 0.12f), wood);
        }
        Box(g, "RailTop", new Vector3(0f, 0.78f, 0f), new Vector3(0.06f, 0.10f, len), wood, Vector3.zero, false);
        Box(g, "RailBottom", new Vector3(0f, 0.38f, 0f), new Vector3(0.06f, 0.10f, len), wood, Vector3.zero, false);
    }

    // ------------------------------------------------------- trees / rocks etc.
    private static bool IsClearSpot(float x, float z, float houseClearance)
    {
        if (Mathf.Abs(x) < 3.6f || Mathf.Abs(z) < 3.6f) return false;          // roads
        if (Mathf.Sqrt(x * x + z * z) < 9f) return false;                       // plaza
        if (x > 12f && x < 28f && z > 11f && z < 26f) return false;             // shooting range
        if (x > -21f && x < -11f && z > -21f && z < -11f) return false;         // well/garden
        foreach (Vector3 h in HouseCenters)
        {
            float dx = x - h.x, dz = z - h.z;
            if (Mathf.Sqrt(dx * dx + dz * dz) < houseClearance) return false;
        }
        return true;
    }

    private static void BuildTreesRocksAndGreenery(Transform world)
    {
        // Trees (every 3rd is a pine), placed by rejection sampling.
        int placed = 0;
        int attempts = 0;
        while (placed < 20 && attempts < 400)
        {
            attempts++;
            float x = (float)(_rng.NextDouble() * 78 - 39);
            float z = (float)(_rng.NextDouble() * 78 - 39);
            if (!IsClearSpot(x, z, 7f)) continue;
            float s = 0.85f + (float)_rng.NextDouble() * 0.55f;
            BuildTree(world, new Vector3(x, 0f, z), s, placed % 3 == 2);
            placed++;
        }

        // Rocks.
        Material rock = Mat(new Color(0.55f, 0.55f, 0.53f), 0.9f);
        int rocks = 0;
        attempts = 0;
        while (rocks < 12 && attempts < 200)
        {
            attempts++;
            float x = (float)(_rng.NextDouble() * 80 - 40);
            float z = (float)(_rng.NextDouble() * 80 - 40);
            if (!IsClearSpot(x, z, 5f)) continue;
            float s = 0.5f + (float)_rng.NextDouble() * 1.1f;
            GameObject r = Sphere(world, "Rock", new Vector3(x, s * 0.22f, z), new Vector3(s, s * 0.62f, s * 0.8f), rock);
            r.transform.rotation = new Quaternion(
                (float)(_rng.NextDouble() - 0.5f), (float)_rng.NextDouble(), (float)(_rng.NextDouble() - 0.5f), 1f).normalized;
            rocks++;
        }

        // Bushes scattered in the grass.
        Material bush = Mat(new Color(0.27f, 0.56f, 0.28f), 0.9f);
        Material bushLight = Mat(new Color(0.36f, 0.64f, 0.30f), 0.9f);
        int bushes = 0;
        attempts = 0;
        while (bushes < 16 && attempts < 200)
        {
            attempts++;
            float x = (float)(_rng.NextDouble() * 80 - 40);
            float z = (float)(_rng.NextDouble() * 80 - 40);
            if (!IsClearSpot(x, z, 4.2f)) continue;
            float s = 0.7f + (float)_rng.NextDouble() * 0.8f;
            Sphere(world, "Bush", new Vector3(x, s * 0.32f, z), new Vector3(s, s * 0.72f, s), bushes % 2 == 0 ? bush : bushLight, Vector3.zero, false);
            bushes++;
        }

        // Flower clusters: a few stems with coloured heads.
        Color[] flowerCols =
        {
            new Color(0.95f, 0.45f, 0.55f), new Color(0.98f, 0.80f, 0.30f),
            new Color(0.95f, 0.95f, 0.95f), new Color(0.70f, 0.55f, 0.95f)
        };
        Material stem = Mat(new Color(0.25f, 0.50f, 0.24f), 0.85f);
        int clusters = 0;
        attempts = 0;
        while (clusters < 9 && attempts < 200)
        {
            attempts++;
            float cx = (float)(_rng.NextDouble() * 76 - 38);
            float cz = (float)(_rng.NextDouble() * 76 - 38);
            if (!IsClearSpot(cx, cz, 4.5f)) continue;
            for (int i = 0; i < 5; i++)
            {
                float x = cx + (float)(_rng.NextDouble() - 0.5f) * 1.4f;
                float z = cz + (float)(_rng.NextDouble() - 0.5f) * 1.4f;
                Cyl(world, "Stem", new Vector3(x, 0.14f, z), 0.015f, 0.28f, stem, Vector3.zero, false);
                Sphere(world, "Flower", new Vector3(x, 0.32f, z), Vector3.one * 0.11f,
                    Mat(flowerCols[_rng.Next(flowerCols.Length)], 0.55f), Vector3.zero, false);
            }
            clusters++;
        }
    }

    private static void BuildTree(Transform parent, Vector3 pos, float scale, bool pine)
    {
        Transform g = Group(parent, pine ? "Pine" : "Tree", pos, (float)(_rng.NextDouble() * 360));
        g.localScale = Vector3.one * scale;

        Material trunk = Mat(TrunkBrown, 0.9f);
        Cyl(g, "Trunk", new Vector3(0f, 1.1f, 0f), 0.17f, 2.2f, trunk);

        if (pine)
        {
            Material pineMat = Mat(Pine, 0.9f);
            Cone(g, "PineLayer1", new Vector3(0f, 2.6f, 0f), 1.55f, 2.1f, pineMat);
            Cone(g, "PineLayer2", new Vector3(0f, 3.8f, 0f), 1.15f, 1.8f, pineMat);
            Cone(g, "PineLayer3", new Vector3(0f, 4.9f, 0f), 0.72f, 1.5f, pineMat);
        }
        else
        {
            Material leaf = Mat(Leaf, 0.9f);
            Material leafLight = Mat(LeafLight, 0.9f);
            Sphere(g, "Canopy", new Vector3(0f, 3.1f, 0f), new Vector3(2.5f, 2.2f, 2.5f), leaf, Vector3.zero, false);
            Sphere(g, "Canopy2", new Vector3(0.75f, 2.55f, 0.35f), new Vector3(1.6f, 1.4f, 1.6f), leafLight, Vector3.zero, false);
            Sphere(g, "Canopy3", new Vector3(-0.7f, 2.7f, -0.3f), new Vector3(1.5f, 1.3f, 1.5f), leaf, Vector3.zero, false);
            // A couple of apples.
            Material apple = Mat(new Color(0.85f, 0.25f, 0.20f), 0.5f);
            Sphere(g, "Apple", new Vector3(1.05f, 2.4f, 0.8f), Vector3.one * 0.16f, apple, Vector3.zero, false);
            Sphere(g, "Apple", new Vector3(-0.95f, 2.9f, 0.55f), Vector3.one * 0.16f, apple, Vector3.zero, false);
        }
    }

    // ---------------------------------------------------------- well and garden
    private static void BuildWellAndGarden(Transform world)
    {
        Transform g = Group(world, "Well", new Vector3(-16f, 0f, -16f), 24f);
        Material stone = Mat(Stone, 0.85f);
        Material wood = Mat(WoodDark, 0.85f);
        Cyl(g, "WellWall", new Vector3(0f, 0.45f, 0f), 0.95f, 0.9f, stone);
        Cyl(g, "WellDark", new Vector3(0f, 0.88f, 0f), 0.78f, 0.06f, Mat(new Color(0.10f, 0.16f, 0.20f), 0.3f), Vector3.zero, false);
        Cyl(g, "WellRim", new Vector3(0f, 0.95f, 0f), 1.05f, 0.12f, Mat(StoneLight, 0.8f));
        foreach (float x in new[] { -0.85f, 0.85f })
            Box(g, "WellPost", new Vector3(x, 1.45f, 0f), new Vector3(0.12f, 1.9f, 0.12f), wood);
        GameObject roofGo = CreatePrismRoof(g, 2.3f, 0.65f, 1.7f, Mat(new Color(0.55f, 0.28f, 0.18f), 0.75f));
        roofGo.transform.localPosition = new Vector3(0f, 2.42f, 0f);
        Cyl(g, "Crank", new Vector3(0f, 2.05f, 0f), 0.06f, 1.6f, wood, new Vector3(0f, 0f, 90f), false);
        Cyl(g, "Rope", new Vector3(0f, 1.55f, 0f), 0.018f, 1.0f, Mat(new Color(0.75f, 0.68f, 0.52f), 0.9f), Vector3.zero, false);
        Cyl(g, "Bucket", new Vector3(0f, 1.02f, 0f), 0.17f, 0.3f, wood, Vector3.zero, false);

        // Garden beds with neat rows of flowers beside the well.
        BuildGardenBed(world, new Vector3(-13.5f, 0f, -13f), 20f);
        BuildGardenBed(world, new Vector3(-18.5f, 0f, -12.5f), -35f);

        // A spare balloon target on a garden crate (exploration bonus).
        BuildCrate(world, new Vector3(-13.2f, 0f, -18.6f), 0.85f, 15f);
        BuildBalloonTarget(world, new Vector3(-13.2f, 1.75f, -18.6f), new Color(0.92f, 0.35f, 0.45f));
    }

    private static void BuildGardenBed(Transform parent, Vector3 pos, float yaw)
    {
        Transform g = Group(parent, "GardenBed", pos, yaw);
        Box(g, "Soil", new Vector3(0f, 0.09f, 0f), new Vector3(3.2f, 0.18f, 1.5f), Mat(new Color(0.35f, 0.24f, 0.14f), 0.95f));
        Color[] cols =
        {
            new Color(0.92f, 0.35f, 0.45f), new Color(0.98f, 0.80f, 0.30f), new Color(0.90f, 0.55f, 0.25f)
        };
        Material leaf = Mat(new Color(0.30f, 0.58f, 0.27f), 0.85f);
        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = -1.25f + i * 0.62f;
                float z = -0.35f + row * 0.7f;
                Sphere(g, "Crop", new Vector3(x, 0.26f, z), Vector3.one * 0.22f, leaf, Vector3.zero, false);
                Sphere(g, "Bloom", new Vector3(x, 0.40f, z), Vector3.one * 0.12f, Mat(cols[(i + row) % 3], 0.55f), Vector3.zero, false);
            }
        }
    }

    // ----------------------------------------------------------- shooting range
    private static void BuildShootingRange(Transform world)
    {
        // South-east corner. The shooter stands west of the table facing east.
        Transform g = Group(world, "ShootingRange", new Vector3(20f, 0f, 18f), 0f);
        Material wood = Mat(Wood, 0.8f);
        Material hayMat = Mat(Hay, 0.95f);

        // Dirt firing lane, plus a path leading west to the north-south road.
        Material laneMat = Mat(new Color(0.58f, 0.46f, 0.31f), 0.95f);
        Box(g, "Lane", new Vector3(0.5f, 0.03f, 0f), new Vector3(11f, 0.07f, 5.2f), laneMat, Vector3.zero, false);
        Box(g, "RangePath", new Vector3(-11.2f, 0.025f, 0f), new Vector3(12.6f, 0.07f, 2.4f), laneMat, Vector3.zero, false);

        // Firing table.
        Transform table = Group(g, "Table", new Vector3(-3.4f, 0f, 0f), 0f);
        Box(table, "TableTop", new Vector3(0f, 0.92f, 0f), new Vector3(1.0f, 0.09f, 2.5f), wood);
        foreach (float sx in new[] { -0.4f, 0.4f })
            foreach (float sz in new[] { -1.05f, 1.05f })
                Box(table, "TableLeg", new Vector3(sx, 0.45f, sz), new Vector3(0.09f, 0.9f, 0.09f), Mat(WoodDark, 0.85f));

        // A spare pistol magazine + ammo box dressing on the table.
        Box(table, "AmmoBox", new Vector3(0f, 1.06f, -0.95f), new Vector3(0.42f, 0.20f, 0.55f), Mat(new Color(0.30f, 0.42f, 0.28f), 0.6f, 0.3f));
        Box(table, "AmmoBoxLid", new Vector3(0f, 1.18f, -0.95f), new Vector3(0.46f, 0.06f, 0.59f), Mat(new Color(0.24f, 0.34f, 0.22f), 0.6f, 0.3f));

        // Hay-bale backstop along the east end + plank fence behind it.
        for (int i = 0; i < 3; i++)
        {
            float z = -1.9f + i * 1.9f;
            Cyl(g, "HayBale", new Vector3(4.6f, 0.62f, z), 0.62f, 1.15f, hayMat, new Vector3(0f, 0f, 90f));
            Cyl(g, "HayBaleTop", new Vector3(4.6f, 1.72f, z + 0.3f), 0.58f, 1.1f, hayMat, new Vector3(0f, 0f, 90f));
        }
        for (int i = 0; i < 7; i++)
            Box(g, "BackstopPlank", new Vector3(5.6f, 1.5f, -2.7f + i * 0.9f), new Vector3(0.09f, 3.0f, 0.8f), wood);

        // Balloons on crates at the far end.
        BuildCrate(g, new Vector3(1.2f, 0f, -2.1f), 0.85f, 8f);
        BuildBalloonTarget(g, new Vector3(1.2f, 1.72f, -2.1f), new Color(0.88f, 0.25f, 0.22f));
        BuildCrate(g, new Vector3(2.2f, 0f, 0.2f), 0.85f, -12f);
        BuildBalloonTarget(g, new Vector3(2.2f, 1.72f, 0.2f), new Color(0.98f, 0.75f, 0.25f));
        BuildCrate(g, new Vector3(1.4f, 0f, 2.2f), 0.85f, 20f);
        BuildBalloonTarget(g, new Vector3(1.4f, 1.72f, 2.2f), new Color(0.30f, 0.55f, 0.92f));

        // Bottles: two on the table, one on a crate by the hay.
        BuildBottleTarget(table, new Vector3(0.05f, 0.97f, 0.55f));
        BuildBottleTarget(table, new Vector3(-0.08f, 0.97f, -0.35f));
        BuildCrate(g, new Vector3(3.0f, 0f, -1.4f), 0.7f, 30f);
        BuildBottleTarget(g, new Vector3(3.0f, 0.72f, -1.4f));

        // Paper target on a hinged stand, north side of the lane.
        BuildPaperTarget(g, new Vector3(-0.6f, 0f, 3.4f));

        // Low side fences so the lane reads as a range.
        FenceRun(g, new Vector3(-4.6f, 0f, -3.1f), new Vector3(4.6f, 0f, -3.1f));
        FenceRun(g, new Vector3(-4.6f, 0f, 3.1f), new Vector3(-2.2f, 0f, 3.1f));
        FenceRun(g, new Vector3(1.8f, 0f, 3.1f), new Vector3(4.6f, 0f, 3.1f));

        BuildLamp(g, new Vector3(-4.4f, 0f, -2.8f), false);
        BuildLamp(g, new Vector3(4.9f, 0f, 2.8f), false);
    }

    private static void BuildBalloonTarget(Transform parent, Vector3 pos, Color color)
    {
        // Stick (stays put) + balloon (pops away when shot).
        Cyl(parent, "BalloonStick", pos + new Vector3(0f, -0.42f, 0f), 0.02f, 0.85f,
            Mat(new Color(0.75f, 0.70f, 0.60f), 0.7f), Vector3.zero, false);

        var root = new GameObject("BalloonTarget");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        var target = root.AddComponent<ShootableTarget>();
        target.kind = TargetKind.Balloon;

        Material mat = Mat(color, 0.35f);
        Sphere(root.transform, "Balloon", new Vector3(0f, 0.10f, 0f), new Vector3(0.60f, 0.68f, 0.60f), mat);
        Cone(root.transform, "Knot", new Vector3(0f, -0.26f, 0f), 0.09f, 0.12f, mat, new Vector3(180f, 0f, 0f), false);
        // Little highlight blob for a glossy read.
        Sphere(root.transform, "Shine", new Vector3(0.13f, 0.24f, 0.22f), Vector3.one * 0.13f,
            Mat(Color.white, 0.2f, 0f, Color.white, 0.6f), Vector3.zero, false);
    }

    private static void BuildBottleTarget(Transform parent, Vector3 basePos)
    {
        var root = new GameObject("BottleTarget");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = basePos; // origin at the bottle's base so it topples naturally
        var target = root.AddComponent<ShootableTarget>();
        target.kind = TargetKind.Bottle;

        Material glass = Mat(new Color(0.16f, 0.45f, 0.28f), 0.15f, 0.1f);
        Cyl(root.transform, "BottleBody", new Vector3(0f, 0.14f, 0f), 0.062f, 0.28f, glass);
        Cyl(root.transform, "BottleShoulder", new Vector3(0f, 0.31f, 0f), 0.04f, 0.08f, glass);
        Cyl(root.transform, "BottleNeck", new Vector3(0f, 0.39f, 0f), 0.022f, 0.10f, glass);
        Cyl(root.transform, "BottleCork", new Vector3(0f, 0.45f, 0f), 0.024f, 0.05f, Mat(new Color(0.78f, 0.62f, 0.38f), 0.8f), Vector3.zero, false);
        // Paper label.
        Cyl(root.transform, "BottleLabel", new Vector3(0f, 0.15f, 0f), 0.066f, 0.12f, Mat(WhitePaint, 0.6f), Vector3.zero, false);
    }

    private static void BuildPaperTarget(Transform parent, Vector3 pos)
    {
        // Stand legs (static).
        Transform stand = Group(parent, "PaperStand", pos, -90f);
        Material wood = Mat(WoodDark, 0.85f);
        Box(stand, "LegL", new Vector3(-0.42f, 0.5f, -0.12f), new Vector3(0.08f, 1.15f, 0.08f), wood, new Vector3(-14f, 0f, 0f));
        Box(stand, "LegR", new Vector3(0.42f, 0.5f, -0.12f), new Vector3(0.08f, 1.15f, 0.08f), wood, new Vector3(-14f, 0f, 0f));
        Box(stand, "Crossbar", new Vector3(0f, 0.95f, -0.05f), new Vector3(1.0f, 0.08f, 0.08f), wood, Vector3.zero, false);

        // Hinged board: origin at the hinge (bottom edge) so shots flip it back.
        var hinge = new GameObject("PaperTarget");
        hinge.transform.SetParent(parent, false);
        hinge.transform.localPosition = pos + new Vector3(0f, 0.95f, 0f);
        hinge.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        var target = hinge.AddComponent<ShootableTarget>();
        target.kind = TargetKind.PaperTarget;

        Material paper = Mat(new Color(0.95f, 0.93f, 0.88f), 0.85f);
        Material red = Mat(new Color(0.85f, 0.22f, 0.18f), 0.6f);
        Material blueRing = Mat(new Color(0.25f, 0.40f, 0.85f), 0.6f);
        Box(hinge.transform, "Board", new Vector3(0f, 0.46f, 0f), new Vector3(0.95f, 0.92f, 0.06f), paper);
        // Concentric rings on the face that looks back at the shooter (+Z local).
        Cyl(hinge.transform, "RingOuter", new Vector3(0f, 0.46f, 0.045f), 0.32f, 0.03f, blueRing, new Vector3(90f, 0f, 0f), false);
        Cyl(hinge.transform, "RingMid", new Vector3(0f, 0.46f, 0.06f), 0.22f, 0.03f, paper, new Vector3(90f, 0f, 0f), false);
        Cyl(hinge.transform, "RingInner", new Vector3(0f, 0.46f, 0.075f), 0.12f, 0.03f, red, new Vector3(90f, 0f, 0f), false);
        Cyl(hinge.transform, "Bullseye", new Vector3(0f, 0.46f, 0.09f), 0.045f, 0.03f, red, new Vector3(90f, 0f, 0f), false);
    }

    // --------------------------------------------------------------------- props
    private static void BuildProps(Transform world)
    {
        // Lamp posts down the north and south roads.
        BuildLamp(world, new Vector3(3.1f, 0f, -12f), false);
        BuildLamp(world, new Vector3(-3.1f, 0f, -24f), false);
        BuildLamp(world, new Vector3(3.1f, 0f, 13f), false);
        BuildLamp(world, new Vector3(-3.1f, 0f, 25f), false);
        BuildLamp(world, new Vector3(12f, 0f, 3.1f), false);
        BuildLamp(world, new Vector3(-13f, 0f, -3.1f), false);

        // Crate + barrel clusters.
        BuildCrate(world, new Vector3(-6.8f, 0f, -6.2f), 0.85f, 18f);
        BuildCrate(world, new Vector3(-6.0f, 0f, -5.5f), 0.7f, -25f);
        BuildBarrel(world, new Vector3(-7.6f, 0f, -5.2f), new Color(0.35f, 0.48f, 0.62f));
        BuildCrate(world, new Vector3(7.2f, 0f, 6.8f), 0.85f, 40f);
        BuildBarrel(world, new Vector3(8.1f, 0f, 6.1f), new Color(0.62f, 0.38f, 0.22f));
        BuildBarrel(world, new Vector3(8.25f, 0f, 6.9f), new Color(0.35f, 0.48f, 0.62f));
        BuildCrate(world, new Vector3(-8.5f, 0f, 14.5f), 0.8f, -10f);

        // A cart near the south-west house.
        BuildCart(world, new Vector3(-7.6f, 0f, 13.2f), 35f);

        // Hay bales in the south-west field.
        Material hay = Mat(Hay, 0.95f);
        Cyl(world, "HayBale", new Vector3(-18f, 0.62f, 16f), 0.62f, 1.15f, hay, new Vector3(0f, 30f, 90f));
        Cyl(world, "HayBale", new Vector3(-16.6f, 0.62f, 17.4f), 0.62f, 1.15f, hay, new Vector3(0f, -15f, 90f));
        Cyl(world, "HayBale", new Vector3(-17.3f, 1.68f, 16.7f), 0.58f, 1.1f, hay, new Vector3(0f, 70f, 90f));
    }

    private static void BuildCrate(Transform parent, Vector3 pos, float size, float yaw)
    {
        Transform g = Group(parent, "Crate", pos, yaw);
        Material wood = Mat(Wood, 0.8f);
        Material woodDark = Mat(WoodDark, 0.85f);
        Box(g, "CrateBody", new Vector3(0f, size * 0.5f, 0f), Vector3.one * size, wood);
        // Edge battens so it reads as a crate from every side.
        float e = size * 0.5f;
        foreach (float sx in new[] { -1f, 1f })
        {
            Box(g, "Batten", new Vector3(sx * e, size * 0.5f, e), new Vector3(0.08f, size, 0.08f), woodDark, Vector3.zero, false);
            Box(g, "Batten", new Vector3(sx * e, size * 0.5f, -e), new Vector3(0.08f, size, 0.08f), woodDark, Vector3.zero, false);
        }
        Box(g, "BattenTop", new Vector3(0f, size, e), new Vector3(size, 0.08f, 0.08f), woodDark, Vector3.zero, false);
        Box(g, "BattenTop", new Vector3(0f, size, -e), new Vector3(size, 0.08f, 0.08f), woodDark, Vector3.zero, false);
        Box(g, "BattenTop", new Vector3(e, size, 0f), new Vector3(0.08f, 0.08f, size), woodDark, Vector3.zero, false);
        Box(g, "BattenTop", new Vector3(-e, size, 0f), new Vector3(0.08f, 0.08f, size), woodDark, Vector3.zero, false);
    }

    private static void BuildBarrel(Transform parent, Vector3 pos, Color color)
    {
        Transform g = Group(parent, "Barrel", pos, 0f);
        Material mat = Mat(color, 0.55f, 0.35f);
        Cyl(g, "BarrelBody", new Vector3(0f, 0.45f, 0f), 0.34f, 0.9f, mat);
        Material band = Mat(MetalDark, 0.45f, 0.7f);
        Cyl(g, "Band", new Vector3(0f, 0.22f, 0f), 0.355f, 0.07f, band, Vector3.zero, false);
        Cyl(g, "Band", new Vector3(0f, 0.68f, 0f), 0.355f, 0.07f, band, Vector3.zero, false);
        Cyl(g, "Lid", new Vector3(0f, 0.91f, 0f), 0.32f, 0.04f, Mat(StoneLight, 0.5f, 0.4f), Vector3.zero, false);
    }

    private static void BuildCart(Transform parent, Vector3 pos, float yaw)
    {
        Transform g = Group(parent, "Cart", pos, yaw);
        Material wood = Mat(Wood, 0.8f);
        Material woodDark = Mat(WoodDark, 0.85f);
        Box(g, "CartBed", new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 0.12f, 2.6f), wood);
        Box(g, "CartSideL", new Vector3(-0.72f, 1.12f, 0f), new Vector3(0.08f, 0.5f, 2.6f), woodDark);
        Box(g, "CartSideR", new Vector3(0.72f, 1.12f, 0f), new Vector3(0.08f, 0.5f, 2.6f), woodDark);
        Box(g, "CartEnd", new Vector3(0f, 1.12f, -1.28f), new Vector3(1.5f, 0.5f, 0.08f), woodDark);
        // Big spoked-look wheels (torus substitute: flattened cylinders + hub).
        foreach (float x in new[] { -0.85f, 0.85f })
        {
            Cyl(g, "Wheel", new Vector3(x, 0.62f, -0.3f), 0.62f, 0.10f, woodDark, new Vector3(0f, 0f, 90f));
            Cyl(g, "Hub", new Vector3(x, 0.62f, -0.3f), 0.16f, 0.16f, Mat(Wood, 0.8f), new Vector3(0f, 0f, 90f), false);
        }
        // Handles resting toward the ground at the front (+Z).
        Box(g, "HandleL", new Vector3(-0.5f, 0.55f, 1.8f), new Vector3(0.08f, 0.08f, 1.5f), woodDark, new Vector3(24f, 0f, 0f));
        Box(g, "HandleR", new Vector3(0.5f, 0.55f, 1.8f), new Vector3(0.08f, 0.08f, 1.5f), woodDark, new Vector3(24f, 0f, 0f));
        // Sacks of grain.
        Material sack = Mat(new Color(0.72f, 0.60f, 0.40f), 0.9f);
        Sphere(g, "Sack", new Vector3(-0.3f, 1.15f, -0.6f), new Vector3(0.55f, 0.5f, 0.55f), sack);
        Sphere(g, "Sack", new Vector3(0.28f, 1.12f, 0.25f), new Vector3(0.5f, 0.46f, 0.5f), sack);
    }

    // -------------------------------------------------------------------- clouds
    private static void BuildClouds(Transform world)
    {
        Material cloud = Mat(new Color(0.98f, 0.98f, 1f), 1f, 0f, new Color(0.9f, 0.92f, 0.95f), 0.35f);
        for (int i = 0; i < 7; i++)
        {
            var root = new GameObject("Cloud");
            root.transform.SetParent(world, false);
            float x = -60f + i * 18f + (float)(_rng.NextDouble() * 8 - 4);
            float y = 24f + (float)_rng.NextDouble() * 8f;
            float z = (float)(_rng.NextDouble() * 110 - 55);
            root.transform.position = new Vector3(x, y, z);
            int puffs = 3 + _rng.Next(3);
            for (int p = 0; p < puffs; p++)
            {
                float px = (p - puffs * 0.5f) * 2.4f + (float)(_rng.NextDouble() - 0.5f);
                float s = 3.2f + (float)_rng.NextDouble() * 2.4f;
                Sphere(root.transform, "Puff", new Vector3(px, (float)(_rng.NextDouble() - 0.5f) * 0.5f, (float)(_rng.NextDouble() - 0.5f) * 1.6f),
                    new Vector3(s * 1.5f, s * 0.62f, s), cloud, Vector3.zero, false);
            }
            var drift = root.AddComponent<CloudDrift>();
            drift.speed = 0.5f + (float)_rng.NextDouble() * 0.7f;
        }
    }

    // ------------------------------------------------------------------- helpers
    private static Material Mat(Color c, float smoothness = 0.6f, float metallic = 0f)
    {
        return MaterialLibrary.Get(c, smoothness, metallic);
    }

    private static Material Mat(Color c, float smoothness, float metallic, Color emission, float intensity)
    {
        return MaterialLibrary.Get(c, smoothness, metallic, emission, intensity);
    }

    private static Transform Group(Transform parent, string name, Vector3 pos, float yaw)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return go.transform;
    }

    private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        return Box(parent, name, pos, size, mat, Vector3.zero, true);
    }

    private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 rotEuler)
    {
        return Box(parent, name, pos, size, mat, rotEuler, true);
    }

    private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 rotEuler, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rotEuler);
        go.transform.localScale = size;
        if (mat != null)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
        }
        if (!collider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
        }
        return go;
    }

    private static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height, Material mat)
    {
        return Cyl(parent, name, pos, radius, height, mat, Vector3.zero, true);
    }

    private static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, Vector3 rotEuler)
    {
        return Cyl(parent, name, pos, radius, height, mat, rotEuler, true);
    }

    private static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, Vector3 rotEuler, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rotEuler);
        // Unity primitive cylinder: diameter 1, height 2.
        go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        if (mat != null)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
        }
        if (!collider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
        }
        return go;
    }

    private static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        return Sphere(parent, name, pos, size, mat, Vector3.zero, true);
    }

    private static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 rotEuler)
    {
        return Sphere(parent, name, pos, size, mat, rotEuler, true);
    }

    private static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 rotEuler, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rotEuler);
        go.transform.localScale = size;
        if (mat != null)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
        }
        if (!collider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
        }
        return go;
    }

    private static GameObject Cone(Transform parent, string name, Vector3 pos, float radius, float height, Material mat)
    {
        return Cone(parent, name, pos, radius, height, mat, Vector3.zero, true);
    }

    /// <summary>
    /// Cone built from a procedural mesh (Unity's PrimitiveType has no Cone).
    /// The mesh is centred on pos: apex at +height/2, base disc at -height/2.
    /// </summary>
    private static GameObject Cone(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, Vector3 rotEuler, bool collider)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rotEuler);

        Mesh mesh = CreateConeMesh(radius, height);
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var rend = go.AddComponent<MeshRenderer>();
        if (mat != null) rend.sharedMaterial = mat;
        if (collider)
        {
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
        }
        return go;
    }

    private static Mesh CreateConeMesh(float radius, float height)
    {
        const int segments = 14;
        var verts = new List<Vector3>();
        Vector3 apex = new Vector3(0f, height * 0.5f, 0f);
        Vector3 centre = new Vector3(0f, -height * 0.5f, 0f);

        for (int i = 0; i < segments; i++)
        {
            float a0 = i / (float)segments * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, -height * 0.5f, Mathf.Sin(a0) * radius);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, -height * 0.5f, Mathf.Sin(a1) * radius);
            // Side (wound so the normal points outward) and base cap (normal -Y).
            verts.Add(apex); verts.Add(p1); verts.Add(p0);
            verts.Add(centre); verts.Add(p0); verts.Add(p1);
        }

        var mesh = new Mesh();
        mesh.name = "Cone";
        mesh.vertices = verts.ToArray();
        mesh.uv = new Vector2[verts.Count];
        var tris = new int[verts.Count];
        for (int i = 0; i < tris.Length; i++) tris[i] = i;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        return mesh;
    }
}
