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
    ///   ChicagoVisualLab.exe -clips &lt;folder&gt;    frames of people walking, cars turning, a ride round the corner, and Danny going indoors on a split screen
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

        /// <summary>One combination of styles, and what its pictures are called.</summary>
        readonly struct Mix
        {
            public readonly PeopleStyle People; public readonly bool Things; public readonly CarStyle Cars; public readonly int Size;
            public Mix(PeopleStyle people, bool things, CarStyle cars, int size = 0) { People = people; Things = things; Cars = cars; Size = size; }
            public override string ToString() => $"{People}{(Things ? "+" : "")}_{Cars}_{LabCar.Sizes[Size] * 100:0}";
        }

        void Set(int side, Mix m, bool cut, bool steps = false)
        {
            lab.SetPeople(side, m.People); lab.SetThings(side, m.Things); lab.SetCars(side, m.Cars); lab.SetSize(side, m.Size); lab.SetCut(side, cut); lab.SetSteps(side, steps);
        }

        void Sky(string sky)
        {
            lab.Hour = sky.StartsWith("night") ? Hour.Night : sky == "dusk" ? Hour.Dusk : Hour.Day;
            lab.Rain = sky.EndsWith("rain");
            lab.Fog = sky != "day";
        }

        static readonly Mix Today = new(PeopleStyle.Painted10, false, CarStyle.Painted), Chosen = new(PeopleStyle.Pixel0, true, CarStyle.Pixel, 2);
        /// <summary>The four ways of drawing people, with everything else the same.</summary>
        static readonly Mix[] Figures =
        {
            new(PeopleStyle.Painted10, true, CarStyle.Pixel, 2), new(PeopleStyle.Painted0, true, CarStyle.Pixel, 2), new(PeopleStyle.Pixel10, true, CarStyle.Pixel, 2), Chosen
        };
        static readonly Mix[] Plain =
        {
            Today, new(PeopleStyle.Painted0, false, CarStyle.Painted), new(PeopleStyle.Pixel10, false, CarStyle.Painted), new(PeopleStyle.Pixel0, false, CarStyle.Painted)
        };

        static IEnumerable<Mix> Sized(PeopleStyle people, bool things, params CarStyle[] cars) =>
            from c in cars from s in Enumerable.Range(0, LabCar.Sizes.Length) select new Mix(people, things, c, s);

        IEnumerator Take(Exhibit e, string place, string[] skies, bool[] cuts, IEnumerable<Mix> mixes, Vector2? danny = null)
        {
            Go(e, place, danny);
            foreach (string sky in skies)
            foreach (bool cut in cuts)
            foreach (var mix in mixes)
            {
                Sky(sky);
                Set(0, mix, cut);
                Save($"{e}_{place}_{sky}{(cut ? "_cut" : "")}_{mix}");
                yield return null;
            }
        }

        /// <summary>The same view with people and without them, shadows left out: how far does each treatment stand out?</summary>
        IEnumerator MeasurePeople(Exhibit e, string place, string[] skies, bool cut, Vector2? danny = null)
        {
            Go(e, place, danny);
            foreach (string sky in skies)
            {
                Sky(sky);
                LabFigure.Shadows = false;
                foreach (bool things in new[] { false, true })
                {
                    foreach (PeopleStyle p in Enum.GetValues(typeof(PeopleStyle)))
                    {
                        Set(0, new Mix(p, things, things ? CarStyle.Pixel : CarStyle.Painted), cut);
                        Save($"m_{e}_{place}_{sky}_{(things ? "pixel" : "painted")}_{p}");
                        yield return null;
                    }
                    lab.Stage.HidePeople = true;
                    Save($"m_{e}_{place}_{sky}_{(things ? "pixel" : "painted")}_nobody");
                    lab.Stage.HidePeople = false;
                    yield return null;
                }
                LabFigure.Shadows = true;
            }
        }

        IEnumerator Shots()
        {
            bool[] no = { false }, yes = { true };
            string[] night = { "night" }, dayNight = { "day", "night" }, sky3 = { "day", "night", "night_rain" };
            Vector2 doorstep = new(120, 246), lane = new(440, 190);
            var all = new[] { CarStyle.Painted, CarStyle.Refined, CarStyle.Pixel, CarStyle.Hybrid };
            var pixel = Sized(PeopleStyle.Pixel0, true, CarStyle.Pixel).ToArray();
            var work = new List<IEnumerator>
            {
                Take(Exhibit.LineUp, "wide", dayNight, no, Figures.Take(1)), 
                Take(Exhibit.LineUp, "cars", dayNight, no, pixel), Take(Exhibit.LineUp, "sizes", dayNight, no, Sized(PeopleStyle.Pixel0, true, all).Where(m => m.Size == 0)),
                Take(Exhibit.Street, "wide", sky3, no, Figures.Concat(Plain).Concat(Sized(PeopleStyle.Pixel0, true, all)).Distinct()),
                Take(Exhibit.Street, "close", sky3, no, Figures.Concat(Plain)),
                Take(Exhibit.Street, "driving", dayNight, no, pixel.Append(Today)),
                Take(Exhibit.Street, "north", dayNight, yes, Figures.Append(Today)), Take(Exhibit.Street, "south", dayNight, yes, Figures.Append(Today)),
                Take(Exhibit.Speakeasy, "wide", night, yes, Figures.Append(Today)), Take(Exhibit.Speakeasy, "close", night, yes, Figures.Append(Today)),
                Take(Exhibit.Speakeasy, "front", sky3, no, pixel.Append(Today), doorstep),
                Take(Exhibit.Speakeasy, "garage", dayNight, yes, Sized(PeopleStyle.Pixel0, true, all), lane), Take(Exhibit.Speakeasy, "garageclose", night, yes, Sized(PeopleStyle.Pixel0, true, all), lane),
                Take(Exhibit.Cemetery, "gate", sky3, no, pixel.Append(Today)), Take(Exhibit.Cemetery, "chapel", dayNight, no, new[] { Today, Chosen }),
                MeasurePeople(Exhibit.Street, "wide", sky3, false), MeasurePeople(Exhibit.Street, "north", dayNight, true), MeasurePeople(Exhibit.Speakeasy, "wide", night, true)
            };
            foreach (var w in work) while (w.MoveNext()) yield return w.Current;
        }

        IEnumerator Clips()
        {
            // the four ways of drawing people, walking on the spot and turning
            lab.Show(Exhibit.LineUp);
            Sky("day");
            lab.Eye = new Vector2(-120, 47);
            lab.Zoom = 1.8f;
            for (int i = 0; i < 110; i++)
            {
                lab.Clock = i * .04f;
                Save($"walk_{i:000}", 1440, 1080);
                yield return null;
            }
            // pixel and hybrid cars turning on the spot by half a degree a frame: in steps as in v0.2, and smoothly
            lab.Eye = new Vector2(180, LabScenes.CarRows + 286);
            lab.Zoom = 6.17f;       // 3.6 screen pixels to a map pixel: twice the game's scale at 1080p
            foreach (bool steps in new[] { true, false })
            {
                Set(0, new Mix(PeopleStyle.Pixel0, true, CarStyle.Pixel, 1), false, steps);
                for (int i = 0; i < 180; i++)
                {
                    lab.Clock = i * .5f * Mathf.Deg2Rad / .42f;
                    Save($"spin_{(steps ? "steps" : "smooth")}_{i:000}", 1200, 420);
                    yield return null;
                }
            }
            // riding round the corner at the driving zoom
            foreach (var (name, mix, steps) in new[] { ("steps", Chosen, true), ("smooth", Chosen, false), ("hybrid_steps", new Mix(PeopleStyle.Pixel0, true, CarStyle.Hybrid, 2), true), ("hybrid", new Mix(PeopleStyle.Pixel0, true, CarStyle.Hybrid, 2), false) })
            {
                lab.Show(Exhibit.Street);
                Sky("day");
                Set(0, mix, false, steps);
                lab.Clock = 13;
                lab.Ride(true);
                for (int i = 0; i < 105; i++)
                {
                    lab.Clock = 13 + i / 30f;
                    lab.Along(1 / 30f);
                    Save($"ride_{name}_{i:000}", 1080, 1080);
                    yield return null;
                }
                lab.Ride(false);
            }
            // Danny walks along the street and into the club, on a split screen; the house opens for him
            lab.Show(Exhibit.Street);
            Sky("night");
            lab.Split = true;
            Set(0, Today, false);
            Set(1, Chosen, false);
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
                for (int l = 3; l >= 0; l--) { yield return Press(Key.Digit1 + l); apart &= left.People == (PeopleStyle)l && left.Cars == (CarStyle)c; }
            }
            Check("keys 1-4 and 5-8: all sixteen combinations, neither resets the other", apart);
            yield return Press(Key.Digit4); yield return Press(Key.Digit7);
            var sedan = lab.Stage.Cars.First(c => c.Name == "sedan_maroon");
            float tight = LabStage.HalfRoad - (sedan.Where(1).at.y + 16.5f);
            yield return Press(Key.Digit9);
            bool sized = left.Size == 1;
            yield return Press(Key.Digit9);
            Check("9: 110, then 120 %; the parked car keeps its distance from the kerb", sized && left.Size == 2 && Mathf.Abs(LabStage.HalfRoad - (sedan.Where(1.2f).at.y + 16.5f * 1.2f) - tight) < .1f);
            yield return Photo("tour_02_largest_cars");
            for (int i = 2; i < LabCar.Sizes.Length; i++) yield return Press(Key.Digit9);
            Check("9: on to 180 %, then back to 100 %, people and cars as they were", left.Size == 0 && left.People == PeopleStyle.Pixel0 && left.Cars == CarStyle.Pixel);
            yield return Press(Key.Digit0);
            Check("0: pixel furniture, with any people", left.PixelThings && left.People == PeopleStyle.Pixel0);
            yield return Press(Key.T);
            Check("T: turning in steps", left.Steps);
            yield return Press(Key.T);
            yield return Press(Key.C);
            yield return new WaitForSeconds(1);
            Check("C: the camera rides along", lab.Riding && (lab.Eye - lab.Stage.Ride.Where(1).at).magnitude < 420);
            yield return Photo("tour_02_riding");
            yield return Press(Key.C);
            yield return new WaitForSeconds(.5f);
            Check("C: and back to Danny", !lab.Riding && (lab.Eye - lab.Danny.Pos).magnitude < 30 && lab.Zoom == LabMap.FootZoom);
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
            int was = right.Size;
            yield return Press(Key.E); yield return Press(Key.Digit3); yield return Press(Key.Digit8); yield return Press(Key.Digit9); yield return Press(Key.Digit0); yield return Press(Key.V);
            Check("E, then 3, 8, 9, 0 and V change the right side only", right.People == PeopleStyle.Pixel10 && right.Cars == CarStyle.Hybrid && right.Size == (was + 1) % LabCar.Sizes.Length && !right.PixelThings && right.Cut
                && left.People == PeopleStyle.Pixel0 && left.Cars == CarStyle.Pixel && left.Size == 0 && left.PixelThings && !left.Cut);
            yield return Photo("tour_04_split_roofs_one_side");
            yield return Press(Key.Q); yield return Press(Key.Digit1); yield return Press(Key.Digit5);
            Check("Q, then 1 and 5 change the left side only", left.People == PeopleStyle.Painted10 && left.Cars == CarStyle.Painted && right.People == PeopleStyle.Pixel10 && right.Cars == CarStyle.Hybrid);
            // the far side back to the testers' favourites for the pictures
            yield return Press(Key.E); yield return Press(Key.Digit4); yield return Press(Key.Digit7); yield return Press(Key.Digit9); yield return Press(Key.Digit9); yield return Press(Key.Digit0); yield return Press(Key.V); yield return Press(Key.Q); yield return Press(Key.Digit0);
            yield return Press(Key.R);
            Check("R brings rain", lab.Rain);
            yield return Press(Key.H);
            yield return Photo("tour_05_split_rain");
            yield return Press(Key.H); yield return Press(Key.H); yield return Press(Key.R);
            yield return Press(Key.L);
            Check("L: night to day", lab.Hour == Hour.Day);
            yield return Press(Key.Tab);
            Check("Tab: the speakeasy, styles, split screen and hour kept", lab.exhibit == Exhibit.Speakeasy && lab.Split && lab.Hour == Hour.Day && right.Cars == CarStyle.Pixel);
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
            lab.Eye = new Vector2(8, LabScenes.SizeRow - 40);
            yield return Photo("tour_10_sizes");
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
            report.AppendLine("scene;styles;view;people;cpu ms median;cpu ms 95%;gpu ms median;frame ms median;draw calls median");
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var timing = new FrameTiming[1];
            var refined = new Mix(PeopleStyle.Pixel10, false, CarStyle.Refined);
            (Mix mix, bool cut, bool split, bool rain, int crowd)[] runs =
            {
                (Today, false, false, false, 0), (refined, false, false, false, 0), (new Mix(PeopleStyle.Pixel0, true, CarStyle.Pixel), false, false, false, 0), (Chosen, false, false, false, 0),
                (new Mix(PeopleStyle.Pixel0, true, CarStyle.Pixel, 2), false, false, false, 0), (new Mix(PeopleStyle.Pixel0, true, CarStyle.Hybrid, 2), false, false, false, 0),
                (Chosen, true, false, false, 0), (Chosen, false, false, true, 0), (Today, false, true, false, 0), (Today, true, true, true, 0),
                (Today, false, false, false, 500), (Chosen, false, false, false, 500)
            };
            foreach (var e in new[] { Exhibit.Street, Exhibit.Speakeasy, Exhibit.Cemetery })
            foreach (var run in runs)
            {
                if (run.crowd > 0 && e != Exhibit.Street) continue;
                lab.Split = run.split;
                lab.Show(e);
                Sky(run.rain ? "night_rain" : "night");
                Set(0, run.mix, run.cut); Set(1, Chosen, run.cut);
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
                string view = (run.split ? "split, right side " + Chosen : "one picture") + (run.cut ? ", cutaway" : "") + (run.rain ? ", rain" : "");
                report.AppendLine($"{e};{run.mix};{view};{lab.Stage.People.Count};{At(cpu, .5):0.00};{At(cpu, .95):0.00};{At(gpu, .5):0.00};{At(frame, .5):0.00};{At(draws, .5):0}");
            }
            report.AppendLine();
            report.AppendLine("texture memory, KB: all seven cars in each treatment (the hybrid needs the painted ones as well)");
            foreach (CarStyle c in Enum.GetValues(typeof(CarStyle)))
            foreach (float size in LabCar.Sizes)
                report.AppendLine($"{c} {size * 100:0} %;{LabArt.Bytes(LabScenes.CarRow.Select(n => LabCar.Sheet(c, n, size))) / 1024}");
            report.AppendLine("the cast of seven in each treatment");
            foreach (PeopleStyle p in Enum.GetValues(typeof(PeopleStyle)))
                report.AppendLine($"{p};{LabArt.Bytes(new[] { "mercer", "cop", "gent_a", "lady_a", "bartender", "evening_a", "worker_a" }.Select(n => LabFigure.Sheet(p, n))) / 1024}");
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
