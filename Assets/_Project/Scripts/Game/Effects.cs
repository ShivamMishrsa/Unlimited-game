using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Snowfall, spray from the sled and the snowball, bursts and sparkles.</summary>
    public sealed class Effects : MonoBehaviour
    {
        ParticleSystem _snow, _spray, _danger, _burst, _spark, _puffs, _streaks, _rain, _fire, _rush, _chips, _rings;
        readonly Material[] _kinds = new Material[8];
        readonly ParticleSystem.Particle[] _buffer = new ParticleSystem.Particle[800];
        float _sprayDebt, _dangerDebt, _frontDebt, _shroudDebt, _veilDebt, _streakDebt, _splashDebt, _rushDebt, _fanDebt;

        public void Init(Material material)
        {
            _plain = material;
            var fleck = Resources.Load<Material>("Fleck");
            for (int i = 0; i < _kinds.Length; i++) { _kinds[i] = new Material(fleck); _kinds[i].SetFloat("_Kind", i); }
            _snow = Make("Snowfall", _kinds[Flake], 800, 0f);
            var turn = _snow.rotationOverLifetime; turn.enabled = true; turn.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
            var shape = _snow.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34, 12, 44);
            var main = _snow.main; main.startLifetime = 3.2f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f); main.startColor = new Color(1, 1, 1, 0.85f);
            var emission = _snow.emission; emission.enabled = true; emission.rateOverTime = 110f;
            var vel = _snow.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.2f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(-3.4f, -2.2f); vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            _snow.Play();

            // Rain of its own, for the storms of worlds where it is dry otherwise.
            _rain = Make("Storm rain", material, 700, 0f);
            shape = _rain.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(30, 8, 34);
            main = _rain.main; main.startLifetime = 0.75f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.055f); main.startColor = new Color(0.86f, 0.92f, 1f, 0.5f);
            emission = _rain.emission; emission.enabled = true; emission.rateOverTime = 0f;
            vel = _rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            var drops = _rain.GetComponent<ParticleSystemRenderer>(); drops.renderMode = ParticleSystemRenderMode.Stretch; drops.lengthScale = 1f; drops.velocityScale = 0.04f;
            _rain.Play();

            // Big soft clouds of dust, spray and smoke.
            _puffs = Make("Puffs", Resources.Load<Material>("Puff"), 160, 0f);
            var grow = _puffs.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.45f, 1, 1.25f));
            var fade = _puffs.colorOverLifetime; fade.enabled = true;
            var soft = new Gradient();
            soft.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = soft;
            var pr = _puffs.GetComponent<ParticleSystemRenderer>();
            pr.maxParticleSize = 3f;
            pr.sortMode = ParticleSystemSortMode.Distance;
            pr.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX });

            // The wind itself: thin white lines that curl.
            _streaks = Make("Wind", material, 40, 0f);
            var curl = _streaks.noise; curl.enabled = true; curl.strength = 3.2f; curl.frequency = 0.16f; curl.scrollSpeed = 0.5f; curl.quality = ParticleSystemNoiseQuality.Medium;
            var tail = _streaks.trails; tail.enabled = true; tail.ratio = 1f; tail.lifetime = 0.42f; tail.minVertexDistance = 0.35f; tail.dieWithParticles = false; tail.sizeAffectsWidth = true; tail.inheritParticleColor = true;
            tail.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.1f), new Keyframe(0.35f, 1f), new Keyframe(1, 0f)));
            var wr = _streaks.GetComponent<ParticleSystemRenderer>(); wr.renderMode = ParticleSystemRenderMode.None;
            var line = new Material(material); line.SetFloat("_Strip", 1f); wr.trailMaterial = line;

            _spray = Make("Spray", _kinds[Clump], 320, 1.1f);
            _danger = Make("Snowball spray", _kinds[Clump], 200, 0.9f);
            _burst = Make("Burst", _kinds[Clump], 220, 1.6f);
            _spark = Make("Sparkle", _kinds[Spark], 180, 0.5f);
            _chips = Make("Splinters", _kinds[Chip], 120, 2f);
            var whole = _chips.sizeOverLifetime; whole.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1f), new Keyframe(0.75f, 1f), new Keyframe(1, 0f)));
            _rings = Make("Rings", _kinds[Ring], 24, 0f);
            var open = _rings.sizeOverLifetime; open.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.15f, 0, 3f), new Keyframe(1, 1f, 0.2f, 0)));
            var gone = _rings.colorOverLifetime; gone.enabled = true;
            var thin = new Gradient();
            thin.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            gone.color = thin;

            // Flames: bright and yellow first, then red, then gone.
            _fire = Make("Fire", _kinds[Fire], 110, -0.15f);
            var burn = _fire.colorOverLifetime; burn.enabled = true;
            var hot = new Gradient();
            hot.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.62f), 0f), new GradientColorKey(new Color(1f, 0.68f, 0.16f), 0.3f), new GradientColorKey(new Color(0.95f, 0.22f, 0.06f), 1f) }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            burn.color = hot;

            // Lines of air that rush past when it gets fast.
            _rush = Make("Rush", material, 60, 0f);
            var size = _rush.sizeOverLifetime; size.enabled = false;
            var rr = _rush.GetComponent<ParticleSystemRenderer>(); rr.renderMode = ParticleSystemRenderMode.Stretch; rr.lengthScale = 1f; rr.velocityScale = 0.16f;
            var come = _rush.colorOverLifetime; come.enabled = true;
            var mild = new Gradient();
            mild.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            come.color = mild;
        }

        const int Clump = 0, Drop = 1, Spark = 2, Flake = 3, Leaf = 4, Fire = 5, Chip = 6, Ring = 7;
        Material _plain;
        static readonly System.Collections.Generic.List<ParticleSystemVertexStream> Streams = new System.Collections.Generic.List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX };

        ParticleSystem Make(string label, Material material, int max, float gravity)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max; main.gravityModifier = gravity; main.playOnAwake = false;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var size = ps.sizeOverLifetime; size.enabled = max < 500; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.1f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material != _plain) r.SetActiveVertexStreams(Streams);
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 velocity, float spread, float size, float life, Color color)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = pos + Random.insideUnitSphere * (size * 0.6f),
                velocity = velocity + Random.insideUnitSphere * spread,
                startSize = size * Random.Range(0.6f, 1.3f),
                startLifetime = life * Random.Range(0.7f, 1.2f),
                startColor = color,
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-220f, 220f)
            };
            ps.Emit(p, 1);
        }

        World _world = Worlds.All[0];

        /// <summary>What floats in the air: snow, dust, rain, embers and so on.</summary>
        public void SetPlace(Slidventure.Core.PlaceKind place)
        {
            var w = _world = Worlds.Of(place);
            bool rain = w.AirKind == AirKind.Rain;
            var main = _snow.main;
            main.startColor = w.Air;
            main.startLifetime = rain ? 0.8f : 3.2f;
            main.startSize = rain ? new ParticleSystem.MinMaxCurve(0.03f, 0.05f) : w.AirKind == AirKind.Embers ? new ParticleSystem.MinMaxCurve(0.05f, 0.12f) : new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            // What it is: crystals, grains, sparks, leaves or petals.
            bool leaves = place == Slidventure.Core.PlaceKind.Jungle || place == Slidventure.Core.PlaceKind.Sky;
            int kind = place == Slidventure.Core.PlaceKind.Snow ? Flake : leaves ? Leaf : w.AirKind == AirKind.Blown || place == Slidventure.Core.PlaceKind.Canyon ? Clump : Spark;
            if (place == Slidventure.Core.PlaceKind.Snow) main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
            if (leaves)
            {
                main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
                main.startColor = place == Slidventure.Core.PlaceKind.Sky ? new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.8f, 0.95f), new Color(1f, 0.88f, 0.95f, 0.95f)) : new ParticleSystem.MinMaxGradient(new Color(0.34f, 0.62f, 0.16f, 0.95f), new Color(0.95f, 0.78f, 0.22f, 0.95f));
            }
            var air = _snow.GetComponent<ParticleSystemRenderer>();
            air.sharedMaterial = rain ? _plain : _kinds[kind];
            main.startRotation = rain ? new ParticleSystem.MinMaxCurve(0f) : new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var turn = _snow.rotationOverLifetime; turn.enabled = !rain;
            _water = place == Slidventure.Core.PlaceKind.Town || place == Slidventure.Core.PlaceKind.Jungle || place == Slidventure.Core.PlaceKind.IceCave;
            foreach (var ps in new[] { _spray, _danger, _burst }) ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = _kinds[_water ? Drop : Clump];
            _bitA = Bits[(int)place, 0]; _bitB = Bits[(int)place, 1];
            var emission = _snow.emission; emission.rateOverTime = w.AirRate;
            Blow(0f, Vector3.zero);
            _embers = w.AirKind == AirKind.Embers;
            var r = _snow.GetComponent<ParticleSystemRenderer>();
            r.renderMode = rain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            r.lengthScale = 1f; r.velocityScale = 0.035f;
        }

        bool _embers, _water;
        Color _bitA, _bitB;
        static Color Hex(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);
        // What breaks off in each world, in the order of PlaceKind.
        static readonly Color[,] Bits =
        {
            { Hex(0x8A5A34), Hex(0xB8C4DC) }, { Hex(0xB98A50), Hex(0x8A5A34) }, { Hex(0x4A3A52), Hex(0xFF7A22) }, { Hex(0xA9683C), Hex(0xC84038) }, { Hex(0x7A5030), Hex(0x7C7A72) },
            { Hex(0x9ADCF8), Hex(0xC070F0) }, { Hex(0xC8683A), Hex(0xE0A868) }, { Hex(0xA48EDC), Hex(0xF0A0C8) }, { Hex(0x8890B8), Hex(0x50E0FF) }
        };

        /// <summary>Something broke: splinters fly, and dust stays behind.</summary>
        public void Debris(Vector3 pos, Vector3 velocity, int count)
        {
            if (Simple) count /= 2;
            for (int i = 0; i < count; i++) Emit(_chips, pos, velocity + Vector3.up * Random.Range(1.5f, 6.5f), 4.6f, Random.Range(0.12f, 0.3f), 1f, i % 3 == 0 ? _bitB : _bitA);
            var dust = _world.Spray; dust.a = 0.5f;
            for (int i = 0; i < 4; i++) Puff(pos + Random.insideUnitSphere * 0.4f, velocity * 0.75f + Random.insideUnitSphere * 1.6f + Vector3.up, 1.5f, 0.7f, dust);
        }

        /// <summary>The ride comes down: a ring of dust, snow or water opens around it.</summary>
        public void Land(Vector3 feet, in Slidventure.Core.TrackFrame f, float speed, bool water)
        {
            int n = Simple ? 8 : 16;
            var dust = _world.Spray;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.2832f / n + Random.Range(-0.15f, 0.15f);
                Vector3 way = f.Right * Mathf.Cos(a) + f.Fwd * Mathf.Sin(a);
                Emit(_burst, feet + way * 0.5f, f.Fwd * (speed * 0.82f) + way * Random.Range(3f, 4.6f) + f.Up * (water ? Random.Range(3f, 5.4f) : Random.Range(1.2f, 2.8f)), 0.5f, water ? 0.17f : 0.24f, 0.7f, dust);
                if ((i & 1) != 0) continue;
                var c = dust; c.a = water ? 0.3f : 0.48f;
                Puff(feet + way * 0.6f + f.Up * 0.15f, f.Fwd * (speed * 0.8f) + way * 2.6f + f.Up * 0.5f, 1f, 0.55f, c);
            }
        }

        /// <summary>A ring of light that opens, for everything that is picked up.</summary>
        public void Pop(Vector3 pos, Vector3 velocity, float size, Color color) =>
            _rings.Emit(new ParticleSystem.EmitParams { position = pos, velocity = velocity, startSize = size, startLifetime = 0.38f, startColor = color }, 1);

        /// <summary>How the air of this world moves: its normal way, and with the wind of a storm.</summary>
        void Blow(float k, Vector3 wind)
        {
            var w = _world;
            bool rain = w.AirKind == AirKind.Rain;
            Vector3 low = new Vector3(-1.2f, -3.4f, -0.4f), high = new Vector3(0.4f, -2.2f, 0.4f);
            if (rain) { low.y = -24f; high.y = -19f; }
            else if (w.AirKind == AirKind.Embers) { low.y = 0.6f; high.y = 2.6f; }
            else if (w.AirKind == AirKind.Blown) { low = new Vector3(-9f * (1f - k), -1.4f, -0.4f); high = new Vector3(-5f * (1f - k), 0.4f, 0.4f); }
            var vel = _snow.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(low.x + wind.x * 0.8f, high.x + wind.x * 1.2f);
            vel.y = new ParticleSystem.MinMaxCurve(low.y + wind.y, high.y + wind.y);
            vel.z = new ParticleSystem.MinMaxCurve(low.z + wind.z * 0.8f, high.z + wind.z * 1.2f);
            var fall = _rain.velocityOverLifetime;
            fall.x = new ParticleSystem.MinMaxCurve(wind.x * 0.5f - 1f, wind.x * 0.7f + 1f);
            fall.y = new ParticleSystem.MinMaxCurve(-26f, -21f);
            fall.z = new ParticleSystem.MinMaxCurve(wind.z * 0.5f - 1f, wind.z * 0.7f + 1f);
        }

        static bool Simple => Shader.IsKeywordEnabled("_SLIDE_SIMPLE");

        /// <summary>Everything of a storm that floats: more and faster snow or sand, rain, veils of dust and lines of wind.</summary>
        public void Storm(Slidventure.Core.PlaceKind place, float k, float side, in Slidventure.Core.TrackFrame f, Vector3 rider, float speed, float dt)
        {
            var storm = Worlds.Of(place).Storm;
            float many = Simple ? 0.5f : 1f;
            var wind = f.Right * (side * k * 15f);
            Blow(k, wind);
            var emission = _snow.emission; emission.rateOverTime = _world.AirRate * (1f + (_world.AirKind == AirKind.Rain ? 0.7f : place == Slidventure.Core.PlaceKind.Snow ? 4f : _world.AirKind == AirKind.Blown ? 3f : 1.6f) * k * many);
            _rain.transform.position = rider + f.Fwd * 27f + Vector3.up * 8f - wind * 0.35f;
            var drops = _rain.emission; drops.rateOverTime = storm.Rain && _world.AirKind != AirKind.Rain ? 620f * k * many : 0f;
            if (k < 0.05f) return;

            _streakDebt += dt * 13f * k * many * (Slidventure.Core.Weather.Quakes(place) ? 0f : 1f);
            for (; _streakDebt >= 1f; _streakDebt -= 1f)
            {
                var at = rider + f.Fwd * Random.Range(7f, 34f) + f.Right * (-side * Random.Range(1f, 14f)) + f.Up * Random.Range(0.8f, 6.5f);
                _streaks.Emit(new ParticleSystem.EmitParams { position = at, velocity = f.Right * (side * Random.Range(15f, 22f)) + f.Fwd * (speed * 0.35f), startSize = Random.Range(0.06f, 0.14f), startLifetime = Random.Range(0.7f, 1.2f), startColor = new Color(1f, 1f, 1f, 0.55f * k) }, 1);
            }

            // Veils of dust, snow, ash or mist that cross in front. They start far away, so obstacles close by stay clear.
            float thick = place == Slidventure.Core.PlaceKind.Dunes || place == Slidventure.Core.PlaceKind.Snow ? 8f : place == Slidventure.Core.PlaceKind.IceCave || place == Slidventure.Core.PlaceKind.City ? 2f : 4.5f;
            _veilDebt += dt * thick * k * many;
            for (; _veilDebt >= 1f; _veilDebt -= 1f)
            {
                float far = Random.Range(24f, 70f), x = Random.Range(-16f, 16f) - side * 6f;
                var c = Color.Lerp(storm.Front, storm.Haze, 0.35f); c.a = Random.Range(0.2f, 0.36f) * k;
                Puff(rider + f.Fwd * far + f.Right * x + f.Up * Random.Range(0.2f, 4f), f.Right * (side * Random.Range(7f, 12f)) + f.Fwd * (speed * 0.45f), Random.Range(6f, 12f), 2.1f, c);
            }

            if (!(storm.Rain || _world.AirKind == AirKind.Rain)) return;
            _splashDebt += dt * 46f * k * many;
            for (; _splashDebt >= 1f; _splashDebt -= 1f)
                Emit(_spray, rider + f.Fwd * Random.Range(1f, 20f) + f.Right * Random.Range(-5f, 5f) - f.Up * 0.02f, f.Up * Random.Range(0.8f, 1.8f), 0.5f, 0.07f, 0.24f, new Color(0.9f, 0.96f, 1f, 0.75f));
        }

        public void Puff(Vector3 at, Vector3 velocity, float size, float life, Color color)
        {
            _puffs.Emit(new ParticleSystem.EmitParams { position = at, velocity = velocity, startSize = size * Random.Range(0.8f, 1.2f), startLifetime = life * Random.Range(0.85f, 1.15f), startColor = color, rotation = Random.Range(-25f, 25f) }, 1);
        }

        /// <summary>
        /// The big front around the danger: low in the middle, so the rider stays in sight, and high on both sides.
        /// </summary>
        public void Front(Slidventure.Core.PlaceKind place, in Slidventure.Core.TrackFrame f, float height, float size, float speed, float close, float dt)
        {
            var c = Worlds.Of(place).Storm.Front;
            if (c.a <= 0f) return;
            c.a *= Mathf.Clamp01(0.35f + close);
            _frontDebt += dt * (Simple ? 14f : 30f) * (0.4f + 0.6f * close);
            for (; _frontDebt >= 1f; _frontDebt -= 1f)
            {
                float side = Random.value < 0.5f ? -1f : 1f, x = Random.Range(0.12f, 1f), wall = x * x;
                float big = Mathf.Lerp(1.5f, 5.2f, wall) * (0.7f + size * 0.2f);
                Puff(f.Point(side * x * 11.5f, height + 0.2f + wall * Random.Range(0.5f, 5.5f) * (0.5f + 0.5f * close)) - f.Fwd * (1f + (1f - wall) * 1.5f), f.Fwd * (speed * 0.97f) + f.Up * Random.Range(0.6f, 2.2f) - f.Right * (side * 1.2f), big, 1.05f, c);
            }
        }

        /// <summary>Wraps the danger itself in cloud, dust or blown snow, so it has no hard edge.</summary>
        public void Shroud(Slidventure.Core.PlaceKind place, in Slidventure.Core.TrackFrame f, Vector3 at, float size, float speed, float dt)
        {
            bool cloud = place == Slidventure.Core.PlaceKind.Canyon || place == Slidventure.Core.PlaceKind.Sky, sand = place == Slidventure.Core.PlaceKind.Dunes, snow = place == Slidventure.Core.PlaceKind.Snow;
            if (!cloud && !sand && !snow) return;
            _shroudDebt += dt * (cloud ? 48f : sand ? 20f : 11f) * (Simple ? 0.5f : 1f);
            for (; _shroudDebt >= 1f; _shroudDebt -= 1f)
            {
                float a = Random.Range(0f, 6.283f), wide = size * (cloud ? 2.3f : 1.5f);
                var c = cloud ? Color.Lerp(Worlds.Of(place).Storm.Front, place == Slidventure.Core.PlaceKind.Sky ? new Color(0.5f, 0.43f, 0.75f) : new Color(0.33f, 0.35f, 0.45f), Random.Range(0.4f, 1f)) : sand ? Color.Lerp(new Color(0.9f, 0.7f, 0.42f), new Color(0.72f, 0.48f, 0.25f), Random.value) : Color.white;
                c.a = cloud ? 0.8f : sand ? 0.42f : 0.5f;
                float up = cloud ? Random.Range(0.55f, 1.25f) * size : sand ? Random.Range(0f, 1.3f) * size : 0.15f;
                // Sand goes round with the whirl; cloud rolls slowly.
                var drift = (sand ? 5f : 0.9f) * (f.Right * -Mathf.Sin(a) + f.Fwd * Mathf.Cos(a));
                Puff(at + f.Right * (Mathf.Cos(a) * wide) + f.Fwd * (Mathf.Sin(a) * size * 0.7f) + f.Up * up, f.Fwd * speed + drift + f.Up * Random.Range(0f, 0.8f), size * Random.Range(0.8f, 1.5f), cloud ? 0.9f : 0.6f, c);
            }
        }

        /// <summary>Something heavy came down.</summary>
        public void Crater(Vector3 at, Vector3 up, Slidventure.Core.PlaceKind place)
        {
            var c = Worlds.Of(place).Storm.Front; c.a = 0.6f;
            for (int i = 0; i < 4; i++) Puff(at + up * 0.4f + Random.insideUnitSphere * 0.5f, up * Random.Range(1f, 3f) + Random.insideUnitSphere * 1.5f, 1.7f, 0.9f, c);
            var bits = place == Slidventure.Core.PlaceKind.Volcano ? new Color(1f, 0.5f, 0.12f) : place == Slidventure.Core.PlaceKind.Sky ? new Color(1f, 0.95f, 0.6f) : new Color(0.85f, 0.96f, 1f);
            for (int i = 0; i < 26; i++) Emit(i % 2 == 0 ? _chips : _burst, at + up * 0.3f, up * Random.Range(3f, 8f), 5f, 0.22f, 0.8f, bits);
        }

        public void Snowfall(Vector3 around) => _snow.transform.position = around + Vector3.up * (_embers ? 0.5f : 5f);

        public void Spray(Vector3 pos, Vector3 fwd, Vector3 side, Vector3 up, float speed, float sideSpeed, float dt)
        {
            _sprayDebt += dt * (22f + Mathf.Abs(sideSpeed) * 14f);
            for (; _sprayDebt >= 1f; _sprayDebt -= 1f)
            {
                float k = Random.value < 0.5f ? -1f : 1f;
                Vector3 v = fwd * (speed * 0.45f) + up * Random.Range(1f, 2.6f) - side * (sideSpeed * 0.35f) + side * (k * 1.1f);
                Emit(_spray, pos + side * (0.28f * k) - fwd * 0.45f, v, 0.7f, _water ? 0.13f : 0.19f, 0.5f, _world.Spray);
            }
            // A hard turn throws up a fan on the outer side.
            float hard = Mathf.Clamp01((Mathf.Abs(sideSpeed) - 2.5f) / 6f);
            _fanDebt += dt * hard * (Simple ? 12f : 26f);
            for (; _fanDebt >= 1f; _fanDebt -= 1f)
            {
                float away = -Mathf.Sign(sideSpeed);
                var c = _world.Spray; c.a *= 0.42f * hard;
                Puff(pos + side * (0.45f * away) - fwd * 0.5f + up * 0.15f, fwd * (speed * 0.5f) + side * (away * Random.Range(1.5f, 3.2f)) + up * Random.Range(0.6f, 1.6f), 0.75f, 0.5f, c);
                Emit(_spray, pos + side * (0.4f * away) - fwd * 0.4f, fwd * (speed * 0.5f) + side * (away * Random.Range(2f, 4.5f)) + up * Random.Range(1.5f, 3.4f), 0.6f, 0.16f, 0.55f, _world.Spray);
            }
        }

        /// <summary>The front of the ride hits a wave.</summary>
        public void Splash(Vector3 pos, Vector3 fwd, Vector3 side, Vector3 up, float speed, float hard)
        {
            int n = Mathf.RoundToInt((Simple ? 5 : 11) * hard);
            for (int i = 0; i < n; i++)
            {
                float k = Random.Range(-1f, 1f);
                Emit(_spray, pos + fwd * 0.7f + side * (k * 0.7f) + up * 0.1f, fwd * (speed * Random.Range(0.75f, 1f)) + up * Random.Range(1.5f, 3.4f) + side * (k * 3.2f), 0.6f, Random.Range(0.07f, 0.15f), 0.55f, new Color(0.9f, 0.97f, 1f, 0.9f));
            }
        }

        public void SnowballSpray(Vector3 pos, Vector3 fwd, Vector3 side, float radius, float speed, float dt)
        {
            _dangerDebt += dt * speed * 1.6f;
            for (; _dangerDebt >= 1f; _dangerDebt -= 1f)
            {
                float k = Random.Range(-1f, 1f);
                Emit(_danger, pos + side * (k * radius * 0.8f), fwd * (speed * 0.7f) + Vector3.up * Random.Range(0.8f, 2.4f) + side * (k * 3f), 0.8f, 0.42f, 0.6f, _world.Spray);
                if (Random.value < 0.16f) Emit(_chips, pos + side * (k * radius), fwd * (speed * 0.8f) + Vector3.up * Random.Range(2f, 5f) + side * (k * 3.5f), 1f, 0.22f, 0.8f, Random.value < 0.5f ? _bitA : _bitB);
            }
        }

        public void Burst(Vector3 pos, Vector3 velocity, int count, float size)
        {
            for (int i = 0; i < count; i++) Emit(_burst, pos, velocity + Vector3.up * Random.Range(1f, 5f), 3.6f, size, 0.8f, _world.Spray);
        }

        public void Sparkle(Vector3 pos, Vector3 velocity, int count, Color color)
        {
            for (int i = 0; i < count; i++) Emit(_spark, pos, velocity, 2.6f, 0.24f, 0.45f, color);
        }

        /// <summary>One flame behind a ride.</summary>
        public void Flame(Vector3 pos, Vector3 velocity, float size) => Emit(_fire, pos, velocity, 0.9f, size, 0.34f, Color.white);

        /// <summary>One grain of something that glitters.</summary>
        public void Glitter(Vector3 pos, Vector3 velocity, Color color) => Emit(_spark, pos, velocity, 1.3f, 0.2f, 0.6f, color);

        /// <summary>White lines beside the slope. They stay away from the middle, where the player looks.</summary>
        public void Rush(Vector3 rider, in Slidventure.Core.TrackFrame f, float speed, float k, float dt)
        {
            if (k <= 0.01f) { _rushDebt = 0f; return; }
            _rushDebt += dt * 42f * k * (Simple ? 0.5f : 1f);
            for (; _rushDebt >= 1f; _rushDebt -= 1f)
            {
                float a = Random.Range(-0.15f, 1.15f) * Mathf.PI, r = Random.Range(4.2f, 7.5f);
                var at = rider + f.Fwd * Random.Range(16f, 30f) + f.Right * (Mathf.Cos(a) * r) + f.Up * (1.2f + Mathf.Max(0f, Mathf.Sin(a)) * r * 0.9f);
                _rush.Emit(new ParticleSystem.EmitParams { position = at, velocity = f.Fwd * (-speed * 0.9f), startSize = Random.Range(0.025f, 0.05f), startLifetime = Random.Range(0.4f, 0.65f), startColor = new Color(1f, 1f, 1f, 0.5f * k) }, 1);
            }
        }

        public void Shift(Vector3 offset)
        {
            foreach (var ps in new[] { _snow, _spray, _danger, _burst, _spark, _puffs, _rain, _fire, _rush, _chips, _rings })
            {
                int n = ps.GetParticles(_buffer);
                for (int i = 0; i < n; i++) _buffer[i].position += offset;
                ps.SetParticles(_buffer, n);
            }
            _streaks.Clear();
        }

        /// <summary>One dot of everything, too small to see. The phone prepares each effect when it is first drawn, and that must not happen in a ride.</summary>
        public void Warm(Vector3 at)
        {
            foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
                for (int i = 0; i < 2; i++) ps.Emit(new ParticleSystem.EmitParams { position = at, velocity = Vector3.up * 0.01f, startSize = 0.002f, startLifetime = 0.15f, startColor = new Color(1f, 1f, 1f, 0.02f) }, 1);
        }

        public void ClearAll()
        {
            foreach (var ps in new[] { _spray, _danger, _burst, _spark, _puffs, _streaks, _rain, _fire, _rush, _chips, _rings }) ps.Clear();
        }
    }
}
