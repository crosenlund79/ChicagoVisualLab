using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago.Lab
{
    /// <summary>The four ways of drawing people, on keys 1 to 4: painted or pixel art, seen from 10 degrees or from straight above.</summary>
    public enum PeopleStyle { Painted10, Painted0, Pixel10, Pixel0 }

    /// <summary>Pictures, sprites and materials, each loaded or made once.</summary>
    public static class LabArt
    {
        static readonly Dictionary<string, Texture2D> textures = new();
        static readonly Dictionary<(string, int), Sprite> sprites = new();
        static readonly Dictionary<string, Material> materials = new();

        public static Texture2D Texture(string path)
        {
            if (textures.TryGetValue(path, out var t) && t != null) return t;
            t = path switch
            {
                "white" => Make(4, 4, (_, _) => Color.white),
                "soft_shadow" => Make(64, 64, (x, y) => new Color(0, 0, .03f, .62f * Mathf.Pow(Mathf.Clamp01(1 - new Vector2(x, y).magnitude), 1.3f))),
                // a figure's shadow in pixel art: 22 x 15 art pixels, hard-edged
                "pixel_shadow" => Make(22, 15, (x, y) => new Color(.03f, .03f, .08f, new Vector2(x, y).magnitude < .98f ? .42f : 0)),
                _ => Resources.Load<Texture2D>("Lab/" + path)
            };
            if (t == null)
            {
                Debug.LogWarning("[Lab] missing picture: " + path);
                t = Texture("white");
            }
            return textures[path] = t;
        }

        public static bool Has(string path) => textures.ContainsKey(path) || Resources.Load<Texture2D>("Lab/" + path) != null;

        static Texture2D Make(int w, int h, System.Func<float, float, Color> at)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) t.SetPixel(x, y, at((x + .5f) / w * 2 - 1, (y + .5f) / h * 2 - 1));
            t.Apply(false, true);
            return t;
        }

        /// <summary>Frame n of a sheet (rows from the top); one texel is one unit, so the renderer's scale is the texel's size.</summary>
        public static Sprite Frame(string path, int cols, int rows, int n)
        {
            if (sprites.TryGetValue((path, n), out var s) && s != null) return s;
            var t = Texture(path);
            float w = t.width / (float)cols, h = t.height / (float)rows;
            var r = new Rect(n % cols * w, t.height - (n / cols + 1) * h, w, h);
            s = UnityEngine.Sprite.Create(t, r, new Vector2(.5f, .5f), 1f, 0, SpriteMeshType.FullRect);
            return sprites[(path, n)] = s;
        }

        static Material Cached(string key, string shader, System.Action<Material> set)
        {
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find(shader)) { name = key };
            set(m);
            return materials[key] = m;
        }

        /// <summary>For sprites. `lean`: how high above the street it counts as being (map pixels), so a wall close behind doesn't hide it.</summary>
        public static Material Sprite(bool pixel, bool lit = true, float keep = 0, float lean = 0, bool add = false) =>
            Cached($"sprite {pixel} {lit} {keep} {lean} {add}", "ChicagoLab/Sprite", m =>
            {
                m.SetFloat("_Pixel", pixel ? 1 : 0);
                m.SetFloat("_Lit", lit ? 1 : 0);
                m.SetFloat("_Keep", keep);
                m.SetFloat("_Lean", lean * LabMap.Unit);
                m.SetFloat("_Texel", LabMap.ArtPixel * LabMap.Unit);
                m.SetFloat("_Dst", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            });

        /// <summary>For the world's meshes. lit: 0 by the street, 1 as a roof, 2 shines by itself.</summary>
        public static Material World(string texture, int lit = 0, bool solid = false, bool lamps = false, bool add = false) =>
            Cached($"world {texture} {lit} {solid} {lamps} {add}", "ChicagoLab/World", m =>
            {
                var t = Texture(texture);
                if (texture != "white") t.wrapMode = TextureWrapMode.Repeat;
                m.mainTexture = t;
                m.SetFloat("_Lit", lit);
                m.SetFloat("_Write", solid ? 1 : 0);
                m.SetFloat("_Glow", lamps ? 1 : 0);
                m.SetFloat("_Dst", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            });

        /// <summary>Bytes of texture memory a set of pictures takes.</summary>
        public static long Bytes(IEnumerable<string> paths)
        {
            long sum = 0;
            foreach (string p in paths) 
            {
                var t = Texture(p);
                sum += (long)UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipmapSize(t.width, t.height, t.graphicsFormat);
            }
            return sum;
        }
    }
}
