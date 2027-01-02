using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What each colour of the models is made of, and the two pictures that the shaders need. Both are drawn in code.</summary>
    public static class Surfaces
    {
        static Dictionary<int, Surface> _kinds;

        public static Surface Of(Color32 c)
        {
            if (_kinds == null) Fill();
            return _kinds.TryGetValue(c.r << 16 | c.g << 8 | c.b, out var kind) ? kind : Surface.Plain;
        }

        static void Fill()
        {
            // Filled first and shown later: models are made on several threads.
            var kinds = new Dictionary<int, Surface>();
            Add(kinds, Surface.Snow, 0xF4F8FF, 0xDCE9FA, 0xFFFDF8, 0xEAF6FF, 0xE6F2FF);
            Add(kinds, Surface.Wood, 0xA8683A, 0x7C4826, 0xE3AE74, 0x5B3A2A, 0x7A513A, 0x33262E, 0x8A5A5C, 0x8A5A3C);
            Add(kinds, Surface.Rock, 0x7E8BA6, 0x5F6B87, 0x8F8C86, 0x6B6A6B, 0x3A2B4A, 0xD8CDCB, 0xB3A3A4, 0x4A4F86, 0x9C86DA, 0x7B66BE, 0xC2B2F0, 0x67539E,
                0x57424E, 0x5C4A5A, 0x4C3C4C, 0x8A7480, 0xD9CDB8, 0xE4D9C4, 0xF6F1E6, 0x5A6284, 0x7A84A8, 0x434A68, 0x7A55B8, 0x9A78D4, 0x5E3E98, 0xC98F4E, 0x4E3D4B);
            Add(kinds, Surface.Strata, 0xD5743A, 0xB2532B, 0xE89A57);
            Add(kinds, Surface.Earth, 0xF2CE98, 0xF0C07E, 0x4C9A57, 0x74BF4B, 0x8CDD9A, 0x6FC788, 0xD9CB9A);
            Add(kinds, Surface.Water, 0x2FB3DC, 0x45C3E6, 0x0F5C8C);
            Add(kinds, Surface.Ice, 0x7CCBEF, 0x1F6FB4, 0xC9F0FF, 0xA9E4FA, 0xE9F8FF, 0xBDEBFF, 0x86CDF4, 0xE4F8FF, 0x5E9FDC, 0x83C2EE);
            _kinds = kinds;
        }

        static void Add(Dictionary<int, Surface> kinds, Surface kind, params int[] colors) { foreach (int c in colors) kinds[c] = kind; }

        // ---- Materials ----

        static Material _leaf;
        static readonly Material[] One = new Material[1], Two = new Material[2];

        /// <summary>Gives a renderer its material, and a second one if the model has leaves.</summary>
        public static void Dress(MeshRenderer renderer, Mesh mesh, Material solid)
        {
            if (mesh == null || mesh.subMeshCount < 2) { One[0] = solid; renderer.sharedMaterials = One; return; }
            Two[0] = solid; Two[1] = _leaf;
            renderer.sharedMaterials = Two;
        }

        public static void Init()
        {
            _leaf = Resources.Load<Material>("Leaf");
            Shader.SetGlobalTexture("_SlideNoise", DrawNoise());
            Shader.SetGlobalTexture("_SlideMaterials", Resources.Load<Texture2DArray>("Materials"));
            Shader.SetGlobalTexture("_SlideLeaves", DrawLeaves());
        }

        // ---- Noise that repeats without a seam ----

        static Texture2D DrawNoise()
        {
            const int n = 256;
            float[] soft = null, fine = null;
            System.Threading.Tasks.Parallel.Invoke(() => soft = Layers(n, 4, 5, 11), () => fine = Layers(n, 24, 3, 77));
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    float dx = (soft[y * n + (x + 1) % n] - soft[y * n + (x + n - 1) % n]) * 5f + (fine[y * n + (x + 1) % n] - fine[y * n + (x + n - 1) % n]) * 0.5f;
                    float dy = (soft[(y + 1) % n * n + x] - soft[(y + n - 1) % n * n + x]) * 5f + (fine[(y + 1) % n * n + x] - fine[(y + n - 1) % n * n + x]) * 0.5f;
                    px[i] = new Color(soft[i], fine[i], 0.5f - dx, 0.5f - dy);
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "Noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>Several sizes of soft lumps on top of each other, spread over the full range from 0 to 1.</summary>
        static float[] Layers(int n, int cells, int layers, int seed)
        {
            var sum = new float[n * n];
            float strong = 1f, min = float.MaxValue, max = float.MinValue;
            var rng = new System.Random(seed);
            for (int l = 0; l < layers && cells <= n / 2; l++, cells *= 2, strong *= 0.5f)
            {
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++) grid[i] = (float)rng.NextDouble();
                float step = cells / (float)n;
                for (int y = 0; y < n; y++)
                {
                    float fy = y * step; int y0 = (int)fy, y1 = (y0 + 1) % cells; fy -= y0; fy = fy * fy * (3f - 2f * fy);
                    for (int x = 0; x < n; x++)
                    {
                        float fx = x * step; int x0 = (int)fx, x1 = (x0 + 1) % cells; fx -= x0; fx = fx * fx * (3f - 2f * fx);
                        float a = grid[y0 * cells + x0], b = grid[y0 * cells + x1], c = grid[y1 * cells + x0], d = grid[y1 * cells + x1];
                        sum[y * n + x] += strong * (a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy);
                    }
                }
            }
            foreach (float v in sum) { if (v < min) min = v; if (v > max) max = v; }
            for (int i = 0; i < sum.Length; i++) sum[i] = (sum[i] - min) / (max - min);
            return sum;
        }

        // ---- Leaves: four pictures on one sheet ----

        const int Sheet = 512, Half = Sheet / 2;

        /// <summary>0 a bunch of leaves, 1 a fir branch, 2 a palm leaf, 3 grass. Branches grow from the bottom to the top.</summary>
        static Texture2D DrawLeaves()
        {
            var px = new Color32[Sheet * Sheet];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(128, 90, 0, 0);
            var rng = new System.Random(5);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            // A bunch: the leaves at the back are darker.
            for (int i = 0; i < 130; i++)
            {
                float k = i / 130f, turn = R(0f, 6.28f), r = Mathf.Sqrt(R(0f, 1f)) * (1f - 0.25f * k) * 0.39f;
                var at = new Vector2(0.5f + Mathf.Cos(turn) * r, 0.5f + Mathf.Sin(turn) * r);
                float way = turn + R(-1f, 1f);
                Leaf(0, at, at + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * R(0.09f, 0.125f), 0.03f, 0.3f + 0.6f * k + R(-0.08f, 0.08f), R(0f, 1f));
            }
            // Fir: twigs to both sides, full of needles, shorter towards the tip.
            for (int i = 0; i < 30; i++)
            {
                float y = 0.03f + i * 0.031f, w = 0.46f * Mathf.Pow(1f - i / 31f, 0.7f) * (i % 2 == 0 ? 1f : 0.8f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 a = new Vector2(0.5f, y), b = new Vector2(0.5f + s * w, y + 0.08f + w * 0.2f), d = b - a;
                    for (int n = 0; n < 15; n++)
                    {
                        var p = a + d * (n / 14f);
                        for (int q = -1; q <= 1; q += 2)
                            Leaf(1, p, p + new Vector2(d.normalized.x * 0.022f - q * d.normalized.y * 0.03f, d.normalized.y * 0.022f + q * d.normalized.x * 0.03f), 0.0062f, 0.45f + 0.4f * n / 14f + R(-0.12f, 0.12f), 0.25f + 0.75f * R(0f, 1f));
                    }
                }
            }
            Leaf(1, new Vector2(0.5f, -0.1f), new Vector2(0.5f, 1f), 0.012f, 0.25f, 0.2f);
            // Palm: long narrow leaves on both sides of a stem.
            for (int i = 0; i < 34; i++)
            {
                float y = 0.02f + i * 0.0275f, w = 0.47f * Mathf.Sin(Mathf.Clamp01(0.22f + i / 34f * 0.8f) * Mathf.PI) + 0.02f;
                for (int s = -1; s <= 1; s += 2) Leaf(2, new Vector2(0.5f, y), new Vector2(0.5f + s * w, Mathf.Min(0.98f, y + 0.1f + w * 0.16f)), 0.0135f, 0.55f + 0.3f * (i % 2) + R(-0.1f, 0.1f), 0.5f);
            }
            Leaf(2, new Vector2(0.5f, -0.05f), new Vector2(0.5f, 0.98f), 0.012f, 0.95f, 0.2f);
            // Grass.
            for (int i = 0; i < 46; i++)
            {
                float x = R(0.1f, 0.9f), h = R(0.35f, 0.92f) * (1f - Mathf.Abs(x - 0.5f) * 0.8f), lean = R(-0.16f, 0.16f);
                Leaf(3, new Vector2(x, -0.06f), new Vector2(Mathf.Clamp(x + lean, 0.03f, 0.97f), h), 0.016f, 0.4f + 0.5f * i / 46f, 0.3f);
            }

            var t = new Texture2D(Sheet, Sheet, TextureFormat.RGBA32, true, true) { name = "Leaves", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;

            // A pointed leaf with a light vein. Positions are parts of one picture.
            void Leaf(int picture, Vector2 from, Vector2 to, float wide, float shade, float snow)
            {
                int ox = (picture & 1) * Half, oy = (picture >> 1) * Half;
                from *= Half; to *= Half; wide *= Half;
                Vector2 d = to - from;
                float len = d.magnitude;
                d /= len;
                int x0 = Mathf.Max(2, (int)(Mathf.Min(from.x, to.x) - wide - 1)), x1 = Mathf.Min(Half - 3, (int)(Mathf.Max(from.x, to.x) + wide + 1));
                int y0 = Mathf.Max(0, (int)(Mathf.Min(from.y, to.y) - wide - 1)), y1 = Mathf.Min(Half - 3, (int)(Mathf.Max(from.y, to.y) + wide + 1));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px2 = x + 0.5f - from.x, py = y + 0.5f - from.y, along = (px2 * d.x + py * d.y) / len, off = Mathf.Abs(px2 * d.y - py * d.x);
                        if (along < 0f || along > 1f) continue;
                        float edge = wide * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(along, 0.7f)), 0.8f) + 0.35f - off;
                        if (edge <= 0f) continue;
                        float light = Mathf.Clamp01(shade * (0.78f + 0.25f * along) + (off < wide * 0.14f && wide > 3f ? 0.12f : 0f));
                        int i = (oy + y) * Sheet + ox + x;
                        float cover = Mathf.Clamp01(edge + 0.3f);
                        var old = px[i];
                        px[i] = new Color32((byte)Mathf.Lerp(old.a == 0 ? light * 255f : old.r, light * 255f, cover), (byte)(snow * 255f), 0, (byte)Mathf.Max(old.a, cover * 255f));
                    }
            }
        }
    }
}
