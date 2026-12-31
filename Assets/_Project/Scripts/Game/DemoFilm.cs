#if UNITY_EDITOR || SLIDVENTURE_DEMO
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Pictures and films for the store pages and for advertising. Tools/make_store.py turns them into finished files.</summary>
    public sealed partial class DemoMode
    {
        const int Fps = 30;
        const float FilmFrom = 180f;

        /// <summary>A ride through one world (or, with "storm-", through its storm), saved picture by picture, with a list of all sounds.</summary>
        IEnumerator Film()
        {
            Quality.Locked = true;
            // To see what slow phones show.
            if (System.Environment.GetEnvironmentVariable("SLIDE_SIMPLE") == "1") Shader.EnableKeyword("_SLIDE_SIMPLE"); else Shader.DisableKeyword("_SLIDE_SIMPLE");
            var place = _game.FixedPlace.Value;
            bool storm = _part.StartsWith("storm"), power = _part.StartsWith("power-");
            var hero = CharacterKind.Kai;
            if (power)
            {
                // "power-kai" and so on: the big power of one rider, in a world where it looks good.
                hero = (CharacterKind)System.Enum.Parse(typeof(CharacterKind), _part.Substring(6), true);
                place = new[] { PlaceKind.Volcano, PlaceKind.Dunes, PlaceKind.Snow, PlaceKind.IceCave, PlaceKind.Jungle, PlaceKind.Town, PlaceKind.Snow, PlaceKind.Jungle }[(int)hero];
                _game.FixedPlace = place;
                _game.PlainKit = false;
            }
            // Every world shows another rider.
            var me = SaveData.Now;
            me.Owned = 255;
            me.Choose(power ? hero : (CharacterKind)((int)place % Characters.Count));
            // And one of the special rides: rocket, race and dragon sled, donut, duck and shark, eagle, paper plane and dragon wings.
            int[] looks = { 8, 5, 7, 6, 5, 7, 5, 6, 7 };
            me.SkinsOwned = new[] { ~0, ~0, ~0 };
            me.ChooseSkin(Places.RideOf(place), looks[(int)place]);
            string folder = Path.Combine(_folder, _part);
            Directory.CreateDirectory(folder);
            var sounds = new StringBuilder();
            int frame = 0;
            var audio = FindFirstObjectByType<Audio>();
            audio.Heard = (name, volume, pitch) => sounds.AppendLine(string.Format(CultureInfo.InvariantCulture, "P {0} {1} {2:0.000} {3:0.000}", frame, name, volume, pitch));

            _game.FixedSeed = ShowySeed(place);
            _game.Prepare();
            _game.Bot = new Explorer { DoTricks = true };
            _game.StartRun();
            // Quickly to where the ride is fast.
            Time.timeScale = 4f;
            while (!_sim.Over && (storm ? _sim.Weather.Phase == WeatherPhase.Calm : _sim.S < FilmFrom || (Places.IsAir(place) && !_sim.Gliding))) yield return null;
            Time.timeScale = 1f;
            yield return null;
            _game.Coach.Restart();
            Time.captureFramerate = Fps;
            for (; frame < (power ? 4 : 10) * Fps && !_sim.Over; frame++)
            {
                if (power && frame == 0) _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Coin, S = _sim.S + 0.5f, X = _sim.X, H = _sim.H + 0.75f, HalfWidth = 9f, HalfLength = 0.5f, Coins = BigPowers.Coins });
                if (power && frame == 14)
                {
                    if (!_sim.UseBig()) Log("NOT FULL");
                    // These two are at their best when there is something in the way.
                    if (_sim.Smashing) _game.Bot = new Ram();
                }
                // Nothing found on the way may hide the danger, which comes close in the second half.
                _sim.Course.Items.RemoveAll(i => i.Kind == ItemKind.Power || (frame > 120 && i.Kind == ItemKind.Orb));
                if (frame == 30 && !storm && !power) _sim.Give(place == PlaceKind.IceCave ? PowerKind.Giant : Places.IsAir(place) ? PowerKind.Magnet : PowerKind.DoubleScore);
                if (!storm && !power && (frame == 150 || frame == 195) && place != PlaceKind.IceCave) PutBump();
                yield return null;
                foreach (var loop in audio.Loops) sounds.AppendLine(string.Format(CultureInfo.InvariantCulture, "L {0} {1} {2:0.000}", frame, loop.clip.name, loop.volume));
                Hidden(Path.Combine(folder, frame.ToString("0000") + ".jpg"), 1080, 1920);
            }
            File.WriteAllText(Path.Combine(folder, "sounds.txt"), sounds.ToString());
            Log($"{frame} pictures, {_sim.S:0} m, end {_sim.End}, hits {_sim.SmallHits}");
            Application.Quit();
        }

        /// <summary>A slope with many different things early on.</summary>
        static int ShowySeed(PlaceKind place)
        {
            var course = new CourseGenerator();
            int best = 1, most = -1;
            for (int seed = 1; seed < 400; seed++)
            {
                course.Reset(seed, place);
                course.ExtendTo(480f);
                if (!Places.IsAir(place) && course.SpanAt(FilmFrom + 240f).Place != place) continue;
                int kinds = 0;
                foreach (var it in course.Items) if (it.S > FilmFrom && it.S < FilmFrom + 200f && it.Place == place) kinds |= 1 << (int)it.Kind;
                int n = 0;
                for (; kinds != 0; kinds &= kinds - 1) n++;
                if (n > most) { most = n; best = seed; }
            }
            return best;
        }

        /// <summary>The rider from the front, for the icon and the wide picture of the store page.</summary>
        IEnumerator Posters()
        {
            Quality.Locked = true;
            yield return new WaitForSeconds(1f);
            var cam = Camera.main;
            var rider = FindFirstObjectByType<RiderView>().transform;
            float fov = cam.fieldOfView;
            // Wait for the wave.
            while (Mathf.Repeat(Time.time, 4.6f) < 1.1f || Mathf.Repeat(Time.time, 4.6f) > 1.4f) yield return null;
            Vector3 f = rider.forward, r = rider.right, feet = rider.position;
            void Look(string name, Vector3 from, Vector3 to, float angle, int w, int h)
            {
                cam.transform.position = feet + f * from.z + r * from.x + Vector3.up * from.y;
                cam.transform.LookAt(feet + f * to.z + r * to.x + Vector3.up * to.y);
                cam.fieldOfView = angle;
                Hidden(Path.Combine(_folder, name + ".png"), w, h, false);
            }
            Look("icon-a", new Vector3(1.5f, 1.35f, 3.6f), new Vector3(0f, 0.95f, 0f), 34f, 1024, 1024);
            Look("icon-b", new Vector3(1.3f, 1.2f, 2.9f), new Vector3(0f, 1.15f, 0f), 32f, 1024, 1024);
            Look("icon-c", new Vector3(-1.6f, 0.9f, 3.4f), new Vector3(0f, 1f, 0f), 34f, 1024, 1024);

            // On the slope with the snowball right behind.
            _game.Bot = new AutoRider();
            _game.StartRun();
            while (_sim.S < 100f) yield return null;
            for (int i = 0; i < 2; i++) { PutBump(); yield return new WaitForSeconds(1f); }
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSeconds(0.25f);
                f = rider.forward; r = rider.right; feet = rider.position;
                Look("wide-" + i, new Vector3(-2.2f, 1.1f, 5.2f), new Vector3(-1.1f, 1.45f, 0f), 34f, 2048, 1000);
                Look("icon-e" + i, new Vector3(-1.5f, 0.9f, 4f), new Vector3(0.12f, 1.12f, -0.4f), 33f, 1024, 1024);
                Look("icon-d" + i, new Vector3(-1.5f, 0.9f, 4f), new Vector3(0f, 1.25f, -1f), 46f, 1024, 1024);
            }
            cam.fieldOfView = fov;
            Log("posters done");
            Application.Quit();
        }
    }
}
#endif
