using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>How a group of animals behaves.</summary>
    public enum AnimalMove { Stand, Hop, Walk, Waddle, Belly, Fly, Circle, Glide }

    /// <summary>One group of the same animals, chosen by the slope when it builds a piece.</summary>
    public sealed class Herd
    {
        public const int Steps = 8;
        public const float Range = 14f;       // so far along the track they may walk
        public AnimalKind Kind;
        public AnimalMove Move;
        public int Count, Seed;
        public float S, X, Turn, Scale = 1f;
        /// <summary>Height of the ground from S to S + Range, or how high they fly.</summary>
        public readonly float[] Ground = new float[Steps + 1];
        public PlaceKind Place;
    }

    /// <summary>Which animals live where.</summary>
    public static class Zoo
    {
        public sealed class Guest { public AnimalKind Kind; public AnimalMove Move; public int Least, Most; public float Near, Far, Low, High, Scale = 1f; }

        static Guest G(AnimalKind kind, AnimalMove move, int least, int most, float near, float far, float low = 0f, float high = 0f, float scale = 1f) =>
            new Guest { Kind = kind, Move = move, Least = least, Most = most, Near = near, Far = far, Low = low, High = high, Scale = scale };

        // In the order of PlaceKind.
        // The screen of a phone is narrow: only what stands close to the track is seen from near by. Riders never get further than 5 m from the middle.
        public static readonly Guest[][] Ground =
        {
            new[] { G(AnimalKind.Penguin, AnimalMove.Waddle, 3, 5, 6.3f, 7f, scale: 1.35f), G(AnimalKind.PolarBear, AnimalMove.Walk, 1, 2, 6.9f, 7.6f, scale: 1.35f), G(AnimalKind.Penguin, AnimalMove.Belly, 2, 4, 6.6f, 7.2f, scale: 1.35f), G(AnimalKind.Seal, AnimalMove.Stand, 2, 3, 6.5f, 7.2f, scale: 1.3f), G(AnimalKind.Fox, AnimalMove.Walk, 1, 2, 6.3f, 7.2f, scale: 1.7f), G(AnimalKind.Penguin, AnimalMove.Hop, 3, 5, 6.3f, 7f, scale: 1.35f) },
            new[] { G(AnimalKind.Camel, AnimalMove.Walk, 2, 3, 7f, 8f, scale: 1.1f), G(AnimalKind.Meerkat, AnimalMove.Stand, 3, 5, 6.1f, 6.9f, scale: 1.7f), G(AnimalKind.Lizard, AnimalMove.Stand, 1, 2, 6f, 6.6f, scale: 1.8f), G(AnimalKind.Camel, AnimalMove.Stand, 1, 2, 7f, 8f, scale: 1.1f) },
            new[] { G(AnimalKind.Salamander, AnimalMove.Stand, 2, 3, 6.1f, 6.9f, scale: 1.4f), G(AnimalKind.Tortoise, AnimalMove.Walk, 1, 2, 6.4f, 7.2f, scale: 1.7f) },
            new[] { G(AnimalKind.Duck, AnimalMove.Waddle, 3, 5, 5.9f, 6.4f, scale: 1.5f), G(AnimalKind.Cat, AnimalMove.Stand, 1, 3, 6.3f, 7.2f, scale: 1.5f), G(AnimalKind.Dog, AnimalMove.Walk, 1, 2, 6.3f, 7.2f, scale: 1.5f) },
            new[] { G(AnimalKind.Flamingo, AnimalMove.Stand, 3, 5, 5.9f, 6.6f, scale: 1.3f), G(AnimalKind.Crocodile, AnimalMove.Stand, 1, 1, 6.4f, 7f, scale: 1.2f), G(AnimalKind.Monkey, AnimalMove.Hop, 2, 3, 6.4f, 7.2f, scale: 1.4f) },
            new[] { G(AnimalKind.IcePenguin, AnimalMove.Waddle, 3, 5, 6.1f, 6.7f, scale: 1.5f), G(AnimalKind.Seal, AnimalMove.Stand, 1, 2, 6.4f, 7f, scale: 1.1f) },
            new[] { G(AnimalKind.Goat, AnimalMove.Stand, 1, 3, 6.2f, 6.9f, scale: 1.45f), G(AnimalKind.Lizard, AnimalMove.Stand, 1, 2, 6f, 6.6f, scale: 1.7f), G(AnimalKind.Goat, AnimalMove.Hop, 2, 2, 6.2f, 6.9f, scale: 1.4f) },
            new[] { G(AnimalKind.Sheep, AnimalMove.Hop, 2, 3, 6.2f, 6.9f, scale: 1.35f), G(AnimalKind.Sheep, AnimalMove.Stand, 2, 3, 6.2f, 6.9f, scale: 1.35f) },
            new[] { G(AnimalKind.NeonCat, AnimalMove.Stand, 1, 3, 6.3f, 7f, scale: 1.5f), G(AnimalKind.RobotDog, AnimalMove.Walk, 1, 2, 6.3f, 7f, scale: 1.4f) }
        };

        public static readonly Guest[][] Air =
        {
            new[] { G(AnimalKind.Eagle, AnimalMove.Circle, 1, 2, 9f, 14f, 9f, 13f, 1.8f) },
            new[] { G(AnimalKind.Vulture, AnimalMove.Circle, 2, 3, 8f, 13f, 9f, 13f, 1.8f) },
            new[] { G(AnimalKind.FireBird, AnimalMove.Fly, 2, 3, 6f, 10f, 5.5f, 8f, 1.9f) },
            new[] { G(AnimalKind.Pigeon, AnimalMove.Fly, 4, 6, 5f, 8f, 5.5f, 8f, 1.7f) },
            new[] { G(AnimalKind.Parrot, AnimalMove.Fly, 2, 4, 5f, 8f, 5f, 7f, 1.9f) },
            new[] { G(AnimalKind.Bat, AnimalMove.Fly, 4, 6, 1f, 5f, 6.5f, 9f, 1.8f) },
            new[] { G(AnimalKind.Eagle, AnimalMove.Circle, 1, 2, 14f, 18f, 6f, 11f, 1.9f) },
            new[] { G(AnimalKind.Dove, AnimalMove.Fly, 4, 6, 11f, 14f, 4f, 9f, 1.8f), G(AnimalKind.Whale, AnimalMove.Glide, 1, 1, 24f, 30f, 2f, 9f, 1.9f) },
            new[] { G(AnimalKind.NightDrone, AnimalMove.Fly, 2, 3, 11f, 13f, 5f, 10f), G(AnimalKind.Pigeon, AnimalMove.Fly, 4, 5, 10.5f, 12f, 4f, 8f, 1.6f) }
        };
    }

    /// <summary>Moves the animals beside the track. They are reused, and nobody can touch them.</summary>
    public sealed class Wildlife : MonoBehaviour
    {
        sealed class Animal { public GameObject Go; public Transform T; public Herd Herd; public int Number; public float Clock, Off; public bool Called; }

        readonly List<Herd> _waiting = new List<Herd>();
        readonly List<Animal> _live = new List<Animal>();
        // By kind, and by whether they walk.
        readonly Dictionary<int, Stack<Animal>> _free = new Dictionary<int, Stack<Animal>>();
        readonly Dictionary<int, Mesh> _meshes = new Dictionary<int, Mesh>();
        static int Key(AnimalKind kind, AnimalMove move) => (int)kind * 2 + (move == AnimalMove.Walk || move == AnimalMove.Waddle || move == AnimalMove.Belly ? 1 : 0);
        TrackPath _path;
        Material _material;
        /// <summary>Slow phones show fewer of them.</summary>
        public static int Most = 24;
        public int Shown => _live.Count;
        /// <summary>The first of a group says something when the rider comes near: who, and on which side (-1 to 1).</summary>
        public System.Action<AnimalKind, float> Call;
        float _quiet;

        public void Init(TrackPath path, Material material)
        {
            _path = path; _material = material;
            Surfaces.Of(default);
            var keys = new List<int>();
            foreach (var table in new[] { Zoo.Ground, Zoo.Air }) foreach (var guests in table) foreach (var g in guests) { int key = Key(g.Kind, g.Move); if (!keys.Contains(key)) keys.Add(key); }
            var models = new LowPolyMesh[keys.Count];
            System.Threading.Tasks.Parallel.For(0, models.Length, i => { var m = AnimalModels.Of((AnimalKind)(keys[i] / 2)); models[i] = (keys[i] % 2 == 0 ? m.Still() : m).Weld(); });
            for (int i = 0; i < models.Length; i++) { _meshes[keys[i]] = models[i].ToMesh(((AnimalKind)(keys[i] / 2)).ToString()); _free[keys[i]] = new Stack<Animal>(); }
        }

        public void Restart()
        {
            foreach (var a in _live) Recycle(a);
            _live.Clear();
            _waiting.Clear();
        }

        public void Add(Herd herd) => _waiting.Add(herd);

        void Recycle(Animal a) { a.Go.SetActive(false); _free[Key(a.Herd.Kind, a.Herd.Move)].Push(a); a.Herd = null; }

        Animal Get(AnimalKind kind, int key)
        {
            if (_free[key].Count > 0) { var old = _free[key].Pop(); old.Go.SetActive(true); return old; }
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _meshes[key];
            var r = go.AddComponent<MeshRenderer>();
            Surfaces.Dress(r, _meshes[key], _material);
            if (kind == AnimalKind.Whale) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Animal { Go = go, T = go.transform };
        }

        public void Follow(float s, float dt)
        {
            _quiet -= dt;
            // One new group in a frame at most.
            for (int i = 0; i < _waiting.Count; i++)
            {
                var h = _waiting[i];
                if (h.S > s + (h.Kind == AnimalKind.Whale ? 170f : 125f)) continue;
                _waiting.RemoveAt(i);
                for (int k = 0; k < h.Count && _live.Count < Most; k++)
                {
                    var a = Get(h.Kind, Key(h.Kind, h.Move));
                    a.Herd = h; a.Number = k; a.Clock = 0f; a.Called = false; a.Off = ((h.Seed * 13 + k * 37) % 100) * 0.0628f;
                    _live.Add(a);
                }
                break;
            }
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var a = _live[i];
                a.Clock += dt;
                float at = Move(a, s);
                if (a.Number == 0 && !a.Called && at < s + (a.Herd.Kind == AnimalKind.Whale ? 70f : 24f))
                {
                    a.Called = true;
                    // Never two at once, or it turns into noise.
                    if (_quiet <= 0f && at > s - 2f) { _quiet = 2.6f; Call?.Invoke(a.Herd.Kind, Mathf.Clamp(a.Herd.X * 0.09f, -0.7f, 0.7f)); }
                }
                if (at > s - 14f) continue;
                Recycle(a);
                _live[i] = _live[_live.Count - 1];
                _live.RemoveAt(_live.Count - 1);
            }
        }

        static float Height(Herd h, float along)
        {
            float t = Mathf.Clamp01(along / Herd.Range) * Herd.Steps;
            int i = Mathf.Min((int)t, Herd.Steps - 1);
            return Mathf.Lerp(h.Ground[i], h.Ground[i + 1], t - i);
        }

        /// <summary>Puts the animal in its place, and tells how far along the track that is.</summary>
        float Move(Animal a, float rider)
        {
            var h = a.Herd;
            float t = a.Clock + a.Off, side = Mathf.Sign(h.X), size = h.Scale * (0.92f + 0.16f * ((h.Seed + a.Number * 7) % 5) / 4f);
            // The second bear is a cub.
            if (h.Kind == AnimalKind.PolarBear && a.Number > 0) size *= 0.55f;
            int row = a.Number / 2, wing = a.Number % 2 * 2 - 1;
            float along, x = h.X, y, turn = h.Turn, tilt = 0f, roll = 0f;
            switch (h.Move)
            {
                case AnimalMove.Fly:
                    // In a loose arrow, faster than things on the ground but slower than the rider.
                    along = a.Clock * 9f - row * 1.7f - (a.Number + 1) / 2 * 0.6f;
                    x += (a.Number + 1) / 2 * wing * 1.5f + Mathf.Sin(t * 0.6f) * 1.2f;
                    y = h.Ground[0] + Mathf.Sin(t * 1.3f) * 0.6f + row * 0.35f;
                    turn = Mathf.Cos(t * 0.6f) * 7f; roll = -Mathf.Cos(t * 0.6f) * 14f;
                    break;
                case AnimalMove.Circle:
                    float round = t * 0.55f + a.Number * 2.1f, wide = 5f + a.Number * 1.2f;
                    along = 8f + Mathf.Sin(round) * wide; x += Mathf.Cos(round) * wide * 0.7f; y = h.Ground[0] + a.Number * 1.1f + Mathf.Sin(t * 0.8f) * 0.5f;
                    turn = Mathf.Atan2(-Mathf.Sin(round) * 0.7f, Mathf.Cos(round)) * Mathf.Rad2Deg; roll = 24f;
                    break;
                case AnimalMove.Glide:
                    along = a.Clock * 7f; y = h.Ground[0] + Mathf.Sin(t * 0.5f) * 2.2f; tilt = -Mathf.Cos(t * 0.5f) * 7f; turn = -side * 8f + Mathf.Sin(t * 0.3f) * 6f; roll = Mathf.Sin(t * 0.4f) * 6f;
                    break;
                case AnimalMove.Belly:
                    // They wait for the rider and then slide along on their bellies.
                    float gone = Mathf.Clamp(rider - h.S + 36f - a.Number * 1.5f, 0f, 60f) * 0.35f, k = Mathf.Clamp01(gone * 0.5f);
                    along = Mathf.Min(gone, Herd.Range - 1f) - a.Number * 1.6f;
                    x += (a.Number % 3 - 1) * 0.85f;
                    y = Height(h, along) + 0.27f * size * k + (k <= 0f ? Mathf.Abs(Mathf.Sin(t * 5f)) * 0.06f : 0f);
                    tilt = 82f * k; turn = Mathf.Sin(t * 2f) * 9f * k; roll = Mathf.Sin(t * 3f) * 8f;
                    break;
                case AnimalMove.Walk:
                case AnimalMove.Waddle:
                    // To and fro, one behind the other.
                    bool duck = h.Move == AnimalMove.Waddle;
                    float speed = duck ? 0.8f : h.Kind == AnimalKind.Tortoise ? 0.25f : 1.2f, gap = duck ? 1.35f : h.Kind == AnimalKind.Camel ? 3.8f : 2.6f;
                    float way = h.Seed % 2 == 0 ? 1f : -1f, far = Mathf.Min(6f, a.Clock * speed);
                    along = Mathf.Clamp(Herd.Range * 0.5f + way * (far - 3f - a.Number * gap), 0f, Herd.Range);
                    x += duck ? Mathf.Sin(a.Number * 2.3f) * 0.3f : 0f;
                    y = Height(h, along) + (duck ? Mathf.Abs(Mathf.Sin(t * 6f)) * 0.05f : Mathf.Abs(Mathf.Sin(t * 4.5f)) * 0.03f);
                    turn = (way > 0f ? 0f : 180f) + Mathf.Sin(t * 0.9f) * 6f; roll = duck ? Mathf.Sin(t * 6f) * 9f : Mathf.Sin(t * 4.5f) * 1.5f;
                    break;
                default:
                    along = Herd.Range * 0.5f + (a.Number - (h.Count - 1) * 0.5f) * (h.Kind == AnimalKind.Camel ? 3.2f : h.Kind == AnimalKind.Seal ? 2.6f : 1.8f);
                    x += ((h.Seed + a.Number * 3) % 5 - 2f) * 0.16f;
                    y = Height(h, along);
                    // They look around, breathe, and some jump for joy when the rider comes.
                    turn += a.Number * 40f - 30f + Mathf.Sin(t * 0.7f) * 16f; tilt = Mathf.Sin(t * 1.1f) * 2.5f;
                    if (h.Move == AnimalMove.Hop) y += Mathf.Abs(Mathf.Sin(t * 4.2f)) * 0.42f * Mathf.Clamp01(1.6f - Mathf.Abs(h.S + along - rider - 14f) * 0.05f);
                    break;
            }
            float at = h.S + along;
            var f = _path.At(at);
            bool air = h.Move >= AnimalMove.Fly;
            var pos = f.Point(x, y);
            var flat = Vector3.ProjectOnPlane(f.Fwd, Vector3.up);
            // On the ground they lean with the slope a little; most of them keep upright.
            var rest = air ? Quaternion.LookRotation(f.Fwd, Vector3.up) : Quaternion.LookRotation(Vector3.Slerp(flat, f.Fwd, h.Move == AnimalMove.Belly ? 1f : 0.7f), h.Move == AnimalMove.Belly ? f.Up : Vector3.up);
            a.T.SetPositionAndRotation(pos, rest * Quaternion.Euler(tilt, turn, roll));
            a.T.localScale = Vector3.one * size;
            return at;
        }
    }
}
