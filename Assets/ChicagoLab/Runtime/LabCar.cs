using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>The four ways of drawing cars, on keys 5 to 8.</summary>
    public enum CarStyle { Painted, Refined, Pixel, Hybrid }

    /// <summary>
    /// A car in any of the four treatments and nine sizes; parked, driving back and forth out of sight at each end, or
    /// following a road round its corners. Every treatment has the same length, width and wheels, so only the drawing changes.
    /// Each side of the screen may show it in another size, so where it stands is worked out for each.
    /// </summary>
    public class LabCar
    {
        const int Dirs = 64, Cols = 8;      // the pixel sheets of Tools/art/make_cars.py
        const int OldDirs = 32;             // what v0.2 had, and all it did
        const float RearAxle = 22.5f;       // behind the middle of the car, as in the game's driving model

        /// <summary>On key 9. 1 is the lab's size so far; ChicagoUnity's cars (U005) are 1.5.</summary>
        public static readonly float[] Sizes = { 1, 1.1f, 1.2f, 1.3f, 1.4f, 1.5f, 1.6f, 1.7f, 1.8f };
        public const float GameSize = 1.5f;

        public readonly string Name;
        /// <summary>Length of the painted picture at 100 %, map pixels.</summary>
        public readonly float Width;
        /// <summary>How far it moves for each 100 % of extra size: away from its kerb, or towards the middle of the road.</summary>
        public Vector2 Give;
        public LabBuilding Inside;
        /// <summary>Turns on the spot, radians a second (the line-up).</summary>
        public float Spin;
        /// <summary>Kept in one treatment, or one size, whatever the lab is set to (the line-up).</summary>
        public CarStyle? Always;
        public float? AlwaysSize;
        /// <summary>Off only to measure the cars by themselves.</summary>
        public static bool Shadows = true;

        readonly LabStage stage;
        readonly Vector2 start;
        readonly float heading, speed, span, offset;
        readonly LampLight beam, tail;
        readonly Func<float, List<(Vector2 at, float facing, float far)>> road;
        readonly Dictionary<float, List<(Vector2 at, float facing, float far)>> roads = new();
        float time;

        class Body
        {
            public Transform View, Turned;
            public SpriteRenderer Paint, Pixels, Shadow;
            public CarStyle? Shown;
            public float Size;
            public int Frame = -1;
        }
        readonly Body[] bodies = new Body[LabStage.Sides];

        /// <param name="road">The way it drives at a given size, from `Road`; larger cars keep nearer the middle of the street.</param>
        public LabCar(LabStage stage, string name, Vector2 at, float facing, float speed, float span, float offset, Func<float, List<(Vector2, float, float)>> road = null)
        {
            this.stage = stage; this.speed = speed; this.span = span; this.offset = offset; this.road = road;
            Name = name;
            Width = name.StartsWith("sedan_") ? 93.96f : 80;    // ChicagoUnity's data before its Widening.VehicleScale of 1.5
            start = at;
            heading = facing;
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

        List<(Vector2 at, float facing, float far)> RoadFor(float size) => roads.TryGetValue(size, out var r) ? r : roads[size] = road(size);

        public void Tick(float now) => time = now;

        /// <summary>Where a car of this size is now, and which way it faces.</summary>
        public (Vector2 at, float facing) Where(float size)
        {
            if (Spin != 0) return (start + Give * (size - 1), time * Spin);
            if (road == null)
            {
                Vector2 at = start + Give * (size - 1);
                if (speed > 0) at += LabMap.Direction(heading) * (Mathf.Repeat(time * speed + offset, span) - span * .5f);
                return (at, heading);
            }
            var way = RoadFor(size);
            float lap = RoadFor(1)[^1].far, far = Mathf.Repeat(time * speed + offset - RearAxle, lap) * way[^1].far / lap;
            int i = 1;
            while (i < way.Count - 1 && way[i].far < far) i++;
            var (a, b) = (way[i - 1], way[i]);
            float t = Mathf.InverseLerp(a.far, b.far, far), facing = Mathf.LerpAngle(a.facing * Mathf.Rad2Deg, b.facing * Mathf.Rad2Deg, t) * Mathf.Deg2Rad;
            // the rear wheels keep to the line and the nose swings out, as a car's does; turned about its middle it would slide
            return (Vector2.Lerp(a.at, b.at, t) + LabMap.Direction(facing) * (RearAxle * size), facing);
        }

        /// <summary>What a parked car keeps Danny out of.</summary>
        public Rect Footprint(float size)
        {
            float s = AlwaysSize ?? size, w = Width * s;
            bool across = Mathf.Abs(Mathf.Cos(heading)) > .7f;
            Vector2 box = across ? new Vector2(w - 6, w * .40f) : new Vector2(w * .40f, w - 6);
            return new Rect(Where(s).at - box / 2, box);
        }

        Body Make(int side)
        {
            var b = new Body { View = new GameObject(Name).transform, Turned = new GameObject("Turned").transform };
            b.View.SetParent(stage.SideRoot[side], false);
            b.Turned.SetParent(b.View, false);
            b.Shadow = Part(side, b.View, "soft_shadow", Width * 1.28f, Width * .66f, Vector2.zero, 3, false);
            string wheel = Name.StartsWith("sedan_") ? "Ref/cars/sedan_wheel" : "Ref/cars/wheel";
            foreach (int s in new[] { -1, 1 }) Part(side, b.Turned, wheel, Width * .17f, Width * .06f, new Vector2(Width * .27f, Width * .165f * s), 4, true);
            var t = LabArt.Texture("Ref/cars/" + Name);
            b.Paint = Part(side, b.Turned, "Ref/cars/" + Name, Width, Width * t.height / t.width, Vector2.zero, 5, true);
            b.Pixels = stage.SideSprite(side, b.View, "Pixels", 6);
            b.Pixels.sharedMaterial = LabArt.Sprite(true, keep: .38f, lean: 30);
            b.Pixels.transform.localScale = Vector3.one * (LabMap.ArtPixel * LabMap.Unit);
            return bodies[side] = b;
        }

        SpriteRenderer Part(int side, Transform parent, string tex, float w, float h, Vector2 pos, int order, bool lit)
        {
            var r = stage.SideSprite(side, parent, tex, order);
            var t = LabArt.Texture(tex);
            r.sprite = LabArt.Frame(tex, 1, 1, 0);
            r.sharedMaterial = LabArt.Sprite(false, lit, lit ? .38f : 0, 30);
            r.transform.localPosition = LabMap.At(pos);
            r.transform.localScale = new Vector3(w / t.width, h / t.height, 1) * LabMap.Unit;
            return r;
        }

        /// <summary>The picture of a car. Painted ones are enlarged; pixel ones are drawn again for each size, on the same pixel grid as everything else.</summary>
        public static string Sheet(CarStyle style, string name, float size = 1) => style switch
        {
            CarStyle.Refined => "Refined/cars/" + name,
            CarStyle.Pixel or CarStyle.Hybrid => $"{style}/cars/{name}" + (size == 1 ? "" : $"_{Mathf.RoundToInt(size * 100)}"),
            _ => "Ref/cars/" + name
        };

        /// <param name="steps">Turns as v0.2 did: pixel art jumps from one of 32 drawings to the next.</param>
        public void Draw(int side, CarStyle lab, float labSize, bool steps, bool visible)
        {
            var b = bodies[side] ?? Make(side);
            if (b.View.gameObject.activeSelf != visible) b.View.gameObject.SetActive(visible);
            float size = AlwaysSize ?? labSize;
            var (at, facing) = Where(size);
            if (beam != null)
            {
                // each side's light is worked out right after its cars are placed
                Vector2 f = LabMap.Direction(facing);
                beam.Pos = at + f * (Width * size * .5f + 105);
                beam.Along = f * 120;
                tail.Pos = at - f * (Width * size * .5f + 8);
            }
            if (!visible) return;
            var style = Always ?? lab;
            bool pixels = style is CarStyle.Pixel or CarStyle.Hybrid;
            if (style != b.Shown || size != b.Size)
            {
                b.Shown = style;
                b.Size = size;
                b.Frame = -1;
                b.Turned.gameObject.SetActive(style != CarStyle.Pixel);
                b.Turned.localScale = Vector3.one * size;
                b.Pixels.enabled = pixels;
                // the hybrid keeps the original's painted body under its pixel details
                string paint = Sheet(style == CarStyle.Refined ? style : CarStyle.Painted, Name);
                var t = LabArt.Texture(paint);
                b.Paint.sprite = LabArt.Frame(paint, 1, 1, 0);
                b.Paint.transform.localScale = new Vector3(Width / t.width, Width / t.width, 1) * LabMap.Unit;
                // the pixel car's own shadow is drawn with it
                var soft = b.Shadow.sprite.rect;
                b.Shadow.transform.localScale = new Vector3(Width * 1.28f / soft.width, Width * .66f / soft.height, 1) * (size * LabMap.Unit);
                b.Shadow.transform.localPosition = LabMap.At(new Vector2(2, 2) * size);
            }
            b.Shadow.enabled = Shadows && style != CarStyle.Pixel;
            b.View.position = LabMap.At(at);
            b.Turned.localRotation = b.Shadow.transform.localRotation = LabMap.Turn(facing);
            if (!pixels) return;
            int n;
            float rest = 0;
            if (steps) n = LabTurn.Nearest(facing, OldDirs, -1, out _) * (Dirs / OldDirs);
            else n = LabTurn.Nearest(facing, Dirs, b.Frame, out rest);
            // what the nearest drawing is short of the true heading, the picture is turned by. Without this the car stands
            // still for 11 degrees and then jumps, and a hybrid's details slide about on a body that turns freely
            b.Pixels.transform.localRotation = LabMap.Turn(rest);
            if (n == b.Frame) return;
            b.Frame = n;
            b.Pixels.sprite = LabArt.Frame(Sheet(style, Name, size), Cols, Dirs / Cols, n);
        }
    }
}
