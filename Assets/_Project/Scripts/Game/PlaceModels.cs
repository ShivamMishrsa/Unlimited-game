using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Models for the river, the canyon and the launches between places.</summary>
    public static class PlaceModels
    {
        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);

        public static readonly Color32 Water = C(0x2FB3DC, 215), WaterLight = C(0x45C3E6, 215), Foam = C(0xD8F6FF, 200), WaterDeep = C(0x0F5C8C);
        public static readonly Color32 Grass = C(0x74BF4B), GrassDark = C(0x5CA840), Leaf = C(0x3F9B45), LeafLight = C(0x66B84A), Shore = C(0xD9CB9A), Stone = C(0x8F8C86), StoneDark = C(0x6B6A6B);
        public static readonly Color32 Sand = C(0xF0C07E), SandDark = C(0xE6AF69), Clay = C(0xD5743A), ClayDark = C(0xB2532B), ClayLight = C(0xE89A57), Cream = C(0xF2CE98), Cactus = C(0x4C9A57);

        /// <summary>Colours of everything that can be hit in the air. Each set stands out from its own world.</summary>
        public sealed class AirSet
        {
            public Color32 Main, Light, Dark, Trim;
            public Surface Skin;
            public static readonly AirSet Slate = new AirSet { Main = C(0xD2B48A), Light = C(0xE6CFA8), Dark = C(0xB08C62), Trim = C(0x6B4636), Skin = Surface.Brick };
            public static readonly AirSet Plum = new AirSet { Main = C(0xA795DE), Light = C(0xC9BAF2), Dark = C(0x8A76C6), Trim = C(0xFFD98A), Skin = Surface.Brick };
            public static readonly AirSet Neon = new AirSet { Main = C(0x34315E), Light = C(0x413D74), Dark = C(0x2A2750), Trim = C(0xFF4FC8, 10), Skin = Surface.Facade };
            public static AirSet Of(PlaceKind place) => place == PlaceKind.Sky ? Plum : place == PlaceKind.City ? Neon : Slate;
        }

        public static Color32 Strata(float height)
        {
            int band = Mathf.FloorToInt(height / 2.6f);
            switch (((band % 5) + 5) % 5) { case 0: return Clay; case 1: return ClayLight; case 2: return ClayDark; case 3: return Clay; default: return Cream; }
        }

        // ---- River ----

        public static LowPolyMesh RoundTree(bool light)
        {
            var m = new LowPolyMesh();
            Trunk(m, 1.5f, 0.17f, Models.WoodDark, 3);
            Color32 dark = light ? C(0x3F7434) : C(0x2C5E30), top = light ? C(0x9CC25A) : C(0x6FA648);
            m.Crown(new Vector3(0, 1.75f, 0), new Vector3(0.95f, 0.8f, 0.95f), 26, 0.52f, dark, top, light ? 5 : 8);
            m.Crown(new Vector3(0.35f, 2.35f, 0.1f), new Vector3(0.6f, 0.5f, 0.6f), 13, 0.42f, Color32.Lerp(dark, top, 0.3f), top, light ? 6 : 9);
            m.Crown(new Vector3(-0.5f, 1.5f, -0.25f), new Vector3(0.5f, 0.42f, 0.5f), 10, 0.4f, dark, top, light ? 7 : 10);
            return m;
        }

        /// <summary>A trunk that gets thinner, with roots and some branches that reach into the leaves.</summary>
        public static void Trunk(LowPolyMesh m, float height, float thick, Color32 color, int branches)
        {
            m.Cone(new Vector3(0, -0.2f, 0), thick * 1.7f, thick * 1.05f, 0.45f, 7, color); m.Cone(new Vector3(0, 0.24f, 0), thick * 1.06f, thick * 0.6f, height - 0.2f, 7, color);
            var old = m.At;
            for (int i = 0; i < branches; i++)
            {
                m.At = old * Matrix4x4.TRS(new Vector3(0, height * (0.55f + 0.14f * i), 0), Quaternion.Euler(0, i * 137f + 30f, 46f), Vector3.one);
                m.Cone(Vector3.zero, thick * 0.5f, thick * 0.2f, height * 0.5f, 6, color);
            }
            m.At = old;
        }

        /// <summary>A tuft of grass: pictures that cross each other.</summary>
        public static LowPolyMesh Tuft(Color32 foot, Color32 top)
        {
            var m = new LowPolyMesh();
            for (int i = 0; i < 3; i++)
            {
                var x = Quaternion.Euler(0, i * 60f + 10f, 0) * Vector3.right * 0.5f;
                m.Card(-x - Vector3.up * 0.06f, x - Vector3.up * 0.06f, x + Vector3.up * 0.62f, -x + Vector3.up * 0.62f, 3, foot, top, new Vector3(0, -1.4f, 0), 0f, 0.8f);
            }
            return m;
        }

        static void WaterRing(LowPolyMesh m, float r) => m.Ring(new Vector3(0, 0.03f, 0), r, 0.1f, 10, 4, Foam);

        public static LowPolyMesh RiverBlock(int variant)
        {
            var m = new LowPolyMesh();
            switch (variant)
            {
                case 0:
                    m.Ball(new Vector3(0, 0.75f, 0), new Vector3(0.85f, 1.45f, 0.75f), 1, StoneDark, 0.12f, Grass, 0.55f);
                    WaterRing(m, 0.85f);
                    break;
                case 1:
                    // A buoy.
                    m.Cone(new Vector3(0, -0.1f, 0), 0.72f, 0.72f, 0.5f, 9, Models.Red, Models.White);
                    m.Cone(new Vector3(0, 0.4f, 0), 0.55f, 0.4f, 0.55f, 9, Models.White);
                    m.Cone(new Vector3(0, 0.95f, 0), 0.4f, 0.25f, 0.6f, 9, Models.Red);
                    m.Cone(new Vector3(0, 1.55f, 0), 0.06f, 0.06f, 0.4f, 5, Models.WoodDark);
                    m.Ball(new Vector3(0, 2.1f, 0), Vector3.one * 0.22f, 1, C(0xFFE066, 30));
                    WaterRing(m, 0.8f);
                    break;
                case 2:
                    // Crates on a small raft.
                    m.Box(new Vector3(0, 0.06f, 0), new Vector3(1.5f, 0.16f, 1.3f), Models.WoodDark);
                    m.Box(new Vector3(-0.05f, 0.65f, 0), new Vector3(1.15f, 1f, 1.05f), Models.Wood);
                    m.Box(new Vector3(-0.05f, 0.65f, -0.54f), new Vector3(1.2f, 0.16f, 0.05f), Models.WoodLight);
                    m.Place(new Vector3(0.08f, 1.65f, 0), new Vector3(0, 22, 0)).Box(Vector3.zero, new Vector3(0.95f, 0.95f, 0.9f), Models.WoodLight);
                    m.Box(new Vector3(0, 0, -0.46f), new Vector3(1f, 0.14f, 0.05f), Models.Wood);
                    m.Place(Vector3.zero);
                    WaterRing(m, 0.95f);
                    break;
                default:
                    // Old mooring posts.
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.1f + 0.5f;
                        var p = new Vector3(Mathf.Cos(a) * 0.38f, -0.3f, Mathf.Sin(a) * 0.32f);
                        m.Cone(p, 0.27f, 0.24f, 2.1f + i * 0.28f, 7, i == 1 ? Models.Wood : Models.WoodDark, Models.WoodLight);
                    }
                    m.Cone(new Vector3(0, 1.1f, 0), 0.7f, 0.7f, 0.16f, 9, Models.Yellow);
                    WaterRing(m, 0.78f);
                    break;
            }
            return m;
        }

        public static LowPolyMesh RiverBump(int variant)
        {
            var m = new LowPolyMesh();
            switch (variant)
            {
                case 0:
                    m.Place(new Vector3(-0.5f, 0.15f, 0), new Vector3(0, 0, -90));
                    m.Cone(Vector3.zero, 0.32f, 0.32f, 1f, 8, Models.Wood, Models.WoodLight);
                    m.Cone(new Vector3(0, 0.2f, 0), 0.345f, 0.345f, 0.09f, 8, StoneDark);
                    m.Cone(new Vector3(0, 0.7f, 0), 0.345f, 0.345f, 0.09f, 8, StoneDark);
                    m.Place(Vector3.zero);
                    break;
                case 1:
                    m.Ball(new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.38f, 0.5f), 1, Stone, 0.12f, Grass, 0.75f);
                    break;
                case 2:
                    m.Place(new Vector3(0, 0.12f, 0), new Vector3(10, 20, 6)).Box(Vector3.zero, new Vector3(0.95f, 0.5f, 0.85f), Models.WoodLight);
                    m.Box(new Vector3(0, 0, -0.44f), new Vector3(1f, 0.12f, 0.05f), Models.Wood);
                    m.Place(Vector3.zero);
                    break;
                default:
                    m.Place(new Vector3(-0.6f, 0.08f, 0), new Vector3(0, 14, -90)).Cone(Vector3.zero, 0.25f, 0.2f, 1.2f, 7, Models.WoodDark, Models.WoodLight);
                    m.Place(new Vector3(0.1f, 0.25f, 0), new Vector3(0, 0, 24)).Cone(Vector3.zero, 0.08f, 0.05f, 0.4f, 5, Models.WoodDark);
                    m.Place(Vector3.zero);
                    break;
            }
            m.Ring(new Vector3(0, 0.02f, 0), 0.68f, 0.07f, 10, 4, Foam);
            return m;
        }

        // ---- Canyon, on the ground ----

        public static LowPolyMesh CactusPlant()
        {
            var m = new LowPolyMesh();
            m.Cone(new Vector3(0, -0.1f, 0), 0.34f, 0.3f, 2.1f, 8, Cactus);
            m.Ball(new Vector3(0, 2f, 0), new Vector3(0.3f, 0.25f, 0.3f), 1, Cactus);
            for (int k = -1; k <= 1; k += 2)
            {
                float y = k < 0 ? 0.85f : 1.15f;
                m.Place(new Vector3(0.2f * k, y, 0), new Vector3(0, 0, -90f * k)).Cone(Vector3.zero, 0.17f, 0.17f, 0.42f, 7, Cactus);
                m.Place(Vector3.zero).Cone(new Vector3(0.6f * k, y - 0.14f, 0), 0.18f, 0.15f, 0.75f, 7, Cactus);
                m.Ball(new Vector3(0.6f * k, y + 0.62f, 0), Vector3.one * 0.15f, 1, Cactus);
            }
            m.Ball(new Vector3(0, 2.28f, 0), new Vector3(0.16f, 0.1f, 0.16f), 1, C(0xFF6FA0));
            return m;
        }

        /// <summary>A tower of rock layers, wider at the foot.</summary>
        public static LowPolyMesh Spire(float foot, float top, float radius, int seed, AirSet set = null)
        {
            // One worn surface: every layer sticks out differently, but never further than the hit box where the rider can be.
            const int sides = 12;
            var m = new LowPolyMesh { Skin = set == null ? Surface.Strata : Surface.Rock };
            var rng = new System.Random(seed);
            var rings = new System.Collections.Generic.List<Vector3[]>();
            var colors = new System.Collections.Generic.List<Color32>();
            float y = foot;
            int band = seed;
            while (true)
            {
                float grow = 1f + Mathf.Max(0f, -y - 3f) * 0.045f, wide = radius * grow * (0.83f + 0.17f * (float)rng.NextDouble());
                var ring = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f, r = wide * (0.88f + 0.12f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.6f + seed * 3f + 9f, Mathf.Sin(a) * 1.6f + y * 0.35f + 50f) * 1.4f);
                    ring[i] = new Vector3(Mathf.Cos(a) * Mathf.Min(r, wide), y, Mathf.Sin(a) * Mathf.Min(r, wide));
                }
                rings.Add(ring);
                colors.Add(set == null ? Clay : y > top - 0.9f ? set.Trim : (band++ % 3) == 0 ? set.Light : band % 3 == 0 ? set.Dark : set.Main);
                if (y >= top - 0.01f) break;
                y = Mathf.Min(top, y + (y < -12f ? 3.2f : 0.7f + 0.9f * (float)rng.NextDouble()));
                if (top - y < 0.5f) y = top;
            }
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < sides; i++) { int j = (i + 1) % sides; m.Quad(rings[r][i], rings[r + 1][i], rings[r + 1][j], rings[r][j], colors[r], colors[r + 1]); }
            var last = rings[rings.Count - 1];
            var peak = new Vector3(0, top + 0.35f, 0);
            var cap = set != null ? set.Trim : Cream;
            for (int i = 0; i < sides; i++) m.Tri(last[i], peak, last[(i + 1) % sides], cap);
            return m.Smooth(0, 48f).Of(null);
        }

        public static LowPolyMesh CanyonBlock(int variant)
        {
            if (variant == 0) return CactusPlant();
            if (variant == 1) return Spire(-0.2f, 2.1f, 0.72f, 3);
            if (variant == 2) return new LowPolyMesh().Ball(new Vector3(0, 0.85f, 0), new Vector3(0.9f, 1.3f, 0.8f), 1, Clay, 0.13f, Cream, 0.55f);
            // Barrels.
            var m = new LowPolyMesh();
            for (int i = 0; i < 3; i++)
            {
                var p = i < 2 ? new Vector3(-0.36f + i * 0.72f, 0, 0) : new Vector3(0, 1.08f, 0);
                m.Cone(p, 0.32f, 0.38f, 0.54f, 9, i == 2 ? Models.Red : Models.Wood);
                m.Cone(p + Vector3.up * 0.54f, 0.38f, 0.32f, 0.54f, 9, i == 2 ? Models.Red : Models.Wood, Models.WoodLight);
                m.Cone(p + Vector3.up * 0.48f, 0.395f, 0.395f, 0.12f, 9, StoneDark);
            }
            return m;
        }

        public static LowPolyMesh CanyonBump(int variant)
        {
            var m = new LowPolyMesh();
            if (variant == 0) m.Ball(new Vector3(0, 0.24f, 0), Vector3.one * 0.42f, 1, C(0xC79A5B), 0.2f);        // tumbleweed
            else if (variant == 1) m.Ball(new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.42f, 0.5f), 1, ClayDark, 0.13f, Cream, 0.75f);
            else if (variant == 2)
            {
                m.Cone(Vector3.zero, 0.52f, 0.42f, 0.4f, 9, Models.WoodDark, Models.WoodLight);
            }
            else
            {
                m.Ball(new Vector3(-0.25f, 0.05f, 0), new Vector3(0.4f, 0.38f, 0.4f), 1, Clay, 0.1f);
                m.Ball(new Vector3(0.3f, 0.02f, 0.1f), new Vector3(0.34f, 0.28f, 0.36f), 1, ClayDark, 0.1f);
            }
            return m;
        }

        // ---- Canyon, in the air ----

        static void Arrows(LowPolyMesh m, float y, float z, bool up)
        {
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 2.1f, s = up ? 1f : -1f;
                var c = i % 2 == 0 ? Models.C(0xFFFFFF, 150) : Models.C(0xFF4B3A, 150);
                Vector3 l = new Vector3(x - 0.55f, y - 0.35f * s, z), r = new Vector3(x + 0.55f, y - 0.35f * s, z), t = new Vector3(x, y + 0.45f * s, z);
                if (up) m.Tri(l, t, r, c); else m.Tri(r, t, l, c);
            }
        }

        /// <summary>A stone bridge high up: fly under it.</summary>
        public static LowPolyMesh Arch(AirSet set, PlaceKind place)
        {
            var m = new LowPolyMesh { Skin = set.Skin };
            float low = Tuning.ArchBottom;
            for (int i = 0; i < 9; i++)
            {
                float x = -8.8f + i * 2.2f, edge = Mathf.Abs(i - 4) / 4f;
                m.Box(new Vector3(x, low + 1f + edge * 0.2f, 0), new Vector3(2.22f, 2f + edge * 0.4f, 1.5f), i % 2 == 0 ? set.Main : set.Light);
                m.Box(new Vector3(x, low + 2.25f + edge * 0.4f, 0), new Vector3(2.22f, 0.35f, 1.8f), set.Trim);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                m.Place(new Vector3(8.8f * k, 0, 0));
                m.Append(SceneryModels.Pillar(place, -40f, low + 2.6f, 1.7f, 6 + k), m.At);
            }
            m.Place(Vector3.zero);
            m.Skin = Surface.Plain; Arrows(m, low + 0.95f, -0.8f, false);
            return m;
        }

        /// <summary>A rock wall across the canyon: fly over it.</summary>
        public static LowPolyMesh Wall(AirSet set)
        {
            var m = new LowPolyMesh { Skin = set.Skin };
            float top = Tuning.WallTop;
            // Neighbours overlap a little; every second one is deeper, or they would flicker.
            for (int i = 0; i < 13; i++)
            {
                float x = -14.4f + i * 2.4f, y = top - 0.1f;
                float bump = i % 2 == 0 ? 0.1f : -0.25f;
                for (int b = 0; b < 4; b++)
                {
                    float h = b == 0 ? 2.4f : b == 1 ? 3f : b == 2 ? 6f : 28f;
                    m.Box(new Vector3(x, y + bump - h * 0.5f, 0), new Vector3(2.42f, h, 1f + b * 0.25f + (i % 2) * 0.06f), b == 0 ? (i % 2 == 0 ? set.Light : set.Trim) : b == 1 ? set.Main : set.Dark);
                    y -= h;
                }
            }
            m.Skin = Surface.Plain; Arrows(m, top - 1.35f, -0.56f, true);
            return m;
        }

        public static LowPolyMesh Balloon(int hue)
        {
            var m = new LowPolyMesh();
            var a = hue == 0 ? Models.Red : Models.Purple;
            const int sides = 16;
            float[] r = { 0.3f, 0.6f, 0.9f, 1.1f, 1.16f, 1.05f, 0.8f, 0.45f, 0f }, y = { 1.5f, 1.95f, 2.5f, 3.1f, 3.8f, 4.6f, 5.25f, 5.65f, 5.8f };
            for (int k = 0; k + 1 < r.Length; k++)
                for (int i = 0; i < sides; i++)
                {
                    Vector3 P(int ring, int n) { float t = n / (float)sides * Mathf.PI * 2f; return new Vector3(Mathf.Cos(t) * r[ring], y[ring], Mathf.Sin(t) * r[ring]); }
                    m.Quad(P(k, i), P(k + 1, i), P(k + 1, i + 1), P(k, i + 1), i % 2 == 0 ? a : Models.Yellow);
                }
            m.Smooth(0, 60f);
            m.Box(new Vector3(0, 0.35f, 0), new Vector3(0.95f, 0.8f, 0.95f), Models.Wood, 1.08f);
            m.Box(new Vector3(0, 0.78f, 0), new Vector3(1.1f, 0.12f, 1.1f), Models.WoodLight);
            for (int i = 0; i < 4; i++) m.Box(new Vector3((i & 1) == 0 ? -0.36f : 0.36f, 1.2f, (i & 2) == 0 ? -0.36f : 0.36f), new Vector3(0.05f, 0.9f, 0.05f), Models.WoodDark);
            return m;
        }

        public static LowPolyMesh Bird(int variant)
        {
            // An eagle or a red kite, seen from behind and in front. The shader beats the wings.
            var m = new LowPolyMesh();
            bool eagle = variant % 2 == 0;
            Color32 body = eagle ? C(0x3B3330) : C(0x7E4028), back = eagle ? C(0x574A42) : C(0xA35A34), tips = eagle ? C(0x1E1B1C) : C(0x33211C), head = eagle ? C(0xF0EEE8) : C(0xD9B48C);
            m.Ball(new Vector3(0, 0, 0.02f), new Vector3(0.17f, 0.16f, 0.42f), 2, body, 0f, back, 0.3f);
            m.Ball(new Vector3(0, 0.07f, -0.34f), new Vector3(0.125f, 0.125f, 0.19f), 2, head); m.Ball(new Vector3(0, 0.12f, -0.5f), new Vector3(0.105f, 0.1f, 0.13f), 2, head);
            m.Place(new Vector3(0, 0.12f, -0.6f), new Vector3(-104, 0, 0)).Cone(Vector3.zero, 0.05f, 0.012f, 0.17f, 6, C(0xF2A81E)); m.Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2) { m.Ball(new Vector3(0.075f * k, 0.15f, -0.56f), Vector3.one * 0.022f, 1, C(0x161616)); m.Cone(new Vector3(0.07f * k, -0.24f, 0.12f), 0.018f, 0.03f, 0.12f, 6, C(0xF2A81E)); }
            // Tail feathers, spread like a fan.
            for (int i = -2; i <= 2; i++)
            {
                var way = Quaternion.Euler(4f, i * 11f, 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, way) * 0.05f; Vector3 a = new Vector3(0, 0.02f + 0.004f * i, 0.3f), b = a + way * 0.46f;
                m.Sheet(a - side * 0.5f, b - side * 1.2f, b + side * 1.2f, eagle ? C(0xDAD4CC) : back); m.Sheet(a - side * 0.5f, b + side * 1.2f, a + side * 0.5f, eagle ? C(0xDAD4CC) : back);
            }
            m.Skin = Surface.Wing;
            for (int k = -1; k <= 1; k += 2)
            {
                // Arm, hand and long separate feathers at the end.
                float[] x = { 0.08f, 0.34f, 0.62f, 0.86f }, y = { 0.07f, 0.17f, 0.2f, 0.17f }, front = { -0.2f, -0.29f, -0.24f, -0.12f }, rear = { 0.2f, 0.24f, 0.2f, 0.12f };
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = new Vector3(x[i] * k, y[i], front[i]), b = new Vector3(x[i + 1] * k, y[i + 1], front[i + 1]), c = new Vector3(x[i + 1] * k, y[i + 1] - 0.13f, rear[i + 1]), d = new Vector3(x[i] * k, y[i] - 0.13f, rear[i]);
                    Vector3 ma = Vector3.Lerp(a, d, 0.55f), mb = Vector3.Lerp(b, c, 0.55f);
                    m.Sheet(a, b, mb, back); m.Sheet(a, mb, ma, back); m.Sheet(ma, mb, c, tips); m.Sheet(ma, c, d, tips);
                    // A thick front edge, so the wings are easy to see from ahead.
                    float ha = 0.055f - i * 0.013f, hb = ha - 0.013f;
                    Vector3 na = a + new Vector3(0, -0.01f, -ha), nb = b + new Vector3(0, -0.01f, -hb), la = a + new Vector3(0, -ha * 1.5f, ha * 0.4f), lb = b + new Vector3(0, -hb * 1.5f, hb * 0.4f);
                    m.Sheet(a, b, nb, back); m.Sheet(a, nb, na, back); m.Sheet(na, nb, lb, body); m.Sheet(na, lb, la, body);
                }
                for (int i = 0; i < 5; i++)
                {
                    float t = i / 4f; Vector3 a = new Vector3(0.84f * k, 0.165f - 0.1f * t, Mathf.Lerp(-0.12f, 0.1f, t)), b = new Vector3(Mathf.Lerp(1.12f, 0.98f, t) * k, 0.21f - 0.13f * t, Mathf.Lerp(-0.12f, 0.24f, t)), w = new Vector3(0, -0.02f, 0.04f);
                    m.Sheet(a - w, b, a + w, tips);
                }
            }
            m.Skin = null;
            return m;
        }

        public static LowPolyMesh WindRing()
        {
            var m = new LowPolyMesh();
            m.Place(Vector3.zero, new Vector3(90, 0, 0));
            m.Ring(Vector3.zero, 0.95f, 0.13f, 16, 5, C(0xFFFFFF, 60), C(0xFFB030, 40));
            m.Place(Vector3.zero).Ball(Vector3.zero, Vector3.one * 0.28f, 1, C(0xFF7A1A, 40));
            return m;
        }

        public static LowPolyMesh RiverOrb()
        {
            var m = new LowPolyMesh();
            m.Ball(Vector3.zero, Vector3.one * 0.36f, 1, C(0xFF7A1A, 40));
            m.Place(Vector3.zero, new Vector3(90, 0, 0)).Ring(Vector3.zero, 0.55f, 0.12f, 12, 5, Models.White, Models.Red, Models.White, Models.Red);
            return m;
        }

        // ---- Launches ----

        public static Color32 RideColor(RideKind ride) => ride == RideKind.Sled ? Models.Red : ride == RideKind.Tube ? C(0x18B4D8) : Models.Orange;

        public static LowPolyMesh Launch(RideKind next)
        {
            var m = new LowPolyMesh();
            float len = Tuning.LaunchLength, top = Tuning.LaunchHeight, w = 5.7f;
            var main = RideColor(next);
            const int planks = 10;
            for (int i = 0; i < planks; i++)
            {
                float a = i / (float)planks, b = (i + 1) / (float)planks;
                Vector3 P(float x, float t) => new Vector3(x, top * t + 0.02f, Mathf.Lerp(-len * 0.5f, len * 0.5f, t));
                m.Quad(P(-w, a), P(-w, b), P(w, b), P(w, a), i % 2 == 0 ? Models.White : main);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 a = new Vector3(w * k, -0.4f, -len * 0.5f), b = new Vector3(w * k, -0.4f, len * 0.5f), c = new Vector3(w * k, top, len * 0.5f);
                m.Sheet(a, b, c, Models.WoodDark);
                m.Cone(new Vector3(w * k, -0.4f, len * 0.5f), 0.22f, 0.18f, 9.4f, 7, Models.White);
                m.Ball(new Vector3(w * k, 9.1f, len * 0.5f), Vector3.one * 0.32f, 1, Models.Yellow);
            }
            m.Quad(new Vector3(w, -0.4f, len * 0.5f), new Vector3(w, top, len * 0.5f), new Vector3(-w, top, len * 0.5f), new Vector3(-w, -0.4f, len * 0.5f), Models.WoodDark);
            m.Box(new Vector3(0, 8.3f, len * 0.5f), new Vector3(w * 2f, 0.7f, 0.2f), main);
            // A small model of the next ride on a round sign.
            float z = len * 0.5f - 0.18f;
            m.Place(new Vector3(0, 8.4f, z), new Vector3(-90, 0, 0)).Cone(Vector3.zero, 1.35f, 1.35f, 0.12f, 16, Models.Yellow, Models.White);
            m.Place(new Vector3(0, 8.4f, z - 0.25f), new Vector3(-90, 0, 0));
            if (next == RideKind.Tube) m.Ring(Vector3.zero, 0.62f, 0.24f, 12, 5, Models.Red, Models.White, Models.Red, Models.White);
            else if (next == RideKind.Kite)
            {
                m.Sheet(new Vector3(0, 0, 0.75f), new Vector3(-1.05f, 0, -0.45f), new Vector3(0, 0, -0.15f), Models.Orange);
                m.Sheet(new Vector3(0, 0, 0.75f), new Vector3(1.05f, 0, -0.45f), new Vector3(0, 0, -0.15f), Models.Red);
            }
            else
            {
                m.Box(new Vector3(0, 0, 0.15f), new Vector3(1.5f, 0.1f, 0.2f), Models.Red);
                m.Box(new Vector3(0, 0, -0.35f), new Vector3(1.7f, 0.1f, 0.13f), Models.WoodDark);
                m.Box(new Vector3(-0.45f, 0, -0.1f), new Vector3(0.12f, 0.1f, 0.4f), Models.WoodDark);
                m.Box(new Vector3(0.45f, 0, -0.1f), new Vector3(0.12f, 0.1f, 0.4f), Models.WoodDark);
            }
            m.Place(Vector3.zero);
            return m;
        }

        // ---- Rides ----

        public static LowPolyMesh Tube(Color32[] colors)
        {
            var m = new LowPolyMesh();
            m.Ring(new Vector3(0, 0.24f, 0), 0.56f, 0.25f, 16, 7, colors.Length == 8 ? colors : new[] { colors[0], colors[1], colors[2], colors[3], colors[0], colors[1], colors[2], colors[3] });
            m.Cone(new Vector3(0, 0.1f, 0), 0.42f, 0.42f, 0.08f, 10, Models.Navy);
            return m;
        }

        /// <summary>A hang glider. The origin is the rider's feet and the bar is at hand height.</summary>
        public static LowPolyMesh Glider(Color32[] colors)
        {
            var m = new LowPolyMesh();
            Vector3 nose = new Vector3(0, 2.05f, 1.15f), tail = new Vector3(0, 2.16f, -0.62f);
            // A sail that is full of wind: curved from side to side and from front to back.
            const int across = 20, along = 6;
            Vector3 P(int i, int j)
            {
                float u = i / (float)across * 2f - 1f, au = Mathf.Abs(u), v = j / (float)along;
                float front = Mathf.Lerp(1.15f, -0.66f, Mathf.Pow(au, 1.25f)), rear = -0.62f - 0.2f * au + 0.16f * Mathf.Sin(au * Mathf.PI);
                float full = Mathf.Sin(v * Mathf.PI) * (1f - au * au) * 0.2f + 0.07f * Mathf.Sin(v * Mathf.PI) * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));
                return new Vector3(u * 1.75f, 2.1f + 0.12f * Mathf.Sin(au * Mathf.PI) - 0.26f * au * au + full, Mathf.Lerp(front, rear, v));
            }
            int from = m.Verts.Count;
            m.Of(Surface.Plain);
            for (int i = 0; i < across; i++)
                for (int j = 0; j < along; j++)
                {
                    float au = Mathf.Abs((i + 0.5f) / across * 2f - 1f);
                    var c = au > 0.62f ? colors[3] : j < 2 ? colors[0] : j < 4 ? colors[1] : colors[2];
                    m.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), c);
                }
            m.Smooth(from);
            from = m.Verts.Count;
            for (int i = 0; i < across; i++)
                for (int j = 0; j < along; j++)
                {
                    float au = Mathf.Abs((i + 0.5f) / across * 2f - 1f);
                    var c = au > 0.62f ? colors[3] : j < 2 ? colors[0] : j < 4 ? colors[1] : colors[2];
                    m.Quad(P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), P(i, j), c);
                }
            m.Smooth(from);
            for (int k = -1; k <= 1; k += 2) Bar(m, new Vector3(0.34f * k, 1.12f, 0.42f), new Vector3(0.05f * k, 2.2f, 0.1f));
            Bar(m, new Vector3(-0.36f, 1.12f, 0.42f), new Vector3(0.36f, 1.12f, 0.42f));
            Bar(m, nose, tail);
            return m;
        }

        public static void Bar(LowPolyMesh m, Vector3 a, Vector3 b)
        {
            m.At = Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
            m.Cone(Vector3.zero, 0.035f, 0.035f, Vector3.Distance(a, b), 5, Models.StoneGrey);
            m.At = Matrix4x4.identity;
        }

        // ---- Dangers ----

        public static LowPolyMesh Wave(Color32 a, Color32 b, Color32 crest, Color32 inside, bool debris = false, Surface? skin = null)
        {
            var m = new LowPolyMesh();
            // Side view of a breaking wave, stretched across the river. One unit high.
            Vector2[] p = { new Vector2(-1.5f, -0.1f), new Vector2(-0.8f, 0.45f), new Vector2(-0.25f, 0.95f), new Vector2(0.35f, 1.05f), new Vector2(0.62f, 0.8f), new Vector2(0.2f, 0.72f), new Vector2(0.05f, 0.4f), new Vector2(0.3f, -0.1f) };
            const int n = 18;
            m.Skin = debris ? Surface.Water : skin;
            int from = m.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                float xa = -2.9f + 5.8f * i / n, xb = -2.9f + 5.8f * (i + 1) / n;
                float ha = 1f + 0.07f * Mathf.Sin(i * 0.95f) + 0.05f * Mathf.Sin(i * 2.3f), hb = 1f + 0.07f * Mathf.Sin((i + 1) * 0.95f) + 0.05f * Mathf.Sin((i + 1) * 2.3f);
                float za = 0.13f * Mathf.Sin(i * 1.3f), zb = 0.13f * Mathf.Sin((i + 1) * 1.3f);
                for (int k = 0; k + 1 < p.Length; k++)
                {
                    // From deep water up to the foam without hard steps.
                    Color32 At(int e) => e == 3 || e == 4 ? crest : e > 4 ? inside : e == 2 ? Color32.Lerp(b, crest, 0.35f) : e == 1 ? b : a;
                    m.Quad(new Vector3(xa, p[k].y * ha, p[k].x + za), new Vector3(xa, p[k + 1].y * ha, p[k + 1].x + za), new Vector3(xb, p[k + 1].y * hb, p[k + 1].x + zb), new Vector3(xb, p[k].y * hb, p[k].x + zb), At(k), At(k + 1));
                }
                float puff = 0.75f + 0.45f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                m.Ball(new Vector3((xa + xb) * 0.5f, 0.98f * ha, 0.42f + za), new Vector3(0.21f, 0.13f, 0.2f) * puff, 1, crest, 0.12f);
                m.Ball(new Vector3((xa + xb) * 0.5f, 0.02f, 0.5f), new Vector3(0.24f, 0.15f, 0.32f) * puff, 1, crest, 0.1f);
            }
            m.Smooth(from, 80f);
            m.Skin = null;
            if (debris)
            {
                // Barrels, a crate, planks and a whole tree trunk.
                for (int i = 0; i < 3; i++) m.Place(new Vector3(-1.9f + i * 1.75f, 0.86f, 0.05f + (i % 2) * 0.2f), new Vector3(70f + i * 30f, i * 50f, 30f)).Cone(new Vector3(0, -0.22f, 0), 0.17f, 0.17f, 0.44f, 10, i == 1 ? Models.C(0x3F6E8E) : Models.Wood, Models.WoodDark);
                m.Place(new Vector3(0.7f, 0.9f, 0.1f), new Vector3(8f, 20f, 82f)).Cone(new Vector3(0, -0.8f, 0), 0.12f, 0.08f, 1.6f, 8, Models.WoodDark, Models.WoodLight);
                for (int i = 0; i < 6; i++)
                    m.Place(new Vector3(-2.3f + i * 0.92f, 0.75f + (i % 2) * 0.25f, -0.25f + (i % 3) * 0.2f), new Vector3(i * 40f, i * 25f, 20f - i * 9f)).Box(Vector3.zero, i % 2 == 0 ? new Vector3(0.38f, 0.34f, 0.34f) : new Vector3(0.75f, 0.09f, 0.18f), i % 3 == 0 ? Models.Red : Models.WoodLight);
            }
            m.Place(Vector3.zero);
            return m;
        }

        public static LowPolyMesh Storm(Color32 light, Color32 dark, Color32 top)
        {
            var m = new LowPolyMesh();
            var rng = new System.Random(12);
            for (int i = 0; i < 15; i++)
            {
                float a = i / 15f * Mathf.PI * 2f, r = i % 3 == 0 ? 0.5f : 1.25f;
                var at = new Vector3(Mathf.Cos(a) * r * 1.5f, 0.15f + 0.35f * (float)rng.NextDouble(), Mathf.Sin(a) * r * 0.6f);
                m.Ball(at, new Vector3(0.75f, 0.55f, 0.6f), 1, i % 2 == 0 ? light : dark, 0.08f, top, 0.55f);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -1.5f + i, z = 0.3f - (i % 2) * 0.5f;
                var c = C(0xFFF07A, 0);
                Vector3 a = new Vector3(x, -0.1f, z), b = new Vector3(x + 0.22f, -0.1f, z), d = new Vector3(x - 0.05f, -0.75f, z), e = new Vector3(x + 0.12f, -0.6f, z), f = new Vector3(x + 0.05f, -1.35f, z);
                m.Sheet(a, b, e, c); m.Sheet(a, e, d, c); m.Sheet(d, e + Vector3.right * 0.12f, f, c);
            }
            return m;
        }
    }
}
