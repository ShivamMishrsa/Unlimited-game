using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>
    /// The special rides of the shop. The origin is where the ride touches the ground and +z is forward.
    /// The rider kneels at a height of 0.3 on the sleds, sits in the hole of the tubes and holds the bar of the kites.
    /// </summary>
    public static class RideModels
    {
        static readonly Vector2 Same = Vector2.one;
        static readonly Color32 Steel = C(0xB9C4D0), Dark = C(0x23262E), White = C(0xF6F7F9), EyeBlack = C(0x14100E), Glow = C(0xFFF3B0, 0), Flame = C(0xFF9A20, 0);

        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
        static Vector4 V(float x, float y, float z, float thick) => new Vector4(x, y, z, thick);
        static LowPolyMesh New => new LowPolyMesh().Of(Surface.Plain);

        /// <param name="number">Counted from the first special one.</param>
        public static LowPolyMesh Of(RideKind ride, int number)
        {
            switch (ride)
            {
                case RideKind.Sled: return number == 0 ? RaceSled() : number == 1 ? SnowScooter() : number == 2 ? DragonSled() : RocketSled();
                case RideKind.Tube: return number == 0 ? Duck() : number == 1 ? Donut() : Shark();
                default: return number == 0 ? EagleWings() : number == 1 ? PaperPlane() : DragonWings();
            }
        }

        /// <summary>Tubes with a face must not spin.</summary>
        public static bool HasFace(int tube) => tube == Skins.Colours || tube == Skins.Colours + 2;

        static void Eye(LowPolyMesh m, Vector3 at, float size)
        {
            m.Ball(at, Vector3.one * size, 2, White);
            var way = new Vector3(Mathf.Sign(at.x) * 0.45f, 0.15f, 0.85f).normalized;
            m.Ball(at + way * (size * 0.5f), Vector3.one * (size * 0.62f), 2, EyeBlack);
            m.Ball(at + way * size + Vector3.up * (size * 0.3f), Vector3.one * (size * 0.2f), 1, C(0xFFFFFF, 30));
        }

        static void Bow(LowPolyMesh m, Color32 color, float y = 0.46f, float z = 0.72f) =>
            m.Tube(color, 10, Same, V(-0.33f, y, z, 0.034f), V(0, y, z, 0.034f), V(0.33f, y, z, 0.034f));

        // ---- Sleds ----

        static LowPolyMesh RaceSled()
        {
            var m = New;
            Color32 red = C(0xD8202C), dark = C(0x9C1420);
            // A flat, pointed body with a white stripe.
            m.Tube(red, 14, new Vector2(1f, 0.36f), V(0, 0.2f, -0.72f, 0.3f), V(0, 0.2f, -0.3f, 0.36f), V(0, 0.2f, 0.25f, 0.34f), V(0, 0.2f, 0.72f, 0.24f), V(0, 0.17f, 1.05f, 0.1f));
            m.Tube(White, 10, new Vector2(1f, 0.5f), V(0, 0.285f, -0.66f, 0.075f), V(0, 0.3f, -0.2f, 0.08f), V(0, 0.295f, 0.3f, 0.08f), V(0, 0.255f, 0.74f, 0.07f), V(0, 0.19f, 1.06f, 0.04f));
            for (int k = -1; k <= 1; k += 2)
            {
                // Low side walls, a fin at the back and steel runners.
                m.Tube(dark, 10, Same, V(0.34f * k, 0.27f, -0.68f, 0.05f), V(0.36f * k, 0.3f, -0.1f, 0.055f), V(0.3f * k, 0.28f, 0.5f, 0.045f), V(0.16f * k, 0.24f, 0.88f, 0.03f));
                m.Place(new Vector3(0.31f * k, 0.44f, -0.68f), new Vector3(-24f, 0, -10f * k)).Box(Vector3.zero, new Vector3(0.045f, 0.32f, 0.26f), White, 0.7f);
                m.Place(Vector3.zero);
                m.Tube(Steel, 8, new Vector2(0.6f, 1f), V(0.27f * k, 0.035f, -0.7f, 0.035f), V(0.27f * k, 0.03f, 0.3f, 0.035f), V(0.26f * k, 0.06f, 0.72f, 0.035f), V(0.24f * k, 0.18f, 0.92f, 0.03f));
                for (int i = 0; i < 2; i++) m.Tube(Steel, 6, Same, V(0.27f * k, 0.04f, -0.4f + i * 0.8f, 0.026f), V(0.24f * k, 0.2f, -0.4f + i * 0.8f, 0.026f));
                m.Tube(Steel, 6, Same, V(0.24f * k, 0.27f, 0.62f, 0.024f), V(0.26f * k, 0.46f, 0.72f, 0.024f));
            }
            Bow(m, Dark);
            return m;
        }

        static LowPolyMesh SnowScooter()
        {
            var m = New;
            Color32 blue = C(0x1677E0), yellow = C(0xFFC21A);
            // The belt at the back.
            m.Box(new Vector3(0, 0.13f, -0.34f), new Vector3(0.36f, 0.22f, 0.94f), Dark);
            for (int i = 0; i < 7; i++) m.Box(new Vector3(0, 0.035f, -0.74f + i * 0.13f), new Vector3(0.39f, 0.05f, 0.05f), C(0x3A3F4A));
            m.Box(new Vector3(0, 0.27f, -0.36f), new Vector3(0.5f, 0.08f, 0.94f), Dark);
            // The front with its lamp, window and skis.
            m.Tube(blue, 14, new Vector2(1f, 0.62f), V(0, 0.27f, -0.05f, 0.24f), V(0, 0.31f, 0.3f, 0.31f), V(0, 0.3f, 0.66f, 0.27f), V(0, 0.24f, 0.92f, 0.14f));
            m.Tube(yellow, 8, new Vector2(1f, 0.4f), V(0, 0.45f, 0.2f, 0.07f), V(0, 0.495f, 0.42f, 0.08f), V(0, 0.455f, 0.7f, 0.07f), V(0, 0.36f, 0.93f, 0.05f));
            m.Ball(new Vector3(0, 0.3f, 1.0f), new Vector3(0.1f, 0.075f, 0.06f), 2, Glow);
            m.Place(new Vector3(0, 0.55f, 0.6f), new Vector3(-38f, 0, 0)).Box(Vector3.zero, new Vector3(0.4f, 0.24f, 0.02f), C(0x9FE4FF, 190), 0.8f).Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Tube(yellow, 8, new Vector2(1f, 0.35f), V(0.4f * k, 0.03f, 0.1f, 0.07f), V(0.4f * k, 0.03f, 0.75f, 0.075f), V(0.4f * k, 0.1f, 1.05f, 0.065f), V(0.4f * k, 0.24f, 1.18f, 0.045f));
                m.Tube(Steel, 6, Same, V(0.4f * k, 0.05f, 0.56f, 0.03f), V(0.22f * k, 0.28f, 0.52f, 0.03f));
                m.Tube(blue, 8, new Vector2(0.4f, 1f), V(0.29f * k, 0.2f, -0.7f, 0.09f), V(0.31f * k, 0.2f, -0.2f, 0.1f), V(0.3f * k, 0.22f, 0.2f, 0.09f));
                m.Tube(Dark, 8, Same, V(0.18f * k, 0.46f, 0.7f, 0.036f), V(0.34f * k, 0.47f, 0.7f, 0.036f));
                m.Ball(new Vector3(0.17f * k, 0.28f, -0.84f), new Vector3(0.05f, 0.035f, 0.02f), 1, C(0xFF3B30, 10));
            }
            Bow(m, Steel, 0.46f, 0.7f);
            return m;
        }

        static LowPolyMesh DragonSled()
        {
            var m = New;
            Color32 green = C(0x1FA055), deep = C(0x137040), belly = C(0xF4D98A), gold = C(0xFFB91A);
            m.Tube(green, 14, new Vector2(1f, 0.42f), V(0, 0.19f, -0.75f, 0.26f), V(0, 0.19f, -0.3f, 0.36f), V(0, 0.19f, 0.3f, 0.34f), V(0, 0.2f, 0.7f, 0.24f));
            // The neck and the head look ahead over the handlebar.
            m.Tube(green, 12, Same, V(0, 0.2f, 0.6f, 0.19f), V(0, 0.24f, 0.9f, 0.16f), V(0, 0.42f, 1.08f, 0.13f), V(0, 0.62f, 1.1f, 0.12f));
            m.Tube(belly, 10, Same, V(0, 0.14f, 0.74f, 0.14f), V(0, 0.2f, 0.98f, 0.12f), V(0, 0.4f, 1.14f, 0.1f), V(0, 0.56f, 1.16f, 0.08f));
            m.Ball(new Vector3(0, 0.7f, 1.14f), new Vector3(0.17f, 0.15f, 0.18f), 3, green);
            m.Ball(new Vector3(0, 0.655f, 1.34f), new Vector3(0.12f, 0.085f, 0.16f), 3, green);
            m.Ball(new Vector3(0, 0.6f, 1.31f), new Vector3(0.1f, 0.045f, 0.14f), 2, belly);
            m.Tube(green, 10, Same, V(0, 0.2f, -0.7f, 0.2f), V(0, 0.22f, -0.95f, 0.13f), V(0.06f, 0.36f, -1.16f, 0.08f), V(0.02f, 0.56f, -1.24f, 0.045f));
            m.Place(new Vector3(0.02f, 0.62f, -1.24f), new Vector3(0, 0, 45f)).Box(Vector3.zero, new Vector3(0.17f, 0.17f, 0.05f), gold).Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
            {
                Eye(m, new Vector3(0.115f * k, 0.755f, 1.24f), 0.055f);
                m.Ball(new Vector3(0.05f * k, 0.705f, 1.475f), Vector3.one * 0.02f, 1, deep);
                m.Tube(gold, 8, Same, V(0.09f * k, 0.8f, 1.08f, 0.045f), V(0.13f * k, 0.92f, 1.0f, 0.032f), V(0.14f * k, 1.0f, 0.88f, 0.012f));
                // Small wings, and runners like claws.
                Vector3 root = new Vector3(0.32f * k, 0.3f, 0.35f), top = new Vector3(0.62f * k, 0.62f, 0.12f);
                m.Sheet(root, top, new Vector3(0.62f * k, 0.36f, -0.1f), gold);
                m.Sheet(root, new Vector3(0.62f * k, 0.36f, -0.1f), new Vector3(0.36f * k, 0.26f, -0.16f), C(0xF08A1C));
                m.Tube(deep, 6, Same, V(root.x, root.y, root.z, 0.035f), V(top.x, top.y, top.z, 0.018f));
                m.Tube(gold, 8, new Vector2(0.7f, 1f), V(0.27f * k, 0.035f, -0.7f, 0.036f), V(0.27f * k, 0.03f, 0.3f, 0.038f), V(0.27f * k, 0.08f, 0.66f, 0.036f), V(0.27f * k, 0.24f, 0.8f, 0.02f));
                for (int i = 0; i < 2; i++) m.Tube(deep, 6, Same, V(0.27f * k, 0.04f, -0.4f + i * 0.75f, 0.035f), V(0.22f * k, 0.2f, -0.4f + i * 0.75f, 0.04f));
            }
            // Spikes down the neck and the tail.
            for (int i = 0; i < 3; i++) m.Place(new Vector3(0, 0.44f + i * 0.17f, 0.99f - i * 0.01f), new Vector3(-62f + i * 14f, 0, 0)).Cone(Vector3.zero, 0.045f, 0f, 0.13f, 6, gold);
            for (int i = 0; i < 3; i++) m.Place(new Vector3(0.02f * i, 0.3f + i * 0.06f, -0.82f - i * 0.12f), new Vector3(-20f - i * 14f, 0, 0)).Cone(Vector3.zero, 0.045f, 0f, 0.13f, 6, gold);
            m.Place(Vector3.zero);
            Bow(m, C(0x7A4A24));
            for (int k = -1; k <= 1; k += 2) m.Tube(C(0x7A4A24), 6, Same, V(0.22f * k, 0.26f, 0.58f, 0.026f), V(0.24f * k, 0.46f, 0.72f, 0.026f));
            return m;
        }

        static LowPolyMesh RocketSled()
        {
            var m = New;
            Color32 red = C(0xE23A34), navy = C(0x24477E);
            m.Tube(White, 16, new Vector2(1f, 0.72f), V(0, 0.19f, -0.72f, 0.2f), V(0, 0.19f, -0.3f, 0.25f), V(0, 0.19f, 0.35f, 0.25f), V(0, 0.19f, 0.8f, 0.19f));
            m.Tube(red, 14, new Vector2(1f, 0.74f), V(0, 0.19f, 0.76f, 0.2f), V(0, 0.19f, 1.0f, 0.13f), V(0, 0.19f, 1.2f, 0.03f));
            m.Tube(red, 14, new Vector2(1f, 0.72f), V(0, 0.19f, 0.36f, 0.258f), V(0, 0.19f, 0.46f, 0.25f));
            m.Place(new Vector3(0, 0.19f, -0.72f), new Vector3(-90f, 0, 0)).Cone(Vector3.zero, 0.12f, 0.17f, 0.18f, 12, Dark);
            m.Cone(new Vector3(0, 0.12f, 0), 0.13f, 0f, 0.56f, 10, Flame).Cone(new Vector3(0, 0.11f, 0), 0.075f, 0f, 0.36f, 8, Glow).Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
            {
                // A smaller rocket at each side, with its own flame.
                float x = 0.38f * k;
                m.Tube(navy, 12, Same, V(x, 0.19f, -0.62f, 0.09f), V(x, 0.19f, -0.2f, 0.115f), V(x, 0.19f, 0.22f, 0.1f));
                m.Tube(C(0xFFC21A), 12, Same, V(x, 0.19f, 0.2f, 0.102f), V(x, 0.19f, 0.36f, 0.06f), V(x, 0.19f, 0.46f, 0.015f));
                m.Place(new Vector3(x, 0.19f, -0.62f), new Vector3(-90f, 0, 0)).Cone(Vector3.zero, 0.06f, 0.09f, 0.1f, 10, Dark);
                m.Cone(new Vector3(0, 0.07f, 0), 0.07f, 0f, 0.36f, 8, Flame).Cone(new Vector3(0, 0.06f, 0), 0.04f, 0f, 0.22f, 6, Glow).Place(Vector3.zero);
                m.Place(new Vector3(0.24f * k, 0.36f, -0.62f), new Vector3(-28f, 0, -34f * k)).Box(Vector3.zero, new Vector3(0.04f, 0.3f, 0.26f), red, 0.6f).Place(Vector3.zero);
                m.Ball(new Vector3(0.185f * k, 0.25f, 0.6f), new Vector3(0.03f, 0.06f, 0.06f), 2, C(0x59D8FF, 60));
                m.Tube(Steel, 8, new Vector2(0.7f, 1f), V(0.28f * k, 0.03f, -0.6f, 0.032f), V(0.28f * k, 0.03f, 0.55f, 0.034f), V(0.28f * k, 0.1f, 0.84f, 0.032f), V(0.28f * k, 0.22f, 0.94f, 0.026f));
                for (int i = 0; i < 2; i++) m.Tube(Steel, 6, Same, V(0.28f * k, 0.04f, -0.35f + i * 0.75f, 0.026f), V(0.18f * k, 0.14f, -0.35f + i * 0.75f, 0.026f));
                m.Tube(Steel, 6, Same, V(0.17f * k, 0.29f, 0.62f, 0.024f), V(0.24f * k, 0.46f, 0.72f, 0.024f));
            }
            Bow(m, Dark);
            return m;
        }

        // ---- Tubes ----

        static LowPolyMesh Float(Color32 color, Color32 low)
        {
            var m = New;
            m.Ring(new Vector3(0, 0.24f, 0), 0.56f, 0.25f, 18, 8, color);
            m.Ring(new Vector3(0, 0.2f, 0), 0.565f, 0.24f, 18, 8, low);
            m.Cone(new Vector3(0, 0.1f, 0), 0.42f, 0.42f, 0.08f, 10, Models.Navy);
            return m;
        }

        static LowPolyMesh Duck()
        {
            Color32 yellow = C(0xFFCB1F), deep = C(0xF2A90C), orange = C(0xFF7A1A);
            var m = Float(yellow, deep);
            m.Tube(yellow, 14, Same, V(0, 0.32f, 0.66f, 0.2f), V(0, 0.52f, 0.78f, 0.17f), V(0, 0.66f, 0.8f, 0.17f));
            m.Ball(new Vector3(0, 0.8f, 0.82f), new Vector3(0.235f, 0.22f, 0.235f), 3, yellow);
            m.Ball(new Vector3(0, 0.765f, 1.07f), new Vector3(0.125f, 0.035f, 0.13f), 2, orange);
            m.Ball(new Vector3(0, 0.725f, 1.05f), new Vector3(0.1f, 0.028f, 0.1f), 2, C(0xD95A10));
            m.Tube(yellow, 8, Same, V(0, 1.0f, 0.8f, 0.04f), V(0, 1.09f, 0.76f, 0.03f), V(0, 1.11f, 0.68f, 0.015f));
            m.Tube(yellow, 10, new Vector2(1f, 0.6f), V(0, 0.36f, -0.7f, 0.2f), V(0, 0.46f, -0.9f, 0.13f), V(0, 0.62f, -1.0f, 0.04f));
            for (int k = -1; k <= 1; k += 2)
            {
                Eye(m, new Vector3(0.13f * k, 0.86f, 0.99f), 0.052f);
                m.Tube(deep, 10, new Vector2(0.45f, 1f), V(0.77f * k, 0.32f, 0.22f, 0.13f), V(0.84f * k, 0.34f, -0.08f, 0.15f), V(0.84f * k, 0.44f, -0.36f, 0.06f));
            }
            return m;
        }

        static LowPolyMesh Donut()
        {
            var m = New;
            m.Ring(new Vector3(0, 0.24f, 0), 0.56f, 0.25f, 20, 9, C(0xD9964E));
            // Icing with a wavy edge, and sprinkles.
            var pink = C(0xFF7DB8);
            m.Ring(new Vector3(0, 0.305f, 0), 0.56f, 0.215f, 20, 9, pink);
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f, big = 0.1f + 0.025f * Mathf.Sin(i * 2.4f);
                m.Ball(new Vector3(Mathf.Cos(a) * 0.735f, 0.385f, Mathf.Sin(a) * 0.735f), new Vector3(big, big * 1.15f, big), 2, pink);
            }
            Color32[] mix = { White, C(0xFFD23A), C(0x4FD0F0), C(0x7BE07A), C(0x8A5BFF) };
            for (int i = 0; i < 34; i++)
            {
                float a = i * 2.39996f, off = Mathf.Sin(i * 1.7f), b = off * 0.95f, r = 0.56f + Mathf.Sin(b) * 0.215f;
                m.Place(new Vector3(Mathf.Cos(a) * r, 0.305f + Mathf.Cos(b) * 0.218f, Mathf.Sin(a) * r), new Vector3(0, i * 67f, 0));
                m.Box(Vector3.zero, new Vector3(0.085f, 0.03f, 0.03f), mix[i % mix.Length]);
            }
            m.Place(Vector3.zero);
            m.Cone(new Vector3(0, 0.1f, 0), 0.42f, 0.42f, 0.08f, 10, C(0x8A5426));
            return m;
        }

        static LowPolyMesh Shark()
        {
            Color32 blue = C(0x4C7FA6), deep = C(0x35607F), belly = C(0xE9F1F5);
            var m = Float(blue, belly);
            m.Tube(blue, 14, new Vector2(1f, 0.8f), V(0, 0.32f, 0.5f, 0.3f), V(0, 0.38f, 0.8f, 0.3f), V(0, 0.4f, 1.08f, 0.2f), V(0, 0.4f, 1.26f, 0.07f));
            m.Tube(belly, 12, new Vector2(1f, 0.6f), V(0, 0.2f, 0.55f, 0.26f), V(0, 0.2f, 0.82f, 0.24f), V(0, 0.23f, 1.0f, 0.13f));
            m.Tube(C(0x8E2433), 10, new Vector2(1f, 0.3f), V(0, 0.265f, 0.86f, 0.22f), V(0, 0.275f, 1.06f, 0.14f));
            for (int i = -3; i <= 3; i++)
            {
                float a = i * 0.36f;
                m.Place(new Vector3(Mathf.Sin(a) * 0.21f, 0.315f, 0.9f + Mathf.Cos(a) * 0.23f), new Vector3(180f, 0, 0)).Cone(Vector3.zero, 0.034f, 0f, 0.085f, 5, White);
            }
            m.Place(Vector3.zero);
            // The fin on the back and the tail.
            m.Tube(deep, 10, new Vector2(0.22f, 1f), V(0, 0.42f, -0.64f, 0.2f), V(0, 0.62f, -0.74f, 0.14f), V(0, 0.82f, -0.88f, 0.05f));
            m.Tube(blue, 10, Same, V(0, 0.3f, -0.72f, 0.16f), V(0, 0.32f, -1.0f, 0.09f), V(0, 0.36f, -1.16f, 0.06f));
            m.Tube(deep, 8, new Vector2(0.25f, 1f), V(0, 0.36f, -1.14f, 0.09f), V(0, 0.54f, -1.26f, 0.07f), V(0, 0.68f, -1.36f, 0.025f));
            m.Tube(deep, 8, new Vector2(0.25f, 1f), V(0, 0.36f, -1.14f, 0.08f), V(0, 0.22f, -1.24f, 0.06f), V(0, 0.12f, -1.3f, 0.02f));
            for (int k = -1; k <= 1; k += 2)
            {
                Eye(m, new Vector3(0.22f * k, 0.48f, 0.96f), 0.055f);
                m.Tube(deep, 10, new Vector2(1f, 0.25f), V(0.74f * k, 0.24f, 0.2f, 0.15f), V(0.92f * k, 0.2f, 0.06f, 0.11f), V(1.08f * k, 0.14f, -0.12f, 0.04f));
            }
            return m;
        }

        // ---- Kites ----

        /// <summary>The bar to hold on to, and what carries it.</summary>
        static void Frame(LowPolyMesh m, Vector3 nose, Vector3 tail)
        {
            for (int k = -1; k <= 1; k += 2) PlaceModels.Bar(m, new Vector3(0.34f * k, 1.12f, 0.42f), new Vector3(0.05f * k, 2.12f, 0.1f));
            PlaceModels.Bar(m, new Vector3(-0.36f, 1.12f, 0.42f), new Vector3(0.36f, 1.12f, 0.42f));
            PlaceModels.Bar(m, nose, tail);
        }

        static LowPolyMesh EagleWings()
        {
            var m = New;
            Color32 brown = C(0x7A4B28), light = C(0xA8703C), tipC = C(0x3E2717), beak = C(0xFFB01F);
            Vector3 nose = new Vector3(0, 2.1f, 0.75f), tail = new Vector3(0, 2.1f, -0.7f);
            m.Tube(brown, 12, new Vector2(1f, 0.8f), V(0, 2.14f, -0.6f, 0.1f), V(0, 2.18f, -0.1f, 0.17f), V(0, 2.18f, 0.45f, 0.15f), V(0, 2.18f, 0.75f, 0.12f));
            m.Ball(new Vector3(0, 2.2f, 0.92f), new Vector3(0.155f, 0.145f, 0.18f), 3, White);
            m.Tube(beak, 8, new Vector2(0.7f, 1f), V(0, 2.18f, 1.06f, 0.065f), V(0, 2.16f, 1.2f, 0.045f), V(0, 2.09f, 1.25f, 0.015f));
            for (int k = -1; k <= 1; k += 2)
            {
                Eye(m, new Vector3(0.1f * k, 2.24f, 1.0f), 0.035f);
                Vector3 shoulder = new Vector3(0.1f * k, 2.22f, 0.4f), elbow = new Vector3(0.85f * k, 2.32f, 0.5f), tip = new Vector3(1.6f * k, 2.05f, 0.12f);
                m.Tube(light, 10, new Vector2(1f, 0.6f), V(shoulder.x, shoulder.y, shoulder.z, 0.09f), V(elbow.x, elbow.y, elbow.z, 0.08f), V(tip.x, tip.y, tip.z, 0.04f));
                // Long feathers that fan out, dark at the ends, and a row of short ones over them.
                const int n = 9;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (n - 1f), b = (i + 1.25f) / (n - 1f);
                    Vector3 At(float t) => t < 0.5f ? Vector3.LerpUnclamped(shoulder, elbow, t * 2f) : Vector3.LerpUnclamped(elbow, tip, t * 2f - 1f);
                    Vector3 p = At(a), q = At(Mathf.Min(b, 1.08f)), way = new Vector3(0.75f * a * a * k, -0.1f - 0.12f * a, -1f).normalized;
                    float far = 0.85f + 0.1f * Mathf.Sin(a * 3f);
                    Vector3 lift = Vector3.up * (0.012f * i), pm = p + way * (far * 0.68f) + lift, qm = q + way * (far * 0.68f) + lift, end = (p + q) * 0.5f + way * far + lift;
                    m.Sheet(p, q, qm, i % 2 == 0 ? brown : light); m.Sheet(p, qm, pm, i % 2 == 0 ? brown : light); m.Sheet(pm, qm, end, tipC);
                    Vector3 up = Vector3.up * 0.035f, ps = p + way * 0.34f + up, qs = q + way * 0.34f + up;
                    m.Sheet(p + up, q + up, qs, C(0xC98F55)); m.Sheet(p + up, qs, ps, C(0xC98F55));
                }
                for (int i = 0; i < 3; i++)
                {
                    float x = (0.03f + i * 0.1f) * k;
                    m.Sheet(new Vector3(x * 0.4f, 2.14f, -0.5f), new Vector3(x * 0.4f + 0.09f * k, 2.14f, -0.5f), new Vector3(x * 1.7f + 0.06f * k, 2.1f, -1.12f + i * 0.06f), White);
                }
            }
            Frame(m, nose, tail);
            return m;
        }

        static LowPolyMesh PaperPlane()
        {
            var m = New;
            Color32 paper = C(0xFBFBF6), shade = C(0xDDE6F0), blue = C(0x5AA2E8), red = C(0xE8534A);
            Vector3 nose = new Vector3(0, 2.02f, 1.45f), keelBack = new Vector3(0, 1.86f, -0.85f);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 inner = new Vector3(0.12f * k, 2.24f, -0.85f), tip = new Vector3(1.6f * k, 2.74f, -0.95f), fold = new Vector3(0.62f * k, 2.42f, -0.88f);
                m.Sheet(nose, fold, inner, paper);
                m.Sheet(nose, tip, fold, shade);
                m.Sheet(nose, inner, keelBack, shade);
                // Lines like in a school book, and a red edge.
                for (int i = 1; i < 6; i++)
                {
                    float t = i / 6f;
                    Vector3 a = Vector3.Lerp(nose, inner, t), b = Vector3.Lerp(nose, tip, t), up = Vector3.up * 0.02f, w = new Vector3(0, 0, 0.022f);
                    Vector3 c = Vector3.Lerp(nose, fold, t);
                    m.Sheet(a + up, c + up, c + up + w, blue); m.Sheet(a + up, c + up + w, a + up + w, blue);
                    m.Sheet(c + up, b + up, b + up + w, blue); m.Sheet(c + up, b + up + w, c + up + w, blue);
                }
                m.Tube(red, 6, Same, V(nose.x, nose.y, nose.z, 0.016f), V(tip.x, tip.y, tip.z, 0.02f));
            }
            Frame(m, nose, keelBack);
            return m;
        }

        static LowPolyMesh DragonWings()
        {
            var m = New;
            Color32 red = C(0xC4202C), deep = C(0x7E1220), skin = C(0xF0642A), skin2 = C(0xD94A22), gold = C(0xFFC21A);
            Vector3 nose = new Vector3(0, 2.14f, 0.8f), tail = new Vector3(0, 2.1f, -0.7f);
            m.Tube(red, 12, Same, V(0.1f, 2.0f, -1.5f, 0.025f), V(-0.05f, 2.04f, -1.15f, 0.06f), V(0, 2.12f, -0.65f, 0.11f), V(0, 2.18f, -0.1f, 0.17f), V(0, 2.18f, 0.4f, 0.16f), V(0, 2.24f, 0.72f, 0.11f), V(0, 2.32f, 0.92f, 0.11f));
            m.Ball(new Vector3(0, 2.36f, 1.0f), new Vector3(0.15f, 0.13f, 0.17f), 3, red);
            m.Ball(new Vector3(0, 2.32f, 1.18f), new Vector3(0.105f, 0.075f, 0.15f), 3, red);
            m.Ball(new Vector3(0, 2.27f, 1.15f), new Vector3(0.09f, 0.04f, 0.13f), 2, gold);
            m.Place(new Vector3(0.12f, 2.0f, -1.56f), new Vector3(90f, 0, 45f)).Box(Vector3.zero, new Vector3(0.2f, 0.2f, 0.04f), gold).Place(Vector3.zero);
            for (int i = 0; i < 6; i++) m.Place(new Vector3(0, 2.33f - Mathf.Abs(i - 1.5f) * 0.022f, 0.45f - i * 0.2f), new Vector3(-24f, 0, 0)).Cone(Vector3.zero, 0.05f, 0f, 0.15f, 6, gold);
            m.Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.1f * k, 2.41f, 1.09f), Vector3.one * 0.04f, 2, C(0xFFE24A, 20));
                m.Ball(new Vector3(0.115f * k, 2.415f, 1.12f), new Vector3(0.014f, 0.03f, 0.018f), 1, EyeBlack);
                m.Tube(gold, 8, Same, V(0.08f * k, 2.45f, 0.94f, 0.04f), V(0.12f * k, 2.56f, 0.84f, 0.03f), V(0.13f * k, 2.62f, 0.7f, 0.01f));
                Vector3 shoulder = new Vector3(0.12f * k, 2.24f, 0.35f), wrist = new Vector3(0.95f * k, 2.5f, 0.55f);
                Vector3[] ends = { new Vector3(1.78f * k, 2.02f, -0.1f), new Vector3(1.45f * k, 2.0f, -0.85f), new Vector3(0.85f * k, 2.04f, -1.02f), new Vector3(0.1f * k, 2.1f, -0.72f) };
                m.Tube(deep, 8, Same, V(shoulder.x, shoulder.y, shoulder.z, 0.075f), V(0.5f * k, 2.4f, 0.42f, 0.06f), V(wrist.x, wrist.y, wrist.z, 0.055f));
                m.Tube(gold, 6, Same, V(wrist.x, wrist.y, wrist.z, 0.04f), V(wrist.x + 0.04f * k, wrist.y + 0.1f, wrist.z + 0.1f, 0.01f));
                for (int i = 0; i < 3; i++) m.Tube(deep, 6, Same, V(wrist.x, wrist.y, wrist.z, 0.04f), V((wrist.x + ends[i].x) * 0.5f, (wrist.y + ends[i].y) * 0.5f + 0.09f, (wrist.z + ends[i].z) * 0.5f, 0.028f), V(ends[i].x, ends[i].y, ends[i].z, 0.012f));
                // The skin between the fingers hangs back in an arc.
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = ends[i], b = ends[i + 1], dip = Vector3.Lerp((a + b) * 0.5f, wrist, 0.24f);
                    var color = i % 2 == 0 ? skin : skin2;
                    m.Sheet(wrist, a, dip, color); m.Sheet(wrist, dip, b, color);
                }
                m.Sheet(shoulder, wrist, ends[3], skin2);
            }
            Frame(m, nose, tail);
            return m;
        }
    }
}
