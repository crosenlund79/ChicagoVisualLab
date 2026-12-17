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
        public LabBuilding Inside;          // a lamp in a room: it lights only that room, and only where the room is open to view
        public Rect Clip;
    }

    /// <summary>
    /// The light on the street, worked out as ChicagoUnity does it (DayLight, SkyView, LightField): the hour's tint and
    /// every lamp added up in one half-size picture that everything multiplies by.
    /// </summary>
    public class LabLights
    {
        static readonly int LightId = Shader.PropertyToID("_LbLight"), ViewId = Shader.PropertyToID("_LbView"), EyeId = Shader.PropertyToID("_LbEye"),
            RoofId = Shader.PropertyToID("_LbRoof"), NoirId = Shader.PropertyToID("_LbNoir"), TimeId = Shader.PropertyToID("_LbTime"),
            RoomsId = Shader.PropertyToID("_LbRooms"), RoomCountId = Shader.PropertyToID("_LbRoomCount"), RainId = Shader.PropertyToID("_LbRain"),
            ScreenId = Shader.PropertyToID("_LbScreen"), NearId = Shader.PropertyToID("_LbNear"), FarId = Shader.PropertyToID("_LbFar");
        const int MaxRooms = 16;

        public readonly List<LampLight> All = new();
        public Hour Hour = Hour.Night;
        public bool PixelLight = true, Rain;

        /// <summary>The light as one side of the screen has it: a house may be open on one side and closed on the other.</summary>
        class Field
        {
            public readonly Mesh Mesh = new();
            public readonly Vector4[] Rooms = new Vector4[MaxRooms];
            public int RoomCount;
            public RenderTexture Map;
            public Vector4 View;
        }
        readonly Field[] fields = new Field[LabStage.Sides];
        readonly Material material = new(Shader.Find("Hidden/ChicagoLab/Light"));
        readonly CommandBuffer commands = new() { name = "Lab lights" };
        readonly List<Vector3> v = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> c = new();
        readonly List<int> t = new(), rooms = new(), lamps = new();
        Vector4 eyeNow, roofNow, noirNow, rainNow, screenNow, nearNow, farNow;
        float timeNow;

        public LabLights()
        {
            for (int i = 0; i < fields.Length; i++) { fields[i] = new Field(); fields[i].Mesh.MarkDynamic(); }
        }

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        public float Daylight => Hour switch { Hour.Day => 1f, Hour.Dusk => .42f, _ => 0f };
        public float Lamps => 1 - Smooth(.3f, .65f, Daylight);

        public Color Tint
        {
            get
            {
                Color c = Color.LerpUnclamped(new Color(.27f, .30f, .45f), new Color(1.1f, 1.07f, 1.01f), Smooth(0, 1, Daylight));
                float warmth = Hour == Hour.Dusk ? 1 : 0;
                Color warm = Daylight > .35f ? new Color(1f, .8f, .58f) : new Color(.95f, .66f, .62f);
                c = Color.LerpUnclamped(c, c * warm * 1.08f, warmth * .7f);
                // a rain cloud takes some of the light and most of the sun's colour
                return Rain ? Color.LerpUnclamped(c, new Color(.80f, .86f, .96f) * c.grayscale, .6f) * Mathf.Lerp(.92f, .74f, Daylight) : c;
            }
        }

        Color InRoom(LabBuilding b)
        {
            // by day the windows help
            Color c = Color.Lerp(b.Night, new Color(.74f, .70f, .66f), Daylight * (Rain ? .7f : 1));
            c.a = .34f;
            return c;
        }

        void Add(List<int> to, Rect view, Vector2 at, Vector2 ax, Vector2 ay, Color k, Rect clip)
        {
            int n = v.Count;
            for (int i = 0; i < 4; i++)
            {
                float x = i is 1 or 2 ? 1 : -1, y = i > 1 ? 1 : -1;
                Vector2 p = at + ax * x + ay * y;
                if (clip.width > 0)
                {
                    // only round lamps stand in rooms, so their corners can simply be moved in to the walls
                    p = new Vector2(Mathf.Clamp(p.x, clip.xMin, clip.xMax), Mathf.Clamp(p.y, clip.yMin, clip.yMax));
                    x = (p.x - at.x) / ax.x; y = (p.y - at.y) / ay.y;
                }
                v.Add(new Vector3((p.x - view.x) / view.width, 1 - (p.y - view.y) / view.height));
                uv.Add(new Vector2(x, y));
                c.Add(k);
            }
            to.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        /// <summary>Works out the light on one side: the street's lamps, then each opened house, dark but for its own.</summary>
        public void Render(int side, List<LabBuilding> houses, Camera camera, Vector2 eye, float height, float zoom, float time)
        {
            var f = fields[side];
            float halfY = height * LabMap.ViewHeight * .5f / LabMap.EyeHeight, halfX = halfY * camera.aspect;
            var view = new Rect(eye.x - halfX, eye.y - halfY, halfX * 2, halfY * 2);
            v.Clear(); uv.Clear(); c.Clear(); t.Clear(); rooms.Clear(); lamps.Clear();
            foreach (var l in All)
            {
                if (l.Inside != null && !l.Inside.IsOpen[side]) continue;
                float e = l.Energy * (l.ByNight ? Lamps : l.Inside != null ? Mathf.Lerp(1, .55f, Daylight) : 1);
                if (l.Flicker > 0) e *= 1 - l.Flicker * Mathf.PerlinNoise(time * 7f, l.Pos.x * .37f);
                float reach = l.Radius + l.Along.magnitude;
                if (e < .004f || !new Rect(view.x - reach, view.y - reach, view.width + 2 * reach, view.height + 2 * reach).Contains(l.Pos)) continue;
                Vector2 ax = l.Along == Vector2.zero ? new Vector2(l.Radius, 0) : l.Along;
                Vector2 ay = l.Along == Vector2.zero ? new Vector2(0, l.Radius) : new Vector2(-l.Along.y, l.Along.x).normalized * l.Radius;
                Color k = l.Color * e;
                k.a = e * .85f;
                Add(l.Inside != null ? lamps : t, view, l.Pos, ax, ay, k, l.Clip);
            }
            f.RoomCount = 0;
            foreach (var b in houses)
            {
                if (b.Open == null || !b.IsOpen[side] || !b.Area.Overlaps(view)) continue;
                var r = new Rect(b.Area.x + 3, b.Area.y + 3, b.Area.width - 6, b.Area.height - 6);
                Add(rooms, view, r.center, new Vector2(r.width / 2, 0), new Vector2(0, r.height / 2), InRoom(b), default);
                if (f.RoomCount == MaxRooms) continue;
                Vector3 p = LabMap.At(new Vector2(b.Area.xMin, b.Area.yMax)), q = LabMap.At(new Vector2(b.Area.xMax, b.Area.yMin));
                f.Rooms[f.RoomCount++] = new Vector4(p.x, p.y, q.x, q.y);
            }
            f.Mesh.Clear();
            f.Mesh.SetVertices(v); f.Mesh.SetUVs(0, uv); f.Mesh.SetColors(c);
            f.Mesh.subMeshCount = 3;
            f.Mesh.SetTriangles(t, 0, false); f.Mesh.SetTriangles(rooms, 1, false); f.Mesh.SetTriangles(lamps, 2, false);

            int w = Mathf.Max(16, camera.pixelWidth / 2), h = Mathf.Max(16, camera.pixelHeight / 2);
            if (f.Map == null || f.Map.width != w || f.Map.height != h)
            {
                if (f.Map != null) f.Map.Release();
                f.Map = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Lab light " + side, wrapMode = TextureWrapMode.Clamp };
                f.Map.Create();
            }
            Color tint = Tint;
            commands.Clear();
            commands.SetRenderTarget(f.Map);
            commands.ClearRenderTarget(false, true, new Color(tint.r, tint.g, tint.b, 0));
            if (t.Count > 0) commands.DrawMesh(f.Mesh, Matrix4x4.identity, material, 0, 0);
            if (rooms.Count > 0) commands.DrawMesh(f.Mesh, Matrix4x4.identity, material, 1, 1);
            if (lamps.Count > 0) commands.DrawMesh(f.Mesh, Matrix4x4.identity, material, 2, 0);
            Graphics.ExecuteCommandBuffer(commands);

            Vector3 corner = LabMap.At(new Vector2(view.xMin, view.yMax)), middle = LabMap.At(eye);
            Color moon = new Color(.62f, .72f, 1f) * (.3f * (1 - Daylight)), roof = tint + moon;
            f.View = new Vector4(corner.x, corner.y, 1 / (view.width * LabMap.Unit), 1 / (view.height * LabMap.Unit));
            eyeNow = new Vector4(middle.x, middle.y, height * LabMap.Unit, Lamps);
            roofNow = new Vector4(roof.r, roof.g, roof.b, Daylight);
            noirNow = new Vector4(Mathf.Lerp(.1f, .9f, Smooth(0, 1, Daylight)), 1, 1 - Smooth(0, .6f, Daylight), PixelLight ? 1 : 0);
            timeNow = time;

            // ChicagoUnity's rain: three depths of falling drops that slide past as the view moves
            float[] near = { 1f, .72f, .5f }, parallax = { 1.22f, 1.1f, 1f };
            var at = new Vector2[3];
            for (int i = 0; i < 3; i++)
            {
                Vector2 q = eye * (zoom * parallax[i] / near[i]) - new Vector2(0, 980 * time);
                at[i] = new Vector2(Mathf.Repeat(q.x, 12 * 1024), Mathf.Repeat(q.y, 110 * 1024));
            }
            rainNow = new Vector4(Rain ? .78f : 0, .25f, .10f, 0);
            screenNow = new Vector4(LabMap.ViewHeight * camera.aspect, LabMap.ViewHeight, 34 * zoom, Mathf.Repeat(time * 1.6f, 1));
            nearNow = new Vector4(at[0].x, at[0].y, at[1].x, at[1].y);
            farNow = new Vector4(at[2].x, at[2].y, Mathf.Repeat(eye.x / 34, 1024), Mathf.Repeat(eye.y / 34, 1024));
        }

        /// <summary>Hands one side's light to the shaders, just before its camera draws.</summary>
        public void Apply(int side)
        {
            var f = fields[side];
            if (f.Map == null) return;
            Shader.SetGlobalTexture(LightId, f.Map);
            Shader.SetGlobalVector(ViewId, f.View);
            Shader.SetGlobalVector(EyeId, eyeNow);
            Shader.SetGlobalVector(RoofId, roofNow);
            Shader.SetGlobalVector(NoirId, noirNow);
            Shader.SetGlobalFloat(TimeId, timeNow);
            Shader.SetGlobalVectorArray(RoomsId, f.Rooms);
            Shader.SetGlobalFloat(RoomCountId, f.RoomCount);
            Shader.SetGlobalVector(RainId, rainNow);
            Shader.SetGlobalVector(ScreenId, screenNow);
            Shader.SetGlobalVector(NearId, nearNow);
            Shader.SetGlobalVector(FarId, farNow);
        }

        public void Dispose()
        {
            foreach (var f in fields)
            {
                if (f.Map != null) f.Map.Release();
                Object.Destroy(f.Mesh);
            }
            commands.Release();
            Object.Destroy(material);
        }
    }
}
