using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Chicago.Lab
{
    /// <summary>
    /// The player's own screenshots and measurements:
    ///   ChicagoVisualLab.exe -shots &lt;folder&gt;    every scene in the combinations worth comparing, same place, same moment
    ///   ChicagoVisualLab.exe -clips &lt;folder&gt;    frames of cars turning, of rain, and of Danny going indoors on a split screen
    ///   ChicagoVisualLab.exe -bench &lt;file&gt;      frame times
    ///   ChicagoVisualLab.exe -tour &lt;folder&gt;     presses the lab's own keys, walks Danny through the doors, photographs the window
    /// </summary>
    public class LabCapture : MonoBehaviour
    {
        LabDirector lab;
        Texture2D page;
        string folder;

        static string Argument(string name)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        void Start()
        {
            lab = GetComponent<LabDirector>();
            string shots = Argument("-shots"), clips = Argument("-clips"), bench = Argument("-bench"), tour = Argument("-tour");
            folder = shots ?? clips ?? tour;
            if (folder != null) Directory.CreateDirectory(folder);
            if (shots != null) StartCoroutine(Guard(Shots()));
            else if (clips != null) StartCoroutine(Guard(Clips()));
            else if (bench != null) StartCoroutine(Guard(Bench(bench)));
            else if (tour != null) StartCoroutine(Guard(Tour(), false));
        }

        IEnumerator Guard(IEnumerator work, bool manual = true)
        {
            lab.Manual = manual;
            while (true)
            {
                try { if (!work.MoveNext()) break; }
                catch (Exception e) { Debug.LogException(e); Application.Quit(1); yield break; }
                yield return work.Current;
            }
            Debug.Log("[Lab] capture finished");
            Application.Quit(0);
        }

        // ------------------------------------------------------------------ pictures

        void Save(string name, int w = 1920, int h = 1080)
        {
            var target = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            for (int i = 0; i < lab.Shown; i++) lab.Views[i].targetTexture = target;
            lab.Step(0);
            for (int i = 0; i < lab.Shown; i++) lab.Views[i].Render();
            var flat = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(target, flat);
            RenderTexture.active = flat;
            if (page == null || page.width != w || page.height != h) page = new Texture2D(w, h, TextureFormat.RGB24, false);
            page.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            for (int i = 0; i < lab.Shown; i++) lab.Views[i].targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(flat);
            File.WriteAllBytes(Path.Combine(folder, name.ToLowerInvariant() + ".png"), page.EncodeToPNG());
        }

        void Go(Exhibit e, string place, Vector2? danny = null)
        {
            if (lab.exhibit != e || lab.Clock != 14.2f) { lab.Show(e); lab.Clock = 14.2f; }
            var (_, at, zoom) = lab.Stage.Shots.First(s => s.name == place);
            lab.Eye = at;
            lab.Zoom = zoom;
            if (lab.Danny != null) { lab.Danny.Pos = danny ?? lab.Stage.Start; lab.Danny.Facing = lab.Stage.StartFacing; }
        }

        void Set(int side, Look look, CarStyle cars, bool cut) { lab.SetLook(side, look); lab.SetCars(side, cars); lab.SetCut(side, cut); }

        void Sky(string sky)
        {
            lab.Hour = sky.StartsWith("night") ? Hour.Night : sky == "dusk" ? Hour.Dusk : Hour.Day;
            lab.Rain = sky.EndsWith("rain");
            lab.Fog = sky != "day";
        }

        static readonly (Look, CarStyle)[] Pairs =
        {
            (Look.Current, CarStyle.Painted), (Look.Current, CarStyle.Refined), (Look.PixelPeople, CarStyle.Painted), (Look.PixelPeople, CarStyle.Refined),
            (Look.PixelPeople, CarStyle.Pixel), (Look.Hybrid, CarStyle.Pixel), (Look.Hybrid, CarStyle.Hybrid)
        };

        IEnumerator Take(Exhibit e, string place, string[] skies, bool[] cuts, IEnumerable<(Look, CarStyle)> pairs, Vector2? danny = null)
        {
            Go(e, place, danny);
            foreach (string sky in skies)
            foreach (bool cut in cuts)
            foreach (var (look, cars) in pairs)
            {
                Sky(sky);
                Set(0, look, cars, cut);
                Save($"{e}_{place}_{sky}{(cut ? "_cut" : "")}_{look}_{cars}");
                yield return null;
            }
        }

        static IEnumerable<(Look, CarStyle)> All() =>
            from Look l in Enum.GetValues(typeof(Look)) from CarStyle c in Enum.GetValues(typeof(CarStyle)) select (l, c);

        /// <summary>The same view with only the cars, without their shadows, and without them: how far does each treatment stand out?</summary>
        IEnumerator Measure(Exhibit e, string place, string[] skies, bool cut = false, Vector2? danny = null)
        {
            Go(e, place, danny);
            foreach (string sky in skies)
            {
                Sky(sky);
                lab.Stage.HidePeople = true;
                LabCar.Shadows = false;
                foreach (CarStyle c in Enum.GetValues(typeof(CarStyle)))
                {
                    Set(0, Look.Current, c, cut);
                    Save($"m_{e}_{place}_{sky}_cars_{c}");
                    yield return null;
                }
                lab.Stage.HideCars = true;
                Save($"m_{e}_{place}_{sky}_cars_none");
                yield return null;
                lab.Stage.HideCars = lab.Stage.HidePeople = false;
                LabCar.Shadows = true;
            }
        }

        /// <summary>The same for people, in front of cars and furniture as they come.</summary>
        IEnumerator MeasurePeople(Exhibit e, string place, string[] skies, bool cut, Vector2? danny = null)
        {
            Go(e, place, danny);
            foreach (string sky in skies)
            {
                Sky(sky);
                LabFigure.Shadows = false;
                foreach (var (look, cars) in new[] { (Look.Current, CarStyle.Painted), (Look.Overhead, CarStyle.Painted), (Look.PixelPeople, CarStyle.Painted), (Look.Hybrid, CarStyle.Painted) })
                {
                    Set(0, look, cars, cut);
                    Save($"m_{e}_{place}_{sky}_people_{look}");
                    if (look is Look.Current or Look.Hybrid)
                    {
                        lab.Stage.HidePeople = true;
                        Save($"m_{e}_{place}_{sky}_nobody_{look}");
                        lab.Stage.HidePeople = false;
                    }
                    yield return null;
                }
                LabFigure.Shadows = true;
            }
        }

        IEnumerator Shots()
        {
            bool[] no = { false }, yes = { true }, either = { false, true };
            string[] night = { "night" }, dayNight = { "day", "night" }, sky3 = { "day", "night", "night_rain" };
            Vector2 doorstep = new(120, 246), lane = new(440, 190);
            var work = new List<IEnumerator>
            {
                Take(Exhibit.LineUp, "cars", sky3, no, Pairs.Take(1)), Take(Exhibit.LineUp, "carsclose", dayNight, no, Pairs.Take(1)),
                Take(Exhibit.Street, "wide", new[] { "day", "dusk", "night", "night_rain" }, no, All()),
                Take(Exhibit.Street, "close", new[] { "day", "night", "night_rain" }, no, Pairs),
                Take(Exhibit.Street, "driving", night, no, Pairs),
                Take(Exhibit.Street, "north", dayNight, either, Pairs), Take(Exhibit.Street, "south", dayNight, either, Pairs),
                Take(Exhibit.Speakeasy, "wide", night, no, Pairs), Take(Exhibit.Speakeasy, "front", sky3, either, Pairs, doorstep),
                Take(Exhibit.Speakeasy, "garage", dayNight, yes, Pairs, lane), Take(Exhibit.Speakeasy, "garageclose", night, yes, Pairs, lane),
                Take(Exhibit.Cemetery, "gate", sky3, no, Pairs), Take(Exhibit.Cemetery, "chapel", dayNight, either, Pairs), Take(Exhibit.Cemetery, "nave", dayNight, yes, Pairs),
                Measure(Exhibit.Street, "wide", new[] { "day", "dusk", "night", "night_rain" }), Measure(Exhibit.Cemetery, "gate", sky3),
                Measure(Exhibit.Speakeasy, "front", sky3, false, doorstep), Measure(Exhibit.Speakeasy, "garage", night, true, lane),
                MeasurePeople(Exhibit.Street, "wide", sky3, false), MeasurePeople(Exhibit.Street, "north", dayNight, true), MeasurePeople(Exhibit.Cemetery, "nave", night, true)
            };
            foreach (var w in work) while (w.MoveNext()) yield return w.Current;

            // the split screen
            lab.Split = true;
            foreach (var (e, place, sky, cut, danny) in new[] { (Exhibit.Street, "north", "night", true, (Vector2?)null), (Exhibit.Street, "wide", "night_rain", false, null), (Exhibit.Speakeasy, "garage", "night", true, lane), (Exhibit.Cemetery, "nave", "day", true, null) })
            {
                Go(e, place, danny);
                Sky(sky);
                Set(0, Look.Current, CarStyle.Painted, cut); Set(1, Look.Hybrid, CarStyle.Pixel, cut);
                Save($"split_{e}_{place}_{sky}");
                yield return null;
                Set(0, Look.PixelPeople, CarStyle.Refined, false); Set(1, Look.PixelPeople, CarStyle.Refined, true);
                Save($"split_{e}_{place}_{sky}_roofs");
                yield return null;
            }
            lab.Split = false;
        }

        IEnumerator Clips()
        {
            // a full turn in 15 seconds: four treatments of the same car
            lab.Show(Exhibit.LineUp);
            Sky("day");
            lab.Eye = new Vector2(0, LabScenes.CarRows + 286);
            lab.Zoom = 1.9f;
            for (int i = 0; i < 150; i++)
            {
                lab.Clock = i * .1f;
                Save($"spin_{i:000}", 1280, 400);
                yield return null;
            }
            // the corner in the rain, painted and pixel cars
            foreach (var (look, cars) in new[] { (Look.Current, CarStyle.Painted), (Look.PixelPeople, CarStyle.Pixel) })
            {
                lab.Show(Exhibit.Street);
                Sky("night_rain");
                Set(0, look, cars, false);
                lab.Eye = new Vector2(330, 60);
                lab.Zoom = LabMap.FootZoom;
                for (int i = 0; i < 100; i++)
                {
                    lab.Clock = 12.2f + i * .04f;
                    Save($"corner_{cars}_{i:000}", 1280, 720);
                    yield return null;
                }
            }
            // Danny goes into the club, on a split screen; the house opens for him
            lab.Show(Exhibit.Street);
            Sky("night");
            lab.Split = true;
            Set(0, Look.Current, CarStyle.Painted, false);
            Set(1, Look.Hybrid, CarStyle.Pixel, false);
            lab.Zoom = LabMap.FootZoom;
            lab.Danny.Pos = new Vector2(-70, -112);
            Vector2[] way = { new(8, -116), new(6, -180), new(-22, -232), new(4, -186), new(8, -114), new(-30, -112) };
            int leg = 0;
            for (int i = 0; i < 120; i++)
            {
                lab.Clock = 10 + i * .04f;
                if (leg < way.Length && (way[leg] - lab.Danny.Pos).magnitude < 4) leg++;
                lab.Walk(leg < way.Length ? way[leg] - lab.Danny.Pos : Vector2.zero, false, .04f);
                lab.Eye = lab.Danny.Pos;
                Save($"indoors_{i:000}", 1280, 720);
                yield return null;
            }
            lab.Split = false;
        }

        // ------------------------------------------------------------------ the lab as somebody uses it

        Keyboard keys;
        readonly StringBuilder log = new();
        int failed;

        void Check(string what, bool ok)
        {
            if (!ok) failed++;
            log.AppendLine($"{(ok ? "ok    " : "FAILED")}  {what}");
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null; yield return null;
        }

        /// <summary>Holds the walking keys down until Danny is there, or stuck.</summary>
        IEnumerator Walk(string what, params Vector2[] way)
        {
            bool there = true;
            foreach (var to in way)
            {
                float until = Time.time + 12;
                while ((to - lab.Danny.Pos).magnitude > 5 && Time.time < until)
                {
                    Vector2 d = to - lab.Danny.Pos;
                    var hold = new List<Key>();
                    if (d.x > 2) hold.Add(Key.D); else if (d.x < -2) hold.Add(Key.A);
                    if (d.y > 2) hold.Add(Key.S); else if (d.y < -2) hold.Add(Key.W);
                    InputSystem.QueueStateEvent(keys, new KeyboardState(hold.ToArray()));
                    yield return null;
                }
                there &= (to - lab.Danny.Pos).magnitude <= 5;
                if (!there) break;
            }
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null; yield return null;
            Check($"{what} (stands at {lab.Danny.Pos.x:0}, {lab.Danny.Pos.y:0})", there);
        }

        IEnumerator Photo(string name)
        {
            yield return new WaitForSeconds(.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return new WaitForSeconds(.35f);
        }

        /// <summary>Runs steps that wait for other steps.</summary>
        static IEnumerator Flat(IEnumerator e)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(e);
            while (stack.Count > 0)
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                if (stack.Peek().Current is IEnumerator inner) stack.Push(inner); else yield return stack.Peek().Current;
            }
        }

        IEnumerator Tour() => Flat(Steps());

        IEnumerator Steps()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keys = InputSystem.AddDevice<Keyboard>("Tour");
            keys.MakeCurrent();
            Side left = lab.SideOf(0), right = lab.SideOf(1);
            lab.Show(Exhibit.Street);
            yield return Photo("tour_01_start");
            yield return Press(Key.H);
            yield return Photo("tour_01_keys");
            yield return Press(Key.H); yield return Press(Key.H);
            bool apart = true;
            foreach (int c in new[] { 2, 0, 3, 1 })
            {
                yield return Press(Key.Digit5 + c);
                var kept = left.Look;
                apart &= left.Cars == (CarStyle)c;
                for (int l = 3; l >= 0; l--) { yield return Press(Key.Digit1 + l); apart &= left.Look == (Look)l && left.Cars == (CarStyle)c; }
                apart &= left.Look == Look.Current || kept == left.Look;
            }
            Check("keys 1-4 and 5-8: all sixteen combinations, neither resets the other", apart);
            yield return Press(Key.Digit3); yield return Press(Key.Digit7);
            yield return Press(Key.V);
            Check("V opens the houses", left.Cut && lab.Stage.Buildings.Where(b => b.Open != null).All(b => b.IsOpen[0]));
            yield return Photo("tour_02_cutaway");
            yield return Press(Key.V);
            Check("V closes them again", !left.Cut && lab.Stage.Buildings.All(b => !b.IsOpen[0]));
            yield return Walk("through the club's door, roofs on", new Vector2(8, -116), new Vector2(8, -200));
            Check("the house Danny is in opens by itself, the others stay closed", lab.Stage.Buildings.Count(b => b.IsOpen[0]) == 1);
            yield return Photo("tour_03_indoors");
            yield return Walk("out again", new Vector2(8, -116));
            yield return Walk("into the grocer's and through to the store room", new Vector2(207, -116), new Vector2(207, -178), new Vector2(150, -186), new Vector2(140, -262), new Vector2(140, -330));
            yield return Walk("out again", new Vector2(140, -262), new Vector2(150, -186), new Vector2(207, -178), new Vector2(207, -112));
            yield return Press(Key.X);
            Check("X splits the screen", lab.Split && lab.Views[1].enabled && lab.Views[1].rect.x == .5f);
            yield return Press(Key.E); yield return Press(Key.Digit4); yield return Press(Key.Digit8); yield return Press(Key.V);
            Check("E, then 4, 8 and V change the right side only", right.Look == Look.Hybrid && right.Cars == CarStyle.Hybrid && right.Cut && left.Look == Look.PixelPeople && left.Cars == CarStyle.Pixel && !left.Cut);
            yield return Photo("tour_04_split_roofs_one_side");
            yield return Press(Key.Q); yield return Press(Key.Digit1); yield return Press(Key.Digit5);
            Check("Q, then 1 and 5 change the left side only", left.Look == Look.Current && left.Cars == CarStyle.Painted && right.Look == Look.Hybrid && right.Cars == CarStyle.Hybrid);
            yield return Press(Key.R);
            Check("R brings rain", lab.Rain);
            yield return Press(Key.H);
            yield return Photo("tour_05_split_rain");
            yield return Press(Key.H); yield return Press(Key.H); yield return Press(Key.R);
            yield return Press(Key.L);
            Check("L: night to day", lab.Hour == Hour.Day);
            yield return Press(Key.Tab);
            Check("Tab: the speakeasy, styles, split screen and hour kept", lab.exhibit == Exhibit.Speakeasy && lab.Split && lab.Hour == Hour.Day && right.Cars == CarStyle.Hybrid);
            yield return Press(Key.L); yield return Press(Key.L);
            yield return Walk("from the lounge through the side door into the garage", new Vector2(60, -90), new Vector2(150, -20), new Vector2(150, 14), new Vector2(300, 20), new Vector2(370, 22), new Vector2(462, 30), new Vector2(466, 176));
            yield return Photo("tour_06_garage_split");
            yield return Walk("out of the garage gate to the street", new Vector2(434, 188), new Vector2(434, 244));
            yield return Walk("and back in at the club's front door", new Vector2(64, 244), new Vector2(46, 236), new Vector2(46, 178));
            yield return Press(Key.X);
            Check("X ends the split screen", !lab.Split && !lab.Views[1].enabled);
            yield return Press(Key.Tab);
            Check("Tab: the cemetery", lab.exhibit == Exhibit.Cemetery);
            yield return Walk("round the angel and up the aisle to the altar", new Vector2(0, 190), new Vector2(50, 112), new Vector2(0, 50), new Vector2(0, -60), new Vector2(0, -100), new Vector2(0, -190));
            yield return Photo("tour_07_chapel");
            yield return Press(Key.Tab);
            Check("Tab: the line-up", lab.exhibit == Exhibit.LineUp);
            yield return Photo("tour_08_lineup");
            lab.Eye = new Vector2(8, LabScenes.CarRows + 140);
            yield return Photo("tour_09_car_lineup");
            log.AppendLine(failed == 0 ? "all checks passed" : failed + " checks failed");
            File.WriteAllText(Path.Combine(folder, "tour.txt"), log.ToString());
            InputSystem.RemoveDevice(keys);
        }

        // ------------------------------------------------------------------ measurements

        IEnumerator Bench(string file)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var report = new StringBuilder();
            report.AppendLine($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | {Screen.width}x{Screen.height} | {(Debug.isDebugBuild ? "development" : "release")} player | Unity {Application.unityVersion}");
            report.AppendLine("scene;people and props;cars;view;people;cpu ms median;cpu ms 95%;gpu ms median;frame ms median;draw calls median");
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var timing = new FrameTiming[1];
            (Look l, CarStyle c, bool cut, bool split, bool rain, int crowd)[] runs =
            {
                (Look.Current, CarStyle.Painted, false, false, false, 0), (Look.Current, CarStyle.Refined, false, false, false, 0), (Look.PixelPeople, CarStyle.Pixel, false, false, false, 0),
                (Look.Hybrid, CarStyle.Hybrid, false, false, false, 0), (Look.Current, CarStyle.Painted, true, false, false, 0), (Look.Hybrid, CarStyle.Pixel, true, false, false, 0),
                (Look.Current, CarStyle.Painted, false, false, true, 0), (Look.Current, CarStyle.Painted, false, true, false, 0), (Look.Current, CarStyle.Painted, true, true, true, 0),
                (Look.Current, CarStyle.Painted, false, false, false, 500), (Look.PixelPeople, CarStyle.Pixel, false, false, false, 500), (Look.Current, CarStyle.Painted, false, true, false, 500)
            };
            foreach (var e in new[] { Exhibit.Street, Exhibit.Speakeasy, Exhibit.Cemetery })
            foreach (var run in runs)
            {
                if (run.crowd > 0 && e != Exhibit.Street) continue;
                lab.Split = run.split;
                lab.Show(e);
                Sky(run.rain ? "night_rain" : "night");
                Set(0, run.l, run.c, run.cut); Set(1, Look.Hybrid, CarStyle.Pixel, run.cut);
                lab.Zoom = LabMap.FootZoom;
                lab.Eye = lab.Stage.Shots.First(s => s.name == (e == Exhibit.Street ? "wide" : e == Exhibit.Speakeasy ? "front" : "gate")).at;
                var rnd = new System.Random(7);
                for (int i = 0; i < run.crowd; i++)
                {
                    float y = rnd.Next(-150, 150), x = rnd.Next(-500, 100);
                    lab.Stage.Walker(new[] { "gent_a", "lady_a", "worker_a", "evening_a", "cop" }[i % 5], 50 + rnd.Next(40), rnd.Next(40), new Vector2(x, y), new Vector2(x + 420, y));
                }
                var cpu = new List<double>(); var gpu = new List<double>(); var frame = new List<double>(); var draws = new List<double>();
                for (int i = 0; i < 1500; i++)
                {
                    lab.Clock += Mathf.Min(Time.unscaledDeltaTime, .05f);
                    lab.Step(0);
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    if (i < 300) continue;
                    frame.Add(Time.unscaledDeltaTime * 1000.0);
                    draws.Add(calls.LastValue);
                    if (FrameTimingManager.GetLatestTimings(1, timing) == 0) continue;
                    cpu.Add(timing[0].cpuMainThreadFrameTime);
                    if (timing[0].gpuFrameTime > 0) gpu.Add(timing[0].gpuFrameTime);
                }
                string view = (run.split ? "split, right side hybrid + pixel cars" : "one picture") + (run.cut ? ", cutaway" : "") + (run.rain ? ", rain" : "");
                report.AppendLine($"{e};{run.l};{run.c};{view};{lab.Stage.People.Count};{At(cpu, .5):0.00};{At(cpu, .95):0.00};{At(gpu, .5):0.00};{At(frame, .5):0.00};{At(draws, .5):0}");
            }
            report.AppendLine();
            report.AppendLine("texture memory, KB: all seven cars in each treatment (the hybrid needs the painted ones as well)");
            foreach (CarStyle c in Enum.GetValues(typeof(CarStyle)))
                report.AppendLine($"{c};{LabArt.Bytes(LabScenes.CarRow.Select(n => LabCar.Sheet(c, n))) / 1024}");
            File.WriteAllText(file, report.ToString());
        }

        static double At(List<double> v, double q)
        {
            if (v.Count == 0) return -1;
            v.Sort();
            return v[Mathf.Min(v.Count - 1, (int)(v.Count * q))];
        }
    }
}
