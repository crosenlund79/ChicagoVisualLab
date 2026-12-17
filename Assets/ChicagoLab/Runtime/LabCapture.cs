using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;

namespace Chicago.Lab
{
    /// <summary>
    /// The player's own screenshots and measurements:
    ///   ChicagoVisualLab.exe -shots &lt;folder&gt;    every scene, look and hour from the same place at the same moment
    ///   ChicagoVisualLab.exe -clips &lt;folder&gt;    frames of the walk cycles and of each scene in motion
    ///   ChicagoVisualLab.exe -bench &lt;file&gt;      frame times with a crowd, for each look
    ///   ChicagoVisualLab.exe -peek &lt;file&gt;       the window itself after three seconds
    /// </summary>
    public class LabCapture : MonoBehaviour
    {
        LabDirector lab;
        Texture2D page;

        static string Argument(string name)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        void Start()
        {
            lab = GetComponent<LabDirector>();
            string shots = Argument("-shots"), clips = Argument("-clips"), bench = Argument("-bench");
            if (shots != null) StartCoroutine(Guard(Shots(shots)));
            else if (clips != null) StartCoroutine(Guard(Clips(clips)));
            else if (bench != null) StartCoroutine(Guard(Bench(bench)));
            else if (Argument("-peek") != null) StartCoroutine(Peek(Argument("-peek")));
        }

        /// <summary>One picture of the window as somebody using the lab sees it, key list and all.</summary>
        IEnumerator Peek(string file)
        {
            yield return new WaitForSeconds(3);
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSeconds(1);
            Application.Quit(0);
        }

