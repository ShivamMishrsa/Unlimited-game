using System;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What chases the rider, about one unit high, and the round things that roll from side to side.</summary>
    public static class DangerModels
    {
        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
        static LowPolyMesh New => new LowPolyMesh();
        static Vector2 V(float r, float y) => new Vector2(r, y);

        static readonly Color32 Steel = C(0xC4CAE2), SteelDark = C(0x8A90B8), Iron = C(0x4A4E5A), Neon = WorldModels.Neon, Pink = WorldModels.Pink, Lava = WorldModels.Lava, LavaHot = WorldModels.LavaHot;

        // ---- Snow ----

        public static LowPolyMesh Snowball()
        {
            var m = New.Ball(Vector3.zero, Vector3.one * 0.97f, 4, Models.Snow, 0.05f);
            var rng = new System.Random(4);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Vector3 Way() { float y = R(-1f, 1f), a = R(0f, 6.283f), r = Mathf.Sqrt(1f - y * y); return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            // Clumps of snow that stick to it.
            for (int i = 0; i < 26; i++) { float s = R(0.13f, 0.34f); m.Ball(Way() * (0.99f - s * 0.45f), new Vector3(s, s * R(0.75f, 1f), s), 2, Models.Snow, 0.12f); }
            // Things it has picked up on the way.
            for (int i = 0; i < 13; i++)
            {
                var dir = Way();
                m.At = Matrix4x4.TRS(dir * 0.93f, Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0, i * 50f, 0), Vector3.one);
                if (i % 3 == 0) ObstacleModels.Log(m, new Vector3(0, -0.1f, 0), new Vector3(0.12f, 0.42f, 0.04f), 0.06f, Models.WoodDark);
                else if (i % 3 == 1) ObstacleModels.Crag(m, Vector3.zero, Vector3.one * R(0.16f, 0.26f), i, Models.Rock, null, 0.5f, 2);
                else
                {
                    // The top of a small fir, half buried.
                    ObstacleModels.Log(m, new Vector3(0, -0.1f, 0), new Vector3(0, 0.3f, 0), 0.04f, Models.WoodDark);
                    for (int k = 0; k < 3; k++) m.Cone(new Vector3(0, 0.08f + k * 0.14f, 0), 0.22f - k * 0.055f, 0.01f, 0.24f - k * 0.02f, 9, k % 2 == 0 ? Models.PineDark : Models.Pine);
                }
            }
            return m.Place(Vector3.zero);
        }

        /// <summary>A rough lump of packed snow, about one unit in radius.</summary>
        public static LowPolyMesh SnowLump(int v)
        {
            var m = New;
            ObstacleModels.Crag(m, Vector3.zero, new Vector3(1f, 0.86f, 0.94f), 200 + v, Models.Snow);
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + v; m.Ball(new Vector3(Mathf.Cos(a) * 0.6f, 0.3f - 0.3f * (i % 2), Mathf.Sin(a) * 0.55f), Vector3.one * (0.42f - 0.06f * i), 2, Models.Snow, 0.13f); }
            if (v % 4 == 0) ObstacleModels.Crag(m, new Vector3(-0.6f, 0.45f, 0.3f), Vector3.one * 0.38f, v + 9, Models.Rock, null, 0.5f, 2);
            return m;
        }

        // ---- Sand ----

        /// <summary>A whirl of sand: a funnel with folds that wind upwards. Drawn half see-through, so the two layers mix.</summary>
        public static LowPolyMesh SandWhirl(bool inner)
        {
            var m = New.Of(Surface.Earth);
            Color32 dark = C(0xA86E30), light = C(0xF5D595);
            const int sides = 36, rows = 15;
            float turn = inner ? 5f : 3.4f, arms = inner ? 2f : 3f;
            float Wide(float k) => (inner ? 0.28f : 0.46f) + (inner ? 0.62f : 0.95f) * Mathf.Pow(k, 1.5f) + 0.22f * Mathf.Pow(1f - k, 5f);
            Vector3 P(int i, int r)
            {
                float a = (i % sides) / (float)sides * Mathf.PI * 2f, k = r / (float)rows, w = a * arms - k * turn * Mathf.PI;
                float d = Wide(k) * (1f + 0.13f * Mathf.Sin(w) + 0.05f * Mathf.Sin(a * 7f + k * 20f));
                // The rim is torn.
                float high = k * 1.75f + (r == rows ? 0.16f * Mathf.Sin(a * 5f) + 0.1f * Mathf.Sin(a * 11f + 1f) : 0f);
                return new Vector3(Mathf.Cos(a) * d + 0.14f * Mathf.Sin(k * 5f), high, Mathf.Sin(a) * d + 0.1f * Mathf.Cos(k * 4f));
            }
            Color32 T(int i, int r) { float a = (i % sides) / (float)sides * Mathf.PI * 2f, k = r / (float)rows; return Color32.Lerp(dark, light, 0.5f + 0.42f * Mathf.Sin(a * arms - k * turn * Mathf.PI) + 0.1f * Mathf.Sin(a * 9f + k * 30f)); }
            // Outside, and for the big one also inside: the camera looks down into it.
            for (int side = 0; side < (inner ? 1 : 2); side++)
            {
                int start = m.Colors.Count;
                for (int r = 0; r < rows; r++)
                    for (int i = 0; i < sides; i++)
                    {
                        int first = m.Colors.Count, j = i + side, n = i + 1 - side;
                        m.Quad(P(j, r), P(j, r + 1), P(n, r + 1), P(n, r), light);
                        Color32 a = T(j, r), b = T(j, r + 1), c = T(n, r + 1), d = T(n, r);
                        m.Colors[first] = a; m.Colors[first + 1] = b; m.Colors[first + 2] = c; m.Colors[first + 3] = a; m.Colors[first + 4] = c; m.Colors[first + 5] = d;
                    }
                m.Smooth(start);
            }
            if (!inner)
                for (int i = 0; i < 16; i++) { float t = i * 0.3927f, s = 0.75f + 0.35f * Mathf.Abs(Mathf.Sin(i * 2.3f)); m.Ball(new Vector3(Mathf.Cos(t) * 1.2f * s, 0.05f, Mathf.Sin(t) * 1f * s), new Vector3(0.4f, 0.2f + 0.1f * (i % 3), 0.34f), 2, C(0xF0C07E), 0.14f); }
            return m.Of(null);
        }

        // ---- Water and lava ----

        /// <summary>A breaking wave across the whole slope, one unit high, with torn foam and everything it carries.</summary>
        public static LowPolyMesh Wave(Color32 a, Color32 b, Color32 crest, Color32 inside, bool water)
        {
            var m = New;
            // Side view: a long back, a lip that falls over, and the hollow below it.
            Vector2[] key = { V(-1.6f, -0.1f), V(-1.05f, 0.24f), V(-0.55f, 0.66f), V(-0.12f, 0.95f), V(0.3f, 1.06f), V(0.58f, 0.95f), V(0.68f, 0.74f), V(0.46f, 0.72f), V(0.2f, 0.6f), V(0.08f, 0.32f), V(0.2f, 0.06f), V(0.42f, -0.1f) };
            const int fine = 2, n = 44;
            int rows = (key.Length - 1) * fine + 1;
            Vector2 Line(int k)
            {
                float t = k / (float)fine; int i = Mathf.Min((int)t, key.Length - 2); t -= i;
                Vector2 p0 = key[Mathf.Max(0, i - 1)], p1 = key[i], p2 = key[i + 1], p3 = key[Mathf.Min(key.Length - 1, i + 2)];
                return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) + (3f * p1 - p0 - 3f * p2 + p3) * (t * t * t));
            }
            Vector3 P(int i, int k)
            {
                float x = -2.9f + 5.8f * i / n, u = k / (float)(rows - 1); var p = Line(k);
                float h = 1f + 0.08f * Mathf.Sin(x * 1.9f) + 0.06f * Mathf.Sin(x * 4.7f + 1f), rough = 0.045f * Mathf.Sin(x * 9f + k * 1.3f) * Mathf.Sin(k * 0.9f);
                // Tongues at the lip hang down at different lengths.
                float lip = Mathf.Exp(-Mathf.Pow((u - 0.52f) * 9f, 2f));
                return new Vector3(x, p.y * h + rough - lip * 0.1f * Mathf.Abs(Mathf.Sin(x * 5.3f)), p.x + 0.13f * Mathf.Sin(x * 2.9f) + lip * 0.12f * Mathf.Sin(x * 7f));
            }
            Color32 Tone(int k)
            {
                float u = k / (float)(rows - 1);
                return u < 0.2f ? Color32.Lerp(a, b, u / 0.2f) : u < 0.36f ? Color32.Lerp(b, crest, (u - 0.2f) / 0.16f * 0.5f) : u < 0.56f ? crest : u < 0.66f ? Color32.Lerp(crest, inside, (u - 0.56f) / 0.1f) : inside;
            }
            m.Of(water ? Surface.Water : Surface.Lava);
            for (int k = 0; k + 1 < rows; k++) for (int i = 0; i < n; i++) m.Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), Tone(k), Tone(k + 1));
            m.Smooth(0, 120f);
            // Foam, or pieces of crust: many sizes, thick at the lip and at the foot.
            var rng = new System.Random(8);
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            m.Of(water ? Surface.Snow : Surface.Lava);
            for (int i = 0; i < 84; i++)
            {
                bool low = i % 3 == 0; int at = (int)R(1f, n - 1f); var p = low ? new Vector3(-2.9f + 5.8f * at / n, 0.02f, R(0.3f, 0.75f)) : P(at, (int)((rows - 1) * R(0.3f, 0.54f)));
                float s = R(0.05f, 0.15f) * (low ? 1.25f : 1f);
                m.Ball(p + new Vector3(R(-0.06f, 0.06f), R(0f, 0.05f), 0), new Vector3(s * 1.35f, s * 0.8f, s), s > 0.1f ? 2 : 1, water ? crest : LavaHot, 0.14f);
            }
            m.Of(null);
            if (water)
            {
                // Barrels, a crate, planks, a door and a whole tree trunk.
                for (int i = 0; i < 3; i++) { m.Place(new Vector3(-1.9f + i * 1.75f, 0.84f, -0.05f + (i % 2) * 0.2f), new Vector3(70f + i * 30f, i * 50f, 30f)); ObstacleModels.Barrel(m, new Vector3(0, -0.24f, 0), 0.19f, 0.48f, i == 1 ? Models.WoodDark : Models.Wood, C(0x8A90A0)); }
                m.Place(Vector3.zero); ObstacleModels.Log(m, new Vector3(-0.1f, 0.96f, 0.1f), new Vector3(1.6f, 0.82f, -0.15f), 0.11f, Models.WoodDark);
                m.Place(new Vector3(-0.95f, 0.9f, 0f), new Vector3(20, 30, 15)); ObstacleModels.Crate(m, Vector3.zero, Vector3.one * 0.38f, 0, Models.WoodLight, Models.Wood);
                for (int i = 0; i < 5; i++) m.Place(new Vector3(-2.4f + i * 1.15f, 0.72f + (i % 2) * 0.22f, -0.3f + (i % 3) * 0.2f), new Vector3(i * 40f, i * 25f, 20f - i * 9f)).Box(Vector3.zero, new Vector3(0.7f, 0.05f, 0.14f), i % 3 == 0 ? Models.Red : Models.WoodLight);
            }
            else
                for (int i = 0; i < 9; i++) ObstacleModels.Crag(m, new Vector3(-2.5f + i * 0.62f, 0.72f + 0.24f * (i % 2), -0.35f + 0.16f * (i % 4)), Vector3.one * (0.13f + 0.05f * (i % 3)), 210 + i, C(0x3A2B4A), null, 0.5f, 1);
            return m.Place(Vector3.zero);
        }

        // ---- Elephants ----

        public static LowPolyMesh Elephant()
        {
            var m = New;
            Color32 skin = C(0x9A918C), dark = C(0x7C736F), pink = C(0xD8A69C), tusk = C(0xFFF6E2), nail = C(0xE2D6C4);
            // The folds of the sand picture look like the folds of thick skin.
            m.Of(Surface.Earth);
            m.Tube(skin, 20, new Vector2(1f, 1.02f), new Vector4(0, 0.74f, -0.78f, 0.2f), new Vector4(0, 0.8f, -0.62f, 0.4f), new Vector4(0, 0.84f, -0.25f, 0.47f), new Vector4(0, 0.86f, 0.15f, 0.43f), new Vector4(0, 0.96f, 0.42f, 0.33f), new Vector4(0, 1.02f, 0.6f, 0.26f));
            m.Ball(new Vector3(0, 1.08f, 0.62f), new Vector3(0.3f, 0.32f, 0.29f), 3, skin, 0.02f);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.12f * k, 1.27f, 0.6f), new Vector3(0.16f, 0.13f, 0.18f), 2, skin);
                for (int z = 0; z < 2; z++)
                {
                    var foot = new Vector3(0.25f * k, 0, z == 0 ? 0.24f : -0.48f);
                    m.Step = 0.28f * k * (z == 0 ? 1f : -1f);
                    m.Tube(dark, 14, Vector2.one, At(foot + new Vector3(0, 0.66f, 0), 0.2f), At(foot + new Vector3(0, 0.38f, 0.02f), 0.155f), At(foot + new Vector3(0, 0.12f, 0), 0.145f), At(foot + new Vector3(0, 0.01f, 0.01f), 0.175f));
                    m.Of(Surface.Plain); for (int t = -1; t <= 1; t++) m.Ball(foot + new Vector3(t * 0.085f, 0.05f, 0.16f - Mathf.Abs(t) * 0.03f), new Vector3(0.042f, 0.045f, 0.03f), 1, nail); m.Of(Surface.Earth);
                    m.Step = 0f;
                }
                // Big thin ears, spread wide because it is angry.
                m.Place(new Vector3(0.28f * k, 1.1f, 0.5f), new Vector3(0, 24f * k, -8f * k));
                m.Ball(new Vector3(0.28f * k, 0.02f, 0), new Vector3(0.33f, 0.37f, 0.035f), 3, dark, 0.06f); m.Ball(new Vector3(0.28f * k, 0f, 0.026f), new Vector3(0.24f, 0.28f, 0.026f), 3, pink, 0.06f);
                m.Ball(new Vector3(0.24f * k, -0.24f, 0), new Vector3(0.16f, 0.22f, 0.033f), 2, dark);
                m.Place(Vector3.zero);
                m.Of(Surface.Plain);
                m.Tube(tusk, 10, Vector2.one, new Vector4(0.15f * k, 0.9f, 0.76f, 0.055f), new Vector4(0.2f * k, 0.78f, 0.96f, 0.05f), new Vector4(0.2f * k, 0.8f, 1.14f, 0.035f), new Vector4(0.15f * k, 0.9f, 1.26f, 0.008f));
                m.Ball(new Vector3(0.185f * k, 1.13f, 0.84f), Vector3.one * 0.05f, 2, Models.White); m.Ball(new Vector3(0.19f * k, 1.125f, 0.875f), Vector3.one * 0.03f, 1, C(0x1C1614));
                m.Of(Surface.Earth).Place(new Vector3(0.18f * k, 1.19f, 0.83f), new Vector3(0, 0, 24f * k)).Box(Vector3.zero, new Vector3(0.15f, 0.045f, 0.09f), dark); m.Place(Vector3.zero);
            }
            // The trunk is up: it trumpets.
            m.Tube(skin, 14, Vector2.one, new Vector4(0, 1.02f, 0.78f, 0.17f), new Vector4(0, 0.92f, 0.98f, 0.125f), new Vector4(0, 0.96f, 1.18f, 0.1f), new Vector4(0, 1.14f, 1.3f, 0.085f), new Vector4(0, 1.34f, 1.3f, 0.07f), new Vector4(0, 1.45f, 1.38f, 0.075f));
            m.Ball(new Vector3(0, 1.47f, 1.4f), new Vector3(0.05f, 0.045f, 0.03f), 1, pink);
            m.Tube(dark, 8, Vector2.one, new Vector4(0, 0.98f, -0.84f, 0.035f), new Vector4(0.03f, 0.8f, -1f, 0.025f), new Vector4(0.08f, 0.6f, -1.02f, 0.018f)); m.Ball(new Vector3(0.09f, 0.55f, -1.02f), new Vector3(0.04f, 0.08f, 0.04f), 1, C(0x3B3330));
            return m.Of(null);
        }

        static Vector4 At(Vector3 p, float r) => new Vector4(p.x, p.y, p.z, r);

        // ---- Ice ----

        public static LowPolyMesh IceChunk(int v)
        {
            var m = New;
            if (v % 3 == 2) return ObstacleModels.Crag(m, Vector3.zero, new Vector3(0.62f, 0.5f, 0.56f), 230 + v, C(0x4A4F86), C(0xEAF6FF), 0.5f);
            ObstacleModels.Crag(m, Vector3.zero, new Vector3(0.62f, 0.54f, 0.56f), 230 + v, v % 3 == 0 ? C(0xBDEBFF) : C(0x86CDF4), C(0xE9F8FF), 0.55f);
            // Broken icicles still hang on it.
            for (int i = 0; i < 3; i++) m.Place(new Vector3(-0.3f + i * 0.28f, -0.3f, 0.1f * (i - 1)), new Vector3(180f + 12f * i, 0, 14f - 14f * i)).Cone(Vector3.zero, 0.13f - 0.02f * i, 0f, 0.5f + 0.16f * (i % 2), 8, C(0xC9F0FF));
            return m.Place(Vector3.zero);
        }

        // ---- Thunderclouds ----

        public static LowPolyMesh Storm(Color32 light, Color32 dark, Color32 top)
        {
            var m = New.Of(Surface.Snow);      // soft and dull, like real cloud
            var rng = new System.Random(12);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 13; i++)
            {
                float a = i / 13f * Mathf.PI * 2f, r = i % 3 == 0 ? 0.45f : 1.2f;
                var at = new Vector3(Mathf.Cos(a) * r * 1.5f, R(0.1f, 0.4f), Mathf.Sin(a) * r * 0.6f); var size = new Vector3(R(0.5f, 0.78f), R(0.4f, 0.58f), R(0.42f, 0.6f));
                Puffy(at, size, i % 2 == 0 ? light : dark);
                // Smaller heads grow out of every big one.
                for (int k = 0; k < 6; k++)
                {
                    float t = k * 1.05f + i, up = R(-0.1f, 0.95f); var way = new Vector3(Mathf.Cos(t), up, Mathf.Sin(t)).normalized; float s = R(0.34f, 0.58f);
                    Puffy(at + Vector3.Scale(way, size) * 0.85f, size * s, Color32.Lerp(light, top, Mathf.Clamp01(up)));
                }
            }
            // Lightning: bent, with branches.
            m.Of(Surface.Plain);
            Color32 bolt = C(0xFFF07A, 0), core = C(0xFFFFF0, 0);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.5f + i, z = 0.3f - (i % 2) * 0.5f; var line = new Vector4[6];
                for (int k = 0; k < 6; k++) line[k] = new Vector4(x + (k % 2 == 0 ? -0.07f : 0.1f) * (k > 0 ? 1f : 0f) + k * 0.02f, -0.05f - k * 0.27f, z + 0.03f * (k % 3), Mathf.Lerp(0.05f, 0.008f, k / 5f));
                for (int k = 0; k + 1 < 6; k++) m.Tube(k < 2 ? core : bolt, 5, Vector2.one, line[k], line[k + 1]);
                Vector3 from = line[2]; m.Tube(bolt, 4, Vector2.one, At(from, 0.025f), At(from + new Vector3(0.2f, -0.14f, 0), 0.018f)); m.Tube(bolt, 4, Vector2.one, At(from + new Vector3(0.2f, -0.14f, 0), 0.018f), At(from + new Vector3(0.24f, -0.4f, 0), 0.004f));
            }
            return m.Of(null);

            void Puffy(Vector3 at, Vector3 size, Color32 c) => m.Ball(at, size, 2, c, 0.06f, Color32.Lerp(c, top, 0.75f), 0.45f);
        }

        // ---- The police drone ----

        public static LowPolyMesh Drone()
        {
            var m = New;
            Color32 a = C(0x5A5F92), b = C(0x33365E), white = C(0xE8ECFA);
            ObstacleModels.Lathe(m, new Vector3(0, -0.34f, 0), 26, new[] { V(0f, 0), V(0.4f, 0.03f), V(0.68f, 0.2f), V(0.76f, 0.34f), V(0.72f, 0.46f), V(0.5f, 0.62f), V(0.24f, 0.7f), V(0f, 0.72f) }, i => i < 3 ? b : i < 5 ? white : a, 40f);
            m.Ring(new Vector3(0, -0.02f, 0), 0.755f, 0.035f, 28, 6, Pink);
            // Red and blue lights on the roof.
            m.Box(new Vector3(0, 0.4f, 0), new Vector3(0.62f, 0.07f, 0.18f), b); m.Of(Surface.Plain).Ball(new Vector3(-0.2f, 0.45f, 0), new Vector3(0.13f, 0.09f, 0.09f), 2, C(0xFF2840, 0)).Ball(new Vector3(0.2f, 0.45f, 0), new Vector3(0.13f, 0.09f, 0.09f), 2, C(0x3A7BFF, 0)).Of(null);
            // The eye in front, and a grille with two lamps behind, where the rider sees it from above.
            m.Place(new Vector3(0, -0.06f, 0.6f), new Vector3(90, 0, 0)); ObstacleModels.Lathe(m, Vector3.zero, 22, new[] { V(0.3f, 0), V(0.3f, 0.16f), V(0.24f, 0.2f), V(0.22f, 0.12f) }, _ => b, 40f); m.Ball(new Vector3(0, 0.1f, 0), new Vector3(0.22f, 0.12f, 0.22f), 2, C(0xFF2840, 0)); m.Ball(new Vector3(0, 0.19f, 0), new Vector3(0.09f, 0.05f, 0.09f), 2, C(0xFFE0E0, 0)); m.Place(Vector3.zero);
            for (int i = 0; i < 4; i++) m.Box(new Vector3(0, -0.12f + i * 0.06f, -0.73f), new Vector3(0.4f, 0.025f, 0.06f), b); for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(0.34f * k, -0.03f, -0.67f), new Vector3(0.14f, 0.07f, 0.06f), C(0xFF3040, 0));
            for (int k = 0; k < 4; k++)
            {
                float x = (k & 1) == 0 ? -1f : 1f, z = (k & 2) == 0 ? -0.7f : 0.7f; var hub = new Vector3(1.05f * x, 0.02f, z);
                m.Tube(b, 10, new Vector2(1f, 0.6f), new Vector4(0.45f * x, 0.02f, z * 0.45f, 0.13f), new Vector4(0.8f * x, 0.1f, z * 0.8f, 0.09f), At(hub + Vector3.up * 0.06f, 0.1f));
                ObstacleModels.Lathe(m, hub, 14, new[] { V(0.09f, -0.12f), V(0.14f, -0.06f), V(0.13f, 0.22f), V(0.07f, 0.3f), V(0f, 0.31f) }, i => i == 0 ? Pink : a, 40f);
                // A guard around every rotor.
                m.Ring(hub + Vector3.up * 0.26f, 0.53f, 0.035f, 26, 6, b); m.Ring(hub + Vector3.up * 0.3f, 0.53f, 0.014f, 26, 4, Neon);
                for (int s = 0; s < 3; s++) { float t = s * 2.094f + k; m.Tube(b, 5, Vector2.one, At(hub + Vector3.up * 0.05f, 0.022f), At(hub + new Vector3(Mathf.Cos(t) * 0.52f, 0.25f, Mathf.Sin(t) * 0.52f), 0.018f)); }
            }
            // Arms that want to grab.
            for (int k = -1; k <= 1; k += 2) { m.Tube(b, 8, Vector2.one, new Vector4(0.34f * k, -0.3f, 0.3f, 0.06f), new Vector4(0.5f * k, -0.52f, 0.44f, 0.05f), new Vector4(0.4f * k, -0.72f, 0.62f, 0.045f)); for (int f = -1; f <= 1; f += 2) m.Tube(Steel, 6, Vector2.one, new Vector4(0.4f * k, -0.72f, 0.62f, 0.035f), new Vector4((0.4f + 0.1f * f) * k, -0.82f, 0.7f, 0.03f), new Vector4((0.4f + 0.04f * f) * k, -0.92f, 0.76f, 0.008f)); }
            return m;
        }

        // ---- Things that roll ----

        /// <summary>Something round that lies along the slope and rolls from side to side.</summary>
        public static LowPolyMesh Roller(PlaceKind place)
        {
            var m = New;
            if (place == PlaceKind.Snow || place == PlaceKind.Jungle || place == PlaceKind.Canyon)
            {
                ObstacleModels.Log(m, new Vector3(0, 0, -1.3f), new Vector3(0, 0, 1.3f), 0.63f, place == PlaceKind.Canyon ? Models.WoodDark : Models.Wood);
                m.Place(Vector3.zero, new Vector3(90, 0, 0)); for (int k = -1; k <= 1; k += 2) m.Ring(new Vector3(0, 0.85f * k, 0), 0.65f, 0.045f, 22, 6, Models.Red, Models.Red, Models.White); m.Place(Vector3.zero);
                // Cut-off branches.
                for (int i = 0; i < 4; i++) { float a = i * 1.9f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.2f); var at = new Vector3(0, 0, -0.6f + i * 0.4f); ObstacleModels.Log(m, at + d * 0.5f, at + d * 0.8f, 0.085f, Models.WoodDark); }
                return m;
            }
            m.Place(new Vector3(0, 0, -1.3f), new Vector3(90, 0, 0));
            switch (place)
            {
                case PlaceKind.Dunes:
                    Pillar(C(0xF6F1E6), C(0xD9CDB8), 0.07f); Bands(C(0x1B8FA6), 0.64f); break;
                case PlaceKind.Sky:
                    Pillar(C(0x9C86DA), C(0xC2B2F0), 0.07f); Bands(Models.Gold, 0.64f); break;
                case PlaceKind.Volcano:
                    m.Of(Surface.Lava); ObstacleModels.Lathe(m, Vector3.zero, 26, new[] { V(0f, 0), V(0.5f, 0), V(0.63f, 0.14f), V(0.61f, 1.3f), V(0.63f, 2.46f), V(0.5f, 2.6f), V(0f, 2.6f) }, _ => C(0x3A2B4A), 40f, (a, y) => 1f + 0.05f * Mathf.Sin(a * 5f + y * 2f)); m.Of(null); Bands(Iron, 0.64f); break;
                case PlaceKind.IceCave:
                    ObstacleModels.Lathe(m, Vector3.zero, 9, new[] { V(0f, 0), V(0.5f, 0.02f), V(0.66f, 0.2f), V(0.62f, 1.3f), V(0.66f, 2.4f), V(0.5f, 2.58f), V(0f, 2.6f) }, i => i % 2 == 0 ? C(0x8A32C8, 130) : C(0xE08CFF, 80), 20f); Bands(C(0xF0B0FF, 50), 0.66f); break;
                case PlaceKind.Town:
                    // An oil drum.
                    Drum(C(0x3E7FD0), C(0x2C5FA6)); m.Box(new Vector3(0, 1.3f, 0.64f), new Vector3(0.5f, 0.6f, 0.04f), Models.Yellow); m.Box(new Vector3(0, 1.3f, -0.64f), new Vector3(0.5f, 0.6f, 0.04f), Models.Yellow); break;
                default:
                    Drum(SteelDark, Iron); Bands(Pink, 0.67f); break;
            }
            return m.Place(Vector3.zero);

            void Pillar(Color32 a, Color32 b, float deep)
            {
                ObstacleModels.Lathe(m, Vector3.zero, 40, new[] { V(0f, 0), V(0.56f, 0), V(0.63f, 0.06f), V(0.62f, 2.54f), V(0.56f, 2.6f), V(0f, 2.6f) }, i => i == 0 || i == 5 ? b : a, 34f, (t, y) => y < 0.03f || y > 2.57f ? 1f : 1f - deep * Mathf.Abs(Mathf.Sin(t * 10f)));
            }
            void Bands(Color32 c, float r) { for (int k = 0; k < 2; k++) ObstacleModels.Lathe(m, new Vector3(0, 0.3f + k * 1.74f, 0), 26, new[] { V(r - 0.06f, 0), V(r + 0.035f, 0.02f), V(r + 0.035f, 0.24f), V(r - 0.06f, 0.26f) }, _ => c, 40f); }
            void Drum(Color32 c, Color32 d)
            {
                ObstacleModels.Lathe(m, Vector3.zero, 28, new[] { V(0f, 0.05f), V(0.58f, 0.05f), V(0.6f, 0), V(0.65f, 0.02f), V(0.65f, 0.09f), V(0.61f, 0.12f), V(0.61f, 0.82f), V(0.66f, 0.88f), V(0.61f, 0.94f), V(0.61f, 1.66f), V(0.66f, 1.72f), V(0.61f, 1.78f), V(0.61f, 2.48f), V(0.65f, 2.51f), V(0.65f, 2.58f), V(0.6f, 2.6f), V(0.58f, 2.55f), V(0f, 2.55f) }, i => i < 2 || i > 15 ? d : c, 40f);
                for (int k = 0; k < 2; k++) m.Cone(new Vector3(0.3f, k == 0 ? 0.01f : 2.53f, 0.12f), 0.09f, 0.09f, 0.05f, 12, Steel);
            }
        }
    }
}
