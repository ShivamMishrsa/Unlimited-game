using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Colours and models. Everything is made in code, so there are no third-party art licences.</summary>
    public static class Models
    {
        public static Color32 C(int hex, byte lit = 255) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, lit);

        public static readonly Color32 Snow = C(0xF4F8FF), SnowShade = C(0xDCE9FA), SnowWarm = C(0xFFFDF8);
        public static readonly Color32 Ice = C(0x7CCBEF), IceDeep = C(0x1F6FB4), IceDark = C(0x123F78);
        public static readonly Color32 Rock = C(0x7E8BA6), RockDark = C(0x5F6B87);
        public static readonly Color32 Pine = C(0x1F7A63), PineLight = C(0x2E9A78), PineDark = C(0x17604F);
        public static readonly Color32 Wood = C(0xA8683A), WoodDark = C(0x7C4826), WoodLight = C(0xE3AE74);
        public static readonly Color32 Red = C(0xE8413C), Orange = C(0xFF8A1F), Yellow = C(0xFFC928), White = C(0xFFFFFF);
        public static readonly Color32 Gold = C(0xFFC21A, 150), GoldEdge = C(0xF09A00, 190);
        public static readonly Color32 Teal = C(0x12A5B5), Navy = C(0x23406E), Skin = C(0xF2B58A), Purple = C(0x7A4BE0), StoneGrey = C(0xC9D2DE);

        public static LowPolyMesh PineTree(float lean = 0f) => Fir(C(0x1E5A3C), C(0x3F8A55), 0.68f, lean, 3 + (int)(lean * 7f));

        /// <summary>A fir with rows of hanging branches; <paramref name="snow"/> from 0 to 1 lies on top of them.</summary>
        public static LowPolyMesh Fir(Color32 dark, Color32 light, float snow, float lean, int seed)
        {
            var m = new LowPolyMesh();
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            m.Place(Vector3.zero, new Vector3(0, 0, lean));
            m.Cone(new Vector3(0, -0.15f, 0), 0.17f, 0.03f, 3.1f, 7, WoodDark);
            // A dark body, so that nobody looks through the tree.
            m.Of(Surface.Earth).Cone(new Vector3(0, 0.6f, 0), 0.4f, 0f, 2.3f, 7, Color32.Lerp(dark, C(0x101810), 0.25f)).Of(null);
            const int rows = 8;
            for (int k = 0; k < rows; k++)
            {
                float t = k / (rows - 1f), y = Mathf.Lerp(0.5f, 2.95f, Mathf.Pow(t, 0.9f)), r = Mathf.Lerp(1.12f, 0.24f, t);
                int n = k < 3 ? 8 : k < 6 ? 6 : 5;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f * (k & 1) + R(-0.16f, 0.16f)) / n * Mathf.PI * 2f, l = r * R(0.86f, 1.1f);
                    var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var outer = Color32.Lerp(light, dark, R(0f, 0.4f));
                    outer.a = (byte)(255f * (1f - snow * R(0.75f, 1f)));
                    var inner = dark; inner.a = outer.a;
                    m.Branch(new Vector3(0, y + 0.1f, 0), way * l + new Vector3(0, y - 0.18f - 0.24f * (1f - t), 0), Mathf.Lerp(0.42f, 0.2f, t), 0.32f, 1, inner, outer, new Vector3(0, y - 0.55f, 0));
                }
            }
            var tip = light; tip.a = (byte)(255f * (1f - snow));
            for (int i = 0; i < 2; i++) m.Branch(new Vector3(0, 2.7f, 0), new Vector3(0.02f + i * 0.02f, 3.42f, 0.02f), 0.16f, 0f, 1, dark, tip, new Vector3(0, 2f, 0));
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh Boulder() =>
            new LowPolyMesh().Ball(new Vector3(0, 0.85f, 0), new Vector3(0.95f, 1.25f, 0.8f), 1, Rock, 0.13f, Snow, 0.5f);

        public static LowPolyMesh Snowman()
        {
            var m = new LowPolyMesh();
            m.Ball(new Vector3(0, 0.5f, 0), Vector3.one * 0.68f, 1, Snow);
            m.Ball(new Vector3(0, 1.32f, 0), Vector3.one * 0.48f, 1, Snow);
            m.Ball(new Vector3(0, 1.95f, 0), Vector3.one * 0.35f, 1, Snow);
            m.Cone(new Vector3(0, 1.58f, 0), 0.42f, 0.38f, 0.16f, 8, Red);
            m.Box(new Vector3(0.25f, 1.42f, -0.4f), new Vector3(0.14f, 0.45f, 0.08f), Red);
            m.Cone(new Vector3(0, 2.18f, 0), 0.42f, 0.42f, 0.06f, 8, Navy);
            m.Cone(new Vector3(0, 2.22f, 0), 0.27f, 0.25f, 0.36f, 8, Navy);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.12f * k, 2.02f, -0.32f), Vector3.one * 0.07f, Navy);
                m.Place(new Vector3(0.42f * k, 1.4f, 0), new Vector3(0, 0, -58f * k));
                m.Cone(Vector3.zero, 0.05f, 0.03f, 0.65f, 5, WoodDark);
                m.Place(Vector3.zero);
            }
            m.Place(new Vector3(0, 1.94f, -0.32f), new Vector3(-90, 0, 0));
            m.Cone(Vector3.zero, 0.08f, 0f, 0.38f, 6, Orange);
            return m;
        }

        public static LowPolyMesh LogPile()
        {
            var m = new LowPolyMesh();
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3 - row; i++)
                {
                    m.Place(new Vector3((i - (2 - row) * 0.5f) * 0.6f, 0.32f + row * 0.55f, -0.62f), new Vector3(90, 0, 0));
                    m.Cone(Vector3.zero, 0.31f, 0.31f, 1.24f, 8, (i + row) % 2 == 0 ? Wood : WoodDark, WoodLight);
                }
            m.Place(Vector3.zero);
            m.Ball(new Vector3(0, 1.75f, 0), new Vector3(0.42f, 0.18f, 0.6f), 1, Snow);
            return m;
        }

        public static LowPolyMesh Bump(int variant)
        {
            var m = new LowPolyMesh();
            switch (variant)
            {
                case 0:
                    m.Cone(Vector3.zero, 0.55f, 0.42f, 0.42f, 9, WoodDark, WoodLight);
                    m.Cone(new Vector3(0, 0.421f, 0), 0.26f, 0.26f, 0.01f, 9, Wood, Wood);
                    m.Ball(new Vector3(0.4f, 0.05f, 0.1f), new Vector3(0.4f, 0.2f, 0.4f), 1, Snow);
                    break;
                case 1:
                    m.Ball(new Vector3(0, 0.1f, 0), new Vector3(0.62f, 0.42f, 0.5f), 1, RockDark, 0.12f, Snow, 0.75f);
                    break;
                case 2:
                    m.Place(new Vector3(0, 0.22f, 0), new Vector3(12, 25, 8));
                    m.Box(Vector3.zero, new Vector3(0.9f, 0.5f, 0.8f), Wood);
                    m.Box(new Vector3(0, 0, -0.42f), new Vector3(0.94f, 0.13f, 0.05f), WoodLight);
                    m.Box(new Vector3(0, 0.27f, 0), new Vector3(0.8f, 0.07f, 0.7f), Snow);
                    break;
                default:
                    m.Ball(new Vector3(-0.22f, 0.05f, 0), new Vector3(0.42f, 0.38f, 0.4f), 1, Rock, 0.1f);
                    m.Ball(new Vector3(0.3f, 0.02f, 0.1f), new Vector3(0.34f, 0.3f, 0.36f), 1, RockDark, 0.1f, Snow, 0.7f);
                    break;
            }
            return m;
        }

        /// <summary>A gate across the whole slope with only a low space under it.</summary>
        public static LowPolyMesh LowBar(bool snowy = true)
        {
            var m = new LowPolyMesh();
            for (int k = -1; k <= 1; k += 2)
            {
                m.Cone(new Vector3(5.5f * k, -0.3f, 0), 0.3f, 0.24f, 3.2f, 7, WoodDark, WoodLight);
                if (!snowy) continue;
                m.Ball(new Vector3(5.5f * k, 2.95f, 0), new Vector3(0.45f, 0.22f, 0.45f), 1, Snow);
                m.Ball(new Vector3(5.5f * k, 0f, 0), new Vector3(0.8f, 0.4f, 0.8f), 1, Snow);
            }
            m.Place(new Vector3(-5.6f, 1.2f, 0), new Vector3(0, 0, -90));
            m.Cone(Vector3.zero, 0.26f, 0.24f, 11.2f, 8, Wood, WoodLight);
            m.Place(new Vector3(-5.6f, 2.45f, 0), new Vector3(0, 0, -90));
            m.Cone(Vector3.zero, 0.17f, 0.17f, 11.2f, 7, WoodDark, WoodLight);
            m.Place(Vector3.zero);
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float w = 10.4f / n, x = -5.2f + w * i, mid = x + w * 0.5f;
                var c = i % 2 == 0 ? Red : White;
                m.Quad(new Vector3(x, 1.45f, -0.05f), new Vector3(x, 2.4f, -0.05f), new Vector3(x + w, 2.4f, -0.05f), new Vector3(x + w, 1.45f, -0.05f), c);
                m.Quad(new Vector3(x + w, 1.45f, 0.05f), new Vector3(x + w, 2.4f, 0.05f), new Vector3(x, 2.4f, 0.05f), new Vector3(x, 1.45f, 0.05f), c);
                // Down arrows say "duck".
                m.Tri(new Vector3(x + 0.14f, 2.2f, -0.08f), new Vector3(x + w - 0.14f, 2.2f, -0.08f), new Vector3(mid, 1.6f, -0.08f), i % 2 == 0 ? White : Red);
            }
            if (!snowy) return m;
            for (int i = 0; i < 17; i++)
            {
                float x = -4.8f + i * 0.6f, len = 0.16f + 0.12f * Mathf.Abs(Mathf.Sin(i * 2.3f));
                m.Place(new Vector3(x, 1.02f, 0), new Vector3(180, 0, 0));
                m.Cone(Vector3.zero, 0.07f, 0f, len, 5, Ice);
            }
            m.Place(Vector3.zero);
            m.Box(new Vector3(0, 2.66f, 0), new Vector3(10.6f, 0.12f, 0.4f), Snow, 0.96f);
            return m;
        }

        /// <summary>A log lying along the slope; it rolls from side to side.</summary>
        public static LowPolyMesh RollingLog()
        {
            var m = new LowPolyMesh();
            m.Place(new Vector3(0, 0, -1.3f), new Vector3(90, 0, 0));
            m.Cone(Vector3.zero, 0.64f, 0.64f, 2.6f, 10, Wood, WoodLight);
            m.Cone(new Vector3(0, -0.012f, 0), 0.36f, 0.36f, 2.624f, 10, WoodDark, WoodDark);
            m.Cone(new Vector3(0, 0.35f, 0), 0.67f, 0.67f, 0.22f, 10, Red);
            m.Cone(new Vector3(0, 2.03f, 0), 0.67f, 0.67f, 0.22f, 10, Red);
            m.Place(Vector3.zero);
            m.Box(new Vector3(0.62f, 0.2f, 0.1f), new Vector3(0.3f, 0.16f, 0.16f), WoodDark);
            return m;
        }

        public static LowPolyMesh Ramp(float halfWidth, float length, float height)
        {
            var m = new LowPolyMesh();
            float z0 = -length * 0.5f, z1 = length * 0.5f, w = halfWidth;
            const int planks = 9;
            for (int i = 0; i < planks; i++)
            {
                float a = i / (float)planks, b = (i + 1) / (float)planks;
                var c = i % 2 == 0 ? WoodLight : Wood;
                m.Quad(P(-w, a), P(-w, b), P(w, b), P(w, a), c);
            }
            for (int i = 0; i < 3; i++)
            {
                // Arrows that point up the ramp.
                float a = 0.14f + i * 0.27f, d = 0.14f;
                Vector3 up = Vector3.up * 0.03f;
                m.Quad(P(-w * 0.7f, a) + up, P(-w * 0.7f, a + d) + up, P(0, a + d * 2f) + up, P(0, a + d) + up, Orange);
                m.Quad(P(0, a + d) + up, P(0, a + d * 2f) + up, P(w * 0.7f, a + d) + up, P(w * 0.7f, a) + up, Orange);
            }
            m.Tri(new Vector3(-w, -0.2f, z0), new Vector3(-w, -0.2f, z1), new Vector3(-w, height, z1), WoodDark);
            m.Tri(new Vector3(w, -0.2f, z0), new Vector3(w, height, z1), new Vector3(w, -0.2f, z1), WoodDark);
            m.Quad(new Vector3(w, -0.2f, z1), new Vector3(w, height, z1), new Vector3(-w, height, z1), new Vector3(-w, -0.2f, z1), WoodDark);
            return m;

            Vector3 P(float x, float t) => new Vector3(x, height * t + 0.02f, Mathf.Lerp(z0, z1, t));
        }

        public static LowPolyMesh GapFlags()
        {
            var m = new LowPolyMesh();
            for (int k = -1; k <= 1; k += 2)
            {
                float x = 5.3f * k;
                m.Cone(new Vector3(x, -0.2f, 0), 0.07f, 0.06f, 2.5f, 6, White);
                m.Tri(new Vector3(x, 2.25f, 0), new Vector3(x - 0.95f * k, 1.9f, 0), new Vector3(x, 1.5f, 0), C(0xFF7A10, 110));
                m.Tri(new Vector3(x, 2.25f, 0), new Vector3(x, 1.5f, 0), new Vector3(x - 0.95f * k, 1.9f, 0), C(0xFF7A10, 110));
            }
            return m;
        }

        public static LowPolyMesh Coin()
        {
            var m = new LowPolyMesh();
            m.Place(new Vector3(0, 0, -0.06f), new Vector3(90, 0, 0));
            // A round rim, a face that is a little domed, so light runs over it, and a star on both sides.
            m.Of(Surface.Metal);
            m.Ring(new Vector3(0, 0.06f, 0), 0.315f, 0.058f, 16, 6, GoldEdge);
            m.Ball(new Vector3(0, 0.06f, 0), new Vector3(0.3f, 0.055f, 0.3f), 2, Gold);
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < 10; i++)
                {
                    Vector3 P(int n) { float a = n * Mathf.PI / 5f, r = n % 2 == 0 ? 0.19f : 0.085f; return new Vector3(Mathf.Sin(a) * r, 0.06f + 0.05f * k, Mathf.Cos(a) * r * k); }
                    m.Tri(new Vector3(0, 0.06f + 0.085f * k, 0), P(i), P(i + 1), C(0xFFE680, 110));
                }
            return m;
        }

        public static LowPolyMesh Orb()
        {
            var m = new LowPolyMesh();
            m.Ball(Vector3.zero, Vector3.one * 0.4f, 1, C(0xFF7A1A, 40));
            for (int i = 0; i < 6; i++)
            {
                m.Place(Vector3.zero, new Vector3(0, 0, i * 60f));
                m.Cone(new Vector3(0, 0.42f, 0), 0.15f, 0f, 0.3f, 4, C(0xFFD23A, 20));
            }
            return m;
        }

        /// <summary>A blue gem, worth several coins.</summary>
        public static LowPolyMesh Gem()
        {
            var m = new LowPolyMesh().Of(Surface.Metal);
            Color32 light = C(0x8FF0FF, 70), mid = C(0x2FB6F5, 90), deep = C(0x1673D6, 120);
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                Vector3 P(float r, float y, int k) { float a = k / (float)n * Mathf.PI * 2f; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
                Vector3 a0 = P(0.24f, 0.36f, i), a1 = P(0.24f, 0.36f, i + 1), b0 = P(0.42f, 0.14f, i), b1 = P(0.42f, 0.14f, i + 1);
                m.Tri(new Vector3(0, 0.36f, 0), a1, a0, light);
                m.Quad(b0, a0, a1, b1, i % 2 == 0 ? mid : light);
                m.Tri(new Vector3(0, -0.46f, 0), b0, b1, i % 2 == 0 ? deep : mid);
            }
            return m;
        }

        /// <summary>Half of a short piece of ice tunnel; k = 0 is the left half. The top stays open enough to see the rider.</summary>
        public static LowPolyMesh Rail(int k)
        {
            float half = Slidventure.Core.CourseGenerator.RailHalf, to = Slidventure.Core.Tuning.TunnelRail * (k == 0 ? 1f : -1f), out01 = k == 0 ? -1f : 1f;
            var m = new LowPolyMesh();
            Color32 a = C(0xA9E4FA), b = C(0x7CCBEF);
            for (int i = 0; i < 2; i++)
                m.Box(new Vector3(0, 0.75f + (i % 2) * 0.12f, half * (i - 0.5f)), new Vector3(0.6f, 1.6f + (i % 2) * 0.24f, half + 0.02f), i == 0 ? a : b, 0.8f);
            m.Box(new Vector3(0, 1.72f, 0), new Vector3(0.62f, 0.16f, half * 2f), Snow, 0.8f);
            m.Ball(new Vector3(0.42f * out01, 0f, 0f), new Vector3(0.5f, 0.55f, half * 0.95f), 1, Snow, 0.08f);
            // A rib that meets the other half in the middle.
            Vector2[] arch = { new Vector2(0, 1.7f), new Vector2(0.12f, 2.6f), new Vector2(0.55f, 3.3f), new Vector2(1f, 3.6f) };
            for (int i = 0; i + 1 < arch.Length; i++)
            {
                Vector3 p = new Vector3(arch[i].x * to, arch[i].y, -half + 0.2f), q = new Vector3(arch[i + 1].x * to, arch[i + 1].y, -half + 0.2f), d = q - p;
                m.Place((p + q) * 0.5f, new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
                m.Box(Vector3.zero, new Vector3(d.magnitude + 0.12f, 0.3f, 0.36f), i % 2 == 0 ? Purple : Yellow);
            }
            m.Place(Vector3.zero);
            return m;
        }

        /// <summary>A hole in the ice with broken pieces around it.</summary>
        public static LowPolyMesh IceHole()
        {
            var m = new LowPolyMesh();
            m.Cone(new Vector3(0, 0f, 0), 0.62f, 0.6f, 0.03f, 8, IceDeep, IceDark);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                m.Place(Quaternion.Euler(0, a, 0) * new Vector3(0, 0.1f, 0.62f), new Vector3(-38f + i % 3 * 14f, a, i * 9f % 20f - 10f));
                m.Box(Vector3.zero, new Vector3(0.52f, 0.12f, 0.4f), i % 2 == 0 ? C(0xC9F0FF) : Ice);
            }
            return m.Place(Vector3.zero);
        }

        public static LowPolyMesh Igloo()
        {
            var m = new LowPolyMesh();
            m.Ball(Vector3.zero, new Vector3(2.4f, 2.1f, 2.4f), 2, C(0xE6F2FF));
            for (int i = 0; i < 3; i++) m.Cone(new Vector3(0, 0.45f + i * 0.6f, 0), 2.38f - i * 0.28f, 2.32f - i * 0.3f, 0.07f, 14, C(0xB4D4F2), C(0xB4D4F2));
            m.Box(new Vector3(0, 0.55f, -2.4f), new Vector3(1.7f, 1.6f, 1.2f), Snow, 0.85f);
            m.Box(new Vector3(0, 0.5f, -3.01f), new Vector3(1f, 1.1f, 0.06f), C(0xFFD35C, 20), 0.75f);
            return m;
        }

        /// <summary>A ski lift post. The cable hangs at the ends of the arm.</summary>
        public static LowPolyMesh LiftPost()
        {
            var m = new LowPolyMesh();
            m.Cone(new Vector3(0, -2f, 0), 0.34f, 0.2f, LiftHeight + 2f, 7, RockDark);
            m.Box(new Vector3(0, LiftHeight, 0), new Vector3(3.4f, 0.26f, 0.4f), Red);
            for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(1.6f * k, LiftHeight - 0.16f, 0), new Vector3(0.2f, 0.3f, 1.1f), Navy);
            m.Ball(new Vector3(0, LiftHeight + 0.2f, 0), new Vector3(0.5f, 0.2f, 0.4f), 1, Snow);
            return m;
        }

        public const float LiftHeight = 8.5f;

        public static LowPolyMesh Gondola(int hue)
        {
            var c = hue == 0 ? Red : hue == 1 ? Yellow : Purple;
            var m = new LowPolyMesh();
            m.Box(new Vector3(0, -0.6f, 0), new Vector3(0.08f, 1.2f, 0.08f), Navy);
            m.Box(new Vector3(0, -2f, 0), new Vector3(1.35f, 1.5f, 1.7f), c, 0.85f);
            m.Box(new Vector3(0, -1.85f, 0), new Vector3(1.38f, 0.6f, 1.4f), C(0x9FE6FA, 120), 0.95f);
            m.Box(new Vector3(0, -1.22f, 0), new Vector3(1.3f, 0.14f, 1.6f), Snow, 0.9f);
            return m;
        }

        /// <summary>A gate across the slope, high enough for a flying rider.</summary>
        public static LowPolyMesh MilestoneGate()
        {
            var m = new LowPolyMesh();
            for (int k = -1; k <= 1; k += 2)
            {
                for (int i = 0; i < 6; i++) m.Cone(new Vector3(5.5f * k, -0.5f + i * 1.25f, 0), 0.24f, 0.24f, 1.25f, 10, i % 2 == 0 ? Red : White);
                m.Ball(new Vector3(5.5f * k, 7.25f, 0), Vector3.one * 0.42f, 2, Yellow);
            }
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float w = 11f / n, x = -5.5f + w * (i + 0.5f), drop = 0.35f * (1f - Mathf.Pow(x / 5.5f, 2f));
                for (int r = 0; r < 2; r++) m.Box(new Vector3(x, 6.3f - drop + r * 0.46f, 0), new Vector3(w, 0.46f, 0.08f), (i + r) % 2 == 0 ? Red : White);
            }
            return m;
        }

        public static LowPolyMesh BestFlag()
        {
            var m = new LowPolyMesh();
            for (int k = -1; k <= 1; k += 2)
                m.Cone(new Vector3(5.4f * k, -0.3f, 0), 0.14f, 0.1f, 5.2f, 6, White);
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float w = 10.6f / n, x = -5.3f + w * i;
                for (int r = 0; r < 2; r++)
                    m.Box(new Vector3(x + w * 0.5f, 4.2f + r * 0.5f, 0), new Vector3(w, 0.5f, 0.08f), (i + r) % 2 == 0 ? Purple : Yellow);
            }
            return m;
        }

        /// <summary>A far mountain with a snowy top.</summary>
        public static LowPolyMesh Mountain(int seed)
        {
            const int around = 44, rings = 15;
            var m = new LowPolyMesh();
            float off = seed * 7.31f + 20f;
            var p = new Vector3[rings + 1, around];
            for (int r = 0; r <= rings; r++)
                for (int i = 0; i < around; i++)
                {
                    float a = i / (float)around * Mathf.PI * 2f, k = 1f - r / (float)rings, x = Mathf.Cos(a) * k, z = Mathf.Sin(a) * k;
                    // Sharp ridges that run down from the top, with smaller ones on their sides.
                    float ridge = 0f, strong = 0.5f, size = 1.7f;
                    for (int o = 0; o < 4; o++, strong *= 0.5f, size *= 2.1f)
                        ridge += strong * (1f - Mathf.Abs(Mathf.PerlinNoise(x * size + off, z * size + off * 1.7f) * 2f - 1f));
                    float spur = Mathf.Abs(Mathf.Sin(a * 2.5f + off + k * 2f)) * 0.22f * k * (1f - k) * 4f;
                    float h = Mathf.Pow(1f - k, 1.02f) * (0.5f + 0.62f * ridge) + ridge * 0.34f * k * (1f - k * 0.7f) - spur;
                    p[r, i] = new Vector3(x + 0.05f * Mathf.Sin(off + r), h, z);
                }
            m.Skin = Surface.Rock;
            Color32 rock = C(0x6F7F9C), low = C(0x7E93A8), snow = C(0xF7FAFF);
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < around; i++)
                {
                    int j = (i + 1) % around;
                    if (((r + i) & 1) == 0) { Side(p[r, i], p[r + 1, i], p[r + 1, j]); Side(p[r, i], p[r + 1, j], p[r, j]); }
                    else { Side(p[r, i], p[r + 1, i], p[r, j]); Side(p[r, j], p[r + 1, i], p[r + 1, j]); }
                }
            m.Smooth(0, 50f);
            for (int i = 0; i < m.Verts.Count; i++)
            {
                // Snow stays where it is high and not too steep.
                Vector3 v = m.Verts[i], n = m.Normals[i];
                float lies = Mathf.InverseLerp(0.42f, 0.62f, n.y + (v.y - 0.5f) * 0.9f) * Mathf.InverseLerp(0.12f, 0.36f, v.y);
                m.Colors[i] = Color32.Lerp(Color32.Lerp(low, rock, v.y * 2f), snow, lies);
                m.Skins[i] = new Vector4(v.x * 16f, v.y * 16f, v.z * 16f, (float)Surface.Rock);
            }
            return m;

            void Side(Vector3 a, Vector3 b, Vector3 c) { if ((b - a).sqrMagnitude > 1e-8f && (c - b).sqrMagnitude > 1e-8f && (c - a).sqrMagnitude > 1e-8f) m.Tri(a, b, c, rock); }
        }

        /// <summary>A small mountain cabin with lit windows.</summary>
        public static LowPolyMesh Cabin(bool snowy = true)
        {
            Color32 roof = snowy ? Snow : C(0x9A4A3A), roofShade = snowy ? SnowShade : C(0x8A4234);
            var m = new LowPolyMesh();
            m.Box(new Vector3(0, 0.75f, 0), new Vector3(3.2f, 3f, 2.8f), WoodDark);
            m.Of(Surface.Brick).Box(new Vector3(0, -0.2f, 0), new Vector3(3.6f, 0.8f, 3.2f), C(0x8C8A88)).Of(null);
            // Walls of round logs that cross at the corners.
            for (int i = 0; i < 6; i++)
            {
                float y = 0.36f + i * 0.33f;
                for (int k = -1; k <= 1; k += 2)
                {
                    m.Place(new Vector3(-1.95f, y, 1.42f * k), new Vector3(0, 0, -90)).Cone(Vector3.zero, 0.18f, 0.18f, 3.9f, 7, i % 2 == 0 ? Wood : C(0x9A5E34), WoodLight);
                    m.Place(new Vector3(1.62f * k, y + 0.16f, -1.75f), new Vector3(90, 0, 0)).Cone(Vector3.zero, 0.18f, 0.18f, 3.5f, 7, i % 2 == 0 ? C(0x9A5E34) : Wood, WoodLight);
                }
            }
            m.Place(Vector3.zero);
            Vector3 a = new Vector3(-2.35f, 2.1f, -2f), b = new Vector3(0, 4f, -2f), c = new Vector3(2.35f, 2.1f, -2f), z = new Vector3(0, 0, 4f), t = Vector3.up * (snowy ? 0.34f : 0.16f);
            m.Skin = snowy ? Surface.Snow : Surface.Roof;
            m.Quad(a + t, a + z + t, b + z + t, b + t, roof);
            m.Quad(b + t, b + z + t, c + z + t, c + t, roofShade);
            m.Quad(a, a + t, b + t, b, roofShade); m.Quad(b, b + t, c + t, c, roofShade);
            m.Quad(b + z, b + z + t, a + z + t, a + z, roofShade); m.Quad(c + z, c + z + t, b + z + t, b + z, roofShade);
            m.Quad(a + z, a + z + t, a + t, a, roofShade); m.Quad(c, c + t, c + z + t, c + z, roofShade);
            m.Skin = null;
            m.Tri(a + Vector3.forward * 0.45f, b + Vector3.forward * 0.45f, c + Vector3.forward * 0.45f, Wood);
            m.Tri(c + z * 0.88f, b + z * 0.88f, a + z * 0.88f, Wood);
            m.Quad(c, c + z, b + z, b, WoodDark); m.Quad(b, b + z, a + z, a, WoodDark);
            m.Of(Surface.Brick).Box(new Vector3(1.1f, 3.6f, 0.6f), new Vector3(0.6f, 1.8f, 0.6f), C(0x96604E)).Of(null);
            m.Box(new Vector3(1.1f, 4.55f, 0.6f), new Vector3(0.76f, 0.2f, 0.76f), snowy ? Snow : RockDark);
            var glow = C(0xFFC861, 25);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(1.02f * k, 1.25f, -1.6f), new Vector3(0.86f, 0.86f, 0.08f), WoodLight);
                m.Box(new Vector3(1.02f * k, 1.25f, -1.63f), new Vector3(0.66f, 0.66f, 0.08f), glow);
                m.Box(new Vector3(1.02f * k, 1.25f, -1.67f), new Vector3(0.05f, 0.7f, 0.05f), WoodLight); m.Box(new Vector3(1.02f * k, 1.25f, -1.67f), new Vector3(0.7f, 0.05f, 0.05f), WoodLight);
                m.Box(new Vector3(1.8f * k, 1.25f, 0), new Vector3(0.06f, 0.8f, 1f), WoodLight); m.Box(new Vector3(1.83f * k, 1.25f, 0), new Vector3(0.06f, 0.62f, 0.8f), glow);
            }
            m.Box(new Vector3(0, 0.95f, -1.6f), new Vector3(0.92f, 1.75f, 0.08f), WoodLight); m.Of(Surface.Wood).Box(new Vector3(0, 0.92f, -1.64f), new Vector3(0.74f, 1.6f, 0.08f), C(0x9C3B30)).Of(null);
            m.Ball(new Vector3(0.24f, 0.92f, -1.7f), Vector3.one * 0.045f, 1, Gold);
            return m;
        }
    }
}
