using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>
    /// One person in any of the four styles. Where a passer-by is depends only on the time, so every style and every
    /// screenshot shows the same people in the same places.
    /// </summary>
    public class LabFigure
    {
        const int Poses = 10, Dirs = 16;
        const float Texel = 91f / 128f * .9f, Cycle = 96f;   // the game's figure scale and its walk's stride
        static readonly Vector2 Away = new Vector2(.55f, .835f).normalized;

        public readonly string Who;
        public Vector2 Pos;
        public float Facing, Walked, Speed;
        public bool Seated;
        /// <summary>Kept in one style whatever the lab is set to (the line-up shows all four at once).</summary>
        public PeopleStyle? Always;
        /// <summary>Walks on the spot, turning: for the line-up.</summary>
        public bool OnTheSpot;

        readonly Vector2[] route;
        readonly float[] legs;
        readonly float length, offset, pause;
        readonly LabStage stage;

        /// <summary>The figure as one side of the screen shows it.</summary>
        class Body
        {
            public Transform View;
            public SpriteRenderer Figure, Shadow;
            public PeopleStyle? Shown;
            public int Frame = -1;
        }
        readonly Body[] bodies = new Body[LabStage.Sides];

        /// <summary>Off only to measure how figures stand out by themselves.</summary>
        public static bool Shadows = true;

        public LabFigure(LabStage stage, string who, Vector2 pos, float facing, Vector2[] route = null, float speed = 0, float offset = 0, float pause = 0)
        {
            this.stage = stage;
            Who = who;
            Pos = pos;
            Facing = facing;
            Speed = speed;
            this.route = route;
            this.offset = offset;
            this.pause = pause;
            if (route != null)
            {
                legs = new float[route.Length];
                for (int i = 0; i < route.Length; i++) length += legs[i] = (route[(i + 1) % route.Length] - route[i]).magnitude;
            }
        }

        public static string Sheet(PeopleStyle style, string who) =>
            style switch { PeopleStyle.Painted0 => "People0/", PeopleStyle.Pixel10 => "PeoplePixel/", PeopleStyle.Pixel0 => "PeoplePixel0/", _ => "Ref/people/" } + who;

        /// <summary>Walks the route, or turns on the spot.</summary>
        public void Tick(float time)
        {
            if (OnTheSpot)
            {
                Walked = (time + offset) * 88f;
                Facing = Mathf.Floor((time + offset) / 1.1f) * Mathf.PI / 8;
                return;
            }
            if (route == null) return;
            // a moment's rest at each corner of the route
            float lap = length / Speed + pause * route.Length, t = Mathf.Repeat(time + offset, lap);
            for (int i = 0; i < route.Length; i++)
            {
                float walk = legs[i] / Speed;
                if (t < walk || i == route.Length - 1 && t < walk + .001f)
                {
                    Vector2 d = route[(i + 1) % route.Length] - route[i];
                    Pos = Vector2.Lerp(route[i], route[(i + 1) % route.Length], t / walk);
                    Facing = Mathf.Atan2(d.y, d.x);
                    Walked = t * Speed;
                    return;
                }
                t -= walk;
                if (t < pause)
                {
                    Vector2 d = route[(i + 1) % route.Length] - route[i];
                    Pos = route[(i + 1) % route.Length];
                    Facing = Mathf.Atan2(d.y, d.x) + Mathf.Sin(t / pause * Mathf.PI * 2) * .7f;
                    Walked = -1;
                    return;
                }
                t -= pause;
            }
        }

        Body Make(int side)
        {
            var v = new GameObject(Who).transform;
            v.SetParent(stage.SideRoot[side], false);
            return bodies[side] = new Body { View = v, Shadow = stage.SideSprite(side, v, "Shadow", 1), Figure = stage.SideSprite(side, v, "Figure", 2) };
        }

        public void Draw(int side, PeopleStyle lab, bool steps, bool visible)
        {
            var b = bodies[side] ?? Make(side);
            if (b.View.gameObject.activeSelf != visible) b.View.gameObject.SetActive(visible);
            if (!visible) return;
            var style = Always ?? lab;
            bool pixel = style is PeopleStyle.Pixel10 or PeopleStyle.Pixel0, overhead = style is PeopleStyle.Painted0 or PeopleStyle.Pixel0;
            float texel = pixel ? LabMap.ArtPixel : Texel;
            if (style != b.Shown)
            {
                b.Shown = style;
                b.Frame = -1;
                b.Figure.sharedMaterial = LabArt.Sprite(pixel, keep: .38f, lean: 52);
                b.Figure.transform.localScale = Vector3.one * (texel * LabMap.Unit);
                // the feet sit 6.92 texels (4 art pixels) below the middle of a leaning figure's cell, and in the middle of an overhead one
                float up = overhead ? 0 : pixel ? 4 * texel : 6.92f * texel;
                b.Figure.transform.localPosition = new Vector3(0, up * LabMap.Unit, 0);
                b.Shadow.sharedMaterial = LabArt.Sprite(pixel, lit: false);
                b.Shadow.sprite = LabArt.Frame(pixel ? "pixel_shadow" : "soft_shadow", 1, 1, 0);
                b.Shadow.transform.localScale = pixel ? Vector3.one * (texel * LabMap.Unit) : new Vector3(38 / 64f, 25 / 64f, 1) * LabMap.Unit;
                b.Shadow.transform.localPosition = LabMap.At(Away * (pixel ? 4.4f : 5.4f));
                b.Shadow.transform.localRotation = pixel ? Quaternion.identity : LabMap.Turn(Mathf.Atan2(Away.y, Away.x));
            }
            int d = LabTurn.Nearest(Facing, Dirs, -1, out float rest);
            // a painted figure seen from straight above may be turned freely; a leaning one would tip over, and pixel art would tilt by up to 11 degrees
            b.Figure.transform.localRotation = style == PeopleStyle.Painted0 && !steps ? LabMap.Turn(rest) : Quaternion.identity;
            int col = Seated ? 9 : Walked >= 0 && (route != null || OnTheSpot || Speed > 8) ? 1 + (int)(Walked / Cycle * 8) % 8 : 0;
            if (d * Poses + col != b.Frame)
            {
                b.Frame = d * Poses + col;
                b.Figure.sprite = LabArt.Frame(Sheet(style, Who), Poses, Dirs, b.Frame);
            }
            b.View.position = LabMap.At(Pos);
            b.Shadow.enabled = Shadows;
            // whoever stands further south is nearer the viewer
            b.Figure.sortingOrder = 1000 + Mathf.RoundToInt(Pos.y) * 2;
        }

        public static readonly IReadOnlyList<string> Cast = new[] { "mercer", "cop", "gent_a", "lady_a" };
    }
}
