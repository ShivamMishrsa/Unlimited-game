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
        AudioSource _music, _slide, _water, _wind, _rumble, _rocket;
        int _next, _coinRow;
        float _lastCoin = -9f;
        public int Played { get; private set; }

        public void Init()
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio")) _clips[clip.name] = clip;
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Source(null, false);
            _music = Source("music", true);
            _slide = Source("slide", true);
            _water = Source("water", true);
            _wind = Source("wind", true);
            _rumble = Source("rumble", true);
            _rocket = Source("rocket", true);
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

        public void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (!Settings.Sound) return;
            if (!_clips.TryGetValue(name, out var clip)) { Debug.LogError("Sound missing: " + name); return; }
            var s = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            s.Stop();
            s.clip = clip; s.volume = volume; s.pitch = pitch;
            s.Play();
            Played++;
        }

        /// <summary>Coins taken one after another climb up the scale.</summary>
        public void Coin(bool gem)
        {
            _coinRow = Time.time - _lastCoin < 0.45f ? Mathf.Min(_coinRow + 1, 12) : 0;
            _lastCoin = Time.time;
            Play(gem ? "gem" : "coin", gem ? 0.55f : 0.36f, Mathf.Pow(2f, _coinRow / 24f));
        }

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
                case RunEventKind.RampLaunch: Play("launch", 0.8f); break;
                case RunEventKind.Land: Play(tube ? "splash" : "land", 0.75f); Buzz.Play(12, 70); break;
                case RunEventKind.Bounce: Play("splash", 0.6f, 1.3f); Buzz.Play(15, 80); break;
                case RunEventKind.SmallHit: Play("hit"); Buzz.Play(45, 170); break;
                case RunEventKind.TrickStart: Play("trick", 0.8f); break;
                case RunEventKind.TrickDone: Play("trickdone", 0.8f); break;
                case RunEventKind.NearMiss: Play("near", 0.8f); break;
                case RunEventKind.MultiplierUp: Play("multiplier", 0.7f); break;
                case RunEventKind.NewBest: Play("best"); break;
                case RunEventKind.PowerUp: Play("power"); Buzz.Play(25, 110); break;
                case RunEventKind.PowerEnded: Play("powerend", 0.8f); break;
                case RunEventKind.Smash: Play("smash", 0.9f, Random.Range(0.92f, 1.1f)); Buzz.Play(25, 140); break;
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
            Set(_wind, loud * (sim.Gliding || sim.Flying ? 0.55f : 0.1f + fast * 0.16f), 0.8f + fast * 0.5f, k);
            Set(_rumble, loud * Mathf.Pow(sim.DangerCloseness, 1.3f) * (sim.Has(PowerKind.Freeze) ? 0.2f : 0.9f), 0.9f + sim.DangerCloseness * 0.3f, k);
            Set(_rocket, sim.Flying ? loud * 0.45f : 0f, 1f, k);
            // The music is softer in menus, and slows down in slow motion.
            Set(_music, Settings.Music ? (riding ? 0.5f : paused ? 0.16f : 0.34f) : 0f, riding ? Mathf.Lerp(0.84f, 1f, Mathf.InverseLerp(Tuning.SlowScale, 1f, sim.TimeScale)) : 1f, k * 0.6f);
        }

        static void Set(AudioSource s, float volume, float pitch, float k)
        {
            s.volume = Mathf.Lerp(s.volume, volume, k);
            if (volume == 0f && s.volume < 0.002f) s.volume = 0f;
            s.pitch = Mathf.Lerp(s.pitch, pitch, k);
        }
    }
}
