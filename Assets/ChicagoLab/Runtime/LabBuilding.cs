using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>
    /// A building in two forms: closed, as the street sees it, and opened, with the roof and everything above the cut gone.
    /// Each side of the screen shows one or the other; nothing in the world changes.
    /// </summary>
    public class LabBuilding
    {
        public Rect Area;
        /// <summary>The facade pictures, north, east, south and west.</summary>
        public string[] Faces;
        /// <summary>How many map pixels one facade picture covers.</summary>
        public float Wide = 256, Tall = LabMap.Storey * 2;
        public Transform Closed, Open;      // Open is null where nobody has furnished the inside
        public readonly bool[] IsOpen = new bool[LabStage.Sides];
        /// <summary>The light in its rooms without their lamps.</summary>
        public Color Night = new(.34f, .31f, .38f);
        public readonly List<Vector2> Doors = new();

        public bool Holds(Vector2 p, float margin = 0) =>
            p.x > Area.xMin - margin && p.x < Area.xMax + margin && p.y > Area.yMin - margin && p.y < Area.yMax + margin;

        /// <summary>Somebody inside, or on the doorstep, gets to see in.</summary>
        public bool Near(Vector2 p) => Holds(p) || Doors.Any(d => (d - p).sqrMagnitude < 30 * 30);

        Renderer[] closed, open;

        /// <summary>Closed and opened parts go to the layers of the sides that show them.</summary>
        public void Sort(int sides)
        {
            if (Open == null) return;
            closed ??= Closed.GetComponentsInChildren<Renderer>(true);
            open ??= Open.GetComponentsInChildren<Renderer>(true);
            bool left = IsOpen[0], right = sides > 1 ? IsOpen[1] : left;
            Put(closed, !left, !right);
            Put(open, left, right);
        }

        static void Put(Renderer[] parts, bool left, bool right)
        {
            int layer = left && right ? 0 : left ? LabStage.FirstLayer : LabStage.FirstLayer + 1;
            foreach (var r in parts)
            {
                r.enabled = left || right;
                r.gameObject.layer = layer;
            }
        }
    }

    public partial class LabStage
    {
        /// <summary>Walls are cut at this height: over a table, under an eye.</summary>
        public const float Cut = 24, Thick = 8;

        static readonly Color Wood = new(.30f, .17f, .11f), Brass = new(.62f, .46f, .2f), Section = new(.30f, .24f, .22f), Rim = new(.58f, .50f, .44f);
        Color paper = new(.36f, .13f, .14f);

        LabBuilding NewBuilding(Rect r, string face, string sides, string back)
        {
            var closed = new GameObject("Closed " + face).transform;
            closed.SetParent(Root, false);
            var b = new LabBuilding { Area = r, Faces = new[] { back, sides, face, sides }, Closed = closed };
            Buildings.Add(b);
            return b;
        }

        /// <summary>A building whose closed form is drawn by the caller.</summary>
        public LabBuilding Shell(Rect area, string faces, Action closed)
        {
            var b = NewBuilding(area, faces, faces, faces);
            group = b.Closed;
            closed();
            Solid.Add(area);
            group = Root;
            return b;
        }

        public LabBuilding BuildingAt(Vector2 p)
        {
            foreach (var b in Buildings) if (b.Open != null && b.Holds(p)) return b;
            return null;
        }

        /// <summary>Which buildings each side sees into: all of them cut away, or only the one Danny is in.</summary>
        public void Open(bool[] cut, int sides, Vector2? danny, bool always = false)
        {
            foreach (var b in Buildings)
            {
                if (b.Open == null) continue;
                bool changed = always;
                for (int i = 0; i < sides; i++)
                {
                    bool want = cut[i] || danny != null && b.Near(danny.Value);
                    changed |= want != b.IsOpen[i];
                    b.IsOpen[i] = want;
                }
                if (!changed) continue;
                b.Sort(sides);
                foreach (var p in Props)
                    for (int i = 0; i < sides; i++)
                        if (p.Inside == b && p.Renderers[i] != null) p.Renderers[i].enabled = b.IsOpen[i];
            }
        }

        // ------------------------------------------------------------------ the inside

        /// <summary>
        /// Gives a building an inside: floor, walls cut off at table height, doorways, and whatever `furnish` puts there.
        /// Doors: the side of the house (N, E, S, W), where along it on the map, and how wide.
        /// </summary>
        public LabBuilding Furnish(LabBuilding b, string floor, Color wallpaper, (char side, float at, float width)[] doors, Action<Rect> furnish)
        {
            b.Open = new GameObject("Open " + b.Faces[2]).transform;
            b.Open.SetParent(Root, false);
            group = b.Open;
            inside = b;
            paper = wallpaper;
            var a = b.Area;
            var inner = room = new Rect(a.x + Thick, a.y + Thick, a.width - 2 * Thick, a.height - 2 * Thick);
            Solid.Remove(a);
            // the whole footprint has a floor, so the doorways are not holes
            Tile("Ref/interiors/" + floor, a, 128, Ground + 4);
            Shadow(a, Cut);
            for (int i = 0; i < 4; i++)
            {
                bool flat = i % 2 == 0;
                float from = flat ? a.xMin : inner.yMin, to = flat ? a.xMax : inner.yMax;
                float line = i switch { 0 => a.yMin, 1 => inner.xMax, 2 => inner.yMax, _ => a.xMin };
                foreach (var (_, at, width) in doors.Where(d => d.side == "NESW"[i]).OrderBy(d => d.at))
                {
                    Run(b, i, from, at - width / 2, line);
                    Doorway(b, i, at, width, line);
                    from = at + width / 2;
                }
                Run(b, i, from, to, line);
            }
            furnish(inner);
            inside = null;
            room = default;
            group = Root;
            return b;
        }

        /// <summary>A stretch of outer wall.</summary>
        void Run(LabBuilding b, int side, float from, float to, float line)
        {
            if (to - from < .5f) return;
            Block(side % 2 == 0 ? Rect.MinMaxRect(from, line, to, line + Thick) : Rect.MinMaxRect(line, from, line + Thick, to), b, side);
        }

        void Doorway(LabBuilding b, int side, float at, float width, float line)
        {
            bool flat = side % 2 == 0;
            Vector2 middle = flat ? new Vector2(at, line + Thick / 2) : new Vector2(line + Thick / 2, at);
            Vector2 along = flat ? Vector2.right : Vector2.up, inward = side switch { 0 => Vector2.up, 1 => Vector2.left, 2 => Vector2.down, _ => Vector2.right };
            b.Doors.Add(middle - inward * 12);
            Rect Bar(Vector2 c, Vector2 half) => Rect.MinMaxRect(c.x - half.x, c.y - half.y, c.x + half.x, c.y + half.y);
            Vector2 Half(float l, float w) => flat ? new Vector2(l, w) : new Vector2(w, l);
            Tile("white", Bar(middle, Half(width / 2, Thick / 2)), 64, Ground + 5, new Color(.27f, .2f, .15f));
            // a mat outside shows where the doors are, whether the house is open or not
            group = Root;
            Tile("white", Bar(middle - inward * 11, Half(width * .42f, 5.5f)), 64, Detail + 5, new Color(.16f, .13f, .11f));
            Tile("white", Bar(middle - inward * 11, Half(width * .42f - 1.5f, 4)), 64, Detail + 6, new Color(.30f, .24f, .17f));
            group = b.Open;
            // the leaves stand open against the wall inside; a wide gateway has none
            if (width > 60 || side == 3) return;      // and a door between two houses belongs to the one to its west
            int leaves = width > 38 ? 2 : 1;
            for (int k = 0; k < leaves; k++)
            {
                float s = k == 0 ? -1 : 1, l = width / leaves * .92f;
                Vector2 hinge = middle + along * (s * (width / 2 + 1)) + inward * (Thick / 2);
                var leaf = Rect.MinMaxRect(Mathf.Min(hinge.x, hinge.x + inward.x * l) - (flat ? 1.2f : 0), Mathf.Min(hinge.y, hinge.y + inward.y * l) - (flat ? 0 : 1.2f),
                    Mathf.Max(hinge.x, hinge.x + inward.x * l) + (flat ? 1.2f : 0), Mathf.Max(hinge.y, hinge.y + inward.y * l) + (flat ? 0 : 1.2f));
                Slab(leaf, Cut - 2, new Color(.42f, .25f, .14f), new Color(.55f, .35f, .2f));
            }
        }

        /// <summary>A plain box: four faces and a top.</summary>
        void Slab(Rect r, float h, Color face, Color top)
        {
            var c = Corners(r);
            float[] tone = { .62f, .8f, 1, .9f };
            for (int i = 0; i < 4; i++) Panel(c[i], c[(i + 1) % 4], 0, h, face * (tone[i] * .75f), face * tone[i]);
            Tile("white", r, 64, Walls + 5, top, h, 0, true);
        }

        /// <summary>A wall between two rooms, with gaps to walk through (places along it on the map, each 30 wide).</summary>
        public void Partition(Vector2 a, Vector2 b, params float[] gaps)
        {
            bool flat = Mathf.Abs(a.y - b.y) < .1f;
            float from = flat ? Mathf.Min(a.x, b.x) : Mathf.Min(a.y, b.y), to = flat ? Mathf.Max(a.x, b.x) : Mathf.Max(a.y, b.y);
            void Part(float x0, float x1)
            {
                if (x1 - x0 < 1) return;
                Block(flat ? Rect.MinMaxRect(x0, a.y - 3, x1, a.y + 3) : Rect.MinMaxRect(a.x - 3, x0, a.x + 3, x1), null, -1);
            }
            foreach (float g in gaps.OrderBy(g => g)) { Part(from, g - 15); from = g + 15; }
            Part(from, to);
        }

        /// <summary>A piece of wall, cut off: brick outside, panelling and paper inside, the section dark.</summary>
        public void Block(Rect r, LabBuilding b = null, int outer = -1)
        {
            Solid.Add(r);
            var c = Corners(r);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = c[i], q = c[(i + 1) % 4];       // the north, east, south and west faces
                if (i == outer)
                {
                    var a = b.Area;
                    float U(Vector2 v) => i switch { 0 => a.xMax - v.x, 1 => a.yMax - v.y, 2 => v.x - a.xMin, _ => v.y - a.yMin } / b.Wide;
                    Wall(b.Faces[i].Contains("/") ? b.Faces[i] : "Ref/facades/" + b.Faces[i], q, p, 0, Cut, U(q), U(p), 1 - Cut / b.Tall, 1, Walls, i == 0 ? .72f : i == 2 ? .95f : .84f);
                    continue;
                }
                float tone = i switch { 0 => .7f, 2 => 1, _ => .85f };
                if ((q - p).magnitude < Thick + .5f) { Panel(p, q, 0, Cut, Wood * (tone * .9f), Wood * (tone * 1.5f)); continue; }
                Panel(p, q, 0, 9, Wood * tone, Wood * (tone * 1.25f));
                Panel(p, q, 9, 10.5f, Brass * tone, Brass * tone);
                Panel(p, q, 10.5f, Cut, paper * tone, paper * (tone * 1.1f));
            }
            Tile("white", r, 64, Walls + 5, Rim, Cut, 0, true);
            Tile("white", new Rect(r.x + 1.3f, r.y + 1.3f, r.width - 2.6f, r.height - 2.6f), 64, Walls + 6, Section, Cut + .3f, 0, true);
        }

        public void Panel(Vector2 a, Vector2 b, float h0, float h1, Color low, Color high)
        {
            low.a = high.a = 1;
            Quad(LabArt.World("white", 0, true), Walls, new[] { (a, h0, Vector2.zero), (b, h0, Vector2.zero), (b, h1, Vector2.zero), (a, h1, Vector2.zero) }, low, low, high, high);
        }

        /// <summary>A piece of furniture from the game, facing the viewer (0) or turned by quarters; solid unless told otherwise.</summary>
        public LabProp Piece(string name, float width, Vector2 at, int turn = 0, bool solid = true, int? order = null)
        {
            turn = (turn % 360 + 360) % 360;
            if (turn == 180 && !LabArt.Has("Pixel/" + name + "_180")) turn = 0;     // round things look the same both ways
            var p = Prop("Ref/interiors/" + name, width, name + (turn == 0 ? "" : "_" + turn), at, turn * Mathf.Deg2Rad, 0, order);
            if (!solid) return p;
            var t = LabArt.Texture("Ref/interiors/" + name);
            Vector2 s = new Vector2(width, width * t.height / t.width) * .86f;
            if (turn % 180 == 90) s = new Vector2(s.y, s.x);
            Solid.Add(new Rect(at - s / 2, s));
            return p;
        }
    }
}
