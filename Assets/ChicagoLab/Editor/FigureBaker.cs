using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago.Lab.EditorTools
{
    /// <summary>
    /// Bakes the cast's raw sheets into Library/LabBake (Tools/art/paint_people.py finishes them):
    ///   t10_ID.png, t00_ID.png   the painted look at 10 and 0 degrees, 16 directions x 10 poses, 256 px cells
    ///   px_ID.png, p0_ID.png, px_ID.json   material, light and height at 10 and 0 degrees for the pixel-art step
    /// Batch mode: -executeMethod Chicago.Lab.EditorTools.FigureBaker.Bake (it draws, so not with -nographics).
    /// </summary>
    public static class FigureBaker
    {
        const int Dirs = 16, Poses = 10, Raw = 256;
        // Pixel art: a 48 x 54 cell; an art pixel is 1.11 map pixels, exactly 2 screen pixels at 1080p on foot.
        const int CellW = 48, CellH = 54, Over = 6;
        const float Span = 2.5f, FeetDrop = .35f;
        // the game draws a 128 px, 2.5 m cell at 91/128 * .9 map pixels a texel
        const float MapPerMetre = 128f / Span * (91f / 128f * .9f), ArtPerMetre = MapPerMetre / (600f / 540f);

        [MenuItem("Chicago Lab/1 Bake figures (raw)")]
        public static void Bake()
        {
            string dir = Path.GetFullPath("Library/LabBake");
            Directory.CreateDirectory(dir);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/ChicagoLab/Shaders/LabBake.shader");
            if (shader == null || !shader.isSupported) throw new System.Exception("[Lab] the bake shader is missing or there is no graphics device");
            var material = new Material(shader);
            foreach (var (id, outfit) in Outfit.All)
            {
                var rig = new FigureRig(outfit);
                Sheet(rig, material, 10, 0, Raw, Raw, Span, Span, FeetDrop, 8, Path.Combine(dir, $"t10_{id}.png"));
                Sheet(rig, material, 0, 0, Raw, Raw, Span, Span, 0, 8, Path.Combine(dir, $"t00_{id}.png"));
                // the feet stand 4 art pixels below the middle of the cell
                Sheet(rig, material, 10, 1, CellW * Over, CellH * Over, CellW / ArtPerMetre, CellH / ArtPerMetre, 4f / ArtPerMetre, 1, Path.Combine(dir, $"px_{id}.png"));
                // straight above: the feet stand in the middle
                Sheet(rig, material, 0, 1, CellW * Over, CellH * Over, CellW / ArtPerMetre, CellH / ArtPerMetre, 0, 1, Path.Combine(dir, $"p0_{id}.png"));
                string F(float f) => f.ToString(CultureInfo.InvariantCulture);
                File.WriteAllText(Path.Combine(dir, $"px_{id}.json"),
                    "{" + string.Join(",", rig.Cloths.Select(c => $"\"{c.Number}\":{{\"hex\":\"{c.Hex}\",\"rough\":{F(c.Rough)},\"metal\":{F(c.Metal)}}}")) + "}");
                Debug.Log($"[Lab] baked {id}: {rig.Cloths.Count} materials");
            }
            Object.DestroyImmediate(material);
            Debug.Log("[Lab] bake done: " + dir);
        }

        static RenderTexture Target(int w, int h, int depth, int msaa)
        {
            var t = new RenderTexture(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, depth) { sRGB = false, msaaSamples = msaa });
            if (!t.Create()) throw new System.Exception($"[Lab] no {w} x {h} render target");
            return t;
        }

        static void Sheet(FigureRig rig, Material material, float tilt, int pass, int w, int h, float spanX, float spanY, float drop, int msaa, string path)
        {
            var target = Target(w * Poses, h * Dirs, 24, msaa);
            float t = tilt * Mathf.Deg2Rad, c = Mathf.Cos(t), s = Mathf.Sin(t);
            Vector3 up = new(0, s, -c), back = new(0, c, s), from = up * drop + back * 10f;
            var view = Matrix4x4.identity;
            view.SetRow(0, new Vector4(1, 0, 0, -from.x));
            view.SetRow(1, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, from)));
            view.SetRow(2, new Vector4(back.x, back.y, back.z, -Vector3.Dot(back, from)));
            var proj = Matrix4x4.Ortho(-spanX / 2, spanX / 2, -spanY / 2, spanY / 2, .05f, 30f);
            var cmd = new CommandBuffer { name = "Lab bake" };
            cmd.SetRenderTarget(target);
            cmd.ClearRenderTarget(true, true, Color.clear);
            var props = new MaterialPropertyBlock();
            for (int d = 0; d < Dirs; d++)
            {
                for (int p = 0; p < Poses; p++)
                {
                    rig.Pose(p);
                    rig.Face(Mathf.PI * 2 * d / Dirs);
                    cmd.SetViewport(new Rect(p * w, (Dirs - 1 - d) * h, w, h));
                    cmd.SetViewProjectionMatrices(view, proj);
                    foreach (var (part, at) in rig.Parts())
                    {
                        var cloth = part.Cloth;
                        props.SetVector("_C", new Vector4(cloth.Color.r, cloth.Color.g, cloth.Color.b, 1));
                        props.SetVector("_M", new Vector4(cloth.Rough, cloth.Metal, Weave.Scale(cloth.Pattern), cloth.Number / 255f));
                        props.SetVector("_ToEye", back);
                        props.SetTexture("_Weave", Weave.Of(cloth.Pattern));
                        cmd.DrawMesh(part.Mesh, at, material, 0, pass, props);
                    }
                }
                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Clear();
                cmd.SetRenderTarget(target);
            }
            cmd.Release();
            RenderTexture read = target;
            if (msaa > 1) Graphics.Blit(target, read = Target(target.width, target.height, 0, 1));
            var was = RenderTexture.active;
            RenderTexture.active = read;
            var image = new Texture2D(read.width, read.height, TextureFormat.RGBA32, false, true);
            image.ReadPixels(new Rect(0, 0, read.width, read.height), 0, 0);
            RenderTexture.active = was;
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            if (read != target) Object.DestroyImmediate(read);
            Object.DestroyImmediate(target);
        }
    }

    /// <summary>Small cloth patterns: how much lighter or darker the thread is (half grey: unchanged).</summary>
    static class Weave
    {
        static readonly Dictionary<string, Texture2D> made = new();
        public static float Scale(string p) => p switch { "tweed" => 9, "knit" => 10, "herringbone" => 8, _ => 0 };

        public static Texture2D Of(string pattern)
        {
            pattern ??= "";
            if (made.TryGetValue(pattern, out var t) && t != null) return t;
            const int n = 32;
            t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            var rng = new System.Random(1932);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float k = pattern switch
                {
                    "tweed" => .84f + (float)rng.NextDouble() * .32f + ((x + y * 3) % 7 == 0 ? .08f : 0),
                    "knit" => 1 + (x % 4 < 2 == (y % 3 == 0) ? .1f : -.04f),
                    "herringbone" => 1 + (((x + (x / 4 % 2 == 0 ? y : -y)) % 6 + 6) % 6 < 3 ? .08f : -.05f),
                    _ => 1
                };
                t.SetPixel(x, y, new Color(k / 2, k / 2, k / 2, 1));
            }
            t.Apply();
            return made[pattern] = t;
        }
    }
}
