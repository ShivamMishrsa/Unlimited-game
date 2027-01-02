#if UNITY_EDITOR || SLIDVENTURE_DEMO
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Slidventure.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Slidventure.Game
{
    /// <summary>
    /// Test builds only. "-demo <world>|danger-<world>|special-<world>|fail|long|touch|powers|boost|big|extras|riders|skins|rides|menus|money|store|child|film-<world>|chase-<world>|animals-<world>|storm-<world>|weather-<world>|look-<world>|power-<rider>|posters|icon|home-<world>|start-<world>|save1|save2|save3|hints-snow|hints-jungle|hints-canyon folder", where <world> is a name from PlaceKind, plays by itself, saves screenshots and numbers, then quits.
    /// The parts do not depend on each other, so they can run at the same time.
    /// </summary>
    public sealed partial class DemoMode : MonoBehaviour
    {
        GameBootstrap _game;
        RunSimulation _sim;
        string _part, _folder;
        readonly List<float> _times = new List<float>();
        int _skip;
        bool _measure;
        int _most;

        void Start()
        {
            _game = GetComponent<GameBootstrap>();
            Application.quitting += () => Debug.Log($"[Demo] quitting after {Time.realtimeSinceStartup:0.0} s, focused {Application.isFocused}, escape {Keyboard.current?.escapeKey.isPressed}, keyboard on {Keyboard.current?.enabled}, mouse on {Mouse.current?.enabled}");
            _sim = _game.Sim;
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-demo");
            if (i < 0 || i + 2 >= args.Length) { enabled = false; return; }
            _part = args[i + 1];
            _folder = args[i + 2];
            Directory.CreateDirectory(_folder);
            // No sound, and other programs go first.
            AudioListener.volume = 0f;
            try { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; } catch (Exception) { }
            // Somebody may be working on this computer: their keys and clicks must not reach the test.
            if (Keyboard.current != null) InputSystem.DisableDevice(Keyboard.current);
            if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
            SaveData.UseTest();
            _game.PlainKit = true;
            _game.NoMoney = _part != "money" && _part != "store" && _part != "child";
            _game.FixedSeed = 5;
            // The title screen was already prepared with a random place; the first run replaces it.
            _game.FixedPlace = Enum.TryParse(_part.Substring(_part.IndexOf('-') + 1), true, out PlaceKind named) ? named : PlaceKind.Snow;
            if (_part.StartsWith("hints")) _game.FixedSeed = SeedWithEverything(_game.FixedPlace.Value);
            if (_part.StartsWith("save")) SaveData.UseTest(Path.Combine(_folder, "save-test"));
            _game.Prepare();
            if (_part == "riders") { StartCoroutine(Riders()); return; }
            if (_part == "skins") { StartCoroutine(SkinTour()); return; }
            if (_part == "rides") { StartCoroutine(SpecialRides()); return; }
            if (_part == "menus") { StartCoroutine(Menus()); return; }
            if (_part.StartsWith("save")) { StartCoroutine(Saving()); return; }
            if (_part.StartsWith("film") || _part.StartsWith("chase-") || _part.StartsWith("animals-") || _part.StartsWith("power-") || _part.StartsWith("storm")) { StartCoroutine(Film()); return; }
            if (_part.StartsWith("scout-")) { StartCoroutine(Scout()); return; }
            if (_part == "icon") { StartCoroutine(IconParts()); return; }
            if (_part == "posters") { StartCoroutine(Posters()); return; }
            if (_part.StartsWith("start-")) { StartCoroutine(StartFilm()); return; }
            if (_part.StartsWith("home-")) { StartCoroutine(Home(_part.Substring(5))); return; }
            if (_part == "money") { StartCoroutine(MoneyAds()); return; }
            if (_part == "store") { StartCoroutine(RealShop()); return; }
            if (_part == "child") { StartCoroutine(Child()); return; }
            if (_part == "boost") { StartCoroutine(Boost()); return; }
            if (_part == "touch") { StartCoroutine(Touch()); return; }
            if (_part == "powers") { StartCoroutine(AllPowers()); return; }
            if (_part == "big") { StartCoroutine(BigOnes()); return; }
            if (_part == "extras") { StartCoroutine(Extras()); return; }
            if (_part.StartsWith("hints")) { StartCoroutine(Hints()); return; }
            if (_part.StartsWith("special")) { StartCoroutine(Special()); return; }
            if (_part.StartsWith("look")) { StartCoroutine(Look()); return; }
            if (_part.StartsWith("wild")) { StartCoroutine(Wild()); return; }
            if (_part.StartsWith("sudden")) { StartCoroutine(SuddenOnes()); return; }
            if (_part.StartsWith("zoo")) { StartCoroutine(ZooTour()); return; }
            if (_part.StartsWith("cost-")) { StartCoroutine(Costs()); return; }
            if (_part == "change") { StartCoroutine(Changes()); return; }
            if (_part.StartsWith("weather")) { StartCoroutine(Storms()); return; }
            if (_part.StartsWith("danger")) { StartCoroutine(Dangers()); return; }
            bool ride = _part != "long" && _part != "fail";
            _game.Bot = new AutoRider { DoTricks = ride };
            StartCoroutine(ride ? Ride() : _part == "long" ? LongRide() : Fail());
        }

        void Update()
        {
            // Frames spent on saving a screenshot are not counted.
            if (_skip > 0) { _skip--; return; }
            if (_measure && Time.frameCount % 30 == 0)
            {
                int n = 0;
                foreach (var f in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (f.name == "Slope") for (int i = 0; i < f.sharedMesh.subMeshCount; i++) n += (int)f.sharedMesh.GetIndexCount(i);
                _most = Mathf.Max(_most, n);
            }
            if (_measure) _times.Add(Time.unscaledDeltaTime * 1000f);
        }

        IEnumerator Shot(string label)
        {
            string path = Path.Combine(_folder, label + ".png");
            if (Application.isBatchMode) Hidden(path);
            else ScreenCapture.CaptureScreenshot(path);
            _skip = 6;
            yield return null;
            yield return null;
        }

        /// <summary>A picture without a window: the camera draws the game and the texts into memory.</summary>
        void Hidden(string path, int width = 450, int height = 975, bool texts = true)
        {
            var cam = Camera.main;
            var canvas = FindFirstObjectByType<Hud>().GetComponent<Canvas>();
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var old = cam.targetTexture;
            cam.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 0.05f;
            canvas.enabled = texts;
            Canvas.ForceUpdateCanvases();
            FindFirstObjectByType<MirrorView>().DrawNow();
            cam.Render();
            canvas.enabled = true;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(path, path.EndsWith(".jpg") ? tex.EncodeToJPG(93) : tex.EncodeToPNG());
            cam.targetTexture = old;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.ForceUpdateCanvases();
            Destroy(tex);
            Destroy(target);
        }

        void Log(string text) => Debug.Log("[Demo] " + _part + ": " + text);

        IEnumerator Ride()
        {
            yield return new WaitForSeconds(1.2f);
            yield return Shot(_part + "-00-title");
            _game.StartRun();
            _measure = true;
            var kinds = new HashSet<string>();
            bool trick = false, fast = false;
            float later = 0f;
            RideKind before = _sim.Ride;
            // Through this place, over the link, and a little way into the next place.
            var first = _sim.Span.Place;
            float stop = float.MaxValue;
            while (!_sim.Over && _sim.S < stop)
            {
                bool shot = false;
                if (stop == float.MaxValue && _sim.Span.Place != first) stop = _sim.S + 90f;
                if (_sim.Ride != before)
                {
                    before = _sim.Ride;
                    yield return new WaitForSeconds(0.22f);
                    yield return Shot(_part + "-03-change-to-" + before + (int)_sim.S);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(_part + "-04-now-" + before + (int)_sim.S);
                }
                foreach (var row in _sim.Course.Rows)
                {
                    float d = row.S - row.HalfLength - _sim.S;
                    if (d > 5f && d < 9f && kinds.Add(_sim.Ride + "-" + row.Kind)) { yield return Shot(_part + "-02-" + _sim.Ride + "-" + row.Kind); shot = true; break; }
                }
                if (!shot && !fast && _sim.InWind) { fast = true; yield return new WaitForSeconds(0.5f); yield return Shot(_part + "-06-wind"); }
                if (!shot && _sim.S > later + 170f && _sim.Grounded) { later = _sim.S; yield return Shot(_part + "-07-at-" + (int)_sim.S); }
                if (!shot && !trick && _sim.InTrick && _sim.TrickProgress > 0.3f) { trick = true; yield return Shot(_part + "-05-trick"); }
                yield return null;
            }
            _times.Sort();
            Log($"{_sim.S:0} m, end {_sim.End}, hits {_sim.SmallHits}, score {_sim.Score}; set up in {_game.SetUpSeconds:0.00} s, most slope triangles {_most / 3:N0}; frame median {_times[_times.Count / 2]:0.0} ms, 99% {_times[_times.Count * 99 / 100]:0.0} ms, worst {_times[_times.Count - 1]:0.0} ms");
            Application.Quit();
        }

        /// <summary>Rides through one world and takes a picture whenever animals or a home are close.</summary>
        IEnumerator Wild()
        {
            Quality.Locked = true;
            if (int.TryParse(Environment.GetEnvironmentVariable("SLIDE_LEVEL"), out int level)) _game.SetQuality(level);
            if (int.TryParse(Environment.GetEnvironmentVariable("SLIDE_SEED"), out int other)) _game.FixedSeed = other;
            var slope = FindFirstObjectByType<SlopeView>();
            var stops = new List<(float S, string Name, float X)>(); float home = 0f;
            var add = slope.Settled;
            slope.Settled = h => { add(h); stops.Add((h.Move >= AnimalMove.Fly ? h.S + 26f : h.S + 7f, h.Kind + " " + h.Move, h.X)); };
            _game.Prepare();
            _game.Bot = new AutoRider();
            _game.StartRun();
            int taken = 0; string seen = ""; var had = new HashSet<string>();
            while (taken < 4 && _sim.S < 420f && !_sim.Over && Time.realtimeSinceStartup < 60f)
            {
                if (slope.LastHome != home) { home = slope.LastHome; stops.Add((home, "home", 0f)); }
                for (int i = 0; i < stops.Count; i++)
                {
                    if (_sim.S < 18f || _sim.S < stops[i].S - 21f || had.Contains(stops[i].Name)) continue;
                    if (_sim.S < stops[i].S - 15f) { had.Add(stops[i].Name); seen += $" {stops[i].Name} x {stops[i].X:0}"; yield return Shot($"80-{_game.FixedPlace}-{taken++}"); }
                    stops.RemoveAt(i); break;
                }
                yield return null;
            }
            Log(taken + " pictures:" + seen);
            Application.Quit();
        }

        /// <summary>A sharp bend, and sudden things on their way and in place. Also checks that none is drawn too early.</summary>
        IEnumerator SuddenOnes()
        {
            Quality.Locked = true;
            var place = _game.FixedPlace.Value;
            var course = new CourseGenerator();
            int best = 0;
            for (int seed = 1; seed < 400; seed++)
            {
                course.Reset(seed, place);
                course.ExtendTo(900f);
                var kinds = new HashSet<RowKind>();
                int n = 0;
                foreach (var row in course.Rows) if (row.WakeS > 0f && course.SpanAt(row.S).Place == place && (!Places.IsAir(place) || course.SpanAt(row.S).Ride == RideKind.Kite)) { n++; kinds.Add(row.Kind); }
                if (n + kinds.Count * 3 > best) { best = n + kinds.Count * 3; _game.FixedSeed = seed; }
            }
            _game.Prepare();
            _game.Bot = new AutoRider();
            _game.StartRun();
            int taken = 0, woken = 0, bends = 0, early = 0;
            string seen = "";
            bool turn = false;
            var had = new HashSet<RowKind>();
            var items = FindFirstObjectByType<ItemsView>();
            _sim.Course.ExtendTo(300f);
            while (!_sim.Over && _sim.S < 900f && (_sim.Span.Place == place || _sim.S < 30f) && taken < 4)
            {
                Time.timeScale = _sim.S < 200f ? 4f : 1f;
                int b = Bends.IndexAt(_game.FixedSeed.Value, _sim.S + 14f);
                if (!turn && b >= 0 && _sim.S < Bends.StartOf(_game.FixedSeed.Value, b) + 4f) { turn = true; bends++; yield return Shot($"80-{place}-{taken++}"); }
                foreach (var row in _sim.Course.Rows)
                {
                    if (row.WakeS <= 0f || row.S < _sim.S) continue;
                    if (_sim.S < row.WakeS) { foreach (var it in _sim.Course.Items) if (it.WakeS == row.WakeS && items.Shows(it)) early++; break; }
                    if (_sim.Course.SpanAt(row.S).Place != place || had.Contains(row.Kind) || _sim.S < row.WakeS + _sim.Speed * 0.25f || _sim.S > row.WakeS + _sim.Speed * 0.5f) break;
                    had.Add(row.Kind); woken++; seen += " " + row.Kind + "@" + (int)row.S;
                    yield return Shot($"80-{place}-{taken++}");
                    if (woken == 1 && taken < 4) { while (_sim.S < row.WakeS + _sim.Speed * 0.75f && !_sim.Over) yield return null; yield return Shot($"80-{place}-{taken++}"); }
                    break;
                }
                yield return null;
            }
            Log($"sudden:{seen}; bends {bends}, drawn too early {early}, over {_sim.Over}");
            Application.Quit();
        }

        /// <summary>One picture of every animal and every new thing beside the track.</summary>
        IEnumerator ZooTour()
        {
            var material = Resources.Load<Material>("LowPoly");
            yield return null; yield return null;
            var models = new List<(string Name, LowPolyMesh Model, float Size)>();
            if (_part == "zoo-blocks")
                foreach (PlaceKind p in Enum.GetValues(typeof(PlaceKind)))
                {
                    for (int v = 0; v < (p == PlaceKind.Volcano ? 5 : 4); v++) models.Add(($"{p}{v}", ObstacleModels.Block(p, v), 2.5f));
                    for (int v = 0; v < 4; v++) models.Add(($"{p}-low{v}", ObstacleModels.Bump(p, v), 1.15f));
                }
            else if (_part == "zoo-dangers")
            {
                models.Add(("snowball", DangerModels.Snowball(), 2.2f)); for (int v = 0; v < 2; v++) models.Add(("lump", DangerModels.SnowLump(v), 2f));
                models.Add(("whirl", DangerModels.SandWhirl(false), 2.6f)); models.Add(("whirl-in", DangerModels.SandWhirl(true), 2.6f));
                models.Add(("lava", DangerView.LavaWave(), 3.6f)); models.Add(("flood", DangerView.Flood(), 3.6f)); models.Add(("elephant", DangerModels.Elephant(), 1.7f));
                for (int v = 0; v < 3; v++) models.Add(("ice", DangerModels.IceChunk(v), 1.5f));
                models.Add(("storm", DangerView.Thunder(false), 3f)); models.Add(("storm-sky", DangerView.Thunder(true), 3f)); models.Add(("drone", DangerModels.Drone(), 2.4f));
                foreach (PlaceKind p in Enum.GetValues(typeof(PlaceKind))) models.Add(("roll", DangerModels.Roller(p), 2.2f));
                models.Add(("bar", WorldModels.LowBar(PlaceKind.Snow), 7f)); models.Add(("vines", WorldModels.LowBar(PlaceKind.Jungle), 8f)); models.Add(("target", WorldModels.Target(), 2f)); models.Add(("sink", WorldModels.SinkingSand(), 2f));
            }
            else foreach (AnimalKind k in Enum.GetValues(typeof(AnimalKind))) models.Add((k.ToString(), AnimalModels.Of(k), k == AnimalKind.Whale ? 7f : k == AnimalKind.Camel || k == AnimalKind.PolarBear || k == AnimalKind.Crocodile ? 2.6f : 1.3f));
            if (_part == "zoo") {
            models.Add(("village", SceneryModels.IglooVillage(), 6f)); models.Add(("igloo", SceneryModels.Igloo(), 4f)); models.Add(("frost", SceneryModels.FrostTree(), 3.4f)); models.Add(("acacia", SceneryModels.Acacia(), 3.4f));
            models.Add(("oasis", SceneryModels.Oasis(), 5f)); models.Add(("ember", SceneryModels.EmberTree(0), 3.4f)); models.Add(("crater", SceneryModels.Crater(), 8f)); models.Add(("obsidian", SceneryModels.Obsidian(0), 3.4f));
            models.Add(("far-goat", AnimalModels.Of(AnimalKind.Goat, true), 1.4f)); models.Add(("far-sheep", AnimalModels.Of(AnimalKind.Sheep, true), 1.4f)); models.Add(("street", SceneryModels.StreetTree(1), 3.6f)); models.Add(("banana", SceneryModels.Banana(), 2.8f)); models.Add(("bush", SceneryModels.FlowerBush(Models.C(0x2A6A34), Models.C(0x7CBC4E), Models.C(0xF0508C)), 1.4f)); models.Add(("mushroom", SceneryModels.GlowMushrooms(0), 2.2f));
            models.Add(("palm", SceneryModels.NeonPalm(0), 2.6f)); models.Add(("hoodoo", SceneryModels.Pillar(PlaceKind.Canyon, 0f, 9f, 0.88f, 1), 9f)); models.Add(("column", SceneryModels.Pillar(PlaceKind.Sky, 0f, 9f, 0.88f, 1), 9f)); models.Add(("pylon", SceneryModels.Pillar(PlaceKind.City, 0f, 9f, 0.88f, 1), 9f));
            }
            var cam = Camera.main;
            foreach (var f in FindObjectsByType<ChaseCamera>(FindObjectsSortMode.None)) f.enabled = false;
            var go = new GameObject("Zoo"); var filter = go.AddComponent<MeshFilter>(); var draw = go.AddComponent<MeshRenderer>();
            var target = new RenderTexture(300, 300, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            int cols = 9, rows = (models.Count + cols - 1) / cols, most = 0; string heavy = "";
            var sheet = new Texture2D(cols * 300, rows * 300, TextureFormat.RGB24, false);
            Shader.SetGlobalVector("_SlideHazeRange", new Vector4(400f, 0.001f, 0, 0));
            for (int i = 0; i < models.Count; i++)
            {
                var (name, model, size) = models[i];
                var mesh = model.ToMesh(name);
                heavy += $" {name} {model.Triangles}"; most = Mathf.Max(most, model.Triangles);
                filter.sharedMesh = mesh; Surfaces.Dress(draw, mesh, material);
                bool animal = _part == "zoo" && i <= (int)AnimalKind.NightDrone;
                go.transform.SetPositionAndRotation(new Vector3(0, 500, 0), Quaternion.Euler(0, animal ? 145f : _part == "zoo-dangers" ? 160f : 25f, 0));
                var middle = go.transform.position + Vector3.up * (size * 0.4f);
                cam.transform.position = middle + new Vector3(0, size * 0.45f, -size * 1.5f);
                cam.transform.LookAt(middle); cam.fieldOfView = 40f; cam.targetTexture = target;
                cam.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, 300, 300), i % cols * 300, (rows - 1 - i / cols) * 300);
                RenderTexture.active = null;
            }
            File.WriteAllBytes(Path.Combine(_folder, _part + ".jpg"), sheet.EncodeToJPG(90));
            Log("triangles:" + heavy);
            Application.Quit();
        }

        /// <summary>What every part of a picture costs: the same moment drawn again and again, with one part left out each time.</summary>
        IEnumerator Costs()
        {
            Quality.Locked = true;
            Application.targetFrameRate = -1;
            _game.Prepare();
            _game.Bot = new AutoRider();
            _game.StartRun();
            yield return new WaitForSeconds(9f);
            bool storm = Environment.GetEnvironmentVariable("SLIDE_STORM") == "1";
            while (storm && !_sim.Over && _sim.Weather.Strength < 0.95f) yield return null;
            var cam = Camera.main; var mirror = FindFirstObjectByType<MirrorView>();
            var one = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var clock = new System.Diagnostics.Stopwatch();
            var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            yield return null; yield return null;
            Log($"{_sim.S:0} m, draws {draws.LastValue}, triangles {tris.LastValue}");
            var all = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            float Draw(int w, int h, int msaa)
            {
                var target = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, msaa);
                cam.targetTexture = target;
                var took = new List<double>();
                for (int i = 0; i < 36; i++)
                {
                    clock.Restart();
                    mirror.DrawNow(); cam.Render();
                    RenderTexture.active = target; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null;
                    if (i > 5) took.Add(clock.Elapsed.TotalMilliseconds);
                }
                cam.targetTexture = null; RenderTexture.ReleaseTemporary(target);
                took.Sort();
                return (float)took[took.Count / 4];
            }
            // Four times as many dots as a phone has, so the card is the slow part here too.
            float Full() => Draw(2160, 4680, 1);
            Full();      // wakes the card up
            string chips = "first level";
            foreach (string chip in new[] { "Adreno (TM) 610", "Adreno (TM) 619", "Adreno (TM) 642L", "Adreno (TM) 660", "Adreno (TM) 710", "Adreno (TM) 740", "Adreno (TM) 830", "Adreno (TM) 506", "Mali-G52 MC2", "Mali-G57", "Mali-G68 MC4", "Mali-G610", "Mali-G78", "Mali-G715-Immortalis MC11", "Mali-T830", "PowerVR Rogue GE8320", "Samsung Xclipse 920", "Apple A15 GPU" }) chips += $" | {chip}: {Quality.LevelFor(chip)}";
            Log(chips);
            for (int level = 0; level < 6; level++)
            {
                _game.SetQuality(level);
                yield return null; yield return null; yield return null; yield return null; yield return null;
                long corners = tris.LastValue, calls = draws.LastValue;
                float tiny = Draw(108, 234, 1), full = Full();
                Log($"level {level}: processor and corners {tiny:0.00} ms, dots {full - tiny:0.00} ms, with smooth edges {Draw(2160, 4680, level < 3 ? 4 : 2) - tiny:0.00} ms, draws {calls}, triangles {corners}");
            }
            foreach (int level in new[] { 0, 3 })
            {
                _game.SetQuality(level);
                yield return null;
                float whole = Full();
                string text = $"level {level}, whole {whole:0.00}; without";
                var groups = new SortedDictionary<string, List<Renderer>>();
                foreach (var r in all)
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.gameObject.layer == 5) continue;
                    var top = r.transform; while (top.parent != null && top.parent.name != "World") top = top.parent;
                    string name = top.name == "Effects" ? "fx" : top.name == "Landmarks" ? "sight " + r.name : top.name;
                    if (!groups.TryGetValue(name, out var list)) groups[name] = list = new List<Renderer>();
                    list.Add(r);
                }
                foreach (var g in groups)
                {
                    foreach (var r in g.Value) r.enabled = false;
                    long corners = 0; foreach (var r in g.Value) if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null) for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) corners += mf.sharedMesh.GetIndexCount(k) / 3;
                    text += $" | {g.Key} ({g.Value.Count}, {corners / 1000}k) {whole - Full():0.00}";
                    foreach (var r in g.Value) r.enabled = true;
                }
                foreach (var r in all) if (r != null) r.forceRenderingOff = true;
                text += $" | nothing at all {Full():0.00}";
                foreach (var r in all) if (r != null) r.forceRenderingOff = false;
                var sky = cam.clearFlags; cam.clearFlags = CameraClearFlags.SolidColor; text += $" | sky {whole - Full():0.00}"; cam.clearFlags = sky;
                var sun = RenderSettings.sun; var was = sun.shadows; sun.shadows = LightShadows.None; text += $" | shadows {whole - Full():0.00}"; sun.shadows = LightShadows.Hard; text += $" | soft edges of shadows {whole - Full():0.00}"; sun.shadows = was;
                Log(text);
                yield return null;
            }
            Application.Quit();
        }

        /// <summary>From world to world: how long the frames around every change take. Only worth something with real drawing.</summary>
        IEnumerator Changes()
        {
            Quality.Locked = true;
            if (Environment.GetEnvironmentVariable("SLIDE_FREE") == "1") { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
            _game.Bot = new AutoRider { DoTricks = false };
            _game.StartRun();
            yield return new WaitForSeconds(2f);
            Timing.On = true;
            Time.timeScale = 3f;
            if (float.TryParse(Environment.GetEnvironmentVariable("SLIDE_SHIFT"), out float near0)) GameBootstrap.ShiftDistance = near0;
            Span span = _sim.Span;
            var all = new List<float>(); var near = new List<float>();
            float since = 99f, worst = 0f; string worsts = "";
            int gc = GC.CollectionCount(0);
            while (!_sim.Over && _sim.S < 3700f && Time.realtimeSinceStartup < 58f)
            {
                yield return null;
                float ms = Time.unscaledDeltaTime * 1000f;
                since += Time.unscaledDeltaTime;
                all.Add(ms);
                if (ms > 21f) Log($"slow frame {ms:0.0} ms at {_sim.S:0} m, garbage {GC.CollectionCount(0) - gc}, all steps {Timing.Total():0.0} ms");
                Timing.Total(true);
                if (since < 1f) { near.Add(ms); worst = Mathf.Max(worst, ms); }
                else if (worst > 0f) { worsts += $" {worst:0.0}"; worst = 0f; }
                if (_sim.Span == span) continue;
                span = _sim.Span; since = 0f; worsts += $" | {span.Place} {span.Ride}:";
            }
            all.Sort(); near.Sort();
            Log($"{_sim.S:0} m, end {_sim.End}, {all.Count} frames, median {all[all.Count / 2]:0.0} ms, 99% {all[all.Count * 99 / 100]:0.0}, worst {all[all.Count - 1]:0.0} {all[all.Count - 2]:0.0} {all[all.Count - 3]:0.0}; near a change 95% {near[near.Count * 95 / 100]:0.0}, garbage {GC.CollectionCount(0) - gc}");
            Log("worst after each change" + worsts);
            Log("slow steps: " + string.Join(", ", Timing.Slow));
            foreach (var step in Timing.Steps) Log($"{step.Key}: mean {step.Value.Sum / step.Value.Count:0.00} ms, worst {step.Value.Worst:0.00} at {step.Value.At:0} m");
            Application.Quit();
        }

        IEnumerator LongRide()
        {
            _game.StartRun();
            Time.timeScale = 3f;
            Span span = null;
            string places = "";
            float next = 600f, flag = SaveData.Now.BestDistance - 16f;
            while (!_sim.Over && _sim.S < 3700f)
            {
                if (flag > 0f && _sim.S > flag) { flag = -1f; yield return Shot("21-best-flag"); }
                if (_sim.S > next) { yield return Shot("20-long-" + next); next += 600f; }
                if (_sim.Span.NewPlace && _sim.Span != span) { span = _sim.Span; places += " " + span.Place; }
                yield return null;
            }
            Log($"{_sim.S:0} m, places{places}, end {_sim.End}, hits {_sim.SmallHits}, camera is {Camera.main.transform.position.magnitude:0} m from the origin, slope pieces {FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} mesh objects");
            Application.Quit();
        }

        // ---- Real touch events, through the same path as a finger on a phone ----

        Touchscreen _screen;

        void Finger(UnityEngine.InputSystem.TouchPhase phase, Vector2 pos, int id = 1) =>
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = id, phase = phase, position = pos * new Vector2(Screen.width, Screen.height) });

        IEnumerator Stroke(Vector2 from, Vector2 to, float seconds)
        {
            Finger(UnityEngine.InputSystem.TouchPhase.Began, from);
            yield return null;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Finger(UnityEngine.InputSystem.TouchPhase.Moved, Vector2.Lerp(from, to, t / seconds));
                yield return null;
            }
            Finger(UnityEngine.InputSystem.TouchPhase.Ended, to);
            yield return null;
        }

        IEnumerator Touch()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _screen = InputSystem.AddDevice<Touchscreen>();
            var low = new Vector2(0.4f, 0.3f);
            yield return new WaitForSeconds(1f);
            yield return Shot("08-title-wide");

            yield return TapOn("Ride");
            yield return new WaitForSeconds(0.3f);
            Log("tap starts the run: " + (_sim.S > 1f));
            _sim.Course.Items.Clear();

            yield return Stroke(low, low + new Vector2(0.2f, 0f), 0.25f);
            yield return new WaitForSeconds(0.4f);
            Log($"drag steers: {_sim.X > 1.5f} (x = {_sim.X:0.0})");

            yield return Stroke(low, low + new Vector2(0f, 0.2f), 0.1f);
            bool jumped = !_sim.Grounded;
            yield return Stroke(low, low, 0.03f);
            Log($"swipe up jumps: {jumped}, tap in the air starts a trick: {_sim.InTrick}");
            yield return Shot("08-trick-wide");
            while (!_sim.Grounded) yield return null;
            Log($"trick finished: {_sim.Tricks == 1}, hits {_sim.SmallHits}");

            // One thumb holds the steering while the other flicks up; then the first one steers on.
            _sim.Course.Items.Clear();
            var right = new Vector2(0.8f, 0.4f);
            Finger(UnityEngine.InputSystem.TouchPhase.Began, low);
            yield return new WaitForSeconds(0.3f);
            float held = _sim.TargetX;
            Finger(UnityEngine.InputSystem.TouchPhase.Began, right, 2);
            yield return null;
            Finger(UnityEngine.InputSystem.TouchPhase.Moved, right + new Vector2(0f, 0.03f), 2);
            yield return null;
            Finger(UnityEngine.InputSystem.TouchPhase.Ended, right + new Vector2(0f, 0.09f), 2);
            yield return null; yield return null; yield return null;
            Log($"second thumb jumps: {!_sim.Grounded}, without moving the ride: {Mathf.Abs(_sim.TargetX - held) < 0.01f}");
            for (int i = 1; i <= 8; i++) { Finger(UnityEngine.InputSystem.TouchPhase.Moved, low - new Vector2(0.025f * i, 0f)); yield return null; }
            Finger(UnityEngine.InputSystem.TouchPhase.Ended, low - new Vector2(0.2f, 0f));
            yield return null;
            Log($"first thumb steers on: {_sim.TargetX < held - 1.5f}, no trick by mistake: {!_sim.InTrick}");
            while (!_sim.Grounded) yield return null;

            _game.Pause();
            float at = _sim.S;
            yield return new WaitForSeconds(0.4f);
            Log("pause stops the ride: " + (_sim.S == at));
            yield return Shot("08-paused-wide");
            var beside = new Vector2(0.05f, 0.08f);
            yield return Stroke(beside, beside, 0.05f);
            Log("tapping beside a button changes nothing: " + (_game.StateName == "Paused"));
            bool music = Settings.Music;
            yield return TapOn("Music");
            Log("music switch works: " + (Settings.Music != music));
            yield return TapOn("Music");
            int steering = Settings.Steering;
            yield return TapOn("Steering");
            Log("steering choice works: " + (Settings.Steering == (steering + 1) % 3));
            yield return TapOn("Steering"); yield return TapOn("Steering");
            yield return TapOn("Continue");
            yield return new WaitForSeconds(0.7f);
            yield return Shot("08-count-wide");
            Log("counts down first: " + (_sim.S == at));
            yield return new WaitForSeconds(1.2f);
            Log("then the ride goes on: " + (_sim.S > at && _game.StateName == "Riding"));

            float x = _sim.TargetX;
            yield return TapOn("pause");
            Log("pause button works and does not steer: " + (_game.StateName == "Paused" && _sim.TargetX == x));
            yield return TapOn("Home");
            yield return new WaitForSeconds(0.5f);
            Log("home button works: " + (_game.StateName == "Title"));
            yield return TapOn("gear");
            yield return Shot("08-settings-wide");
            yield return Stroke(beside, beside, 0.05f);
            Log("settings stay open and the game does not start: " + (_game.StateName == "Title" && GameObject.Find("Done") != null));
            yield return TapOn("Done");
            yield return TapOn("Ride");
            yield return new WaitForSeconds(0.3f);
            Log("starts again after settings: " + (_game.StateName == "Riding") + ", sounds played " + _game.SoundsPlayed);
            _sim.Course.Items.Clear();

            yield return Stroke(low + new Vector2(0f, 0.2f), low, 0.1f);
            Log("swipe down tucks: " + _sim.Tucked);
            yield return Shot("08-tuck-wide");
            while (!_sim.Over) yield return null;
            while (!_game.IsOver) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("08-over-wide");
            yield return Stroke(low, low, 0.05f);
            Log("tap rides again: " + (!_sim.Over && _sim.S < 20f));
            Application.Quit();
        }

        /// <summary>Boosters bought and used with real taps, the flight, a gate, and the boosters after a run.</summary>
        IEnumerator Boost()
        {
            UseTouch();
            var me = SaveData.Now;
            _game.PlainKit = false;
            me.Coins = 950;
            yield return new WaitForSeconds(0.6f);
            _game.GoHomeForTest();
            Log($"first ride has a rocket ready: {me.BoosterReady(BoosterKind.Rocket)}");
            yield return TapOn("Booster Magnet");
            Log($"buys and chooses a magnet: {me.Coins == 350 && me.BoosterReady(BoosterKind.Magnet)}");
            yield return TapOn("Booster Score");
            Log($"double score is too expensive: {me.Coins == 350 && !me.BoosterReady(BoosterKind.Score)}, still on the title: {_game.StateName == "Title"}");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("70-boost-title");
            _game.Bot = new AutoRider();
            var free = new Vector2(0.6f, 0.5f);
            yield return Stroke(free, free, 0.05f);
            for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.2f); yield return Shot("70-start-" + i); }
            yield return Shot("70-boost-a");
            Log($"flies: {_sim.Launching}, magnet {_sim.Has(PowerKind.Magnet)}, rockets left {me.BoostersOf(BoosterKind.Rocket)}, magnets left {me.BoostersOf(BoosterKind.Magnet)}");
            while (_sim.S < 60f) yield return null;
            yield return Shot("70-boost-b");
            while (_sim.S < 85f) yield return null;
            yield return Shot("70-boost-c");
            while (_sim.S < 180f) yield return null;
            yield return Shot("70-boost-d");
            while (_sim.S < 345f) yield return null;
            yield return Shot("70-boost-e");
            Log($"lands and rides on: {!_sim.Over && !_sim.Flying}, coins {_sim.Coins}");
            while (_sim.S < 478f) yield return null;
            yield return Shot("70-boost-gate");
            _game.Bot = new Ram();
            while (!_game.IsOver) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("70-boost-over");
            var shown = GameObject.Find("Purse").GetComponentInChildren<UnityEngine.UI.Text>();
            Log($"coins shown after the run are right: {shown.text == me.Coins.ToString("N0")} ({shown.text})");
            yield return TapOn("Booster Rocket");
            Log($"chosen after a run: {me.BoosterReady(BoosterKind.Rocket)}, no new ride yet: {_game.IsOver}");
            yield return Shot("70-boost-over-2");
            _game.Bot = null;
            yield return Stroke(free, free, 0.05f);
            yield return new WaitForSeconds(0.4f);
            Log($"rocket again: {_sim.Launching}, left {me.BoostersOf(BoosterKind.Rocket)}");
            Application.Quit();
        }

        /// <summary>Finds a visible button by name and taps the middle of it.</summary>
        IEnumerator TapOn(string label)
        {
            yield return null;
            foreach (var r in FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (r.name == label && r.gameObject.activeInHierarchy)
                {
                    Vector2 at = r.TransformPoint(r.rect.center);
                    at = new Vector2(at.x / Screen.width, at.y / Screen.height);
                    yield return Stroke(at, at, 0.05f);
                    yield break;
                }
            Log("BUTTON NOT FOUND: " + label);
        }

        /// <summary>Every power-up, each seen once.</summary>
        IEnumerator AllPowers()
        {
            _game.Bot = new AutoRider();
            _game.StartRun();
            while (_sim.S < 70f) yield return null;
            foreach (PowerKind kind in Enum.GetValues(typeof(PowerKind)))
            {
                _sim.Give(kind);
                yield return new WaitForSeconds(1.3f);
                if (kind == PowerKind.Freeze) { PutBump(); yield return new WaitForSeconds(0.5f); PutBump(); yield return new WaitForSeconds(0.7f); }
                yield return Shot("50-" + kind);
                while (kind != PowerKind.Shield && _sim.PowerLeft(kind) > 0.5f) { Time.timeScale = 3f; yield return null; }
                Time.timeScale = 1f;
                if (_sim.Over) break;
            }
            Log($"powers: end {_sim.End}, {_sim.S:0} m, quality level {_game.QualityLevel}, sounds {_game.SoundsPlayed}");
            Application.Quit();
        }

        /// <summary>Four quick pictures of one world, and how long a frame takes. SLIDE_LEVEL picks the quality level.</summary>
        IEnumerator Look()
        {
            Quality.Locked = true;
            if (Environment.GetEnvironmentVariable("SLIDE_FREE") == "1") Application.targetFrameRate = -1;      // as fast as it can, to compare levels
            if (int.TryParse(Environment.GetEnvironmentVariable("SLIDE_LEVEL"), out int level)) _game.SetQuality(level);
            if (_game.FixedPlace == PlaceKind.Snow)
            {
                // One with a frozen lake early on.
                var course = new CourseGenerator();
                for (int seed = 1; seed < 3000; seed++) { course.Reset(seed, PlaceKind.Snow); course.ExtendTo(220f); if (course.IsIce(150f)) { _game.FixedSeed = seed; break; } }
            }
            if (int.TryParse(Environment.GetEnvironmentVariable("SLIDE_SEED"), out int other)) _game.FixedSeed = other;
            _game.Prepare();
            _game.Bot = new AutoRider { DoTricks = true };
            _game.StartRun();
            _measure = true;
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(i == 0 ? 3.2f : 2.7f);
                yield return Shot($"80-{_game.FixedPlace}-{i}");
            }
            if (Environment.GetEnvironmentVariable("SLIDE_FREE") == "1")
            {
                // How long the graphics card needs for one picture of a phone screen. Reading one pixel waits for it.
                var cam = Camera.main; var mirror = FindFirstObjectByType<MirrorView>();
                var target = new RenderTexture(1080, 2340, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = level < 3 ? 4 : 2 };
                var one = new Texture2D(1, 1, TextureFormat.RGB24, false);
                cam.targetTexture = target;
                var clock = new System.Diagnostics.Stopwatch();
                for (int i = 0; i < 130; i++)
                {
                    if (i == 30) clock.Start();
                    mirror.DrawNow(); cam.Render();
                    RenderTexture.active = target; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null;
                }
                Log($"one picture takes {clock.Elapsed.TotalMilliseconds / 100:0.00} ms at level {level}");
                cam.targetTexture = null;
            }
            _times.Sort();
            Log($"{_sim.S:0} m, end {_sim.End}, frame median {_times[_times.Count / 2]:0.0} ms, 95% {_times[_times.Count * 95 / 100]:0.0} ms, level {_game.QualityLevel}");
            Application.Quit();
        }

        /// <summary>The big power of every rider, used with a real double-tap, and the hint for it.</summary>
        IEnumerator BigOnes()
        {
            UseTouch();
            _game.PlainKit = false;
            var me = SaveData.Now;
            var low = new Vector2(0.4f, 0.3f);
            foreach (CharacterKind who in Enum.GetValues(typeof(CharacterKind)))
            {
                me.Owned |= 1 << (int)who;
                me.Choose(who);
                _game.FixedPlace = (PlaceKind)((int)who % Places.Count);
                _game.Prepare();
                _game.Bot = new AutoRider();
                _game.StartRun();
                yield return new WaitForSeconds(2.4f);
                if (who == CharacterKind.Kai) yield return Shot("55-0-before");
                void Coins(int n) => _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Coin, S = _sim.S + 0.5f, X = _sim.X, H = _sim.H + 0.75f, HalfWidth = 3f, HalfLength = 0.5f, Coins = n });
                Coins(BigPowers.Coins);
                while (!_sim.BigReady && !_sim.Over) yield return null;
                // Without the bot the hint appears and the finger is read.
                _game.Bot = null;
                _sim.Course.Items.RemoveAll(i => i.IsObstacle && i.Kind != ItemKind.Gap && i.S < _sim.S + 26f);
                if (who == CharacterKind.Kai) { yield return new WaitForSecondsRealtime(0.45f); yield return Shot("55-0-hint"); }
                yield return Stroke(low, low, 0.05f);
                yield return Stroke(low, low, 0.05f);
                bool used = _sim.BigOn;
                _game.Coach.Restart();
                _game.Bot = new AutoRider();
                yield return new WaitForSeconds(0.25f);
                yield return Shot($"55-{(int)who + 1}-{who}-a");
                yield return new WaitForSeconds(who == CharacterKind.Luna ? 0.35f : 1.4f);
                yield return Shot($"55-{(int)who + 1}-{who}-b");
                float from = Time.time;
                while (!_sim.Over && Time.time - from < 1.5f) yield return null;
                Log($"{who}: double-tap works {used}, still riding {!_sim.Over}, hits {_sim.SmallHits}, hint learned {_game.Coach.Knows(RideKind.Sled, Hint.Power)}");
            }
            Application.Quit();
        }

        /// <summary>A frozen lake, a tunnel, a power-up on the slope, and the big snowball late in a run.</summary>
        IEnumerator Extras()
        {
            // A course that starts in the snow, has all of it early, and comes back to the snow later.
            var course = new CourseGenerator();
            for (int seed = 1; seed < 5000; seed++)
            {
                course.Reset(seed, PlaceKind.Snow);
                course.ExtendTo(450f);
                if (course.Lakes.Count == 0 || !course.Items.Exists(i => i.Kind == ItemKind.Rail)) continue;
                course.ExtendTo(3700f);
                if (course.Spans.Exists(s => s.NewPlace && s.Place == PlaceKind.Snow && s.Start > 1500f && s.Start < 3500f)) { _game.FixedSeed = seed; break; }
            }
            _game.Prepare();
            _game.Bot = new AutoRider();
            _game.StartRun();
            Log($"seed {_game.FixedSeed} found after {Time.realtimeSinceStartup:0.0} s");
            bool lake = false, tunnel = false, pickup = false, big = false;
            Time.timeScale = 2f;
            while (!_sim.Over && _sim.S < 6000f && !(lake && tunnel && pickup && big))
            {
                if (!lake && _sim.OnIce && _sim.Course.IsIce(_sim.S - 12f)) { lake = true; yield return Shot("51-lake"); }
                foreach (var it in _sim.Course.Items)
                {
                    float d = it.S - _sim.S;
                    if (!pickup && it.Kind == ItemKind.Power && d > 5f && d < 8f) { pickup = true; yield return Shot("51-pickup"); break; }
                    if (!tunnel && it.Kind == ItemKind.Rail && d > 7f && d < 9f) { tunnel = true; yield return Shot("51-tunnel"); break; }
                }
                Time.timeScale = lake && tunnel && pickup && (_sim.S < 1500f || _sim.Span.Place != PlaceKind.Snow) ? 4f : 2f;
                if (!big && _sim.S > 1500f && _sim.Span.Place == PlaceKind.Snow && !_sim.Flying)
                {
                    big = true;
                    PutBump(); yield return new WaitForSeconds(1.6f); PutBump(); yield return new WaitForSeconds(1.4f);
                    yield return Shot("51-big-snowball");
                }
                yield return null;
            }
            Log($"end {_sim.End}, {_sim.S:0} m, lake {lake}, tunnel {tunnel}, pickup {pickup}, big snowball {big}, quality level {_game.QualityLevel}, sounds {_game.SoundsPlayed}");
            Application.Quit();
        }

        /// <summary>A course whose first ride needs every gesture, so no hint goes untested.</summary>
        static int SeedWithEverything(PlaceKind place)
        {
            var course = new CourseGenerator();
            var ride = place == PlaceKind.Snow ? RideKind.Sled : place == PlaceKind.Jungle ? RideKind.Tube : RideKind.Kite;
            for (int seed = 1; seed < 5000; seed++)
            {
                course.Reset(seed, place);
                course.ExtendTo(500f);
                bool up = false, down = false, jump = ride == RideKind.Kite;      // the kite can do a trick after any rise
                foreach (var row in course.Rows)
                {
                    var span = course.SpanAt(row.S);
                    if (span.Ride != ride) { if (up || down) break; continue; }
                    up |= row.Kind == RowKind.Gap || row.Kind == RowKind.Wall;
                    down |= row.Kind == RowKind.LowBar;
                    jump |= row.Kind == RowKind.RampGap;
                }
                if (up && down && jump) return seed;
            }
            return 1;
        }

        /// <summary>A first-time player who only copies the hints, and afterwards remembers what they taught.</summary>
        IEnumerator Hints()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _screen = InputSystem.AddDevice<Touchscreen>();
            var low = new Vector2(0.5f, 0.3f);
            var shots = new HashSet<string>();
            yield return new WaitForSeconds(0.5f);
            {
                var place = _part == "hints-jungle" ? PlaceKind.Jungle : _part == "hints-canyon" ? PlaceKind.Canyon : PlaceKind.Snow;
                _game.FixedPlace = place;
                _game.StartRun();
                var ride = place == PlaceKind.Snow ? RideKind.Sled : place == PlaceKind.Jungle ? RideKind.Tube : RideKind.Kite;
                float wait = 0f;
                while (wait < 60f && (_sim.Ride == ride || !_game.Coach.Knows(ride, Hint.Steer)) && !(_game.Coach.Knows(ride, Hint.Up) && _game.Coach.Knows(ride, Hint.Down) && _game.Coach.Knows(ride, Hint.Tap)))
                {
                    // Obstacles that only need steering are removed; this test is about the gestures.
                    _sim.Course.Items.RemoveAll(i => i.Kind == ItemKind.Block || i.Kind == ItemKind.Bump || i.Kind == ItemKind.Moving);
                    var hint = _game.Coach.Current;
                    if (_sim.Over) break;
                    // Ramps are reached by steering, not by a gesture.
                    foreach (var row in _sim.Course.Rows)
                        if (row.S > _sim.S) { if (row.Kind == RowKind.RampGap) _sim.TargetX = row.SafeX; break; }
                    if (hint == Hint.None) hint = Remembered(ride);
                    if (hint != Hint.None)
                    {
                        string name = $"30-hint-{_sim.Ride}-{hint}";
                        if (_game.Coach.Current != Hint.None && shots.Add(name)) { yield return new WaitForSeconds(0.12f); yield return Shot(name); }
                        if (hint == Hint.Steer) { yield return Stroke(low, low + new Vector2(0.18f, 0f), 0.25f); yield return Stroke(low, low - new Vector2(0.18f, 0f), 0.25f); }
                        else if (hint == Hint.Up)
                        {
                            yield return Stroke(low, low + new Vector2(0f, 0.2f), 0.09f);
                            if (_sim.Gliding) { yield return new WaitForSeconds(0.6f); Log($"kite height after dragging up and letting go: {_sim.H:0.0} (wall top {Tuning.WallTop})"); }
                        }
                        else if (hint == Hint.Down) yield return Stroke(low, low - new Vector2(0f, 0.2f), 0.09f);
                        else yield return Stroke(low, low, 0.03f);
                    }
                    wait += Time.deltaTime;
                    yield return null;
                }
                Log($"{ride}: steer {_game.Coach.Knows(ride, Hint.Steer)}, up {_game.Coach.Knows(ride, Hint.Up)}, down {_game.Coach.Knows(ride, Hint.Down)}, trick {_game.Coach.Knows(ride, Hint.Tap)}, end {_sim.End}, {_sim.S:0} m in {wait:0} s");
                if (!_sim.Over) { _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = _sim.S + 6f, HalfWidth = 9f, HalfLength = 0.5f, Bottom = -99f, Top = 99f }); }
                while (!_game.IsOver) yield return null;
                yield return new WaitForSeconds(0.4f);
            }
            Application.Quit();
        }

        Hint Remembered(RideKind ride)
        {
            if (_sim.Ride != ride || (ride != RideKind.Kite && !_sim.Grounded)) return Hint.None;
            foreach (var row in _sim.Course.Rows)
            {
                float start = row.S - row.HalfLength;
                if (start < _sim.S) continue;
                if ((start - _sim.S) / _sim.Speed > 0.34f) break;
                if ((row.Kind == RowKind.Gap || row.Kind == RowKind.Wall) && _game.Coach.Knows(ride, Hint.Up)) return Hint.Up;
                if (row.Kind == RowKind.LowBar && _game.Coach.Knows(ride, Hint.Down)) return Hint.Down;
                break;
            }
            return Hint.None;
        }

        /// <summary>The danger of one world: seen from close by, and catching the rider.</summary>
        /// <summary>The storm of one world from the warning to the end, and how fast it runs.</summary>
        IEnumerator Storms()
        {
            // To see what slow phones show.
            if (System.Environment.GetEnvironmentVariable("SLIDE_SIMPLE") == "1") { Quality.Locked = true; Shader.EnableKeyword("_SLIDE_SIMPLE"); }
            var place = _game.FixedPlace.Value;
            _game.Bot = new AutoRider();
            _game.StartRun();
            while (_sim.Weather.Phase == WeatherPhase.Calm && !_sim.Over) yield return null;
            Log($"{place}: warning at {_sim.S:0} m");
            yield return new WaitForSeconds(1.2f);
            yield return Shot($"70-{place}-a-warning");
            _measure = true;
            var shot = new HashSet<int>();
            float began = _sim.Time;
            int strikes = 0; var known = new HashSet<Strike>();
            while (!_sim.Over && _sim.Weather.Phase != WeatherPhase.Calm)
            {
                foreach (var k in _sim.Weather.Strikes) if (known.Add(k)) strikes++;
                int at = (int)((_sim.Time - began) / 2.2f);
                if (at >= 1 && at <= 4 && shot.Add(at)) yield return Shot($"70-{place}-b-storm{at}");
                if (at == 3 && shot.Add(99)) { PutBump(); yield return new WaitForSeconds(0.9f); yield return Shot($"70-{place}-c-danger"); }
                yield return null;
            }
            _measure = false;
            _times.Sort();
            Log($"{place}: end {_sim.End}, {_sim.S:0} m, strikes {strikes}, hits {_sim.SmallHits}, frame median {_times[_times.Count / 2]:0.0} ms, 99% {_times[(int)(_times.Count * 0.99f)]:0.0} ms, quality level {_game.QualityLevel}");
            yield return new WaitForSeconds(1.5f);
            yield return Shot($"70-{place}-d-after");
            Application.Quit();
        }

        IEnumerator Dangers()
        {
            var place = _game.FixedPlace.Value;
            bool flies = Places.IsAir(place);
            {
                _game.Bot = new AutoRider();
                _game.StartRun();
                while (_sim.S < 60f || (flies && !_sim.Gliding)) yield return null;
                yield return new WaitForSeconds(1.2f);
                for (int i = 0; !_sim.Over && i < 20; i++)
                {
                    PutBump();
                    yield return new WaitForSeconds(0.8f);
                    if (!_sim.Over && i < 4) yield return Shot($"40-{place}-hit{i}");
                }
                yield return Over("40-" + place + "-caught");
            }
            if (!flies) { Application.Quit(); yield break; }
            // A crash in the air.
            _game.StartRun();
            while (!_sim.Gliding) yield return null;
            yield return new WaitForSeconds(1.5f);
            _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = _sim.S + 8f, X = _sim.X, HalfWidth = 5f, HalfLength = 0.5f, Bottom = -99f, Top = 99f });
            while (!_sim.Over) yield return null;
            yield return Over("40-air-crash");
            Application.Quit();
        }

        /// <summary>Goes where the special things of a world are, instead of the safe way around them.</summary>
        sealed class Explorer : AutoRider
        {
            public override void Drive(RunSimulation sim)
            {
                base.Drive(sim);
                foreach (var it in sim.Course.Items)
                {
                    float d = it.S - it.HalfLength - sim.S;
                    if (it.S + it.HalfLength + 1f < sim.S) continue;
                    if (d > sim.Speed * 0.9f) break;
                    if (it.Kind == ItemKind.Mud || it.Kind == ItemKind.Deck || (it.Kind == ItemKind.Ramp && it.Variant == 1)) { sim.TargetX = it.X; return; }
                    if (it.Kind == ItemKind.Coin && it.Coins > 1 && it.Place == PlaceKind.IceCave) { sim.TargetX = it.X; return; }
                }
            }
        }

        IEnumerator Special()
        {
            var place = _game.FixedPlace.Value;
            // A course where everything special in this world comes early.
            var course = new CourseGenerator();
            ItemKind? wanted = place == PlaceKind.Dunes || place == PlaceKind.Jungle ? ItemKind.Hill : place == PlaceKind.Town ? ItemKind.Deck : place == PlaceKind.Sky ? ItemKind.Bouncer : place == PlaceKind.Snow ? ItemKind.Rail : (ItemKind?)null;
            for (int seed = 1; seed < 3000; seed++)
            {
                course.Reset(seed, place);
                course.ExtendTo(450f);
                bool has = wanted == null, bar = Places.IsAir(place), rock = place != PlaceKind.Volcano, moving = false;
                foreach (var it in course.Items)
                {
                    if (it.Place != place) continue;
                    has |= it.Kind == wanted; bar |= it.Kind == ItemKind.LowBar; rock |= it.Kind == ItemKind.Block && it.Variant == 4; moving |= it.Kind == ItemKind.Moving;
                }
                if (has && bar && rock && moving) { _game.FixedSeed = seed; break; }
            }
            _game.Prepare();
            _game.Bot = new Explorer();
            _game.StartRun();
            var seen = new HashSet<string>();
            float next = 0f;
            while (!_sim.Over && _sim.Span.Place == place)
            {
                string now = null;
                if (_sim.InMud) now = "mud";
                else if (_sim.BankTilt > 0.7f || _sim.BankTilt < -0.7f) now = "wall";
                else if (_sim.Grounded && !_sim.OnRamp && _sim.H > 1.4f && place == PlaceKind.Town) now = "roof";
                else foreach (var it in _sim.Course.Items)
                {
                    float d = it.S - it.HalfLength - _sim.S;
                    if (d > 55f) break;
                    if (it.Kind == ItemKind.Hill && d > 5f && d < 9f) now = "hill";
                    else if (it.Kind == ItemKind.Hill && d < -it.HalfLength * 2f - 3f && d > -20f && !_sim.Grounded) now = "hill-air";
                    else if (it.Kind == ItemKind.Deck && d > 8f && d < 14f) now = "roof-ahead";
                    else if (it.Kind == ItemKind.LowBar && d > 6f && d < 9f) now = "bar";
                    else if (it.Kind == ItemKind.Moving && d > 6f && d < 9f) now = "moving";
                    else if (it.Kind == ItemKind.Bouncer && d < -1f && d > -7f) now = "bounce";
                    else if (it.Kind == ItemKind.Block && it.Variant == 4 && d > 38f && d < 52f) now = "falling";
                    if (now != null && !seen.Contains(now)) break;
                }
                if (now != null && seen.Add(now)) yield return Shot(_part + "-" + now);
                else if (_sim.S > next) { next = _sim.S + 150f; yield return Shot(_part + "-at-" + (int)_sim.S); }
                yield return null;
            }
            Log($"saw {string.Join(", ", seen)}; end {_sim.End}, hits {_sim.SmallHits}, coins {_sim.Coins}, {_sim.S:0} m");
            Application.Quit();
        }

        // ---- Progress ----

        void UseTouch()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _screen = InputSystem.AddDevice<Touchscreen>();
        }

        /// <summary>Every rider in the shop from the front and from behind, and on the slope.</summary>
        IEnumerator Riders()
        {
            UseTouch();
            var me = SaveData.Now;
            _game.PlainKit = false;
            yield return TapOn("Riders");
            foreach (CharacterKind who in Enum.GetValues(typeof(CharacterKind)))
            {
                yield return new WaitForSeconds(0.9f);
                yield return Shot($"60-{(int)who}-{who}-a-front");
                yield return new WaitForSeconds(3.4f);
                yield return Shot($"60-{(int)who}-{who}-b-back");
                yield return TapOn("right");
            }
            yield return TapOn("back");
            foreach (CharacterKind who in Enum.GetValues(typeof(CharacterKind)))
            {
                me.Owned |= 1 << (int)who;
                me.Choose(who);
                _game.FixedPlace = (PlaceKind)((int)who % Places.Count);
                _game.Bot = new AutoRider();
                if (who == CharacterKind.Kai) _game.Prepare();
                _game.StartRun();
                yield return new WaitForSeconds(2.6f);
                yield return Shot($"60-{(int)who}-{who}-c-ride");
            }
            Log($"riders done, runs counted {me.Runs}, end {_sim.End}");
            Application.Quit();
        }

        /// <summary>Every skin of every ride in the shop.</summary>
        IEnumerator SkinTour()
        {
            UseTouch();
            SaveData.Now.Coins = 123456;
            yield return TapOn("Riders");
            yield return TapOn("Rides");
            foreach (RideKind ride in Enum.GetValues(typeof(RideKind)))
            {
                yield return TapOn(ride.ToString());
                for (int i = 0; i < Skins.CountOf(ride); i++)
                {
                    yield return new WaitForSeconds(1.1f);
                    yield return Shot($"61-{ride}-{i}");
                    yield return TapOn("right");
                }
            }
            Log("skins done");
            Application.Quit();
        }

        /// <summary>The special rides on the slope, seen from behind.</summary>
        IEnumerator SpecialRides()
        {
            _game.PlainKit = false;
            var me = SaveData.Now;
            foreach (RideKind ride in Enum.GetValues(typeof(RideKind)))
                for (int i = Skins.Colours; i < Skins.CountOf(ride); i++)
                {
                    me.SkinsOwned[(int)ride] |= 1 << i;
                    me.ChooseSkin(ride, i);
                    _game.FixedPlace = (PlaceKind)((int)ride * 3 + (i - Skins.Colours) % 3);
                    _game.Prepare();
                    _game.Bot = new AutoRider();
                    _game.StartRun();
                    float from = Time.time;
                    while (Time.time - from < 2.2f || (ride == RideKind.Kite && !_sim.Gliding && Time.time - from < 14f)) yield return null;
                    yield return new WaitForSeconds(1f);
                    yield return Shot($"63-{ride}-{i}");
                }
            Log("special rides done");
            Application.Quit();
        }

        /// <summary>Uses every page with a finger, like a player would.</summary>
        IEnumerator Menus()
        {
            UseTouch();
            var me = SaveData.Now;
            var beside = new Vector2(0.5f, 0.75f);
            me.Coins = Characters.Of(CharacterKind.Luna).Price + 1800; me.Tricks = 200;
            yield return new WaitForSeconds(0.6f);
            yield return TapOn("Riders");
            yield return Shot("62-shop-riders");
            Log("shop opens: " + (_game.StateName == "Title"));
            yield return Stroke(beside, beside, 0.05f);
            Log("a tap beside the buttons does not start a run: " + (_game.StateName == "Title" && _sim.S == 0f));
            yield return TapOn("right");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("62-shop-luna");
            yield return TapOn("Choose");
            Log($"buying Luna: {me.Who == CharacterKind.Luna && me.Coins == 1800} ({me.Coins} coins left)");
            yield return TapOn("right");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("62-shop-max");
            Log($"Max is locked until his goal is reached: {!me.Buy(CharacterKind.Max) && me.Coins == 1800}");
            yield return TapOn("Powers");
            yield return TapOn("Up Magnet");
            yield return TapOn("Up Rocket");
            yield return Shot("62-shop-powers");
            Log($"one upgrade bought, one too expensive: {me.Levels[0] == 1 && me.Levels[2] == 0 && me.Coins == 300}");
            yield return TapOn("back");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("62-title");
            yield return TapOn("Daily");
            yield return Shot("62-daily-before");
            yield return TapOn("Take gift");
            yield return Shot("62-daily-after");
            Log($"gift: {me.Coins == 400}, a second one is refused: {me.TakeGift(Profile.DayOf(DateTime.Now)) == 0}");
            _game.PlainKit = false;
            _game.Bot = new AutoRider { DoTricks = true };
            yield return TapOn("Ride it");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("62-daily-ride");
            Log($"daily challenge starts: {_game.StateName == "Riding" && _sim.Kit == Kit.Plain}");
            var place = _sim.Span.Place;
            Time.timeScale = 3f;
            while (!_sim.Over && _sim.S < 830f) yield return null;
            Time.timeScale = 1f;
            _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = _sim.S + 4f, HalfWidth = 9f, HalfLength = 0.5f, Bottom = -99f, Top = 99f });
            while (!_game.IsOver) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("62-over-news-a");
            yield return new WaitForSeconds(1.8f);
            yield return Shot("62-over-news-b");
            Log($"daily goal paid {me.DailyPaid}, best {me.DailyScore == _sim.Score}, coins right {me.Coins == 400 + 250 + _sim.Coins}, set {me.Set}, stamps {me.StampCount}");
            yield return TapOn("home");
            yield return new WaitForSeconds(0.3f);
            yield return TapOn("Missions");
            yield return Shot("62-missions");
            yield return TapOn("back");
            yield return TapOn("Daily");
            yield return Shot("62-daily-done");
            yield return TapOn("back");
            // The same challenge again has the same slope; a normal run has the chosen rider.
            var first = _sim.Kit;
            yield return Stroke(new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), 0.05f);
            yield return new WaitForSeconds(0.3f);
            Log($"a normal run follows with Luna and x{_sim.Kit.ScoreScale:0.0}: {_game.StateName == "Riding" && _sim.Kit.TrickScale > 1f && _sim.Kit.ScoreScale == me.ScoreScale}, best flag of all runs");
            float before = me.Coins;
            while (_sim.Coins < 5 && !_sim.Over) yield return null;
            int run = _sim.Coins;
            _game.Pause();
            run = _sim.Coins;
            yield return TapOn("Home");
            Log($"leaving in the middle keeps the coins: {run > 0 && me.Coins == before + run} (+{run})");
            Application.Quit();
        }

        // ---- Ads, shop and age ----

        int Year => DateTime.Now.Year;

        IEnumerator TypeYear(int year)
        {
            foreach (char c in year.ToString()) yield return TapOn("Key " + c);
        }

        IEnumerator Crash()
        {
            // A shield survives the first one.
            while (!_sim.Over)
            {
                _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = _sim.S + 4f, HalfWidth = 9f, HalfLength = 0.5f, Bottom = -99f, Top = 99f });
                for (float t = 0f; t < 1f && !_sim.Over; t += Time.deltaTime) yield return null;
            }
            yield return new WaitForSeconds(1.3f);
        }

        /// <summary>Rides far enough for a second chance, and until some coins are collected.</summary>
        IEnumerator RideFor(int coins)
        {
            Time.timeScale = 3f;
            while (!_sim.Over && (_sim.S < 130f || _sim.Coins < coins)) yield return null;
            Time.timeScale = 1f;
        }

        IEnumerator WholeAd() { yield return new WaitForSecondsRealtime(3.4f); yield return TapOn("Close"); yield return new WaitForSecondsRealtime(0.3f); }

        IEnumerator MoneyAds()
        {
            UseTouch();
            var me = SaveData.Now;
            var free = new Vector2(0.5f, 0.03f);
            _game.PlainKit = false;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("64-age");
            yield return Stroke(free, free, 0.05f);
            Log("no ride and no ads before the age is known: " + (_game.StateName == "Title" && !_game.Ads.RewardReady));
            yield return TypeYear(Year + 1);
            yield return TapOn("Key Next");
            Log("a year in the future is refused: " + (me.BirthYear == 0));
            for (int i = 0; i < 4; i++) yield return TapOn("Key left");
            yield return TypeYear(Year - 30);
            yield return Shot("64-age-typed");
            yield return TapOn("Key Next");
            Log("adult is saved: " + (me.BirthYear == Year - 30));
            yield return new WaitForSeconds(0.8f);
            yield return Shot("64-title");

            yield return TapOn("Free power-up");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("64-test-ad");
            yield return TapOn("Close");
            Log("closing early gives nothing: " + (me.NextPower < 0));
            yield return new WaitForSeconds(1.2f);
            yield return TapOn("Free power-up");
            yield return WholeAd();
            yield return Shot("64-won-power");
            int won = me.NextPower;
            yield return TapOn("OK");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("64-title-power-waits");
            _game.Bot = new AutoRider();
            yield return Stroke(new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), 0.05f);
            yield return new WaitForSeconds(0.3f);
            Log($"free power-up {(PowerKind)won} starts with the ride: {won >= 0 && _sim.Has((PowerKind)won) && me.NextPower < 0}");

            yield return RideFor(0);
            yield return Crash();
            yield return Shot("64-revive-offer");
            float at = _sim.S; int score = _sim.Score, runs = me.Runs;
            yield return TapOn("Watch ad");
            yield return WholeAd();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("64-revive-count");
            Log($"3-2-1 after the ad: {_game.StateName == "Counting" && !_sim.Over && _sim.S == at}");
            yield return new WaitForSeconds(1.6f);
            yield return Shot("64-revived");
            Log($"rides on with the score, still one run: {_sim.S > at && _sim.Score >= score && me.Runs == runs}");
            yield return RideFor(20);
            Log("still riding: " + !_sim.Over);
            yield return Crash();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("64-over-double");
            Log($"no second offer, run counted once: {_game.IsOver && me.Runs == runs + 1}");
            int coins = me.Coins, got = _sim.Coins;
            yield return TapOn("Double coins");
            yield return WholeAd();
            Log($"coins doubled: {got > 0 && me.Coins == coins + got} (+{got})");
            yield return TapOn("OK");
            yield return new WaitForSeconds(1.2f);
            yield return Shot("64-over-after");

            // A forced ad: not yet, because the time is too short; then once, and not again.
            me.Runs = me.RunsSinceAd = 50;
            for (int i = 0; i < 3; i++)
            {
                if (i == 1) _game.ClockShift = 1000f;
                _game.StartRun();
                yield return new WaitForSeconds(0.5f);
                var ads = (PretendAds)_game.Ads; int before = ads.Shown;
                yield return Crash();
                if (i == 1)
                {
                    yield return Shot("64-short-ad");
                    yield return new WaitForSeconds(0.9f);
                    yield return Shot("64-full-ad");
                    yield return TapOn("Close");
                }
                yield return new WaitForSeconds(0.4f);
                Log($"forced ad in run {i}: {ads.Shown > before}, as planned {ads.Shown > before == (i == 1)}, score shown {_game.IsOver}");
            }
            ((PretendAds)_game.Ads).Offline = true;
            yield return TapOn("home");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("64-offline-title");
            Log($"offline: no ad button {GameObject.Find("Free power-up") == null}; ads chosen {me.Usage.RewardAds}, forced {me.Usage.FullAds}");
            Application.Quit();
        }

        IEnumerator RealShop()
        {
            UseTouch();
            var me = SaveData.Now;
            me.BirthYear = Year - 30;
            yield return new WaitForSeconds(1.2f);
            yield return TapOn("Riders");
            yield return Shot("65-riders");
            yield return TapOn("Coins tab");
            yield return Shot("65-coins");
            Log($"shop open {_game.Shop.Ready}, price {_game.Shop.PriceOf("coins_10000")}");
            yield return TapOn("Get coins_10000");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("65-test-buy");
            yield return TapOn("Cancel");
            Log("cancel buys nothing: " + (me.Coins == 0));
            foreach (var p in Products.All)
            {
                int before = me.Coins;
                yield return TapOn("Get " + p.Id);
                yield return TapOn("Test buy");
                yield return new WaitForSeconds(0.5f);
                if (p == Products.All[0]) yield return Shot("65-thanks");
                yield return TapOn("OK");
                Log($"{p.Id}: {me.Coins == before + p.Coins && me.HasProduct(p) == p.Once}");
            }
            Log($"no ads {me.NoAds}, rider {me.Who}, purchases {me.Usage.Purchases}");
            yield return Shot("65-coins-after");
            int coins = me.Coins;
            yield return TapOn("Get remove_ads");
            yield return TapOn("Restore purchases");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("65-restored");
            Log("restoring gives nothing twice: " + (me.Coins == coins));
            yield return TapOn("OK");
            yield return TapOn("back");
            yield return TapOn("Daily");
            yield return TapOn("Take gift");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("65-extra-gift");
            coins = me.Coins;
            yield return TapOn("Extra gift");
            yield return WholeAd();
            yield return TapOn("OK");
            Log($"extra gift: {me.Coins == coins + Profile.ExtraGift}, only one {!me.ExtraReady(Profile.DayOf(DateTime.Now))}");
            yield return Shot("65-daily-after");
            yield return TapOn("back");
            me.Runs = me.RunsSinceAd = 50;
            _game.ClockShift = 1000f;
            _game.StartRun();
            yield return new WaitForSeconds(0.5f);
            int shown = ((PretendAds)_game.Ads).Shown;
            yield return Crash();
            yield return new WaitForSeconds(0.5f);
            Log($"no forced ad after Remove ads: {((PretendAds)_game.Ads).Shown == shown && _game.IsOver}");
            yield return TapOn("home");
            yield return TapOn("gear");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("65-settings");
            yield return TapOn("Privacy");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("65-privacy");
            yield return TapOn("OK");
            for (int i = 0; i < 5; i++) yield return TapOn("Version");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("65-numbers");
            yield return TapOn("Ask age again");
            yield return new WaitForSeconds(0.3f);
            Log("the test page asks the age again: " + (GameObject.Find("Key Next") != null));
            Application.Quit();
        }

        IEnumerator Child()
        {
            UseTouch();
            var me = SaveData.Now;
            yield return new WaitForSeconds(0.6f);
            yield return TypeYear(Year - 8);
            yield return TapOn("Key Next");
            yield return new WaitForSeconds(1f);
            yield return TapOn("Riders");
            yield return Shot("66-shop");
            Log($"no coin page {!GameObject.Find("Tabs").transform.Find("Coins tab").gameObject.activeSelf}, real shop closed {!_game.Shop.Ready}");
            yield return TapOn("back");
            me.Runs = me.RunsSinceAd = 50;
            _game.ClockShift = 1000f;
            _game.Bot = new AutoRider();
            _game.StartRun();
            yield return new WaitForSeconds(0.5f);
            var ads = (PretendAds)_game.Ads;
            yield return Crash();
            yield return new WaitForSeconds(0.5f);
            Log($"no forced ad: {ads.Shown == 0 && _game.IsOver}");
            _game.StartRun();
            yield return RideFor(0);
            yield return Crash();
            Log("a second chance may be chosen: " + (GameObject.Find("Watch ad") != null));
            int runs = me.Runs;
            yield return new WaitForSeconds(7.5f);
            Log($"the offer goes away by itself: {_game.IsOver && me.Runs == runs + 1}");
            yield return TapOn("home");
            yield return TapOn("Daily");
            yield return TapOn("Ride it");
            yield return new WaitForSeconds(0.3f);
            yield return RideFor(0);
            yield return Crash();
            yield return new WaitForSeconds(0.5f);
            Log($"no second chance in the daily challenge: {_game.IsOver && GameObject.Find("Watch ad") == null}");
            Application.Quit();
        }

        /// <summary>
        /// Three separate starts of the game with the same save file. 1: ends in the middle of a run, as when a phone
        /// closes the game. 2: finishes a run and is then killed without warning. 3: checks that all is there.
        /// </summary>
        IEnumerator Saving()
        {
            var me = SaveData.Now;
            _game.PlainKit = false;
            Log("LOADED " + JsonUtility.ToJson(me));
            if (_part == "save3") { yield return new WaitForSeconds(0.3f); yield return Shot("63-after-restarts"); Application.Quit(); yield break; }
            UseTouch();
            if (_part == "save1")
            {
                me.Coins += 235000;
                me.Tricks = 200;
                yield return TapOn("Riders");
                yield return TapOn("right");
                yield return TapOn("Choose");
                yield return TapOn("Rides");
                yield return TapOn("Tube");
                yield return TapOn("left");
                yield return TapOn("Choose");
                Log($"bought Luna {me.Owns(CharacterKind.Luna)} and the last tube {me.Skin[1] == Skins.CountOf(RideKind.Tube) - 1}");
                yield return TapOn("Powers");
                yield return TapOn("Up Ghost");
                yield return TapOn("back");
                yield return TapOn("Daily");
                yield return TapOn("Take gift");
                yield return TapOn("back");
            }
            _game.Bot = new AutoRider();
            _game.StartRun();
            while (_sim.S < 160f) yield return null;
            if (_part == "save1")
            {
                var copy = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(me));
                copy.AddRun(_sim);
                copy.Usage.CountRun(Profile.DayOf(DateTime.Now));
                _game.Pause();
                Log("EXPECT " + JsonUtility.ToJson(copy));
                Application.Quit();
                yield break;
            }
            _game.Bot = new Ram();
            while (!_sim.Over) yield return null;
            yield return null;
            Log("EXPECT " + JsonUtility.ToJson(me));
            yield return new WaitForSeconds(0.2f);
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        void PutBump() => _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Bump, Place = _sim.Span.Place, S = _sim.S + 3f, X = _sim.X, HalfWidth = 2f, HalfLength = 0.5f, Bottom = -9f, Top = 9f });

        IEnumerator Fail()
        {
            // Hit bumps until the snowball arrives.
            _game.StartRun();
            while (_sim.S < 90f) yield return null;
            for (int i = 0; !_sim.Over && i < 10; i++)
            {
                PutBump();
                yield return new WaitForSeconds(0.35f);
                yield return Shot("04-hit" + i);
                yield return new WaitForSeconds(1f);
                if (!_sim.Over) yield return Shot("04-hit" + i + "b");
            }
            yield return Over("05-caught");

            // Restart, then crash into a real obstacle by riding straight at it.
            _game.StartRun();
            Log($"restart took {_game.LastRestartSeconds * 1000f:0} ms");
            _game.Bot = new Ram();
            while (!_sim.Over) yield return null;
            yield return Over("06-crash");

            // Restart, then never jump, to fall into a gap.
            _game.StartRun();
            _game.Bot = new AutoRider { NeverJump = true };
            Time.timeScale = 2f;
            while (!_sim.Over) yield return null;
            Time.timeScale = 1f;
            yield return Over("07-fell");
            Application.Quit();
        }

        IEnumerator Over(string label)
        {
            Log("ending " + _sim.End);
            yield return new WaitForSeconds(0.25f);
            yield return Shot(label);
            while (!_game.IsOver) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot(label + "-screen");
        }

        sealed class Ram : AutoRider
        {
            public override void Drive(RunSimulation sim)
            {
                foreach (var it in sim.Course.Items)
                    if (it.Kind == ItemKind.Block && it.S > sim.S - 1f) { sim.TargetX = it.X; return; }
            }
        }
    }
}
#endif
