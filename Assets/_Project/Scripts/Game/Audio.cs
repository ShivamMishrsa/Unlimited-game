using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Music, sounds and the loops that follow the ride. All clips are made by Tools/make_audio.py.</summary>
    public sealed class Audio : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly AudioSource[] _voices = new AudioSource[10];
        AudioSource _slide, _water, _wind, _rumble, _rocket;
        // Two of them, so one world can fade out while the next one fades in.
        readonly AudioSource[] _world = new AudioSource[2];
        int _worldNow;
        // The same for the songs. The next one starts exactly on a bar of the old one.
        readonly AudioSource[] _song = new AudioSource[2];
        int _songNow;
        double _songAt;
        float _shoutWait;
        int _next, _coinRow;
        float _lastCoin = -9f;
        public int Played { get; private set; }
#if UNITY_EDITOR || SLIDVENTURE_DEMO
        /// <summary>For films: every sound that starts, and how loud each loop is now.</summary>
        public System.Action<string, float, float> Heard;
        public IEnumerable<AudioSource> Loops { get { foreach (var s in GetComponents<AudioSource>()) if (s.loop && s.clip != null && s.volume > 0.01f) yield return s; } }
#endif

        public void Init()
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio")) _clips[clip.name] = clip;
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Source(null, false);
            for (int i = 0; i < 2; i++) _song[i] = Source(i == 0 ? "music" : null, true);
            _slide = Source("slide", true);
            _water = Source("water", true);
            _wind = Source("wind", true);
            _rumble = Source("rumble", true);
            _rocket = Source("rocket", true);
            for (int i = 0; i < 2; i++) _world[i] = Source(null, true);
        }

        AudioSource Source(string clip, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = loop;
            s.volume = loop ? 0f : 1f;
            if (clip != null) { s.clip = _clips[clip]; s.Play(); }
            return s;
        }

        public void Play(string name, float volume = 1f, float pitch = 1f, float side = 0f)
        {
            if (!Settings.Sound) return;
            if (!_clips.TryGetValue(name, out var clip)) { Debug.LogError("Sound missing: " + name); return; }
            var s = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            s.Stop();
            s.clip = clip; s.volume = volume; s.pitch = pitch; s.panStereo = side;
            s.Play();
            Played++;
#if UNITY_EDITOR || SLIDVENTURE_DEMO
            Heard?.Invoke(name, volume, pitch);
#endif
        }

        /// <summary>Coins taken one after another climb up the scale.</summary>
        public void Coin(bool gem)
        {
            _coinRow = Time.time - _lastCoin < 0.45f ? Mathf.Min(_coinRow + 1, 12) : 0;
            _lastCoin = Time.time;
            Play(gem ? "gem" : "coin", gem ? 0.55f : 0.36f, Mathf.Pow(2f, _coinRow / 24f));
        }

        // In the order of AnimalKind; the quiet ones have none.
        static readonly string[] Calls =
        {
            "call-penguin", "call-bear", "call-seal", "call-fox", "call-camel", "call-meerkat", null, "call-vulture", null, null, "call-firebird", "call-cat", "call-dog", "call-duck", "call-pigeon",
            "call-flamingo", "call-crocodile", "call-monkey", "call-parrot", "call-bat", "call-penguin", "call-goat", "call-eagle", "call-sheep", "call-pigeon", "call-whale", "call-cat", "call-robot", "call-robot"
        };

        public void Animal(AnimalKind kind, float side)
        {
            if (Calls[(int)kind] == null) return;
            float own = kind == AnimalKind.NeonCat ? 1.35f : kind == AnimalKind.IcePenguin ? 1.12f : kind == AnimalKind.NightDrone ? 0.8f : 1f;
            Play(Calls[(int)kind], kind == AnimalKind.Whale ? 0.55f : 0.4f, own * Random.Range(0.94f, 1.07f), side);
        }

        // In the order of CharacterKind.
        static readonly string[] BigSounds = { "rescue", "trick", "power", "gem", "ride", "thunder", "crack", "launch" };

        public void OnEvent(in RunEvent e, RunSimulation sim)
        {
            bool tube = sim.Ride == RideKind.Tube;
            switch (e.Kind)
            {
                case RunEventKind.Coin: Coin(e.Item != null && e.Item.Coins > 1); break;
                case RunEventKind.Orb: Play("orb", 0.8f); break;
                case RunEventKind.Jump: Play("jump", 0.6f); break;
                case RunEventKind.Rise: Play("jump", 0.4f, 1.2f); break;
                case RunEventKind.Tuck: Play("duck", 0.7f); break;
                case RunEventKind.Dive: Play("duck", 0.6f, 0.85f); break;
                case RunEventKind.RampLaunch: Play(e.Item != null && e.Item.Kind == ItemKind.Bouncer ? "boing" : "launch", 0.8f); break;
                case RunEventKind.Land: Play(tube ? "splash" : "land", 0.75f); Buzz.Play(12, 70); break;
                case RunEventKind.Bounce: Play("splash", 0.6f, 1.3f); Buzz.Play(15, 80); break;
                case RunEventKind.SmallHit: Play("hit"); Buzz.Play(45, 170); break;
                case RunEventKind.TrickStart: Play("trick", 0.8f); break;
                case RunEventKind.TrickDone: Play("trickdone", 0.8f); break;
                case RunEventKind.NearMiss: Play("near", 0.8f); break;
                case RunEventKind.MultiplierUp: Play("multiplier", 0.7f); break;
                case RunEventKind.NewBest: Play("best"); break;
                case RunEventKind.PowerUp: Play("power"); Buzz.Play(25, 110); break;
                case RunEventKind.Boosted:
                    if (e.Power == PowerKind.Rocket) { Play("thunder", 0.7f, 1.3f); Play("launch"); Buzz.Play(90, 255); }
                    else Play("power", 0.8f);
                    break;
                case RunEventKind.Sudden: Play("alert", 0.6f); Buzz.Play(25, 130); break;
                case RunEventKind.SharpBend: Play("alert", 0.4f, 0.7f); break;
                case RunEventKind.Milestone: Play("multiplier", 0.8f, 1.12f); Buzz.Play(20, 90); break;
                case RunEventKind.BigReady: Play("orb", 0.8f, 1.25f); Buzz.Play(20, 100); break;
                case RunEventKind.BigUsed:
                    Play("best", 0.9f); Play(BigSounds[(int)sim.Kit.Big.Value], 0.8f);
                    Buzz.Play(50, 200);
                    break;
                case RunEventKind.BigEnded: Play("powerend", 0.7f, 0.9f); break;
                case RunEventKind.PowerEnded: Play("powerend", 0.8f); break;
                case RunEventKind.Mud: Play("mud", 0.7f); Buzz.Play(20, 90); break;
                case RunEventKind.Smash: Play("smash", 0.9f, Random.Range(0.92f, 1.1f)); Buzz.Play(25, 140); break;
                case RunEventKind.Revived: Play("rescue"); break;
                case RunEventKind.Rescue: Play("rescue"); Buzz.Play(60, 200); break;
                case RunEventKind.Ended: Play(sim.End == RunEnd.Fell || sim.Gliding ? "fall" : "crash"); Buzz.Play(120, 255); break;
            }
        }

        public void Follow(RunSimulation sim, bool riding, bool paused, float dt)
        {
            float k = 1f - Mathf.Exp(-6f * dt), fast = sim.Speed / Tuning.TopSpeed;
            float loud = Settings.Sound && riding ? 1f : 0f;
            bool ground = sim.Grounded, tube = sim.Ride == RideKind.Tube;
            Set(_slide, ground && !tube ? loud * (0.16f + Mathf.Abs(sim.SideSpeed) * 0.022f) * (sim.OnIce ? 0.6f : 1f) : 0f, (sim.OnIce ? 1.35f : 0.75f) + fast * 0.45f, k);
            Set(_water, ground && tube ? loud * 0.4f : 0f, 0.85f + fast * 0.35f, k);
            // The wind gets louder before it pushes, and howls with every gust.
            float windy = sim.Weather.Strength * (Weather.Quakes(sim.Weather.Place) ? 0f : 1f), gust = Mathf.Min(0.3f, Mathf.Abs(sim.Weather.Push) * 0.14f);
            Set(_wind, loud * Mathf.Max(sim.Gliding || sim.Flying ? 0.55f : 0.1f + fast * 0.16f, windy * (0.62f + gust)), Mathf.Lerp(0.8f + fast * 0.5f, 0.72f + gust, windy), k);
            Set(_rumble, loud * Mathf.Pow(sim.DangerCloseness, 1.3f) * (sim.DangerFrozen ? 0.2f : 0.9f), 0.9f + sim.DangerCloseness * 0.3f, k);
            Worldly(sim, loud, riding || paused, k, dt);
            Set(_rocket, sim.Flying ? loud * 0.45f : 0f, 1f, k);
            // The music is softer in menus, and slows down in slow motion.
            Music(riding || paused ? Worlds.Of(sim.Span.Place).Song : "music", Settings.Music ? (riding ? 0.5f : paused ? 0.16f : 0.34f) : 0f, riding ? Mathf.Lerp(0.84f, 1f, Mathf.InverseLerp(Tuning.SlowScale, 1f, sim.TimeScale)) : 1f, k * 0.6f, dt);
        }

        /// <summary>Each world has its own song. A new one waits for the end of the bar, so the beat goes on without a stumble.</summary>
        void Music(string name, float volume, float pitch, float k, float dt)
        {
            var now = _song[_songNow]; var other = _song[1 - _songNow]; double time = AudioSettings.dspTime;
            bool changing = time < _songAt;
            if (!changing && now.clip != _clips[name] && other.volume < 0.01f)
            {
                double bar = now.clip.length / (now.clip == _clips["music"] ? 32 : 16), left = bar - now.timeSamples / (double)now.clip.frequency % bar;
                if (left < 0.3) left += bar;           // the phone needs a moment to open the next song
                other.Stop();
                other.clip = _clips[name]; other.volume = 0f; other.pitch = 1f;
                _songAt = time + left;
                other.PlayScheduled(_songAt);
                _songNow = 1 - _songNow;
                (now, other) = (other, now);
                changing = true;
#if UNITY_EDITOR || SLIDVENTURE_DEMO
                Debug.Log($"[Music] {other.clip.name} -> {name} in {left:0.00} s");
#endif
            }
            if (changing) { Set(other, volume, pitch, k); return; }
            Set(now, volume, pitch, 1f - Mathf.Exp(-9f * dt));
            Set(other, 0f, 1f, 1f - Mathf.Exp(-4f * dt));
            if (other.isPlaying && other.volume == 0f) other.Stop();
        }

        /// <summary>The sound of the world itself, and a warning call when its danger is close.</summary>
        void Worldly(RunSimulation sim, float loud, bool running, float k, float dt)
        {
            var world = Worlds.Of(sim.Span.Place);
            var clip = _clips[world.Sound];
            if (_world[_worldNow].clip != clip)
            {
                _worldNow = 1 - _worldNow;
                var s = _world[_worldNow];
                s.clip = clip; s.volume = 0f; s.pitch = 1f;
                s.Play();
            }
            // On the title screen the world can be heard softly.
            float volume = Settings.Sound ? Mathf.Min(1f, world.SoundVolume * (1f + 0.8f * sim.Weather.Strength)) * (loud > 0f ? 1f : running ? 0.15f : 0.5f) : 0f;
            Set(_world[_worldNow], volume, 1f, k * 0.35f);
            Set(_world[1 - _worldNow], 0f, 1f, k * 0.5f);
            _shoutWait -= dt;
            if (loud <= 0f || sim.Over || world.Shout == null || _shoutWait > 0f || sim.DangerCloseness < 0.45f || sim.DangerFrozen) return;
            _shoutWait = 4.5f;
            Play(world.Shout, 0.75f, Random.Range(0.94f, 1.06f));
        }

        static void Set(AudioSource s, float volume, float pitch, float k)
        {
            s.volume = Mathf.Lerp(s.volume, volume, k);
            if (volume == 0f && s.volume < 0.002f) s.volume = 0f;
            s.pitch = Mathf.Lerp(s.pitch, pitch, k);
        }
    }
}
