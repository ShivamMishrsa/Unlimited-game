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
            public static readonly AirSet Slate = new AirSet { Main = C(0x5A6284), Light = C(0x7A84A8), Dark = C(0x434A68), Trim = C(0xF1EEE4) };
            public static readonly AirSet Plum = new AirSet { Main = C(0x7A55B8), Light = C(0x9A78D4), Dark = C(0x5E3E98), Trim = C(0xFFD25A) };
            public static readonly AirSet Neon = new AirSet { Main = C(0xE0479E, 170), Light = C(0xFF74BE, 170), Dark = C(0xB03486, 190), Trim = C(0xFFF06A, 10) };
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
            m.Cone(Vector3.zero, 0.2f, 0.13f, 1f, 6, Models.WoodDark);
            m.Ball(new Vector3(0, 1.6f, 0), new Vector3(0.85f, 0.8f, 0.85f), 1, light ? LeafLight : Leaf, 0.08f, light ? C(0x8CCF5A) : LeafLight, 0.5f);
            m.Ball(new Vector3(0.35f, 2.2f, 0.1f), Vector3.one * 0.52f, 1, light ? C(0x8CCF5A) : LeafLight, 0.08f);
            return m;
        }

        public static LowPolyMesh GreenPine()
        {
            var m = new LowPolyMesh();
            m.Cone(Vector3.zero, 0.18f, 0.14f, 0.6f, 6, Models.WoodDark);
            for (int i = 0; i < 3; i++) m.Cone(new Vector3(0, 0.4f + i * 0.62f, 0), 0.95f - i * 0.23f, 0f, 1.1f, 7, i == 1 ? LeafLight : Leaf, C(0x2F7F3B), i * 0.5f);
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
            var m = new LowPolyMesh();
            var rng = new System.Random(seed);
            float y = foot;
            int band = seed;
            while (y < top - 0.05f)
            {
                float h = Mathf.Min(top - y, 1.3f + (float)rng.NextDouble() * 1.6f);
                // Never wider than the hit box where the rider can be.
                float grow = 1f + Mathf.Max(0f, -y - 3f) * 0.045f;
                float r0 = radius * grow * (0.86f + 0.14f * (float)rng.NextDouble()), r1 = radius * grow * (0.84f + 0.14f * (float)rng.NextDouble());
                m.Cone(new Vector3(0, y, 0), r0, r1, h, 8, set == null ? Strata(y + h * 0.5f + seed * 2.6f) : (band++ % 3) == 0 ? set.Light : band % 3 == 0 ? set.Dark : set.Main, set != null ? set.Trim : Cream, seed * 0.4f + y);
                y += h;
            }
            m.Cone(new Vector3(0, top, 0), radius * 1.05f, radius * 0.8f, 0.4f, 8, set != null ? set.Trim : Cream, set != null ? set.Trim : Sand);
            return m;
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
        public static LowPolyMesh Arch(AirSet set)
        {
            var m = new LowPolyMesh();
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
                m.Append(Spire(-40f, low + 2.6f, 1.7f, 5 + k, set), m.At);
            }
            m.Place(Vector3.zero);
            Arrows(m, low + 0.95f, -0.8f, false);
            return m;
        }

        /// <summary>A rock wall across the canyon: fly over it.</summary>
        public static LowPolyMesh Wall(AirSet set)
        {
            var m = new LowPolyMesh();
            float top = Tuning.WallTop;
            for (int i = 0; i < 13; i++)
            {
                float x = -14.4f + i * 2.4f, y = top - 0.1f;
                float bump = i % 2 == 0 ? 0.1f : -0.25f;
                for (int b = 0; b < 4; b++)
                {
                    float h = b == 0 ? 2.4f : b == 1 ? 3f : b == 2 ? 6f : 28f;
                    m.Box(new Vector3(x, y + bump - h * 0.5f, 0), new Vector3(2.42f, h, 1f + b * 0.25f), b == 0 ? (i % 2 == 0 ? set.Light : set.Trim) : b == 1 ? set.Main : set.Dark);
                    y -= h;
                }
            }
            Arrows(m, top - 1.35f, -0.56f, true);
            return m;
        }

        public static LowPolyMesh Balloon(int hue)
        {
            var m = new LowPolyMesh();
            var a = hue == 0 ? Models.Red : Models.Purple;
            const int sides = 10;
            float[] r = { 0.3f, 0.85f, 1.15f, 1.05f, 0.6f, 0f }, y = { 1.5f, 2.3f, 3.5f, 4.6f, 5.5f, 5.8f };
            for (int k = 0; k + 1 < r.Length; k++)
                for (int i = 0; i < sides; i++)
                {
                    Vector3 P(int ring, int n) { float t = n / (float)sides * Mathf.PI * 2f; return new Vector3(Mathf.Cos(t) * r[ring], y[ring], Mathf.Sin(t) * r[ring]); }
                    m.Quad(P(k, i), P(k + 1, i), P(k + 1, i + 1), P(k, i + 1), i % 2 == 0 ? a : Models.Yellow);
                }
            m.Box(new Vector3(0, 0.35f, 0), new Vector3(0.95f, 0.8f, 0.95f), Models.Wood, 1.08f);
            m.Box(new Vector3(0, 0.78f, 0), new Vector3(1.1f, 0.12f, 1.1f), Models.WoodLight);
            for (int i = 0; i < 4; i++) m.Box(new Vector3((i & 1) == 0 ? -0.36f : 0.36f, 1.2f, (i & 2) == 0 ? -0.36f : 0.36f), new Vector3(0.05f, 0.9f, 0.05f), Models.WoodDark);
            return m;
        }

        public static LowPolyMesh Bird(int variant)
        {
            var m = new LowPolyMesh();
            var body = variant % 2 == 0 ? C(0x3C4A68) : C(0x7A3B2E);
            m.Ball(new Vector3(0, 0, 0), new Vector3(0.22f, 0.2f, 0.42f), 1, body);
            m.Ball(new Vector3(0, 0.14f, -0.42f), Vector3.one * 0.17f, 1, variant % 2 == 0 ? Models.White : Cream);
            m.Place(new Vector3(0, 0.12f, -0.56f), new Vector3(-90, 0, 0)).Cone(Vector3.zero, 0.07f, 0f, 0.22f, 5, Models.Orange);
            m.Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 a = new Vector3(0.12f * k, 0.08f, -0.24f), b = new Vector3(0.12f * k, 0.08f, 0.24f), c = new Vector3(0.6f * k, 0.38f, 0.02f), d = new Vector3(1f * k, 0.22f, 0.18f);
                m.Sheet(a, b, c, body);
                m.Sheet(c, b, d, C(0x5C6D92));
            }
            m.Sheet(new Vector3(0, 0.05f, 0.35f), new Vector3(-0.2f, 0.08f, 0.72f), new Vector3(0.2f, 0.08f, 0.72f), body);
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
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 tip = new Vector3(1.75f * k, 1.86f, -0.78f), mid = new Vector3(0.9f * k, 2.2f, 0.12f), back = new Vector3(0.9f * k, 2.02f, -0.62f);
                m.Sheet(nose, mid, new Vector3(0, 2.3f, 0.1f), colors[0]);
                m.Sheet(new Vector3(0, 2.3f, 0.1f), mid, back, colors[1]);
                m.Sheet(new Vector3(0, 2.3f, 0.1f), back, tail, colors[2]);
                m.Sheet(mid, tip, back, colors[3]);
                Bar(m, new Vector3(0.34f * k, 1.12f, 0.42f), new Vector3(0.05f * k, 2.2f, 0.1f));
            }
            Bar(m, new Vector3(-0.36f, 1.12f, 0.42f), new Vector3(0.36f, 1.12f, 0.42f));
            Bar(m, nose, tail);
            return m;
        }

        static void Bar(LowPolyMesh m, Vector3 a, Vector3 b)
        {
            m.At = Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
            m.Cone(Vector3.zero, 0.035f, 0.035f, Vector3.Distance(a, b), 5, Models.StoneGrey);
            m.At = Matrix4x4.identity;
        }

        // ---- Dangers ----

        public static LowPolyMesh Wave(Color32 a, Color32 b, Color32 crest, Color32 inside, bool debris = false)
        {
            var m = new LowPolyMesh();
            // Side view of a breaking wave, stretched across the river. One unit high.
            Vector2[] p = { new Vector2(-1.5f, -0.1f), new Vector2(-0.8f, 0.45f), new Vector2(-0.25f, 0.95f), new Vector2(0.35f, 1.05f), new Vector2(0.62f, 0.8f), new Vector2(0.2f, 0.72f), new Vector2(0.05f, 0.4f), new Vector2(0.3f, -0.1f) };
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float xa = -2.9f + 5.8f * i / n, xb = -2.9f + 5.8f * (i + 1) / n;
                float ha = 1f + 0.09f * Mathf.Sin(i * 1.9f), hb = 1f + 0.09f * Mathf.Sin((i + 1) * 1.9f);
                for (int k = 0; k + 1 < p.Length; k++)
                {
                    var c = k == 2 || k == 3 ? crest : k > 3 ? inside : (i + k) % 2 == 0 ? a : b;
                    m.Quad(new Vector3(xa, p[k].y * ha, p[k].x), new Vector3(xa, p[k + 1].y * ha, p[k + 1].x), new Vector3(xb, p[k + 1].y * hb, p[k + 1].x), new Vector3(xb, p[k].y * hb, p[k].x), c);
                }
                m.Ball(new Vector3((xa + xb) * 0.5f, 0.98f * ha, 0.42f), new Vector3(0.36f, 0.17f, 0.24f), 1, crest, 0.1f);
                m.Ball(new Vector3((xa + xb) * 0.5f, 0.02f, 0.5f), new Vector3(0.4f, 0.16f, 0.35f), 1, crest, 0.1f);
            }
            if (debris)
                for (int i = 0; i < 6; i++)
                    m.Place(new Vector3(-2.3f + i * 0.92f, 0.75f + (i % 2) * 0.25f, -0.25f + (i % 3) * 0.2f), new Vector3(i * 40f, i * 25f, 20f - i * 9f)).Box(Vector3.zero, i % 2 == 0 ? new Vector3(0.38f, 0.34f, 0.34f) : new Vector3(0.75f, 0.09f, 0.18f), i % 3 == 0 ? Models.Red : Models.WoodLight);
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
