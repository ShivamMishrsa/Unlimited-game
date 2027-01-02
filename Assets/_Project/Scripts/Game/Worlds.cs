using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    public enum AirKind { Drift, Rain, Embers, Blown }

    /// <summary>How a world looks in its storm. Near and Deep say where the haze starts and how fast it gets thick.</summary>
    public sealed class Storm
    {
        public string Name;
        public Color Haze, SkyMiddle, SkyTop, Front;                       // Front is the dust, spray or smoke around the danger
        public Color Drift;                                               // streams over the ground; alpha is how much
        public float Light, Near, Deep, Clouds, Wet;
        public bool Rain;
    }

    /// <summary>Everything about the look and sound of one world that is only a colour, a word or a number.</summary>
    public sealed class World
    {
        public string Name, Caught, Fell;
        public Color Haze, SkyMiddle, SkyTop, Up, Down, Sun, Far, Disc;   // Disc is the sun or moon in the sky
        public float Stars, Clouds = 0.5f;                               // 0 is a clear sky, 1 is grey all over
        public Color Mist, Beam, Aura;                                    // low mist, beams in the air, and light around the sight ahead; alpha is how much
        public float Sweep;                                               // 1: the beams are searchlights that turn
        public float Aurora, Rainbow;                                     // lights of the north, and a bow over the sight ahead
        public Color Spray, Trail, Icon;                                  // Icon is the danger on the bar at the top
        public Color Air; public AirKind AirKind; public float AirRate;
        public Color32 LipA, LipB, Deep;                                  // the faces of a gap, from the edge to the bottom
        public string Sound, Song; public float SoundVolume;                    // the loop that belongs to this world
        public Storm Storm;
        public string Shout;                                              // played when the danger comes close; may be null
    }

    public static class Worlds
    {
        static Color H(int hex, float a = 1f) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);
        static readonly Color Day = new Color(1f, 0.93f, 0.75f);

        public static World Of(PlaceKind place) => All[(int)place];

        // In the order of PlaceKind.
        public static readonly World[] All =
        {
            new World { Name = "Snow Mountain", Mist = H(0xF4ECFF, 0.5f), Beam = H(0xFFE2B8, 0.3f), Aura = H(0xFFC890, 0.22f), Aurora = 0.8f, Clouds = 0.2f, Caught = "Avalanche!", Fell = "Into the ice!",
                Haze = H(0xFFE0D2), SkyMiddle = H(0x6FB6F4), SkyTop = H(0x1450B8), Up = H(0xACC8FA), Down = H(0x8F92E6), Sun = new Color(1f, 0.89f, 0.7f), Far = H(0xA4B8F4), Disc = Day,
                Spray = new Color(1f, 1f, 1f, 0.9f), Trail = new Color(0.47f, 0.64f, 0.88f, 0.75f), Icon = Color.white,
                Air = new Color(1f, 1f, 1f, 0.85f), AirRate = 110f,
                LipA = Models.Ice, LipB = Models.C(0xA5E2F8), Deep = Models.IceDark, Storm = new Storm { Name = "Blizzard!", Haze = H(0xDCE8F2), SkyMiddle = H(0xB4C8DA), SkyTop = H(0x7F9DBC), Light = 0.88f, Near = 16f, Deep = 62f, Clouds = 1f, Wet = 0f, Drift = H(0xFFFFFF, 0.55f), Front = H(0xF4F9FF, 0.7f), Rain = false },
                Sound = "amb-snow", Song = "song-snow", SoundVolume = 0.22f },
            new World { Name = "Desert Dunes", Mist = H(0xFFDCB0, 0.45f), Beam = H(0xFFD58A, 0.32f), Aura = H(0xFFB860, 0.25f), Clouds = 0.25f, Caught = "Sandstormed!", Fell = "Into the sand!",
                Haze = H(0xFFD2A6), SkyMiddle = H(0x5CC6EA), SkyTop = H(0x0F62C4), Up = H(0xC4CCF4), Down = H(0xA47AA4), Sun = new Color(1f, 0.87f, 0.62f), Far = H(0xA87CB4), Disc = Day,
                Spray = H(0xF7D795, 0.85f), Trail = H(0xB9823F, 0.6f), Icon = H(0xE0A24C),
                Air = H(0xFFE9B8, 0.5f), AirKind = AirKind.Blown, AirRate = 70f,
                LipA = Models.C(0xE9B45E), LipB = Models.C(0xD79C48), Deep = Models.C(0x6B4322), Storm = new Storm { Name = "Sandstorm!", Haze = H(0xD9964C), SkyMiddle = H(0xC47C3A), SkyTop = H(0x9A5E34), Light = 0.74f, Near = 14f, Deep = 58f, Clouds = 1f, Wet = 0f, Drift = H(0xF4CE92, 0.75f), Front = H(0xE2AC68, 0.8f), Rain = false },
                Sound = "amb-dunes", Song = "song-dunes", SoundVolume = 0.3f },
            new World { Name = "Volcano", Mist = H(0xF0602A, 0.6f), Beam = H(0xFF7A3A, 0.3f), Aura = H(0xFF6A20, 0.4f), Clouds = 0.35f, Caught = "Too hot!", Fell = "Into the lava!",
                Haze = H(0xD4562E), SkyMiddle = H(0x5A2068), SkyTop = H(0x160C38), Up = H(0xA8A0E6), Down = H(0xC8503C), Sun = new Color(1f, 0.74f, 0.54f), Far = H(0x46284E), Disc = H(0xFFB070), Stars = 0.6f,
                Spray = H(0xC9BFC4, 0.8f), Trail = H(0xFF8A3C, 0.7f), Icon = H(0xFF6A1E),
                Air = H(0xFFA040, 0.95f), AirKind = AirKind.Embers, AirRate = 70f,
                LipA = Models.C(0x5A4A56), LipB = Models.C(0x6A5560), Deep = Models.C(0xFF6A14, 0), Storm = new Storm { Name = "Eruption!", Haze = H(0x7A3E34), SkyMiddle = H(0x4E2A34), SkyTop = H(0x1E1622), Light = 0.76f, Near = 24f, Deep = 90f, Clouds = 1f, Wet = 0f, Drift = H(0x5A4A50, 0.35f), Front = H(0x4E4248, 0.62f), Rain = false },
                Sound = "amb-volcano", Song = "song-volcano", SoundVolume = 0.45f },
            new World { Name = "Rainy Town", Mist = H(0xDCE4F4, 0.55f), Beam = H(0xFFE0B0, 0.2f), Aura = H(0xFFC080, 0.25f), Clouds = 1f, Caught = "Flooded!", Fell = "Down the drain!",
                Haze = H(0xF3CDB0), SkyMiddle = H(0x7FA0CC), SkyTop = H(0x35548E), Up = H(0xAFC6F2), Down = H(0x8A7CAA), Sun = new Color(1f, 0.87f, 0.72f), Far = H(0x6480C0), Disc = Color.black,
                Spray = H(0xD8ECF6, 0.9f), Trail = H(0xE6F5FF, 0.85f), Icon = H(0x5F9CC4),
                Air = H(0xDDEBF5, 0.55f), AirKind = AirKind.Rain, AirRate = 330f,
                LipA = Models.C(0xCFE6F0), LipB = Models.C(0x7DB4CE), Deep = Models.C(0x24465E), Storm = new Storm { Name = "Flood storm!", Haze = H(0x71828F), SkyMiddle = H(0x4C5C6C), SkyTop = H(0x27323F), Light = 0.55f, Near = 22f, Deep = 95f, Clouds = 1f, Wet = 1f, Drift = H(0x000000, 0f), Front = H(0xD4E0E6, 0.45f), Rain = true },
                Sound = "amb-town", Song = "song-town", SoundVolume = 0.5f },
            new World { Name = "Jungle River", Mist = H(0xE0FAEA, 0.55f), Beam = H(0xFFF4B0, 0.4f), Aura = H(0xFFF0A0, 0.2f), Rainbow = 0.55f, Caught = "Trampled!", Fell = "Over the falls!",
                Haze = H(0xD2F2EA), SkyMiddle = H(0x52BDF2), SkyTop = H(0x1268CE), Up = H(0xB2DCF4), Down = H(0x6A9A7E), Sun = new Color(1f, 0.92f, 0.66f), Far = H(0x46A0A4), Disc = Day,
                Spray = new Color(0.82f, 0.96f, 1f, 0.9f), Trail = new Color(0.92f, 0.99f, 1f, 0.85f), Icon = H(0x9AA0AE),
                Air = new Color(1f, 0.98f, 0.7f, 0.5f), AirRate = 45f,
                LipA = PlaceModels.Foam, LipB = PlaceModels.WaterLight, Deep = PlaceModels.WaterDeep, Storm = new Storm { Name = "Tropical rain!", Haze = H(0x8FAE9C), SkyMiddle = H(0x567A78), SkyTop = H(0x2C4A56), Light = 0.66f, Near = 22f, Deep = 95f, Clouds = 1f, Wet = 0.8f, Drift = H(0x000000, 0f), Front = H(0xCBBE98, 0.5f), Rain = true },
                Sound = "amb-jungle", Song = "song-jungle", SoundVolume = 0.4f, Shout = "trumpet" },
            new World { Name = "Ice Cave", Mist = H(0x8A7AF0, 0.55f), Beam = H(0x8AE0FF, 0.45f), Aura = H(0x60B0FF, 0.25f), Clouds = 0f, Caught = "Buried!", Fell = "Into the dark!",
                Haze = H(0x8858D0), SkyMiddle = H(0x4A36A4), SkyTop = H(0x241C66), Up = H(0xA0E4FA), Down = H(0xB462DC), Sun = new Color(0.66f, 0.84f, 1f), Far = H(0x4650A8), Disc = Color.black,
                Spray = H(0xE2F6FF, 0.9f), Trail = H(0xF2FBFF, 0.8f), Icon = H(0x8FD0F2),
                Air = H(0xBFF0FF, 0.8f), AirRate = 30f,
                LipA = Models.C(0x9CDDF8), LipB = Models.C(0x6FC0EA), Deep = Models.C(0x0C1F48), Storm = new Storm { Name = "Ice quake!", Haze = H(0x2C5C98), SkyMiddle = H(0x1B3E74), SkyTop = H(0x0E2048), Light = 0.75f, Near = 28f, Deep = 110f, Clouds = 0f, Wet = 0f, Drift = H(0xDDF4FF, 0.25f), Front = H(0xDDF2FF, 0.5f), Rain = false },
                Sound = "amb-cave", Song = "song-cave", SoundVolume = 0.5f, Shout = "crack" },
            new World { Name = "Canyon Cliffs", Mist = H(0xFFC890, 0.26f), Beam = H(0xFFCC88, 0.32f), Aura = H(0xFFB060, 0.28f), Caught = "Stormed!", Fell = "Long way down!",
                Haze = H(0xFFCFA4), SkyMiddle = H(0x6CC2EA), SkyTop = H(0x1C66C6), Up = H(0xC6CEF2), Down = H(0xA8627E), Sun = new Color(1f, 0.84f, 0.58f), Far = H(0xB070A4), Disc = Day,
                Spray = new Color(0.93f, 0.74f, 0.5f, 0.75f), Trail = new Color(0.62f, 0.38f, 0.2f, 0.55f), Icon = new Color(0.36f, 0.38f, 0.52f),
                Air = new Color(1f, 0.85f, 0.6f, 0.45f), AirRate = 45f,
                LipA = PlaceModels.ClayLight, LipB = PlaceModels.Clay, Deep = Models.C(0x5E2A1C), Storm = new Storm { Name = "Wild wind!", Haze = H(0xC98C5C), SkyMiddle = H(0x9A6A54), SkyTop = H(0x4A4660), Light = 0.6f, Near = 24f, Deep = 95f, Clouds = 1f, Wet = 0f, Drift = H(0xE8B078, 0.6f), Front = H(0x6A6C82, 0.7f), Rain = false },
                Sound = "amb-canyon", Song = "song-canyon", SoundVolume = 0.35f, Shout = "thunder" },
            new World { Name = "Sky Islands", Mist = H(0xFFE6F4, 0.3f), Beam = H(0xFFF0D0, 0.35f), Aura = H(0xFFC0E0, 0.25f), Clouds = 0.4f, Rainbow = 0.8f, Caught = "Zapped!", Fell = "Through the clouds!",
                Haze = H(0xFFD0E4), SkyMiddle = H(0x84C8FF), SkyTop = H(0x2F6CF0), Up = H(0xD0DEFC), Down = H(0xB494EC), Sun = new Color(1f, 0.91f, 0.74f), Far = H(0xB4A4F4), Disc = Day,
                Spray = new Color(1f, 1f, 1f, 0.85f), Trail = H(0x6FBF8E, 0.6f), Icon = H(0x7A6BB8),
                Air = new Color(1f, 1f, 1f, 0.7f), AirRate = 40f,
                LipA = Models.C(0xC99BD6), LipB = Models.C(0xB787C8), Deep = Models.C(0xF6E6F6), Storm = new Storm { Name = "Thunderstorm!", Haze = H(0x9C96C0), SkyMiddle = H(0x625E92), SkyTop = H(0x34325E), Light = 0.6f, Near = 28f, Deep = 110f, Clouds = 1f, Wet = 0.3f, Drift = H(0x000000, 0f), Front = H(0xA296CE, 0.7f), Rain = true },
                Sound = "amb-sky", Song = "song-sky", SoundVolume = 0.35f, Shout = "thunder" },
            new World { Name = "Neon City", Mist = H(0x7A34C8, 0.34f), Beam = H(0xD0C0FF, 0.6f), Aura = H(0xC040FF, 0.25f), Sweep = 1f, Aurora = 0.3f, Clouds = 0.15f, Caught = "Busted!", Fell = "Off the roof!",
                Haze = H(0x7A35B0), SkyMiddle = H(0x321C7C), SkyTop = H(0x0C0E3C), Up = H(0x98A0F0), Down = H(0x9A4EC4), Sun = new Color(0.62f, 0.7f, 1f), Far = H(0x2E2470), Disc = H(0xDDE6FF), Stars = 1f,
                Spray = H(0x7FF2FF, 0.8f), Trail = H(0x38F0FF, 0.8f), Icon = H(0xFF3B6B),
                Air = H(0xFF8AE0, 0.5f), AirRate = 18f,
                LipA = Models.C(0x4B4796), LipB = Models.C(0x5A54AC), Deep = Models.C(0x120E30), Storm = new Storm { Name = "Night storm!", Haze = H(0x3A2A66), SkyMiddle = H(0x1C1440), SkyTop = H(0x080A20), Light = 0.7f, Near = 28f, Deep = 115f, Clouds = 0.9f, Wet = 1f, Drift = H(0x000000, 0f), Front = H(0x6A5AA0, 0.35f), Rain = true },
                Sound = "amb-city", Song = "song-city", SoundVolume = 0.35f, Shout = "siren" }
        };
    }
}
