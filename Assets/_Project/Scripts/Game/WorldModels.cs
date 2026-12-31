using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Obstacles, scenery and dangers of the worlds added in Stage 4. The rider sees the side that faces -z.</summary>
    public static class WorldModels
    {
        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
        static LowPolyMesh New => new LowPolyMesh();

        public static readonly Color32 Neon = C(0x38F0FF, 10), Pink = C(0xFF4FC8, 10), Lava = C(0xFF7A1E, 0), LavaHot = C(0xFFC23A, 0), Window = C(0xFFD35C, 15);
        static readonly Color32 Marble = C(0xF6F1E6), PotBlue = C(0x1B8FA6), PotDark = C(0x136878), Dark = C(0x5B3A2A), DarkLight = C(0x7A513A);
        static readonly Color32 Obsidian = C(0x3A2B4A), Ash = C(0xD8CDCB), AshDark = C(0xB3A3A4), Sulphur = C(0xFFE04A, 140);
        static readonly Color32 Crystal = C(0xC04CF0, 70), CrystalLight = C(0xF08CFF, 60), CrystalDark = C(0x8A32C8, 110), CaveRock = C(0x4A4F86);
        static readonly Color32 Lilac = C(0x9C86DA), LilacDark = C(0x7B66BE), LilacLight = C(0xC2B2F0), Mint = C(0x8CDD9A), MintDark = C(0x6FC788), Blossom = C(0xFF9CC4), BlossomDark = C(0xF07CB0);
        static readonly Color32 Steel = C(0xC4CAE2), SteelDark = C(0x8A90B8), Night = C(0x2A2A5E);

        // ---- Shared shapes ----

        static void Shard(LowPolyMesh m, Vector3 foot, float r, float h, float leanX, float leanZ, Color32 c, Color32 tip)
        {
            m.Place(foot, new Vector3(leanX, 0, leanZ));
            m.Cone(Vector3.zero, r * 0.8f, r, h * 0.62f, 5, c);
            m.Cone(new Vector3(0, h * 0.62f, 0), r, 0f, h * 0.38f, 5, tip);
            m.Place(Vector3.zero);
        }

        static void Pot(LowPolyMesh m, Vector3 at, float size, Color32 a, Color32 b)
        {
            m.Cone(at, 0.24f * size, 0.5f * size, 0.45f * size, 8, a);
            m.Cone(at + Vector3.up * 0.45f * size, 0.5f * size, 0.24f * size, 0.4f * size, 8, b);
            m.Cone(at + Vector3.up * 0.85f * size, 0.2f * size, 0.3f * size, 0.18f * size, 8, a, C(0x2A1A14));
        }

        static LowPolyMesh Rock(Vector3 size, Color32 c, Color32 top, float y = 0f) => New.Ball(new Vector3(0, y, 0), size, 1, c, 0.13f, top, 0.5f);

        static void Mark(LowPolyMesh m, float y, float z, Color32 c)
        {
            // An exclamation mark that faces the rider.
            m.Box(new Vector3(0, y + 0.18f, z), new Vector3(0.16f, 0.52f, 0.05f), c);
            m.Box(new Vector3(0, y - 0.24f, z), new Vector3(0.17f, 0.17f, 0.05f), c);
        }

        // ---- Obstacles on the ground ----

        public static LowPolyMesh Block(PlaceKind place, int v)
        {
            var m = New;
            switch (place)
            {
                case PlaceKind.Dunes:
                    if (v == 0)
                    {
                        // A broken column.
                        m.Box(new Vector3(0, 0.12f, 0), new Vector3(1.35f, 0.34f, 1.2f), C(0xD9CDB8));
                        for (int i = 0; i < 3; i++) m.Cone(new Vector3(0, 0.28f + i * 0.62f, 0), 0.52f - i * 0.02f, 0.5f - i * 0.02f, 0.58f, 9, i == 1 ? PotBlue : Marble, Marble, i * 0.3f);
                        m.Place(new Vector3(0.06f, 2.12f, 0), new Vector3(0, 20, 9)).Box(Vector3.zero, new Vector3(1.2f, 0.28f, 1.1f), Marble);
                        return m.Place(Vector3.zero);
                    }
                    if (v == 1)
                    {
                        Pot(m, new Vector3(-0.36f, 0, 0.1f), 1f, PotBlue, PotDark); Pot(m, new Vector3(0.4f, 0, 0), 1f, C(0xC63D5E), C(0x9C2A4A));
                        Pot(m, new Vector3(0, 0.95f, 0), 1.1f, PotDark, PotBlue);
                        return m;
                    }
                    if (v == 2) return Rock(new Vector3(0.85f, 1.35f, 0.75f), Dark, C(0xF2CB80), 0.8f);
                    // A market crate with rolled carpets.
                    m.Box(new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1.1f, 1.1f), Dark); m.Box(new Vector3(0, 0.95f, -0.56f), new Vector3(1.44f, 0.14f, 0.05f), DarkLight); m.Box(new Vector3(0, 0.2f, -0.56f), new Vector3(1.44f, 0.14f, 0.05f), DarkLight);
                    for (int i = 0; i < 3; i++) m.Place(new Vector3(-0.42f + i * 0.42f, 0.9f, 0), new Vector3(0, i * 40, i * 7 - 7)).Cone(Vector3.zero, 0.2f, 0.2f, 1.25f + (i % 2) * 0.2f, 8, i == 0 ? C(0xC63D5E) : i == 1 ? C(0x6A3FB0) : PotBlue, Marble);
                    return m.Place(Vector3.zero);

                case PlaceKind.Volcano:
                    if (v == 0) { Shard(m, new Vector3(0, -0.1f, 0), 0.5f, 2.6f, 0, 4, Obsidian, C(0x6B4F86)); Shard(m, new Vector3(-0.42f, -0.1f, -0.1f), 0.32f, 1.7f, 0, 16, C(0x4B3860), Lava); Shard(m, new Vector3(0.45f, -0.1f, 0), 0.32f, 1.4f, 0, -18, C(0x4B3860), Lava); return m; }
                    if (v == 1)
                    {
                        // A small vent.
                        m.Cone(new Vector3(0, -0.1f, 0), 0.86f, 0.46f, 1.35f, 8, AshDark, Lava);
                        m.Cone(new Vector3(0, 1.2f, 0), 0.5f, 0.4f, 0.16f, 8, Lava, LavaHot);
                        m.Cone(new Vector3(0, 1.3f, 0), 0.3f, 0.1f, 0.75f, 6, LavaHot); m.Ball(new Vector3(0.05f, 2.15f, 0), Vector3.one * 0.2f, 1, Lava);
                        for (int i = 0; i < 3; i++) m.Place(new Vector3(-0.4f + i * 0.4f, 0.75f - (i % 2) * 0.2f, -0.62f + (i % 2) * 0.08f), new Vector3(-17, 0, 0)).Box(Vector3.zero, new Vector3(0.12f, 0.8f, 0.08f), Lava);
                        return m.Place(Vector3.zero);
                    }
                    if (v == 2) return Rock(new Vector3(0.88f, 1.35f, 0.8f), AshDark, Ash, 0.8f);
                    if (v == 3) { Shard(m, new Vector3(0.1f, -0.1f, 0), 0.42f, 2.3f, 0, -6, Sulphur, C(0xFFF6A0, 120)); Shard(m, new Vector3(-0.42f, -0.1f, 0), 0.33f, 1.6f, 0, 14, C(0xF2B92C, 160), Sulphur); Shard(m, new Vector3(0.5f, -0.1f, 0.1f), 0.28f, 1.2f, 0, -20, C(0xF2B92C, 160), Sulphur); return m; }
                    return FallingRock();

                case PlaceKind.Town:
                    if (v == 0) return Car();
                    if (v == 1)
                    {
                        // A red phone box.
                        m.Box(new Vector3(0, 1.05f, 0), new Vector3(1.05f, 2.3f, 1f), Models.Red); m.Box(new Vector3(0, 2.28f, 0), new Vector3(1.2f, 0.18f, 1.14f), C(0xB82A28));
                        m.Box(new Vector3(0, 1.98f, -0.52f), new Vector3(0.8f, 0.18f, 0.05f), Models.White);
                        for (int i = 0; i < 6; i++) m.Box(new Vector3((i % 2) * 0.38f - 0.19f, 0.6f + i / 2 * 0.44f, -0.51f), new Vector3(0.3f, 0.36f, 0.05f), C(0xCFEFFF, 110));
                        return m;
                    }
                    if (v == 2)
                    {
                        // A waste container.
                        m.Box(new Vector3(0, 0.7f, 0), new Vector3(1.25f, 1.3f, 1f), C(0x2F9E5B)); m.Place(new Vector3(0, 1.5f, 0.02f), new Vector3(-10, 0, 0)).Box(Vector3.zero, new Vector3(1.45f, 0.2f, 1.2f), C(0x1F7A44)); m.Place(Vector3.zero);
                        m.Box(new Vector3(0, 0.8f, -0.52f), new Vector3(1.26f, 0.2f, 0.05f), Models.Yellow); m.Ball(new Vector3(0.2f, 1.78f, 0), new Vector3(0.42f, 0.34f, 0.4f), 1, C(0x3B3F4C), 0.1f);
                        return m;
                    }
                    return PlaceModels.RiverBlock(1);        // the buoy

                case PlaceKind.Jungle:
                    if (v != 1) return PlaceModels.RiverBlock(v);
                    // A stone idol with bright eyes.
                    m.Box(new Vector3(0, 0.95f, 0), new Vector3(1.25f, 2f, 0.95f), PlaceModels.Stone, 0.86f); m.Box(new Vector3(0, 2.05f, 0), new Vector3(1.4f, 0.34f, 1.1f), PlaceModels.StoneDark, 0.8f); m.Box(new Vector3(0, 2.26f, 0), new Vector3(1.1f, 0.12f, 0.9f), PlaceModels.Grass);
                    for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(0.28f * k, 1.42f, -0.46f), new Vector3(0.34f, 0.24f, 0.08f), C(0xFFD23A, 20)); m.Box(new Vector3(0.28f * k, 1.64f, -0.47f), new Vector3(0.42f, 0.12f, 0.12f), PlaceModels.StoneDark); }
                    m.Box(new Vector3(0, 1.1f, -0.52f), new Vector3(0.24f, 0.42f, 0.2f), PlaceModels.StoneDark); m.Box(new Vector3(0, 0.65f, -0.49f), new Vector3(0.75f, 0.24f, 0.08f), Models.Red);
                    m.Ring(new Vector3(0, 0.03f, 0), 0.85f, 0.1f, 10, 4, PlaceModels.Foam);
                    return m;

                case PlaceKind.IceCave:
                    if (v == 0) return Crystals(1f);
                    if (v == 1)
                    {
                        // A fish frozen in a block.
                        m.Box(new Vector3(0, 0.95f, 0.1f), new Vector3(1.4f, 2.05f, 0.9f), C(0xE9F8FF), 0.92f);
                        m.Box(new Vector3(0, 0.98f, -0.33f), new Vector3(1.14f, 1.5f, 0.1f), C(0x57A9E0, 200), 0.95f);
                        m.Ball(new Vector3(-0.08f, 1f, -0.38f), new Vector3(0.34f, 0.24f, 0.08f), 1, Models.Orange); m.Sheet(new Vector3(0.2f, 1f, -0.42f), new Vector3(0.46f, 1.24f, -0.42f), new Vector3(0.46f, 0.76f, -0.42f), Models.Red); m.Box(new Vector3(-0.24f, 1.05f, -0.47f), Vector3.one * 0.06f, Models.Navy);
                        return m;
                    }
                    if (v == 2) return Rock(new Vector3(0.85f, 1.35f, 0.8f), CaveRock, C(0xEAF6FF), 0.8f);
                    for (int i = 0; i < 3; i++) m.Cone(new Vector3((i - 1) * 0.42f, -0.1f, (i % 2) * 0.12f), 0.42f, 0f, i == 1 ? 2.5f : 1.5f + i * 0.2f, 7, i == 1 ? CrystalDark : CaveRock);
                    m.Ball(new Vector3(0, 0f, 0), new Vector3(0.95f, 0.3f, 0.7f), 1, C(0xEAF6FF));
                    return m;

                case PlaceKind.Sky:
                    if (v == 0) return BlossomTree(false);
                    if (v == 1)
                    {
                        // A little bell tower.
                        m.Box(new Vector3(0, 0.12f, 0), new Vector3(1.4f, 0.32f, 1.2f), LilacDark);
                        for (int k = 0; k < 4; k++) m.Box(new Vector3((k & 1) == 0 ? -0.45f : 0.45f, 1f, (k & 2) == 0 ? -0.35f : 0.35f), new Vector3(0.2f, 1.5f, 0.2f), Lilac);
                        m.Cone(new Vector3(0, 1.7f, 0), 0.95f, 0f, 0.75f, 4, C(0xF0B42E), null, Mathf.PI / 4f); m.Cone(new Vector3(0, 0.85f, 0), 0.34f, 0.14f, 0.5f, 8, Models.Gold); m.Ball(new Vector3(0, 0.82f, 0), Vector3.one * 0.1f, 1, Models.GoldEdge);
                        return m;
                    }
                    if (v == 2) return Rock(new Vector3(0.86f, 1.35f, 0.78f), LilacDark, LilacLight, 0.8f);
                    // A giant mushroom.
                    m.Cone(new Vector3(0, -0.1f, 0), 0.34f, 0.26f, 1.5f, 8, Marble); m.Ball(new Vector3(0, 1.45f, 0), new Vector3(0.85f, 0.8f, 0.8f), 1, C(0xE8508C)); m.Cone(new Vector3(0, 1.2f, 0), 0.8f, 0.84f, 0.2f, 10, C(0xE8508C), C(0xFFE3EE));
                    for (int i = 0; i < 4; i++) m.Ball(new Vector3(-0.45f + i * 0.3f, 1.8f + (i % 2) * 0.2f, -0.56f + (i % 2) * 0.12f), Vector3.one * 0.12f, 1, Models.White);
                    return m;

                default:   // City
                    if (v == 0)
                    {
                        // An air conditioner.
                        m.Box(new Vector3(0, 0.95f, 0), new Vector3(1.4f, 1.8f, 1.1f), Steel); m.Box(new Vector3(0, 1.9f, 0), new Vector3(1.48f, 0.14f, 1.18f), Models.Orange);
                        m.Place(new Vector3(0, 0.95f, -0.56f), new Vector3(-90, 0, 0)).Cone(Vector3.zero, 0.56f, 0.56f, 0.04f, 12, SteelDark, Night); for (int i = 0; i < 2; i++) m.Box(new Vector3(0, 0.07f, 0), i == 0 ? new Vector3(0.98f, 0.04f, 0.18f) : new Vector3(0.18f, 0.04f, 0.98f), Steel);
                        return m.Place(Vector3.zero);
                    }
                    if (v == 1)
                    {
                        // A water tank on legs.
                        for (int k = 0; k < 4; k++) m.Box(new Vector3((k & 1) == 0 ? -0.45f : 0.45f, 0.4f, (k & 2) == 0 ? -0.4f : 0.4f), new Vector3(0.13f, 1f, 0.13f), SteelDark);
                        m.Cone(new Vector3(0, 0.8f, 0), 0.72f, 0.72f, 1.05f, 10, Models.WoodLight); m.Cone(new Vector3(0, 1.2f, 0), 0.745f, 0.745f, 0.16f, 10, Pink); m.Cone(new Vector3(0, 1.85f, 0), 0.82f, 0f, 0.55f, 10, C(0xE05A4A));
                        return m;
                    }
                    if (v == 2)
                    {
                        // A warning sign in neon.
                        m.Box(new Vector3(0, 0.45f, 0), new Vector3(0.2f, 1.1f, 0.2f), SteelDark); m.Box(new Vector3(0, 1.55f, 0), new Vector3(1.4f, 1.35f, 0.3f), C(0x4A2A8E)); 
                        for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(0.66f * k, 1.55f, -0.16f), new Vector3(0.1f, 1.35f, 0.1f), Pink); m.Box(new Vector3(0, 1.55f + 0.63f * k, -0.16f), new Vector3(1.4f, 0.1f, 0.1f), Pink); }
                        Mark(m, 1.55f, -0.18f, C(0xFFE23A, 5));
                        return m;
                    }
                    // Aerials.
                    m.Box(new Vector3(0, 0.3f, 0), new Vector3(1.3f, 0.75f, 1f), SteelDark); m.Cone(new Vector3(-0.25f, 0.6f, 0), 0.08f, 0.05f, 1.9f, 5, Steel); m.Ball(new Vector3(-0.25f, 2.5f, 0), Vector3.one * 0.13f, 1, C(0xFF3040, 0));
                    m.Place(new Vector3(0.28f, 1.15f, -0.1f), new Vector3(-55, 20, 0)).Cone(Vector3.zero, 0.12f, 0.6f, 0.26f, 10, Models.White, Steel); m.Place(Vector3.zero); m.Box(new Vector3(0, 0.42f, -0.52f), new Vector3(1.1f, 0.1f, 0.06f), Neon);
                    return m;
            }
        }

        public static LowPolyMesh Bump(PlaceKind place, int v)
        {
            var m = New;
            switch (place)
            {
                case PlaceKind.Dunes:
                    if (v == 0)
                    {
                        // A skull with horns.
                        m.Ball(new Vector3(0, 0.18f, 0), new Vector3(0.3f, 0.26f, 0.36f), 1, Marble); m.Box(new Vector3(0, 0.12f, -0.4f), new Vector3(0.26f, 0.22f, 0.3f), Marble, 0.8f);
                        for (int k = -1; k <= 1; k += 2) { m.Place(new Vector3(0.24f * k, 0.28f, 0.05f), new Vector3(0, 0, -62f * k)).Cone(Vector3.zero, 0.09f, 0f, 0.5f, 5, C(0xD8C7A0)); m.Place(Vector3.zero).Box(new Vector3(0.13f * k, 0.24f, -0.3f), Vector3.one * 0.1f, Dark); }
                        return m;
                    }
                    if (v == 1) { Pot(m, Vector3.zero, 0.55f, PotBlue, PotDark); Pot(m, new Vector3(0.4f, 0, 0.1f), 0.4f, C(0xC63D5E), C(0x9C2A4A)); return m; }
                    if (v == 2) return Rock(new Vector3(0.6f, 0.4f, 0.5f), Dark, DarkLight, 0.05f);
                    m.Place(new Vector3(-0.4f, 0.22f, 0), new Vector3(0, 15, -90)).Cone(Vector3.zero, 0.26f, 0.26f, 0.85f, 9, Marble, C(0xD9CDB8));
                    return m.Place(Vector3.zero);
                case PlaceKind.Volcano:
                    if (v == 0) { Shard(m, new Vector3(-0.1f, -0.1f, 0), 0.26f, 0.65f, 0, 10, Sulphur, C(0xFFF6A0, 120)); Shard(m, new Vector3(0.3f, -0.1f, 0), 0.2f, 0.48f, 0, -16, Sulphur, C(0xFFF6A0, 120)); return m; }
                    if (v == 1) return Rock(new Vector3(0.6f, 0.42f, 0.5f), AshDark, Ash, 0.05f);
                    if (v == 2) { m.Cone(new Vector3(0, -0.05f, 0), 0.62f, 0.4f, 0.36f, 8, AshDark, Lava); m.Ball(new Vector3(0, 0.32f, 0), new Vector3(0.3f, 0.14f, 0.3f), 1, LavaHot); return m; }
                    m.Ball(new Vector3(-0.2f, 0.08f, 0), new Vector3(0.42f, 0.36f, 0.4f), 1, Obsidian, 0.12f, Lava, 0.7f); m.Ball(new Vector3(0.34f, 0.04f, 0.1f), new Vector3(0.3f, 0.26f, 0.3f), 1, Ash, 0.1f);
                    return m;
                case PlaceKind.Town:
                    if (v == 0)
                    {
                        // A rubber duck.
                        m.Ball(new Vector3(0, 0.12f, 0.08f), new Vector3(0.42f, 0.26f, 0.48f), 1, Models.Yellow); m.Ball(new Vector3(0, 0.48f, -0.22f), Vector3.one * 0.24f, 1, Models.Yellow); m.Place(new Vector3(0, 0.45f, -0.42f), new Vector3(-90, 0, 0)).Cone(Vector3.zero, 0.12f, 0.04f, 0.18f, 6, Models.Orange); m.Place(Vector3.zero);
                        for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(0.1f * k, 0.56f, -0.42f), Vector3.one * 0.06f, Models.Navy);
                    }
                    else if (v == 1) m.Ring(new Vector3(0, 0.16f, 0), 0.42f, 0.19f, 12, 6, C(0x33363F), C(0x33363F), C(0x454955));
                    else if (v == 2) { m.Box(new Vector3(0, 0.04f, 0), new Vector3(0.8f, 0.12f, 0.8f), Models.Orange); m.Cone(new Vector3(0, 0.08f, 0), 0.3f, 0.2f, 0.25f, 8, Models.Orange); m.Cone(new Vector3(0, 0.33f, 0), 0.2f, 0.13f, 0.17f, 8, Models.White); m.Cone(new Vector3(0, 0.5f, 0), 0.13f, 0.06f, 0.2f, 8, Models.Orange); }
                    else { m.Place(new Vector3(0, 0.14f, 0), new Vector3(9, 24, 5)).Box(Vector3.zero, new Vector3(0.95f, 0.5f, 0.8f), Models.WoodLight); m.Box(new Vector3(0, 0, -0.41f), new Vector3(1f, 0.12f, 0.05f), Models.Wood); m.Place(Vector3.zero); }
                    m.Ring(new Vector3(0, 0.02f, 0), 0.68f, 0.06f, 10, 4, PlaceModels.Foam);
                    return m;
                case PlaceKind.Jungle: return PlaceModels.RiverBump(v);
                case PlaceKind.IceCave:
                    if (v == 0) return Crystals(0.3f);
                    if (v == 1) return Rock(new Vector3(0.6f, 0.42f, 0.5f), CaveRock, C(0x6F76B8), 0.05f);
                    if (v == 2) { for (int i = 0; i < 3; i++) m.Place(new Vector3(-0.34f + i * 0.34f, 0.12f, (i % 2) * 0.2f), new Vector3(20 * i, 30 * i, 15)).Box(Vector3.zero, Vector3.one * (0.42f - i * 0.05f), i == 1 ? CrystalDark : C(0xEAF6FF)); return m.Place(Vector3.zero); }
                    for (int i = 0; i < 3; i++) m.Cone(new Vector3(-0.35f + i * 0.35f, -0.05f, 0), 0.2f, 0f, 0.42f + (i % 2) * 0.12f, 6, CrystalDark);
                    return m;
                case PlaceKind.Sky:
                    if (v == 0 || v == 3) { for (int i = 0; i < 2; i++) { float x = -0.22f + i * 0.5f, s = 1f - i * 0.3f; m.Cone(new Vector3(x, -0.05f, 0), 0.1f * s, 0.08f * s, 0.32f * s, 6, Marble); m.Ball(new Vector3(x, 0.32f * s, 0), new Vector3(0.36f, 0.26f, 0.36f) * s, 1, v == 0 ? C(0xE8508C) : C(0x6A4FC8)); } return m; }
                    if (v == 1) return Rock(new Vector3(0.6f, 0.42f, 0.5f), LilacDark, LilacLight, 0.05f);
                    m.Cone(Vector3.zero, 0.5f, 0.42f, 0.4f, 9, C(0x8A5A3C), Models.WoodLight);
                    return m;
                default:
                    if (v == 0) { m.Cone(Vector3.zero, 0.3f, 0.3f, 0.3f, 8, Steel); m.Cone(new Vector3(0, 0.3f, 0), 0.46f, 0.2f, 0.18f, 8, Steel); m.Cone(new Vector3(0, 0.08f, 0), 0.33f, 0.33f, 0.08f, 8, Neon); return m; }
                    if (v == 1) { m.Box(new Vector3(0, 0.18f, 0), new Vector3(1f, 0.42f, 0.7f), Steel); m.Box(new Vector3(0, 0.2f, -0.36f), new Vector3(0.8f, 0.12f, 0.05f), Pink); return m; }
                    if (v == 2) { m.Place(new Vector3(-0.6f, 0.2f, 0), new Vector3(0, 0, -90)).Cone(Vector3.zero, 0.2f, 0.2f, 1.2f, 8, Models.Orange, Steel); return m.Place(Vector3.zero); }
                    m.Ball(new Vector3(-0.2f, 0.12f, 0), new Vector3(0.38f, 0.34f, 0.36f), 1, SteelDark, 0.12f); m.Box(new Vector3(0.32f, 0.16f, 0), new Vector3(0.45f, 0.36f, 0.45f), Models.WoodLight);
                    return m;
            }
        }

        static LowPolyMesh Crystals(float k)
        {
            var m = New;
            Shard(m, new Vector3(0.05f, -0.1f, 0), Mathf.Lerp(0.2f, 0.42f, k), 2.5f * k + 0.05f, 0, -4, Crystal, CrystalLight);
            Shard(m, new Vector3(-0.4f, -0.1f, 0), Mathf.Lerp(0.16f, 0.3f, k), 1.6f * k + 0.05f, 0, 18, CrystalDark, Crystal);
            Shard(m, new Vector3(0.44f, -0.1f, 0), Mathf.Lerp(0.16f, 0.3f, k), 1.8f * k, 0, -18, CrystalDark, CrystalLight);
            return m;
        }

        static LowPolyMesh FallingRock()
        {
            var m = New.Ball(new Vector3(0, 0.75f, 0), new Vector3(0.82f, 0.98f, 0.82f), 1, Obsidian, 0.15f);
            for (int i = 0; i < 6; i++)
            {
                m.At = Matrix4x4.TRS(new Vector3(0, 0.8f, 0), Quaternion.Euler(i * 47f, i * 61f, 0), Vector3.one);
                m.Box(new Vector3(0, 0, -0.78f), new Vector3(0.14f, 0.62f, 0.2f), i % 2 == 0 ? Lava : LavaHot);
            }
            m.Place(Vector3.zero);
            m.Cone(new Vector3(0, 1.6f, 0), 0.4f, 0f, 0.8f, 6, Lava);
            return m;
        }

        /// <summary>Shows on the ground where a rock will land.</summary>
        public static LowPolyMesh Target()
        {
            var m = New.Ring(new Vector3(0, 0.04f, 0), 0.95f, 0.09f, 14, 4, C(0xFF3A1E, 0), LavaHot);
            m.Ring(new Vector3(0, 0.04f, 0), 0.45f, 0.08f, 10, 4, C(0xFF3A1E, 0));
            return m;
        }

        static LowPolyMesh Car()
        {
            var m = New;
            // Seen from behind, floating with its nose down.
            m.Box(new Vector3(0, 0.62f, 0), new Vector3(1.45f, 0.8f, 2f), Models.Yellow, 0.94f); m.Box(new Vector3(0, 1.3f, 0.05f), new Vector3(1.24f, 0.66f, 1.2f), Models.Yellow, 0.82f);
            m.Box(new Vector3(0, 1.32f, -0.56f), new Vector3(0.96f, 0.4f, 0.08f), C(0x2C3A54)); m.Box(new Vector3(0, 1.32f, 0.05f), new Vector3(1.2f, 0.38f, 0.8f), C(0x2C3A54), 0.9f);
            m.Box(new Vector3(0, 1.74f, 0), new Vector3(0.5f, 0.2f, 0.26f), C(0xFFF3C0, 40)); m.Box(new Vector3(0, 0.45f, -1f), new Vector3(1.5f, 0.2f, 0.1f), C(0x4A4E5A));
            for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(0.52f * k, 0.78f, -1f), new Vector3(0.26f, 0.18f, 0.06f), C(0xFF3030, 40)); m.Box(new Vector3(0.7f * k, 0.25f, -0.62f), new Vector3(0.16f, 0.5f, 0.5f), C(0x2A2C34)); }
            for (int i = 0; i < 6; i++) m.Box(new Vector3(-0.6f + i * 0.24f, 0.6f, -0.99f), new Vector3(0.12f, 0.1f, 0.05f), i % 2 == 0 ? C(0x22242C) : Models.White);
            m.Ring(new Vector3(0, 0.03f, 0), 1f, 0.09f, 12, 4, PlaceModels.Foam);
            return m;
        }

        /// <summary>The bar to duck under; vines in the jungle, a red and white gate everywhere else.</summary>
        public static LowPolyMesh LowBar(PlaceKind place)
        {
            if (place != PlaceKind.Jungle) return Models.LowBar(place == PlaceKind.Snow || place == PlaceKind.IceCave);
            var m = New;
            // A fallen trunk between the banks, with vines that hold a plank. The origin is the trunk, so the vines can swing.
            m.Place(new Vector3(-9f, 0, 0), new Vector3(0, 0, -90)).Cone(Vector3.zero, 0.42f, 0.34f, 18f, 8, Models.WoodDark, Models.WoodLight); m.Place(Vector3.zero);
            for (int i = 0; i < 9; i++) m.Ball(new Vector3(-8f + i * 2f, 0.3f, 0), new Vector3(0.9f, 0.4f, 0.7f), 1, C(0x2C5E30), 0.1f);
            for (int i = 0; i < 9; i++) m.Crown(new Vector3(-8f + i * 2f, 0.34f, 0), new Vector3(1f, 0.42f, 0.75f), 12, 0.5f, C(0x2C5E30), C(0x7DB24C), 40 + i);
            float low = 1.1f - VineTop;
            for (int i = 0; i < 14; i++)
            {
                float x = -5.2f + i * 0.8f, end = low + 0.12f * (i % 3);
                m.Box(new Vector3(x, end * 0.5f, 0), new Vector3(0.09f, -end, 0.09f), i % 2 == 0 ? C(0x2F7F3B) : C(0x4FA043));
                for (int k = 1; k <= 3; k++) m.Ball(new Vector3(x + (k % 2 == 0 ? 0.1f : -0.1f), end * k / 3.1f, 0.05f), new Vector3(0.2f, 0.11f, 0.16f), 0, k % 2 == 0 ? PlaceModels.LeafLight : PlaceModels.Leaf);
            }
            const int n = 11;
            for (int i = 0; i < n; i++)
            {
                float w = 10.4f / n, x = -5.2f + w * (i + 0.5f), y = 1.8f - VineTop;
                m.Box(new Vector3(x, y, -0.12f), new Vector3(w, 0.8f, 0.12f), i % 2 == 0 ? Models.Red : Models.White);
                m.Tri(new Vector3(x - w * 0.34f, y + 0.24f, -0.2f), new Vector3(x + w * 0.34f, y + 0.24f, -0.2f), new Vector3(x, y - 0.28f, -0.2f), i % 2 == 0 ? Models.White : Models.Red);
            }
            return m;
        }

        public const float VineTop = 4.7f;

        /// <summary>Something round that rolls from side to side.</summary>
        public static LowPolyMesh Roller(PlaceKind place)
        {
            Color32 a, b, band;
            switch (place)
            {
                case PlaceKind.Dunes: a = Marble; b = C(0xD9CDB8); band = PotBlue; break;
                case PlaceKind.Volcano: a = Obsidian; b = Lava; band = Lava; break;
                case PlaceKind.Town: a = C(0x3E7FD0); b = Steel; band = Models.Yellow; break;
                case PlaceKind.IceCave: a = CrystalDark; b = CrystalLight; band = CrystalLight; break;
                case PlaceKind.Sky: a = Lilac; b = LilacLight; band = Models.Gold; break;
                case PlaceKind.City: a = SteelDark; b = Steel; band = Pink; break;
                default: return Models.RollingLog();
            }
            var m = New.Place(new Vector3(0, 0, -1.3f), new Vector3(90, 0, 0));
            m.Cone(Vector3.zero, 0.64f, 0.64f, 2.6f, 10, a, b); m.Cone(new Vector3(0, 0.3f, 0), 0.68f, 0.68f, 0.26f, 10, band); m.Cone(new Vector3(0, 2.04f, 0), 0.68f, 0.68f, 0.26f, 10, band);
            m.Place(Vector3.zero).Box(new Vector3(0.6f, 0.1f, 0), new Vector3(0.24f, 0.2f, 1f), b);
            return m;
        }

        // ---- Special features ----

        /// <summary>A dune or a waterfall across the whole slope.</summary>
        public static LowPolyMesh Hill(PlaceKind place)
        {
            bool water = place == PlaceKind.Jungle;
            var m = New;
            float len = Tuning.HillLength, top = Tuning.HillHeight, w = 6.6f;
            const int steps = 6, across = 6;
            Vector3 P(int i, int k) => new Vector3(-w + 2f * w * i / across, top * k / steps + 0.03f, len * (k / (float)steps - 0.5f));
            m.Skin = water ? Surface.Water : Surface.Earth;
            for (int k = 0; k < steps; k++)
                for (int i = 0; i < across; i++)
                {
                    var c = water ? k % 2 == 0 ? C(0x2C9DB8) : C(0x3AAEC4) : k % 2 == 0 ? C(0xFFE0A0) : C(0xF7CF86);
                    if (k == steps - 1) c = water ? PlaceModels.Foam : C(0xFFF0C8);
                    m.Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), c);
                }
            m.Smooth().Of(null);
            for (int k = 0; k < 3; k++)
            {
                // Arrows that say "jump here".
                float a = 0.16f + k * 0.24f; Vector3 Q(float x, float t) => new Vector3(x, top * t + 0.07f, len * (t - 0.5f));
                var c = water ? Models.White : Models.Orange;
                m.Quad(Q(-1.5f, a), Q(-1.5f, a + 0.09f), Q(0, a + 0.2f), Q(0, a + 0.11f), c); m.Quad(Q(0, a + 0.11f), Q(0, a + 0.2f), Q(1.5f, a + 0.09f), Q(1.5f, a), c);
            }
            m.Quad(new Vector3(w, -0.4f, len * 0.5f), new Vector3(w, top, len * 0.5f), new Vector3(-w, top, len * 0.5f), new Vector3(-w, -0.4f, len * 0.5f), water ? PlaceModels.WaterDeep : C(0xD79C48));
            for (int k = -1; k <= 1; k += 2)
            {
                m.Sheet(new Vector3(w * k, -0.4f, -len * 0.5f), new Vector3(w * k, top, len * 0.5f), new Vector3(w * k, -0.4f, len * 0.5f), water ? PlaceModels.WaterDeep : C(0xD79C48));
                if (water) for (int i = 0; i < 3; i++) m.Ball(new Vector3((5.9f + 0.4f * i) * k, 0.2f + i * 0.4f, -2.6f + i * 2.9f), new Vector3(0.8f, 0.9f, 1.1f), 1, PlaceModels.Stone, 0.14f, PlaceModels.Grass, 0.5f);
            }
            if (water) for (int i = 0; i < 9; i++) m.Ball(new Vector3(-w + 1.5f * i + 0.5f, 0.1f, len * 0.5f + 0.5f), new Vector3(0.7f, 0.3f, 0.5f), 1, PlaceModels.Foam, 0.1f);
            return m;
        }

        public static LowPolyMesh SinkingSand()
        {
            var m = New;
            Color32[] c = { C(0xB97F3C), C(0xA56B30), C(0x8C5626), C(0x6E411C) };
            for (int i = 0; i < 4; i++) m.Cone(new Vector3(0, 0.02f + i * 0.012f, 0), 1.05f - i * 0.25f, 1.05f - i * 0.25f, 0.01f, 12, c[i], c[i]);
            for (int i = 0; i < 3; i++) for (int k = 0; k < 4; k++)
                {
                    float a = i * 2.09f + k * 0.42f, b = a + 0.42f, r = 0.95f - k * 0.2f;
                    Vector3 P(float t, float d) => new Vector3(Mathf.Cos(t) * d, 0.075f, Mathf.Sin(t) * d);
                    m.Quad(P(a, r - 0.09f), P(b, r - 0.29f), P(b, r - 0.2f), P(a, r), C(0xE9BE74));
                }
            return m;
        }

        /// <summary>A piece of flat roof that can be ridden on.</summary>
        public static LowPolyMesh Deck(int v)
        {
            float w = Tuning.DeckHalfWidth, half = CourseGenerator.RailHalf, top = Tuning.DeckTop;
            var m = New;
            var wall = v == 0 ? C(0xF0C9A0) : C(0xE8A08A);
            m.Of(Surface.Brick).Box(new Vector3(0, top * 0.5f - 0.35f, 0), new Vector3(w * 2f - 0.16f, top + 0.6f, half * 2f), wall, 1f).Of(null);
            m.Box(new Vector3(0, top - 0.09f, 0), new Vector3(w * 2f, 0.18f, half * 2f), C(0xC0503E));
            for (int i = 0; i < 3; i++) m.Box(new Vector3(0, top + 0.005f, -half + 0.5f + i), new Vector3(w * 2f - 0.3f, 0.03f, 0.5f), C(0xDB6A52));
            for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3((w - 0.02f) * k, 0.75f, 0), new Vector3(0.12f, 0.62f, 1.1f), Window); m.Box(new Vector3((w + 0.02f) * k, 0.4f, 0), new Vector3(0.14f, 0.1f, 1.3f), Models.White); }
            m.Box(new Vector3(0, 0.72f, -half), new Vector3(1.1f, 0.6f, 0.06f), Window);
            for (int i = 0; i < 6; i++) m.Box(new Vector3(-1.4f + i * 0.56f, top - 0.28f, -half - 0.02f), new Vector3(0.56f, 0.2f, 0.06f), i % 2 == 0 ? Models.Red : Models.White);
            return m;
        }

        public static LowPolyMesh BouncyCloud()
        {
            var m = New;
            for (int i = 0; i < 9; i++) { float a = i * 0.698f; m.Ball(new Vector3(Mathf.Cos(a) * 1.15f, 0.12f, Mathf.Sin(a) * 0.7f), new Vector3(0.55f, 0.36f, 0.46f), 1, i % 2 == 0 ? Models.White : C(0xFFD6EA), 0.05f); }
            m.Ball(new Vector3(0, 0.16f, 0), new Vector3(1.2f, 0.36f, 0.75f), 1, C(0xFFF4FA));
            for (int i = 0; i < 2; i++) { float z = -0.45f + i * 0.45f; m.Quad(new Vector3(-0.6f, 0.56f, z), new Vector3(-0.6f, 0.58f, z + 0.2f), new Vector3(0, 0.58f, z + 0.55f), new Vector3(0, 0.56f, z + 0.35f), Models.Orange); m.Quad(new Vector3(0, 0.56f, z + 0.35f), new Vector3(0, 0.58f, z + 0.55f), new Vector3(0.6f, 0.58f, z + 0.2f), new Vector3(0.6f, 0.56f, z), Models.Orange); }
            return m;
        }

        public static LowPolyMesh WindHoop()
        {
            var m = New.Place(Vector3.zero, new Vector3(90, 0, 0));
            m.Ring(Vector3.zero, 2.3f, 0.09f, 20, 4, C(0xFFFFFF, 60), C(0x9FE8FF, 60), C(0xFFFFFF, 60), C(0xFFB8DC, 60));
            m.Place(Vector3.zero);
            for (int i = 0; i < 3; i++) m.Place(Quaternion.Euler(0, 0, i * 120f) * new Vector3(0, 2.3f, 0), new Vector3(0, 0, i * 120f)).Ball(Vector3.zero, new Vector3(0.5f, 0.24f, 0.3f), 1, Models.White);
            return m.Place(Vector3.zero);
        }

        // ---- Scenery ----

        public static LowPolyMesh Palm(float lean)
        {
            var m = New;
            Vector3 at = Vector3.zero;
            // Rings of old leaf stems make the trunk rough.
            for (int i = 0; i < 9; i++) { m.Place(at, new Vector3(0, 0, -lean * i * 0.56f)).Cone(new Vector3(0, -0.04f, 0), 0.155f - i * 0.008f, 0.185f - i * 0.008f, 0.38f, 7, i % 2 == 0 ? Models.Wood : C(0x8A5A3C)); at = m.At.MultiplyPoint3x4(new Vector3(0, 0.34f, 0)); }
            m.Place(at);
            for (int i = 0; i < 13; i++)
            {
                // Each leaf bends down in three steps; the older ones hang lower.
                bool old = i >= 8; float turn = i * 137.5f, up = old ? 0.12f : 0.5f, l = old ? 1.5f : 1.75f;
                var r = Quaternion.Euler(0, turn, 0); Vector3 a = Vector3.zero, b = r * new Vector3(0, up, l * 0.36f), c = r * new Vector3(0, up * 0.95f, l * 0.72f), d = r * new Vector3(0, up * 0.95f - 0.62f, l * 1.08f);
                Color32 dark = old ? C(0x5E7A32) : C(0x2E6E34), light = old ? C(0x9AA04A) : C(0x6DB04E); var mid = Color32.Lerp(dark, light, 0.5f); var under = new Vector3(0, -1.2f, 0);
                m.Branch(a, b, 0.34f, 0.35f, 2, dark, mid, under, 0f, 0.36f); m.Branch(b, c, 0.34f, 0.45f, 2, mid, light, under, 0.36f, 0.7f); m.Branch(c, d, 0.34f, 0.55f, 2, light, light, under, 0.7f, 1f);
            }
            for (int i = 0; i < 4; i++) m.Ball(Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, -0.08f, 0.17f), Vector3.one * 0.12f, 1, Dark);
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh Tent()
        {
            var m = New;
            for (int i = 0; i < 8; i++)
            {
                Vector3 P(float r, float y, int k) { float a = k / 8f * Mathf.PI * 2f; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
                var c = i % 2 == 0 ? C(0x6A3FB0) : C(0xFFE3B0);
                m.Quad(P(1.9f, -0.2f, i), P(2f, 1.5f, i), P(2f, 1.5f, i + 1), P(1.9f, -0.2f, i + 1), c); m.Tri(P(2.25f, 1.45f, i), new Vector3(0, 3.4f, 0), P(2.25f, 1.45f, i + 1), i % 2 == 0 ? C(0x1B8FA6) : C(0xFFF2D2));
            }
            m.Cone(new Vector3(0, 3.3f, 0), 0.06f, 0.05f, 0.9f, 5, Dark); m.Sheet(new Vector3(0, 4.2f, 0), new Vector3(0.8f, 3.95f, 0), new Vector3(0, 3.7f, 0), Models.Red);
            return m;
        }

        public static LowPolyMesh Ruin()
        {
            var m = New;
            for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(1.3f * k, 0, 0), new Vector3(1.1f, 0.5f, 1.1f), C(0xD9CDB8)); m.Cone(new Vector3(1.3f * k, 0.2f, 0), 0.42f, 0.36f, k < 0 ? 3.4f : 3.4f, 8, Marble); }
            m.Box(new Vector3(0, 3.8f, 0), new Vector3(3.9f, 0.45f, 1.1f), Marble); m.Box(new Vector3(-0.4f, 4.2f, 0), new Vector3(2.4f, 0.4f, 0.9f), C(0xE4D9C4), 0.8f);
            return m;
        }

        public static LowPolyMesh MiniVolcano()
        {
            var m = New.Cone(new Vector3(0, -0.6f, 0), 2.6f, 0.9f, 3.6f, 14, C(0x57424E), Lava);
            m.Cone(new Vector3(0, 2.95f, 0), 1f, 0.8f, 0.2f, 9, Lava, LavaHot);
            for (int i = 0; i < 5; i++) { m.Place(Vector3.zero, new Vector3(0, i * 72f + 14f, 0)); float r0 = 0.98f, y0 = 3f, r1 = 1.95f, y1 = 1f + (i % 2) * 0.6f; m.Quad(new Vector3(-0.22f, y1, r1), new Vector3(-0.3f, y0, r0), new Vector3(0.3f, y0, r0), new Vector3(0.1f, y1, r1), Lava); m.Quad(new Vector3(0.1f, y1, r1), new Vector3(0.3f, y0, r0), new Vector3(-0.3f, y0, r0), new Vector3(-0.22f, y1, r1), Lava); }
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh BurntTree()
        {
            var m = New; var c = C(0x33262E);
            PlaceModels.Trunk(m, 2.7f, 0.17f, c, 0);
            for (int i = 0; i < 6; i++)
            {
                m.Place(new Vector3(0, 0.95f + i * 0.28f, 0), new Vector3(0, i * 137f, 52f - i * 3f)); float l = 1.15f - i * 0.12f; m.Cone(Vector3.zero, 0.075f, 0.03f, l, 6, c);
                var end = m.At; for (int k = -1; k <= 1; k += 2) { m.At = end * Matrix4x4.TRS(new Vector3(0, l * (0.55f + 0.2f * k), 0), Quaternion.Euler(34f * k, 0, 24f), Vector3.one); m.Cone(Vector3.zero, 0.035f, 0.008f, l * 0.55f, 5, c); }
            }
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh Basalt()
        {
            var m = New; m.Round = false;
            for (int i = 0; i < 7; i++) { float a = i * 1.05f; float h = 1f + (i * 37 % 5) * 0.45f; m.Cone(i == 6 ? new Vector3(0, -0.3f, 0) : new Vector3(Mathf.Cos(a) * 0.72f, -0.3f, Mathf.Sin(a) * 0.72f), 0.4f, 0.4f, i == 6 ? 3f : h, 6, i % 2 == 0 ? C(0x5C4A5A) : C(0x4C3C4C), C(0x8A7480)); }
            return m;
        }

        /// <summary>A house of a wet little town; the front is the side that faces -z.</summary>
        public static LowPolyMesh House(int v)
        {
            Color32[] walls = { C(0xC99A66), C(0xB0604E), C(0x8AA398), C(0xD8CBB4) }, roofs = { C(0x8C4436), C(0x4C5468), C(0x94503C), C(0x5C4650) };
            var m = New; float h = v % 2 == 0 ? 5.2f : 6.8f, w = 7.4f, d = 5f, front = -d * 0.5f;
            Color32 stone = C(0x8D8B8A), frame = C(0xEDE9E0), glass = C(0x35485C), wood = v % 2 == 0 ? C(0x2F5E62) : C(0x7C2F2A);
            m.Of(Surface.Brick).Box(new Vector3(0, h * 0.5f - 0.5f, 0), new Vector3(w, h + 1f, d), walls[v]).Box(new Vector3(0, -0.2f, 0), new Vector3(w + 0.16f, 1.5f, d + 0.16f), stone);
            Vector3 a = new Vector3(-w * 0.5f - 0.3f, h - 0.1f, front - 0.45f), b = new Vector3(w * 0.5f + 0.3f, h - 0.1f, front - 0.45f), c = new Vector3(-w * 0.5f - 0.3f, h + 2.4f, 0), e = new Vector3(w * 0.5f + 0.3f, h + 2.4f, 0), f = new Vector3(-w * 0.5f - 0.3f, h - 0.1f, d * 0.5f + 0.45f), g = new Vector3(w * 0.5f + 0.3f, h - 0.1f, d * 0.5f + 0.45f), t = Vector3.up * 0.2f;
            m.Sheet(a, f, c, walls[v]); m.Sheet(b, g, e, walls[v]);
            m.Of(Surface.Roof); m.Quad(a + t, c + t, e + t, b + t, roofs[v]); m.Quad(g + t, e + t, c + t, f + t, roofs[v]); m.Of(null);
            // The edge of the roof, gutters and rain pipes.
            m.Quad(a, a + t, b + t, b, frame); m.Quad(a, c, c + t, a + t, frame); m.Quad(c, f, f + t, c + t, frame); m.Quad(b + t, e + t, e, b, frame); m.Quad(e + t, g + t, g, e, frame);
            m.Box(new Vector3(0, h + 2.62f, 0), new Vector3(w + 0.7f, 0.16f, 0.3f), roofs[v]); m.Box(new Vector3(0, h - 0.12f, front - 0.5f), new Vector3(w + 0.6f, 0.16f, 0.16f), C(0x5A6068));
            for (int k = -1; k <= 1; k += 2) m.Cone(new Vector3((w * 0.5f - 0.15f) * k, 0, front - 0.12f), 0.07f, 0.07f, h - 0.1f, 6, C(0x5A6068));
            m.Of(Surface.Brick).Box(new Vector3(2.2f, h + 2.1f, 0.6f), new Vector3(0.85f, 2.3f, 0.85f), C(0x8A5446)).Of(null).Box(new Vector3(2.2f, h + 3.28f, 0.6f), new Vector3(1.02f, 0.16f, 1.02f), stone);
            for (int k = -1; k <= 1; k += 2) m.Cone(new Vector3(2.2f + 0.2f * k, h + 3.3f, 0.6f), 0.13f, 0.1f, 0.35f, 7, C(0xA65F42));
            int floors = v % 2 == 0 ? 2 : 3;
            for (int y = 0; y < floors; y++) for (int i = 0; i < 3; i++)
                {
                    if (y == 0 && i == 1) continue;
                    var p = new Vector3(-2.4f + i * 2.4f, 1.55f + y * 2f, front); bool on = (i + y + v) % 3 != 0;
                    m.Box(p, new Vector3(1.28f, 1.5f, 0.14f), frame); m.Box(p + Vector3.back * 0.04f, new Vector3(1.06f, 1.28f, 0.12f), on ? Window : glass);
                    m.Box(p + Vector3.back * 0.09f, new Vector3(0.07f, 1.3f, 0.06f), frame); m.Box(p + new Vector3(0, 0.12f, -0.09f), new Vector3(1.08f, 0.07f, 0.06f), frame); m.Box(p + new Vector3(0, -0.82f, -0.12f), new Vector3(1.5f, 0.12f, 0.32f), stone);
                    if (y > 0) for (int k = -1; k <= 1; k += 2) m.Of(Surface.Wood).Box(p + new Vector3(0.9f * k, 0, -0.05f), new Vector3(0.42f, 1.46f, 0.09f), wood).Of(null);
                    // Flowers below some of the windows.
                    if (y == 1 && i != 1) { m.Box(p + new Vector3(0, -0.68f, -0.24f), new Vector3(1.2f, 0.2f, 0.24f), Models.WoodDark); for (int k = 0; k < 3; k++) { var q = p + new Vector3(-0.4f + k * 0.4f, -0.42f, -0.27f); m.Card(q + new Vector3(-0.3f, -0.24f, 0), q + new Vector3(0.3f, -0.24f, 0), q + new Vector3(0.3f, 0.26f, -0.08f), q + new Vector3(-0.3f, 0.26f, -0.08f), 0, C(0x3E7A3A), k % 2 == 0 ? C(0xE0566A) : C(0xF0B8C4), q + Vector3.forward, 0.1f, 0.3f); } }
                }
            m.Box(new Vector3(0, 1.3f, front), new Vector3(1.4f, 2.7f, 0.18f), frame).Of(Surface.Wood).Box(new Vector3(0, 1.25f, front - 0.05f), new Vector3(1.12f, 2.4f, 0.16f), wood).Of(null);
            m.Box(new Vector3(0, 2.1f, front - 0.12f), new Vector3(0.7f, 0.45f, 0.08f), Window); m.Ball(new Vector3(0.4f, 1.2f, front - 0.17f), Vector3.one * 0.06f, 1, Models.Gold); m.Box(new Vector3(0, 0.1f, front - 0.45f), new Vector3(1.7f, 0.22f, 0.8f), stone);
            if (v % 2 == 0) for (int i = 0; i < 6; i++) m.Place(new Vector3(-0.95f + i * 0.38f, 2.95f, front - 0.5f), new Vector3(-28, 0, 0)).Box(Vector3.zero, new Vector3(0.37f, 0.06f, 1.05f), i % 2 == 0 ? C(0xB8413A) : C(0xEFE9DC));
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh StreetLamp()
        {
            var m = New; var c = C(0x33404E);
            m.Cone(new Vector3(0, -0.2f, 0), 0.2f, 0.09f, 0.7f, 7, c); m.Cone(new Vector3(0, 0.4f, 0), 0.08f, 0.07f, 3.4f, 6, c); m.Cone(new Vector3(0, 3.75f, 0), 0.2f, 0.32f, 0.55f, 6, C(0xFFE08A, 0)); m.Cone(new Vector3(0, 4.3f, 0), 0.42f, 0f, 0.35f, 6, c);
            return m;
        }

        public static LowPolyMesh JungleTree(int v)
        {
            var m = New;
            float h = 3.2f + v * 0.9f;
            PlaceModels.Trunk(m, h, 0.27f, Models.WoodDark, 4);
            // Roots like walls, as rain forest trees have.
            for (int i = 0; i < 4; i++) { var r = Quaternion.Euler(0, i * 90f + 20f, 0); m.Sheet(new Vector3(0, 1.1f, 0), r * new Vector3(0, -0.25f, 0.95f), new Vector3(0, -0.25f, 0), Models.WoodDark); }
            Color32 dark = v == 0 ? C(0x1F5A2E) : C(0x2A6430), light = v == 0 ? C(0x6DB04A) : C(0x8CBF4E);
            for (int i = 0; i < 4; i++) { float a = i * 1.9f + v, r = i == 0 ? 0f : 1.05f; m.Crown(new Vector3(Mathf.Cos(a) * r, h + (i == 0 ? 0.55f : (i % 2) * 0.3f - 0.1f), Mathf.Sin(a) * r), new Vector3(1.15f, 0.6f, 1.15f), 18, 0.62f, dark, light, v * 10 + i); }
            for (int i = 0; i < 4; i++) { float a = i * 1.7f; m.Cone(new Vector3(Mathf.Cos(a) * 1.35f, h - 1.9f + (i % 2) * 0.5f, Mathf.Sin(a) * 1.35f), 0.02f, 0.03f, 1.9f, 5, C(0x4A7A3A)); }
            return m;
        }

        public static LowPolyMesh CaveCrystals(int v)
        {
            Color32 a = v == 0 ? C(0x3FE0F5, 30) : v == 1 ? C(0xFF6FD0, 30) : C(0x7C8CFF, 30), b = v == 0 ? C(0xB8FAFF, 10) : v == 1 ? C(0xFFC4F0, 10) : C(0xCBD2FF, 10);
            var m = New;
            for (int i = 0; i < 5; i++) Shard(m, new Vector3((i - 2) * 0.55f, -0.4f, (i % 2) * 0.5f), 0.28f + (i % 3) * 0.1f, 1.7f + (i * 53 % 4) * 0.55f, (i % 2) * 12f - 6f, (2 - i) * 11f, a, b);
            return m;
        }

        public static LowPolyMesh Stalactite()
        {
            var m = New;
            for (int i = 0; i < 4; i++) m.Place(new Vector3((i - 1.5f) * 1.1f, 0.6f, (i % 2) * 0.8f), new Vector3(180, 0, 0)).Cone(Vector3.zero, 0.6f, 0f, 2.6f + (i * 37 % 3) * 1.1f, 6, i % 2 == 0 ? C(0x5E9FDC) : C(0x83C2EE));
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh BlossomTree(bool big)
        {
            var m = New;
            PlaceModels.Trunk(m, 1.35f, 0.15f, C(0x8A5A5C), 3);
            Color32 dark = big ? C(0xD98AAE) : C(0xC65A8C), light = big ? C(0xFFE6F0) : C(0xFFB4D0);
            m.Crown(new Vector3(0, 1.62f, 0), new Vector3(0.82f, 0.68f, 0.8f), 24, 0.42f, dark, light, 21);
            if (big) m.Crown(new Vector3(0.5f, 2.2f, 0.2f), Vector3.one * 0.52f, 13, 0.38f, dark, light, 22);
            return m;
        }

        public static LowPolyMesh FloatingIsland(int v)
        {
            var m = New; float r = 2.6f + v * 0.7f; const int sides = 16, rings = 7;
            // Grass on top, then rough rock that gets thinner and ends in a crooked point.
            var p = new Vector3[rings + 1, sides];
            for (int k = 0; k <= rings; k++) for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f, t = k / (float)rings, n = Mathf.PerlinNoise(Mathf.Cos(a) * 1.5f + v * 5f + 9f, Mathf.Sin(a) * 1.5f + t * 3f + 9f);
                    float wide = r * (k == 0 ? 0.97f : Mathf.Pow(1f - t, 0.75f)) * (0.86f + 0.28f * n);
                    p[k, i] = new Vector3(Mathf.Cos(a) * wide + t * t * 0.5f, k == 0 ? 0f : -0.35f - t * (3.4f + v * 0.6f) + (n - 0.5f) * 0.9f * (k < rings ? 1f : 0f), Mathf.Sin(a) * wide);
                }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                m.Tri(new Vector3(0, 0.22f, 0), p[0, j], p[0, i], C(0x74BF4B));
                for (int k = 0; k < rings; k++) { m.Skin = k == 0 ? Surface.Earth : Surface.Rock; m.Quad(p[k + 1, i], p[k, i], p[k, j], p[k + 1, j], k == 0 ? C(0x6A5648) : k % 2 == 0 ? C(0x8C80B0) : C(0x7A6FA2), k == 0 ? C(0x5FA046) : C(0x8C80B0)); m.Skin = null; }
            }
            m.Smooth(0, 55f);
            var tuft = PlaceModels.Tuft(C(0x4C8A3C), C(0xA6D46A)); var rng = new System.Random(v);
            for (int i = 0; i < 7 + v * 2; i++) { float a = i * 2.4f, k = r * 0.85f * Mathf.Sqrt((float)rng.NextDouble()); m.Append(tuft, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * k, 0.03f, Mathf.Sin(a) * k), Quaternion.Euler(0, i * 50f, 0), Vector3.one * 0.8f)); }
            m.Append(BlossomTree(true), Matrix4x4.TRS(new Vector3(r * 0.3f, 0.08f, 0), Quaternion.identity, Vector3.one * 1.3f));
            if (v > 0) m.Append(BlossomTree(false), Matrix4x4.TRS(new Vector3(-r * 0.45f, 0.05f, 0.6f), Quaternion.identity, Vector3.one));
            if (v == 2) { m.Quad(new Vector3(-0.5f, -4f, -r), new Vector3(-0.5f, 0.02f, -r), new Vector3(0.5f, 0.02f, -r), new Vector3(0.5f, -4f, -r), C(0xFFFFFF, 60), C(0x9FE2FA, 160)); m.Of(Surface.Water).Box(new Vector3(0, 0.16f, -r * 0.5f), new Vector3(1f, 0.05f, r), C(0x6FBFE0, 200)).Of(null); }
            return m;
        }

        public static LowPolyMesh Cloud()
        {
            // Many round puffs on a flat bottom, a little darker below.
            var m = New; var rng = new System.Random(3);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 11; i++)
            {
                float x = (i - 5) * 0.72f, big = 1f - Mathf.Abs(i - 5) / 7.5f;
                m.Ball(new Vector3(x, 0.55f * big + R(-0.1f, 0.35f) * big, R(-0.6f, 0.6f)), new Vector3(1.15f, 0.95f, 1.05f) * (big * R(0.75f, 1.1f)), 1, C(0xE4DDF0, 200), 0.05f, C(0xFFFFFF, 170), 0.05f);
            }
            return m;
        }

        /// <summary>A skyscraper with lit windows. The origin is the top of the roof.</summary>
        public static LowPolyMesh Tower(int v)
        {
            Color32[] walls = { C(0x3C3A66), C(0x4A4478), C(0x33456E), C(0x524070) };
            Color32 wall = walls[v % 4], neon = v % 2 == 0 ? Neon : Pink, trim = C(0x23213E);
            float w = 5f + v % 3, h = 44f, half = w * 0.5f, step = v % 2 == 0 ? 5.5f : 9f;
            var m = New;
            // The shader draws the windows. The upper part is narrower, as on real towers.
            m.Skin = Surface.Facade;
            m.Box(new Vector3(0, -step * 0.5f, 0), new Vector3(w * 0.8f, step, w * 0.8f), wall); m.Box(new Vector3(0, -step - (h - step) * 0.5f, 0), new Vector3(w, h - step, w), wall);
            m.Skin = Surface.Earth;
            m.Box(new Vector3(0, 0.14f, 0), new Vector3(w * 0.84f, 0.36f, w * 0.84f), trim); m.Box(new Vector3(0, -step + 0.1f, 0), new Vector3(w + 0.24f, 0.36f, w + 0.24f), trim);
            // Pillars up the corners and a ledge every few floors.
            for (int k = 0; k < 4; k++) m.Box(new Vector3((k & 1) == 0 ? -half : half, -step - (h - step) * 0.5f, (k & 2) == 0 ? -half : half), new Vector3(0.42f, h - step, 0.42f), trim);
            for (int i = 1; i < 4; i++) m.Box(new Vector3(0, -step - i * 6.4f, 0), new Vector3(w + 0.16f, 0.22f, w + 0.16f), trim);
            // Machines on the roof.
            m.Box(new Vector3(-w * 0.16f, 0.75f, w * 0.1f), new Vector3(1.4f, 0.95f, 1.1f), C(0x6A6E88)); m.Box(new Vector3(w * 0.2f, 0.6f, -w * 0.12f), new Vector3(0.8f, 0.6f, 0.8f), C(0x565A74)); m.Cone(new Vector3(w * 0.2f, 0.3f, w * 0.2f), 0.45f, 0.45f, 1f, 8, C(0x6A5A58));
            m.Skin = null;
            m.Box(new Vector3(0, -step + 0.34f, -half - 0.1f), new Vector3(w * 0.96f, 0.1f, 0.08f), neon); for (int k = -1; k <= 1; k += 2) m.Box(new Vector3((half + 0.1f) * k, -step + 0.34f, 0), new Vector3(0.08f, 0.1f, w * 0.96f), neon);
            if (v == 1) { m.Cone(new Vector3(0, 0.3f, 0), 0.12f, 0.03f, 5f, 6, Steel); for (int i = 0; i < 3; i++) m.Box(new Vector3(0, 1.6f + i * 1.1f, 0), new Vector3(0.7f - i * 0.18f, 0.05f, 0.05f), Steel); m.Ball(new Vector3(0, 5.3f, 0), Vector3.one * 0.16f, 1, C(0xFF3040, 0)); }
            if (v == 2) for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3((half + 0.25f) * k, -step - 6f, -half * 0.4f), new Vector3(0.24f, 7f, 1.2f), C(0x1C1838)); m.Box(new Vector3((half + 0.25f) * k, -step - 6f, -half * 0.4f - 0.62f), new Vector3(0.12f, 7f, 0.05f), Pink); for (int i = 0; i < 5; i++) m.Box(new Vector3((half + 0.38f) * k, -step - 3.4f - i * 1.3f, -half * 0.4f), new Vector3(0.05f, 0.7f, 0.7f), i % 2 == 0 ? Pink : Neon); }
            if (v == 3) { for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(w * 0.28f * k, 0.9f, 0), new Vector3(0.1f, 1.6f, 0.1f), SteelDark); m.Box(new Vector3(0, 2.3f, 0), new Vector3(w * 0.8f, 1.9f, 0.24f), C(0x1C1838)); m.Box(new Vector3(0, 2.3f, -0.14f), new Vector3(w * 0.72f, 1.5f, 0.05f), C(0x1B5E78, 60)); m.Box(new Vector3(0, 2.5f, -0.2f), new Vector3(w * 0.5f, 0.22f, 0.05f), Neon); m.Box(new Vector3(-w * 0.08f, 2f, -0.2f), new Vector3(w * 0.34f, 0.18f, 0.05f), Pink); }
            return m;
        }

        // ---- Obstacles in the air ----

        /// <summary>A tall screen held up by the towers of the city, which slides from side to side.</summary>
        public static LowPolyMesh HoloScreen(int v)
        {
            var m = New; Color32 a = v == 0 ? Pink : Neon, b = v == 0 ? C(0xFFE23A, 5) : Pink;
            m.Box(new Vector3(0, 3.2f, 0), new Vector3(1.7f, 7f, 0.6f), C(0x3A2C86));
            for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(0.84f * k, 3.2f, -0.3f), new Vector3(0.14f, 7f, 0.14f), a); m.Box(new Vector3(0, 3.2f + 3.45f * k, -0.3f), new Vector3(1.8f, 0.14f, 0.14f), a); m.Cone(new Vector3(0.6f * k, 6.9f, 0), 0.5f, 0.5f, 0.06f, 10, Steel); }
            for (int i = 0; i < 3; i++) Mark(m, 1.4f + i * 1.8f, -0.33f, b);
            m.Cone(new Vector3(0, -1f, 0), 0.1f, 0.5f, 0.8f, 8, a);
            return m;
        }

        public static LowPolyMesh SmallDrone()
        {
            var m = New.Box(Vector3.zero, new Vector3(0.55f, 0.3f, 0.6f), Steel); m.Box(new Vector3(0, 0, -0.31f), new Vector3(0.34f, 0.12f, 0.05f), C(0xFF3B5B, 0)); m.Box(new Vector3(0, -0.32f, 0), new Vector3(0.42f, 0.34f, 0.42f), Models.WoodLight);
            for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(0.5f * k, 0.1f, 0), new Vector3(0.6f, 0.08f, 0.1f), SteelDark); m.Cone(new Vector3(0.76f * k, 0.18f, 0), 0.34f, 0.34f, 0.04f, 9, Neon); }
            return m;
        }

        // ---- Dangers. About one unit high; they grow during the run. ----

        public static LowPolyMesh Snowball()
        {
            var m = New.Ball(Vector3.zero, Vector3.one, 4, Models.Snow, 0.045f);
            // Things it has picked up on the way.
            var rng = new System.Random(4);
            for (int i = 0; i < 11; i++)
            {
                var dir = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).normalized;
                m.At = Matrix4x4.TRS(dir * 0.9f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
                if (i % 3 == 0) m.Cone(Vector3.zero, 0.045f, 0.025f, 0.42f, 7, Models.WoodDark);
                else if (i % 3 == 1) m.Ball(Vector3.zero, Vector3.one * 0.2f, 1, Models.Rock, 0.1f);
                else for (int k = 0; k < 4; k++)
                {
                    // A torn-off fir branch.
                    var way = Quaternion.Euler(0, k * 90f + 20f, 0) * new Vector3(0.24f, 0.36f, 0);
                    m.Branch(Vector3.zero, way, 0.17f, 0.2f, 1, Models.PineDark, Models.Pine, new Vector3(0, -0.4f, 0));
                }
            }
            return m;
        }

        /// <summary>A rough lump of packed snow, about one unit in radius.</summary>
        public static LowPolyMesh SnowLump(int v)
        {
            var m = New.Ball(Vector3.zero, new Vector3(1f, 0.84f, 0.92f), 2, Models.Snow, 0.13f);
            m.Ball(new Vector3(0.5f, 0.35f, 0.2f * (v % 3 - 1)), Vector3.one * 0.6f, 1, Models.Snow, 0.12f);
            if (v % 4 == 0) m.Ball(new Vector3(-0.6f, 0.45f, 0.3f), Vector3.one * 0.35f, 1, Models.Rock, 0.12f);
            return m;
        }

        /// <summary>A whirl of sand made of rings that get wider towards the top; drawn half see-through.</summary>
        public static LowPolyMesh SandWhirl(bool inner)
        {
            var m = New;
            Color32 a = C(0xC58A42), b = C(0xE8B868), c = C(0xD9A04E), d = C(0xF5D595);
            int n = inner ? 5 : 7;
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f), r = (inner ? 0.35f : 0.75f) + k * (inner ? 0.75f : 0.85f);
                m.Place(new Vector3(Mathf.Sin(i * 2.1f) * 0.14f, 0.12f + k * 1.6f, Mathf.Cos(i * 1.7f) * 0.1f), new Vector3(Mathf.Sin(i * 1.3f) * 9f, i * 40f, Mathf.Cos(i * 2.3f) * 9f));
                m.Ring(Vector3.zero, r, 0.16f + 0.05f * (i % 2), 16, 5, a, b, c, d, b, a, d, c);
            }
            if (!inner) for (int i = 0; i < 10; i++) { float t = i * 0.628f; m.Place(Vector3.zero).Ball(new Vector3(Mathf.Cos(t) * 1.5f, 0.12f, Mathf.Sin(t) * 1.1f), new Vector3(0.5f, 0.3f, 0.42f), 1, i % 2 == 0 ? d : b); }
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh Elephant()
        {
            var m = New; Color32 g = C(0x8E95A8), d = C(0x747B90), pink = C(0xD9A0A8);
            m.Ball(new Vector3(0, 0.78f, -0.15f), new Vector3(0.46f, 0.44f, 0.62f), 1, g, 0.04f); m.Ball(new Vector3(0, 0.98f, 0.52f), new Vector3(0.32f, 0.33f, 0.32f), 1, g);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Cone(new Vector3(0.25f * k, 0, 0.22f), 0.15f, 0.17f, 0.55f, 7, d); m.Cone(new Vector3(0.25f * k, 0, -0.45f), 0.15f, 0.17f, 0.55f, 7, d);
                m.Ball(new Vector3(0.46f * k, 1.02f, 0.38f), new Vector3(0.3f, 0.32f, 0.07f), 1, d); m.Ball(new Vector3(0.46f * k, 1.02f, 0.43f), new Vector3(0.2f, 0.22f, 0.06f), 1, pink);
                m.Place(new Vector3(0.15f * k, 0.82f, 0.74f), new Vector3(62, 0, 0)).Cone(Vector3.zero, 0.05f, 0.015f, 0.36f, 5, Models.White); m.Place(Vector3.zero);
                m.Box(new Vector3(0.14f * k, 1.1f, 0.8f), new Vector3(0.07f, 0.09f, 0.05f), Models.Navy);
            }
            Vector3 p = new Vector3(0, 0.95f, 0.8f);
            for (int i = 0; i < 4; i++) { m.Place(p, new Vector3(140f - i * 24f, 0, 0)).Cone(Vector3.zero, 0.12f - i * 0.018f, 0.105f - i * 0.018f, 0.24f, 6, i % 2 == 0 ? g : d); p = m.At.MultiplyPoint3x4(new Vector3(0, 0.22f, 0)); }
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh IceChunk(int v)
        {
            if (v % 3 == 2) return New.Ball(Vector3.zero, new Vector3(0.6f, 0.5f, 0.55f), 1, CaveRock, 0.16f, C(0x7078C0), 0.4f);
            var m = New.Box(Vector3.zero, new Vector3(0.95f, 0.8f, 0.85f), v % 3 == 0 ? C(0xBDEBFF) : C(0x86CDF4), 0.8f);
            m.Place(new Vector3(0.2f, 0.3f, -0.1f), new Vector3(25, 35, 10)).Box(Vector3.zero, new Vector3(0.6f, 0.6f, 0.6f), C(0xE4F8FF), 0.7f);
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh Drone()
        {
            var m = New; Color32 a = C(0x5A5F92), b = C(0x3C3F6C);
            m.Ball(new Vector3(0, 0, 0), new Vector3(0.72f, 0.4f, 0.72f), 1, a, 0f, C(0x8088C8), 0.55f); m.Cone(new Vector3(0, -0.1f, 0), 0.76f, 0.76f, 0.12f, 12, Pink);
            m.Ball(new Vector3(0, -0.05f, 0.6f), Vector3.one * 0.26f, 1, C(0xFF2840, 0)); m.Ball(new Vector3(0, -0.02f, 0.8f), Vector3.one * 0.11f, 1, C(0xFFE0E0, 0));
            for (int k = 0; k < 4; k++) { float x = (k & 1) == 0 ? -1f : 1f, z = (k & 2) == 0 ? -0.7f : 0.7f; m.Place(new Vector3(0.62f * x, 0.08f, 0.45f * z / 0.7f), new Vector3(0, -35f * x * Mathf.Sign(z), 0)).Box(Vector3.zero, new Vector3(0.9f, 0.12f, 0.18f), b); m.Place(Vector3.zero).Cone(new Vector3(1.05f * x, 0.02f, z), 0.14f, 0.12f, 0.3f, 7, b); m.Ring(new Vector3(1.05f * x, 0.26f, z), 0.5f, 0.05f, 14, 4, Neon); }
            for (int k = -1; k <= 1; k += 2) m.Place(new Vector3(0.4f * k, -0.45f, 0.35f), new Vector3(0, 0, 18f * k)).Box(Vector3.zero, new Vector3(0.1f, 0.6f, 0.1f), b);
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh Rotor() => New.Box(Vector3.zero, new Vector3(0.94f, 0.03f, 0.1f), Models.White).Box(Vector3.zero, new Vector3(0.1f, 0.03f, 0.94f), Models.White);
    }
}
