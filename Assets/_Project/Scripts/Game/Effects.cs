using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Snowfall, spray from the sled and the snowball, bursts and sparkles.</summary>
    public sealed class Effects : MonoBehaviour
    {
        ParticleSystem _snow, _spray, _danger, _burst, _spark;
        ParticleSystem.Particle[] _buffer;
        float _sprayDebt, _dangerDebt;

        public void Init(Material material)
        {
            _snow = Make("Snowfall", material, 500, 0f);
            var shape = _snow.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34, 12, 44);
            var main = _snow.main; main.startLifetime = 3.2f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f); main.startColor = new Color(1, 1, 1, 0.85f);
            var emission = _snow.emission; emission.enabled = true; emission.rateOverTime = 110f;
            var vel = _snow.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.2f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(-3.4f, -2.2f); vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            _snow.Play();

            _spray = Make("Spray", material, 260, 1.1f);
            _danger = Make("Snowball spray", material, 160, 0.9f);
            _burst = Make("Burst", material, 200, 1.6f);
            _spark = Make("Sparkle", material, 160, 0.5f);
        }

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
                startColor = color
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
            var emission = _snow.emission; emission.rateOverTime = w.AirRate;
            var vel = _snow.velocityOverLifetime;
            vel.x = w.AirKind == AirKind.Blown ? new ParticleSystem.MinMaxCurve(-9f, -5f) : new ParticleSystem.MinMaxCurve(-1.2f, 0.4f);
            vel.y = rain ? new ParticleSystem.MinMaxCurve(-24f, -19f) : w.AirKind == AirKind.Embers ? new ParticleSystem.MinMaxCurve(0.6f, 2.6f) : w.AirKind == AirKind.Blown ? new ParticleSystem.MinMaxCurve(-1.4f, 0.4f) : new ParticleSystem.MinMaxCurve(-3.4f, -2.2f);
            _embers = w.AirKind == AirKind.Embers;
            var r = _snow.GetComponent<ParticleSystemRenderer>();
            r.renderMode = rain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            r.lengthScale = 1f; r.velocityScale = 0.035f;
        }

        bool _embers;

        public void Snowfall(Vector3 around) => _snow.transform.position = around + Vector3.up * (_embers ? 0.5f : 5f);

        public void Spray(Vector3 pos, Vector3 fwd, Vector3 side, Vector3 up, float speed, float sideSpeed, float dt)
        {
            _sprayDebt += dt * (22f + Mathf.Abs(sideSpeed) * 14f);
            for (; _sprayDebt >= 1f; _sprayDebt -= 1f)
            {
                float k = Random.value < 0.5f ? -1f : 1f;
                Vector3 v = fwd * (speed * 0.45f) + up * Random.Range(1f, 2.6f) - side * (sideSpeed * 0.35f) + side * (k * 1.1f);
                Emit(_spray, pos + side * (0.28f * k) - fwd * 0.45f, v, 0.7f, 0.17f, 0.5f, _world.Spray);
            }
        }

        public void SnowballSpray(Vector3 pos, Vector3 fwd, Vector3 side, float radius, float speed, float dt)
        {
            _dangerDebt += dt * speed * 1.6f;
            for (; _dangerDebt >= 1f; _dangerDebt -= 1f)
            {
                float k = Random.Range(-1f, 1f);
                Emit(_danger, pos + side * (k * radius * 0.8f), fwd * (speed * 0.7f) + Vector3.up * Random.Range(0.8f, 2.4f) + side * (k * 3f), 0.8f, 0.42f, 0.6f, _world.Spray);
            }
        }

        public void Burst(Vector3 pos, Vector3 velocity, int count, float size)
        {
            for (int i = 0; i < count; i++) Emit(_burst, pos, velocity + Vector3.up * Random.Range(1f, 5f), 3.6f, size, 0.8f, _world.Spray);
        }

        public void Sparkle(Vector3 pos, Vector3 velocity, int count, Color color)
        {
            for (int i = 0; i < count; i++) Emit(_spark, pos, velocity, 2.6f, 0.15f, 0.4f, color);
        }

        public void Shift(Vector3 offset)
        {
            if (_buffer == null) _buffer = new ParticleSystem.Particle[500];
            foreach (var ps in new[] { _snow, _spray, _danger, _burst, _spark })
            {
                int n = ps.GetParticles(_buffer);
                for (int i = 0; i < n; i++) _buffer[i].position += offset;
                ps.SetParticles(_buffer, n);
            }
        }

        public void ClearAll()
        {
            foreach (var ps in new[] { _spray, _danger, _burst, _spark }) ps.Clear();
        }
    }
}
