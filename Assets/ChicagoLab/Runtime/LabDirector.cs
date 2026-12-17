using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago.Lab
{
    /// <summary>What the lab compares, on the number keys.</summary>
    public enum Look { Current, Overhead, PixelPeople, Hybrid }

    /// <summary>Runs one exhibit: Danny, the camera, the switches and the key list.</summary>
    public class LabDirector : MonoBehaviour
    {
        public Exhibit exhibit;

        static Look look = Look.Current;
        static Hour hour = Hour.Night;
        static bool fog = true, help = true;
        static readonly string[] Looks = { "Current art", "Overhead figures (0°)", "Pixel people", "Hybrid: pixel people and props" };
        static readonly string[] Exhibits = { "Line-up", "Street", "Speakeasy", "Cemetery" };

        public LabStage Stage { get; private set; }
        public Camera View { get; private set; }
        public Vector2 Eye;
        public float Zoom = LabMap.FootZoom, Clock;
        public bool Manual;         // the screenshot and benchmark runs drive everything themselves

        LabFigure danny;
        GUIStyle text, title;
        float frames, frameTime, shownFps;

        public Look Look { get => look; set { look = value; Stage?.Dress(look == Look.Hybrid); } }
        public Hour Hour { get => hour; set { hour = value; Stage.Lights.Hour = value; } }
        public bool Fog { get => fog; set { fog = value; var f = Stage.Root.Find("Fog"); if (f != null) f.gameObject.SetActive(value); } }
        public static PeopleStyle People(Look l) => l switch { Look.Current => PeopleStyle.Baked10, Look.Overhead => PeopleStyle.Baked0, _ => PeopleStyle.Pixel };
        public LabFigure Danny => danny;

        void Awake()
        {
            Application.targetFrameRate = -1;
            View = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = Color.black;
            // the same view as the game's, so heights lean the same way: 720 map pixels across from 950 up at zoom 1
            View.fieldOfView = 2 * Mathf.Atan(LabMap.ViewHeight / 2 / LabMap.EyeHeight) * Mathf.Rad2Deg;
            View.nearClipPlane = 2;
            View.farClipPlane = 80;
            Show(exhibit);
            if (GetComponent<LabCapture>() == null) gameObject.AddComponent<LabCapture>();
        }

        public void Show(Exhibit e)
        {
            exhibit = e;
            if (Stage != null)
            {
                Stage.Lights.Dispose();
                DestroyImmediate(Stage.Root.gameObject);
            }
            Stage = LabScenes.Build(e, new GameObject(e.ToString()).transform);
            danny = null;
            if (e != Exhibit.LineUp)
            {
                danny = new LabFigure(Stage.Root, "mercer", Stage.Start, Stage.StartFacing) { Walked = -1 };
                Stage.People.Add(danny);
            }
            Eye = e == Exhibit.LineUp ? Stage.Shots[0].at : Stage.Start;
            Look = look; Hour = hour; Fog = fog;
        }

        void Update()
        {
            if (Manual) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            Clock += dt;
            frames++; frameTime += Time.unscaledDeltaTime;
            if (frameTime > .5f) { shownFps = frames / frameTime; frames = frameTime = 0; }
            Keys(dt);
            if (danny != null) Eye = Vector2.Lerp(Eye, danny.Pos, 1 - Mathf.Exp(-9 * dt));
            Step(dt);
        }

        void Keys(float dt)
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame) Look = Look.Current;
            if (k.digit2Key.wasPressedThisFrame) Look = Look.Overhead;
            if (k.digit3Key.wasPressedThisFrame) Look = Look.PixelPeople;
            if (k.digit4Key.wasPressedThisFrame) Look = Look.Hybrid;
            if (k.lKey.wasPressedThisFrame) Hour = (Hour)(((int)hour + 1) % 3);
            if (k.fKey.wasPressedThisFrame) Fog = !fog;
            if (k.pKey.wasPressedThisFrame) Stage.Lights.PixelLight = !Stage.Lights.PixelLight;
            if (k.hKey.wasPressedThisFrame) help = !help;
            if (k.tabKey.wasPressedThisFrame) { Show((Exhibit)(((int)exhibit + (k.shiftKey.isPressed ? 3 : 1)) % 4)); return; }
            if (k.escapeKey.wasPressedThisFrame) Application.Quit();
            if (k.zKey.wasPressedThisFrame) Zoom = LabMap.FootZoom;
            float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (Mathf.Abs(wheel) > .01f) Zoom = Mathf.Clamp(Zoom * (wheel > 0 ? 1.1f : 1 / 1.1f), .55f, 3.6f);

            Vector2 go = default;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) go.y--;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) go.y++;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) go.x--;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) go.x++;
            if (danny == null)
            {
                Eye += go * (300 * dt / Zoom);
                return;
            }
            if (go == Vector2.zero) { danny.Walked = -1; danny.Speed = 0; return; }
            go.Normalize();
            danny.Speed = k.shiftKey.isPressed ? 190 : 108;
            danny.Walked = Mathf.Max(0, danny.Walked) + danny.Speed * dt;
            float want = Mathf.Atan2(go.y, go.x);
            danny.Facing = Mathf.MoveTowardsAngle(danny.Facing * Mathf.Rad2Deg, want * Mathf.Rad2Deg, 900 * dt) * Mathf.Deg2Rad;
            danny.Pos = Stage.Clear(danny.Pos + go * (danny.Speed * dt), 9);
        }

        /// <summary>Puts everything where it is at `Clock` and works out the light.</summary>
        public void Step(float dt)
        {
            Stage.Tick(Clock, People(look), danny?.Pos ?? new Vector2(1e6f, 0), dt);
            float height = LabMap.EyeHeight / Zoom;
            View.transform.position = LabMap.At(Eye, height);
            View.transform.rotation = Quaternion.identity;
            Stage.Streaks(Eye, height);
            Stage.Lights.Render(View, Eye, height, Clock);
        }

        public static GUIStyle Style(int size) => new()
        {
            font = Resources.Load<Font>("Lab/Fonts/Fredoka"), fontSize = size, normal = { textColor = new Color(.96f, .92f, .82f) }
        };

        void OnGUI()
        {
            if (Manual) return;
            float k = Screen.height / 1080f;
            text ??= Style(Mathf.RoundToInt(22 * k));
            title ??= Style(Mathf.RoundToInt(34 * k));
            if (exhibit == Exhibit.LineUp)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = View.WorldToScreenPoint(LabMap.At(new Vector2(-470, LabScenes.LineRows[i] + 34)));
                    GUI.Label(new Rect(p.x, Screen.height - p.y, 800 * k, 40 * k), new[] { "A  Current: baked, tilted 10°", "B  Overhead: baked, 0°", "C  Pixel art" }[i], text);
                }
            if (!help) return;
            GUI.color = new Color(0, 0, 0, .55f);
            GUI.DrawTexture(new Rect(0, 0, 560 * k, 330 * k), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(20 * k, 14 * k, 460 * k, 40 * k), Exhibits[(int)exhibit], title);
            string on = exhibit == Exhibit.LineUp ? "all three side by side" : Looks[(int)look];
            GUI.Label(new Rect(20 * k, 62 * k, 530 * k, 270 * k),
                $"{on}\n{hour}, fog {(fog ? "on" : "off")}, zoom {Zoom:0.00}, {shownFps:0} fps\n\n" +
                "1 current   2 overhead   3 pixel people   4 hybrid\nTab   next scene\nWASD, Shift   walk, run\nL   day, dusk, night     F   fog\nWheel   zoom     Z   game zoom\nP   light per art pixel     H   hide this", text);
        }

        void OnDestroy() => Stage?.Lights.Dispose();
    }
}
