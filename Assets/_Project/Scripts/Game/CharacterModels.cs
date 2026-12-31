using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>The eight riders and the colours of their rides. Every rider can be told apart from behind.</summary>
    public static class CharacterModels
    {
        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);

        /// <summary>The parts that move on their own.</summary>
        public sealed class Look
        {
            public LowPolyMesh Body, Head, Arm;
            public Color32 GoggleFrame, GoggleGlass, ScarfA, ScarfB;
            public bool Scarf = true;
            public float EyeZ;              // how much further forward the eyes are than on a normal face
        }

        public static Look Of(CharacterKind who)
        {
            switch (who)
            {
                case CharacterKind.Luna: return Luna();
                case CharacterKind.Max: return Max();
                case CharacterKind.Zuri: return Zuri();
                case CharacterKind.Pip: return Pip();
                case CharacterKind.Bolt: return Bolt();
                case CharacterKind.Yuki: return Yuki();
                case CharacterKind.Coco: return Coco();
                default: return Kai();
            }
        }

        // ---- Shared parts ----

        static readonly Vector2 Same = Vector2.one;

        static Vector4 V(float x, float y, float z, float thick) => new Vector4(x, y, z, thick);

        static LowPolyMesh Person(Color32 jacket, Color32 trim, Color32 collar, Color32 trousers, Color32 boots, Color32 pack, Color32 pocket, float wide = 1f)
        {
            var m = new LowPolyMesh().Of(Surface.Cloth);
            // Kneeling legs.
            m.Ball(new Vector3(0, 0.12f, -0.08f), new Vector3(0.25f * wide, 0.14f, 0.2f), 2, trousers);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Tube(trousers, 12, Same, V(0.12f * k, 0.12f, -0.12f, 0.135f), V(0.16f * k, 0.12f, 0.12f, 0.122f), V(0.17f * k, 0.09f, 0.34f, 0.1f));
                m.Tube(trousers, 12, Same, V(0.17f * k, 0.05f, 0.35f, 0.095f), V(0.17f * k, 0f, 0.1f, 0.09f), V(0.16f * k, 0.01f, -0.18f, 0.078f));
                m.Of(null).Tube(boots, 12, Same, V(0.16f * k, 0.02f, -0.18f, 0.095f), V(0.16f * k, 0f, -0.29f, 0.1f), V(0.16f * k, -0.05f, -0.37f, 0.075f)); m.Skin = Surface.Cloth;
            }
            // A quilted jacket: thick rolls with seams between them.
            var body = new Vector2(wide, 0.8f * wide);
            m.Tube(jacket, 22, body, V(0, 0.07f, 0, 0.275f), V(0, 0.12f, 0, 0.3f), V(0, 0.175f, 0, 0.277f), V(0, 0.23f, 0, 0.302f), V(0, 0.29f, 0, 0.275f), V(0, 0.345f, 0, 0.293f), V(0, 0.4f, 0, 0.262f), V(0, 0.455f, 0, 0.265f), V(0, 0.52f, 0, 0.215f), V(0, 0.58f, 0, 0.13f));
            m.Tube(trim, 22, body, V(0, 0.05f, 0, 0.285f), V(0, 0.085f, 0, 0.292f));
            float front = 0.8f * wide;
            m.Of(null).Tube(trim, 6, Same, V(0, 0.09f, 0.3f * front, 0.012f), V(0, 0.23f, 0.302f * front, 0.012f), V(0, 0.36f, 0.288f * front, 0.012f), V(0, 0.5f, 0.235f * front, 0.012f)); m.Skin = Surface.Cloth;
            // A scarf or collar in two rolls.
            m.Ring(new Vector3(0, 0.565f, 0), 0.155f, 0.06f, 14, 8, collar);
            m.Ring(new Vector3(0, 0.62f, 0.01f), 0.14f, 0.05f, 14, 8, collar);
            // A small backpack with a pocket and straps.
            m.Tube(pack, 16, new Vector2(1f, 0.62f), V(0, 0.18f, -0.3f, 0.14f), V(0, 0.3f, -0.31f, 0.17f), V(0, 0.42f, -0.305f, 0.162f), V(0, 0.5f, -0.29f, 0.115f));
            m.Ball(new Vector3(0, 0.27f, -0.395f), new Vector3(0.11f, 0.075f, 0.045f), 2, pocket);
            for (int k = -1; k <= 1; k += 2)
                m.Tube(pack, 8, Same, V(0.13f * k, 0.48f, -0.22f, 0.026f), V(0.15f * k, 0.575f, -0.04f, 0.026f), V(0.16f * k, 0.49f, 0.19f * wide, 0.026f), V(0.18f * k, 0.3f, 0.21f * wide, 0.022f));
            return m;
        }

        static LowPolyMesh Sleeve(Color32 sleeve, Color32 glove, float thick = 1f)
        {
            var m = new LowPolyMesh().Of(Surface.Cloth);
            m.Tube(sleeve, 14, Same, V(0, 0.005f, -0.03f, 0.098f * thick), V(0, 0.005f, 0.06f, 0.098f * thick), V(0, 0f, 0.11f, 0.084f * thick), V(0, -0.005f, 0.17f, 0.092f * thick), V(0, -0.012f, 0.23f, 0.077f * thick), V(0, -0.02f, 0.3f, 0.082f * thick), V(0, -0.025f, 0.38f, 0.062f * thick));
            // Mittens with a cuff and a thumb.
            m.Tube(glove, 14, Same, V(0, -0.025f, 0.365f, 0.074f * thick), V(0, -0.025f, 0.405f, 0.072f * thick));
            m.Ball(new Vector3(0, -0.03f, 0.48f), new Vector3(0.072f, 0.062f, 0.095f) * thick, 2, glove);
            m.Ball(new Vector3(0, 0.032f, 0.455f), new Vector3(0.028f, 0.034f, 0.052f) * thick, 2, glove);
            return m;
        }

        /// <summary>Skin, hair at the back, nose, cheeks, ears, eyebrows and a smile.</summary>
        static LowPolyMesh Face(Color32 skin, Color32 hair, Color32 nose, Color32 cheek, bool ears = true)
        {
            var m = new LowPolyMesh();
            Color32 lit = skin, blush = Color32.Lerp(skin, cheek, 0.45f);
            lit.a = blush.a = 190;
            m.Ball(new Vector3(0, 0.21f, 0), new Vector3(0.24f, 0.245f, 0.245f), 3, lit);
            m.Ball(new Vector3(0, 0.12f, 0.055f), new Vector3(0.185f, 0.14f, 0.172f), 3, lit);
            m.Of(Surface.Fur).Ball(new Vector3(0, 0.215f, -0.045f), new Vector3(0.257f, 0.25f, 0.235f), 3, hair);
            for (int k = -1; k <= 1; k += 2)
                m.Tube(hair, 6, Same, V(0.045f * k, 0.293f, 0.226f, 0.008f), V(0.09f * k, 0.305f, 0.212f, 0.011f), V(0.135f * k, 0.293f, 0.187f, 0.006f));
            m.Of(null).Ball(new Vector3(0, 0.165f, 0.243f), new Vector3(0.034f, 0.034f, 0.036f), 2, Color32.Lerp(skin, nose, 0.7f));
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.12f * k, 0.13f, 0.172f), new Vector3(0.052f, 0.04f, 0.036f), 2, blush);
                if (ears) { m.Ball(new Vector3(0.245f * k, 0.18f, 0.01f), new Vector3(0.032f, 0.06f, 0.042f), 2, skin); m.Ball(new Vector3(0.262f * k, 0.18f, 0.022f), new Vector3(0.018f, 0.036f, 0.026f), 2, nose); }
            }
            m.Tube(Mouth, 6, Same, V(-0.066f, 0.1f, 0.213f, 0.007f), V(-0.034f, 0.082f, 0.222f, 0.011f), V(0, 0.076f, 0.225f, 0.012f), V(0.034f, 0.082f, 0.222f, 0.011f), V(0.066f, 0.1f, 0.213f, 0.007f));
            return m;
        }

        static readonly Color32 Mouth = C(0x8E2F2A), Glass = C(0x6FE3F5, 90);

        // ---- Riders ----

        static Look Kai()
        {
            var head = Face(C(0xF2B58A), C(0x5A3320), C(0xE59A70), C(0xF08A7A));
            // Orange woolly hat with a turned-up edge.
            head.Of(Surface.Cloth).Tube(Models.Orange, 22, Same, V(0, 0.32f, -0.015f, 0.268f), V(0, 0.4f, -0.02f, 0.25f), V(0, 0.48f, -0.03f, 0.185f), V(0, 0.53f, -0.035f, 0.09f));
            head.Tube(Models.White, 22, Same, V(0, 0.285f, -0.015f, 0.272f), V(0, 0.31f, -0.015f, 0.285f), V(0, 0.345f, -0.015f, 0.275f));
            head.Of(Surface.Fur).Ball(new Vector3(0, 0.6f, -0.035f), Vector3.one * 0.095f, 2, Models.White, 0.08f);
            return new Look
            {
                Body = Person(Models.Teal, Models.White, Models.Yellow, Models.Navy, Models.WoodDark, Models.Orange, Models.Yellow),
                Head = head, Arm = Sleeve(Models.Teal, Models.Red),
                GoggleFrame = Models.Navy, GoggleGlass = Glass, ScarfA = Models.Yellow, ScarfB = Models.Orange
            };
        }

        static Look Luna()
        {
            Color32 hair = C(0x2D2A5E), pink = C(0xFF7DB8), purple = C(0x7A4BE0), moon = C(0xFFE27A, 90);
            var head = Face(C(0xF7CFAE), hair, C(0xEDB08C), C(0xF58FA0), false);
            head.Of(Surface.Fur).Ball(new Vector3(0, 0.29f, -0.03f), new Vector3(0.268f, 0.205f, 0.25f), 3, hair);
            for (int k = -1; k <= 1; k += 2)
            {
                // Two buns and pink ear warmers.
                head.Ball(new Vector3(0.2f * k, 0.5f, -0.05f), Vector3.one * 0.125f, 2, hair, 0.05f);
                head.Ring(new Vector3(0.17f * k, 0.41f, -0.04f), 0.08f, 0.028f, 8, 4, pink);
                head.Ball(new Vector3(0.275f * k, 0.2f, 0f), new Vector3(0.06f, 0.095f, 0.095f), 2, pink);
            }
            var body = Person(purple, pink, Models.White, C(0x3B2F7A), Models.White, Models.White, pink);
            // A crescent moon on the backpack.
            for (int i = 0; i < 7; i++)
            {
                float a = (50f + i * 43f) * Mathf.Deg2Rad;
                body.Box(new Vector3(Mathf.Cos(a) * 0.09f, 0.42f + Mathf.Sin(a) * 0.09f, -0.408f), Vector3.one * (0.065f - Mathf.Abs(i - 3) * 0.012f), moon);
            }
            return new Look { Body = body, Head = head, Arm = Sleeve(purple, Models.White), GoggleFrame = Models.White, GoggleGlass = C(0xFF9BD0, 90), ScarfA = pink, ScarfB = Models.White };
        }

        static Look Max()
        {
            Color32 red = C(0xD8322E), green = C(0x2C9A54), beard = C(0x3A2116);
            var head = Face(C(0xC98A5E), beard, C(0xB87648), C(0xC96F54));
            // A cap worn backwards, and a beard.
            head.Of(Surface.Cloth).Tube(red, 22, Same, V(0, 0.31f, -0.01f, 0.268f), V(0, 0.38f, -0.01f, 0.258f), V(0, 0.45f, -0.01f, 0.2f), V(0, 0.495f, -0.01f, 0.1f));
            head.Ball(new Vector3(0, 0.3f, -0.3f), new Vector3(0.18f, 0.022f, 0.15f), 2, C(0xB02420));
            head.Ball(new Vector3(0, 0.55f, -0.01f), new Vector3(0.035f, 0.02f, 0.035f), 2, Models.White);
            head.Of(Surface.Fur).Ball(new Vector3(0, 0.05f, 0.05f), new Vector3(0.198f, 0.105f, 0.168f), 3, beard, 0.03f);
            var body = Person(green, C(0x1F7A41), Models.White, C(0x4A4F5E), C(0x2A2D38), C(0x3A4152), C(0x3A4152), 1.14f);
            // A lightning bolt on the pack.
            body.Place(new Vector3(0.02f, 0.42f, -0.41f), new Vector3(0, 0, -24f)); body.Box(Vector3.zero, new Vector3(0.07f, 0.17f, 0.04f), C(0xFFE03A, 60));
            body.Place(new Vector3(-0.02f, 0.3f, -0.43f), new Vector3(0, 0, -24f)); body.Box(Vector3.zero, new Vector3(0.07f, 0.17f, 0.04f), C(0xFFE03A, 60));
            body.Place(Vector3.zero);
            return new Look { Body = body, Head = head, Arm = Sleeve(green, C(0x2A2D38), 1.15f), GoggleFrame = C(0x2A2D38), GoggleGlass = C(0xFFC04A, 90), Scarf = false };
        }

        static Look Zuri()
        {
            Color32 hair = C(0x2A1A18), yellow = C(0xFFC21A), pink = C(0xE83E7A), skin = C(0x8A5436);
            var head = Face(skin, hair, C(0x74432A), C(0xA85A44));
            // Big round curls and a bright head band.
            head.Of(Surface.Fur).Ball(new Vector3(0, 0.33f, -0.07f), new Vector3(0.31f, 0.24f, 0.28f), 2, hair, 0.1f);
            for (int i = 0; i < 7; i++)
            {
                float a = (-20f + i * 36.6f) * Mathf.Deg2Rad;
                head.Ball(new Vector3(Mathf.Cos(a) * 0.27f, 0.32f + Mathf.Sin(a) * 0.24f, -0.12f), Vector3.one * 0.135f, 2, hair, 0.09f);
            }
            head.Ball(new Vector3(0, 0.3f, -0.27f), new Vector3(0.24f, 0.24f, 0.14f), 2, hair, 0.1f);
            head.Of(Surface.Cloth).Tube(pink, 22, Same, V(0, 0.305f, 0, 0.27f), V(0, 0.35f, 0, 0.262f)); head.Skin = null;
            for (int k = -1; k <= 1; k += 2) head.Ring(new Vector3(0.27f * k, 0.09f, 0.03f), 0.035f, 0.014f, 8, 4, yellow);
            var body = Person(yellow, pink, pink, C(0x2E6E8E), Models.WoodDark, C(0x2FAE8E), C(0x24907A));
            // A rolled treasure map on top of the backpack.
            body.Place(new Vector3(-0.24f, 0.56f, -0.3f), new Vector3(0, 0, -90f));
            body.Skin = null;
            body.Cone(Vector3.zero, 0.07f, 0.07f, 0.48f, 12, C(0xF6E2B4), C(0xD9B777));
            body.Cone(new Vector3(0, 0.2f, 0), 0.076f, 0.076f, 0.08f, 12, pink);
            body.Place(Vector3.zero);
            return new Look { Body = body, Head = head, Arm = Sleeve(yellow, pink), GoggleFrame = C(0x2E6E8E), GoggleGlass = C(0x9BF0C0, 90), Scarf = false };
        }

        static Look Pip()
        {
            Color32 dark = C(0x27396B), belly = C(0xF6FAFF, 220), beak = C(0xFF9A1F);
            var body = new LowPolyMesh().Of(Surface.Fur);
            body.Ball(new Vector3(0, 0.3f, 0), new Vector3(0.33f, 0.4f, 0.3f), 3, dark);
            body.Ball(new Vector3(0, 0.27f, 0.07f), new Vector3(0.265f, 0.33f, 0.265f), 3, belly);
            body.Ball(new Vector3(0, 0.05f, -0.32f), new Vector3(0.1f, 0.045f, 0.16f), 2, dark);
            body.Skin = null;
            // Feet with three toes.
            for (int k = -1; k <= 1; k += 2)
                for (int i = -1; i <= 1; i++) body.Tube(beak, 8, new Vector2(1f, 0.7f), V(0.16f * k, -0.01f, 0.14f, 0.055f), V(0.16f * k + 0.035f * i, -0.02f, 0.28f, 0.05f), V(0.16f * k + 0.065f * i, -0.035f, 0.4f, 0.032f));
            var head = new LowPolyMesh().Of(Surface.Fur);
            head.Ball(new Vector3(0, 0.2f, 0), new Vector3(0.275f, 0.27f, 0.265f), 3, dark);
            for (int k = -1; k <= 1; k += 2) head.Ball(new Vector3(0.09f * k, 0.18f, 0.08f), new Vector3(0.15f, 0.175f, 0.178f), 3, belly);
            head.Of(null).Tube(beak, 12, new Vector2(1f, 0.75f), V(0, 0.135f, 0.2f, 0.085f), V(0, 0.132f, 0.3f, 0.055f), V(0, 0.115f, 0.38f, 0.014f));
            // A red bobble hat, too small for a penguin.
            head.Of(Surface.Cloth).Tube(Models.Red, 18, Same, V(0, 0.42f, -0.02f, 0.18f), V(0, 0.49f, -0.025f, 0.155f), V(0, 0.54f, -0.03f, 0.08f));
            head.Of(Surface.Fur).Ball(new Vector3(0, 0.6f, -0.03f), Vector3.one * 0.07f, 2, Models.White, 0.08f);
            var arm = new LowPolyMesh().Of(Surface.Fur);
            arm.Tube(dark, 12, new Vector2(0.38f, 1f), V(0, 0f, 0f, 0.08f), V(0, -0.02f, 0.18f, 0.115f), V(0, -0.02f, 0.36f, 0.09f), V(0, 0f, 0.48f, 0.035f));
            return new Look { Body = body, Head = head, Arm = arm, EyeZ = 0.035f, GoggleFrame = Models.Red, GoggleGlass = Glass, ScarfA = Models.Red, ScarfB = Models.White };
        }

        static Look Bolt()
        {
            Color32 steel = C(0xB9C6D6), dark = C(0x5B6B84), cyan = C(0x3FE8FF, 20), orange = C(0xFF8A1F);
            var body = new LowPolyMesh();
            body.Box(new Vector3(0, 0.33f, 0), new Vector3(0.5f, 0.46f, 0.38f), steel, 0.86f);
            body.Box(new Vector3(0, 0.1f, 0), new Vector3(0.44f, 0.08f, 0.36f), dark);
            body.Cone(new Vector3(0, 0.55f, 0), 0.12f, 0.12f, 0.1f, 8, dark);
            body.Box(new Vector3(0, 0.36f, 0.19f), new Vector3(0.18f, 0.12f, 0.04f), cyan);
            // Battery on the back: three glowing bars.
            body.Box(new Vector3(0, 0.34f, -0.23f), new Vector3(0.32f, 0.36f, 0.12f), orange, 0.9f);
            for (int i = 0; i < 3; i++) body.Box(new Vector3(0, 0.24f + i * 0.1f, -0.295f), new Vector3(0.2f, 0.055f, 0.04f), cyan);
            for (int k = -1; k <= 1; k += 2)
            {
                body.Box(new Vector3(0.15f * k, 0.02f, 0.1f), new Vector3(0.15f, 0.14f, 0.56f), dark);
                body.Box(new Vector3(0.15f * k, 0.01f, -0.26f), new Vector3(0.2f, 0.16f, 0.24f), orange, 0.85f);
            }
            var head = new LowPolyMesh();
            head.Box(new Vector3(0, 0.2f, 0), new Vector3(0.48f, 0.38f, 0.42f), steel, 0.88f);
            head.Box(new Vector3(0, 0.22f, 0.2f), new Vector3(0.38f, 0.2f, 0.03f), C(0x9FB2C8));
            for (int i = -1; i <= 1; i++) head.Box(new Vector3(0.07f * i, 0.075f, 0.222f), new Vector3(0.05f, 0.05f, 0.03f), dark);
            for (int k = -1; k <= 1; k += 2) head.Box(new Vector3(0.26f * k, 0.2f, 0), new Vector3(0.07f, 0.16f, 0.16f), orange);
            head.Cone(new Vector3(0, 0.39f, 0), 0.02f, 0.02f, 0.18f, 5, dark);
            head.Ball(new Vector3(0, 0.61f, 0), Vector3.one * 0.07f, 2, cyan);
            var arm = new LowPolyMesh();
            arm.Box(new Vector3(0, -0.02f, 0.16f), new Vector3(0.09f, 0.09f, 0.34f), dark);
            arm.Box(new Vector3(0, -0.02f, 0.36f), new Vector3(0.16f, 0.16f, 0.16f), orange);
            for (int k = -1; k <= 1; k += 2) arm.Box(new Vector3(0.055f * k, -0.02f, 0.49f), new Vector3(0.04f, 0.09f, 0.14f), steel);
            return new Look { Body = body, Head = head, Arm = arm, GoggleFrame = dark, GoggleGlass = C(0x3FE8FF, 10), Scarf = false };
        }

        static Look Yuki()
        {
            Color32 fur = C(0xEAF3FF), shade = C(0xC4DAF6), blue = C(0x7FB4EC), horn = C(0xE9C98C);
            var body = new LowPolyMesh().Of(Surface.Fur);
            body.Ball(new Vector3(0, 0.32f, -0.03f), new Vector3(0.42f, 0.42f, 0.36f), 3, fur, 0.07f);
            body.Ball(new Vector3(0, 0.3f, 0.12f), new Vector3(0.27f, 0.3f, 0.24f), 3, blue);
            // Tufts of fur down the back.
            for (int i = 0; i < 9; i++)
            {
                body.Place(new Vector3((i % 3 - 1) * 0.2f, 0.52f - i / 3 * 0.17f, -0.32f + Mathf.Abs(i % 3 - 1) * 0.07f), new Vector3(-150, 0, 0));
                body.Cone(Vector3.zero, 0.1f, 0f, 0.17f, 8, i % 2 == 0 ? shade : fur);
            }
            body.Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2) body.Ball(new Vector3(0.19f * k, 0f, 0.18f), new Vector3(0.16f, 0.12f, 0.28f), 2, fur);
            var head = new LowPolyMesh().Of(Surface.Fur);
            head.Ball(new Vector3(0, 0.22f, -0.02f), new Vector3(0.33f, 0.31f, 0.3f), 3, fur, 0.07f);
            head.Ball(new Vector3(0, 0.17f, 0.09f), new Vector3(0.23f, 0.2f, 0.18f), 3, blue);
            head.Of(null).Ball(new Vector3(0, 0.15f, 0.265f), new Vector3(0.055f, 0.04f, 0.04f), 2, C(0x3A5F9A));
            head.Tube(C(0x3A5F9A), 6, Same, V(-0.08f, 0.095f, 0.24f, 0.008f), V(0, 0.07f, 0.262f, 0.013f), V(0.08f, 0.095f, 0.24f, 0.008f));
            for (int k = -1; k <= 1; k += 2)
            {
                head.Box(new Vector3(0.05f * k, 0.09f, 0.25f), new Vector3(0.03f, 0.04f, 0.03f), Models.White);
                head.Place(new Vector3(0.22f * k, 0.42f, -0.02f), new Vector3(0, 0, -34f * k)); head.Cone(Vector3.zero, 0.075f, 0.055f, 0.13f, 12, horn);
                head.Place(new Vector3(0.293f * k, 0.527f, -0.02f), new Vector3(0, 0, 4f * k)); head.Cone(Vector3.zero, 0.057f, 0f, 0.17f, 12, C(0xF6E2B4));
            }
            head.Place(Vector3.zero);
            var arm = new LowPolyMesh().Of(Surface.Fur);
            arm.Ball(new Vector3(0, -0.02f, 0.2f), new Vector3(0.115f, 0.12f, 0.26f), 2, fur, 0.06f);
            arm.Ball(new Vector3(0, -0.02f, 0.46f), Vector3.one * 0.125f, 2, blue);
            return new Look { Body = body, Head = head, Arm = arm, EyeZ = 0.035f, GoggleFrame = C(0x3A5F9A), GoggleGlass = C(0xFFC04A, 90), ScarfA = Models.Red, ScarfB = C(0xF45B4E) };
        }

        static Look Coco()
        {
            Color32 rust = C(0xC9502A), deep = C(0x5A2A1E), cream = C(0xFFE9CF), light = C(0xE98A4E);
            var body = new LowPolyMesh().Of(Surface.Fur);
            body.Tube(rust, 20, new Vector2(1f, 0.9f), V(0, 0.08f, 0, 0.27f), V(0, 0.22f, 0, 0.285f), V(0, 0.42f, 0, 0.235f), V(0, 0.56f, 0, 0.17f));
            body.Ball(new Vector3(0, 0.28f, 0.1f), new Vector3(0.2f, 0.25f, 0.18f), 3, deep);
            for (int k = -1; k <= 1; k += 2) body.Tube(deep, 12, Same, V(0.14f * k, 0.09f, -0.08f, 0.12f), V(0.17f * k, 0.08f, 0.15f, 0.105f), V(0.17f * k, 0.03f, 0.36f, 0.08f));
            // A big striped tail, curled up behind the back.
            Vector3[] at = { new Vector3(0, 0.08f, -0.3f), new Vector3(0.03f, 0.12f, -0.46f), new Vector3(0.08f, 0.24f, -0.59f), new Vector3(0.13f, 0.4f, -0.64f), new Vector3(0.16f, 0.56f, -0.62f), new Vector3(0.17f, 0.7f, -0.56f) };
            for (int i = 0; i < at.Length; i++) body.Ball(at[i], Vector3.one * (i == 0 ? 0.11f : i == 5 ? 0.11f : 0.15f), 2, i == 5 ? deep : i % 2 == 0 ? rust : light);
            var head = new LowPolyMesh().Of(Surface.Fur);
            head.Ball(new Vector3(0, 0.2f, 0), new Vector3(0.29f, 0.25f, 0.25f), 3, rust);
            for (int k = -1; k <= 1; k += 2)
            {
                head.Ball(new Vector3(0.13f * k, 0.12f, 0.13f), new Vector3(0.12f, 0.09f, 0.12f), 2, cream);
                head.Ball(new Vector3(0.09f * k, 0.32f, 0.17f), new Vector3(0.055f, 0.035f, 0.05f), 2, cream);
                head.Ball(new Vector3(0.21f * k, 0.41f, -0.02f), new Vector3(0.11f, 0.13f, 0.06f), 2, cream);
                head.Ball(new Vector3(0.21f * k, 0.4f, 0.02f), new Vector3(0.065f, 0.085f, 0.05f), 2, deep);
            }
            head.Ball(new Vector3(0, 0.12f, 0.2f), new Vector3(0.1f, 0.075f, 0.09f), 2, cream);
            head.Of(null).Ball(new Vector3(0, 0.16f, 0.28f), new Vector3(0.04f, 0.03f, 0.03f), 2, C(0x2A1A14));
            var scarf = C(0x35B96A);
            body.Of(Surface.Cloth).Ring(new Vector3(0, 0.6f, 0), 0.165f, 0.065f, 14, 8, scarf);
            return new Look { Body = body, Head = head, Arm = Sleeve(deep, C(0x40201A)), EyeZ = 0.012f, GoggleFrame = scarf, GoggleGlass = Glass, ScarfA = scarf, ScarfB = C(0x8FE08A) };
        }

        // ---- Rides. Four colours for each skin. ----

        static readonly Color32[][] SledColors =
        {
            new[] { Models.Red, C(0xF45B4E), Models.Red, C(0xF45B4E) },
            new[] { C(0x1B6FD0), C(0x35A7F0), C(0x1B6FD0), C(0x35A7F0) },
            new[] { C(0xFF6FB5), C(0xFFF0F6), C(0xFF6FB5), C(0xFFF0F6) },
            new[] { C(0x2B2350), C(0x8A5BFF, 40), C(0x2B2350), C(0x8A5BFF, 40) },
            new[] { C(0xF0443C), C(0xFFC928), C(0x35B96A), C(0x2F7FF0) },
        };
        static readonly Color32[][] TubeColors =
        {
            new[] { Models.Red, Models.White, Models.Yellow, Models.White },
            new[] { C(0x1B6FD0), Models.White, C(0x35D0E0), Models.White },
            new[] { C(0xFF6FB5), Models.White, C(0x7FE3CE), Models.White },
            new[] { C(0x2B2350), C(0x8A5BFF, 40), C(0x2B2350), C(0x35E0FF, 30) },
            new[] { C(0xF0443C), C(0xFF8A1F), C(0xFFC928), C(0x35B96A), C(0x35C8E8), C(0x2F7FF0), C(0x7A4BE0), C(0xFF6FB5) },
        };
        // Nose, front of the wing, back of the wing, tip.
        static readonly Color32[][] KiteColors =
        {
            new[] { Models.Orange, Models.Yellow, Models.Yellow, Models.Red },
            new[] { C(0x35A7F0), C(0xD8F6FF), C(0xD8F6FF), C(0x1B6FD0) },
            new[] { C(0xFF6FB5), C(0xFFF0F6), C(0xFFF0F6), C(0x7FE3CE) },
            new[] { C(0x2B2350), C(0x8A5BFF, 40), C(0x2B2350), C(0x35E0FF, 30) },
            new[] { C(0xF0443C), C(0xFFC928), C(0x35B96A), C(0x2F7FF0) },
        };

        public static LowPolyMesh RideOf(RideKind ride, int skin) =>
            skin >= Skins.Colours ? RideModels.Of(ride, skin - Skins.Colours) :
            ride == RideKind.Sled ? Sled(SledColors[skin]) : ride == RideKind.Tube ? PlaceModels.Tube(TubeColors[skin]) : PlaceModels.Glider(KiteColors[skin]);

        static LowPolyMesh Sled(Color32[] slats)
        {
            var m = new LowPolyMesh().Of(Surface.Wood);
            for (int i = 0; i < 4; i++) m.Box(new Vector3(-0.27f + i * 0.18f, 0.27f, -0.02f), new Vector3(0.165f, 0.05f, 1.3f), slats[i]);
            for (int k = -1; k <= 1; k += 2)
            {
                // Runners of bent wood that curl up at the front.
                float x = 0.28f * k;
                m.Tube(Models.WoodLight, 10, new Vector2(0.9f, 1f), V(x, 0.07f, -0.74f, 0.036f), V(x, 0.05f, -0.3f, 0.04f), V(x, 0.05f, 0.3f, 0.04f), V(x, 0.1f, 0.62f, 0.04f), V(x, 0.26f, 0.78f, 0.038f), V(x, 0.42f, 0.77f, 0.036f), V(x, 0.47f, 0.72f, 0.034f));
                for (int i = -1; i <= 1; i++) m.Tube(Models.Wood, 8, Same, V(x, 0.08f, -0.05f + i * 0.42f, 0.032f), V(x * 0.96f, 0.24f, -0.05f + i * 0.42f, 0.032f));
            }
            for (int i = -1; i <= 1; i++) m.Box(new Vector3(0, 0.225f, -0.05f + i * 0.42f), new Vector3(0.66f, 0.05f, 0.07f), Models.Wood);
            m.Tube(Models.Wood, 10, Same, V(-0.35f, 0.46f, 0.75f, 0.034f), V(0, 0.46f, 0.75f, 0.034f), V(0.35f, 0.46f, 0.75f, 0.034f));
            return m;
        }
    }
}
