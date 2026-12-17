using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>
    /// One person in any of the three styles. Where a passer-by is depends only on the time, so every style and every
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
        /// <summary>Kept in one style whatever the lab is set to (the line-up shows all three at once).</summary>
        public PeopleStyle? Always;
        /// <summary>Walks on the spot, turning: for the line-up.</summary>
        public bool OnTheSpot;

        readonly Vector2[] route;
        readonly float[] legs;
        readonly float length, offset, pause;
        readonly Transform view;
        readonly SpriteRenderer figure, shadow;
        PeopleStyle? shown;
        /// <summary>Off only to measure how figures stand out by themselves.</summary>
        public static bool Shadows = true;
        int frame = -1;

        public LabFigure(Transform parent, string who, Vector2 pos, float facing, Vector2[] route = null, float speed = 0, float offset = 0, float pause = 0)
        {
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
            view = new GameObject(who).transform;
            view.SetParent(parent, false);
            shadow = Child("Shadow", 1);
            figure = Child("Figure", 2);
        }

        SpriteRenderer Child(string name, int order)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(view, false);
            r.sortingOrder = order;
            return r;
        }

        public bool Shown { set => view.gameObject.SetActive(value); }

        public static string Sheet(PeopleStyle style, string who) =>
            style switch { PeopleStyle.Baked0 => "People0/", PeopleStyle.Pixel => "PeoplePixel/", _ => "Ref/people/" } + who;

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

        public void Draw(PeopleStyle lab)
        {
            var style = Always ?? lab;
            bool pixel = style == PeopleStyle.Pixel;
            float texel = pixel ? LabMap.ArtPixel : Texel;
            if (style != shown)
            {
                shown = style;
                frame = -1;
                figure.sharedMaterial = LabArt.Sprite(pixel, keep: .38f, lean: 52);
                figure.transform.localScale = Vector3.one * (texel * LabMap.Unit);
                // the feet sit 6.92 texels (4 art pixels) below the middle of a leaning figure's cell, and in the middle of an overhead one
                float up = style == PeopleStyle.Baked0 ? 0 : pixel ? 4 * texel : 6.92f * texel;
                figure.transform.localPosition = new Vector3(0, up * LabMap.Unit, 0);
                shadow.sharedMaterial = LabArt.Sprite(pixel, lit: false);
                string picture = pixel ? "pixel_shadow" : "soft_shadow";
                shadow.sprite = LabArt.Frame(picture, 1, 1, 0);
                Vector2 size = new Vector2(38, 25) * (pixel ? .72f : 1);
                shadow.transform.localScale = pixel ? Vector3.one * (texel * LabMap.Unit) : new Vector3(size.x / 64f, size.y / 64f, 1) * LabMap.Unit;
                shadow.transform.localPosition = LabMap.At(Away * (pixel ? 4.4f : 5.4f));
                shadow.transform.localRotation = pixel ? Quaternion.identity : LabMap.Turn(Mathf.Atan2(Away.y, Away.x));
            }
            int d = (Mathf.RoundToInt(Facing / (Mathf.PI / 8)) % Dirs + Dirs) % Dirs;
            int col = Seated ? 9 : Walked >= 0 && (route != null || OnTheSpot || Speed > 8) ? 1 + (int)(Walked / Cycle * 8) % 8 : 0;
            if (d * Poses + col != frame)
            {
                frame = d * Poses + col;
                figure.sprite = LabArt.Frame(Sheet(style, Who), Poses, Dirs, frame);
            }
            view.position = LabMap.At(Pos);
            shadow.enabled = Shadows;
            // whoever stands further south is nearer the viewer
            int order = 1000 + Mathf.RoundToInt(Pos.y) * 2;
            if (figure.sortingOrder != order) { figure.sortingOrder = order; shadow.sortingOrder = 1; }
        }

        public static readonly IReadOnlyList<string> Cast = new[] { "mercer", "cop", "gent_a", "lady_a" };
    }
}
