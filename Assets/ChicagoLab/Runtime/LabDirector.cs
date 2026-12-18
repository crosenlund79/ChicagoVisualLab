using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Chicago.Lab
{
    /// <summary>One side of the screen: what it shows the same world in. Everything here is chosen apart from everything else.</summary>
    public class Side
    {
        public PeopleStyle People;
        /// <summary>Furniture and street props as pixel art.</summary>
        public bool PixelThings;
        public CarStyle Cars;
        /// <summary>Index into LabCar.Sizes.</summary>
        public int Size;
        /// <summary>Things turn in jumps, as they did in v0.2.</summary>
        public bool Steps;
        public bool Cut;
    }

    /// <summary>Runs one exhibit: Danny, the cameras, the switches and what is written over the picture.</summary>
    public class LabDirector : MonoBehaviour
    {
        public Exhibit exhibit;

        // kept from scene to scene. The left side starts as the game is today, the right one as what the testers preferred
        static readonly Side[] sides = { new(), new() { People = PeopleStyle.Pixel0, PixelThings = true, Cars = CarStyle.Pixel, Size = 2 } };
        static bool split, fog = true, rain;
        static int chosen, help = 1;        // the side the keys work on; 1: one line of status, 2: all the keys as well, 0: nothing
        static Hour hour = Hour.Night;

        public static readonly string[] PeopleNames = { "Painted people 10°", "Painted people 0°", "Pixel people 10°", "Pixel people 0°" };
        public static readonly string[] CarNames = { "Painted cars", "Refined cars", "Pixel cars", "Hybrid cars" };
        static readonly string[] Exhibits = { "Line-up", "Street", "Speakeasy", "Cemetery" };

        public LabStage Stage { get; private set; }
        public readonly Camera[] Views = new Camera[LabStage.Sides];
        public Vector2 Eye;
        public float Zoom = LabMap.FootZoom, Clock;
        public bool Manual;         // the screenshot and benchmark runs drive everything themselves
        public bool Riding;         // the camera goes along with a car, at the zoom the game drives at
        Vector2 ahead;
        float fitted;

        LabFigure danny;
        Transform pane;
        GUIStyle text, title, small;
        int styled;
        float frames, frameTime, shownFps;

        public int Shown => split ? 2 : 1;
        public int Chosen => split ? chosen : 0;
        public Side SideOf(int i) => sides[i];
        public LabFigure Danny => danny;
        public int Help { get => help; set => help = value; }

        public void SetPeople(int side, PeopleStyle p) => sides[side].People = p;
        public void SetThings(int side, bool pixel) { sides[side].PixelThings = pixel; Stage.Dress(side, pixel); }
        public void SetCars(int side, CarStyle c) => sides[side].Cars = c;
        public void SetSize(int side, int size) => sides[side].Size = size;
        public void SetSteps(int side, bool steps) => sides[side].Steps = steps;
        public void SetCut(int side, bool cut) => sides[side].Cut = cut;
        public Hour Hour { get => hour; set { hour = value; Stage.Lights.Hour = value; } }
        public bool Fog { get => fog; set { fog = value; foreach (var f in Stage.Fogs) f.SetActive(value); } }
        public bool Rain { get => rain; set { rain = value; Stage.Lights.Rain = value; if (pane != null) pane.gameObject.SetActive(value); } }

        /// <summary>One picture, or the same one twice side by side.</summary>
        public bool Split
        {
            get => split;
            set
            {
                split = value;
                for (int i = 0; i < Views.Length; i++)
                {
                    Views[i].enabled = i < Shown;
                    Views[i].rect = value ? new Rect(i * .5f, 0, .5f, 1) : new Rect(0, 0, 1, 1);
                    Stage.SideRoot[i].gameObject.SetActive(i < Shown);
                    if (i < Shown) Stage.Dress(i, sides[i].PixelThings);
                }
                Stage.Open(Cuts(), Shown, danny?.Pos, true);
            }
        }

        static bool[] Cuts() => new[] { sides[0].Cut, sides[1].Cut };

        void Awake()
        {
            Application.targetFrameRate = -1;
            for (int i = 0; i < Views.Length; i++)
            {
                var v = Views[i] = new GameObject("Camera " + i) { tag = i == 0 ? "MainCamera" : "Untagged" }.AddComponent<Camera>();
                v.clearFlags = CameraClearFlags.SolidColor;
                v.backgroundColor = Color.black;
                // the same view as the game's, so heights lean the same way: 720 map pixels across from 950 up at zoom 1
                v.fieldOfView = 2 * Mathf.Atan(LabMap.ViewHeight / 2 / LabMap.EyeHeight) * Mathf.Rad2Deg;
                v.nearClipPlane = 2;
                v.farClipPlane = 80;
                v.depth = i;
                v.cullingMask = 1 | 1 << (LabStage.FirstLayer + i);
            }
            pane = Pane();
            RenderPipelineManager.beginCameraRendering += Light;
            Show(exhibit);
            if (GetComponent<LabCapture>() == null) gameObject.AddComponent<LabCapture>();
        }

        void Light(ScriptableRenderContext _, Camera camera)
        {
            for (int i = 0; i < Views.Length; i++) if (camera == Views[i]) Stage.Lights.Apply(i);
        }

        /// <summary>What the rain is drawn on: it always covers the view.</summary>
        static Transform Pane()
        {
            var go = new GameObject("Rain");
            go.AddComponent<MeshFilter>().sharedMesh = new Mesh
            {
                vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(Shader.Find("ChicagoLab/Rain"));
            r.sortingOrder = LabStage.Haze + 100;
            return go.transform;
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
                danny = new LabFigure(Stage, "mercer", Stage.Start, Stage.StartFacing) { Walked = -1 };
                Stage.People.Add(danny);
            }
            Eye = e == Exhibit.LineUp ? Stage.Shots[0].at : Stage.Start;
            fitted = 0;
            if (Riding) Ride(false);
            Split = split; Hour = hour; Fog = fog; Rain = rain;
        }

        void Update()
        {
            if (Manual) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            Clock += dt;
            frames++; frameTime += Time.unscaledDeltaTime;
            if (frameTime > .5f) { shownFps = frames / frameTime; frames = frameTime = 0; }
            Keys(dt);
            if (Riding) Along(dt);
            else if (danny != null) Eye = Vector2.Lerp(Eye, danny.Pos, 1 - Mathf.Exp(-9 * dt));
            Step(dt);
        }

        /// <summary>The camera gets into a passing car, or back to Danny.</summary>
        public void Ride(bool on)
        {
            Riding = on && Stage.Ride != null;
            Zoom = LabMap.FootZoom;
            ahead = default;
            if (!Riding) { if (danny != null) Eye = danny.Pos; return; }
            // ChicagoUnity's camera: 1.12 in a slow car, 0.9 at full speed; traffic goes at about a fifth of that
            Zoom = 1.07f;
            Stage.Tick(Clock, Eye, 0);
            Eye = Stage.Ride.Where(LabCar.Sizes[sides[0].Size]).at;
            Along(0);
        }

        /// <summary>Looks where the car is going, as the game's camera does, and no further than the ground goes.</summary>
        public void Along(float dt)
        {
            Stage.Tick(Clock, danny?.Pos ?? Eye, 0);
            var (at, facing) = Stage.Ride.Where(LabCar.Sizes[sides[0].Size]);
            ahead = Vector2.Lerp(ahead, LabMap.Direction(facing) * 26, dt <= 0 ? 1 : 1 - Mathf.Exp(-2.2f * dt));
            Vector2 half = new Vector2(LabMap.ViewHeight * Views[0].aspect, LabMap.ViewHeight) / Zoom * .5f, want = at + ahead;
            var g = Stage.Extent;
            want = new Vector2(Mathf.Clamp(want.x, g.xMin + half.x, g.xMax - half.x), Mathf.Clamp(want.y, g.yMin + half.y, g.yMax - half.y));
            // a new lap starts at the other end of the street: the picture cuts
            Eye = dt <= 0 || (want - Eye).magnitude > 300 ? want : Vector2.Lerp(Eye, want, 1 - Mathf.Exp(-7 * dt));
        }

        void Keys(float dt)
        {
            var k = Keyboard.current;
            if (k == null) return;
            for (int i = 0; i < 4; i++)
            {
                if (k[Key.Digit1 + i].wasPressedThisFrame) SetPeople(Chosen, (PeopleStyle)i);
                if (k[Key.Digit5 + i].wasPressedThisFrame) SetCars(Chosen, (CarStyle)i);
            }
            if (k.digit9Key.wasPressedThisFrame) SetSize(Chosen, (sides[Chosen].Size + 1) % LabCar.Sizes.Length);
            if (k.digit0Key.wasPressedThisFrame) SetThings(Chosen, !sides[Chosen].PixelThings);
            if (k.tKey.wasPressedThisFrame) SetSteps(Chosen, !sides[Chosen].Steps);
            if (k.cKey.wasPressedThisFrame) Ride(!Riding);
            if (k.vKey.wasPressedThisFrame) SetCut(Chosen, !sides[Chosen].Cut);
            if (k.xKey.wasPressedThisFrame) Split = !split;
            if (split && k.qKey.wasPressedThisFrame) chosen = 0;
            if (split && k.eKey.wasPressedThisFrame) chosen = 1;
            if (k.lKey.wasPressedThisFrame) Hour = (Hour)(((int)hour + 1) % 3);
            if (k.rKey.wasPressedThisFrame) Rain = !rain;
            if (k.fKey.wasPressedThisFrame) Fog = !fog;
            if (k.pKey.wasPressedThisFrame) Stage.Lights.PixelLight = !Stage.Lights.PixelLight;
            if (k.hKey.wasPressedThisFrame) help = (help + 1) % 3;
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
                Eye = new Vector2(Mathf.Clamp(Eye.x, Stage.Limits.xMin, Stage.Limits.xMax), Mathf.Clamp(Eye.y, Stage.Limits.yMin, Stage.Limits.yMax));
                return;
            }
            // whoever starts walking wants to see Danny
            if (Riding && go != Vector2.zero) Ride(false);
            Walk(go, k.shiftKey.isPressed, dt);
        }

        /// <summary>Danny takes a step, round whatever is in his way.</summary>
        public void Walk(Vector2 go, bool run, float dt)
        {
            if (go == Vector2.zero) { danny.Walked = -1; danny.Speed = 0; return; }
            go.Normalize();
            danny.Speed = run ? 190 : 108;
            danny.Walked = Mathf.Max(0, danny.Walked) + danny.Speed * dt;
            float want = Mathf.Atan2(go.y, go.x);
            danny.Facing = Mathf.MoveTowardsAngle(danny.Facing * Mathf.Rad2Deg, want * Mathf.Rad2Deg, 900 * dt) * Mathf.Deg2Rad;
            danny.Pos = Stage.Clear(danny.Pos + go * (danny.Speed * dt), 9);
        }

        /// <summary>Puts everything where it is at `Clock` and works out the light, once for the world and once for each side's styles.</summary>
        public void Step(float dt)
        {
            Stage.Open(Cuts(), Shown, danny?.Pos);
            float largest = LabCar.Sizes[split ? Mathf.Max(sides[0].Size, sides[1].Size) : sides[0].Size];
            if (largest != fitted) Stage.FitCars(fitted = largest);
            Stage.Tick(Clock, danny?.Pos ?? new Vector2(1e6f, 0), dt);
            float height = LabMap.EyeHeight / Zoom;
            Stage.Streaks(Eye, height);
            for (int i = 0; i < Shown; i++)
            {
                Views[i].transform.position = LabMap.At(Eye, height);
                Stage.Draw(i, sides[i]);
                Stage.Lights.Render(i, Stage.Buildings, Views[i], Eye, height, Zoom, Clock);
            }
            float high = LabMap.ViewHeight / Zoom * LabMap.Unit;
            pane.position = LabMap.At(Eye);
            pane.localScale = new Vector3(high * Views[0].aspect, high, 1);
        }

        // ------------------------------------------------------------------ what is written over the picture

        public static GUIStyle Style(int size, TextAnchor anchor = TextAnchor.UpperLeft) => new()
        {
            font = Resources.Load<Font>("Lab/Fonts/Fredoka"), fontSize = size, alignment = anchor, normal = { textColor = new Color(.96f, .92f, .82f) }
        };

        string Cars(int i) => $"{(exhibit == Exhibit.LineUp ? "Cars" : CarNames[(int)sides[i].Cars])} {LabCar.Sizes[sides[i].Size] * 100:0} %{(sides[i].Steps ? ", turning in steps" : "")}";
        string Describe(int i) => exhibit == Exhibit.LineUp ? $"Every style  ·  {Cars(i)}" : $"{PeopleNames[(int)sides[i].People]}  ·  {Cars(i)}";
        string Things(int i) => exhibit == Exhibit.LineUp ? "" : $"{(sides[i].PixelThings ? "Pixel" : "Painted")} furniture  ·  {(sides[i].Cut ? "cutaway" : "roofs on")}";
        string Weather => $"{Exhibits[(int)exhibit]}  ·  {hour}{(rain ? "  ·  Rain" : "")}{(fog ? "  ·  Fog" : "")}{(Riding ? "  ·  Riding along" : "")}";

        static void Box(Rect r, float alpha = .5f)
        {
            GUI.color = new Color(0, 0, 0, alpha);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (Manual || Event.current.type != EventType.Repaint) return;
            float k = Screen.height / 1080f, w = Screen.width, h = Screen.height;
            if (styled != Screen.height)
            {
                styled = Screen.height;
                small = Style(Mathf.RoundToInt(19 * k), TextAnchor.MiddleCenter);
                text = Style(Mathf.RoundToInt(19 * k));
                title = Style(Mathf.RoundToInt(22 * k));
            }
            if (exhibit == Exhibit.LineUp) Labels(k);
            if (split)
            {
                GUI.color = new Color(.96f, .92f, .82f, .8f);
                GUI.DrawTexture(new Rect(w / 2 - 1, 0, 2, h), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (help == 0) return;
            if (split)
            {
                // each side names its own styles; the one the keys work on is underlined
                for (int i = 0; i < 2; i++)
                {
                    string line = $"{(i == 0 ? "LEFT" : "RIGHT")}   {Describe(i)}" + (exhibit == Exhibit.LineUp ? "" : "\n" + Things(i));
                    var size = small.CalcSize(new GUIContent(line));
                    float wide = size.x + 28 * k;
                    var r = new Rect(w * (i * .5f + .25f) - wide / 2, 8 * k, wide, size.y + 10 * k);
                    Box(r);
                    GUI.Label(r, line, small);
                    if (i != chosen) continue;
                    GUI.color = new Color(1, .74f, .3f);
                    GUI.DrawTexture(new Rect(r.x, r.yMax, r.width, 3 * k), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                string state = $"Split-screen on  ·  {Weather}" + (help == 2 ? $"      Q left   E right   1-4 people   5-8 cars   9 car size   0 furniture   T turning   V roofs   C ride along   X one picture   {shownFps:0} fps" : "");
                float s = small.CalcSize(new GUIContent(state)).x + 28 * k;
                var b = new Rect(w / 2 - s / 2, h - 42 * k, s, 34 * k);
                Box(b);
                GUI.Label(b, state, small);
                return;
            }
            string now = Weather, style = Describe(0), things = Things(0);
            if (help == 1)
            {
                string line = $"{now}      {style}  ·  {things}      H   all keys";
                var r = new Rect(8 * k, 8 * k, small.CalcSize(new GUIContent(line)).x + 24 * k, 34 * k);
                Box(r);
                GUI.Label(r, line, small);
                return;
            }
            Box(new Rect(8 * k, 8 * k, 600 * k, 448 * k));
            GUI.Label(new Rect(22 * k, 16 * k, 580 * k, 30 * k), now, title);
            GUI.Label(new Rect(22 * k, 44 * k, 580 * k, 30 * k), style, title);
            GUI.Label(new Rect(22 * k, 72 * k, 580 * k, 30 * k), things, title);
            GUI.Label(new Rect(22 * k, 110 * k, 580 * k, 340 * k),
                "People   1 painted 10°   2 painted 0°   3 pixel 10°   4 pixel 0°\nCars   5 painted   6 refined   7 pixel   8 hybrid\n9   car size: 100 to 180 %, in steps of 10\n0   furniture and props: painted, pixel\n" +
                "T   turning: smooth, or in steps as in v0.2\nC   ride along with a car, back to Danny\nV   roofs on, cutaway\nX   split-screen   (Q, E choose a side)\n" +
                "Tab   next scene      WASD, Shift   walk, run\nL   day, dusk, night      R   rain      F   fog\nWheel   zoom      Z   game zoom      P   light per art pixel\nH   hide this      Esc   quit\n" +
                $"zoom {Zoom:0.00}   {shownFps:0} fps", text);
        }

        void Labels(float k)
        {
            void At(Vector2 at, string s)
            {
                for (int i = 0; i < Shown; i++)
                {
                    Vector3 p = Views[i].WorldToScreenPoint(LabMap.At(at));
                    if (Views[i].pixelRect.Contains(p)) GUI.Label(new Rect(p.x, Screen.height - p.y, 800 * k, 40 * k), s, text);
                }
            }
            for (int i = 0; i < 4; i++) At(new Vector2(-470, LabScenes.LineRows[i] + 34), $"{i + 1}  " + PeopleNames[i]);
            for (int i = 0; i < 4; i++) At(new Vector2(-500, LabScenes.CarRows + i * 62 - 8), $"{i + 5}  " + CarNames[i]);
            foreach (var (size, x, what) in LabScenes.SizeLine) At(new Vector2(x - 42 * size, LabScenes.SizeRow + 24 * size), what);
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Light;
            Stage?.Lights.Dispose();
        }
    }
}
