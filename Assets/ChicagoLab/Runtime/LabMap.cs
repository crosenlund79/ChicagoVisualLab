using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>ChicagoUnity's map space (pixels, y south) and the same camera: 720 map pixels high at zoom 1, the eye 950 up.</summary>
    public static class LabMap
    {
        public const float Unit = 1f / 32f, EyeHeight = 950f, ViewHeight = 720f, FootZoom = 1.2f, Storey = 44f;
        /// <summary>One pixel-art pixel in map pixels: exactly 2 screen pixels at 1080p and the on-foot zoom.</summary>
        public const float ArtPixel = 600f / 540f;

        public static Vector3 At(Vector2 p, float height = 0) => new(p.x * Unit, -p.y * Unit, -height * Unit);
        public static Quaternion Turn(float radians) => Quaternion.Euler(0, 0, -radians * Mathf.Rad2Deg);
        public static Vector2 Direction(float radians) => new(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    /// <summary>
    /// For anything that turns but is drawn from a limited number of baked directions. Only choosing the nearest drawing makes
    /// it stand still and then jump; turning that drawing by the few degrees it is short of keeps it moving evenly.
    /// </summary>
    public static class LabTurn
    {
        /// <summary>The baked direction to show, and `rest`, the radians to turn it by. `current` (or -1) is kept until another is
        /// clearly nearer, so that a heading trembling between two directions doesn't make the picture flicker.</summary>
        public static int Nearest(float facing, int dirs, int current, out float rest)
        {
            float step = 360f / dirs, at = facing * Mathf.Rad2Deg;
            int n = current;
            if (n < 0 || Mathf.Abs(Mathf.DeltaAngle(n * step, at)) > step * .55f) n = (Mathf.RoundToInt(at / step) % dirs + dirs) % dirs;
            rest = Mathf.DeltaAngle(n * step, at) * Mathf.Deg2Rad;
            return n;
        }
    }
}
