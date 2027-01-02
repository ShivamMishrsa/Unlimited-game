using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>
    /// The big sights at the end of the slopes. One unit is four metres; the slope is in front (-z), the ground is at 0 and everything
    /// goes on far below it. The part that can be seen is about 50 wide and 32 high.
    /// </summary>
    public static class LandmarkModels
    {
        static Color32 C(int hex, int a = 255) => Models.C(hex, (byte)a);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static (LowPolyMesh, HaloMesh) Of(PlaceKind place)
        {
            LowPolyMesh.FineByDefault = false;
            try
            {
                var m = new LowPolyMesh();
                var l = new HaloMesh();
                switch (place)
                {
                    case PlaceKind.Snow: Peak(m, l); break;
                    case PlaceKind.Dunes: Pyramids(m, l); break;
                    case PlaceKind.Volcano: Eruption(m, l); break;
                    case PlaceKind.Town: Clock(m, l); break;
                    case PlaceKind.Jungle: Falls(m, l); break;
                    case PlaceKind.Canyon: Arch(m, l); break;
                    case PlaceKind.Sky: Castle(m, l); break;
                    case PlaceKind.City: Skyline(m, l); break;
                }
                m.Weld();
                return (m, l);
            }
            finally { LowPolyMesh.FineByDefault = true; }
        }

        /// <summary>A hill that reaches far down, so nothing ever floats.</summary>
        static void Hill(LowPolyMesh m, float x, float z, float wide, float high, Color32 color, Surface skin) => m.Of(skin).Ball(V(x, high - wide * 0.55f, z), V(wide, wide * 0.55f, wide * 0.6f), 3, color, 0.05f);

        // The highest mountain of all, with the first sun on its top.
        static void Peak(LowPolyMesh m, HaloMesh l)
        {
            m.Append(Models.Mountain(2), Matrix4x4.TRS(V(0, -12f, 6f), Quaternion.Euler(0, 200f, 0), V(31f, 41f, 26f)));
            m.Append(Models.Mountain(4), Matrix4x4.TRS(V(-25f, -14f, 12f), Quaternion.Euler(0, 80f, 0), V(24f, 25f, 20f)));
            m.Append(Models.Mountain(1), Matrix4x4.TRS(V(26f, -14f, 10f), Quaternion.Euler(0, 10f, 0), V(24f, 28f, 20f)));
            for (int i = 0; i < m.Verts.Count; i++)
            {
                float warm = Mathf.InverseLerp(7f, 25f, m.Verts[i].y + m.Verts[i].x * 0.16f);
                Color c = m.Colors[i], sun = new Color(1f, 0.74f, 0.5f);
                m.Colors[i] = Color.Lerp(c, new Color(c.r * sun.r * 1.15f, c.g * sun.g * 1.08f, c.b * sun.b * 1.05f), warm);
            }
            l.Spot(V(0f, 24f, -10f), 17f, 12f, 0xFFA860, 0.32f);
        }

        // Three pyramids with gold tops, two needles of stone and palms around a small lake.
        static void Pyramids(LowPolyMesh m, HaloMesh l)
        {
            Pyramid(-3.5f, 4f, 19f, 27f); Pyramid(-20f, 14f, 13f, 18f); Pyramid(16f, 9f, 11f, 15f);
            void Pyramid(float x, float z, float half, float high)
            {
                Color32 stone = C(0xE9B76C), dark = C(0xE0AA5E);
                const int steps = 30;
                for (int i = 0; i < steps; i++)
                {
                    float a = i / (float)steps, r = half * (1f - a * 0.88f) * 1.414f;
                    m.Of(Surface.Earth).Cone(V(x, -1f + a * high, z), r, r - half * 0.022f, high / steps, 4, i % 2 == 0 ? stone : dark, C(0xF6CF8C), Mathf.PI / 4f + 0.35f);
                }
                m.Of(Surface.Metal).Cone(V(x, -1f + high, z), half * 0.17f, 0f, high * 0.13f, 4, C(0xFFC93A, 120), null, Mathf.PI / 4f + 0.35f);
                l.Spot(V(x, high + 0.4f, z - 6f), half * 0.55f, half * 0.5f, 0xFFD060, 0.55f, 0.18f);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                m.Of(Surface.Brick).Cone(V(k * 8.6f, -3f, -9f), 1.3f, 0.8f, 15f, 4, C(0xD99A58), null, Mathf.PI / 4f);
                m.Of(Surface.Metal).Cone(V(k * 8.6f, 12f, -9f), 0.85f, 0f, 1.5f, 4, C(0xFFC93A, 120), null, Mathf.PI / 4f);
            }
            Hill(m, -24f, -4f, 20f, 2.2f, C(0xF2C07A), Surface.Earth); Hill(m, 22f, -6f, 22f, 3f, C(0xF0B96E), Surface.Earth); Hill(m, 0f, -4f, 30f, 0.2f, C(0xF4C684), Surface.Earth);
        }

        // A volcano that never stops: rivers of lava, a fountain of fire and a black cloud lit from below.
        static void Eruption(LowPolyMesh m, HaloMesh l)
        {
            const int n = 44, rows = 12;
            Vector3 At(int k, int i)
            {
                float t = k / (float)rows, a = i / (float)n * Mathf.PI * 2f + 0.1f * Mathf.Sin(t * 11f) * (1f - t), bump = Mathf.PerlinNoise(Mathf.Cos(a) * 3f + 7f, Mathf.Sin(a) * 3f + t * 3f + 7f);
                float r = Mathf.Lerp(34f, 4.4f, Mathf.Pow(t, 0.56f)) * (0.86f + 0.28f * bump);
                return V(Mathf.Cos(a) * r, -12f + t * 34f + (k == rows ? (bump - 0.5f) * 3f : 0f), Mathf.Sin(a) * r * 0.8f);
            }
            for (int k = 0; k < rows; k++)
                for (int i = 0; i < n; i++)
                {
                    // Rivers on the side that faces the slope (-z), bending a little on their way down.
                    int lane = i;
                    bool river = lane == 31 || lane == 32 || (lane == 35 && k > 3) || (lane == 28 && k > 5) || (lane == 26 && k < 6 && k > 1) || (lane == 37 && k < 5);
                    if (river) m.Of(Surface.Plain).Quad(At(k, i), At(k + 1, i), At(k + 1, i + 1), At(k, i + 1), Color32.Lerp(C(0xE03A08, 0), C(0xFFB43A, 0), k / (float)rows), Color32.Lerp(C(0xE03A08, 0), C(0xFFB43A, 0), (k + 1f) / rows));
                    else m.Of(Surface.Rock).Quad(At(k, i), At(k + 1, i), At(k + 1, i + 1), At(k, i + 1), C(0x3E2F3C), C(0x5C4650));
                }
            m.Smooth(0, 50f);
            m.Of(Surface.Plain); for (int i = 0; i < n; i++) m.Tri(At(rows, i), V(0, 20.5f, 0), At(rows, i + 1), C(0xFFC23A, 0));
            // The cloud: lumps that are lit from below.
            for (int i = 0; i < 22; i++)
            {
                float t = i / 21f, r = 2.2f + t * 7.5f, a = i * 2.4f;
                var at = V(Mathf.Cos(a) * r * 0.6f + t * t * 9f, 26f + t * 20f, Mathf.Sin(a) * r * 0.4f + 3f);
                m.Of(Surface.Earth).Ball(at, Vector3.one * (2.4f + t * 4.6f), 2, Color32.Lerp(C(0xC05A30, 110), C(0x2C2230), Mathf.Clamp01(t * 2.6f)), 0.09f);
            }
            l.Spot(V(0, 24f, -14f), 20f, 15f, 0xFF5A1E, 0.85f, 0.14f);
            l.Spot(V(0, 27f, -13f), 5f, 9f, 0xFFB040, 0.9f, 0.3f);
            for (int i = 0; i < 9; i++) { float a = (i - 4) * 9f; l.Beam(V(a * 0.03f, 21.5f, -12f), 8f + (i * 37 % 5) * 1.3f, a, 1.1f, 0xFFA030, 0.95f, 0.5f); }
            l.Spot(V(-2f, 10f, -24f), 5f, 12f, 0xFF4A12, 0.35f, 0.12f); l.Spot(V(7f, 5f, -24f), 5f, 9f, 0xFF4A12, 0.3f, 0.12f);
        }

        // The old clock tower above the roofs, with warm light in all windows.
        static void Clock(LowPolyMesh m, HaloMesh l)
        {
            Color32 brick = C(0xB07A58), stone = C(0xD9CDB8), roof = C(0x3F5A70), lamp = C(0xFFD98A, 0);
            m.Of(Surface.Brick).Box(V(0, 2f, 0), V(6.4f, 34f, 6.4f), brick);
            for (int i = 0; i < 5; i++) m.Of(Surface.Rock).Box(V(0, 1f + i * 4.2f, 0), V(7f, 0.5f, 7f), stone);
            for (int k = -1; k <= 1; k++) for (int i = 0; i < 4; i++) m.Of(Surface.Plain).Box(V(k * 1.7f, 3.1f + i * 4.2f, -3.2f), V(0.6f, 2.1f, 0.2f), lamp);
            m.Of(Surface.Rock).Box(V(0, 22f, 0), V(8.4f, 7.4f, 8.4f), stone);
            m.Of(Surface.Brick).Box(V(0, 22f, 0), V(7.4f, 6.4f, 8.6f), brick);
            Face();
            void Face()
            {
                const int n = 28; const float z = -4.42f;
                Vector3 P(int i, float r, float d) { float a = i / (float)n * Mathf.PI * 2f; return V(Mathf.Sin(a) * r, 22f + Mathf.Cos(a) * r, z - d); }
                m.Of(Surface.Plain);
                for (int i = 0; i < n; i++)
                {
                    m.Tri(V(0, 22f, z), P(i + 1, 3.1f, 0f), P(i, 3.1f, 0f), C(0x2F4458)); m.Tri(V(0, 22f, z), P(i, 3.1f, 0f), P(i + 1, 3.1f, 0f), C(0x2F4458));
                    m.Tri(V(0, 22f, z - 0.1f), P(i + 1, 2.75f, 0.1f), P(i, 2.75f, 0.1f), C(0xFFF0C4, 0)); m.Tri(V(0, 22f, z - 0.1f), P(i, 2.75f, 0.1f), P(i + 1, 2.75f, 0.1f), C(0xFFF0C4, 0));
                }
                for (int i = 0; i < 12; i++) { float a = i * 30f * Mathf.Deg2Rad; m.Place(V(Mathf.Sin(a) * 2.3f, 22f + Mathf.Cos(a) * 2.3f, z - 0.25f), V(0, 0, -i * 30f)).Box(Vector3.zero, V(0.2f, 0.6f, 0.1f), C(0x24323E)); }
                m.Place(V(0, 22f, z - 0.3f), V(0, 0, 55f)).Box(V(0, 0.7f, 0), V(0.34f, 1.7f, 0.1f), C(0x24323E));
                m.Place(V(0, 22f, z - 0.35f), V(0, 0, -62f)).Box(V(0, 1f, 0), V(0.24f, 2.4f, 0.1f), C(0x24323E));
                m.Place(Vector3.zero);
            }
            m.Of(Surface.Roof).Cone(V(0, 25.7f, 0), 6.4f, 2.2f, 4.2f, 4, roof, null, Mathf.PI / 4f);
            m.Of(Surface.Plain).Box(V(0, 30.6f, 0), V(2.4f, 1.8f, 2.4f), lamp);
            m.Of(Surface.Roof).Cone(V(0, 31.4f, 0), 2.6f, 0f, 6.5f, 4, roof, null, Mathf.PI / 4f);
            m.Of(Surface.Metal).Ball(V(0, 38f, 0), Vector3.one * 0.5f, 1, C(0xFFC21A, 120));
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) m.Of(Surface.Roof).Cone(V(a * 3.9f, 25.7f, b * 3.9f), 0.8f, 0f, 3.6f, 6, roof);
            // Roofs of the old town around its foot.
            for (int i = 0; i < 26; i++)
            {
                float x = -36f + i * 2.9f, z = -4f - (i * 29 % 5) * 2.6f, high = 4.5f + (i * 37 % 7) * 0.9f - Mathf.Abs(x) * 0.05f;
                if (Mathf.Abs(x) < 3.4f) high -= 2f;
                int wall = new[] { 0xC98A6A, 0x9FB0B8, 0xD8C49A, 0xA86A58, 0x8FA48C }[i * 7 % 5];
                m.Of(Surface.Brick).Box(V(x, high - 14f, z), V(3.2f, 28f, 3.4f), C(wall));
                Gable(x, high, z, i % 2 == 0 ? C(0x8C4A3C) : C(0x55606C));
                for (int k = 0; k < 4; k++) if ((i * 5 + k * 3) % 4 != 0) m.Of(Surface.Plain).Box(V(x - 0.7f + (k & 1) * 1.4f, high - 1.3f - (k >> 1) * 1.9f, z - 1.72f), V(0.62f, 0.95f, 0.1f), lamp);
                if (i % 3 == 0) m.Of(Surface.Brick).Box(V(x + 0.9f, high + 1.9f, z), V(0.5f, 1.8f, 0.5f), C(0x8C5A48));
            }
            void Gable(float x, float y, float z, Color32 c)
            {
                Vector3 a = V(x - 1.8f, y, z - 1.9f), b = V(x + 1.8f, y, z - 1.9f), t = V(x, y + 2.3f, z - 1.9f), d = V(0, 0, 3.8f);
                m.Of(Surface.Roof); m.Quad(a, a + d, t + d, t, c); m.Quad(b, t, t + d, b + d, c);
                m.Of(Surface.Brick); m.Tri(a, t, b, C(0xCBB49A));
            }
            l.Spot(V(0, 22f, -6f), 8.5f, 8.5f, 0xFFD080, 0.6f);
            l.Spot(V(0, 30.6f, -6f), 4f, 4f, 0xFFC060, 0.6f, 0.05f);
            l.Spot(V(0, 3f, -18f), 30f, 5f, 0xFFB060, 0.28f);
        }

        // A temple on a wall of green rock, and a river that falls down in front of it.
        static void Falls(LowPolyMesh m, HaloMesh l)
        {
            for (int i = 0; i < 15; i++)
            {
                float x = -34f + i * 4.9f, off = Mathf.Abs(x) / 34f, high = 17f - off * off * 9f + (i * 37 % 5) * 0.8f;
                if (Mathf.Abs(x) < 5f) high = 13.6f;
                m.Of(Surface.Rock).Cone(V(x, -16f, 4f + (i % 3) * 1.6f - off * 5f), 5.6f, 4f, high + 16f, 9, C(0x5F7A62), C(0x5FA848), i * 0.7f);
                m.Of(Surface.Earth).Ball(V(x, high, 4f + (i % 3) * 1.6f - off * 5f), V(4.6f, 1.6f, 4.2f), 2, C(0x55A244), 0.1f);
                for (int k = 0; k < 3; k++) if (Mathf.Abs(x) > 6f) m.Of(Surface.Earth).Ball(V(x - 2.6f + k * 2.6f, high + 1.6f + (i + k) % 2, 2f - off * 5f), V(1.9f, 1.7f, 1.9f), 1, k % 2 == 0 ? C(0x3F8F42) : C(0x6CB84C), 0.14f);
            }
            // Three sheets of water. Their place in the material is turned, so they run down and not along.
            Water(0f, 4.6f, 14.6f, -12f, -2.2f); Water(-13f, 1.3f, 12f, -12f, -3f); Water(12.4f, 1.7f, 11.5f, -12f, -3f);
            void Water(float x, float half, float top, float bottom, float z)
            {
                const int across = 6, down = 10;
                Vector3 P(int i, int k) { float t = k / (float)down, a = i / (float)across * 2f - 1f; return V(x + a * half * (1f + t * 0.16f), Mathf.Lerp(top, bottom, t), z - Mathf.Sin(Mathf.Min(1f, t * 3.4f) * Mathf.PI * 0.5f) * 1.7f - (1f - a * a) * 0.5f); }
                for (int i = 0; i < across; i++)
                    for (int k = 0; k < down; k++)
                    {
                        int from = m.Verts.Count;
                        var c = i == 0 || i == across - 1 || k > 7 ? C(0xE8FAFF, 190) : (i & 1) == 0 ? C(0xBFEAF6, 200) : C(0x9AD9EC, 200);
                        m.Of(Surface.Water).Quad(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), c);
                        for (int q = from; q < m.Verts.Count; q++) { var v = m.Verts[q]; m.Skins[q] = new Vector4(v.x * 2f, 0f, -v.y * 0.8f, (float)Surface.Water); }
                    }
            }
            // The temple: steps of old stone with a door full of light.
            for (int i = 0; i < 6; i++) { float half = 7.4f - i * 1.05f; m.Of(Surface.Rock).Box(V(0, 15f + i * 1.9f, 7f), V(half * 2f, 1.9f, half * 1.6f), i % 2 == 0 ? C(0xC9BE9C) : C(0xB3A884)); }
            for (int i = 0; i < 12; i++) m.Of(Surface.Rock).Box(V(0, 14.6f + i * 0.95f, 0.6f + i * 0.42f), V(2.6f, 0.95f, 0.6f), C(0xDCD2B2));
            m.Of(Surface.Rock).Box(V(0, 27.6f, 7f), V(4.6f, 3.4f, 3.6f), C(0xC9BE9C)); m.Box(V(0, 29.8f, 7f), V(5.8f, 1f, 4.8f), C(0xDCD2B2)); m.Box(V(0, 31f, 7f), V(3.4f, 1.6f, 2.6f), C(0xC9BE9C));
            m.Of(Surface.Plain).Box(V(0, 27.3f, 5.15f), V(1.5f, 2.6f, 0.1f), C(0xFFE08A, 0));
            m.Of(Surface.Metal).Ball(V(0, 32.6f, 7f), Vector3.one * 0.9f, 2, C(0xFFC21A, 120));
            l.Spot(V(0, 27.4f, 3f), 4.5f, 4.5f, 0xFFD060, 0.6f, 0.06f); l.Spot(V(0, 32.6f, 3f), 3.4f, 3.4f, 0xFFD060, 0.5f, 0.12f);
            l.Spot(V(0, -1f, -9f), 15f, 7f, 0xE0F8FF, 0.4f); l.Spot(V(-13f, -1f, -9f), 6f, 5f, 0xE0F8FF, 0.25f); l.Spot(V(12.4f, -1f, -9f), 6f, 5f, 0xE0F8FF, 0.25f);
        }

        // A bridge of red stone, as high as thirty houses, with the evening light behind it.
        static void Arch(LowPolyMesh m, HaloMesh l)
        {
            Color32 clay = C(0xD5743A), light = C(0xE89A57), dark = C(0xB2532B);
            m.Of(Surface.Strata).Tube(clay, 12, V(1f, 1.15f, 0), new Vector4(-17f, -16f, 0, 7.4f), new Vector4(-15.5f, -4f, 0, 5.6f), new Vector4(-14f, 8f, 0, 4.6f), new Vector4(-9.5f, 18f, 0, 3.9f), new Vector4(-1f, 23f, 0, 3.1f),
                new Vector4(8f, 20.5f, 0, 3.3f), new Vector4(14f, 11f, 0, 4.1f), new Vector4(16f, -3f, 0, 5.4f), new Vector4(17f, -16f, 0, 7.6f));
            // Rough, not like a pipe.
            for (int i = 0; i < m.Verts.Count; i++)
            {
                var v = m.Verts[i];
                float k = Mathf.PerlinNoise(v.x * 0.3f + 40f, v.y * 0.34f + v.z * 0.2f + 40f) - 0.5f, layer = Mathf.PerlinNoise(7.7f, v.y * 0.9f + 30f) - 0.5f;
                m.Verts[i] = v + m.Normals[i] * (k * 3f + layer * 1.3f);
            }
            m.Smooth();
            Tower(-30f, 4f, 20f, 5.5f); Tower(31f, 2f, 26f, 6f); Tower(24f, 12f, 12f, 4.5f); Tower(-23f, 14f, 15f, 4f); Tower(-4f, 20f, 7f, 7f); Tower(6f, 24f, 10f, 5f);
            void Tower(float x, float z, float high, float r)
            {
                for (int i = 0; i < 4; i++) { float a = i / 4f; m.Of(Surface.Strata).Cone(V(x, -16f + a * (high + 16f), z), r * (1.16f - a * 0.3f), r * (1.02f - a * 0.3f), (high + 16f) / 4f, 10, i % 2 == 0 ? clay : dark, light, i); }
                m.Of(Surface.Strata).Ball(V(x, high, z), V(r * 0.95f, 1.5f, r * 0.9f), 2, light, 0.12f);
            }
            Hill(m, 0f, -2f, 40f, -0.5f, C(0xD98A52), Surface.Strata);
            l.Spot(V(0, 7f, 2f), 22f, 20f, 0xFFD080, 0.85f);
        }

        // A white castle on an island in the air. Its rivers fall into nothing.
        static void Castle(LowPolyMesh m, HaloMesh l)
        {
            m.Of(Surface.Rock).Cone(V(0, 5f, 0), 15f, 17f, 2f, 18, C(0xB787C8), C(0x8CDD9A));
            for (int i = 0; i < 9; i++) { float a = i * 0.698f, r = i == 0 ? 0f : 7.5f; m.Place(V(Mathf.Cos(a) * r, 6f, Mathf.Sin(a) * r), V(180f, i * 40f, 0)).Of(Surface.Rock).Cone(Vector3.zero, i == 0 ? 11f : 7.4f, 0.4f, i == 0 ? 20f : 9f + i * 37 % 6, 9, i % 2 == 0 ? C(0xA87CC0) : C(0x9468B0)); }
            m.Place(Vector3.zero);
            m.Of(Surface.Earth).Ball(V(0, 6.8f, 0), V(17.4f, 2f, 17.4f), 3, C(0x86D68E), 0.05f);
            Color32 wall = C(0xFBF4FA), shade = C(0xE6D6EA), roof = C(0x4A7BE0), pink = C(0xF07CB0);
            m.Of(Surface.Plain).Box(V(0, 12f, 1f), V(13f, 8f, 9f), wall);
            for (int i = 0; i < 7; i++) m.Box(V(-6f + i * 2f, 16.5f, -3.3f), V(1f, 1.1f, 0.6f), shade);
            Tower(0f, 3f, 27f, 3f, roof); Tower(-6.8f, -3f, 19f, 2.1f, roof); Tower(6.8f, -3f, 19f, 2.1f, roof); Tower(-3.6f, 4f, 23f, 1.7f, pink); Tower(4f, 4.4f, 24f, 1.7f, pink); Tower(-11f, 2f, 14.5f, 1.6f, pink); Tower(11f, 2f, 14.5f, 1.6f, pink);
            void Tower(float x, float z, float high, float r, Color32 top)
            {
                m.Of(Surface.Plain).Cone(V(x, 6f, z), r * 1.08f, r, high - 6f, 12, wall); m.Cone(V(x, high - 0.9f, z), r * 1.02f, r * 1.28f, 0.9f, 12, shade);
                m.Cone(V(x, high, z), r * 1.42f, 0f, r * 3.1f, 12, top);
                m.Of(Surface.Metal).Ball(V(x, high + r * 3.1f, z), Vector3.one * (r * 0.17f), 1, C(0xFFC21A, 120));
                m.Of(Surface.Plain); for (int i = 0; i < 2; i++) m.Box(V(x, high - 3f - i * 3.6f, z - r * 1.02f), V(r * 0.36f, 1.3f, 0.16f), C(0xFFE08A, 0));
                // A flag that points with the wind.
                float y = high + r * 3.2f; m.Sheet(V(x, y + 1.5f, z), V(x, y + 0.3f, z), V(x + 1.9f, y + 0.9f, z), C(0xFF6A8A)); m.Box(V(x, y + 0.6f, z), V(0.12f, 1.9f, 0.12f), shade);
            }
            m.Of(Surface.Plain).Box(V(0, 9.8f, -3.6f), V(2.8f, 4f, 0.3f), C(0x7A4826)); m.Cone(V(0, 11.7f, -3.55f), 0.01f, 0.01f, 0.01f, 3, wall);
            for (int i = 0; i < 14; i++) { float a = i * 2.4f + 0.5f, r = 11.5f + (i * 37 % 4); var at = V(Mathf.Cos(a) * r, 9f, Mathf.Sin(a) * r); if (at.z > 5f) continue; m.Of(Surface.Earth).Ball(at, V(1.6f, 1.8f, 1.6f), 2, i % 2 == 0 ? C(0xFF9CC4) : C(0xF07CB0), 0.1f); }
            for (int k = -1; k <= 1; k += 2)
            {
                float x = k * 9f, z = -13.8f;
                for (int i = 0; i < 2; i++)
                {
                    int from = m.Verts.Count;
                    m.Of(Surface.Water).Quad(V(x - 1f + i, 7.4f, z), V(x + i, 7.4f, z), V(x + 0.1f + i * 1.3f, -10f, z - 1f), V(x - 1.4f + i * 1.5f, -10f, z - 1f), C(0xBFEAFF, 190));
                    for (int q = from; q < m.Verts.Count; q++) { var v = m.Verts[q]; m.Skins[q] = new Vector4(v.x * 2f, 0f, -v.y * 0.8f, (float)Surface.Water); }
                }
                l.Spot(V(x, -8f, z - 2f), 5f, 7f, 0xFFFFFF, 0.45f);
            }
            l.Spot(V(0, 19f, 8f), 24f, 19f, 0xFFE8B0, 0.4f);
            l.Spot(V(0, 13f, -8f), 12f, 7f, 0xFFD080, 0.16f);
        }

        // Towers of glass, a moon that fills the gap between them, and lights that search the sky.
        static void Skyline(LowPolyMesh m, HaloMesh l)
        {
            int[] walls = { 0x2A2A5E, 0x3A3478, 0x242450, 0x403A88 };
            for (int i = 0; i < 30; i++)
            {
                float x = -42f + i * 2.9f, z = (i * 29 % 5) * 2.4f, away = Mathf.Abs(x - 1f) / 42f, high = 21f - away * 11f + (i * 37 % 9) * 1.3f - (i % 2) * 5f, wide = 3f + (i * 17 % 4) * 0.5f;
                if (Mathf.Abs(x - 7f) < 4.5f) high *= 0.55f;       // room for the moon
                m.Of(Surface.Facade).Box(V(x, high * 0.5f - 8f, z), V(wide, high + 16f, wide), C(walls[i % 4]));
                var neon = i % 3 == 0 ? C(0x38F0FF, 0) : i % 3 == 1 ? C(0xFF4FC8, 0) : C(0x9A6BFF, 0);
                m.Of(Surface.Plain).Box(V(x, high + 0.12f, z), V(wide + 0.2f, 0.3f, wide + 0.2f), neon);
                if (i % 4 == 1) { m.Box(V(x, high + 2f, z), V(0.16f, 4f, 0.16f), C(0x6A6AA0)); l.Spot(V(x, high + 4f, z - 3f), 1.3f, 1.3f, 0xFF3040, 0.9f, 0.5f); }
            }
            // The tallest tower, with rings of light.
            const float X = -6f;
            m.Of(Surface.Facade).Cone(V(X, -16f, -3f), 3.8f, 2.9f, 40f, 8, C(0x3A3A86)); m.Cone(V(X, 24f, -3f), 2.3f, 1.5f, 6f, 8, C(0x3A3A86));
            m.Of(Surface.Plain).Cone(V(X, 30f, -3f), 0.5f, 0.05f, 8f, 6, C(0xC4CAE2));
            float[] rings = { 9f, 16f, 23.6f, 29.8f };
            for (int i = 0; i < rings.Length; i++) { m.Of(Surface.Plain).Ring(V(X, rings[i], -3f), 4f - i * 0.45f, 0.24f, 16, 4, i % 2 == 0 ? C(0x38F0FF, 0) : C(0xFF4FC8, 0)); l.Spot(V(X, rings[i], -8f), 6f, 1.8f, i % 2 == 0 ? 0x38F0FF : 0xFF4FC8, 0.6f, 0.08f); }
            l.Spot(V(X, 38f, -6f), 2f, 2f, 0xFF3040, 1f, 0.5f);
            Moon();
            void Moon()
            {
                const int n = 36; var at = V(8f, 23f, 20f); const float r = 9.5f;
                m.Of(Surface.Plain);
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f, b = (i + 1) / (float)n * Mathf.PI * 2f;
                    m.Tri(at, at + V(Mathf.Sin(a), Mathf.Cos(a), 0) * r, at + V(Mathf.Sin(b), Mathf.Cos(b), 0) * r, C(0xFFE6F4, 0));
                }
                // Its dark seas.
                Spot(-3f, 2.6f, 2.4f); Spot(2.2f, 4.2f, 1.5f); Spot(3.6f, -1f, 2f); Spot(-1f, -3.4f, 1.7f); Spot(-5.4f, -2f, 1.2f);
                void Spot(float x, float y, float s) { for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f, b = (i + 1) / 12f * Mathf.PI * 2f; var c = at + V(x, y, -0.3f); m.Tri(c, c + V(Mathf.Sin(a), Mathf.Cos(a), 0) * s, c + V(Mathf.Sin(b), Mathf.Cos(b), 0) * s, C(0xDDB8E0, 0)); } }
                l.Spot(at + V(0, 0, 1f), 24f, 24f, 0xFF8AD8, 0.5f); l.Spot(at - V(0, 0, 2f), 13f, 13f, 0xFFD8F0, 0.55f);
            }
            l.Beam(V(-20f, 4f, -4f), 44f, 22f, 4f, 0x9AD8FF, 0.5f, 0.1f); l.Beam(V(22f, 4f, -4f), 44f, -16f, 4f, 0xFF9AE8, 0.5f, 0.1f); l.Beam(V(-25f, 2f, -4f), 40f, -8f, 3.4f, 0x9AD8FF, 0.36f, 0.1f);
            l.Spot(V(0, 2f, -8f), 40f, 9f, 0xC040FF, 0.4f);
        }
    }
}
