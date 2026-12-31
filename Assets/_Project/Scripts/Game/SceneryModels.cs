using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Trees, homes and rock towers that give every world its own face.</summary>
    public static class SceneryModels
    {
        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
        static LowPolyMesh New => new LowPolyMesh();
        static Vector4 P(float x, float y, float z, float w) => new Vector4(x, y, z, w);

        // ---- Snow ----

        /// <summary>A dome of real snow blocks with a tunnel and warm light inside. The door looks along -z.</summary>
        public static LowPolyMesh Igloo(float r = 2.3f, bool flag = true)
        {
            var m = New;
            m.Of(Surface.Snow).Ball(new Vector3(0, -0.15f, 0), Vector3.one * (r * 0.965f), 2, C(0x5E8CC0)).Of(Surface.Snow);
            const int rows = 6;
            for (int k = 0; k < rows; k++)
            {
                float a0 = k / (float)rows * 1.42f, a1 = (k + 1) / (float)rows * 1.42f - 0.045f;
                int n = Mathf.Max(5, 15 - k * 2);
                for (int i = 0; i < n; i++)
                {
                    float gap = 0.05f / Mathf.Max(0.3f, Mathf.Cos(a0)), b0 = (i + (k & 1) * 0.5f) / n * Mathf.PI * 2f + gap, b1 = (i + 1 + (k & 1) * 0.5f) / n * Mathf.PI * 2f - gap;
                    // No blocks where the tunnel is.
                    float mid = Mathf.DeltaAngle((b0 + b1) * 0.5f * Mathf.Rad2Deg, -90f);
                    if (k < 2 && Mathf.Abs(mid) < 20f) continue;
                    float o = r * (1.015f + 0.018f * ((i * 7 + k * 5) % 4));
                    Vector3 Q(float up, float round, float far) => new Vector3(Mathf.Cos(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(round) * Mathf.Cos(up)) * far + Vector3.down * 0.15f;
                    var c = ((i * 5 + k * 3) % 4) switch { 0 => C(0xF2F8FF), 1 => C(0xC9DFF6), 2 => C(0xDCEBFB), _ => C(0xB4D0EE) };
                    float b2 = (b0 + b1) * 0.5f;
                    m.Quad(Q(a0, b2, o), Q(a0, b0, o), Q(a1, b0, o), Q(a1, b2, o), c); m.Quad(Q(a0, b1, o), Q(a0, b2, o), Q(a1, b2, o), Q(a1, b1, o), c);
                    m.Quad(Q(a1, b1, o), Q(a1, b0, o), Q(a1, b0, r * 0.95f), Q(a1, b1, r * 0.95f), c);
                    m.Quad(Q(a0, b0, o), Q(a0, b0, r * 0.95f), Q(a1, b0, r * 0.95f), Q(a1, b0, o), C(0xC4D8EE)); m.Quad(Q(a0, b1, r * 0.95f), Q(a0, b1, o), Q(a1, b1, o), Q(a1, b1, r * 0.95f), C(0xC4D8EE));
                }
            }
            // The tunnel: an arch of blocks, dark inside with a warm glow at the end.
            float w = r * 0.36f, z0 = -r * 0.8f, z1 = -r * 1.42f;
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI, b = (i + 0.94f) / 7f * Mathf.PI;
                Vector3 In(float t, float z) => new Vector3(Mathf.Cos(t) * w, Mathf.Sin(t) * w * 1.25f, z); Vector3 Out(float t, float z) => new Vector3(Mathf.Cos(t) * w * 1.34f, Mathf.Sin(t) * w * 1.62f, z);
                var c = i % 2 == 0 ? C(0xE8F2FF) : C(0xB4D0EE);
                m.Quad(Out(a, z0), Out(b, z0), Out(b, z1), Out(a, z1), c); m.Quad(In(a, z1), Out(a, z1), Out(b, z1), In(b, z1), C(0xD3E3F6)); m.Quad(In(a, z0), In(a, z1), In(b, z1), In(b, z0), C(0x8FB0D4));
                m.Of(Surface.Plain).Tri(new Vector3(0, 0, z0 - 0.02f), In(a, z0 - 0.02f), In((i + 1) / 7f * Mathf.PI, z0 - 0.02f), C(0xFFC25A, 15)); m.Of(Surface.Snow);
            }
            m.Ball(new Vector3(0, -0.2f, 0), new Vector3(r * 1.3f, 0.42f, r * 1.3f), 2, Models.Snow, 0.05f);
            m.Of(null);
            if (flag) { m.Place(new Vector3(0, r * 0.8f, 0)).Cone(Vector3.zero, 0.05f, 0.04f, 1.5f, 5, Models.Wood); m.Sheet(new Vector3(0, 1.5f, 0), new Vector3(0.85f, 1.25f, 0.1f), new Vector3(0, 0.95f, 0), Models.Red); m.Place(Vector3.zero); }
            return m;
        }

        /// <summary>Two igloos, a rack with fish and a pile of ice blocks.</summary>
        public static LowPolyMesh IglooVillage()
        {
            var m = New;
            m.Append(Igloo(2.4f), Matrix4x4.identity);
            m.Append(Igloo(1.55f, false), Matrix4x4.TRS(new Vector3(3.9f, 0, -0.6f), Quaternion.Euler(0, -24, 0), Vector3.one));
            for (int k = -1; k <= 1; k += 2) { m.Place(new Vector3(-3.4f + 0.9f * k, 0, -1.4f), new Vector3(0, 0, -6f * k)).Cone(Vector3.down * 0.2f, 0.06f, 0.05f, 1.9f, 5, Models.Wood); }
            m.Place(Vector3.zero).Box(new Vector3(-3.4f, 1.58f, -1.4f), new Vector3(2.2f, 0.07f, 0.07f), Models.WoodDark);
            for (int i = 0; i < 4; i++) { var at = new Vector3(-4.1f + i * 0.46f, 1.2f, -1.4f); var c = i % 2 == 0 ? C(0xF08A5C) : C(0x8FB4D8); m.Of(Surface.Plain).Ball(at, new Vector3(0.07f, 0.24f, 0.12f), 1, c); m.Sheet(at + Vector3.down * 0.2f, at + new Vector3(0, -0.42f, -0.12f), at + new Vector3(0, -0.42f, 0.12f), c); }
            m.Of(Surface.Ice);
            for (int i = 0; i < 4; i++) m.Place(new Vector3(-2.7f + (i % 2) * 0.62f + (i == 3 ? -0.3f : 0f), i == 3 ? 0.72f : 0.24f, -2.9f + (i / 2) * 0.6f * (i == 3 ? 0.5f : 1f)), new Vector3(0, i * 9f, 0)).Box(Vector3.zero, new Vector3(0.58f, 0.46f, 0.5f), C(0xC9F0FF));
            return m.Place(Vector3.zero).Of(null);
        }

        /// <summary>A bare birch white with frost.</summary>
        public static LowPolyMesh FrostTree()
        {
            var m = New; var bark = C(0xE6E2DC);
            m.Of(Surface.Wood); PlaceModels.Trunk(m, 2.7f, 0.13f, bark, 5);
            m.Of(Surface.Plain); for (int i = 0; i < 6; i++) m.Box(new Vector3(0, 0.4f + i * 0.33f, -0.115f + i * 0.007f), new Vector3(0.13f, 0.035f, 0.03f), C(0x3E3A3C)); m.Of(null);
            var frost = C(0x9FBEDD); var pale = C(0xF4FAFF);
            for (int i = 0; i < 5; i++) { float a = i * 2.2f; m.Crown(new Vector3(Mathf.Cos(a) * 0.55f, 2.15f + i * 0.2f, Mathf.Sin(a) * 0.55f), new Vector3(0.62f, 0.5f, 0.62f), 9, 0.36f, frost, pale, 40 + i); }
            return m;
        }

        // ---- Desert ----

        /// <summary>A flat-topped tree, as they grow in dry grassland.</summary>
        public static LowPolyMesh Acacia()
        {
            var m = New; var c = C(0x7A5236);
            m.Of(Surface.Wood).Tube(c, 7, Vector2.one, P(0, -0.2f, 0, 0.2f), P(0.08f, 0.9f, 0, 0.13f), P(-0.05f, 1.7f, 0.05f, 0.1f));
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; m.Tube(c, 5, Vector2.one, P(0, 1.55f, 0, 0.08f), P(Mathf.Cos(a) * 0.6f, 2.1f, Mathf.Sin(a) * 0.6f, 0.05f), P(Mathf.Cos(a) * 1.15f, 2.5f, Mathf.Sin(a) * 1.15f, 0.025f)); }
            m.Of(null);
            for (int i = 0; i < 6; i++) { float a = i * 1.257f, r = i == 5 ? 0f : 1.05f; m.Crown(new Vector3(Mathf.Cos(a) * r, 2.65f + (i % 2) * 0.16f, Mathf.Sin(a) * r), new Vector3(0.95f, 0.26f, 0.95f), 13, 0.42f, C(0x5E7434), C(0xB4BC5C), 60 + i); }
            return m;
        }

        /// <summary>A pond with palms and reeds. It lies as steep as the slope.</summary>
        public static LowPolyMesh Oasis()
        {
            var m = New; const int n = 20; const float r = 2.3f;
            Vector3 Rim(int i, float far, float y) { float a = i / (float)n * Mathf.PI * 2f, k = far * (1f + 0.12f * Mathf.Sin(a * 3f + 1f)); return new Vector3(Mathf.Cos(a) * k, y, Mathf.Sin(a) * k * 1.25f); }
            for (int i = 0; i < n; i++)
            {
                m.Of(Surface.Water).Tri(new Vector3(0, 0.12f, 0), Rim(i + 1, r, 0.12f), Rim(i, r, 0.12f), C(0x2FA9B8)); m.Of(Surface.Earth);
                m.Quad(Rim(i, r, 0.1f), Rim(i + 1, r, 0.1f), Rim(i + 1, r + 0.4f, 0.3f), Rim(i, r + 0.4f, 0.3f), C(0xC9A05C), C(0xF0D2A0)); m.Quad(Rim(i, r + 0.4f, 0.3f), Rim(i + 1, r + 0.4f, 0.3f), Rim(i + 1, r + 1.7f, -0.9f), Rim(i, r + 1.7f, -0.9f), C(0xF0D2A0), C(0xE8C488));
            }
            m.Smooth(0, 70f).Of(null);
            var reed = PlaceModels.Tuft(C(0x3E7A3A), C(0xA6C860));
            for (int i = 0; i < 11; i++) { var at = Rim(i * 7 % n, r + 0.1f, 0.14f); m.Append(reed, Matrix4x4.TRS(at, Quaternion.Euler(0, i * 50f, 0), new Vector3(0.9f, 1.5f, 0.9f))); }
            for (int i = 0; i < 3; i++) m.Append(WorldModels.Palm(i * 5f - 7f), Matrix4x4.TRS(Rim(i * 5 + 1, r + 0.55f, 0.15f), Quaternion.Euler(-13f, 0, 0) * Quaternion.Euler(0, i * 120f, 0), Vector3.one * (0.9f + i * 0.2f)));
            return m;
        }

        // ---- Volcano ----

        /// <summary>Burnt black, with leaves that still glow.</summary>
        public static LowPolyMesh EmberTree(int v)
        {
            var m = New; var c = C(0x33262E);
            PlaceModels.Trunk(m, 2.3f, 0.19f, c, 4);
            m.Of(Surface.Lava); for (int i = 0; i < 3; i++) m.Tube(WorldModels.Lava, 4, Vector2.one, P(0.15f - i * 0.12f, 0.1f + i * 0.4f, -0.17f + i * 0.02f, 0.03f), P(0.1f - i * 0.06f, 0.5f + i * 0.4f, -0.155f + i * 0.02f, 0.045f), P(0.12f - i * 0.1f, 0.85f + i * 0.4f, -0.13f + i * 0.02f, 0.02f)); m.Of(null);
            Color32 dark = v == 0 ? C(0xB83A12) : C(0x8E2430), light = v == 0 ? C(0xFFB23C) : C(0xFF7A3C);
            for (int i = 0; i < 5; i++) { float a = i * 1.4f + v; m.Crown(new Vector3(Mathf.Cos(a) * 0.68f, 2.05f + i * 0.22f, Mathf.Sin(a) * 0.68f), new Vector3(0.7f, 0.46f, 0.7f), 10, 0.36f, dark, light, 80 + i + v * 9); }
            return m;
        }

        /// <summary>A tall crater with rivers of lava down to its foot and a fountain on top.</summary>
        public static LowPolyMesh Crater()
        {
            var m = New; const int n = 18, rows = 6;
            Vector3 At(int k, int i) { float a = i / (float)n * Mathf.PI * 2f, t = k / (float)rows, bump = Mathf.PerlinNoise(Mathf.Cos(a) * 2f + 7f, Mathf.Sin(a) * 2f + t * 2f + 7f); float r = Mathf.Lerp(4.4f, 1.05f, Mathf.Pow(t, 0.7f)) * (0.85f + 0.3f * bump); return new Vector3(Mathf.Cos(a) * r, -1f + t * 6.4f + (k == rows ? (bump - 0.5f) * 0.8f : 0f), Mathf.Sin(a) * r); }
            for (int k = 0; k < rows; k++)
                for (int i = 0; i < n; i++)
                {
                    bool river = i % 5 == 2 || (i % 5 == 3 && k < 3);
                    m.Of(river ? Surface.Lava : Surface.Rock).Quad(At(k, i), At(k + 1, i), At(k + 1, i + 1), At(k, i + 1), C(0x4A3A44), C(0x66525C));
                }
            m.Smooth(0, 60f);
            m.Of(Surface.Lava); for (int i = 0; i < n; i++) m.Tri(At(rows, i), new Vector3(0, 5f, 0), At(rows, i + 1), WorldModels.LavaHot);
            m.Of(Surface.Plain);
            for (int i = 0; i < 9; i++) { float a = i * 2.4f, h = 5.5f + (i * 37 % 9) * 0.32f, r = 0.15f + (h - 5.5f) * 0.32f; m.Ball(new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), new Vector3(0.17f, 0.26f, 0.17f) * (1.5f - (h - 5.5f) * 0.3f), 1, i % 2 == 0 ? WorldModels.Lava : WorldModels.LavaHot); }
            return m.Of(null);
        }

        /// <summary>Black glass that grew out of the ground, with fire inside.</summary>
        public static LowPolyMesh Obsidian(int v)
        {
            var m = New; m.Round = false;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.15f + v, r = i == 0 ? 0f : 0.55f + (i % 2) * 0.2f, h = i == 0 ? 3.3f + v : 1.1f + (i * 31 % 5) * 0.35f;
                m.Place(new Vector3(Mathf.Cos(a) * r, -0.3f, Mathf.Sin(a) * r), new Vector3(Mathf.Sin(a) * r * 26f, i * 30f, -Mathf.Cos(a) * r * 26f));
                m.Of(Surface.Metal).Cone(Vector3.zero, 0.34f, 0.4f, h * 0.62f, 5, C(0x3A2B4A)).Cone(new Vector3(0, h * 0.62f, 0), 0.4f, 0f, h * 0.38f, 5, i % 3 == 0 ? C(0xFF7A1E, 60) : C(0x5A4470));
            }
            return m.Place(Vector3.zero).Of(null);
        }

        // ---- Town ----

        /// <summary>A street tree in autumn, in an iron ring.</summary>
        public static LowPolyMesh StreetTree(int v)
        {
            var m = New;
            m.Of(Surface.Brick).Cone(new Vector3(0, -0.1f, 0), 0.72f, 0.66f, 0.34f, 10, C(0x8D8B8A), C(0x4A3A30)).Of(null);
            PlaceModels.Trunk(m, 1.9f, 0.13f, C(0x5B4436), 4);
            Color32[] dark = { C(0xB8541E), C(0xC98A1E), C(0x9C3626) }, light = { C(0xF2A03C), C(0xF7D25A), C(0xE8703C) };
            m.Crown(new Vector3(0, 2.35f, 0), new Vector3(1f, 0.85f, 1f), 26, 0.46f, dark[v], light[v], 90 + v); m.Crown(new Vector3(0.3f, 3f, 0.1f), new Vector3(0.62f, 0.55f, 0.62f), 13, 0.4f, dark[v], light[v], 95 + v);
            // Fallen leaves on the ground.
            for (int i = 0; i < 5; i++) { float a = i * 1.3f; m.Crown(new Vector3(Mathf.Cos(a) * 0.9f, 0.05f, Mathf.Sin(a) * 0.9f), new Vector3(0.3f, 0.02f, 0.3f), 2, 0.2f, dark[v], light[v], 99 + i); }
            return m;
        }

        // ---- Jungle ----

        /// <summary>Big banana leaves around a short stem, with a red flower.</summary>
        public static LowPolyMesh Banana()
        {
            var m = New;
            m.Of(Surface.Earth).Cone(new Vector3(0, -0.1f, 0), 0.17f, 0.11f, 1.1f, 7, C(0x7A9A4A)).Of(null);
            for (int i = 0; i < 9; i++)
            {
                var r = Quaternion.Euler(0, i * 137.5f, 0); float up = i < 5 ? 1.15f : 0.6f, l = i < 5 ? 1.1f : 1.45f;
                Vector3 a = new Vector3(0, 0.95f, 0), b = a + r * new Vector3(0, up, l * 0.5f), c = a + r * new Vector3(0, up * 0.9f, l), d = a + r * new Vector3(0, up * 0.35f, l * 1.4f);
                Color32 dark = C(0x2F7A34), light = C(0xA6D65A); var under = new Vector3(0, -0.4f, 0);
                m.Branch(a, b, 0.3f, 0.3f, 2, dark, dark, under, 0f, 0.35f); m.Branch(b, c, 0.42f, 0.35f, 2, dark, light, under, 0.35f, 0.7f); m.Branch(c, d, 0.4f, 0.5f, 2, light, light, under, 0.7f, 1f);
            }
            m.Of(Surface.Plain).Place(new Vector3(0.1f, 1.5f, -0.3f), new Vector3(-50, 0, 0)).Cone(Vector3.zero, 0.03f, 0.13f, 0.34f, 6, C(0xE8413C)).Ball(new Vector3(0, 0.38f, 0), new Vector3(0.1f, 0.18f, 0.1f), 1, C(0xFFB02E));
            return m.Place(Vector3.zero).Of(null);
        }

        /// <summary>A bush full of flowers.</summary>
        public static LowPolyMesh FlowerBush(Color32 dark, Color32 light, Color32 flower)
        {
            var m = New;
            m.Crown(new Vector3(0, 0.35f, 0), new Vector3(0.7f, 0.48f, 0.7f), 15, 0.4f, dark, light, 31);
            m.Of(Surface.Plain); for (int i = 0; i < 9; i++) { float a = i * 2.4f, y = 0.25f + (i % 4) * 0.17f, r = 0.72f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - Mathf.Pow((y - 0.35f) / 0.6f, 2f))); m.Ball(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), Vector3.one * 0.085f, 0, i % 3 == 0 ? Models.White : flower); }
            return m.Of(null);
        }

        // ---- Ice cave ----

        /// <summary>Mushrooms that light up the dark.</summary>
        public static LowPolyMesh GlowMushrooms(int v)
        {
            Color32 cap = v == 0 ? C(0x4AF0D0, 25) : C(0xC98CFF, 25), under = v == 0 ? C(0xD0FFF4, 5) : C(0xF4E0FF, 5);
            var m = New.Of(Surface.Plain);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 2.2f, r = i == 0 ? 0f : 0.62f, h = i == 0 ? 1.7f : 0.6f + (i % 3) * 0.32f, w = i == 0 ? 0.72f : 0.3f + (i % 3) * 0.08f; var at = new Vector3(Mathf.Cos(a) * r, -0.1f, Mathf.Sin(a) * r);
                m.Tube(C(0xCFE4FF, 150), 4, Vector2.one, P(at.x, at.y, at.z, w * 0.24f), P(at.x + 0.05f, at.y + h * 0.5f, at.z, w * 0.17f), P(at.x, at.y + h, at.z, w * 0.2f));
                m.Ball(at + Vector3.up * (h + w * 0.1f), new Vector3(w, w * 0.62f, w), 1, cap); m.Cone(at + Vector3.up * (h - w * 0.08f), w * 0.55f, w * 0.96f, w * 0.14f, 10, under);
                for (int k = 0; k < 4; k++) { float b = k * 1.7f + i; m.Ball(at + new Vector3(Mathf.Cos(b) * w * 0.62f, h + w * 0.52f, Mathf.Sin(b) * w * 0.62f), Vector3.one * (w * 0.13f), 0, under); }
            }
            return m.Of(null);
        }

        // ---- City ----

        /// <summary>A palm made of light in a planter: for the edges of the roofs.</summary>
        public static LowPolyMesh NeonPalm(int v)
        {
            var m = New; Color32 leaf = v == 0 ? C(0x38F0FF, 10) : C(0xFF4FC8, 10), stem = v == 0 ? C(0xFF4FC8, 10) : C(0xFFC23A, 10);
            m.Of(Surface.Earth).Box(new Vector3(0, 0.16f, 0), new Vector3(0.7f, 0.5f, 0.7f), C(0x2C2A4C), 1.15f).Of(Surface.Plain); m.Box(new Vector3(0, 0.42f, 0), new Vector3(0.84f, 0.05f, 0.84f), stem);
            m.Tube(stem, 5, Vector2.one, P(0, 0.3f, 0, 0.05f), P(0.12f, 1.2f, 0, 0.045f), P(0.05f, 2.1f, 0, 0.04f));
            for (int i = 0; i < 7; i++) { var r = Quaternion.Euler(0, i * 51.4f, 0); Vector3 top = new Vector3(0.05f, 2.1f, 0), b = top + r * new Vector3(0, 0.35f, 0.5f), c = top + r * new Vector3(0, -0.12f, 1.05f), wide = r * new Vector3(0.075f, 0, 0), tall = Vector3.up * 0.07f; m.Sheet(top - wide * 0.5f, b - wide, b + wide, leaf); m.Sheet(b - wide, c, b + wide, leaf); m.Sheet(top, b + tall, b - tall, leaf); m.Sheet(b + tall, c, b - tall, leaf); }
            return m.Of(null);
        }

        // ---- Rock towers and pillars that stand in the way of a glider. Never wider than radius where the rider can be. ----

        public static LowPolyMesh Pillar(PlaceKind place, float foot, float top, float radius, int seed) =>
            place == PlaceKind.City ? Pylon(foot, top, radius, seed) : place == PlaceKind.Sky ? Column(foot, top, radius) : Hoodoo(foot, top, radius, seed);

        /// <summary>A tower of pale sandstone, worn by the wind, with a dark stone on its head.</summary>
        static LowPolyMesh Hoodoo(float foot, float top, float radius, int seed)
        {
            const int sides = 14; var m = New; m.Skin = Surface.Earth;
            Color32[] bands = { C(0xF0DDBC), C(0xE2BE92), C(0xF6EBD4), C(0xC98A5E) };
            Vector3[] last = null; Color32 before = bands[0]; float y = foot; int k = seed;
            while (true)
            {
                float down = Mathf.Max(0f, -y - 3f) * 0.05f, neck = top - y < 1.1f ? 1f : Mathf.Lerp(0.74f, 1f, Mathf.Clamp01((top - y - 1.5f) / 5f)), wide = radius * (1f + down) * neck * (0.93f + 0.07f * Mathf.Sin(y * 0.9f + seed));
                var ring = new Vector3[sides];
                for (int i = 0; i < sides; i++) { float a = i / (float)sides * Mathf.PI * 2f, r = Mathf.Min(radius * (1f + down), wide * (0.9f + 0.16f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.7f + seed * 3f + 9f, Mathf.Sin(a) * 1.7f + y * 0.3f + 50f))); ring[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
                var c = top - y < 1.15f ? C(0x6B4636) : bands[k % 4];
                if (last != null) for (int i = 0; i < sides; i++) { int j = (i + 1) % sides; m.Quad(last[i], ring[i], ring[j], last[j], before, c); }
                last = ring; before = c; k++;
                if (y >= top - 0.01f) break;
                y = Mathf.Min(top, y + (y < -12f ? 3f : 0.85f)); if (top - y < 0.4f) y = top;
            }
            for (int i = 0; i < sides; i++) m.Tri(last[i], new Vector3(0, top + 0.3f, 0), last[(i + 1) % sides], C(0x8A6048));
            return m.Smooth(0, 52f).Of(null);
        }

        /// <summary>A pillar of light marble with golden rings.</summary>
        static LowPolyMesh Column(float foot, float top, float radius)
        {
            const int sides = 16; var m = New; m.Skin = Surface.Plain; float body = radius * 0.86f;
            for (int i = 0; i < sides; i++)
            {
                // Grooves: every second edge lies deeper.
                float a = i / (float)sides * Mathf.PI * 2f, b = (i + 1) / (float)sides * Mathf.PI * 2f, ra = i % 2 == 0 ? body : body * 0.87f, rb = i % 2 == 0 ? body * 0.87f : body;
                Vector3 p = new Vector3(Mathf.Cos(a) * ra, foot, Mathf.Sin(a) * ra), q = new Vector3(Mathf.Cos(b) * rb, foot, Mathf.Sin(b) * rb), up = Vector3.up * (top - foot - 0.7f);
                m.Quad(p, p + up, q + up, q, i % 2 == 0 ? C(0xA795DE) : C(0xCFC2F4));
            }
            for (float y = top - 0.75f; y > foot; y -= 4.6f) { m.Of(Surface.Metal).Cone(new Vector3(0, y - 0.35f, 0), radius * 0.94f, radius, 0.16f, 12, Models.Gold); m.Cone(new Vector3(0, y - 0.19f, 0), radius, radius * 0.94f, 0.16f, 12, Models.Gold); }
            m.Of(Surface.Plain).Cone(new Vector3(0, top - 0.7f, 0), radius * 0.86f, radius, 0.4f, 12, C(0xE6DEFC)).Cone(new Vector3(0, top - 0.3f, 0), radius, radius, 0.25f, 12, C(0xF6F2FF));
            return m.Of(null);
        }

        /// <summary>A thin black skyscraper with edges and rings of light.</summary>
        static LowPolyMesh Pylon(float foot, float top, float radius, int seed)
        {
            var m = New; float w = radius * 1.36f, h = top - foot, mid = (top + foot) * 0.5f; bool pink = seed % 2 == 0;
            Color32 a = pink ? WorldModels.Pink : WorldModels.Neon, b = pink ? WorldModels.Neon : C(0xFFE23A, 10);
            m.Of(Surface.Facade).Box(new Vector3(0, mid, 0), new Vector3(w, h, w), C(0x2E2C58)).Of(Surface.Plain);
            for (int k = 0; k < 4; k++) m.Box(new Vector3((k & 1) == 0 ? -w * 0.5f : w * 0.5f, mid, (k & 2) == 0 ? -w * 0.5f : w * 0.5f), new Vector3(0.11f, h, 0.11f), a);
            for (float y = top - 0.12f; y > -14f; y -= 2.6f) for (int k = -1; k <= 1; k += 2) { m.Box(new Vector3(0, y, w * 0.5f * k), new Vector3(w + 0.1f, 0.13f, 0.09f), b); m.Box(new Vector3(w * 0.5f * k, y, 0), new Vector3(0.09f, 0.13f, w + 0.1f), b); }
            m.Cone(new Vector3(0, top, 0), 0.06f, 0.03f, 1.6f, 5, C(0x8A90B8)).Ball(new Vector3(0, top + 1.65f, 0), Vector3.one * 0.13f, 1, C(0xFF3040, 0));
            return m.Of(null);
        }
    }
}
