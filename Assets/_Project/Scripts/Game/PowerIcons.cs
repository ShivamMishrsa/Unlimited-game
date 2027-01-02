using System.Collections.Generic;
using System.Threading.Tasks;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>One simple drawing for each power-up and button. The same shapes make the screen icons and the 3D models.</summary>
    public static class PowerIcons
    {
        /// <summary>A convex shape inside the square from -1 to 1.</summary>
        struct Shape { public Vector2[] P; public Color32 C; }

        static readonly Color32 White = Models.White, Dark = Models.C(0x17335E), Hot = Models.C(0xFFB020), Red = Models.Red;

        static readonly Color32[] Colors =
        {
            Models.C(0xE8413C), Models.C(0x2F7FF0), Models.C(0xFF7A1F), Models.C(0xE9A400),
            Models.C(0x2FAE55), Models.C(0x8A5BE8), Models.C(0x0FA3A8), Models.C(0x35B7F2)
        };
        public static readonly string[] Names = { "Magnet!", "Shield!", "Rocket!", "Double score!", "Giant!", "Ghost!", "Slow motion!", "Freeze!" };

        public static Color32 ColorOf(PowerKind kind) => Colors[(int)kind];

        static Shape S(Color32 c, params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return new Shape { P = p, C = c };
        }

        static Shape Box(Color32 c, float x0, float y0, float x1, float y1) => S(c, x0, y0, x0, y1, x1, y1, x1, y0);

        static Shape Disc(Color32 c, float x, float y, float r, int n = 14, float from = 0f, float to = 360f)
        {
            var p = new Vector2[n];
            float end = to - from >= 360f ? n : n - 1;
            for (int i = 0; i < n; i++) { float a = Mathf.Lerp(from, to, i / end) * Mathf.Deg2Rad; p[i] = new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r); }
            return new Shape { P = p, C = c };
        }

        static Shape Bar(Color32 c, Vector2 a, Vector2 b, float half)
        {
            Vector2 n = (b - a).normalized; n = new Vector2(-n.y, n.x) * half;
            return new Shape { P = new[] { a + n, b + n, b - n, a - n }, C = c };
        }

        static Vector2 Polar(float degrees, float r) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * r;

        static List<Shape> Draw(PowerKind kind)
        {
            var l = new List<Shape>();
            switch (kind)
            {
                case PowerKind.Magnet:
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 a = Polar(180f + i * 22.5f, 1f), b = Polar(180f + (i + 1) * 22.5f, 1f), y = new Vector2(0, -0.05f);
                        l.Add(new Shape { P = new[] { a * 0.75f + y, b * 0.75f + y, b * 0.33f + y, a * 0.33f + y }, C = White });
                    }
                    for (int k = -1; k <= 1; k += 2)
                    {
                        l.Add(Box(White, 0.54f * k - 0.21f, -0.06f, 0.54f * k + 0.21f, 0.4f));
                        l.Add(Box(Dark, 0.54f * k - 0.21f, 0.4f, 0.54f * k + 0.21f, 0.72f));
                    }
                    break;
                case PowerKind.Shield:
                    l.Add(S(White, -0.66f, 0.52f, 0f, 0.8f, 0.66f, 0.52f, 0.6f, -0.15f, 0f, -0.85f, -0.6f, -0.15f));
                    l.Add(S(Models.C(0x8FC0FF), 0f, 0.58f, 0.48f, 0.38f, 0.43f, -0.1f, 0f, -0.58f));
                    break;
                case PowerKind.Rocket:
                    l.Add(S(Hot, -0.2f, -0.45f, 0.2f, -0.45f, 0f, -0.95f));
                    l.Add(S(Red, 0.2f, 0f, 0.68f, -0.6f, 0.2f, -0.45f));
                    l.Add(S(Red, -0.2f, 0f, -0.2f, -0.45f, -0.68f, -0.6f));
                    l.Add(S(White, 0f, 0.92f, 0.3f, 0.4f, 0.32f, -0.1f, 0.24f, -0.5f, -0.24f, -0.5f, -0.32f, -0.1f, -0.3f, 0.4f));
                    l.Add(Disc(Dark, 0f, 0.22f, 0.16f, 10));
                    break;
                case PowerKind.DoubleScore:
                    l.Add(Bar(White, new Vector2(-0.75f, 0.2f), new Vector2(-0.2f, -0.5f), 0.12f));
                    l.Add(Bar(White, new Vector2(-0.75f, -0.5f), new Vector2(-0.2f, 0.2f), 0.12f));
                    l.Add(Box(White, 0.02f, 0.42f, 0.72f, 0.66f));
                    l.Add(Box(White, 0.48f, 0f, 0.72f, 0.5f));
                    l.Add(Box(White, 0.02f, -0.1f, 0.72f, 0.14f));
                    l.Add(Box(White, 0.02f, -0.55f, 0.26f, 0f));
                    l.Add(Box(White, 0.02f, -0.66f, 0.72f, -0.42f));
                    break;
                case PowerKind.Giant:
                    l.Add(S(White, 0f, 0.88f, 0.7f, 0.12f, -0.7f, 0.12f));
                    l.Add(Box(White, -0.28f, -0.32f, 0.28f, 0.14f));
                    l.Add(Box(White, -0.28f, -0.78f, 0.28f, -0.48f));
                    break;
                case PowerKind.Ghost:
                    l.Add(Disc(White, 0f, 0.15f, 0.62f, 12, 0f, 180f));
                    l.Add(Box(White, -0.62f, -0.45f, 0.62f, 0.16f));
                    for (int i = -1; i <= 1; i++) l.Add(S(White, 0.41f * i - 0.21f, -0.44f, 0.41f * i + 0.21f, -0.44f, 0.41f * i, -0.82f));
                    l.Add(Disc(Dark, -0.23f, 0.16f, 0.13f, 8));
                    l.Add(Disc(Dark, 0.23f, 0.16f, 0.13f, 8));
                    break;
                case PowerKind.SlowMotion:
                    l.Add(S(White, -0.48f, 0.62f, 0.48f, 0.62f, 0.06f, 0f, -0.06f, 0f));
                    l.Add(S(White, -0.06f, 0f, 0.06f, 0f, 0.48f, -0.62f, -0.48f, -0.62f));
                    l.Add(S(Hot, -0.32f, -0.56f, 0f, -0.22f, 0.32f, -0.56f));
                    l.Add(S(Hot, -0.22f, 0.34f, 0.22f, 0.34f, 0f, 0.04f));
                    l.Add(Box(Dark, -0.62f, 0.6f, 0.62f, 0.78f));
                    l.Add(Box(Dark, -0.62f, -0.78f, 0.62f, -0.6f));
                    break;
                default:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = 90f + i * 60f;
                        l.Add(Bar(White, Vector2.zero, Polar(a, 0.85f), 0.08f));
                        for (int k = -1; k <= 1; k += 2) l.Add(Bar(White, Polar(a, 0.48f), Polar(a, 0.48f) + Polar(a + 50f * k, 0.3f), 0.065f));
                    }
                    break;
            }
            return l;
        }

        /// <summary>Drawings for buttons: gear, pause, home, again, play.</summary>
        static List<Shape> DrawButton(string name)
        {
            var l = new List<Shape>();
            switch (name)
            {
                case "gear":
                    for (int i = 0; i < 8; i++) l.Add(Bar(White, Polar(i * 45f, 0.4f), Polar(i * 45f, 0.85f), 0.17f));
                    l.Add(Disc(White, 0, 0, 0.62f, 20));
                    l.Add(Disc(Dark, 0, 0, 0.27f, 16));
                    break;
                case "pause": l.Add(Box(White, -0.5f, -0.62f, -0.14f, 0.62f)); l.Add(Box(White, 0.14f, -0.62f, 0.5f, 0.62f)); break;
                case "play": l.Add(S(White, 0.8f, 0f, -0.55f, 0.82f, -0.55f, -0.82f)); break;
                case "rider":
                    l.Add(S(White, -0.8f, -0.85f, -0.72f, -0.4f, -0.4f, -0.08f, 0.4f, -0.08f, 0.72f, -0.4f, 0.8f, -0.85f));
                    l.Add(Disc(White, 0f, 0.4f, 0.46f));
                    l.Add(Box(Dark, -0.44f, 0.3f, 0.44f, 0.56f));
                    break;
                case "cup":
                    l.Add(Disc(Gold, -0.52f, 0.42f, 0.32f)); l.Add(Disc(Gold, 0.52f, 0.42f, 0.32f));
                    l.Add(Disc(Dark, -0.56f, 0.42f, 0.16f)); l.Add(Disc(Dark, 0.56f, 0.42f, 0.16f));
                    l.Add(S(Gold, -0.56f, 0.86f, 0.56f, 0.86f, 0.5f, 0.1f, 0.14f, -0.24f, -0.14f, -0.24f, -0.5f, 0.1f));
                    l.Add(Box(Gold, -0.1f, -0.6f, 0.1f, -0.2f)); l.Add(Box(Gold, -0.46f, -0.86f, 0.46f, -0.58f));
                    break;
                case "home":
                    l.Add(S(White, 0f, 0.8f, 0.85f, 0.02f, -0.85f, 0.02f));
                    l.Add(Box(White, -0.58f, -0.7f, 0.58f, 0.04f));
                    l.Add(Box(Dark, -0.17f, -0.7f, 0.17f, -0.16f));
                    break;
                case "back":
                    l.Add(S(White, -0.85f, 0f, -0.1f, 0.68f, -0.1f, -0.68f));
                    l.Add(Box(White, -0.12f, -0.24f, 0.8f, 0.24f));
                    break;
                case "left": l.Add(S(White, -0.6f, 0f, 0.42f, 0.78f, 0.42f, -0.78f)); break;
                case "right": l.Add(S(White, 0.6f, 0f, -0.42f, 0.78f, -0.42f, -0.78f)); break;
                case "tick":
                    l.Add(Bar(White, new Vector2(-0.72f, 0.02f), new Vector2(-0.12f, -0.56f), 0.17f));
                    l.Add(Bar(White, new Vector2(-0.24f, -0.56f), new Vector2(0.74f, 0.56f), 0.17f));
                    break;
                case "shop":
                    // A bag with a handle.
                    for (int i = 0; i < 6; i++) l.Add(Bar(White, new Vector2(0, 0.3f) + Polar(i * 30f, 0.38f), new Vector2(0, 0.3f) + Polar((i + 1) * 30f, 0.38f), 0.08f));
                    l.Add(S(White, -0.68f, 0.34f, 0.68f, 0.34f, 0.8f, -0.8f, -0.8f, -0.8f));
                    l.Add(Disc(Hot, 0f, -0.24f, 0.3f));
                    break;
                case "list":
                    l.Add(Box(White, -0.68f, -0.85f, 0.68f, 0.85f));
                    for (int i = 0; i < 3; i++)
                    {
                        l.Add(Disc(i < 2 ? Models.C(0x2FAE55) : Hot, -0.4f, 0.5f - i * 0.5f, 0.15f, 10));
                        l.Add(Box(Dark, -0.12f, 0.43f - i * 0.5f, 0.5f, 0.57f - i * 0.5f));
                    }
                    break;
                // The big powers, in the order of CharacterKind.
                case "big0": return Draw(PowerKind.Shield);
                case "big1":
                    for (int i = 0; i < 5; i++) l.Add(new Shape { P = new[] { Vector2.zero, Polar(90f + i * 72f - 36f, 0.4f), Polar(90f + i * 72f, 0.95f), Polar(90f + i * 72f + 36f, 0.4f) }, C = White });
                    break;
                case "big2":
                    for (int i = 0; i < 3; i++) l.Add(Disc(i == 0 ? Hot : i == 1 ? Models.C(0x8FC0FF) : White, Polar(90f + i * 120f, 0.5f).x, Polar(90f + i * 120f, 0.5f).y, 0.38f, 18));
                    break;
                case "big3":
                    l.Add(Disc(Dark, 0f, 0f, 0.86f, 24)); l.Add(Disc(White, 0f, 0f, 0.72f, 24));
                    l.Add(S(Hot, 0f, 0.48f, 0.4f, 0f, 0f, -0.48f, -0.4f, 0f));
                    break;
                case "big4":
                    // Three lines of speed and an arrow.
                    for (int i = -1; i <= 1; i++) l.Add(Box(White, i == 0 ? -0.9f : -0.6f, i * 0.45f - 0.1f, 0.2f, i * 0.45f + 0.1f));
                    l.Add(S(White, 0.92f, 0f, 0.1f, 0.78f, 0.1f, -0.78f));
                    break;
                case "big5": l.Add(S(White, 0.3f, 0.95f, -0.55f, -0.1f, 0.12f, -0.1f)); l.Add(S(White, -0.3f, -0.95f, 0.55f, 0.12f, -0.12f, 0.12f)); break;
                case "big6": return Draw(PowerKind.Freeze);
                case "big7":
                    l.Add(S(White, -0.85f, -0.35f, -0.5f, 0.3f, 0.1f, 0.68f, 0.85f, 0.75f, 0.7f, 0.05f, 0.25f, -0.45f, -0.4f, -0.62f));
                    l.Add(Bar(Models.C(0x2FAE55), new Vector2(-0.9f, -0.75f), new Vector2(0.6f, 0.5f), 0.06f));
                    break;
                case "gift":
                    l.Add(Box(White, -0.7f, -0.82f, 0.7f, 0.1f));
                    l.Add(Box(White, -0.84f, 0.16f, 0.84f, 0.46f));
                    l.Add(Box(Red, -0.14f, -0.82f, 0.14f, 0.46f));
                    l.Add(S(Red, 0f, 0.46f, -0.5f, 0.9f, -0.62f, 0.56f));
                    l.Add(S(Red, 0f, 0.46f, 0.62f, 0.56f, 0.5f, 0.9f));
                    break;
            }
            return l;
        }

        // Many screens use the same icon: it is drawn only once.
        static readonly Color32 Gold = Models.C(0xFFCC29);
        static readonly Dictionary<string, Sprite> _made = new Dictionary<string, Sprite>();
        public static Sprite ToSprite(PowerKind kind) => _made.TryGetValue("power " + kind, out var s) && s != null ? s : _made["power " + kind] = ToSprite(Draw(kind));
        public static Sprite ButtonSprite(string name) => _made.TryGetValue(name, out var s) && s != null ? s : _made[name] = ToSprite(DrawButton(name));

        static Sprite ToSprite(List<Shape> shapes)
        {
            const int size = 96, sub = 3;
            var px = new Color32[size * size];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int k = 0; k < sub * sub; k++)
                    {
                        var p = new Vector2((x + (k % sub + 0.5f) / sub) / size * 2f - 1f, (y + (k / sub + 0.5f) / sub) / size * 2f - 1f);
                        for (int i = shapes.Count - 1; i >= 0; i--)
                            if (Inside(shapes[i].P, p)) { var c = shapes[i].C; r += c.r; g += c.g; b += c.b; a++; break; }
                    }
                    if (a > 0f) px[y * size + x] = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / (sub * sub) * 255f));
                    else px[y * size + x] = new Color32(255, 255, 255, 0);
                }
            });
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        }

        static bool Inside(Vector2[] p, Vector2 q)
        {
            bool plus = false, minus = false;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Length];
                float side = (b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x);
                if (side > 0f) plus = true; else if (side < 0f) minus = true;
                if (plus && minus) return false;
            }
            return true;
        }

        /// <summary>Flat drawing in the air, facing the rider.</summary>
        static void Add(LowPolyMesh m, PowerKind kind, float scale, float z)
        {
            var shapes = Draw(kind);
            for (int n = 0; n < shapes.Count; n++)
            {
                var p = shapes[n].P;
                float area = 0f, layer = z - n * 0.004f;
                for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; area += p[i].x * q.y - q.x * p[i].y; }
                var c = shapes[n].C; c.a = 60;
                for (int i = 1; i + 1 < p.Length; i++)
                {
                    Vector3 a = At(p[0]), b = At(p[i]), d = At(p[i + 1]);
                    if (area < 0f) m.Tri(a, b, d, c); else m.Tri(a, d, b, c);
                }
                Vector3 At(Vector2 v) => new Vector3(v.x * scale, v.y * scale, layer);
            }
        }

        /// <summary>A big bright medal with the icon on both sides.</summary>
        public static LowPolyMesh Pickup(PowerKind kind)
        {
            var m = new LowPolyMesh();
            var c = ColorOf(kind);
            Color32 face = new Color32(c.r, c.g, c.b, 110);
            m.Place(new Vector3(0, 0, -0.1f), new Vector3(90, 0, 0));
            m.Cone(Vector3.zero, 0.74f, 0.74f, 0.2f, 18, Models.C(0xFFFFFF, 120), Models.C(0xFFFFFF, 120));
            m.Cone(new Vector3(0, -0.02f, 0), 0.64f, 0.64f, 0.24f, 18, face, face);
            m.Place(Vector3.zero);
            Add(m, kind, 0.5f, -0.135f);
            m.Place(Vector3.zero, new Vector3(0, 180, 0));
            Add(m, kind, 0.5f, -0.135f);
            return m;
        }

        /// <summary>The icon alone, for things carried by the rider.</summary>
        public static LowPolyMesh Badge(PowerKind kind, float scale)
        {
            var m = new LowPolyMesh();
            Add(m, kind, scale, -0.03f);
            m.Place(Vector3.zero, new Vector3(0, 180, 0));
            Add(m, kind, scale, -0.03f);
            return m;
        }
    }
}
