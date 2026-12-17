using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>A thing that is drawn painted or as pixel art.</summary>
    public class LabProp
    {
        public readonly SpriteRenderer[] Renderers = new SpriteRenderer[LabStage.Sides];
        public string Painted, Pixel;
        public float PaintedTexel;          // map pixels a texel
        public float Turn, Height;
        public int Order;
        public Vector2 Pos;
        public LabBuilding Inside;
        public bool Canopy;                 // thins out when somebody is under it
        public float Reach, Alpha = 1;
    }

    /// <summary>
    /// Builds a scene in the game's map space (pixels, y south). Walls and roofs are real geometry under a straight-down
    /// perspective camera, which gives the same lean as ChicagoUnity's projected heights.
    ///
    /// The split screen shows one world twice. Whatever looks different in another style (props, people, cars) has a
    /// picture for each side, on that side's layer; the city itself is drawn once, on the default layer, for both.
    /// </summary>
    public partial class LabStage
    {
        public const int Sides = 2, FirstLayer = 8;

        // orders: ground below 0, shadows and flat things 0 to 20, props and people around 1000 (by y), raised things 4000 on
        public const int Ground = -300, Detail = -250, Decal = -200, Shade = -150, Walls = -100, Roofs = -90, Raised = 4000, Glow = 4500, Haze = 5000;

        public readonly Transform Root;
        public readonly LabLights Lights = new();
        public readonly List<LabProp> Props = new();
        public readonly List<LabFigure> People = new();
        public readonly List<Rect> Solid = new();
        public readonly List<(Vector2 at, float r)> Round = new();
        public readonly List<LabCar> Cars = new();
        readonly List<(LabCar car, int solid)> parked = new();
        /// <summary>The moving car the camera can ride along with.</summary>
        public LabCar Ride;
        /// <summary>How far the ground goes: the riding camera looks no further.</summary>
        public Rect Extent = new(-2000, -2000, 4000, 4000);
        public readonly List<LabBuilding> Buildings = new();
        public readonly List<GameObject> Fogs = new();
        /// <summary>What belongs to one side of the screen only.</summary>
        public readonly Transform[] SideRoot = new Transform[Sides];
        /// <summary>For measuring: the same view with nobody, or no cars, in it.</summary>
        public bool HidePeople, HideCars;
        readonly List<(SpriteRenderer r, float alpha)> glows = new();
        readonly List<(SpriteRenderer r, Vector2 at)> streaks = new();

        public Vector2 Start;
        public float StartFacing = Mathf.PI / 2;
        public Rect Limits = new(-2000, -2000, 4000, 4000);
        /// <summary>Where the lab's screenshots are taken: name, middle, zoom.</summary>
        public readonly List<(string name, Vector2 at, float zoom)> Shots = new();

        // where the next things are put: in the street, in a building's closed or its opened form
        Transform group;
        LabBuilding inside;
        Rect room;

        public LabStage(Transform root)
        {
            Root = group = root;
            for (int i = 0; i < Sides; i++)
            {
                SideRoot[i] = new GameObject("Side " + i).transform;
                SideRoot[i].SetParent(root, false);
            }
        }

        public SpriteRenderer SideSprite(int side, Transform parent, string name, int order)
        {
            var r = new GameObject(name) { layer = FirstLayer + side }.AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent != null ? parent : SideRoot[side], false);
            r.sortingOrder = order;
            return r;
        }

        // ------------------------------------------------------------------ meshes

        class Gathered { public readonly List<Vector3> V = new(); public readonly List<Vector2> Uv = new(); public readonly List<Color> C = new(); public readonly List<int> T = new(); }
        readonly Dictionary<(Transform, Material, int), Gathered> gathered = new();

        /// <summary>Adds a surface to the mesh of everything with the same material, order and building.</summary>
        public void Surface(Material m, int order, Vector3[] v, Vector2[] uv, Color[] c, int[] t)
        {
            if (!gathered.TryGetValue((group, m, order), out var g)) gathered[(group, m, order)] = g = new Gathered();
            int n = g.V.Count;
            g.V.AddRange(v); g.Uv.AddRange(uv); g.C.AddRange(c);
            foreach (int i in t) g.T.Add(n + i);
        }

        /// <summary>Makes the meshes, once the scene is laid out.</summary>
        public void Finish()
        {
            foreach (var (key, g) in gathered)
            {
                group = key.Item1;
                Single(key.Item2, key.Item3, g.V.ToArray(), g.Uv.ToArray(), g.C.ToArray(), g.T.ToArray());
            }
            gathered.Clear();
            group = Root;
        }

        public MeshRenderer Single(Material m, int order, Vector3[] v, Vector2[] uv, Color[] c, int[] t, Vector2[] uv2 = null)
        {
            var mesh = new Mesh { indexFormat = v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = v, uv = uv, colors = c, triangles = t };
            if (uv2 != null) mesh.uv2 = uv2;
            mesh.RecalculateBounds();
            var go = new GameObject(m.name);
            go.transform.SetParent(group, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.sortingOrder = order;
            return r;
        }

        /// <summary>A four-cornered surface; heights in map pixels; uv as in a picture (v down).</summary>
        public void Quad(Material m, int order, (Vector2 p, float h, Vector2 uv)[] q, params Color[] tone)
        {
            var v = new Vector3[4]; var uv = new Vector2[4]; var c = new Color[4];
            for (int i = 0; i < 4; i++)
            {
                v[i] = LabMap.At(q[i].p, q[i].h);
                uv[i] = new Vector2(q[i].uv.x, 1 - q[i].uv.y);
                c[i] = tone.Length == 0 ? Color.white : tone[i % tone.Length];
            }
            Surface(m, order, v, uv, c, new[] { 0, 1, 2, 0, 2, 3 });
        }

        /// <summary>Flat ground covered with a tile this many map pixels wide.</summary>
        public void Tile(string tex, Rect r, float size, int order, Color? tone = null, float h = 0, int lit = 0, bool solid = false)
        {
            (Vector2, float, Vector2) P(float x, float y) => (new Vector2(x, y), h, new Vector2(x, y) / size);
            Quad(LabArt.World(tex, lit, solid), order, new[] { P(r.xMin, r.yMin), P(r.xMax, r.yMin), P(r.xMax, r.yMax), P(r.xMin, r.yMax) }, tone ?? Color.white);
        }

        /// <summary>A strip of picture along a line: its top edge on the left of the way from a to b.</summary>
        public void Strip(string tex, Vector2 a, Vector2 b, float width, float repeat, int order, float h = 0, int lit = 0)
        {
            Vector2 along = b - a, side = new Vector2(along.y, -along.x).normalized * width * .5f;
            float u = along.magnitude / repeat;
            Quad(LabArt.World(tex, lit), order, new[] { (a + side, h, new Vector2(0, 0)), (b + side, h, new Vector2(u, 0)), (b - side, h, new Vector2(u, 1)), (a - side, h, new Vector2(0, 1)) });
        }

        /// <summary>A standing face from a to b, seen from its right-hand side.</summary>
        public void Wall(string tex, Vector2 a, Vector2 b, float h0, float h1, float u0, float u1, float v0, float v1, int order, float tone = 1, string lit = null, bool solid = true, Vector2 lean = default)
        {
            var q = new[] { (a, h0, new Vector2(u0, v1)), (b, h0, new Vector2(u1, v1)), (b + lean, h1, new Vector2(u1, v0)), (a + lean, h1, new Vector2(u0, v0)) };
            Color low = new(tone * .72f, tone * .72f, tone * .72f), high = new(tone, tone, tone);
            Quad(LabArt.World(tex, 0, solid), order, q, low, low, high, high);
            if (lit != null) Quad(LabArt.World(lit, 2, false, true, true), order + 1, q);
        }

        static Vector2[] Corners(Rect r) => new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };

        /// <summary>A building as ChicagoUnity makes them: two storeys a picture, a flat roof behind a parapet.</summary>
        public LabBuilding Building(Rect r, int storeys, string face, string roof = "tar", string sides = "party", string back = "rear", params (string what, float x, float y, float size)[] on)
        {
            var b = NewBuilding(r, face, sides, back);
            group = b.Closed;
            var c = Corners(r);
            // clockwise from the north: north, east, south, west faces
            for (int i = 0; i < 4; i++)
            {
                Vector2 from = c[(i + 1) % 4], to = c[i];
                string tex = b.Faces[i];
                float tone = i == 0 ? .78f : i == 2 ? 1 : .88f, u = (to - from).magnitude / 256f;
                for (int k = 0; k < storeys; k++)
                    Wall("Ref/facades/" + tex, from, to, k * LabMap.Storey, (k + 1) * LabMap.Storey, 0, u, k == 0 ? .5f : 0, k == 0 ? 1 : .5f, Walls,
                        tone * Mathf.Lerp(.72f, 1, Mathf.Min(1, k / 1.5f)), tex == face ? "Ref/facades/" + tex + "_lit" : null);
            }
            float h = storeys * LabMap.Storey;
            Tile("Ref/roofs/" + roof, r, 256, Roofs, new Color(.95f, .95f, 1), h, 1, true);
            var inner = Corners(new Rect(r.x + 9, r.y + 9, r.width - 18, r.height - 18));
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                float u = (c[i] - c[j]).magnitude / 64f;
                Quad(LabArt.World("Ref/roofs/parapet", 1), Roofs + 1, new[] { (c[i], h + .5f, new Vector2(0, 0)), (c[j], h + .5f, new Vector2(u, 0)), (inner[j], h + .5f, new Vector2(u, 1)), (inner[i], h + .5f, new Vector2(0, 1)) });
            }
            foreach (var (what, x, y, size) in on)
                Flat("Ref/roof/" + what, new Vector2(r.x + x, r.y + y), size, Roofs + 2, h + 1, 1);
            Solid.Add(r);
            Shadow(r, h);
            group = Root;
            return b;
        }

        /// <summary>What a tall thing throws on the ground, away from the light.</summary>
        public void Shadow(Rect r, float h, float alpha = .34f)
        {
            Vector2 d = new Vector2(.55f, .835f) * Mathf.Min(h * .3f, 46);
            var p = new[] { new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMin) + d, new Vector2(r.xMax, r.yMax) + d, new Vector2(r.xMin, r.yMax) + d, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax) };
            var v = System.Array.ConvertAll(p, q => LabMap.At(q));
            var col = new Color(0, 0, .04f, alpha);
            Surface(LabArt.World("white", 2), Shade, v, new Vector2[6], new[] { col, col, col, col, col, col }, new[] { 5, 0, 1, 5, 1, 2, 5, 2, 3, 5, 3, 4 });
        }

        /// <summary>A picture lying flat at some height, part of the detailed world in every style.</summary>
        public void Flat(string tex, Vector2 at, float width, int order, float h = 0, int lit = 0, float turn = 0, Color? tone = null, bool lamps = false, bool add = false)
        {
            var t = LabArt.Texture(tex);
            Vector2 s = new Vector2(width, width * t.height / t.width) * .5f;
            float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            (Vector2, float, Vector2) P(float x, float y) => (at + new Vector2(x * s.x * cos - y * s.y * sin, x * s.x * sin + y * s.y * cos), h, new Vector2(x * .5f + .5f, y * .5f + .5f));
            Quad(LabArt.World(tex, lit, false, lamps, add), order, new[] { P(-1, -1), P(1, -1), P(1, 1), P(-1, 1) }, tone ?? Color.white);
        }

        // ------------------------------------------------------------------ props, lamps, cars, people

        /// <summary>A prop in both treatments. `width` is the painted picture's width in map pixels.</summary>
        public LabProp Prop(string painted, float width, string pixel, Vector2 at, float turn = 0, float h = 0, int? order = null)
        {
            var p = new LabProp
            {
                Painted = painted, Pixel = "Pixel/" + pixel, Turn = turn, Height = h, Pos = at, Inside = inside,
                Order = order ?? 1000 + Mathf.RoundToInt(at.y) * 2 - 1, PaintedTexel = width / LabArt.Texture(painted).width
            };
            Props.Add(p);
            return p;
        }

        /// <summary>One of the lab's own props, drawn twice by Tools/art/make_props.py at 2.2 texels a map pixel.</summary>
        public LabProp Own(string name, Vector2 at, float h = 0, int? order = null) =>
            Prop("Painted/" + name, LabArt.Texture("Painted/" + name).width / 2.2f, name, at, 0, h, order);

        public void Lamp(Vector2 at, float energy = 1.15f, float radius = 215)
        {
            Prop("Ref/props/lamp_base", 12, "lamp_base", at);
            Prop("Ref/props/lamp_head", 22, "lamp_head", at, 0, 72, Raised + 1);
            Post(at, 72);
            Halo(at, 84, 73, new Color(1, .85f, .6f, .5f));
            Halo(at, 26, 74, new Color(1, .95f, .8f, .9f));
            Light(at, radius, energy, new Color(1, .79f, .5f));
            Round.Add((at, 5));
            var r = new GameObject("Streak").AddComponent<SpriteRenderer>();
            r.transform.SetParent(Root, false);
            r.sprite = LabArt.Frame("Ref/fx/reflection", 1, 1, 0);
            r.sharedMaterial = LabArt.Sprite(false, lit: false, add: true);
            r.sortingOrder = Shade - 1;
            r.color = new Color(1, .8f, .5f, .5f);
            glows.Add((r, .5f));
            streaks.Add((r, at));
        }

        /// <summary>A thin iron post, seen only as far as it leans away from the middle of the view.</summary>
        public void Post(Vector2 p, float h)
        {
            var dark = new Color(.10f, .11f, .13f);
            foreach (var d in new[] { new Vector2(1.5f, 0), new Vector2(0, 1.5f) })
                Quad(LabArt.World("white"), 900, new[] { (p - d, 0f, Vector2.zero), (p + d, 0f, Vector2.zero), (p + d * .7f, h, Vector2.zero), (p - d * .7f, h, Vector2.zero) }, dark);
        }

        public LampLight Light(Vector2 at, float radius, float energy, Color color, bool byNight = true, float flicker = 0)
        {
            var l = new LampLight { Pos = at, Radius = radius, Energy = energy, Color = color, ByNight = byNight, Flicker = flicker, Inside = inside, Clip = room };
            Lights.All.Add(l);
            return l;
        }

        public void Halo(Vector2 at, float size, float h, Color color)
        {
            var r = new GameObject("Halo").AddComponent<SpriteRenderer>();
            r.transform.SetParent(Root, false);
            r.sprite = LabArt.Frame("Ref/fx/glow", 1, 1, 0);
            r.sharedMaterial = LabArt.Sprite(false, lit: false, add: true);
            r.sortingOrder = Glow;
            r.transform.position = LabMap.At(at, h);
            r.transform.localScale = Vector3.one * (size / 128f * LabMap.Unit);
            r.color = color;
            glows.Add((r, color.a));
        }

        public LabFigure Person(string who, Vector2 at, float degrees, bool seated = false)
        {
            var f = new LabFigure(this, who, at, degrees * Mathf.Deg2Rad) { Seated = seated, Walked = -1 };
            People.Add(f);
            return f;
        }

        public LabFigure Walker(string who, float speed, float offset, params Vector2[] route)
        {
            var f = new LabFigure(this, who, route[0], 0, route, speed, offset, 1.4f);
            People.Add(f);
            return f;
        }

        public LabCar Car(string name, Vector2 at, float degrees, float speed = 0, float span = 0, float offset = 0)
        {
            var car = new LabCar(this, name, at, degrees * Mathf.Deg2Rad, speed, span, offset) { Inside = inside };
            Cars.Add(car);
            if (speed == 0)
            {
                parked.Add((car, Solid.Count));
                Solid.Add(car.Footprint(1));
            }
            return car;
        }

        /// <summary>Every street in the lab is 184 map pixels from kerb to kerb: a car parked on each side and a lane each way.</summary>
        public const float HalfRoad = 92;
        const float HalfCar = 16.5f;

        /// <summary>A car at the kerb. `into`: the way from the kerb to the road. A larger one keeps its distance from the kerb.</summary>
        public LabCar Park(string name, Vector2 kerb, Vector2 into, float degrees)
        {
            var car = Car(name, kerb + into * (HalfCar + 4), degrees);
            car.Give = into * HalfCar;
            return car;
        }

        /// <summary>The middle of the right-hand lane, from the middle of the street: between the parked cars and the oncoming ones at every size.</summary>
        public static float Lane(float size) => 33 - 46 * (size - 1);

        /// <summary>A car driving along a street; `middle` is on the line between the two lanes.</summary>
        public LabCar Drive(string name, Vector2 middle, float degrees, float speed, float span, float offset)
        {
            Vector2 f = LabMap.Direction(degrees * Mathf.Deg2Rad), right = new(-f.y, f.x);
            var car = Car(name, middle + right * Lane(1), degrees, speed, span, offset);
            car.Give = right * (Lane(2) - Lane(1));
            return car;
        }

        /// <summary>Makes the parked cars as solid as the largest size on the screen.</summary>
        public void FitCars(float size)
        {
            foreach (var (car, i) in parked) Solid[i] = car.Footprint(size);
        }

        /// <summary>Mist or smoke over a rectangle, thinning towards its edges.</summary>
        public MeshRenderer Mist(Rect r, Color tone, float scale, float h, int order)
        {
            var m = new Material(Shader.Find("ChicagoLab/Mist")) { name = "mist" };
            m.SetColor("_Tone", tone);
            m.SetFloat("_Scale", scale);
            m.SetFloat("_Indoors", inside != null ? 1 : 0);
            float e = Mathf.Min(r.width, r.height) * .22f;
            var o = Corners(r);
            var i = Corners(new Rect(r.x + e, r.y + e, r.width - 2 * e, r.height - 2 * e));
            var v = new Vector3[8]; var c = new Color[8];
            for (int k = 0; k < 4; k++) { v[k] = LabMap.At(o[k], h); v[k + 4] = LabMap.At(i[k], h); c[k] = new Color(1, 1, 1, 0); c[k + 4] = Color.white; }
            var t = new List<int> { 4, 5, 6, 4, 6, 7 };
            for (int k = 0; k < 4; k++) { int j = (k + 1) % 4; t.AddRange(new[] { k, j, j + 4, k, j + 4, k + 4 }); }
            var mist = Single(m, order, v, new Vector2[8], c, t.ToArray());
            Fogs.Add(mist.gameObject);
            return mist;
        }

        // ------------------------------------------------------------------ style and time

        /// <summary>The props of one side in one treatment.</summary>
        public void Dress(int side, bool pixel)
        {
            foreach (var p in Props)
            {
                var r = p.Renderers[side];
                if (r == null) r = p.Renderers[side] = SideSprite(side, null, p.Pixel, p.Order);
                r.enabled = p.Inside == null || p.Inside.IsOpen[side];
                r.sprite = LabArt.Frame(pixel ? p.Pixel : p.Painted, 1, 1, 0);
                r.sharedMaterial = LabArt.Sprite(pixel, lean: p.Height > 0 ? 0 : 30);
                r.transform.localScale = Vector3.one * ((pixel ? LabMap.ArtPixel : p.PaintedTexel) * LabMap.Unit);
                // pixel art isn't turned (its pixels would tilt) and stands on one grid with its neighbours
                r.transform.localRotation = pixel ? Quaternion.identity : LabMap.Turn(p.Turn);
                Vector2 at = p.Pos;
                if (pixel) at = new Vector2(Mathf.Round(at.x / LabMap.ArtPixel), Mathf.Round(at.y / LabMap.ArtPixel)) * LabMap.ArtPixel;
                r.transform.position = LabMap.At(at, p.Height);
            }
        }

        /// <summary>Moves everything to where it is at a time; shared by both sides.</summary>
        public void Tick(float time, Vector2 focus, float dt)
        {
            foreach (var f in People) f.Tick(time);
            foreach (var c in Cars) c.Tick(time);
            foreach (var (r, a) in glows)
            {
                var c = r.color;
                c.a = a * Lights.Lamps * (Lights.Rain ? 1.15f : 1);
                r.color = c;
            }
            foreach (var p in Props)
            {
                if (!p.Canopy) continue;
                float near = (p.Pos - focus).magnitude, want = near < p.Reach ? .38f : 1;
                p.Alpha = dt <= 0 ? want : Mathf.MoveTowards(p.Alpha, want, dt * 2.5f);
                foreach (var r in p.Renderers) if (r != null) r.color = new Color(1, 1, 1, p.Alpha);
            }
        }

        /// <summary>Shows one side's people and cars in its styles.</summary>
        public void Draw(int side, Side show)
        {
            foreach (var f in People)
            {
                var b = BuildingAt(f.Pos);
                f.Draw(side, show.People, show.Steps, !HidePeople && (b == null || b.IsOpen[side]));
            }
            foreach (var c in Cars) c.Draw(side, show.Cars, LabCar.Sizes[show.Size], show.Steps, !HideCars && (c.Inside == null || c.Inside.IsOpen[side]));
        }

        /// <summary>The damp street smears each lamp's mirror image into a streak towards the viewer, as in the game.</summary>
        public void Streaks(Vector2 eye, float height)
        {
            foreach (var (r, at) in streaks)
            {
                // the lamp's image lies as far below the street as the lamp is above it
                float deep = 72 * 2.2f;
                Vector2 d = eye + (at - eye) * (height / (height + deep)) - at;
                float length = Mathf.Max(d.magnitude + 26, 30);
                Vector2 way = d.sqrMagnitude > 1 ? d.normalized : Vector2.up;
                r.transform.position = LabMap.At(at + way * (length * .5f - 8));
                r.transform.rotation = LabMap.Turn(Mathf.Atan2(way.y, way.x) - Mathf.PI / 2);
                r.transform.localScale = new Vector3(26 / 64f, length / 192f, 1) * LabMap.Unit;
            }
        }

        /// <summary>Steps out of anything solid.</summary>
        public Vector2 Clear(Vector2 p, float r)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var s in Solid)
                {
                    var near = new Vector2(Mathf.Clamp(p.x, s.xMin, s.xMax), Mathf.Clamp(p.y, s.yMin, s.yMax));
                    Vector2 d = p - near;
                    if (d.sqrMagnitude >= r * r) continue;
                    if (d.sqrMagnitude > 1e-4f) { p = near + d.normalized * r; continue; }
                    float l = p.x - s.xMin, e = s.xMax - p.x, n = p.y - s.yMin, b = s.yMax - p.y, m = Mathf.Min(Mathf.Min(l, e), Mathf.Min(n, b));
                    if (m == l) p.x = s.xMin - r; else if (m == e) p.x = s.xMax + r; else if (m == n) p.y = s.yMin - r; else p.y = s.yMax + r;
                }
                foreach (var (at, q) in Round)
                {
                    Vector2 d = p - at;
                    if (d.sqrMagnitude < (r + q) * (r + q)) p = at + (d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.down) * (r + q);
                }
            }
            return new Vector2(Mathf.Clamp(p.x, Limits.xMin, Limits.xMax), Mathf.Clamp(p.y, Limits.yMin, Limits.yMax));
        }
    }
}
