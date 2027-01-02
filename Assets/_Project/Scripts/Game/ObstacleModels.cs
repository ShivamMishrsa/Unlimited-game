using System;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>
    /// Everything on the ground that the rider must not touch. The rider sees the side that faces -z.
    /// Every world has four large ones and four low ones; they stay as wide and as high as the rules think they are.
    /// </summary>
    public static class ObstacleModels
    {
        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
        static LowPolyMesh New => new LowPolyMesh();

        static readonly Color32 Marble = C(0xF6F1E6), Worn = C(0xD9CDB8), PotBlue = C(0x1B8FA6), PotDark = C(0x136878), Berry = C(0xC63D5E), BerryDark = C(0x9C2A4A), Brown = C(0x5B3A2A), BrownLight = C(0x7A513A);
        static readonly Color32 Lava = WorldModels.Lava, LavaHot = WorldModels.LavaHot, Obsidian = C(0x3A2B4A), Ash = C(0xD8CDCB), AshDark = C(0xB3A3A4);
        static readonly Color32 CaveRock = C(0x4A4F86), Frost = C(0xEAF6FF), Lilac = C(0x9C86DA), LilacDark = C(0x7B66BE), LilacLight = C(0xC2B2F0);
        static readonly Color32 Steel = C(0xC4CAE2), SteelDark = C(0x8A90B8), Night = C(0x2A2A5E), Iron = C(0x4A4E5A), Black = C(0x22242C), Pink = WorldModels.Pink, Neon = WorldModels.Neon;

        // ---- Shared shapes ----

        static Color32 Shade(Color32 c, float k) => new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        /// <summary>A boulder with broken flat sides and worn edges, darker below. <paramref name="top"/> lies on it like snow, sand or moss.</summary>
        public static LowPolyMesh Crag(LowPolyMesh m, Vector3 centre, Vector3 radius, int seed, Color32 color, Color32? top = null, float capAt = 0.5f, int detail = 3)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            const int cuts = 17;
            var way = new Vector3[cuts]; var far = new float[cuts];
            for (int i = 0; i < cuts; i++)
            {
                // Spread evenly over the ball, then pushed around a little.
                float y = 1f - 2f * (i + 0.5f) / cuts, a = i * 2.39996f + R(-0.5f, 0.5f), r = Mathf.Sqrt(1f - y * y);
                way[i] = new Vector3(Mathf.Cos(a) * r, y + R(-0.2f, 0.2f), Mathf.Sin(a) * r).normalized;
                far[i] = R(0.76f, 0.98f);
            }
            var keep = m.Skin;
            m.Skin = keep ?? Surfaces.Of(color);
            int from = m.Verts.Count;
            Ico((a, b, c) =>
            {
                int first = m.Colors.Count;
                m.Tri(Point(a), Point(b), Point(c), color);
                m.Colors[first] = Tone(a); m.Colors[first + 1] = Tone(b); m.Colors[first + 2] = Tone(c);
            }, detail);
            m.Skin = keep;
            return m.Smooth(from, 27f);

            Vector3 Point(Vector3 n)
            {
                float d = 1.06f;
                for (int i = 0; i < cuts; i++) { float k = Vector3.Dot(n, way[i]); if (k > 0.1f) d = Mathf.Min(d, far[i] / k); }
                d += 0.018f * Mathf.Sin(n.x * 13f + seed) * Mathf.Sin(n.y * 11f) + 0.012f * Mathf.Sin(n.z * 23f + n.x * 9f);
                return centre + Vector3.Scale(n * d, radius);
            }
            Color32 Tone(Vector3 n)
            {
                var c = Shade(color, Mathf.Lerp(0.62f, 1.06f, Mathf.InverseLerp(-0.7f, 0.5f, n.y)));
                return top.HasValue ? Color32.Lerp(c, top.Value, Mathf.InverseLerp(capAt - 0.1f, capAt + 0.1f, n.y + 0.12f * Mathf.Sin(n.x * 7f + n.z * 9f))) : c;
            }
        }

        static void Ico(Action<Vector3, Vector3, Vector3> face, int detail)
        {
            const float t = 1.618034f;
            Vector3[] v = { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < f.Length; i += 3) Split(v[f[i]].normalized, v[f[i + 1]].normalized, v[f[i + 2]].normalized, detail);

            void Split(Vector3 a, Vector3 b, Vector3 c, int d)
            {
                if (d <= 0)
                {
                    // The same way around as all other shapes: outwards.
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), a) >= 0f) face(a, b, c); else face(a, c, b);
                    return;
                }
                Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                Split(a, ab, ca, d - 1); Split(b, bc, ab, d - 1); Split(c, ca, bc, d - 1); Split(ab, bc, ca, d - 1);
            }
        }

        /// <summary>A round shape like from a potter: x of every point is how wide it is, y how high. Colours belong to the points.</summary>
        public static LowPolyMesh Lathe(LowPolyMesh m, Vector3 at, int sides, Vector2[] line, Func<int, Color32> color, float crease = 50f, Func<float, float, float> wide = null)
        {
            int from = m.Verts.Count;
            var keep = m.Skin;
            for (int k = 0; k + 1 < line.Length; k++)
            {
                Color32 low = color(k), high = color(k + 1);
                m.Skin = keep ?? Surfaces.Of(low);
                for (int i = 0; i < sides; i++) m.Quad(P(k, i), P(k + 1, i), P(k + 1, i + 1), P(k, i + 1), low, high);
            }
            m.Skin = keep;
            return m.Smooth(from, crease);

            Vector3 P(int k, int i)
            {
                float a = (i % sides) / (float)sides * Mathf.PI * 2f, r = line[k].x * (wide != null ? wide(a, line[k].y) : 1f);
                return at + new Vector3(Mathf.Cos(a) * r, line[k].y, Mathf.Sin(a) * r);
            }
        }

        static Vector2 V(float r, float y) => new Vector2(r, y);

        /// <summary>A six-sided crystal with an uneven point: dark at the foot, bright at the tip.</summary>
        static void Crystal(LowPolyMesh m, Vector3 foot, float r, float h, float leanX, float leanZ, Color32 dark, Color32 light, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var keep = m.At;
            m.At = keep * Matrix4x4.TRS(foot, Quaternion.Euler(leanX, R(0f, 60f), leanZ), Vector3.one);
            var round = new float[6]; var shoulder = new float[6];
            for (int i = 0; i < 6; i++) { round[i] = r * R(0.82f, 1.12f); shoulder[i] = h * R(0.6f, 0.8f); }
            var tip = new Vector3(R(-0.25f, 0.25f) * r, h, R(-0.25f, 0.25f) * r);
            var middle = Color32.Lerp(dark, light, 0.45f);
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                Vector3 P(int n, float y, float k) { float a = n / 6f * Mathf.PI * 2f; return new Vector3(Mathf.Cos(a) * round[n] * k, y, Mathf.Sin(a) * round[n] * k); }
                Vector3 a0 = P(i, 0f, 0.82f), b0 = P(j, 0f, 0.82f), a1 = P(i, shoulder[i], 1f), b1 = P(j, shoulder[j], 1f);
                m.Quad(a0, a1, b1, b0, dark, middle);
                int first = m.Colors.Count;
                m.Tri(a1, tip, b1, middle);
                m.Colors[first + 1] = light;
            }
            m.At = keep;
        }

        /// <summary>A bunch of crystals that grow out of broken stone.</summary>
        static LowPolyMesh Cluster(float high, float wide, int count, Color32 dark, Color32 light, Color32 stone, Color32? top, int seed)
        {
            var m = New;
            var rng = new System.Random(seed);
            Crystal(m, new Vector3(0, -0.1f, 0.02f), 0.3f * wide, high, 0, -3f, dark, light, seed);
            for (int i = 1; i < count; i++)
            {
                float a = i * 2.39996f, d = 0.24f + 0.34f * i / count, k = 1f - 0.62f * i / count;
                Crystal(m, new Vector3(Mathf.Cos(a) * d * wide, -0.1f, Mathf.Sin(a) * d * 0.7f * wide), 0.3f * wide * (0.45f + 0.45f * k), high * k * (0.75f + 0.25f * (float)rng.NextDouble()), Mathf.Sin(a) * 20f, -Mathf.Cos(a) * 24f, dark, Color32.Lerp(dark, light, 0.5f + 0.5f * (i % 2)), seed + i);
            }
            Rubble(m, 0.66f * wide, 5, stone, top, seed);
            return m;
        }

        /// <summary>Small broken stones around the foot of something.</summary>
        static void Rubble(LowPolyMesh m, float r, int count, Color32 color, Color32? top, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 6.2832f / count + seed, s = 0.13f + 0.1f * ((i * 7 + seed) % 5) / 4f;
                Crag(m, new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r * 0.75f), new Vector3(s * 1.2f, s, s), seed + i, color, top, 0.5f, 1);
            }
        }

        /// <summary>Sand, snow or ash that has blown against the foot.</summary>
        static void Heap(LowPolyMesh m, float r, float h, Color32 color, Vector3 at = default) => m.Ball(at, new Vector3(r, h, r * 0.85f), 2, color, 0.07f);

        static LowPolyMesh Boulder(Color32 color, Color32 top, int seed, bool heap = true)
        {
            var m = New.Of(Surface.Rock);
            Crag(m, new Vector3(-0.04f, 0.78f, 0), new Vector3(0.9f, 1.38f, 0.82f), seed, color, top, 0.56f);
            Crag(m, new Vector3(0.52f, 0.22f, -0.3f), new Vector3(0.44f, 0.5f, 0.4f), seed + 3, color, top, 0.62f, 2);
            Crag(m, new Vector3(-0.58f, 0.14f, -0.28f), new Vector3(0.32f, 0.32f, 0.34f), seed + 5, color, top, 0.62f, 2);
            m.Of(null);
            if (heap) Heap(m, 1.02f, 0.17f, top);
            return m;
        }

        static LowPolyMesh Stones(Color32 color, Color32 top, int seed)
        {
            var m = New.Of(Surface.Rock);
            Crag(m, new Vector3(-0.12f, 0.12f, 0), new Vector3(0.52f, 0.42f, 0.46f), seed, color, top, 0.66f);
            Crag(m, new Vector3(0.4f, 0.06f, 0.06f), new Vector3(0.3f, 0.28f, 0.32f), seed + 1, color, top, 0.7f, 2);
            Crag(m, new Vector3(0.2f, 0.02f, -0.36f), new Vector3(0.18f, 0.16f, 0.18f), seed + 2, color, top, 0.7f, 1);
            return m.Of(null);
        }

        /// <summary>A wooden box made of boards, with a frame and a slanting board in front.</summary>
        public static void Crate(LowPolyMesh m, Vector3 centre, Vector3 size, float turn, Color32 board, Color32 frame)
        {
            var keep = m.At;
            m.At = keep * Matrix4x4.TRS(centre, Quaternion.Euler(0, turn, 0), Vector3.one);
            const int boards = 4;
            float t = 0.09f, h = size.y / boards;
            for (int i = 0; i < boards; i++) m.Box(new Vector3(0, -size.y * 0.5f + h * (i + 0.5f), 0), new Vector3(size.x - 0.07f, h - 0.022f, size.z - 0.07f), i % 2 == 0 ? board : Surf(board, 0.9f));
            for (int k = 0; k < 4; k++) m.Box(new Vector3((k & 1) == 0 ? -size.x * 0.5f + t * 0.5f : size.x * 0.5f - t * 0.5f, 0, (k & 2) == 0 ? -size.z * 0.5f + t * 0.5f : size.z * 0.5f - t * 0.5f), new Vector3(t, size.y, t), frame);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0, (size.y * 0.5f - t * 0.5f) * k, -size.z * 0.5f + 0.02f), new Vector3(size.x, t, 0.06f), frame);
                m.Box(new Vector3(0, (size.y * 0.5f - t * 0.5f) * k, size.z * 0.5f - 0.02f), new Vector3(size.x, t, 0.06f), frame);
                m.Box(new Vector3((size.x * 0.5f - 0.02f) * k, size.y * 0.5f - t * 0.5f, 0), new Vector3(0.06f, t, size.z), frame);
            }
            float a = Mathf.Atan2(size.y - t * 2f, size.x - t * 2f) * Mathf.Rad2Deg;
            m.At *= Matrix4x4.TRS(new Vector3(0, 0, -size.z * 0.5f + 0.02f), Quaternion.Euler(0, 0, a), Vector3.one);
            m.Box(Vector3.zero, new Vector3(Mathf.Sqrt(size.x * size.x + size.y * size.y) - 0.24f, 0.1f, 0.045f), frame);
            m.At = keep;

            // Only colours that the materials know are wood.
            Color32 Surf(Color32 c, float k) => k < 1f && c.Equals(Models.WoodLight) ? Models.Wood : c;
        }

        /// <summary>A barrel with a belly and iron hoops, standing on <paramref name="foot"/>.</summary>
        public static void Barrel(LowPolyMesh m, Vector3 foot, float r, float h, Color32 wood, Color32 hoop)
        {
            var line = new Vector2[7];
            for (int i = 0; i < 7; i++) { float k = i / 6f; line[i] = V(r * (0.8f + 0.2f * Mathf.Sin(k * Mathf.PI)), h * k); }
            // Staves: every second board lies a little deeper.
            Lathe(m, foot, 20, line, _ => wood, 20f, (a, _) => (Mathf.RoundToInt(a / Mathf.PI * 10f) & 1) == 0 ? 1f : 0.965f);
            m.Cone(foot + Vector3.up * (h - 0.05f), r * 0.76f, r * 0.76f, 0.03f, 14, Models.WoodLight);
            foreach (float k in new[] { 0.08f, 0.3f, 0.7f, 0.92f })
            {
                float w = r * (0.8f + 0.2f * Mathf.Sin(k * Mathf.PI)) + 0.016f;
                m.Of(Surface.Metal).Cone(foot + Vector3.up * (h * k - 0.03f), w, w, 0.06f, 16, hoop).Of(null);
            }
        }

        public static void Log(LowPolyMesh m, Vector3 from, Vector3 to, float r, Color32 bark)
        {
            var keep = m.At;
            float l = Vector3.Distance(from, to);
            m.At = keep * Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one);
            Lathe(m, Vector3.zero, 16, new[] { V(r * 1.02f, 0), V(r, l * 0.33f), V(r * 1.03f, l * 0.66f), V(r, l) }, _ => bark, 24f, (a, y) => 1f + 0.045f * Mathf.Sin(a * 7f) + 0.03f * Mathf.Sin(a * 3f + y * 2f));
            // The ends show the rings of the tree.
            foreach (float y in new[] { 0f, l })
            {
                float s = y > 0f ? 1f : -1f;
                m.Cone(new Vector3(0, y - 0.01f, 0), r * 0.93f, r * 0.93f, 0.02f, 12, Models.WoodLight);
                m.Cone(new Vector3(0, y - 0.01f + 0.004f * s, 0), r * 0.62f, r * 0.62f, 0.02f, 12, Models.Wood);
                m.Cone(new Vector3(0, y - 0.01f + 0.008f * s, 0), r * 0.5f, r * 0.5f, 0.02f, 12, Models.WoodLight);
                m.Cone(new Vector3(0, y - 0.01f + 0.012f * s, 0), r * 0.16f, r * 0.16f, 0.02f, 10, Models.Wood);
            }
            m.At = keep;
        }

        static LowPolyMesh Stump(Color32? cap)
        {
            var m = New;
            Lathe(m, new Vector3(0, -0.05f, 0), 20, new[] { V(0.66f, 0), V(0.5f, 0.12f), V(0.43f, 0.28f), V(0.42f, 0.46f) }, _ => Models.WoodDark, 30f, (a, y) => 1f + (0.16f * (1f - y / 0.46f) + 0.03f) * Mathf.Sin(a * 5f + 1f) + 0.03f * Mathf.Sin(a * 11f));
            for (int i = 0; i < 4; i++) m.Cone(new Vector3(0, 0.4f + 0.004f * i, 0), 0.41f - i * 0.11f, 0.41f - i * 0.11f, 0.015f, 14, i % 2 == 0 ? Models.WoodLight : Models.Wood);
            if (cap.HasValue) { Heap(m, 0.42f, 0.16f, cap.Value, new Vector3(0.42f, 0, 0.1f)); m.Ball(new Vector3(-0.12f, 0.43f, 0.12f), new Vector3(0.26f, 0.07f, 0.2f), 2, cap.Value, 0.08f); }
            return m;
        }

        static void Pot(LowPolyMesh m, Vector3 at, float s, Color32 a, Color32 b, Color32 band, bool handles)
        {
            Vector2[] line = { V(0.2f, 0), V(0.24f, 0.02f), V(0.42f, 0.2f), V(0.5f, 0.4f), V(0.5f, 0.5f), V(0.47f, 0.6f), V(0.34f, 0.78f), V(0.21f, 0.88f), V(0.19f, 0.97f), V(0.27f, 1.05f), V(0.28f, 1.08f), V(0.23f, 1.08f), V(0.17f, 0.96f) };
            for (int i = 0; i < line.Length; i++) line[i] *= s;
            Lathe(m, at, 22, line, i => i == 3 || i == 4 ? band : i < 3 ? a : i > 10 ? C(0x2A1A14) : b, 70f);
            // A pattern of small dots on the band.
            for (int i = 0; i < 12; i++) { float t = i / 12f * Mathf.PI * 2f; m.Ball(at + new Vector3(Mathf.Cos(t) * 0.5f, 0.45f, Mathf.Sin(t) * 0.5f) * s, Vector3.one * (0.035f * s), 0, a); }
            if (!handles) return;
            for (int k = -1; k <= 1; k += 2)
                m.Tube(b, 8, Vector2.one, P(0.2f, 0.95f), P(0.36f, 0.99f), P(0.45f, 0.84f), P(0.44f, 0.68f));
            Vector4 P(float x, float y) => new Vector4(at.x + x * s, at.y + y * s, at.z, 0.035f * s);
        }

        static void WaterRing(LowPolyMesh m, float r) => m.Ring(new Vector3(0, 0.03f, 0), r, 0.1f, 14, 4, PlaceModels.Foam);

        // ---- Large ones ----

        public static LowPolyMesh Block(PlaceKind place, int v)
        {
            switch (place)
            {
                case PlaceKind.Snow: return v == 0 ? Models.PineTree() : v == 1 ? Boulder(Models.Rock, Models.Snow, 21) : v == 2 ? Snowman() : LogPile(Models.Snow);
                case PlaceKind.Dunes: return v == 0 ? Column() : v == 1 ? Pots() : v == 2 ? Boulder(Brown, C(0xF2CB80), 33) : Market();
                case PlaceKind.Volcano:
                    return v == 0 ? Glowing(Cluster(2.55f, 1.25f, 7, Obsidian, C(0x8A68B0), Obsidian, null, 41)) : v == 1 ? Vent() : v == 2 ? Boulder(AshDark, Ash, 45) : v == 3 ? Cluster(2.3f, 1.2f, 8, C(0xC88A10, 220), C(0xFFF08A, 120), AshDark, Ash, 47) : FallingRock();
                case PlaceKind.Town: return v == 0 ? Car() : v == 1 ? PhoneBox() : v == 2 ? Container() : Buoy();
                case PlaceKind.Jungle: return v == 0 ? Mossy() : v == 1 ? Idol() : v == 2 ? Raft() : Mooring();
                case PlaceKind.IceCave: return v == 0 ? Cluster(2.5f, 1.25f, 9, C(0x7A28B8, 130), C(0xFFB0FF, 60), CaveRock, Frost, 51) : v == 1 ? Frozen() : v == 2 ? Boulder(CaveRock, Frost, 53) : Icicles();
                case PlaceKind.Sky: return v == 0 ? WorldModels.BlossomTree(false) : v == 1 ? BellTower() : v == 2 ? Boulder(LilacDark, LilacLight, 61) : Mushroom();
                case PlaceKind.City: return v == 0 ? AirConditioner() : v == 1 ? WaterTank() : v == 2 ? NeonSign() : Aerials();
                default: return v == 0 ? PlaceModels.CactusPlant() : v == 1 ? Hoodoo() : v == 2 ? Boulder(PlaceModels.Clay, PlaceModels.Cream, 71) : Barrels();
            }
        }

        /// <summary>A pillar of red stone with a wide hat, cut out by the wind.</summary>
        static LowPolyMesh Hoodoo()
        {
            var m = New;
            Lathe(m, new Vector3(0, -0.15f, 0), 22, new[] { V(0.78f, 0), V(0.66f, 0.25f), V(0.5f, 0.5f), V(0.56f, 0.66f), V(0.42f, 0.92f), V(0.46f, 1.12f), V(0.34f, 1.4f), V(0.4f, 1.62f) }, i => i % 3 == 1 ? PlaceModels.ClayLight : i % 3 == 2 ? PlaceModels.ClayDark : PlaceModels.Clay, 34f, (a, y) => 1f + 0.09f * Mathf.Sin(a * 3f + y * 3f) + 0.05f * Mathf.Sin(a * 7f - y * 4f));
            Crag(m, new Vector3(0.04f, 1.78f, 0), new Vector3(0.66f, 0.42f, 0.58f), 75, PlaceModels.ClayDark, PlaceModels.Cream, 0.55f);
            Rubble(m, 0.84f, 5, PlaceModels.Clay, PlaceModels.Cream, 77);
            return m;
        }

        static LowPolyMesh Snowman()
        {
            var m = New;
            var coal = C(0x23262E);
            m.Ball(new Vector3(0, 0.52f, 0), new Vector3(0.7f, 0.66f, 0.7f), 3, Models.Snow, 0.035f); m.Ball(new Vector3(0, 1.34f, 0), new Vector3(0.49f, 0.47f, 0.49f), 3, Models.Snow, 0.03f); m.Ball(new Vector3(0, 1.94f, 0), Vector3.one * 0.35f, 3, Models.Snow);
            Heap(m, 0.95f, 0.16f, Models.Snow);
            // Scarf with a loose end that blows to the side.
            m.Of(Surface.Cloth);
            m.Ring(new Vector3(0, 1.66f, 0), 0.31f, 0.1f, 16, 7, Models.Red, Models.Red, Models.White);
            m.Tube(Models.Red, 8, new Vector2(1f, 0.45f), new Vector4(0.2f, 1.62f, -0.32f, 0.1f), new Vector4(0.28f, 1.42f, -0.5f, 0.1f), new Vector4(0.42f, 1.24f, -0.52f, 0.11f), new Vector4(0.56f, 1.12f, -0.46f, 0.1f));
            m.Of(null);
            Lathe(m, new Vector3(0, 2.16f, 0), 20, new[] { V(0.44f, 0), V(0.45f, 0.03f), V(0.28f, 0.05f), V(0.26f, 0.2f), V(0.29f, 0.42f), V(0.27f, 0.44f), V(0f, 0.45f) }, i => i == 2 ? Models.Red : Models.Navy, 45f);
            for (int i = 0; i < 3; i++) m.Ball(new Vector3(0, 1.2f + i * 0.17f, -0.47f + Mathf.Abs(i - 1) * 0.03f), Vector3.one * 0.045f, 1, coal);
            for (int i = 0; i < 5; i++) { float a = (i - 2) * 0.3f; m.Ball(new Vector3(Mathf.Sin(a) * 0.2f, 1.83f - Mathf.Cos(a) * 0.05f + 0.03f, -0.33f + Mathf.Abs(a) * 0.05f), Vector3.one * 0.024f, 1, coal); }
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.12f * k, 2.02f, -0.315f), Vector3.one * 0.045f, 1, coal);
                // Arms of twigs with three fingers.
                Vector3 a = new Vector3(0.44f * k, 1.42f, 0), b = new Vector3(0.95f * k, 1.78f, -0.06f);
                m.Tube(Models.WoodDark, 6, Vector2.one, T(a, 0.035f), T(Vector3.Lerp(a, b, 0.5f) + Vector3.up * 0.04f, 0.03f), T(b, 0.022f));
                for (int f = -1; f <= 1; f++) m.Tube(Models.WoodDark, 5, Vector2.one, T(b - new Vector3(0.03f * k, 0.02f, 0), 0.02f), T(b + new Vector3((0.13f - 0.04f * Mathf.Abs(f)) * k, 0.1f + f * 0.08f, f * 0.05f), 0.01f));
            }
            m.Tube(Models.Orange, 8, Vector2.one, new Vector4(0, 1.94f, -0.3f, 0.07f), new Vector4(0.01f, 1.93f, -0.48f, 0.045f), new Vector4(0.02f, 1.9f, -0.66f, 0.012f));
            return m;
        }

        static Vector4 T(Vector3 p, float r) => new Vector4(p.x, p.y, p.z, r);

        static LowPolyMesh LogPile(Color32 cap)
        {
            var m = New;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3 - row; i++)
                {
                    float x = (i - (2 - row) * 0.5f) * 0.6f, y = 0.3f + row * 0.52f, s = 0.06f * ((i * 2 + row) % 3 - 1);
                    Log(m, new Vector3(x, y, -0.64f + s), new Vector3(x, y, 0.62f + s), 0.3f, (i + row) % 2 == 0 ? Models.Wood : Models.WoodDark);
                }
            // Posts that hold the pile.
            for (int k = -1; k <= 1; k += 2) m.Tube(Models.WoodDark, 7, Vector2.one, new Vector4(0.98f * k, -0.1f, -0.2f, 0.07f), new Vector4(0.93f * k, 1.05f, -0.2f, 0.055f));
            m.Ball(new Vector3(0, 1.62f, 0.02f), new Vector3(0.36f, 0.14f, 0.6f), 2, cap, 0.1f);
            for (int k = -1; k <= 1; k += 2) m.Ball(new Vector3(0.56f * k, 1.08f, 0.06f), new Vector3(0.24f, 0.1f, 0.5f), 2, cap, 0.1f);
            Heap(m, 1.05f, 0.14f, cap);
            return m;
        }

        static LowPolyMesh Column()
        {
            var m = New;
            m.Box(new Vector3(0, 0.1f, 0), new Vector3(1.4f, 0.3f, 1.25f), Worn); m.Box(new Vector3(0, 0.32f, 0), new Vector3(1.18f, 0.18f, 1.08f), Marble);
            // Drums with flutes; the upper ones have moved a little.
            for (int i = 0; i < 3; i++)
                Lathe(m, new Vector3(i * 0.035f, 0.42f + i * 0.55f, i * -0.02f), 40, new[] { V(0.44f, 0), V(0.5f - i * 0.015f, 0.03f), V(0.49f - i * 0.015f, 0.5f), V(0.43f, 0.54f) }, _ => i == 1 ? Worn : Marble, 34f, (a, y) => 1f - 0.07f * Mathf.Abs(Mathf.Sin(a * 10f)));
            // The top is broken off.
            Crag(m, new Vector3(0.05f, 2.1f, 0), new Vector3(0.5f, 0.26f, 0.48f), 7, Marble);
            m.Place(new Vector3(-0.62f, 0.2f, -0.42f), new Vector3(0, 24, 82)); Lathe(m, Vector3.zero, 24, new[] { V(0f, -0.26f), V(0.27f, -0.25f), V(0.28f, 0.2f), V(0f, 0.21f) }, _ => Worn, 34f, (a, y) => 1f - 0.07f * Mathf.Abs(Mathf.Sin(a * 6f))); m.Place(Vector3.zero);
            Heap(m, 1.05f, 0.2f, PlaceModels.Sand, new Vector3(0.15f, 0, 0.1f));
            return m;
        }

        static LowPolyMesh Pots()
        {
            var m = New;
            Pot(m, new Vector3(-0.38f, 0, 0.12f), 1f, PotBlue, PotDark, Models.Yellow, true); Pot(m, new Vector3(0.42f, 0, 0.02f), 1.04f, Berry, BerryDark, Worn, true);
            Pot(m, new Vector3(0, 1.06f, 0.06f), 1.06f, PotDark, PotBlue, Worn, false); Pot(m, new Vector3(0.02f, 0, -0.5f), 0.46f, Worn, Marble, Berry, false);
            // The upper one stands on a board.
            m.Box(new Vector3(0, 1.08f, 0.06f), new Vector3(1.15f, 0.07f, 0.62f), Models.WoodDark);
            Heap(m, 0.98f, 0.12f, PlaceModels.Sand);
            return m;
        }

        static LowPolyMesh Market()
        {
            var m = New;
            Crate(m, new Vector3(0, 0.5f, 0.02f), new Vector3(1.42f, 1f, 1.05f), 0, BrownLight, Brown);
            Color32[] cloth = { Berry, C(0x6A3FB0), PotBlue };
            for (int i = 0; i < 3; i++)
            {
                // Carpets: rolled up, with a bright edge and rings at the end.
                m.Place(new Vector3(-0.44f + i * 0.44f, 0.72f, 0.05f), new Vector3(-6, i * 40, i * 8 - 8)).Of(Surface.Cloth);
                float h = 1.32f + (i % 2) * 0.24f;
                Lathe(m, Vector3.zero, 18, new[] { V(0.2f, 0), V(0.2f, h - 0.2f), V(0.205f, h - 0.19f), V(0.205f, h - 0.11f), V(0.2f, h - 0.1f), V(0.2f, h) }, k => k == 2 || k == 3 ? Models.Yellow : cloth[i], 50f);
                for (int r = 0; r < 4; r++) m.Cone(new Vector3(0, h - 0.014f + r * 0.004f, 0), 0.198f - r * 0.05f, 0.198f - r * 0.05f, 0.015f, 14, r % 2 == 0 ? Worn : cloth[i]);
                m.Of(null);
            }
            m.Place(Vector3.zero);
            Heap(m, 1.05f, 0.14f, PlaceModels.Sand);
            return m;
        }

        /// <summary>Heat that comes up between the stones.</summary>
        static LowPolyMesh Glowing(LowPolyMesh m)
        {
            m.Ball(new Vector3(0, 0f, 0), new Vector3(0.62f, 0.1f, 0.5f), 2, Lava, 0.1f);
            for (int i = 0; i < 5; i++) { float a = i * 1.3f; m.Of(Surface.Plain).Tube(LavaHot, 5, new Vector2(1f, 0.5f), T(new Vector3(Mathf.Cos(a) * 0.5f, 0.06f, Mathf.Sin(a) * 0.4f), 0.05f), T(new Vector3(Mathf.Cos(a + 0.15f) * 0.8f, 0.03f, Mathf.Sin(a + 0.15f) * 0.6f), 0.035f), T(new Vector3(Mathf.Cos(a) * 1.0f, 0.0f, Mathf.Sin(a) * 0.78f), 0.015f)).Of(null); }
            return m;
        }

        static LowPolyMesh Vent()
        {
            var m = New;
            Lathe(m, new Vector3(0, -0.1f, 0), 28, new[] { V(1f, 0), V(0.84f, 0.3f), V(0.7f, 0.66f), V(0.6f, 1f), V(0.54f, 1.34f), V(0.44f, 1.42f), V(0.34f, 1.3f) }, i => i >= 5 ? C(0x8A3420) : i >= 4 ? Obsidian : AshDark, 34f, (a, y) => 1f + 0.08f * Mathf.Sin(a * 6f + y * 2f) + 0.05f * Mathf.Sin(a * 13f - y * 5f));
            m.Cone(new Vector3(0, 1.16f, 0), 0.4f, 0.3f, 0.06f, 14, LavaHot);
            m.Of(Surface.Plain);
            // Streams that run down, hot above and darker below.
            for (int i = 0; i < 5; i++)
            {
                float a = -1.57f + (i - 2) * 0.62f, b = a + 0.12f * (i % 2 == 0 ? 1f : -1f), end = 0.25f + 0.3f * (i % 3);
                Vector3 P(float t, float y, float k) { float r = Mathf.Lerp(1.02f, 0.58f, Mathf.Pow(y / 1.3f, 0.7f)) * k; return new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); }
                m.Tube(LavaHot, 6, new Vector2(1f, 0.6f), T(P(a, 1.3f, 0.85f), 0.07f), T(P(a, 1.05f, 1f), 0.085f), T(P(b, 0.8f, 1f), 0.07f));
                m.Tube(Lava, 6, new Vector2(1f, 0.6f), T(P(b, 0.82f, 1f), 0.07f), T(P(a, (0.8f + end) * 0.5f, 1f), 0.085f), T(P(b, end, 1f), 0.06f));
            }
            // A splash of lava in the air.
            m.Tube(LavaHot, 8, Vector2.one, new Vector4(0, 1.15f, 0, 0.2f), new Vector4(0.03f, 1.5f, 0, 0.13f), new Vector4(0.06f, 1.82f, 0, 0.05f));
            m.Ball(new Vector3(0.12f, 2.05f, 0), new Vector3(0.11f, 0.15f, 0.11f), 2, Lava); m.Ball(new Vector3(-0.22f, 1.78f, -0.05f), new Vector3(0.08f, 0.1f, 0.08f), 2, LavaHot);
            m.Of(null);
            Rubble(m, 0.95f, 6, Obsidian, Ash, 43);
            return m;
        }

        static LowPolyMesh FallingRock()
        {
            var m = New.Of(Surface.Lava);
            Crag(m, new Vector3(0, 0.78f, 0), new Vector3(0.84f, 1f, 0.84f), 49, Obsidian);
            m.Of(Surface.Plain);
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; m.Tube(i % 2 == 0 ? Lava : LavaHot, 6, Vector2.one, T(new Vector3(Mathf.Cos(a) * 0.4f, 1.4f, Mathf.Sin(a) * 0.4f), 0.16f), T(new Vector3(Mathf.Cos(a) * 0.34f, 1.8f, Mathf.Sin(a) * 0.34f), 0.1f), T(new Vector3(Mathf.Cos(a) * 0.16f, 2.25f + 0.2f * (i % 2), Mathf.Sin(a) * 0.16f), 0.01f)); }
            return m.Of(null);
        }

        static LowPolyMesh Car()
        {
            var m = New;
            Color32 paint = Models.Yellow, glass = C(0x24324A), rubber = C(0x2A2C34);
            // The body from the side, as wide as the car, narrower towards the roof.
            Vector2[] side = { new Vector2(-1.02f, 0.34f), new Vector2(-1.06f, 0.62f), new Vector2(-1.0f, 0.92f), new Vector2(-0.78f, 0.98f), new Vector2(-0.52f, 1.52f), new Vector2(-0.3f, 1.62f), new Vector2(0.28f, 1.6f), new Vector2(0.62f, 1.06f), new Vector2(1.04f, 0.96f), new Vector2(1.12f, 0.64f), new Vector2(1.06f, 0.34f) };
            float Wide(float y) => y > 1f ? Mathf.Lerp(0.66f, 0.54f, (y - 1f) / 0.6f) : Mathf.Lerp(0.68f, 0.74f, Mathf.Sin(Mathf.InverseLerp(0.3f, 1f, y) * Mathf.PI));
            int from = m.Verts.Count;
            for (int i = 0; i < side.Length; i++)
            {
                Vector2 a = side[i], b = side[(i + 1) % side.Length]; float wa = Wide(a.y), wb = Wide(b.y);
                m.Quad(new Vector3(-wa, a.y, a.x), new Vector3(-wb, b.y, b.x), new Vector3(wb, b.y, b.x), new Vector3(wa, a.y, a.x), paint);
            }
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < side.Length; i++)
                {
                    Vector2 a = side[i], b = side[(i + 1) % side.Length];
                    Vector3 p = new Vector3(Wide(a.y) * k, a.y, a.x), q = new Vector3(Wide(b.y) * k, b.y, b.x), mid = new Vector3(0.72f * k, 0.8f, 0);
                    if (k > 0) m.Tri(p, q, mid, paint); else m.Tri(q, p, mid, paint);
                }
            m.Smooth(from, 32f);
            // Windows: dark glass just outside the paint.
            void Pane(Vector2 a, Vector2 b, float w0, float w1) { Vector3 o = Vector3.Cross(new Vector3(0, b.y - a.y, b.x - a.x), Vector3.right).normalized * 0.012f; m.Quad(new Vector3(-w0, a.y, a.x) + o, new Vector3(-w1, b.y, b.x) + o, new Vector3(w1, b.y, b.x) + o, new Vector3(w0, a.y, a.x) + o, glass); }
            Pane(new Vector2(-0.755f, 1.04f), new Vector2(-0.55f, 1.46f), 0.56f, 0.48f);
            m.Box(new Vector3(0, 1.3f, -0.02f), new Vector3(1.27f, 0.36f, 0.74f), glass, 0.9f); m.Box(new Vector3(0, 1.3f, 0), new Vector3(1.3f, 0.42f, 0.07f), paint, 0.9f);
            // Bumpers, lamps, number plate and the sign on the roof.
            m.Of(Surface.Metal).Box(new Vector3(0, 0.42f, -1.07f), new Vector3(1.46f, 0.15f, 0.14f), C(0x9AA2B4)).Of(null);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.54f * k, 0.76f, -1.05f), new Vector3(0.27f, 0.2f, 0.07f), C(0xFF2A26, 30)); m.Box(new Vector3(0.3f * k, 0.76f, -1.05f), new Vector3(0.15f, 0.14f, 0.06f), C(0xFFB640, 60));
                m.Ball(new Vector3(0.8f * k, 1.1f, 0.5f), new Vector3(0.1f, 0.08f, 0.06f), 1, paint);
                for (int z = -1; z <= 1; z += 2)
                {
                    m.Place(new Vector3(0.56f * k, 0.3f, 0.64f * z), new Vector3(0, 0, -90f * k));
                    Lathe(m, Vector3.zero, 20, new[] { V(0.3f, -0.08f), V(0.33f, -0.04f), V(0.33f, 0.14f), V(0.28f, 0.18f), V(0.2f, 0.17f) }, _ => rubber, 50f); m.Of(Surface.Metal).Cone(new Vector3(0, 0.1f, 0), 0.2f, 0.16f, 0.07f, 12, C(0xB4BCCC)).Of(null);
                    m.Place(Vector3.zero);
                }
            }
            m.Box(new Vector3(0, 0.62f, -1.07f), new Vector3(0.42f, 0.13f, 0.03f), Models.White);
            for (int i = 0; i < 10; i++) m.Box(new Vector3(-0.63f + i * 0.14f, 0.96f - (i % 2) * 0.06f, -1.01f), new Vector3(0.07f, 0.055f, 0.05f), Black);
            m.Box(new Vector3(0, 1.7f, 0), new Vector3(0.5f, 0.18f, 0.24f), C(0xFFF3C0, 30)); m.Box(new Vector3(0, 1.69f, -0.13f), new Vector3(0.3f, 0.07f, 0.02f), Black);
            WaterRing(m, 1.02f);
            return m;
        }

        static LowPolyMesh PhoneBox()
        {
            var m = New;
            Color32 red = Models.Red, deep = C(0xB82A28), glass = C(0xCFEFFF, 110);
            m.Box(new Vector3(0, 0.1f, 0), new Vector3(1.16f, 0.24f, 1.1f), deep); m.Box(new Vector3(0, 1.05f, 0), new Vector3(0.9f, 1.8f, 0.86f), glass);
            for (int k = 0; k < 4; k++) m.Box(new Vector3((k & 1) == 0 ? -0.47f : 0.47f, 1.1f, (k & 2) == 0 ? -0.45f : 0.45f), new Vector3(0.13f, 1.9f, 0.13f), red);
            // Bars of the windows, on the three sides that can be seen.
            for (int i = 0; i < 6; i++) { float y = 0.48f + i * 0.28f; m.Box(new Vector3(0, y, -0.455f), new Vector3(0.84f, 0.035f, 0.05f), red); for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(0.475f * k, y, 0), new Vector3(0.05f, 0.035f, 0.8f), red); }
            for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(0.24f * k, 1.15f, -0.455f), new Vector3(0.035f, 1.6f, 0.05f), red); for (int z = -1; z <= 1; z += 2) m.Box(new Vector3(0.475f * k, 1.15f, 0.2f * z), new Vector3(0.05f, 1.6f, 0.035f), red); }
            m.Box(new Vector3(0, 0.34f, -0.45f), new Vector3(0.84f, 0.26f, 0.07f), red); for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(0.47f * k, 0.34f, 0), new Vector3(0.07f, 0.26f, 0.8f), red);
            m.Box(new Vector3(0, 2.08f, 0), new Vector3(1.12f, 0.3f, 1.06f), red); m.Box(new Vector3(0, 2.08f, -0.54f), new Vector3(0.78f, 0.17f, 0.04f), C(0xFFF6DC, 70)); for (int i = 0; i < 5; i++) m.Box(new Vector3(-0.24f + i * 0.12f, 2.08f, -0.565f), new Vector3(0.06f, 0.08f, 0.012f), Black);
            // The round roof.
            for (int i = 0; i < 4; i++) { float k = i / 4f; m.Box(new Vector3(0, 2.25f + k * 0.17f, 0), new Vector3(1.14f - k * k * 0.5f, 0.07f, 1.08f - k * k * 0.5f), i == 0 ? deep : red); }
            WaterRing(m, 0.82f);
            return m;
        }

        static LowPolyMesh Container()
        {
            var m = New;
            Color32 green = C(0x2F9E5B), deep = C(0x1F7A44), bag = C(0x3B3F4C);
            m.Box(new Vector3(0, 0.78f, 0), new Vector3(1.34f, 1.12f, 1f), green, 1.06f);
            for (int i = 0; i < 5; i++) m.Box(new Vector3(-0.52f + i * 0.26f, 0.72f, -0.51f), new Vector3(0.07f, 0.94f, 0.07f), deep);
            m.Box(new Vector3(0, 1.3f, -0.55f), new Vector3(1.5f, 0.1f, 0.12f), deep); m.Box(new Vector3(0, 0.98f, -0.56f), new Vector3(0.44f, 0.26f, 0.03f), Models.Yellow);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Of(Surface.Metal).Box(new Vector3(0.76f * k, 1.05f, 0), new Vector3(0.1f, 0.12f, 0.5f), C(0x9AA2B4)).Of(null);
                for (int z = -1; z <= 1; z += 2) { m.Place(new Vector3(0.48f * k, 0.13f, 0.36f * z), new Vector3(0, 0, 90)).Cone(new Vector3(0, -0.05f, 0), 0.14f, 0.14f, 0.1f, 12, Black); m.Place(Vector3.zero); }
            }
            // The lid does not close any more: bags, a bottle and a bone look out.
            m.Place(new Vector3(0, 1.66f, 0.16f), new Vector3(-24, 0, 0)).Box(Vector3.zero, new Vector3(1.46f, 0.1f, 1.02f), deep); m.Box(new Vector3(0, 0.07f, 0), new Vector3(1.1f, 0.06f, 0.7f), green); m.Place(Vector3.zero);
            m.Of(Surface.Cloth).Ball(new Vector3(-0.3f, 1.42f, -0.26f), new Vector3(0.36f, 0.27f, 0.3f), 3, bag, 0.09f).Ball(new Vector3(0.34f, 1.4f, -0.28f), new Vector3(0.32f, 0.24f, 0.28f), 3, C(0x5A4A7C), 0.09f).Of(null);
            m.Cone(new Vector3(-0.3f, 1.66f, -0.26f), 0.05f, 0.11f, 0.12f, 8, bag); m.Place(new Vector3(0.05f, 1.42f, -0.42f), new Vector3(0, 0, -20)).Cone(Vector3.zero, 0.07f, 0.07f, 0.2f, 10, C(0x7ACB6A, 190)); m.Cone(new Vector3(0, 0.2f, 0), 0.07f, 0.025f, 0.12f, 10, C(0x7ACB6A, 190)); m.Place(Vector3.zero);
            WaterRing(m, 0.95f);
            return m;
        }

        static LowPolyMesh Buoy()
        {
            var m = New;
            Lathe(m, new Vector3(0, -0.15f, 0), 22, new[] { V(0.55f, 0), V(0.76f, 0.14f), V(0.78f, 0.34f), V(0.66f, 0.5f), V(0.5f, 0.55f), V(0.42f, 0.85f), V(0.36f, 1.15f), V(0.28f, 1.5f), V(0.24f, 1.62f), V(0f, 1.64f) }, i => i == 5 || i == 6 ? Models.White : Models.Red, 44f);
            // A cage around the lamp.
            m.Ball(new Vector3(0, 1.76f, 0), new Vector3(0.15f, 0.2f, 0.15f), 2, C(0xFFE066, 10));
            m.Of(Surface.Metal);
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); m.Tube(C(0x9AA2B4), 5, Vector2.one, T(d * 0.2f + Vector3.up * 1.48f, 0.022f), T(d * 0.24f + Vector3.up * 1.78f, 0.022f), T(d * 0.06f + Vector3.up * 2.08f, 0.022f)); }
            m.Ball(new Vector3(0, 2.14f, 0), Vector3.one * 0.08f, 1, C(0x9AA2B4)); m.Ring(new Vector3(0, 0.36f, 0), 0.62f, 0.03f, 18, 5, C(0x9AA2B4));
            m.Of(null);
            WaterRing(m, 0.86f);
            return m;
        }

        static LowPolyMesh Mossy()
        {
            var m = Boulder(PlaceModels.StoneDark, PlaceModels.Grass, 81, false);
            m.Crown(new Vector3(0.1f, 1.95f, 0.1f), new Vector3(0.45f, 0.24f, 0.4f), 9, 0.42f, PlaceModels.Leaf, PlaceModels.LeafLight, 5, 3);
            WaterRing(m, 0.98f);
            return m;
        }

        static LowPolyMesh Idol()
        {
            var m = New;
            Color32 stone = PlaceModels.Stone, dark = PlaceModels.StoneDark;
            m.Box(new Vector3(0, 0.1f, 0), new Vector3(1.5f, 0.34f, 1.2f), dark); m.Box(new Vector3(0, 0.95f, 0), new Vector3(1.24f, 1.6f, 0.95f), stone, 0.9f);
            // Brow, nose, ears, lips with teeth, and eyes that glow.
            m.Box(new Vector3(0, 1.58f, -0.45f), new Vector3(1.12f, 0.17f, 0.26f), dark); m.Box(new Vector3(0, 1.22f, -0.52f), new Vector3(0.26f, 0.56f, 0.28f), stone, 0.7f); m.Ball(new Vector3(0, 0.99f, -0.58f), new Vector3(0.2f, 0.12f, 0.14f), 2, stone);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.31f * k, 1.34f, -0.44f), new Vector3(0.18f, 0.15f, 0.08f), 2, dark); m.Ball(new Vector3(0.31f * k, 1.34f, -0.47f), new Vector3(0.115f, 0.09f, 0.08f), 2, C(0xFFD23A, 10));
                m.Box(new Vector3(0.66f * k, 1.22f, -0.05f), new Vector3(0.16f, 0.66f, 0.34f), dark); m.Ball(new Vector3(0.68f * k, 0.86f, -0.05f), new Vector3(0.11f, 0.13f, 0.15f), 2, C(0xF0B42E, 160));
                // Carved lines on the cheeks.
                for (int i = 0; i < 2; i++) m.Place(new Vector3(0.46f * k, 0.98f - i * 0.15f, -0.465f), new Vector3(0, 0, -24f * k)).Box(Vector3.zero, new Vector3(0.26f, 0.05f, 0.05f), dark); m.Place(Vector3.zero);
            }
            m.Box(new Vector3(0, 0.62f, -0.48f), new Vector3(0.86f, 0.36f, 0.14f), dark); m.Box(new Vector3(0, 0.62f, -0.53f), new Vector3(0.7f, 0.2f, 0.1f), C(0x7A2420));
            for (int i = 0; i < 5; i++) m.Box(new Vector3(-0.26f + i * 0.13f, 0.66f, -0.58f), new Vector3(0.1f, 0.13f, 0.05f), Marble);
            // A crown of steps, with moss and plants.
            m.Box(new Vector3(0, 1.86f, 0), new Vector3(1.36f, 0.24f, 1.08f), dark); m.Box(new Vector3(0, 2.05f, 0), new Vector3(1f, 0.2f, 0.84f), stone); m.Ball(new Vector3(0, 2.13f, 0.02f), new Vector3(0.5f, 0.1f, 0.42f), 2, PlaceModels.Grass, 0.12f); m.Ball(new Vector3(-0.5f, 1.98f, -0.3f), new Vector3(0.24f, 0.07f, 0.2f), 2, PlaceModels.Grass, 0.12f);
            m.Crown(new Vector3(0.1f, 2.22f, 0.05f), new Vector3(0.4f, 0.16f, 0.32f), 7, 0.36f, PlaceModels.Leaf, PlaceModels.LeafLight, 9, 3);
            WaterRing(m, 0.95f);
            return m;
        }

        static LowPolyMesh Raft()
        {
            var m = New;
            for (int i = 0; i < 5; i++) Log(m, new Vector3(-0.64f + i * 0.32f, 0.06f, -0.72f + 0.05f * (i % 2)), new Vector3(-0.64f + i * 0.32f, 0.06f, 0.7f - 0.05f * (i % 2)), 0.15f, i % 2 == 0 ? Models.WoodDark : Models.Wood);
            Crate(m, new Vector3(-0.05f, 0.7f, 0.02f), new Vector3(1.12f, 0.98f, 1f), 0, Models.Wood, Models.WoodDark); Crate(m, new Vector3(0.06f, 1.63f, 0.02f), new Vector3(0.88f, 0.86f, 0.84f), 20, Models.WoodLight, Models.Wood);
            // Ropes.
            m.Box(new Vector3(-0.32f, 0.72f, 0.02f), new Vector3(0.05f, 1.03f, 1.06f), Worn); m.Box(new Vector3(0.24f, 0.72f, 0.02f), new Vector3(0.05f, 1.03f, 1.06f), Worn);
            WaterRing(m, 1f);
            return m;
        }

        static LowPolyMesh Mooring()
        {
            var m = New;
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + 0.5f; var p = new Vector3(Mathf.Cos(a) * 0.38f, -0.3f, Mathf.Sin(a) * 0.32f);
                Log(m, p, p + new Vector3(-Mathf.Cos(a) * 0.08f, 2.15f + i * 0.28f, 0), 0.25f, i == 1 ? Models.Wood : Models.WoodDark);
            }
            // Rope, wound around them, and a ring of moss at the water.
            for (int i = 0; i < 4; i++) m.Ring(new Vector3(0, 1.08f + i * 0.095f, 0), 0.63f + 0.012f * (i % 2), 0.055f, 20, 6, Worn, C(0xB9A98C));
            m.Tube(Worn, 6, Vector2.one, new Vector4(0.5f, 1.1f, -0.42f, 0.04f), new Vector4(0.62f, 0.72f, -0.52f, 0.04f), new Vector4(0.56f, 0.3f, -0.56f, 0.03f));
            m.Ring(new Vector3(0, 0.16f, 0), 0.6f, 0.1f, 14, 5, PlaceModels.Leaf, PlaceModels.Grass);
            WaterRing(m, 0.84f);
            return m;
        }

        static LowPolyMesh Frozen()
        {
            var m = New;
            Color32 ice = C(0xE9F8FF), deep = C(0x3E93D4, 190);
            m.Box(new Vector3(0, 0.95f, 0.1f), new Vector3(1.42f, 2.05f, 0.9f), ice, 0.92f); m.Box(new Vector3(0, 0.98f, -0.34f), new Vector3(1.14f, 1.52f, 0.06f), deep, 0.95f);
            // A fish, drawn in the ice, with bubbles.
            m.Of(Surface.Plain);
            m.Ball(new Vector3(-0.08f, 1f, -0.38f), new Vector3(0.34f, 0.23f, 0.07f), 3, Models.Orange);
            for (int k = -1; k <= 1; k++) m.Sheet(new Vector3(0.18f, 1f, -0.4f), new Vector3(0.5f, 1f + 0.24f * k + 0.1f, -0.42f), new Vector3(0.5f, 1f + 0.24f * k - 0.08f, -0.42f), k == 0 ? Models.Orange : Models.Red);
            m.Sheet(new Vector3(-0.2f, 1.18f, -0.4f), new Vector3(0.04f, 1.4f, -0.41f), new Vector3(0.1f, 1.18f, -0.4f), Models.Red); m.Ball(new Vector3(-0.02f, 1f, -0.44f), new Vector3(0.035f, 0.2f, 0.02f), 1, Models.White); m.Ball(new Vector3(0.1f, 1f, -0.43f), new Vector3(0.03f, 0.17f, 0.02f), 1, Models.White);
            m.Ball(new Vector3(-0.26f, 1.06f, -0.44f), Vector3.one * 0.055f, 2, Models.White); m.Ball(new Vector3(-0.28f, 1.06f, -0.485f), Vector3.one * 0.028f, 1, Black);
            for (int i = 0; i < 4; i++) m.Ball(new Vector3(-0.42f + 0.05f * (i % 2), 1.24f + i * 0.12f, -0.38f), Vector3.one * (0.045f - i * 0.006f), 1, Models.White);
            m.Of(null);
            Crag(m, new Vector3(0.58f, 0.18f, -0.32f), new Vector3(0.34f, 0.36f, 0.32f), 55, ice, null, 0.5f, 2); Crag(m, new Vector3(-0.64f, 0.12f, -0.26f), new Vector3(0.26f, 0.26f, 0.26f), 56, C(0xBDEBFF), null, 0.5f, 2);
            m.Ball(new Vector3(0, 1.97f, 0.1f), new Vector3(0.62f, 0.13f, 0.4f), 2, Frost, 0.1f); for (int i = 0; i < 5; i++) m.Place(new Vector3(-0.5f + i * 0.25f, 1.95f, -0.34f), new Vector3(180, 0, 0)).Cone(Vector3.zero, 0.05f, 0f, 0.18f + 0.14f * (i * 2 % 3) * 0.5f, 7, C(0xC9F0FF)); m.Place(Vector3.zero);
            Heap(m, 0.98f, 0.14f, Frost);
            return m;
        }

        static LowPolyMesh Icicles()
        {
            var m = New;
            for (int i = 0; i < 4; i++)
            {
                float h = i == 1 ? 2.45f : 1.5f + 0.22f * i - (i == 3 ? 1f : 0f), r = i == 1 ? 0.46f : 0.36f;
                var line = new Vector2[8];
                // Water that froze drop by drop: rings that get narrower.
                for (int k = 0; k < 8; k++) { float t = k / 7f; line[k] = V(r * Mathf.Pow(1f - t, 0.8f) * (1f + 0.1f * Mathf.Sin(k * 2.4f + i)) + (k < 7 ? 0.02f : 0f), h * t); }
                Lathe(m, new Vector3((i - 1.3f) * 0.42f, -0.1f, (i % 2) * 0.16f - (i == 3 ? 0.3f : 0f)), 16, line, k => Color32.Lerp(CaveRock, C(0xC9F0FF), Mathf.InverseLerp(1f, 6f, k)), 60f, (a, y) => 1f + 0.07f * Mathf.Sin(a * 5f + y * 3f));
            }
            Rubble(m, 0.85f, 5, CaveRock, Frost, 57); Heap(m, 0.98f, 0.18f, Frost);
            return m;
        }

        static LowPolyMesh BellTower()
        {
            var m = New;
            Color32 roof = C(0xF0B42E);
            m.Box(new Vector3(0, 0.1f, 0), new Vector3(1.45f, 0.3f, 1.25f), LilacDark); m.Box(new Vector3(0, 0.3f, 0), new Vector3(1.22f, 0.16f, 1.02f), Lilac);
            for (int k = 0; k < 4; k++) Lathe(m, new Vector3((k & 1) == 0 ? -0.44f : 0.44f, 0.36f, (k & 2) == 0 ? -0.34f : 0.34f), 12, new[] { V(0.15f, 0), V(0.15f, 0.08f), V(0.1f, 0.13f), V(0.09f, 1.1f), V(0.14f, 1.18f), V(0.15f, 1.28f) }, _ => LilacLight, 40f);
            m.Box(new Vector3(0, 1.7f, 0), new Vector3(1.2f, 0.16f, 1f), Lilac);
            // A curved roof with turned-up corners.
            Lathe(m, new Vector3(0, 1.74f, 0), 24, new[] { V(0.98f, 0.03f), V(0.84f, 0.06f), V(0.55f, 0.24f), V(0.3f, 0.5f), V(0.09f, 0.68f), V(0.05f, 0.74f) }, _ => roof, 44f, (a, y) => 1f + 0.12f * Mathf.Abs(Mathf.Cos(a * 2f + Mathf.PI * 0.5f)) * (1f - y));
            m.Ball(new Vector3(0, 2.52f, 0), Vector3.one * 0.09f, 2, Models.Gold);
            m.Of(Surface.Metal); Lathe(m, new Vector3(0, 0.78f, 0), 22, new[] { V(0.36f, 0), V(0.35f, 0.04f), V(0.27f, 0.16f), V(0.23f, 0.4f), V(0.16f, 0.52f), V(0f, 0.56f) }, _ => Models.Gold, 60f); m.Ring(new Vector3(0, 0.86f, 0), 0.31f, 0.02f, 18, 5, Models.GoldEdge); m.Ball(new Vector3(0, 0.76f, 0), Vector3.one * 0.08f, 2, Models.GoldEdge); m.Cone(new Vector3(0, 1.32f, 0), 0.03f, 0.03f, 0.34f, 7, Models.GoldEdge); m.Of(null);
            Rubble(m, 0.9f, 4, LilacDark, LilacLight, 63);
            return m;
        }

        static LowPolyMesh Mushroom()
        {
            var m = New;
            Color32 cap = C(0xE8508C), capDark = C(0xC03070), gill = C(0xFFE3EE);
            Lathe(m, new Vector3(0, -0.1f, 0), 18, new[] { V(0.46f, 0), V(0.34f, 0.18f), V(0.26f, 0.6f), V(0.25f, 1f), V(0.3f, 1.3f) }, _ => Marble, 60f, (a, y) => 1f + 0.03f * Mathf.Sin(a * 9f));
            Lathe(m, new Vector3(0, 0.95f, 0), 18, new[] { V(0.27f, 0.1f), V(0.44f, 0f), V(0.43f, 0.03f), V(0.27f, 0.16f) }, _ => gill, 60f, (a, y) => 1f + 0.06f * Mathf.Sin(a * 8f));
            Lathe(m, new Vector3(0, 1.18f, 0), 30, new[] { V(0.28f, 0.1f), V(0.82f, 0f), V(0.9f, 0.04f), V(0.9f, 0.14f), V(0.82f, 0.38f), V(0.62f, 0.68f), V(0.34f, 0.88f), V(0f, 0.95f) }, i => i == 0 ? Shade(gill, 0.8f) : i == 1 ? gill : i <= 3 ? capDark : cap, 50f);
            for (int i = 0; i < 9; i++)
            {
                float a = -1.57f + (i - 4) * 0.72f, y = i % 2 == 0 ? 0.36f : 0.64f, r = i % 2 == 0 ? 0.82f : 0.63f, s = 0.14f - 0.02f * (i % 3);
                var n = new Vector3(Mathf.Cos(a), i % 2 == 0 ? 0.45f : 1f, Mathf.Sin(a)).normalized;
                m.At = Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * r, 1.18f + y, Mathf.Sin(a) * r), Quaternion.FromToRotation(Vector3.up, n), Vector3.one);
                m.Ball(Vector3.zero, new Vector3(s, 0.045f, s), 2, Models.White);
            }
            m.Place(Vector3.zero);
            // A small one beside it, and grass.
            Lathe(m, new Vector3(0.5f, -0.05f, -0.34f), 12, new[] { V(0.09f, 0), V(0.07f, 0.32f) }, _ => Marble, 60f); Lathe(m, new Vector3(0.5f, 0.22f, -0.34f), 16, new[] { V(0.07f, 0.04f), V(0.24f, 0f), V(0.25f, 0.05f), V(0.17f, 0.2f), V(0f, 0.27f) }, i => i < 2 ? gill : cap, 50f);
            m.Crown(new Vector3(0, 0.1f, 0), new Vector3(0.7f, 0.12f, 0.55f), 9, 0.34f, C(0x4C9A6A), C(0x8CDD9A), 12, 3);
            return m;
        }

        static LowPolyMesh AirConditioner()
        {
            var m = New;
            m.Box(new Vector3(0, 0.98f, 0), new Vector3(1.4f, 1.72f, 1.06f), Steel); m.Box(new Vector3(0, 1.9f, 0), new Vector3(1.5f, 0.13f, 1.16f), Models.Orange);
            for (int k = 0; k < 4; k++) m.Box(new Vector3((k & 1) == 0 ? -0.56f : 0.56f, 0.06f, (k & 2) == 0 ? -0.4f : 0.4f), new Vector3(0.18f, 0.22f, 0.18f), Iron);
            // The fan: a dark hole, curved blades and rings of wire in front.
            m.Place(new Vector3(0, 1.1f, -0.53f), new Vector3(-90, 0, 0));
            Lathe(m, Vector3.zero, 26, new[] { V(0f, 0.012f), V(0.52f, 0.012f), V(0.54f, 0.05f), V(0.6f, 0.05f), V(0.61f, 0f) }, i => i < 2 ? Night : SteelDark, 40f);
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; Vector3 P(float t, float r, float h) => new Vector3(Mathf.Cos(t) * r, h, Mathf.Sin(t) * r); m.Sheet(P(a, 0.1f, 0.03f), P(a + 0.25f, 0.5f, 0.03f), P(a + 0.85f, 0.48f, 0.05f), SteelDark); m.Sheet(P(a, 0.1f, 0.03f), P(a + 0.85f, 0.48f, 0.05f), P(a + 0.9f, 0.12f, 0.04f), SteelDark); }
            for (int i = 1; i <= 4; i++) m.Ring(new Vector3(0, 0.075f, 0), 0.12f * i + 0.04f, 0.01f, 24, 4, Steel);
            m.Cone(new Vector3(0, 0.03f, 0), 0.12f, 0.1f, 0.05f, 12, Pink); m.Place(Vector3.zero);
            for (int i = 0; i < 4; i++) m.Box(new Vector3(0, 0.24f + i * 0.085f, -0.535f), new Vector3(1.1f, 0.04f, 0.05f), SteelDark);
            // Pipes at the side and a small lamp.
            m.Of(Surface.Metal); for (int i = 0; i < 2; i++) m.Tube(i == 0 ? C(0xD08A5A) : C(0x9AA2B4), 8, Vector2.one, new Vector4(0.7f, 1.5f - i * 0.2f, -0.2f + i * 0.16f, 0.045f), new Vector4(0.82f, 1.46f - i * 0.2f, -0.2f + i * 0.16f, 0.045f), new Vector4(0.84f, 0.8f, -0.2f + i * 0.16f, 0.045f), new Vector4(0.84f, 0f, -0.2f + i * 0.16f, 0.045f)); m.Of(null);
            m.Box(new Vector3(0.52f, 1.72f, -0.55f), new Vector3(0.2f, 0.07f, 0.04f), Neon);
            return m;
        }

        static LowPolyMesh WaterTank()
        {
            var m = New;
            for (int k = 0; k < 4; k++)
            {
                float x = (k & 1) == 0 ? -0.48f : 0.48f, z = (k & 2) == 0 ? -0.42f : 0.42f;
                m.Box(new Vector3(x, 0.36f, z), new Vector3(0.12f, 0.95f, 0.12f), Iron);
            }
            for (int k = -1; k <= 1; k += 2) m.Place(new Vector3(0, 0.4f, -0.43f), new Vector3(0, 0, 36f * k)).Box(Vector3.zero, new Vector3(1.05f, 0.06f, 0.06f), SteelDark);
            m.Place(Vector3.zero).Box(new Vector3(0, 0.82f, 0), new Vector3(1.3f, 0.1f, 1.2f), Iron);
            Lathe(m, new Vector3(0, 0.86f, 0), 28, new[] { V(0.7f, 0), V(0.72f, 0.5f), V(0.7f, 1f) }, _ => Models.WoodLight, 16f, (a, _) => (Mathf.RoundToInt(a / Mathf.PI * 14f) & 1) == 0 ? 1f : 0.975f);
            m.Of(Surface.Metal); foreach (float y in new[] { 0.94f, 1.62f }) m.Ring(new Vector3(0, y, 0), 0.715f, 0.022f, 24, 5, C(0x9AA2B4)); m.Of(null); m.Ring(new Vector3(0, 1.28f, 0), 0.735f, 0.035f, 24, 6, Pink);
            Lathe(m, new Vector3(0, 1.84f, 0), 24, new[] { V(0.84f, 0), V(0.82f, 0.04f), V(0.4f, 0.34f), V(0.07f, 0.52f), V(0.06f, 0.6f), V(0f, 0.62f) }, _ => C(0xE05A4A), 30f, (a, y) => 1f + 0.018f * Mathf.Sin(a * 12f));
            // A ladder in front.
            for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(0.3f + 0.13f * k, 1.1f, -0.74f), new Vector3(0.04f, 1.9f, 0.04f), Steel); for (int i = 0; i < 8; i++) m.Box(new Vector3(0.3f, 0.3f + i * 0.23f, -0.74f), new Vector3(0.24f, 0.035f, 0.035f), Steel);
            return m;
        }

        static LowPolyMesh NeonSign()
        {
            var m = New;
            var plate = C(0x4A2A8E); var yellow = C(0xFFE23A, 5);
            m.Box(new Vector3(0, 0.06f, 0), new Vector3(0.95f, 0.14f, 0.7f), Iron); for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(0.36f * k, 0.5f, 0), new Vector3(0.11f, 1f, 0.11f), SteelDark);
            m.Box(new Vector3(0, 1.55f, 0), new Vector3(1.44f, 1.36f, 0.24f), plate); m.Box(new Vector3(0, 1.55f, 0.14f), new Vector3(1.2f, 1.1f, 0.1f), Iron);
            // Glass tubes with round corners.
            m.Of(Surface.Plain);
            Tube(Pink, 0.64f, 0.6f, 0.035f); Tube(Neon, 0.56f, 0.52f, 0.02f);
            m.Tube(yellow, 8, Vector2.one, new Vector4(0, 2f, -0.19f, 0.085f), new Vector4(0, 1.72f, -0.19f, 0.07f), new Vector4(0, 1.45f, -0.19f, 0.045f)); m.Ball(new Vector3(0, 1.24f, -0.19f), Vector3.one * 0.085f, 2, yellow);
            m.Of(null);
            m.Tube(Black, 6, Vector2.one, new Vector4(0.5f, 0.95f, 0.1f, 0.03f), new Vector4(0.58f, 0.5f, 0.16f, 0.03f), new Vector4(0.42f, 0.1f, 0.2f, 0.03f));
            return m;

            void Tube(Color32 c, float w, float h, float r)
            {
                const float e = 0.12f;
                Vector4[] p = { P(-w + e, -h), P(w - e, -h), P(w - e * 0.3f, -h + e * 0.3f), P(w, -h + e), P(w, h - e), P(w - e * 0.3f, h - e * 0.3f), P(w - e, h), P(-w + e, h), P(-w + e * 0.3f, h - e * 0.3f), P(-w, h - e), P(-w, -h + e), P(-w + e * 0.3f, -h + e * 0.3f), P(-w + e, -h) };
                m.Tube(c, 7, Vector2.one, p);
                Vector4 P(float x, float y) => new Vector4(x, 1.55f + y, -0.16f, r);
            }
        }

        static LowPolyMesh Aerials()
        {
            var m = New;
            m.Box(new Vector3(0, 0.3f, 0), new Vector3(1.34f, 0.74f, 1f), SteelDark); m.Box(new Vector3(0, 0.69f, 0), new Vector3(1.42f, 0.08f, 1.08f), Steel);
            for (int i = 0; i < 5; i++) m.Box(new Vector3(-0.42f + i * 0.1f, 0.34f, -0.51f), new Vector3(0.045f, 0.36f, 0.04f), Night); m.Box(new Vector3(0.34f, 0.44f, -0.51f), new Vector3(0.46f, 0.07f, 0.04f), Neon); m.Box(new Vector3(0.34f, 0.28f, -0.51f), new Vector3(0.3f, 0.05f, 0.04f), Pink);
            // A mast with cross bars, and a dish with its arm.
            m.Of(Surface.Metal).Cone(new Vector3(-0.3f, 0.7f, 0), 0.06f, 0.035f, 1.75f, 10, C(0xB4BCCC)); for (int i = 0; i < 4; i++) m.Box(new Vector3(-0.3f, 1.5f + i * 0.24f, 0), new Vector3(0.8f - i * 0.14f, 0.035f, 0.035f), C(0x9AA2B4)); m.Of(null);
            m.Ball(new Vector3(-0.3f, 2.52f, 0), Vector3.one * 0.1f, 2, C(0xFF3040, 0));
            m.Cone(new Vector3(0.32f, 0.7f, 0), 0.07f, 0.05f, 0.5f, 10, Iron);
            m.Place(new Vector3(0.32f, 1.28f, -0.06f), new Vector3(-58, 22, 0)); Lathe(m, Vector3.zero, 26, new[] { V(0f, -0.02f), V(0.3f, 0.05f), V(0.5f, 0.17f), V(0.6f, 0.28f), V(0.58f, 0.29f), V(0.48f, 0.2f), V(0.28f, 0.085f), V(0f, 0.02f) }, i => i < 4 ? Steel : Models.White, 50f); m.Cone(new Vector3(0, 0f, 0), 0.02f, 0.02f, 0.42f, 6, Iron); m.Ball(new Vector3(0, 0.44f, 0), Vector3.one * 0.065f, 2, Pink);
            return m.Place(Vector3.zero);
        }

        static LowPolyMesh Barrels()
        {
            var m = New;
            Barrel(m, new Vector3(-0.4f, 0, 0), 0.42f, 1.06f, Models.Wood, C(0x8A90A0)); Barrel(m, new Vector3(0.43f, 0, 0.04f), 0.42f, 1.06f, Models.WoodDark, C(0x8A90A0)); Barrel(m, new Vector3(0.02f, 1.08f, 0), 0.43f, 1.08f, Models.Red, C(0x8A90A0));
            m.Box(new Vector3(0.02f, 1.64f, -0.43f), new Vector3(0.34f, 0.3f, 0.03f), Models.Yellow); m.Ball(new Vector3(0.02f, 1.63f, -0.445f), new Vector3(0.07f, 0.09f, 0.02f), 1, Black);
            Rubble(m, 0.86f, 4, PlaceModels.ClayDark, PlaceModels.Cream, 73);
            return m;
        }

        // ---- Low ones, to jump over ----

        public static LowPolyMesh Bump(PlaceKind place, int v)
        {
            var m = New;
            switch (place)
            {
                case PlaceKind.Snow:
                    if (v == 0) return Stump(Models.Snow);
                    if (v == 1) return Stones(Models.RockDark, Models.Snow, 101);
                    if (v == 2) { m.Place(new Vector3(0, 0, 0), new Vector3(8, 0, 6)); Crate(m, new Vector3(0, 0.22f, 0), new Vector3(0.94f, 0.52f, 0.8f), 22, Models.WoodLight, Models.Wood); m.Place(Vector3.zero); m.Ball(new Vector3(0, 0.5f, 0), new Vector3(0.4f, 0.08f, 0.34f), 2, Models.Snow, 0.1f); Heap(m, 0.72f, 0.12f, Models.Snow); return m; }
                    return Stones(Models.Rock, Models.Snow, 107);
                case PlaceKind.Dunes:
                    if (v == 0) return Skull();
                    if (v == 1) { Pot(m, new Vector3(-0.06f, 0, 0), 0.56f, PotBlue, PotDark, Models.Yellow, true); Pot(m, new Vector3(0.42f, 0, 0.1f), 0.42f, Berry, BerryDark, Worn, false); m.Place(new Vector3(-0.48f, 0.13f, -0.1f), new Vector3(80, 50, 0)); Pot(m, Vector3.zero, 0.34f, Worn, Marble, Berry, false); m.Place(Vector3.zero); Heap(m, 0.72f, 0.08f, PlaceModels.Sand); return m; }
                    if (v == 2) { m = Stones(Brown, C(0xF2CB80), 111); Heap(m, 0.72f, 0.08f, PlaceModels.Sand); return m; }
                    m.Place(new Vector3(-0.5f, 0.24f, 0), new Vector3(0, 15, -90)); Lathe(m, Vector3.zero, 32, new[] { V(0f, 0), V(0.25f, 0.01f), V(0.28f, 0.04f), V(0.27f, 0.9f), V(0.22f, 0.96f), V(0f, 0.94f) }, _ => Marble, 34f, (a, y) => 1f - 0.07f * Mathf.Abs(Mathf.Sin(a * 8f))); m.Place(Vector3.zero);
                    Heap(m, 0.74f, 0.13f, PlaceModels.Sand, new Vector3(0.1f, 0, 0.12f));
                    return m;
                case PlaceKind.Volcano:
                    if (v == 0) return Cluster(0.68f, 0.72f, 6, C(0xC88A10, 220), C(0xFFF08A, 120), AshDark, Ash, 121);
                    if (v == 1) return Stones(AshDark, Ash, 123);
                    if (v == 2) { Lathe(m, new Vector3(0, -0.05f, 0), 22, new[] { V(0.7f, 0), V(0.56f, 0.2f), V(0.44f, 0.4f), V(0.34f, 0.42f), V(0.28f, 0.34f) }, i => i >= 3 ? Obsidian : AshDark, 34f, (a, y) => 1f + 0.08f * Mathf.Sin(a * 5f + y * 4f)); m.Cone(new Vector3(0, 0.28f, 0), 0.32f, 0.28f, 0.04f, 14, LavaHot); m.Ball(new Vector3(0.06f, 0.34f, 0), new Vector3(0.11f, 0.08f, 0.11f), 2, LavaHot); Rubble(m, 0.62f, 4, Obsidian, null, 125); return m; }
                    m = Stones(Obsidian, Obsidian, 127); m.Ball(new Vector3(0.05f, 0.02f, -0.05f), new Vector3(0.56f, 0.07f, 0.44f), 2, Lava, 0.1f); return m;
                case PlaceKind.Town:
                    if (v == 0) return Duck();
                    if (v == 1) { Lathe(m, new Vector3(0, 0.02f, 0), 28, new[] { V(0.3f, 0.06f), V(0.42f, 0f), V(0.6f, 0.02f), V(0.63f, 0.1f), V(0.63f, 0.24f), V(0.6f, 0.32f), V(0.42f, 0.34f), V(0.3f, 0.28f), V(0.28f, 0.16f) }, _ => C(0x33363F), 40f, (a, y) => y > 0.08f && y < 0.26f ? 1f + 0.014f * Mathf.Sign(Mathf.Sin(a * 14f)) : 1f); m.Ring(new Vector3(0, 0.335f, 0), 0.45f, 0.014f, 20, 4, Models.White); }
                    else if (v == 2)
                    {
                        m.Box(new Vector3(0, 0.04f, 0), new Vector3(0.78f, 0.1f, 0.78f), Models.Orange);
                        Lathe(m, new Vector3(0, 0.08f, 0), 20, new[] { V(0.3f, 0), V(0.235f, 0.2f), V(0.235f, 0.2f), V(0.17f, 0.38f), V(0.17f, 0.38f), V(0.085f, 0.62f), V(0.07f, 0.64f), V(0f, 0.62f) }, i => i == 2 || i == 3 ? Models.White : Models.Orange, 40f);
                    }
                    else { m.Place(Vector3.zero, new Vector3(7, 0, 5)); Crate(m, new Vector3(0, 0.14f, 0), new Vector3(0.96f, 0.52f, 0.82f), 22, Models.WoodLight, Models.Wood); m.Place(Vector3.zero); }
                    m.Ring(new Vector3(0, 0.02f, 0), 0.7f, 0.06f, 12, 4, PlaceModels.Foam);
                    return m;
                case PlaceKind.Jungle:
                    if (v == 0) { m.Place(new Vector3(-0.54f, 0.14f, 0), new Vector3(0, 0, -90)); Barrel(m, Vector3.zero, 0.34f, 1.08f, Models.Wood, C(0x8A90A0)); m.Place(Vector3.zero); }
                    else if (v == 1) m = Stones(PlaceModels.Stone, PlaceModels.Grass, 131);
                    else if (v == 2) { m.Place(Vector3.zero, new Vector3(8, 0, 5)); Crate(m, new Vector3(0, 0.12f, 0), new Vector3(0.98f, 0.52f, 0.85f), 20, Models.WoodLight, Models.Wood); m.Place(Vector3.zero); }
                    else { Log(m, new Vector3(-0.66f, 0.08f, 0.12f), new Vector3(0.66f, 0.1f, -0.12f), 0.24f, Models.WoodDark); m.Tube(Models.WoodDark, 7, Vector2.one, new Vector4(0.1f, 0.24f, 0, 0.08f), new Vector4(0, 0.46f, -0.04f, 0.06f), new Vector4(-0.1f, 0.6f, 0, 0.03f)); m.Ball(new Vector3(-0.3f, 0.29f, 0.06f), new Vector3(0.24f, 0.07f, 0.17f), 2, PlaceModels.Grass, 0.12f); m.Crown(new Vector3(-0.08f, 0.6f, 0), new Vector3(0.14f, 0.1f, 0.12f), 4, 0.22f, PlaceModels.Leaf, PlaceModels.LeafLight, 3); }
                    m.Ring(new Vector3(0, 0.02f, 0), 0.72f, 0.07f, 12, 4, PlaceModels.Foam);
                    return m;
                case PlaceKind.IceCave:
                    if (v == 0) return Cluster(0.72f, 0.74f, 7, C(0x7A28B8, 130), C(0xFFB0FF, 60), CaveRock, Frost, 141);
                    if (v == 1) return Stones(CaveRock, C(0x8A92D0), 143);
                    if (v == 2) { for (int i = 0; i < 4; i++) Crag(m, new Vector3(-0.4f + i * 0.27f, 0.12f, (i % 2) * 0.26f - 0.1f), Vector3.one * (0.34f - i * 0.03f), 145 + i, i % 2 == 0 ? C(0xBDEBFF) : C(0xE9F8FF), Frost, 0.7f, 2); return m; }
                    return Cluster(0.66f, 0.7f, 6, C(0x3E78C8, 170), C(0xE4F8FF, 110), CaveRock, Frost, 149);
                case PlaceKind.Sky:
                    if (v == 0 || v == 3)
                    {
                        var cap = v == 0 ? C(0xE8508C) : C(0x6A4FC8);
                        for (int i = 0; i < 3; i++)
                        {
                            float x = -0.26f + i * 0.34f, s = i == 0 ? 1f : i == 1 ? 0.72f : 0.5f; var at = new Vector3(x, -0.04f, i == 1 ? -0.18f : 0.04f);
                            Lathe(m, at, 14, new[] { V(0.13f * s, 0), V(0.08f * s, 0.12f * s), V(0.08f * s, 0.34f * s) }, _ => Marble, 60f); Lathe(m, at + Vector3.up * (0.28f * s), 20, new[] { V(0.08f * s, 0.05f * s), V(0.38f * s, 0f), V(0.4f * s, 0.06f * s), V(0.28f * s, 0.22f * s), V(0f, 0.3f * s) }, k => k < 2 ? C(0xFFE3EE) : cap, 50f);
                            for (int d = 0; d < 4; d++) { float a = -1.57f + (d - 1.5f) * 0.7f; m.Ball(at + new Vector3(Mathf.Cos(a) * 0.3f, 0.47f, Mathf.Sin(a) * 0.3f) * s, new Vector3(0.05f, 0.035f, 0.05f) * s, 1, Models.White); }
                        }
                        m.Crown(new Vector3(0, 0.06f, 0), new Vector3(0.5f, 0.08f, 0.4f), 6, 0.26f, C(0x4C9A6A), C(0x8CDD9A), 15, 3);
                        return m;
                    }
                    return v == 1 ? Stones(LilacDark, LilacLight, 151) : Stump(null);
                case PlaceKind.City:
                    if (v == 0) { Lathe(m, Vector3.zero, 22, new[] { V(0.36f, 0), V(0.32f, 0.05f), V(0.3f, 0.3f), V(0.48f, 0.32f), V(0.46f, 0.4f), V(0.2f, 0.52f), V(0f, 0.54f) }, _ => Steel, 34f); m.Ring(new Vector3(0, 0.14f, 0), 0.33f, 0.03f, 18, 5, Neon); for (int i = 0; i < 8; i++) { float a = i * 0.785f; m.Box(new Vector3(Mathf.Cos(a) * 0.3f, 0.26f, Mathf.Sin(a) * 0.3f), new Vector3(0.05f, 0.1f, 0.05f), Night); } return m; }
                    if (v == 1) { m.Box(new Vector3(0, 0.18f, 0), new Vector3(1.02f, 0.42f, 0.7f), Steel); m.Box(new Vector3(0, 0.41f, 0), new Vector3(1.08f, 0.06f, 0.76f), SteelDark); m.Box(new Vector3(0, 0.28f, -0.36f), new Vector3(0.8f, 0.07f, 0.04f), Pink); for (int i = 0; i < 7; i++) m.Box(new Vector3(-0.36f + i * 0.12f, 0.13f, -0.36f), new Vector3(0.06f, 0.13f, 0.03f), Night); return m; }
                    if (v == 2)
                    {
                        // Two pipes with joints and a wheel.
                        for (int i = 0; i < 2; i++) { float z = -0.16f + i * 0.34f, r = 0.17f; m.Of(Surface.Metal).Tube(i == 0 ? C(0xE88A3A) : C(0x9AA2B4), 14, Vector2.one, new Vector4(-0.68f, r, z, r), new Vector4(0.68f, r, z, r)).Of(null); for (int k = -1; k <= 1; k++) { m.Place(new Vector3(0.46f * k - 0.05f, r, z), new Vector3(0, 0, -90)).Cone(Vector3.zero, 0.215f, 0.215f, 0.1f, 14, Iron); } }
                        m.Place(Vector3.zero).Cone(new Vector3(0.22f, 0.3f, -0.16f), 0.03f, 0.03f, 0.17f, 7, Iron); m.Ring(new Vector3(0.22f, 0.47f, -0.16f), 0.13f, 0.025f, 14, 5, Models.Red);
                        return m;
                    }
                    m.Of(Surface.Cloth).Ball(new Vector3(-0.22f, 0.16f, 0), new Vector3(0.38f, 0.34f, 0.36f), 3, C(0x3B3F4C), 0.09f).Of(null).Cone(new Vector3(-0.22f, 0.46f, 0), 0.05f, 0.12f, 0.12f, 9, C(0x3B3F4C)); Crate(m, new Vector3(0.36f, 0.2f, 0.02f), new Vector3(0.5f, 0.42f, 0.48f), 14, Models.WoodLight, Models.Wood);
                    return m;
                default:
                    if (v == 0)
                    {
                        // Tumbleweed: a ball of thin twigs.
                        var rng = new System.Random(5); Color32 a = C(0xA87B42), b = C(0xC79A5B);
                        for (int i = 0; i < 26; i++)
                        {
                            var q = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0); float r = 0.3f + 0.13f * (float)rng.NextDouble(); var p = new Vector4[7];
                            for (int k = 0; k < 7; k++) { float t = k / 6f * 4.4f; var d = q * new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t * 1.7f) * 0.1f, Mathf.Sin(t) * r); p[k] = new Vector4(d.x, d.y + 0.38f, d.z, 0.014f); }
                            m.Tube(i % 2 == 0 ? a : b, 4, Vector2.one, p);
                        }
                        return m;
                    }
                    return v == 1 ? Stones(PlaceModels.ClayDark, PlaceModels.Cream, 161) : v == 2 ? Stump(null) : Stones(PlaceModels.Clay, PlaceModels.ClayLight, 165);
            }
        }

        static LowPolyMesh Skull()
        {
            var m = New;
            m.Ball(new Vector3(0, 0.24f, 0), new Vector3(0.28f, 0.22f, 0.3f), 3, Marble);
            m.Tube(Marble, 12, new Vector2(1f, 0.75f), new Vector4(0, 0.22f, -0.12f, 0.2f), new Vector4(0, 0.16f, -0.36f, 0.135f), new Vector4(0, 0.1f, -0.56f, 0.12f), new Vector4(0, 0.08f, -0.64f, 0.08f));
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.15f * k, 0.25f, -0.24f), new Vector3(0.07f, 0.075f, 0.06f), 2, C(0x2A1A14)); m.Ball(new Vector3(0.045f * k, 0.15f, -0.62f), new Vector3(0.025f, 0.03f, 0.03f), 1, C(0x2A1A14));
                m.Tube(C(0xD8C7A0), 10, Vector2.one, new Vector4(0.2f * k, 0.32f, 0.02f, 0.085f), new Vector4(0.42f * k, 0.38f, 0.04f, 0.075f), new Vector4(0.6f * k, 0.5f, -0.02f, 0.05f), new Vector4(0.66f * k, 0.68f, -0.1f, 0.012f));
            }
            Heap(m, 0.62f, 0.1f, PlaceModels.Sand, new Vector3(0, 0, 0.12f));
            return m;
        }

        static LowPolyMesh Duck()
        {
            var m = New;
            m.Ball(new Vector3(0, 0.14f, 0.08f), new Vector3(0.42f, 0.27f, 0.5f), 3, Models.Yellow); m.Tube(Models.Yellow, 12, new Vector2(1f, 0.6f), new Vector4(0, 0.22f, 0.44f, 0.16f), new Vector4(0, 0.38f, 0.62f, 0.05f));
            m.Ball(new Vector3(0, 0.5f, -0.22f), Vector3.one * 0.24f, 3, Models.Yellow); m.Ball(new Vector3(0, 0.45f, -0.47f), new Vector3(0.12f, 0.035f, 0.12f), 2, Models.Orange); m.Ball(new Vector3(0, 0.41f, -0.45f), new Vector3(0.09f, 0.025f, 0.09f), 2, C(0xD86A10));
            for (int k = -1; k <= 1; k += 2) { m.Ball(new Vector3(0.11f * k, 0.57f, -0.405f), Vector3.one * 0.045f, 2, Models.White); m.Ball(new Vector3(0.115f * k, 0.575f, -0.44f), Vector3.one * 0.025f, 1, Black); m.Ball(new Vector3(0.38f * k, 0.2f, 0.12f), new Vector3(0.08f, 0.14f, 0.27f), 2, C(0xF5B414)); }
            m.Ring(new Vector3(0, 0.02f, 0), 0.68f, 0.06f, 12, 4, PlaceModels.Foam);
            return m;
        }
    }
}
