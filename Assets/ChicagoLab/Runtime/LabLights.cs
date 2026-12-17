using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chicago.Lab
{
    public enum Hour { Day, Dusk, Night }

    public class LampLight
    {
        public Vector2 Pos, Along;          // Along: half the length of a beam; zero for a round light
        public float Radius, Energy;
        public Color Color;
        public bool ByNight = true;         // goes out by day
        public float Flicker;
    }

    /// <summary>
    /// The light on the street, worked out as ChicagoUnity does it (DayLight, SkyView, LightField): the hour's tint and
    /// every lamp added up in one half-size picture that everything multiplies by.
    /// </summary>
    public class LabLights
    {
        static readonly int LightId = Shader.PropertyToID("_LbLight"), ViewId = Shader.PropertyToID("_LbView"), EyeId = Shader.PropertyToID("_LbEye"),
            RoofId = Shader.PropertyToID("_LbRoof"), NoirId = Shader.PropertyToID("_LbNoir"), TimeId = Shader.PropertyToID("_LbTime");

        public readonly List<LampLight> All = new();
        public Hour Hour = Hour.Night;
        /// <summary>Indoors the hour doesn't matter: the room has its own tint.</summary>
        public Color? Room;
        public bool PixelLight = true;

        readonly Mesh mesh = new();
        readonly Material material = new(Shader.Find("Hidden/ChicagoLab/Light"));
        readonly CommandBuffer commands = new() { name = "Lab lights" };
        readonly List<Vector3> v = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> c = new();
        readonly List<int> t = new();
        RenderTexture map;

        public LabLights() => mesh.MarkDynamic();

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        public float Daylight => Hour switch { Hour.Day => 1f, Hour.Dusk => .42f, _ => 0f };
        public float Lamps => Room != null ? 1 : 1 - Smooth(.3f, .65f, Daylight);

        public Color Tint
        {
            get
            {
                if (Room != null) return Room.Value;
                Color c = Color.LerpUnclamped(new Color(.27f, .30f, .45f), new Color(1.1f, 1.07f, 1.01f), Smooth(0, 1, Daylight));
                float warmth = Hour == Hour.Dusk ? 1 : 0;
                Color warm = Daylight > .35f ? new Color(1f, .8f, .58f) : new Color(.95f, .66f, .62f);
                return Color.LerpUnclamped(c, c * warm * 1.08f, warmth * .7f);
            }
        }

        public void Render(Camera camera, Vector2 eye, float height, float time)
        {
            float halfY = height * LabMap.ViewHeight * .5f / LabMap.EyeHeight, halfX = halfY * camera.aspect;
            var view = new Rect(eye.x - halfX, eye.y - halfY, halfX * 2, halfY * 2);
            v.Clear(); uv.Clear(); c.Clear(); t.Clear();
            foreach (var l in All)
            {
                float e = l.Energy * (l.ByNight ? Lamps : 1);
                if (l.Flicker > 0) e *= 1 - l.Flicker * Mathf.PerlinNoise(time * 7f, l.Pos.x * .37f);
                float reach = l.Radius + l.Along.magnitude;
                if (e < .004f || !new Rect(view.x - reach, view.y - reach, view.width + 2 * reach, view.height + 2 * reach).Contains(l.Pos)) continue;
                Vector2 ax = l.Along == Vector2.zero ? new Vector2(l.Radius, 0) : l.Along;
                Vector2 ay = l.Along == Vector2.zero ? new Vector2(0, l.Radius) : new Vector2(-l.Along.y, l.Along.x).normalized * l.Radius;
                int n = v.Count;
                foreach (var (x, y) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    Vector2 p = l.Pos + ax * x + ay * y;
                    v.Add(new Vector3((p.x - view.x) / view.width, 1 - (p.y - view.y) / view.height));
                    uv.Add(new Vector2(x, y));
                    Color k = l.Color * e;
                    k.a = e * .85f;
                    c.Add(k);
                }
                t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            mesh.Clear();
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(t, 0, false);

            int w = Mathf.Max(16, camera.pixelWidth / 2), h = Mathf.Max(16, camera.pixelHeight / 2);
            if (map == null || map.width != w || map.height != h)
            {
                if (map != null) map.Release();
                map = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Lab light", wrapMode = TextureWrapMode.Clamp };
                map.Create();
            }
            Color tint = Tint;
            commands.Clear();
            commands.SetRenderTarget(map);
            commands.ClearRenderTarget(false, true, new Color(tint.r, tint.g, tint.b, 0));
            if (t.Count > 0) commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0);
            Graphics.ExecuteCommandBuffer(commands);

            Vector3 corner = LabMap.At(new Vector2(view.xMin, view.yMax)), at = LabMap.At(eye);
            Color moon = new Color(.62f, .72f, 1f) * (.3f * (1 - Daylight)), roof = Room != null ? tint : tint + moon;
            Shader.SetGlobalTexture(LightId, map);
            Shader.SetGlobalVector(ViewId, new Vector4(corner.x, corner.y, 1 / (view.width * LabMap.Unit), 1 / (view.height * LabMap.Unit)));
            Shader.SetGlobalVector(EyeId, new Vector4(at.x, at.y, height * LabMap.Unit, Lamps));
            Shader.SetGlobalVector(RoofId, new Vector4(roof.r, roof.g, roof.b, Daylight));
            float day = Room != null ? .55f : Daylight;
            Shader.SetGlobalVector(NoirId, new Vector4(Mathf.Lerp(.1f, .9f, Smooth(0, 1, day)), 1, 1 - Smooth(0, .6f, day), PixelLight ? 1 : 0));
            Shader.SetGlobalFloat(TimeId, time);
        }

        public void Dispose()
        {
            if (map != null) map.Release();
            commands.Release();
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
