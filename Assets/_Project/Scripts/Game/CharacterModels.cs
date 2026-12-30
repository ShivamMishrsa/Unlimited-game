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

        static LowPolyMesh Person(Color32 jacket, Color32 trim, Color32 collar, Color32 trousers, Color32 boots, Color32 pack, Color32 pocket, float wide = 1f)
        {
            var m = new LowPolyMesh();
            // Kneeling legs, jacket and a small backpack.
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.15f * k, 0.04f, 0.12f), new Vector3(0.21f, 0.2f, 0.6f), trousers, 0.85f);
                m.Box(new Vector3(0.15f * k, 0.02f, -0.27f), new Vector3(0.19f, 0.16f, 0.26f), boots, 0.85f);
            }
            m.Cone(new Vector3(0, 0.08f, 0), 0.31f * wide, 0.21f * wide, 0.5f, 8, jacket);
            m.Cone(new Vector3(0, 0.08f, 0), 0.325f * wide, 0.315f * wide, 0.09f, 8, trim);
            m.Cone(new Vector3(0, 0.55f, 0), 0.23f, 0.23f, 0.12f, 8, collar);
            m.Box(new Vector3(0, 0.34f, -0.29f), new Vector3(0.32f, 0.36f, 0.17f), pack, 0.85f);
            m.Box(new Vector3(0, 0.29f, -0.385f), new Vector3(0.2f, 0.14f, 0.05f), pocket);
            return m;
        }

        static LowPolyMesh Sleeve(Color32 sleeve, Color32 glove, float thick = 1f)
        {
            var m = new LowPolyMesh();
            m.Box(new Vector3(0, -0.02f, 0.21f), new Vector3(0.14f * thick, 0.15f * thick, 0.44f), sleeve);
            m.Ball(new Vector3(0, -0.02f, 0.47f), Vector3.one * (0.105f * thick), 1, glove);
            return m;
        }

        /// <summary>Skin, hair at the back, nose, cheeks, ears and a smile.</summary>
        static LowPolyMesh Face(Color32 skin, Color32 hair, Color32 nose, Color32 cheek, bool ears = true)
        {
            var m = new LowPolyMesh();
            var lit = skin; lit.a = 150;
            m.Ball(new Vector3(0, 0.2f, 0), new Vector3(0.25f, 0.24f, 0.25f), 1, lit);
            m.Ball(new Vector3(0, 0.17f, -0.05f), new Vector3(0.262f, 0.235f, 0.235f), 1, hair);
            m.Ball(new Vector3(0, 0.155f, 0.25f), Vector3.one * 0.042f, 1, nose);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.145f * k, 0.125f, 0.19f), new Vector3(0.07f, 0.045f, 0.03f), cheek);
                m.Box(new Vector3(0.064f * k, 0.098f, 0.225f), new Vector3(0.026f, 0.034f, 0.04f), Mouth);
                if (ears) m.Ball(new Vector3(0.25f * k, 0.18f, 0.02f), new Vector3(0.04f, 0.06f, 0.045f), 1, skin);
            }
            m.Box(new Vector3(0, 0.082f, 0.225f), new Vector3(0.13f, 0.024f, 0.05f), Mouth);
            return m;
        }

        static readonly Color32 Mouth = C(0x8E2F2A), Glass = C(0x6FE3F5, 90);

        // ---- Riders ----

        static Look Kai()
        {
            var head = Face(C(0xF2B58A), C(0x5A3320), C(0xE59A70), C(0xF08A7A));
            // Orange woolly hat.
            head.Cone(new Vector3(0, 0.23f, -0.01f), 0.285f, 0.275f, 0.1f, 9, Models.White);
            head.Cone(new Vector3(0, 0.32f, -0.01f), 0.265f, 0.15f, 0.16f, 9, Models.Orange);
            head.Cone(new Vector3(0, 0.48f, -0.01f), 0.15f, 0.03f, 0.07f, 9, Models.Orange);
            head.Ball(new Vector3(0, 0.6f, -0.01f), Vector3.one * 0.1f, 1, Models.White);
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
            head.Ball(new Vector3(0, 0.27f, -0.03f), new Vector3(0.272f, 0.2f, 0.25f), 1, hair);
            for (int k = -1; k <= 1; k += 2)
            {
                // Two buns and pink ear warmers.
                head.Ball(new Vector3(0.2f * k, 0.5f, -0.05f), Vector3.one * 0.125f, 1, hair);
                head.Ring(new Vector3(0.17f * k, 0.41f, -0.04f), 0.08f, 0.028f, 8, 4, pink);
                head.Ball(new Vector3(0.275f * k, 0.2f, 0f), new Vector3(0.06f, 0.095f, 0.095f), 1, pink);
            }
            var body = Person(purple, pink, Models.White, C(0x3B2F7A), Models.White, Models.White, pink);
            // A crescent moon on the backpack.
            for (int i = 0; i < 7; i++)
            {
                float a = (50f + i * 43f) * Mathf.Deg2Rad;
                body.Box(new Vector3(Mathf.Cos(a) * 0.09f, 0.42f + Mathf.Sin(a) * 0.09f, -0.385f), Vector3.one * (0.065f - Mathf.Abs(i - 3) * 0.012f), moon);
            }
            return new Look { Body = body, Head = head, Arm = Sleeve(purple, Models.White), GoggleFrame = Models.White, GoggleGlass = C(0xFF9BD0, 90), ScarfA = pink, ScarfB = Models.White };
        }

        static Look Max()
        {
            Color32 red = C(0xD8322E), green = C(0x2C9A54), beard = C(0x3A2116);
            var head = Face(C(0xC98A5E), beard, C(0xB87648), C(0xC96F54));
            // A cap worn backwards, and a beard.
            head.Cone(new Vector3(0, 0.28f, 0f), 0.285f, 0.255f, 0.12f, 10, red);
            head.Cone(new Vector3(0, 0.4f, 0f), 0.255f, 0.13f, 0.1f, 10, red);
            head.Box(new Vector3(0, 0.3f, -0.33f), new Vector3(0.36f, 0.05f, 0.24f), C(0xB02420));
            head.Ball(new Vector3(0, 0.52f, 0f), Vector3.one * 0.045f, 1, Models.White);
            head.Box(new Vector3(0, 0.03f, 0.13f), new Vector3(0.34f, 0.1f, 0.22f), beard);
            var body = Person(green, C(0x1F7A41), Models.White, C(0x4A4F5E), C(0x2A2D38), C(0x3A4152), C(0x3A4152), 1.14f);
            // A lightning bolt on the pack.
            body.Place(new Vector3(0.02f, 0.4f, -0.39f), new Vector3(0, 0, -24f)); body.Box(Vector3.zero, new Vector3(0.07f, 0.17f, 0.04f), C(0xFFE03A, 60));
            body.Place(new Vector3(-0.02f, 0.28f, -0.395f), new Vector3(0, 0, -24f)); body.Box(Vector3.zero, new Vector3(0.07f, 0.17f, 0.04f), C(0xFFE03A, 60));
            body.Place(Vector3.zero);
            return new Look { Body = body, Head = head, Arm = Sleeve(green, C(0x2A2D38), 1.15f), GoggleFrame = C(0x2A2D38), GoggleGlass = C(0xFFC04A, 90), Scarf = false };
        }

        static Look Zuri()
        {
            Color32 hair = C(0x2A1A18), yellow = C(0xFFC21A), pink = C(0xE83E7A), skin = C(0x8A5436);
            var head = Face(skin, hair, C(0x74432A), C(0xA85A44));
            // Big round curls and a bright head band.
            head.Ball(new Vector3(0, 0.33f, -0.07f), new Vector3(0.31f, 0.24f, 0.28f), 1, hair, 0.1f);
            for (int i = 0; i < 7; i++)
            {
                float a = (-20f + i * 36.6f) * Mathf.Deg2Rad;
                head.Ball(new Vector3(Mathf.Cos(a) * 0.27f, 0.32f + Mathf.Sin(a) * 0.24f, -0.12f), Vector3.one * 0.135f, 1, hair);
            }
            head.Ball(new Vector3(0, 0.3f, -0.27f), new Vector3(0.24f, 0.24f, 0.14f), 1, hair, 0.1f);
            head.Cone(new Vector3(0, 0.29f, 0.0f), 0.285f, 0.275f, 0.075f, 10, pink);
            for (int k = -1; k <= 1; k += 2) head.Ring(new Vector3(0.27f * k, 0.09f, 0.03f), 0.035f, 0.014f, 8, 4, yellow);
            var body = Person(yellow, pink, pink, C(0x2E6E8E), Models.WoodDark, C(0x2FAE8E), C(0x24907A));
            // A rolled treasure map on top of the backpack.
            body.Place(new Vector3(-0.24f, 0.56f, -0.3f), new Vector3(0, 0, -90f));
            body.Cone(Vector3.zero, 0.07f, 0.07f, 0.48f, 7, C(0xF6E2B4), C(0xD9B777));
            body.Cone(new Vector3(0, 0.2f, 0), 0.076f, 0.076f, 0.08f, 7, pink);
            body.Place(Vector3.zero);
            return new Look { Body = body, Head = head, Arm = Sleeve(yellow, pink), GoggleFrame = C(0x2E6E8E), GoggleGlass = C(0x9BF0C0, 90), Scarf = false };
        }

        static Look Pip()
        {
            Color32 dark = C(0x27396B), belly = C(0xF6FAFF, 220), beak = C(0xFF9A1F);
            var body = new LowPolyMesh();
            body.Ball(new Vector3(0, 0.3f, 0), new Vector3(0.34f, 0.4f, 0.31f), 1, dark);
            body.Ball(new Vector3(0, 0.27f, 0.07f), new Vector3(0.27f, 0.33f, 0.27f), 1, belly);
            body.Box(new Vector3(0, 0.04f, -0.36f), new Vector3(0.2f, 0.07f, 0.22f), dark, 0.7f);
            for (int k = -1; k <= 1; k += 2) body.Box(new Vector3(0.16f * k, -0.03f, 0.26f), new Vector3(0.2f, 0.08f, 0.32f), beak, 0.8f);
            var head = new LowPolyMesh();
            head.Ball(new Vector3(0, 0.2f, 0), new Vector3(0.28f, 0.27f, 0.27f), 1, dark);
            for (int k = -1; k <= 1; k += 2) head.Ball(new Vector3(0.09f * k, 0.18f, 0.08f), new Vector3(0.15f, 0.18f, 0.18f), 1, belly);
            head.Place(new Vector3(0, 0.13f, 0.2f), new Vector3(90, 0, 0)); head.Cone(Vector3.zero, 0.09f, 0f, 0.2f, 6, beak); head.Place(Vector3.zero);
            // A small tuft and a red bobble hat, too small for a penguin.
            head.Cone(new Vector3(0, 0.42f, -0.02f), 0.17f, 0.12f, 0.1f, 8, Models.Red, Models.Red);
            head.Ball(new Vector3(0, 0.57f, -0.02f), Vector3.one * 0.075f, 1, Models.White);
            var arm = new LowPolyMesh();
            arm.Box(new Vector3(0, -0.02f, 0.2f), new Vector3(0.07f, 0.2f, 0.42f), dark);
            arm.Box(new Vector3(0, -0.02f, 0.44f), new Vector3(0.055f, 0.13f, 0.12f), dark);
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
            head.Ball(new Vector3(0, 0.61f, 0), Vector3.one * 0.07f, 1, cyan);
            var arm = new LowPolyMesh();
            arm.Box(new Vector3(0, -0.02f, 0.16f), new Vector3(0.09f, 0.09f, 0.34f), dark);
            arm.Box(new Vector3(0, -0.02f, 0.36f), new Vector3(0.16f, 0.16f, 0.16f), orange);
            for (int k = -1; k <= 1; k += 2) arm.Box(new Vector3(0.055f * k, -0.02f, 0.49f), new Vector3(0.04f, 0.09f, 0.14f), steel);
            return new Look { Body = body, Head = head, Arm = arm, GoggleFrame = dark, GoggleGlass = C(0x3FE8FF, 10), Scarf = false };
        }

        static Look Yuki()
        {
            Color32 fur = C(0xEAF3FF), shade = C(0xC4DAF6), blue = C(0x7FB4EC), horn = C(0xE9C98C);
            var body = new LowPolyMesh();
            body.Ball(new Vector3(0, 0.32f, -0.03f), new Vector3(0.42f, 0.42f, 0.36f), 1, fur, 0.07f);
            body.Ball(new Vector3(0, 0.3f, 0.12f), new Vector3(0.27f, 0.3f, 0.24f), 1, blue);
            // Tufts of fur down the back.
            for (int i = 0; i < 9; i++)
            {
                body.Place(new Vector3((i % 3 - 1) * 0.2f, 0.52f - i / 3 * 0.17f, -0.32f + Mathf.Abs(i % 3 - 1) * 0.07f), new Vector3(-150, 0, 0));
                body.Cone(Vector3.zero, 0.09f, 0f, 0.17f, 5, i % 2 == 0 ? shade : fur);
            }
            body.Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2) body.Ball(new Vector3(0.19f * k, 0f, 0.18f), new Vector3(0.16f, 0.12f, 0.28f), 1, fur);
            var head = new LowPolyMesh();
            head.Ball(new Vector3(0, 0.22f, -0.02f), new Vector3(0.33f, 0.31f, 0.3f), 1, fur, 0.07f);
            head.Ball(new Vector3(0, 0.17f, 0.09f), new Vector3(0.23f, 0.2f, 0.18f), 1, blue);
            head.Ball(new Vector3(0, 0.15f, 0.265f), new Vector3(0.055f, 0.04f, 0.04f), 1, C(0x3A5F9A));
            head.Box(new Vector3(0, 0.07f, 0.23f), new Vector3(0.16f, 0.03f, 0.05f), C(0x3A5F9A));
            for (int k = -1; k <= 1; k += 2)
            {
                head.Box(new Vector3(0.05f * k, 0.09f, 0.25f), new Vector3(0.03f, 0.04f, 0.03f), Models.White);
                head.Place(new Vector3(0.22f * k, 0.42f, -0.02f), new Vector3(0, 0, -34f * k)); head.Cone(Vector3.zero, 0.075f, 0.055f, 0.13f, 6, horn);
                head.Place(new Vector3(0.293f * k, 0.527f, -0.02f), new Vector3(0, 0, 4f * k)); head.Cone(Vector3.zero, 0.057f, 0f, 0.17f, 6, C(0xF6E2B4));
            }
            head.Place(Vector3.zero);
            var arm = new LowPolyMesh();
            arm.Ball(new Vector3(0, -0.02f, 0.2f), new Vector3(0.115f, 0.12f, 0.26f), 1, fur, 0.06f);
            arm.Ball(new Vector3(0, -0.02f, 0.46f), Vector3.one * 0.125f, 1, blue);
            return new Look { Body = body, Head = head, Arm = arm, EyeZ = 0.035f, GoggleFrame = C(0x3A5F9A), GoggleGlass = C(0xFFC04A, 90), ScarfA = Models.Red, ScarfB = C(0xF45B4E) };
        }

        static Look Coco()
        {
            Color32 rust = C(0xC9502A), deep = C(0x5A2A1E), cream = C(0xFFE9CF), light = C(0xE98A4E);
            var body = new LowPolyMesh();
            body.Cone(new Vector3(0, 0.02f, 0), 0.3f, 0.2f, 0.56f, 8, rust);
            body.Ball(new Vector3(0, 0.28f, 0.1f), new Vector3(0.2f, 0.25f, 0.18f), 1, deep);
            for (int k = -1; k <= 1; k += 2) body.Box(new Vector3(0.16f * k, 0.02f, 0.14f), new Vector3(0.19f, 0.17f, 0.5f), deep, 0.85f);
            // A big striped tail, curled up behind the back.
            Vector3[] at = { new Vector3(0, 0.08f, -0.3f), new Vector3(0.03f, 0.12f, -0.46f), new Vector3(0.08f, 0.24f, -0.59f), new Vector3(0.13f, 0.4f, -0.64f), new Vector3(0.16f, 0.56f, -0.62f), new Vector3(0.17f, 0.7f, -0.56f) };
            for (int i = 0; i < at.Length; i++) body.Ball(at[i], Vector3.one * (i == 0 ? 0.11f : i == 5 ? 0.11f : 0.15f), 1, i == 5 ? deep : i % 2 == 0 ? rust : light);
            var head = new LowPolyMesh();
            head.Ball(new Vector3(0, 0.2f, 0), new Vector3(0.29f, 0.25f, 0.25f), 1, rust);
            for (int k = -1; k <= 1; k += 2)
            {
                head.Ball(new Vector3(0.13f * k, 0.12f, 0.13f), new Vector3(0.12f, 0.09f, 0.12f), 1, cream);
                head.Ball(new Vector3(0.09f * k, 0.32f, 0.17f), new Vector3(0.055f, 0.035f, 0.05f), 1, cream);
                head.Ball(new Vector3(0.21f * k, 0.41f, -0.02f), new Vector3(0.11f, 0.13f, 0.06f), 1, cream);
                head.Ball(new Vector3(0.21f * k, 0.4f, 0.02f), new Vector3(0.065f, 0.085f, 0.05f), 1, deep);
            }
            head.Ball(new Vector3(0, 0.12f, 0.2f), new Vector3(0.1f, 0.075f, 0.09f), 1, cream);
            head.Ball(new Vector3(0, 0.16f, 0.28f), new Vector3(0.04f, 0.03f, 0.03f), 1, C(0x2A1A14));
            var scarf = C(0x35B96A);
            body.Cone(new Vector3(0, 0.55f, 0), 0.22f, 0.22f, 0.11f, 8, scarf);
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
            ride == RideKind.Sled ? Sled(SledColors[skin]) : ride == RideKind.Tube ? PlaceModels.Tube(TubeColors[skin]) : PlaceModels.Glider(KiteColors[skin]);

        static LowPolyMesh Sled(Color32[] slats)
        {
            var m = new LowPolyMesh();
            for (int i = 0; i < 4; i++) m.Box(new Vector3(-0.27f + i * 0.18f, 0.27f, -0.02f), new Vector3(0.16f, 0.06f, 1.3f), slats[i]);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.28f * k, 0.06f, -0.08f), new Vector3(0.07f, 0.08f, 1.3f), Models.WoodLight);
                // Runners that curl up at the front.
                m.Place(new Vector3(0.28f * k, 0.15f, 0.64f), new Vector3(-45, 0, 0)).Box(Vector3.zero, new Vector3(0.07f, 0.08f, 0.32f), Models.WoodLight);
                m.Place(new Vector3(0.28f * k, 0.36f, 0.74f), new Vector3(-85, 0, 0)).Box(Vector3.zero, new Vector3(0.07f, 0.08f, 0.24f), Models.WoodLight);
                m.Place(Vector3.zero);
                m.Box(new Vector3(0.28f * k, 0.17f, 0.35f), new Vector3(0.06f, 0.18f, 0.08f), Models.Wood);
                m.Box(new Vector3(0.28f * k, 0.17f, -0.45f), new Vector3(0.06f, 0.18f, 0.08f), Models.Wood);
            }
            m.Box(new Vector3(0, 0.46f, 0.75f), new Vector3(0.66f, 0.06f, 0.06f), Models.Wood);
            return m;
        }
    }
}
