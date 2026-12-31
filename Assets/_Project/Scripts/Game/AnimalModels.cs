using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    public enum AnimalKind
    {
        Penguin, PolarBear, Seal, Fox, Camel, Meerkat, Lizard, Vulture, Salamander, Tortoise, FireBird, Cat, Dog, Duck, Pigeon,
        Flamingo, Crocodile, Monkey, Parrot, Bat, IcePenguin, Goat, Eagle, Sheep, Dove, Whale, NeonCat, RobotDog, NightDrone
    }

    /// <summary>Animals beside the track. All of them look along +z and stand on y = 0. The shader moves their legs and wings.</summary>
    public static class AnimalModels
    {
        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
        static readonly Color32 Black = C(0x1B1B20), Shine = C(0xFFFFFF, 60);

        static Vector4 P(float x, float y, float z, float w) => new Vector4(x, y, z, w);

        public static LowPolyMesh Of(AnimalKind kind, bool far = false)
        {
            // Small and beside the track: few triangles are enough.
            bool fine = LowPolyMesh.FineByDefault;
            LowPolyMesh.FineByDefault = false; LowPolyMesh.Simpler = far ? 2 : 1;
            var m = Make(kind);
            LowPolyMesh.Simpler = 0;
            LowPolyMesh.FineByDefault = fine;
            return m;
        }

        static LowPolyMesh Make(AnimalKind kind)
        {
            switch (kind)
            {
                case AnimalKind.Penguin: return Penguin(C(0x242B3D), C(0xF6F3EA), C(0xF7A62B), 1f);
                case AnimalKind.IcePenguin: return Penguin(C(0x2C4F86), C(0xEAF6FF), C(0xFFC23A), 0.8f);
                case AnimalKind.PolarBear: return Bear();
                case AnimalKind.Seal: return Seal();
                case AnimalKind.Fox:
                    return Beast(new Look { Coat = C(0xF4F6FC), Belly = C(0xFFFFFF), Dark = C(0xCAD3E4), Length = 0.8f, Fat = 0.2f, Leg = 0.3f, Thick = 0.055f, Neck = 0.2f, Head = 0.17f, Snout = 0.2f, Ears = 1, Tail = 0.7f, TailFat = 0.13f });
                case AnimalKind.Dog:
                    return Beast(new Look { Coat = C(0xC98B4E), Belly = C(0xF3E3C8), Dark = C(0x7A4A28), Length = 0.8f, Fat = 0.2f, Leg = 0.36f, Thick = 0.06f, Neck = 0.26f, Head = 0.17f, Snout = 0.17f, Ears = 2, Tail = 0.4f, TailFat = 0.05f, TailUp = 0.35f, Collar = C(0xE8413C) });
                case AnimalKind.RobotDog: return RobotDog();
                case AnimalKind.Goat:
                    return Beast(new Look { Coat = C(0xE9DCC6), Belly = C(0xF6EEDF), Dark = C(0x6A4F3C), Length = 0.95f, Fat = 0.27f, Leg = 0.45f, Thick = 0.06f, Neck = 0.42f, Head = 0.16f, Snout = 0.22f, Ears = 3, Tail = 0.16f, TailFat = 0.05f, TailUp = 0.1f, Horns = 1, Beard = true });
                case AnimalKind.Camel: return Camel();
                case AnimalKind.Sheep: return Sheep();
                case AnimalKind.Meerkat: return Meerkat();
                case AnimalKind.Lizard: return Lizard(C(0x6FA04A), C(0xE8D27A), C(0x3E6B34), 1f, false);
                case AnimalKind.Salamander: return Lizard(C(0x241C26), C(0xFF8A1E, 0), C(0xFFC23A, 0), 1.35f, true);
                case AnimalKind.Crocodile: return Crocodile();
                case AnimalKind.Tortoise: return Tortoise();
                case AnimalKind.Cat: return Cat(C(0xE8963E), C(0xFFF1DC), C(0xB96A22), C(0x2E7D4A));
                case AnimalKind.NeonCat: return Cat(C(0x2A2650), C(0x4A4486), C(0x1A1736), C(0x38F0FF, 0));
                case AnimalKind.Duck: return Duck();
                case AnimalKind.Flamingo: return Flamingo();
                case AnimalKind.Monkey: return Monkey();
                case AnimalKind.Bat: return Flyer(C(0x3A3358), C(0x5A4E8C), C(0x2A2444), 0.55f, 0);
                case AnimalKind.Vulture: return Flyer(C(0x4A3528), C(0x6A4C36), C(0x241A16), 1.15f, 1, C(0xE7A08A));
                case AnimalKind.Eagle: return Flyer(C(0x4A372C), C(0x6B4E3A), C(0x221C1C), 1.1f, 1, C(0xF4F1EA));
                case AnimalKind.Pigeon: return Flyer(C(0x8D95A8), C(0xB6BDCC), C(0x4C5364), 0.5f, 1, C(0x5F7A86));
                case AnimalKind.Dove: return Flyer(C(0xFFFFFF), C(0xFFFFFF), C(0xE6DDF4), 0.6f, 1);
                case AnimalKind.Parrot: return Flyer(C(0xE23A34), C(0xF5B81E), C(0x2468C8), 0.6f, 2, C(0xE23A34));
                case AnimalKind.FireBird: return Flyer(C(0xFF6A14, 40), C(0xFFB42A, 0), C(0xFF4A0A, 0), 0.95f, 2, C(0xFFD45A, 0));
                case AnimalKind.Whale: return Whale();
                default: return WorldModels.SmallDrone();
            }
        }

        static void Eyes(LowPolyMesh m, Vector3 at, float size, Color32? color = null)
        {
            var step = m.Step; m.Step = 0f;
            for (int k = -1; k <= 1; k += 2)
            {
                var p = new Vector3(at.x * k, at.y, at.z);
                m.Of(Surface.Plain).Ball(p, Vector3.one * size, 1, color ?? Black);
                m.Ball(p + new Vector3(0.25f * k, 0.45f, 0.6f) * size, Vector3.one * (size * 0.36f), 0, Shine);
            }
            m.Of(null); m.Step = step;
        }

        sealed class Look
        {
            public Color32 Coat, Belly, Dark;
            public float Length, Fat, Leg, Thick, Neck, Head, Snout, Tail, TailFat, TailUp = -0.05f;
            public int Ears, Horns;                                   // ears: 0 round, 1 pointed, 2 hanging, 3 sideways
            public bool Beard;
            public Color32? Collar;
        }

        /// <summary>Four legs, a body, a neck and a head; the numbers make a fox, a dog or a goat out of it.</summary>
        static LowPolyMesh Beast(Look a)
        {
            var m = new LowPolyMesh().Of(Surface.Fur);
            float y = a.Leg + a.Fat * 0.8f, end = a.Length * 0.5f;
            m.Tube(a.Coat, 9, new Vector2(1f, 1.05f), P(0, y, -end, a.Fat * 0.86f), P(0, y + 0.01f, -end * 0.3f, a.Fat * 0.92f), P(0, y, end * 0.5f, a.Fat * 1.05f), P(0, y + 0.04f, end, a.Fat * 0.8f));
            m.Ball(new Vector3(0, y - a.Fat * 0.42f, 0.02f), new Vector3(a.Fat * 0.72f, a.Fat * 0.66f, end * 0.85f), 1, a.Belly);
            Legs(m, a.Coat, a.Dark, a.Fat * 0.56f, end * 0.8f, a.Leg + a.Fat * 0.4f, a.Thick);
            var head = new Vector3(0, y + a.Neck + a.Head * 0.4f, end + a.Neck * 0.62f);
            m.Tube(a.Coat, 8, Vector2.one, P(0, y + a.Fat * 0.2f, end * 0.8f, a.Fat * 0.72f), P(0, y + a.Neck * 0.55f, end + a.Neck * 0.3f, a.Head * 0.85f), P(0, head.y, head.z - a.Head * 0.2f, a.Head * 0.72f));
            Head(m, a, head);
            if (a.Collar.HasValue) m.Place(new Vector3(0, y + a.Neck * 0.6f, end + a.Neck * 0.32f), new Vector3(38, 0, 0)).Of(Surface.Plain).Ring(Vector3.zero, a.Head * 0.86f, 0.03f, 10, 4, a.Collar.Value).Of(Surface.Fur).Place(Vector3.zero);
            m.Tube(a.Coat, 7, Vector2.one, P(0, y + a.Fat * 0.4f, -end, a.TailFat * 0.6f), P(0, y + a.Fat * 0.5f + a.TailUp * 0.5f, -end - a.Tail * 0.4f, a.TailFat), P(0, y + a.Fat * 0.4f + a.TailUp, -end - a.Tail * 0.85f, a.TailFat * 0.8f));
            return m.Of(null);
        }

        static void Legs(LowPolyMesh m, Color32 coat, Color32 foot, float x, float z, float height, float thick)
        {
            for (int k = 0; k < 4; k++)
            {
                float side = (k & 1) == 0 ? -1f : 1f, front = (k & 2) == 0 ? -1f : 1f;
                m.Step = side * front * 0.25f;
                m.Tube(coat, 6, Vector2.one, P(x * side, height, z * front, thick * 1.45f), P(x * side, height * 0.5f, z * front - 0.02f, thick), P(x * side, 0.07f, z * front, thick * 0.9f));
                m.Ball(new Vector3(x * side, 0.05f, z * front + thick * 0.4f), new Vector3(thick * 1.15f, 0.06f, thick * 1.5f), 1, foot);
            }
            m.Step = 0f;
        }

        static void Head(LowPolyMesh m, Look a, Vector3 at)
        {
            float r = a.Head;
            m.Ball(at, new Vector3(r, r * 0.95f, r * 1.05f), 2, a.Coat);
            m.Tube(a.Belly, 7, new Vector2(1f, 0.85f), P(0, at.y - r * 0.2f, at.z + r * 0.5f, r * 0.62f), P(0, at.y - r * 0.26f, at.z + r * 0.6f + a.Snout * 0.6f, r * 0.42f), P(0, at.y - r * 0.28f, at.z + r * 0.6f + a.Snout, r * 0.3f));
            m.Of(Surface.Plain).Ball(new Vector3(0, at.y - r * 0.14f, at.z + r * 0.72f + a.Snout), Vector3.one * (r * 0.2f), 1, Black).Of(Surface.Fur);
            Eyes(m, new Vector3(r * 0.52f, at.y + r * 0.24f, at.z + r * 0.8f), r * 0.17f);
            m.Of(Surface.Fur);
            for (int k = -1; k <= 1; k += 2)
            {
                if (a.Ears == 0) m.Ball(new Vector3(r * 0.72f * k, at.y + r * 0.78f, at.z - r * 0.1f), new Vector3(r * 0.32f, r * 0.34f, r * 0.18f), 1, a.Dark);
                else if (a.Ears == 1) m.Place(new Vector3(r * 0.55f * k, at.y + r * 0.6f, at.z - r * 0.1f), new Vector3(-8, 0, -16f * k)).Cone(Vector3.zero, r * 0.36f, 0.01f, r * 0.95f, 6, a.Coat).Place(Vector3.zero);
                else m.Tube(a.Dark, 6, new Vector2(1f, 0.5f), P(r * 0.75f * k, at.y + r * 0.6f, at.z - r * 0.1f, r * 0.24f), P(r * (a.Ears == 2 ? 1.1f : 1.5f) * k, at.y + (a.Ears == 2 ? 0f : r * 0.5f), at.z - r * 0.1f, r * 0.3f), P(r * (a.Ears == 2 ? 1.1f : 1.9f) * k, at.y - r * (a.Ears == 2 ? 0.7f : -0.3f), at.z - r * 0.05f, r * 0.18f));
                if (a.Horns > 0) m.Of(Surface.Wood).Tube(a.Dark, 6, Vector2.one, P(r * 0.35f * k, at.y + r * 0.75f, at.z, r * 0.24f), P(r * 0.55f * k, at.y + r * 1.9f, at.z - r * 0.7f, r * 0.17f), P(r * 0.85f * k, at.y + r * 1.9f, at.z - r * 1.9f, r * 0.07f)).Of(Surface.Fur);
            }
            if (a.Beard) m.Tube(a.Belly, 5, Vector2.one, P(0, at.y - r * 0.6f, at.z + a.Snout * 0.7f, r * 0.24f), P(0, at.y - r * 1.4f, at.z + a.Snout * 0.65f, r * 0.08f));
        }

        static LowPolyMesh Bear()
        {
            var a = new Look { Coat = C(0xF3EFE2), Belly = C(0xFBF8EF), Dark = C(0xD8D0BC), Length = 1.7f, Fat = 0.52f, Leg = 0.5f, Thick = 0.17f, Neck = 0.3f, Head = 0.33f, Snout = 0.26f, Ears = 0, Tail = 0.12f, TailFat = 0.08f };
            var m = Beast(a);
            return m;
        }

        static LowPolyMesh Penguin(Color32 back, Color32 front, Color32 beak, float size)
        {
            var m = new LowPolyMesh();
            var fur = m.Of(Surface.Cloth);
            fur.Tube(back, 11, new Vector2(1f, 0.92f), P(0, 0.16f, 0, 0.24f), P(0, 0.42f, 0, 0.31f), P(0, 0.72f, 0, 0.25f), P(0, 0.98f, 0.02f, 0.2f), P(0, 1.1f, 0.03f, 0.17f));
            fur.Tube(front, 9, new Vector2(1f, 0.8f), P(0, 0.14f, 0.09f, 0.18f), P(0, 0.42f, 0.115f, 0.25f), P(0, 0.72f, 0.08f, 0.185f), P(0, 0.84f, 0.07f, 0.1f));
            for (int k = -1; k <= 1; k += 2)
            {
                // Yellow cheeks, wings held away from the body, big flat feet.
                fur.Ball(new Vector3(0.125f * k, 0.98f, 0.09f), new Vector3(0.075f, 0.1f, 0.09f), 1, k * k > 0 ? beak : front);
                fur.Tube(back, 6, new Vector2(0.45f, 1f), P(0.26f * k, 0.78f, 0, 0.09f), P(0.38f * k, 0.55f, -0.02f, 0.11f), P(0.46f * k, 0.32f, -0.03f, 0.06f));
                m.Step = 0.25f * k;
                m.Of(Surface.Plain).Ball(new Vector3(0.13f * k, 0.05f, 0.12f), new Vector3(0.11f, 0.05f, 0.17f), 1, beak);
                m.Step = 0f; m.Of(Surface.Cloth);
            }
            m.Place(new Vector3(0, 1.04f, 0.17f), new Vector3(96, 0, 0)).Of(Surface.Plain).Cone(Vector3.zero, 0.055f, 0.01f, 0.2f, 6, beak).Place(Vector3.zero);
            Eyes(m, new Vector3(0.085f, 1.12f, 0.165f), 0.032f);
            m.Of(Surface.Cloth).Place(new Vector3(0, 0.16f, -0.2f), new Vector3(-125, 0, 0)).Cone(Vector3.zero, 0.08f, 0.02f, 0.2f, 6, back);
            return Scaled(m.Place(Vector3.zero).Of(null), size);
        }

        static LowPolyMesh Scaled(LowPolyMesh model, float size)
        {
            if (size == 1f) return model;
            var m = new LowPolyMesh();
            m.Append(model, Matrix4x4.Scale(Vector3.one * size));
            return m;
        }

        static LowPolyMesh Seal()
        {
            var m = new LowPolyMesh().Of(Surface.Cloth); Color32 c = C(0x7D8AA2), light = C(0xB9C4D6), d = C(0x59657C);
            m.Tube(c, 10, new Vector2(1f, 0.85f), P(0, 0.12f, -1.05f, 0.09f), P(0, 0.24f, -0.55f, 0.27f), P(0, 0.33f, 0.05f, 0.38f), P(0, 0.52f, 0.5f, 0.28f), P(0, 0.76f, 0.72f, 0.21f));
            m.Tube(light, 8, new Vector2(1f, 0.7f), P(0, 0.12f, -0.5f, 0.18f), P(0, 0.2f, 0.1f, 0.29f), P(0, 0.42f, 0.6f, 0.19f));
            m.Ball(new Vector3(0, 0.86f, 0.78f), new Vector3(0.2f, 0.19f, 0.22f), 2, c); m.Ball(new Vector3(0, 0.8f, 0.96f), new Vector3(0.12f, 0.09f, 0.09f), 1, light);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Tube(d, 6, new Vector2(1f, 0.3f), P(0.3f * k, 0.22f, 0.32f, 0.12f), P(0.52f * k, 0.08f, 0.22f, 0.14f), P(0.68f * k, 0.05f, 0.08f, 0.08f));
                m.Tube(d, 6, new Vector2(1f, 0.3f), P(0.04f * k, 0.12f, -1.05f, 0.08f), P(0.18f * k, 0.12f, -1.28f, 0.12f), P(0.24f * k, 0.12f, -1.42f, 0.06f));
            }
            for (int i = 0; i < 6; i++) m.Ball(new Vector3((i % 2 * 2 - 1) * 0.2f, 0.52f + (i % 3) * 0.03f, -0.4f + i * 0.13f), new Vector3(0.06f, 0.04f, 0.07f), 0, d);
            m.Of(Surface.Plain).Ball(new Vector3(0, 0.85f, 1.03f), new Vector3(0.05f, 0.035f, 0.035f), 1, Black);
            Eyes(m, new Vector3(0.1f, 0.92f, 0.94f), 0.042f);
            return m;
        }

        static LowPolyMesh Camel()
        {
            Color32 coat = C(0xCB9A5C), dark = C(0x8E6236), belly = C(0xDDB47C);
            var m = new LowPolyMesh().Of(Surface.Cloth);
            const float y = 1.55f;
            m.Tube(coat, 10, new Vector2(1f, 1.1f), P(0, y, -0.8f, 0.3f), P(0, y + 0.08f, -0.3f, 0.4f), P(0, y + 0.04f, 0.3f, 0.4f), P(0, y, 0.85f, 0.28f));
            m.Ball(new Vector3(0, y + 0.42f, -0.12f), new Vector3(0.27f, 0.42f, 0.36f), 2, coat); m.Ball(new Vector3(0, y + 0.74f, -0.12f), new Vector3(0.14f, 0.13f, 0.18f), 1, dark);
            Legs(m, coat, dark, 0.24f, 0.7f, y, 0.085f);
            m.Tube(coat, 8, Vector2.one, P(0, y - 0.02f, 0.8f, 0.25f), P(0, y - 0.05f, 1.2f, 0.17f), P(0, y + 0.45f, 1.45f, 0.13f), P(0, y + 0.85f, 1.42f, 0.13f));
            Head(m, new Look { Coat = coat, Belly = belly, Dark = dark, Head = 0.18f, Snout = 0.3f, Ears = 0 }, new Vector3(0, y + 0.95f, 1.5f));
            m.Tube(dark, 5, Vector2.one, P(0, y + 0.1f, -1f, 0.04f), P(0, y - 0.4f, -1.14f, 0.035f), P(0, y - 0.62f, -1.12f, 0.07f));
            // A saddle cloth with stripes and tassels.
            m.Of(Surface.Cloth);
            for (int k = -1; k <= 1; k += 2)
                for (int i = 0; i < 4; i++)
                {
                    var c = i % 2 == 0 ? C(0xC6323E) : C(0xF2C14A);
                    float z = -0.42f + i * 0.2f; var a = new Vector3(0.43f * k, y - 0.32f, z); var b = new Vector3(0.45f * k, y + 0.12f, z); var top = new Vector3(0.3f * k, y + 0.5f, z); var on = new Vector3(0, 0, 0.2f);
                    m.Sheet(a, b, b + on, c); m.Sheet(a, b + on, a + on, c); m.Sheet(b, top, top + on, c); m.Sheet(b, top + on, b + on, c);
                    m.Ball(new Vector3(0.44f * k, y - 0.38f, z + 0.1f), Vector3.one * 0.045f, 0, C(0x1B8FA6));
                }
            return m.Of(null);
        }

        static LowPolyMesh Sheep()
        {
            var m = new LowPolyMesh().Of(Surface.Fur); Color32 wool = C(0xFFFDF8), dark = C(0x4A4252);
            m.Ball(new Vector3(0, 0.6f, 0), new Vector3(0.36f, 0.34f, 0.48f), 2, wool, 0.09f);
            for (int i = 0; i < 9; i++) { float a = i * 2.4f, h = 0.45f + (i % 4) * 0.13f; m.Ball(new Vector3(Mathf.Cos(a) * 0.3f, h, Mathf.Sin(a) * 0.4f), Vector3.one * 0.19f, 1, wool, 0.06f); }
            Legs(m, dark, Black, 0.2f, 0.28f, 0.42f, 0.055f);
            m.Ball(new Vector3(0, 0.84f, 0.58f), new Vector3(0.14f, 0.17f, 0.2f), 2, dark); m.Ball(new Vector3(0, 1f, 0.5f), new Vector3(0.17f, 0.12f, 0.15f), 1, wool, 0.08f);
            for (int k = -1; k <= 1; k += 2) m.Tube(dark, 5, new Vector2(1f, 0.5f), P(0.12f * k, 0.92f, 0.52f, 0.05f), P(0.26f * k, 0.88f, 0.5f, 0.055f), P(0.32f * k, 0.82f, 0.5f, 0.03f));
            Eyes(m, new Vector3(0.09f, 0.9f, 0.73f), 0.04f, C(0xFFFFFF)); Eyes(m, new Vector3(0.095f, 0.9f, 0.76f), 0.022f);
            return m.Of(null);
        }

        static LowPolyMesh Meerkat()
        {
            var m = new LowPolyMesh().Of(Surface.Cloth); Color32 c = C(0xC79A62), light = C(0xF0DDB8), d = C(0x5E422C);
            m.Tube(c, 8, Vector2.one, P(0, 0.12f, 0, 0.12f), P(0, 0.32f, 0, 0.13f), P(0, 0.58f, 0.01f, 0.095f), P(0, 0.74f, 0.03f, 0.075f));
            m.Tube(light, 7, new Vector2(1f, 0.7f), P(0, 0.16f, 0.05f, 0.08f), P(0, 0.34f, 0.06f, 0.095f), P(0, 0.56f, 0.05f, 0.065f));
            m.Ball(new Vector3(0, 0.82f, 0.05f), new Vector3(0.1f, 0.09f, 0.11f), 1, c);
            m.Tube(light, 6, Vector2.one, P(0, 0.8f, 0.12f, 0.055f), P(0, 0.785f, 0.2f, 0.035f)); m.Of(Surface.Plain).Ball(new Vector3(0, 0.79f, 0.23f), Vector3.one * 0.022f, 0, Black).Of(Surface.Cloth);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.055f * k, 0.845f, 0.12f), new Vector3(0.035f, 0.035f, 0.025f), 1, d); m.Ball(new Vector3(0.095f * k, 0.86f, 0.02f), new Vector3(0.03f, 0.035f, 0.02f), 0, d);
                m.Tube(c, 5, Vector2.one, P(0.1f * k, 0.6f, 0.04f, 0.03f), P(0.1f * k, 0.45f, 0.11f, 0.026f), P(0.05f * k, 0.42f, 0.15f, 0.024f));
                m.Ball(new Vector3(0.09f * k, 0.04f, 0.05f), new Vector3(0.05f, 0.04f, 0.1f), 1, c);
            }
            Eyes(m, new Vector3(0.055f, 0.85f, 0.14f), 0.018f);
            m.Of(Surface.Cloth).Tube(c, 5, Vector2.one, P(0, 0.12f, -0.08f, 0.04f), P(0, 0.05f, -0.3f, 0.032f), P(0, 0.05f, -0.5f, 0.02f));
            return Scaled(m.Of(null), 1.25f);
        }

        static LowPolyMesh Lizard(Color32 body, Color32 spots, Color32 back, float size, bool glow)
        {
            var m = new LowPolyMesh().Of(Surface.Cloth);
            m.Tube(body, 8, new Vector2(1f, 0.7f), P(0.16f, 0.06f, -1.1f, 0.02f), P(-0.1f, 0.08f, -0.7f, 0.06f), P(0, 0.14f, -0.25f, 0.13f), P(0, 0.16f, 0.1f, 0.15f), P(0, 0.18f, 0.4f, 0.09f));
            m.Ball(new Vector3(0, 0.21f, 0.55f), new Vector3(0.12f, 0.085f, 0.17f), 1, body);
            for (int k = 0; k < 4; k++)
            {
                float side = (k & 1) == 0 ? -1f : 1f, z = (k & 2) == 0 ? -0.22f : 0.24f;
                m.Tube(body, 5, Vector2.one, P(0.1f * side, 0.14f, z, 0.05f), P(0.27f * side, 0.16f, z + 0.05f, 0.036f), P(0.33f * side, 0.03f, z + 0.1f, 0.036f));
            }
            m.Of(Surface.Plain);
            for (int i = 0; i < 9; i++) { float z = 0.34f - i * 0.12f; m.Ball(new Vector3((i % 3 - 1) * 0.06f, 0.155f + 0.095f * (1f - Mathf.Abs(z) * 0.9f) - Mathf.Abs(i % 3 - 1) * 0.02f, z), new Vector3(0.045f, 0.02f, 0.05f), 0, i % 2 == 0 ? spots : back); }
            Eyes(m, new Vector3(0.085f, 0.27f, 0.6f), 0.03f, glow ? C(0xFFE08A, 0) : (Color32?)null);
            return Scaled(m.Of(null), size);
        }

        static LowPolyMesh Crocodile()
        {
            var m = new LowPolyMesh().Of(Surface.Cloth); Color32 c = C(0x5E7A3A), d = C(0x40582A), light = C(0xCFC98A);
            m.Tube(c, 9, new Vector2(1f, 0.62f), P(0.35f, 0.1f, -2.1f, 0.03f), P(0.05f, 0.14f, -1.4f, 0.13f), P(0, 0.24f, -0.6f, 0.31f), P(0, 0.27f, 0.2f, 0.34f), P(0, 0.26f, 0.8f, 0.22f));
            m.Tube(light, 7, new Vector2(1f, 0.5f), P(0, 0.1f, -0.9f, 0.16f), P(0, 0.13f, 0f, 0.29f), P(0, 0.16f, 0.8f, 0.18f));
            m.Tube(c, 8, new Vector2(1f, 0.5f), P(0, 0.34f, 0.85f, 0.22f), P(0, 0.33f, 1.3f, 0.17f), P(0, 0.31f, 1.75f, 0.13f)); m.Tube(d, 8, new Vector2(1f, 0.4f), P(0, 0.17f, 0.85f, 0.2f), P(0, 0.15f, 1.3f, 0.155f), P(0, 0.14f, 1.7f, 0.12f));
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.12f * k, 0.46f, 0.98f), new Vector3(0.08f, 0.09f, 0.1f), 1, c); m.Ball(new Vector3(0.07f * k, 0.39f, 1.74f), Vector3.one * 0.04f, 0, d);
                for (int i = 0; i < 5; i++) m.Place(new Vector3((0.15f - i * 0.006f) * k, 0.26f, 1.1f + i * 0.15f), new Vector3(180, 0, 0)).Of(Surface.Plain).Cone(Vector3.zero, 0.022f, 0f, 0.08f, 4, Models.White).Of(Surface.Cloth);
                m.Place(Vector3.zero);
                for (int i = 0; i < 2; i++) m.Tube(d, 6, Vector2.one, P(0.26f * k, 0.22f, -0.5f + i * 1f, 0.11f), P(0.5f * k, 0.2f, -0.45f + i * 1f, 0.08f), P(0.56f * k, 0.05f, -0.35f + i * 1f, 0.08f));
            }
            for (int i = 0; i < 11; i++) for (int k = -1; k <= 1; k += 2) { float z = 0.75f - i * 0.23f, h = i < 6 ? 0.42f - Mathf.Abs(z) * 0.06f : 0.42f - (i - 5) * 0.045f; m.Cone(new Vector3(0.07f * k * (i < 8 ? 1f : 0.4f) + (i > 7 ? (i - 7) * 0.05f : 0f), h - 0.03f, z), 0.055f, 0f, 0.11f, 4, d); }
            Eyes(m, new Vector3(0.15f, 0.49f, 1.05f), 0.036f, C(0xF7D046));
            return m.Of(null);
        }

        static LowPolyMesh Tortoise()
        {
            var m = new LowPolyMesh(); Color32 shell = C(0x3C2C34), skin = C(0x7A6470);
            m.Of(Surface.Rock).Ball(new Vector3(0, 0.36f, 0), new Vector3(0.52f, 0.42f, 0.62f), 2, shell).Of(Surface.Lava);
            // Lava shines between the plates.
            m.Ball(new Vector3(0, 0.33f, 0), new Vector3(0.545f, 0.13f, 0.645f), 1, WorldModels.Lava).Of(Surface.Rock);
            for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 3f; var way = i == 6 ? Vector3.up : new Vector3(Mathf.Cos(a) * 0.62f, 0.78f, Mathf.Sin(a) * 0.62f); m.Place(new Vector3(way.x * 0.52f, 0.36f + way.y * 0.4f, way.z * 0.62f), Quaternion.FromToRotation(Vector3.up, way).eulerAngles).Cone(Vector3.down * 0.02f, 0.2f, 0.12f, 0.08f, 6, C(0x5E4650), C(0x7E6470)); }
            m.Place(Vector3.zero).Of(Surface.Cloth);
            Legs(m, skin, shell, 0.36f, 0.4f, 0.3f, 0.1f);
            m.Tube(skin, 7, Vector2.one, P(0, 0.3f, 0.55f, 0.12f), P(0, 0.42f, 0.78f, 0.1f)); m.Ball(new Vector3(0, 0.48f, 0.9f), new Vector3(0.14f, 0.13f, 0.17f), 1, skin);
            Eyes(m, new Vector3(0.1f, 0.53f, 0.99f), 0.032f, C(0xFFC23A, 0));
            return m.Of(null);
        }

        static LowPolyMesh Cat(Color32 coat, Color32 light, Color32 dark, Color32 eye)
        {
            var m = new LowPolyMesh().Of(Surface.Cloth);
            m.Tube(coat, 9, Vector2.one, P(0, 0.17f, -0.1f, 0.2f), P(0, 0.34f, -0.04f, 0.18f), P(0, 0.56f, 0.06f, 0.12f));
            m.Tube(light, 7, new Vector2(1f, 0.7f), P(0, 0.2f, 0.07f, 0.1f), P(0, 0.42f, 0.11f, 0.09f));
            m.Ball(new Vector3(0, 0.72f, 0.1f), new Vector3(0.165f, 0.145f, 0.15f), 2, coat); m.Ball(new Vector3(0, 0.67f, 0.22f), new Vector3(0.075f, 0.055f, 0.05f), 1, light);
            m.Of(Surface.Plain).Ball(new Vector3(0, 0.695f, 0.27f), new Vector3(0.02f, 0.015f, 0.015f), 0, C(0xE07A8A)).Of(Surface.Cloth);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Place(new Vector3(0.095f * k, 0.81f, 0.08f), new Vector3(0, 0, -14f * k)).Cone(Vector3.zero, 0.065f, 0f, 0.15f, 5, coat); m.Place(Vector3.zero);
                m.Tube(coat, 5, Vector2.one, P(0.08f * k, 0.36f, 0.12f, 0.055f), P(0.075f * k, 0.05f, 0.18f, 0.045f)); m.Ball(new Vector3(0.075f * k, 0.035f, 0.22f), new Vector3(0.05f, 0.035f, 0.065f), 0, light);
                m.Ball(new Vector3(0.16f * k, 0.12f, -0.02f), new Vector3(0.09f, 0.13f, 0.17f), 1, coat);
            }
            for (int i = 0; i < 3; i++) m.Ball(new Vector3(0, 0.3f + i * 0.12f, -0.225f + i * 0.055f), new Vector3(0.12f - i * 0.02f, 0.025f, 0.05f), 0, dark);
            m.Tube(coat, 6, Vector2.one, P(0.06f, 0.08f, -0.26f, 0.045f), P(0.26f, 0.06f, -0.3f, 0.045f), P(0.36f, 0.14f, -0.12f, 0.04f), P(0.36f, 0.28f, -0.1f, 0.03f));
            Eyes(m, new Vector3(0.07f, 0.745f, 0.225f), 0.03f, eye);
            return Scaled(m.Of(null), 1.2f);
        }

        static LowPolyMesh Duck()
        {
            var m = new LowPolyMesh().Of(Surface.Cloth); Color32 c = C(0xB79B7A), green = C(0x1E7A4C), white = C(0xF2EEE4);
            m.Tube(c, 9, new Vector2(1f, 0.8f), P(0, 0.24f, -0.42f, 0.04f), P(0, 0.14f, -0.24f, 0.15f), P(0, 0.12f, 0.05f, 0.2f), P(0, 0.16f, 0.26f, 0.12f));
            m.Tube(white, 7, Vector2.one, P(0, 0.2f, 0.24f, 0.085f), P(0, 0.31f, 0.28f, 0.066f)); m.Tube(green, 7, Vector2.one, P(0, 0.33f, 0.28f, 0.066f), P(0, 0.45f, 0.3f, 0.085f)); m.Ball(new Vector3(0, 0.48f, 0.31f), new Vector3(0.095f, 0.09f, 0.11f), 1, green);
            m.Tube(C(0xF2B52E), 6, new Vector2(1f, 0.4f), P(0, 0.46f, 0.39f, 0.05f), P(0, 0.45f, 0.5f, 0.055f));
            for (int k = -1; k <= 1; k += 2) m.Ball(new Vector3(0.16f * k, 0.18f, -0.06f), new Vector3(0.055f, 0.1f, 0.22f), 1, C(0x8C7458));
            Eyes(m, new Vector3(0.07f, 0.51f, 0.37f), 0.018f);
            return Scaled(m.Of(null), 1.3f);
        }

        static LowPolyMesh Flamingo()
        {
            var m = new LowPolyMesh().Of(Surface.Cloth); Color32 c = C(0xFF8FA6), light = C(0xFFB9C6), leg = C(0xE8748C);
            m.Tube(c, 9, new Vector2(1f, 0.9f), P(0, 1.02f, -0.42f, 0.05f), P(0, 1f, -0.18f, 0.19f), P(0, 1.02f, 0.1f, 0.2f), P(0, 1.1f, 0.26f, 0.1f));
            m.Tube(c, 7, Vector2.one, P(0, 1.08f, 0.22f, 0.085f), P(0, 1.2f, 0.42f, 0.055f), P(0, 1.45f, 0.34f, 0.048f), P(0, 1.68f, 0.26f, 0.046f), P(0, 1.84f, 0.36f, 0.055f));
            m.Ball(new Vector3(0, 1.85f, 0.4f), new Vector3(0.075f, 0.075f, 0.1f), 1, light); m.Of(Surface.Plain).Tube(C(0xF6E6D8), 6, Vector2.one, P(0, 1.84f, 0.47f, 0.045f), P(0, 1.8f, 0.55f, 0.035f)).Tube(Black, 6, Vector2.one, P(0, 1.79f, 0.56f, 0.034f), P(0, 1.72f, 0.58f, 0.014f)).Of(Surface.Cloth);
            for (int k = -1; k <= 1; k += 2) m.Ball(new Vector3(0.17f * k, 1.04f, -0.1f), new Vector3(0.05f, 0.12f, 0.26f), 1, light);
            // One leg down, one pulled up.
            m.Tube(leg, 5, Vector2.one, P(0.05f, 0.92f, 0, 0.032f), P(0.05f, 0.5f, -0.03f, 0.024f), P(0.05f, 0.03f, 0, 0.022f)); m.Ball(new Vector3(0.05f, 0.03f, 0.06f), new Vector3(0.06f, 0.025f, 0.09f), 0, leg);
            m.Tube(leg, 5, Vector2.one, P(-0.06f, 0.92f, 0, 0.032f), P(-0.06f, 0.68f, 0.2f, 0.024f), P(-0.06f, 0.62f, -0.06f, 0.022f));
            Eyes(m, new Vector3(0.062f, 1.88f, 0.43f), 0.016f);
            return m.Of(null);
        }

        static LowPolyMesh Monkey()
        {
            var m = new LowPolyMesh().Of(Surface.Fur); Color32 c = C(0x7A4E2E), light = C(0xE9C49A), d = C(0x5A3820);
            m.Tube(c, 9, Vector2.one, P(0, 0.16f, -0.04f, 0.19f), P(0, 0.38f, 0, 0.2f), P(0, 0.6f, 0.03f, 0.14f)); m.Ball(new Vector3(0, 0.36f, 0.12f), new Vector3(0.13f, 0.18f, 0.1f), 1, light);
            m.Ball(new Vector3(0, 0.82f, 0.06f), new Vector3(0.19f, 0.18f, 0.17f), 2, c); m.Ball(new Vector3(0, 0.84f, 0.16f), new Vector3(0.13f, 0.09f, 0.09f), 1, light); m.Ball(new Vector3(0, 0.75f, 0.19f), new Vector3(0.11f, 0.08f, 0.09f), 1, light);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.2f * k, 0.84f, 0.04f), new Vector3(0.05f, 0.075f, 0.075f), 1, light);
                m.Tube(c, 6, Vector2.one, P(0.15f * k, 0.56f, 0.04f, 0.065f), P(0.34f * k, 0.42f, 0.1f, 0.05f), P(0.24f * k, 0.28f, 0.28f, 0.045f)); m.Ball(new Vector3(0.23f * k, 0.28f, 0.31f), Vector3.one * 0.055f, 0, light);
                m.Tube(c, 6, Vector2.one, P(0.12f * k, 0.12f, 0, 0.08f), P(0.27f * k, 0.24f, 0.2f, 0.065f), P(0.25f * k, 0.05f, 0.3f, 0.05f)); m.Ball(new Vector3(0.25f * k, 0.04f, 0.37f), new Vector3(0.055f, 0.04f, 0.09f), 0, light);
            }
            m.Tube(d, 6, Vector2.one, P(0, 0.12f, -0.2f, 0.04f), P(0.2f, 0.16f, -0.45f, 0.035f), P(0.3f, 0.5f, -0.5f, 0.032f), P(0.18f, 0.66f, -0.42f, 0.03f), P(0.12f, 0.54f, -0.4f, 0.026f));
            Eyes(m, new Vector3(0.06f, 0.86f, 0.245f), 0.026f);
            return Scaled(m.Of(null), 1.25f);
        }

        /// <summary>Anything with wings. tail: 0 none, 1 a fan, 2 long feathers.</summary>
        static LowPolyMesh Flyer(Color32 body, Color32 wing, Color32 tip, float size, int tail, Color32? head = null)
        {
            var m = new LowPolyMesh().Of(Surface.Cloth);
            m.Tube(body, 7, Vector2.one, P(0, 0, -0.38f, 0.05f), P(0, 0, -0.1f, 0.13f), P(0, 0.02f, 0.18f, 0.12f), P(0, 0.06f, 0.36f, 0.07f)); m.Ball(new Vector3(0, 0.1f, 0.44f), new Vector3(0.095f, 0.09f, 0.12f), 1, head ?? body);
            Eyes(m, new Vector3(0.065f, 0.13f, 0.5f), 0.02f, size < 0.6f && tail == 0 ? C(0xFFD35C, 0) : (Color32?)null);
            if (tail == 0) { for (int k = -1; k <= 1; k += 2) m.Of(Surface.Cloth).Place(new Vector3(0.055f * k, 0.16f, 0.42f), new Vector3(0, 0, -18f * k)).Cone(Vector3.zero, 0.04f, 0f, 0.13f, 4, body); m.Place(Vector3.zero); }
            else m.Place(new Vector3(0, 0.09f, 0.54f), new Vector3(100, 0, 0)).Of(Surface.Plain).Cone(Vector3.zero, 0.04f, 0.008f, 0.14f, 5, C(0xF2A81E)).Place(Vector3.zero);
            m.Of(Surface.Cloth);
            if (tail > 0)
                for (int i = -2; i <= 2; i++) { float l = tail == 2 ? 0.95f - Mathf.Abs(i) * 0.14f : 0.36f; var way = Quaternion.Euler(0, 180f + i * (tail == 2 ? 6f : 12f), 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, way) * 0.045f; Vector3 a = new Vector3(0, 0.01f, -0.32f), b = a + way * l + Vector3.down * (tail == 2 ? 0.12f : 0.02f); m.Sheet(a - side * 0.5f, b - side, b + side, i % 2 == 0 ? tip : wing); m.Sheet(a - side * 0.5f, b + side, a + side * 0.5f, i % 2 == 0 ? tip : wing); }
            m.Skin = Surface.Wing;
            for (int k = -1; k <= 1; k += 2)
            {
                float[] x = { 0.07f, 0.4f, 0.74f, 1.08f }, front = { 0.2f, 0.3f, 0.22f, 0.02f }, rear = { -0.2f, -0.24f, -0.2f, -0.14f };
                for (int i = 0; i < 3; i++)
                {
                    // Bats have a jagged edge behind, birds a dark one.
                    float cut = tail == 0 ? 0.13f : 0f;
                    Vector3 a = new Vector3(x[i] * k, 0.05f, front[i]), b = new Vector3(x[i + 1] * k, 0.05f, front[i + 1]), c = new Vector3(x[i + 1] * k, 0.02f, rear[i + 1]), d = new Vector3(x[i] * k, 0.02f, rear[i]);
                    Vector3 ma = Vector3.Lerp(a, d, 0.55f), mb = Vector3.Lerp(b, c, 0.55f), e = (c + d) * 0.5f + Vector3.forward * cut;
                    m.Sheet(a, b, mb, wing); m.Sheet(a, mb, ma, wing); m.Sheet(ma, mb, c, tip); m.Sheet(ma, c, e, tip); m.Sheet(ma, e, d, tip);
                }
            }
            return Scaled(m.Of(null), size);
        }

        static LowPolyMesh Whale()
        {
            var m = new LowPolyMesh().Of(Surface.Cloth); Color32 c = C(0x6C8FD8), belly = C(0xF0F4FF), d = C(0x5272BC);
            m.Tube(c, 14, new Vector2(1f, 0.85f), P(0, 0.9f, -4.6f, 0.16f), P(0, 0.35f, -2.8f, 0.7f), P(0, 0, -0.6f, 1.55f), P(0, 0, 1.4f, 1.65f), P(0, 0.05f, 2.8f, 1.05f));
            m.Tube(belly, 12, new Vector2(1f, 0.62f), P(0, -0.35f, -2f, 0.5f), P(0, -0.52f, -0.4f, 1.28f), P(0, -0.5f, 1.4f, 1.42f), P(0, -0.38f, 2.85f, 0.9f));
            for (int k = -1; k <= 1; k += 2)
            {
                m.Tube(d, 7, new Vector2(1f, 0.25f), P(1.3f * k, -0.45f, 0.9f, 0.42f), P(2.3f * k, -0.9f, 0.2f, 0.42f), P(3f * k, -1.1f, -0.5f, 0.18f));
                m.Tube(d, 7, new Vector2(1f, 0.25f), P(0.1f * k, 0.95f, -4.5f, 0.3f), P(0.95f * k, 1.15f, -5f, 0.4f), P(1.7f * k, 1.2f, -5.5f, 0.14f));
                m.Ball(new Vector3(0.5f * k, 0.85f, -0.6f), new Vector3(0.24f, 0.4f, 0.3f), 0, d);
            }
            m.Tube(d, 7, new Vector2(0.4f, 1f), P(0, 1.15f, -0.9f, 0.3f), P(0, 1.6f, -1.5f, 0.12f));
            Eyes(m, new Vector3(1.36f, 0.05f, 2.35f), 0.13f);
            // Freckles of stars.
            for (int i = 0; i < 10; i++) m.Of(Surface.Plain).Ball(new Vector3((i % 2 * 2 - 1) * (0.5f + (i % 3) * 0.3f), 1.2f - (i % 3) * 0.22f, 1.7f - i * 0.36f), Vector3.one * 0.07f, 0, C(0xFFF3C0, 40));
            return m.Of(null);
        }

        static LowPolyMesh RobotDog()
        {
            var m = new LowPolyMesh().Of(Surface.Metal); Color32 c = C(0xB9C2E0), d = C(0x4A4E7A), glow = WorldModels.Neon;
            m.Box(new Vector3(0, 0.6f, 0), new Vector3(0.36f, 0.3f, 0.85f), c); m.Of(Surface.Plain).Box(new Vector3(0, 0.6f, 0), new Vector3(0.38f, 0.06f, 0.87f), glow); m.Box(new Vector3(0, 0.77f, -0.1f), new Vector3(0.22f, 0.08f, 0.4f), d);
            Legs(m, d, glow, 0.2f, 0.32f, 0.55f, 0.055f);
            m.Of(Surface.Metal).Box(new Vector3(0, 0.86f, 0.52f), new Vector3(0.3f, 0.26f, 0.32f), c); m.Of(Surface.Plain).Box(new Vector3(0, 0.88f, 0.69f), new Vector3(0.26f, 0.12f, 0.04f), glow);
            for (int k = -1; k <= 1; k += 2) m.Box(new Vector3(0.12f * k, 1.06f, 0.45f), new Vector3(0.05f, 0.16f, 0.08f), WorldModels.Pink);
            m.Place(new Vector3(0, 0.74f, -0.42f), new Vector3(-35, 0, 0)).Cone(Vector3.zero, 0.03f, 0.02f, 0.4f, 5, d); m.Place(Vector3.zero).Ball(new Vector3(0, 1.08f, -0.66f), Vector3.one * 0.05f, 0, WorldModels.Pink);
            return m.Of(null);
        }
    }
}
