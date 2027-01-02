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
            bool storm = _part.StartsWith("storm"), power = _part.StartsWith("power-"), animals = _part.StartsWith("animals-"), chase = _part.StartsWith("chase-");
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
            // And one of the special rides: royal sleigh, banana and dragon sled, unicorn, duck and shark, phoenix, butterfly and dragon wings.
            int[] looks = { 10, 9, 7, 9, 5, 7, 9, 8, 7 };
            me.SkinsOwned = new[] { ~0, ~0, ~0 };
            me.ChooseSkin(Places.RideOf(place), looks[(int)place]);
            string folder = Path.Combine(_folder, _part);
            Directory.CreateDirectory(folder);
            var sounds = new StringBuilder();
            int frame = 0;
            var audio = FindFirstObjectByType<Audio>();
            audio.Heard = (name, volume, pitch) => sounds.AppendLine(string.Format(CultureInfo.InvariantCulture, "P {0} {1} {2:0.000} {3:0.000}", frame, name, volume, pitch));

            // "animals-<world>": from the start of a slope where many animals live near the track.
            string at = System.Environment.GetEnvironmentVariable("SLIDE_AT_" + place.ToString().ToUpperInvariant());      // "seed,metres", found with "scout-<world>"
            _game.FixedSeed = !animals ? ShowySeed(place) : at != null ? int.Parse(at.Split(',')[0]) : 11;
            // The danger should come before the first storm hides the view.
            float from = (chase || _part.StartsWith("film")) && !Places.IsAir(place) ? 110f : !animals ? FilmFrom : at != null ? int.Parse(at.Split(',')[1]) : 22f;
            _game.Prepare();
            _game.Bot = new Explorer { DoTricks = !chase };
            _game.StartRun();
            // Quickly to where the ride is fast.
            Time.timeScale = 4f;
            while (!_sim.Over && (storm ? _sim.Weather.Phase == WeatherPhase.Calm : _sim.S < from || (!animals && Places.IsAir(place) && !_sim.Gliding))) yield return null;
            Time.timeScale = 1f;
            yield return null;
            _game.Coach.Restart();
            Time.captureFramerate = Fps;
            for (; frame < (power || animals ? 4 : chase ? 5 : 10) * Fps && !_sim.Over; frame++)
            {
                if (power && frame == 0) _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Coin, S = _sim.S + 0.5f, X = _sim.X, H = _sim.H + 0.75f, HalfWidth = 9f, HalfLength = 0.5f, Coins = BigPowers.Coins });
                if (power && frame == 14)
                {
                    if (!_sim.UseBig()) Log("NOT FULL");
                    // These two are at their best when there is something in the way.
                    if (_sim.Smashing) _game.Bot = new Ram();
                }
                // "chase-<world>": the danger comes up right behind the rider and stays there.
                if (chase) typeof(RunSimulation).GetField("_dangerGoal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(_sim, Mathf.Lerp(8f, 3.4f, frame / 50f) + 0.5f * Mathf.Sin(frame * 0.09f));
                // Nothing found on the way may hide the danger, which comes close in the second half.
                _sim.Course.Items.RemoveAll(i => i.Kind == ItemKind.Power || (frame > 120 && i.Kind == ItemKind.Orb));
                if (frame == 30 && !storm && !power && !animals && !chase) _sim.Give(place == PlaceKind.IceCave ? PowerKind.Giant : Places.IsAir(place) ? PowerKind.Magnet : PowerKind.DoubleScore);
                if (!storm && !power && !animals && !chase && (frame == 150 || frame == 195) && place != PlaceKind.IceCave) PutBump();
                yield return null;
                foreach (var loop in audio.Loops) sounds.AppendLine(string.Format(CultureInfo.InvariantCulture, "L {0} {1} {2:0.000}", frame, loop.clip.name, loop.volume));
                Hidden(Path.Combine(folder, frame.ToString("0000") + ".jpg"), 1080, 1920);
            }
            File.WriteAllText(Path.Combine(folder, "sounds.txt"), sounds.ToString());
            Log($"{frame} pictures, {_sim.S:0} m, end {_sim.End}, hits {_sim.SmallHits}");
            Application.Quit();
        }

        /// <summary>Rides down many slopes quickly and tells where the animals look biggest.</summary>
        IEnumerator Scout()
        {
            Quality.Locked = true;
            var place = _game.FixedPlace.Value;
            var wild = FindFirstObjectByType<Wildlife>();
            var cam = Camera.main.transform;
            float high = Mathf.Tan(Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad), started = Time.realtimeSinceStartup;
            var found = new System.Collections.Generic.List<(float Score, string Text)>();
            for (int seed = 1; seed <= 40 && Time.realtimeSinceStartup - started < 80f; seed++)
            {
                _game.FixedSeed = seed;
                _game.Prepare();
                _game.Bot = new Explorer();
                _game.StartRun();
                Time.timeScale = 6f;
                float best = 0f, bestS = 0f; string who = "";
                while (!_sim.Over && _sim.S < 240f && _sim.Span.Place == place)
                {
                    yield return null;
                    if (_sim.S < 40f) continue;
                    float score = 0f; string names = "";
                    foreach (Transform t in wild.transform)
                    {
                        if (!t.gameObject.activeSelf) continue;
                        var b = t.GetComponent<Renderer>().bounds;
                        var p = cam.InverseTransformPoint(b.center);
                        if (p.z < 3f || Mathf.Abs(p.x) + b.extents.x * 0.6f > p.z * high * 0.5625f || Mathf.Abs(p.y) > p.z * high * 0.8f) continue;
                        float size = b.extents.magnitude / (p.z * high);
                        score += Mathf.Min(size, 0.4f);
                        if (size > 0.04f && !names.Contains(t.name)) names += t.name + " ";
                    }
                    if (score > best) { best = score; bestS = _sim.S; who = names; }
                }
                found.Add((best, $"{seed},{bestS:0} {best:0.00} {who}"));
            }
            found.Sort((a, b) => b.Score.CompareTo(a.Score));
            for (int i = 0; i < Mathf.Min(5, found.Count); i++) Log($"best {i}: {found[i].Text}(of {found.Count})");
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
        /// <summary>The parts of the app icon: the rider alone on black and on white (that gives a clean edge), and the world behind.</summary>
        IEnumerator IconParts()
        {
            Quality.Locked = true;
            var hud = FindFirstObjectByType<Hud>();
            hud.enabled = false;
            var cam = Camera.main;
            var rider = FindFirstObjectByType<RiderView>().transform;
            var sun = FindFirstObjectByType<Light>();
            _game.FixedPlace = PlaceKind.Dunes;
            _game.Prepare();
            yield return new WaitForSeconds(1f);
            var head = rider.Find("Lean/Body/Head");
            // A laugh instead of the small smile.
            var laugh = new LowPolyMesh().Of(Surface.Plain);
            laugh.Ball(new Vector3(0, 0.082f, 0.196f), new Vector3(0.088f, 0.058f, 0.036f), 3, Models.C(0x6E1420));
            laugh.Ball(new Vector3(0, 0.112f, 0.207f), new Vector3(0.07f, 0.019f, 0.029f), 3, Models.C(0xFFFFFF, 120));
            laugh.Ball(new Vector3(0, 0.05f, 0.204f), new Vector3(0.05f, 0.023f, 0.027f), 3, Models.C(0xFF6F7D));
            var mouth = new GameObject("Laugh");
            mouth.transform.SetParent(head, false);
            mouth.AddComponent<MeshFilter>().sharedMesh = laugh.ToMesh("Laugh");
            mouth.AddComponent<MeshRenderer>().sharedMaterial = head.GetComponent<MeshRenderer>().sharedMaterial;
            while (Mathf.Repeat(Time.time, 4.6f) < 1.1f || Mathf.Repeat(Time.time, 4.6f) > 1.4f || Mathf.Repeat(Time.time, 3.1f) < 0.2f) yield return null;

            const int Own = 30;
            foreach (var t in rider.GetComponentsInChildren<Transform>()) t.gameObject.layer = Own;
            int mask = cam.cullingMask;
            var turn = sun.transform.rotation;
            Vector3 f = rider.forward, r = rider.right, feet = rider.position;
            (string, Vector3, Vector3, float)[] views =
            {
                ("a", new Vector3(0.9f, 1.25f, 2.7f), new Vector3(0.05f, 1.02f, 0f), 36f),
                ("b", new Vector3(-0.9f, 0.95f, 2.5f), new Vector3(0f, 1f, 0f), 38f),
                ("c", new Vector3(0.5f, 1.5f, 2.2f), new Vector3(0.05f, 1.02f, 0f), 42f),
            };
            foreach (var (name, from, to, angle) in views)
            {
                cam.transform.position = feet + f * from.z + r * from.x + Vector3.up * from.y;
                cam.transform.LookAt(feet + f * to.z + r * to.x + Vector3.up * to.y);
                cam.fieldOfView = angle;
                // Light from the left above the camera.
                sun.transform.rotation = cam.transform.rotation * Quaternion.Euler(34f, 38f, 0f);
                Shader.SetGlobalVector("_SlideSunDir", -sun.transform.forward);
                cam.cullingMask = 1 << Own;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black; Hidden(Path.Combine(_folder, $"icon-{name}-black.png"), 1024, 1024, false);
                cam.backgroundColor = Color.white; Hidden(Path.Combine(_folder, $"icon-{name}-white.png"), 1024, 1024, false);
            }
            cam.cullingMask = mask & ~(1 << Own);
            cam.clearFlags = CameraClearFlags.Skybox;
            sun.transform.rotation = turn;
            Shader.SetGlobalVector("_SlideSunDir", -sun.transform.forward);
            foreach (var place in new[] { PlaceKind.Volcano, PlaceKind.Snow, PlaceKind.City, PlaceKind.Sky })
            {
                _game.FixedPlace = place;
                _game.Prepare();
                yield return new WaitForSeconds(0.5f);
                f = rider.forward; r = rider.right; feet = rider.position;
                var sight = GameObject.Find("Landmark").transform;
                cam.transform.position = feet + Vector3.up * 7f;
                cam.transform.LookAt(sight.position + Vector3.up * 62f);
                cam.fieldOfView = 24f;
                Hidden(Path.Combine(_folder, $"icon-back-{place}.png"), 1024, 1024, false);
            }
            Log("icon done");
            Application.Quit();
        }

        /// <summary>Pictures in the shape of a phone to design the first screen with: "riders" alone on black and on white,
        /// "worlds" with the rider in front of every big sight, or a world name for the danger right behind the rider.</summary>
        IEnumerator Home(string what)
        {
            const int W = 1080, H = 2340, Own = 30;
            Quality.Locked = true;
            FindFirstObjectByType<Hud>().enabled = false;
            var cam = Camera.main;
            var rider = FindFirstObjectByType<RiderView>().transform;
            var me = SaveData.Now;
            _game.PlainKit = false;
            me.Owned = 255;
            yield return new WaitForSeconds(1f);
            Vector3 f = Vector3.forward, r = Vector3.right, feet = Vector3.zero;
            void Here() { f = rider.forward; r = rider.right; feet = rider.position; }
            void Look(string name, Vector3 from, Vector3 to, float angle, int w, int h)
            {
                cam.transform.position = feet + f * from.z + r * from.x + Vector3.up * from.y;
                cam.transform.LookAt(feet + f * to.z + r * to.x + Vector3.up * to.y);
                cam.fieldOfView = angle;
                Hidden(Path.Combine(_folder, "home-" + name + ".png"), w, h, false);
            }
            IEnumerator Wave() { while (Mathf.Repeat(Time.time, 4.6f) < 1.1f || Mathf.Repeat(Time.time, 4.6f) > 1.4f || Mathf.Repeat(Time.time, 3.1f) < 0.2f) yield return null; }

            if (what == "riders")
            {
                var sun = FindFirstObjectByType<Light>();
                int mask = cam.cullingMask;
                foreach (CharacterKind who in System.Enum.GetValues(typeof(CharacterKind)))
                {
                    _game.FixedPlace = PlaceKind.Dunes;
                    me.Choose(who);
                    _game.Prepare();
                    yield return new WaitForSeconds(0.5f);
                    yield return Wave();
                    Here();
                    foreach (var t in rider.GetComponentsInChildren<Transform>()) t.gameObject.layer = Own;
                    cam.cullingMask = 1 << Own;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    for (int side = -1; side <= 1; side++)
                    {
                        var from = new Vector3(side * 1.5f, 1.35f, side == 0 ? 4f : 3.7f);
                        sun.transform.rotation = Quaternion.LookRotation(-(f * from.z + r * from.x)) * Quaternion.Euler(34f, 38f, 0f);
                        Shader.SetGlobalVector("_SlideSunDir", -sun.transform.forward);
                        cam.backgroundColor = Color.black; Look($"{who}{side + 1}-black", from, new Vector3(0f, 0.95f, 0f), 38f, 1000, 1000);
                        cam.backgroundColor = Color.white; Look($"{who}{side + 1}-white", from, new Vector3(0f, 0.95f, 0f), 38f, 1000, 1000);
                    }
                    cam.cullingMask = mask;
                    cam.clearFlags = CameraClearFlags.Skybox;
                }
            }
            else if (what == "worlds")
            {
                foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
                {
                    _game.FixedPlace = place;
                    me.Choose((CharacterKind)((int)place % 8));
                    _game.Prepare();
                    yield return new WaitForSeconds(0.8f);
                    yield return Wave();
                    Here();
                    var old = rider.rotation;
                    var to = GameObject.Find("Landmark").transform.position - feet; to.y = 0f; to.Normalize();
                    rider.gameObject.SetActive(false);
                    f = to; r = Vector3.Cross(Vector3.up, f);
                    Look(place + "-back", new Vector3(0f, 3.2f, -5f), new Vector3(0f, 2.2f, 20f), 52f, W, H);
                    Look(place + "-far", new Vector3(0f, 9f, -5f), new Vector3(0f, 8f, 20f), 34f, W, H);
                    rider.gameObject.SetActive(true);
                    // Turned around, so the face and the big sight are in one picture.
                    rider.rotation = Quaternion.LookRotation(Quaternion.AngleAxis(-22f, Vector3.up) * -to, Vector3.up);
                    Look(place + "-hero", new Vector3(0f, 1.5f, -4.6f), new Vector3(0f, 1.75f, 0f), 52f, W, H);
                    Look(place + "-low", new Vector3(0.5f, 0.75f, -4f), new Vector3(0.1f, 1.75f, 0f), 56f, W, H);
                    rider.rotation = old;
                }
            }
            else
            {
                _game.FixedPlace = (PlaceKind)System.Enum.Parse(typeof(PlaceKind), what, true);
                _game.Bot = new AutoRider();
                _game.Prepare();
                yield return null;
                _game.StartRun();
                while (_sim.S < 100f) yield return null;
                for (int i = 0; i < 2; i++) { PutBump(); yield return new WaitForSeconds(1f); }
                for (int i = 0; i < 6; i++)
                {
                    yield return new WaitForSeconds(0.25f);
                    Here();
                    Look(what + "-chase" + i, new Vector3(-1.3f, 1f, 4.6f), new Vector3(0f, 1.7f, 0f), 54f, W, H);
                    Look(what + "-side" + i, new Vector3(3.4f, 1.1f, 3.4f), new Vector3(0f, 1.7f, 0f), 54f, W, H);
                }
            }
            Log("home done");
            Application.Quit();
        }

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
