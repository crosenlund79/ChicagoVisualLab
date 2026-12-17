using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>The four ways of drawing cars, on keys 5 to 8.</summary>
    public enum CarStyle { Painted, Refined, Pixel, Hybrid }

    /// <summary>
    /// A car in any of the four treatments; parked, driving back and forth out of sight at each end, or following a road
    /// round its corners. Every treatment has the same length, width and wheels, so only the drawing changes.
    /// </summary>
    public class LabCar
    {
        const int Dirs = 32, Cols = 8;      // the pixel sheets of Tools/art/make_cars.py

        public readonly string Name;
        public readonly float Width;
        public LabBuilding Inside;
        /// <summary>Turns on the spot, radians a second (the line-up).</summary>
        public float Spin;
        /// <summary>Kept in one treatment whatever the lab is set to (the line-up).</summary>
        public CarStyle? Always;
        /// <summary>Off only to measure the cars by themselves.</summary>
        public static bool Shadows = true;
        public Vector2 Pos { get; private set; }
        public float Facing { get; private set; }

        readonly LabStage stage;
        readonly Vector2 start;
        readonly float speed, span, offset;
        readonly LampLight beam, tail;
        readonly List<(Vector2 at, float facing, float far)> road;

        class Body
        {
            public Transform View, Turned;
            public SpriteRenderer Paint, Pixels, Shadow;
            public CarStyle? Shown;
            public int Frame = -1;
        }
        readonly Body[] bodies = new Body[LabStage.Sides];

        public LabCar(LabStage stage, string name, Vector2 at, float facing, float speed, float span, float offset, List<(Vector2, float, float)> road = null)
        {
            this.stage = stage; this.speed = speed; this.span = span; this.offset = offset; this.road = road;
            Name = name;
            Width = name.StartsWith("sedan_") ? 93.96f : 80;    // the game's own sizes
            Pos = start = at;
            Facing = facing;
            if (speed <= 0) return;
            beam = stage.Light(at, 74, .85f, new Color(1, .92f, .72f));
            tail = stage.Light(at, 40, .5f, new Color(1, .2f, .12f));
        }

        /// <summary>A road through these points, its corners rounded: place, heading and distance driven.</summary>
        public static List<(Vector2, float, float)> Road(float radius, params Vector2[] p)
        {
            var road = new List<(Vector2 at, float facing, float far)>();
            void Add(Vector2 at, float facing)
            {
                float far = road.Count == 0 ? 0 : road[^1].far + (at - road[^1].at).magnitude;
                road.Add((at, facing, far));
            }
            float Heading(Vector2 d) => Mathf.Atan2(d.y, d.x);
            Add(p[0], Heading(p[1] - p[0]));
            for (int i = 1; i < p.Length - 1; i++)
            {
                Vector2 a = (p[i] - p[i - 1]).normalized, b = (p[i + 1] - p[i]).normalized;
                float from = Heading(a), turn = Mathf.DeltaAngle(from * Mathf.Rad2Deg, Heading(b) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                Vector2 side = new Vector2(-a.y, a.x) * Mathf.Sign(turn), middle = p[i] - a * radius + side * radius;
                for (int k = 0; k <= 24; k++)
                {
                    float f = from + turn * k / 24, at = f - Mathf.Sign(turn) * Mathf.PI / 2;
                    Add(middle + LabMap.Direction(at) * radius, f);
                }
            }
            Add(p[^1], Heading(p[^1] - p[^2]));
            return road;
        }

        public void Tick(float time)
        {
            if (Spin != 0) Facing = time * Spin;
            if (speed <= 0) return;
            if (road == null) Pos = start + LabMap.Direction(Facing) * (Mathf.Repeat(time * speed + offset, span) - span * .5f);
            else
            {
                float far = Mathf.Repeat(time * speed + offset, road[^1].far);
                int i = 1;
                while (i < road.Count - 1 && road[i].far < far) i++;
                var (a, b) = (road[i - 1], road[i]);
                float t = Mathf.InverseLerp(a.far, b.far, far);
                Pos = Vector2.Lerp(a.at, b.at, t);
                Facing = Mathf.LerpAngle(a.facing * Mathf.Rad2Deg, b.facing * Mathf.Rad2Deg, t) * Mathf.Deg2Rad;
            }
            Vector2 f = LabMap.Direction(Facing);
            beam.Pos = Pos + f * (Width * .5f + 105);
            beam.Along = f * 120;
            tail.Pos = Pos - f * (Width * .5f + 8);
        }

        Body Make(int side)
        {
            var b = new Body { View = new GameObject(Name).transform, Turned = new GameObject("Turned").transform };
            b.View.SetParent(stage.SideRoot[side], false);
            b.Turned.SetParent(b.View, false);
            b.Shadow = Part(side, b, "soft_shadow", Width * 1.28f, Width * .66f, new Vector2(2, 2), 3, false);
            string wheel = Name.StartsWith("sedan_") ? "Ref/cars/sedan_wheel" : "Ref/cars/wheel";
            foreach (int s in new[] { -1, 1 }) Part(side, b, wheel, Width * .17f, Width * .06f, new Vector2(Width * .27f, Width * .165f * s), 4, true);
            var t = LabArt.Texture("Ref/cars/" + Name);
            b.Paint = Part(side, b, "Ref/cars/" + Name, Width, Width * t.height / t.width, Vector2.zero, 5, true);
            b.Pixels = stage.SideSprite(side, b.View, "Pixels", 6);
            b.Pixels.sharedMaterial = LabArt.Sprite(true, keep: .38f, lean: 30);
            b.Pixels.transform.localScale = Vector3.one * (LabMap.ArtPixel * LabMap.Unit);
            return bodies[side] = b;
        }

        SpriteRenderer Part(int side, Body b, string tex, float w, float h, Vector2 pos, int order, bool lit)
        {
            var r = stage.SideSprite(side, b.Turned, tex, order);
            var t = LabArt.Texture(tex);
            r.sprite = LabArt.Frame(tex, 1, 1, 0);
            r.sharedMaterial = LabArt.Sprite(false, lit, lit ? .38f : 0, 30);
            r.transform.localPosition = LabMap.At(pos);
            r.transform.localScale = new Vector3(w / t.width, h / t.height, 1) * LabMap.Unit;
            return r;
        }

        public static string Sheet(CarStyle style, string name) =>
            style switch { CarStyle.Refined => "Refined/cars/", CarStyle.Pixel => "Pixel/cars/", CarStyle.Hybrid => "Hybrid/cars/", _ => "Ref/cars/" } + name;

        public void Draw(int side, CarStyle lab, bool visible)
        {
            var b = bodies[side] ?? Make(side);
            if (b.View.gameObject.activeSelf != visible) b.View.gameObject.SetActive(visible);
            if (!visible) return;
            var style = Always ?? lab;
            bool pixels = style is CarStyle.Pixel or CarStyle.Hybrid;
            if (style != b.Shown)
            {
                b.Shown = style;
                b.Frame = -1;
                b.Turned.gameObject.SetActive(style != CarStyle.Pixel);
                b.Pixels.enabled = pixels;
                // the hybrid keeps the original's painted body under its pixel details
                string paint = Sheet(style == CarStyle.Refined ? style : CarStyle.Painted, Name);
                var t = LabArt.Texture(paint);
                b.Paint.sprite = LabArt.Frame(paint, 1, 1, 0);
                b.Paint.transform.localScale = new Vector3(Width / t.width, Width / t.width, 1) * LabMap.Unit;
            }
            b.Shadow.enabled = Shadows;
            b.View.position = LabMap.At(Pos);
            b.Turned.localRotation = LabMap.Turn(Facing);
            if (!pixels) return;
            int n = (Mathf.RoundToInt(Facing / (Mathf.PI * 2 / Dirs)) % Dirs + Dirs) % Dirs;
            if (n == b.Frame) return;
            b.Frame = n;
            b.Pixels.sprite = LabArt.Frame(Sheet(style, Name), Cols, Dirs / Cols, n);
        }
    }
}