        IEnumerator Guard(IEnumerator work)
        {
            lab.Manual = true;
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

        void Save(string path, int w, int h)
        {
            var target = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            lab.View.targetTexture = target;
            lab.Step(0);
            lab.View.Render();
            var flat = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(target, flat);
            RenderTexture.active = flat;
            if (page == null || page.width != w || page.height != h) page = new Texture2D(w, h, TextureFormat.RGB24, false);
            page.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            lab.View.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(flat);
            File.WriteAllBytes(path, page.EncodeToPNG());
        }

        IEnumerator Shots(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (Exhibit e in Enum.GetValues(typeof(Exhibit)))
            {
                lab.Show(e);
                lab.Clock = 14.2f;
                yield return null;
                var hours = e == Exhibit.Speakeasy ? new[] { Hour.Night } : (Hour[])Enum.GetValues(typeof(Hour));
                foreach (var (name, at, zoom) in lab.Stage.Shots)
                foreach (var h in hours)
                foreach (Look l in Enum.GetValues(typeof(Look)))
                {
                    if (e == Exhibit.LineUp && l != Look.Current) continue;
                    lab.Hour = h;
                    lab.Look = l;
                    lab.Fog = h != Hour.Day;
                    lab.Eye = at;
                    lab.Zoom = zoom;
                    Save(Path.Combine(folder, $"{e}_{name}_{h}_{l}.png".ToLowerInvariant()), 1920, 1080);
                    yield return null;
                    if (name is "wide" or "gate" && e != Exhibit.LineUp)
                    {
                        LabFigure.Shadows = false;
                        Save(Path.Combine(folder, $"{e}_{name}_{h}_{l}_bare.png".ToLowerInvariant()), 1920, 1080);
                        LabFigure.Shadows = true;
                        yield return null;
                    }
                    if (e == Exhibit.LineUp || l is Look.Overhead or Look.PixelPeople) continue;
                    // the same view with nobody in it: Tools/art/compare.py measures how well people stand out from it
                    foreach (var p in lab.Stage.People) p.Shown = false;
                    Save(Path.Combine(folder, $"{e}_{name}_{h}_{l}_empty.png".ToLowerInvariant()), 1920, 1080);
                    foreach (var p in lab.Stage.People) p.Shown = true;
                    yield return null;
                }
            }
        }

        IEnumerator Clips(string folder)
        {
            Directory.CreateDirectory(folder);
            // one turn on the spot in eight directions, 12.5 pictures a second
            lab.Show(Exhibit.LineUp);
            lab.Hour = Hour.Day;
            lab.Fog = false;
            lab.Eye = new Vector2(8, -8);
            lab.Zoom = 1.55f;
            for (int i = 0; i < 220; i++)
            {
                lab.Clock = i * .08f;
                Save(Path.Combine(folder, $"walk_{i:000}.png"), 1600, 900);
                yield return null;
            }
            foreach (var e in new[] { Exhibit.Street, Exhibit.Speakeasy, Exhibit.Cemetery })
            foreach (var l in new[] { Look.Current, Look.Overhead, Look.Hybrid })
            {
                lab.Show(e);
                lab.Hour = Hour.Night;
                lab.Look = l;
                lab.Fog = true;
                lab.Zoom = LabMap.FootZoom;
                lab.Eye = lab.Stage.Shots[e == Exhibit.Cemetery ? 1 : 0].at;
                for (int i = 0; i < 100; i++)
                {
                    lab.Clock = 10 + i * .04f;
                    // Danny takes a walk through the middle of it
                    var d = lab.Danny;
                    float t = i * .04f;
                    (Vector2 from, Vector2 way) = e == Exhibit.Street ? (new Vector2(-130, -104), Vector2.right) : e == Exhibit.Speakeasy ? (new Vector2(-280, -78), Vector2.right) : (new Vector2(0, 330), Vector2.down);
                    d.Speed = 108;
                    d.Pos = from + way * (108 * t * (e == Exhibit.Cemetery ? .28f : .8f));
                    d.Facing = Mathf.Atan2(way.y, way.x);
                    d.Walked = t * 86;
                    Save(Path.Combine(folder, $"{e}_{l}_{i:000}.png".ToLowerInvariant()), 1280, 720);
                    yield return null;
                }
            }
        }

        // ------------------------------------------------------------------ measurements

        IEnumerator Bench(string file)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var report = new StringBuilder();
            report.AppendLine($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | {Screen.width}x{Screen.height} | {(Debug.isDebugBuild ? "development" : "release")} player | Unity {Application.unityVersion}");
            report.AppendLine("scene;look;people;cpu ms median;cpu ms 95%;gpu ms median;frame ms median;draw calls median;draw calls 95%");
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var timing = new FrameTiming[1];
            foreach (var e in new[] { Exhibit.Street, Exhibit.Speakeasy, Exhibit.Cemetery })
            foreach (int crowd in e == Exhibit.Street ? new[] { 0, 500 } : new[] { 0 })
            {
                lab.Show(e);
                lab.Hour = Hour.Night;
                lab.Fog = true;
                lab.Zoom = LabMap.FootZoom;
                lab.Eye = lab.Stage.Shots[e == Exhibit.Cemetery ? 1 : 0].at;
                var rnd = new System.Random(7);
                for (int i = 0; i < crowd; i++)
                {
                    float y = rnd.Next(-280, 250), x = rnd.Next(-500, 100);
                    lab.Stage.Walker(new[] { "gent_a", "lady_a", "worker_a", "evening_a", "cop" }[i % 5], 50 + rnd.Next(40), rnd.Next(40), new Vector2(x, y), new Vector2(x + 420, y));
                }
                foreach (Look l in Enum.GetValues(typeof(Look)))
                {
                    lab.Look = l;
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
                    string line = $"{e};{l};{lab.Stage.People.Count};{At(cpu, .5):0.00};{At(cpu, .95):0.00};{At(gpu, .5):0.00};{At(frame, .5):0.00};{At(draws, .5):0};{At(draws, .95):0}";
                    report.AppendLine(line);
                    Debug.Log("[Lab] " + line);
                }
            }
            report.AppendLine();
            report.AppendLine("texture memory, KB: all seven figures in each style, then every prop in each treatment");
            string[] cast = { "mercer", "cop", "gent_a", "lady_a", "bartender", "evening_a", "worker_a" };
            foreach (PeopleStyle p in Enum.GetValues(typeof(PeopleStyle)))
                report.AppendLine($"{p};{LabArt.Bytes(cast.Select(c => LabFigure.Sheet(p, c))) / 1024}");
            foreach (bool pixel in new[] { false, true })
            {
                var names = new HashSet<string>();
                foreach (var e in new[] { Exhibit.Street, Exhibit.Speakeasy, Exhibit.Cemetery })
                {
                    lab.Show(e);
                    foreach (var q in lab.Stage.Props) names.Add(pixel ? q.Pixel : q.Painted);
                }
                report.AppendLine($"props {(pixel ? "pixel" : "painted")};{LabArt.Bytes(names) / 1024};{names.Count} pictures");
            }
            report.AppendLine($"total allocated MB;{Profiler.GetTotalAllocatedMemoryLong() / 1048576}");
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
