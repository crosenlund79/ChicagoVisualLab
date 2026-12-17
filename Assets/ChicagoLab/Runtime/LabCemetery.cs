using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>St. Brendan's: a cemetery and its chapel filling one city block, with dense Chicago on all four sides.</summary>
    public static class LabCemetery
    {
        static readonly Rect Yard = Between(-470, -310, 470, 310);
        static readonly Vector2 Crossing = V(0, 112);

        static Vector2 V(float x, float y) => new(x, y);
        static Rect Between(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);
        static Vector2[] Corners(Rect r) => new[] { V(r.xMin, r.yMin), V(r.xMax, r.yMin), V(r.xMax, r.yMax), V(r.xMin, r.yMax) };
        static Vector2 Around(float radians) => LabMap.Direction(radians);

        public static void Build(LabStage s)
        {
            const float walk = 48, road = LabStage.HalfRoad * 2;
            var block = Between(Yard.xMin - walk, Yard.yMin - walk, Yard.xMax + walk, Yard.yMax + walk);
            var around = Between(block.xMin - road, block.yMin - road, block.xMax + road, block.yMax + road);
            Streets(s, block, around, road);

            var paths = Paths();
            float Distance(Vector2 p)
            {
                float d = 1e9f;
                foreach (var (a, b, w) in paths)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
                    d = Mathf.Min(d, (p - Vector2.Lerp(a, b, t)).magnitude - w);
                }
                return d;
            }
            Lawn(s, Distance);
            Fence(s);
            var chapel = Chapel(s, V(0, -176));
            Planting(s, Distance, chapel);

            // lanterns on the paths; the street's own lamps stay outside
            foreach (var p in new[] { V(-30, 250), V(30, 250), V(-30, -8), V(30, -8), V(-200, 56), V(200, 56), V(-358, 60), V(358, 60), V(-230, -194), V(230, -194) })
            {
                s.Own("lantern", p, 40, LabStage.Raised);
                s.Post(p, 40);
                s.Halo(p, 60, 41, new Color(1, .8f, .5f, .55f));
                s.Light(p, 135, .85f, new Color(1, .74f, .42f), true, .12f);
                s.Round.Add((p, 4));
            }
            foreach (float x in new[] { -400f, -180, 180, 400 })
            {
                s.Lamp(V(x, block.yMax - 12));
                s.Lamp(V(x, block.yMin + 12));
                s.Lamp(V(x + 60, around.yMax + 12));
                s.Lamp(V(x + 60, around.yMin - 12));
            }
            foreach (float y in new[] { -180f, 160 }) { s.Lamp(V(block.xMin + 12, y)); s.Lamp(V(block.xMax - 12, y)); }

            // a funeral: the black sedan and the coupe at the gate, the others along the fence
            s.Park("sedan_black", V(-110, block.yMax), V(0, 1), 180);
            s.Park("sedan_maroon", V(150, block.yMax), V(0, 1), 180);
            s.Park("lefty", V(-222, block.yMax), V(0, 1), 180);
            s.Park("coupe", V(262, block.yMax), V(0, 1), 180);
            s.Park("coupe_b", V(40, around.yMax), V(0, -1), 0);
            s.Drive("taxi", V(0, block.yMax + road / 2), 0, 88, 2200, 1700);
            // one car goes round the block for ever, a right turn every twelve seconds: the one to ride along with
            List<(Vector2, float, float)> Round(float size)
            {
                float d = LabStage.HalfRoad - LabStage.Lane(size), w = block.xMin - d, e = block.xMax + d, n = block.yMin - d, o = block.yMax + d;
                return LabCar.Road(55, V(0, o), V(w, o), V(w, n), V(e, n), V(e, o), V(0, o));
            }
            // (two laps of the taxi to one of this car, so they never meet at a corner)
            s.Cars.Add(s.Ride = new LabCar(s, "coupe", V(0, block.yMax), Mathf.PI, Round(1)[^1].Item3 / 50, 0, 2880, Round));
            s.Park("police", V(around.xMax, -60), V(-1, 0), 90);
            s.Park("coupe_b", V(around.xMin, 90), V(1, 0), 270);
            s.Drive("coupe_b", V(0, around.yMin + road / 2), 180, 80, 2200, 900);

            s.Person("lady_a", V(-202, 104), 285);
            s.Person("gent_a", V(-176, 106), 255);
            s.Person("worker_a", V(250, 30), 60);
            s.Person("evening_a", V(0, 176), 270);
            s.Walker("gent_a", 46, 6, V(-372, -190), V(-372, 40), V(-70, 40), V(-372, 40));
            s.Walker("cop", 60, 12, V(-300, 334), V(330, 334));
            s.Walker("lady_a", 62, 30, V(400, 340), V(-420, 340));

            s.Mist(Between(Yard.xMin - 60, Yard.yMin - 60, Yard.xMax + 60, Yard.yMax + 60), new Color(.66f, .74f, .84f, .42f), .17f, 14, LabStage.Haze - 100);
            s.Start = V(0, 270);
            s.StartFacing = -Mathf.PI / 2;
            s.Limits = Between(-724, -554, 724, 554);
            s.Extent = Between(-1500, -1200, 1500, 1200);
            s.Shots.Add(("block", V(0, 20), .62f));
            s.Shots.Add(("gate", V(0, 190), 1.2f));
            s.Shots.Add(("chapel", V(0, -20), 1.2f));
            s.Shots.Add(("graves", V(-210, 66), 2.0f));
            s.Shots.Add(("nave", V(0, -160), 2.4f));
        }

        // ------------------------------------------------------------------ the city around it

        static void Streets(LabStage s, Rect block, Rect around, float road)
        {
            s.Tile("Ref/city/asphalt", Between(-1500, -1200, 1500, 1200), 256, LabStage.Ground);
            s.Tile("Ref/city/sidewalk", block, 192, LabStage.Ground + 1);
            var c = Corners(block);
            for (int i = 0; i < 4; i++) s.Strip("Ref/city/curb", c[i], c[(i + 1) % 4], 8, 64, LabStage.Detail);
            foreach (float y in new[] { -22f, 22 }) s.Strip("Ref/city/rails", V(-1500, block.yMax + road / 2 + y), V(1500, block.yMax + road / 2 + y), 22, 64, LabStage.Detail);

            string[] faces = { "brick_red", "greystone", "tenement", "brick_brown" };
            (string a, float sa, string b, float sb)[] roofs = { ("chimney", 27, "vent", 17), ("skylight", 54, "chimney", 27), ("water_tank", 58, "vent", 17), ("chimney", 27, "skylight", 54) };
            float[] widths = { 180, 220, 160, 200, 240, 190, 210, 170, 230 };
            int n = 0;
            void House(Rect r, int storeys)
            {
                string f = faces[n % 4];
                var on = roofs[n % 4];
                s.Building(r, storeys, f, n % 2 == 0 ? "gravel" : "tar", f, f, (on.a, r.width * .3f, r.height * .35f, on.sa), (on.b, r.width * .7f, r.height * .6f, on.sb));
                n++;
            }
            // the eight blocks around it, each with its sidewalk and a row of houses on the sides that face the cemetery
            for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;
                var near = new Rect(block.x + i * (block.width + road), block.y + j * (block.height + road), block.width, block.height);
                s.Tile("Ref/city/sidewalk", near, 192, LabStage.Ground + 1);
                var q = Corners(near);
                for (int k = 0; k < 4; k++) s.Strip("Ref/city/curb", q[k], q[(k + 1) % 4], 8, 64, LabStage.Detail);
                var lot = Between(near.xMin + 48, near.yMin + 48, near.xMax - 48, near.yMax - 48);
                int w = n + 2;
                if (j != 0)
                {
                    float y0 = j < 0 ? lot.yMax - 200 : lot.yMin, from = i > 0 ? lot.xMin : lot.xMax;
                    for (float x = 0; x < lot.width - 60; w++)
                    {
                        // laid from the corner nearest to the cemetery
                        float wide = Mathf.Min(widths[w % 9], lot.width - x);
                        if (lot.width - x - wide < 60) wide = lot.width - x;
                        House(i > 0 ? Between(from + x, y0, from + x + wide, y0 + 200) : Between(from - x - wide, y0, from - x, y0 + 200), 3 + w * 2 % 3);
                        x += wide;
                    }
                }
                else
                {
                    float x0 = i < 0 ? lot.xMax - 200 : lot.xMin;
                    for (float y = lot.yMin; y < lot.yMax - 60; w++)
                    {
                        float deep = Mathf.Min(widths[w % 9], lot.yMax - y);
                        if (lot.yMax - y - deep < 60) deep = lot.yMax - y;
                        House(Between(x0, y, x0 + 200, y + deep), 3 + w % 3);
                        y += deep;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ grass and gravel

        /// <summary>Gravel paths as lines of some half width; the ragged edge is worked out in the shader.</summary>
        static List<(Vector2 a, Vector2 b, float w)> Paths()
        {
            var p = new List<(Vector2, Vector2, float)>
            {
                (V(0, 330), V(0, -60), 17), (V(-34, -52), V(34, -52), 24),
                (V(-372, 40), V(372, 40), 11), (V(-372, 40), V(-372, -210), 9), (V(372, 40), V(372, -210), 9), (V(-372, -210), V(372, -210), 9),
                (V(-372, 40), V(-250, 220), 9), (V(372, 40), V(250, 220), 9), (V(-250, 220), V(250, 220), 9)
            };
            // a ring about the angel, where the paths cross
            for (int k = 0; k < 28; k++) p.Add((Crossing + Around(k * Mathf.PI / 14) * 50, Crossing + Around((k + 1) * Mathf.PI / 14) * 50, 13));
            return p;
        }

        static void Lawn(LabStage s, Func<Vector2, float> distance)
        {
            const int w = 376, h = 248;
            var mask = new Texture2D(w, h, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, name = "paths" };
            var px = new byte[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = (byte)(255 * Mathf.Clamp01(.5f - distance(V(Yard.xMin + (x + .5f) / w * Yard.width, Yard.yMax - (y + .5f) / h * Yard.height)) / 14f));
            mask.SetPixelData(px, 0);
            mask.Apply(false, true);
            var gravel = LabArt.Texture("World/gravel");
            gravel.wrapMode = TextureWrapMode.Repeat;
            var lawn = new Material(LabArt.World("Ref/city/grass")) { name = "lawn" };
            lawn.SetFloat("_Blend", 1);
            lawn.SetTexture("_Path", mask);
            lawn.SetTexture("_Second", gravel);
            var c = Corners(Yard);
            s.Single(lawn, LabStage.Ground + 2, Array.ConvertAll(c, p => LabMap.At(p)), Array.ConvertAll(c, p => V(p.x / 256, -p.y / 256)),
                new[] { Color.white, Color.white, Color.white, Color.white }, new[] { 0, 1, 2, 0, 2, 3 }, new[] { V(0, 1), V(1, 1), V(1, 0), V(0, 0) });
            s.Tile("Ref/city/sidewalk", Between(-40, Yard.yMax - 6, 40, Yard.yMax + 4), 192, LabStage.Ground + 3);
        }

        // ------------------------------------------------------------------ graves and trees

        static void Planting(LabStage s, Func<Vector2, float> distance, Rect chapel)
        {
            var rnd = new System.Random(1932);
            float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            string[] stones = { "grave_round_0", "grave_round_1", "grave_square_0", "grave_round_2", "grave_cross_0", "grave_square_1", "grave_round_0", "grave_ledger_0", "grave_cross_1", "grave_square_0", "grave_ledger_1", "grave_obelisk" };
            (Vector2 at, int kind)[] trees = { (V(-420, -262), 0), (V(-300, -130), 1), (V(-418, 150), 2), (V(-130, 262), 0), (V(-160, -268), 2), (V(170, -266), 1), (V(410, -258), 0), (V(424, 128), 1), (V(150, 262), 2), (V(-420, 262), 1), (V(416, 262), 0), (V(296, -110), 2), (V(-100, 130), 1), (V(206, 128), 0) };
            var inside = Between(Yard.xMin + 26, Yard.yMin + 26, Yard.xMax - 26, Yard.yMax - 26);
            Vector2[] tombs = { V(-300, -20), V(300, -20) }, benches = { V(-70, 22), V(70, 22), V(-210, 240), V(210, 240) }, yews = { V(-84, -70), V(84, -70), V(-84, -130), V(84, -130), V(-40, 286), V(40, 286) };
            var mourned = V(-190, 76);
            var taken = new List<Vector2>(tombs);
            taken.AddRange(benches);
            taken.AddRange(yews);
            taken.Add(mourned);
            bool Free(Vector2 p, float r)
            {
                if (distance(p) < r || chapel.Contains(p) || !inside.Contains(p)) return false;
                foreach (var (t, _) in trees) if ((t - p).magnitude < 26) return false;
                foreach (var t in taken) if (Mathf.Abs(t.x - p.x) < 42 && Mathf.Abs(t.y - p.y) < 40) return false;
                return true;
            }
            // family rows, away from the paths, the chapel and the trees
            for (float y = -276; y < 300; y += 52)
            for (float x = -430; x < 440; x += 40)
            {
                var p = V(x + F(-4, 4), y + F(-3, 3));
                if (!Free(p, 15) || !Free(p + V(0, 26), 5) || rnd.NextDouble() < .17) continue;
                string stone = stones[rnd.Next(stones.Length)];
                bool ledger = stone.Contains("ledger");
                s.Own(stone, ledger ? p + V(0, 12) : p);
                if (!ledger) s.Solid.Add(new Rect(p.x - 10, p.y - 8, 20, 14));
                double what = rnd.NextDouble();
                if (!ledger && what < .16) s.Own("mound", p + V(0, 30), 0, 1);
                else if (what < .42) s.Own("flowers_" + rnd.Next(2), p + V(F(-5, 5), ledger ? 32 : 15), 0, 3);
            }
            s.Own("grave_cross_1", mourned);
            s.Own("flowers_1", mourned + V(0, 16), 0, 3);
            s.Solid.Add(new Rect(mourned.x - 10, mourned.y - 8, 20, 14));
            s.Own("angel", Crossing);
            s.Round.Add((Crossing + V(0, 4), 17));
            foreach (var p in new[] { V(-34, 76), V(34, 76), V(-34, 150), V(34, 150) }) { s.Own("urn", p); s.Round.Add((p, 8)); }
            foreach (var p in tombs) { s.Own("tomb", p); s.Solid.Add(new Rect(p.x - 17, p.y - 26, 34, 52)); }
            foreach (var p in benches) { s.Own("bench", p); s.Solid.Add(new Rect(p.x - 23, p.y - 6, 46, 12)); }
            foreach (var p in yews) { s.Own("yew", p); s.Round.Add((p, 11)); }
            foreach (var (p, kind) in trees)
            {
                var t = s.Own("tree_" + kind, p, 66, LabStage.Raised + 10 + Mathf.RoundToInt(p.y));
                t.Canopy = true;
                t.Reach = 54;
                s.Round.Add((p, 8));
                Trunk(s, p);
            }
            for (int k = 0; k < 150; k++)
            {
                var p = V(F(Yard.xMin + 14, Yard.xMax - 14), F(Yard.yMin + 14, Yard.yMax - 14));
                if (distance(p) > 4 && !chapel.Contains(p)) s.Own("tuft_" + rnd.Next(3), p, 0, 1);
            }
            foreach (var (t, kind) in trees)
                for (int k = 0; kind > 0 && k < 3; k++) s.Own("leaves_" + rnd.Next(3), t + Around(F(0, 6.28f)) * F(38, 74), 0, 2);
            for (int k = 0; k < 34; k++)
            {
                var p = V(F(Yard.xMin + 20, Yard.xMax - 20), k % 2 == 0 ? Yard.yMin + 18 : Yard.yMax - 18);
                if (Mathf.Abs(p.x) > 70) s.Own("shrub_" + k % 2, p);
            }
        }

        static void Trunk(LabStage s, Vector2 p)
        {
            for (int k = 0; k < 6; k++)
            {
                Vector2 a = Around(k * Mathf.PI / 3) * 7, b = Around((k + 1) * Mathf.PI / 3) * 7;
                var high = Color.Lerp(new Color(.17f, .12f, .09f), new Color(.34f, .25f, .18f), Mathf.Clamp01(.5f - (a.x * .55f + a.y * .835f) / 14));
                Color low = high * .8f;
                low.a = 1;
                s.Quad(LabArt.World("white"), 900 + Mathf.RoundToInt(p.y), new[] { (p + a, 0f, Vector2.zero), (p + b, 0f, Vector2.zero), (p + b * .8f, 60f, Vector2.zero), (p + a * .8f, 60f, Vector2.zero) }, low, low, high, high);
            }
        }

        // ------------------------------------------------------------------ the fence and the gate

        static void Fence(LabStage s)
        {
            const float h = 30;
            int north = 1000 + (int)Yard.yMin * 2, south = 1000 + (int)Yard.yMax * 2;
            void Run(Vector2 a, Vector2 b, float tone, int order)
            {
                s.Wall("Ref/fences/iron", a, b, 0, h, 0, (b - a).magnitude / 64, 0, 1, order, tone, null, false);
                s.Strip("World/rail", a, b, 6, 64, order + 1, h);
                s.Solid.Add(Between(Mathf.Min(a.x, b.x) - 3, Mathf.Min(a.y, b.y) - 3, Mathf.Max(a.x, b.x) + 3, Mathf.Max(a.y, b.y) + 3));
            }
            Run(V(Yard.xMin, Yard.yMin), V(Yard.xMax, Yard.yMin), .9f, north);
            Run(V(Yard.xMax, Yard.yMin), V(Yard.xMax, Yard.yMax), .9f, 60);
            Run(V(Yard.xMin, Yard.yMax), V(Yard.xMin, Yard.yMin), .9f, 60);
            Run(V(Yard.xMin, Yard.yMax), V(-46, Yard.yMax), 1, south);
            Run(V(46, Yard.yMax), V(Yard.xMax, Yard.yMax), 1, south);
            for (int k = 0; k <= 6; k++)
                foreach (float y in new[] { Yard.yMin, Yard.yMax })
                    if (k != 3 || y < 0) Pier(s, V(Mathf.Lerp(Yard.xMin, Yard.xMax, k / 6f), y), 9, 36);
            for (int k = 1; k < 4; k++)
                foreach (float x in new[] { Yard.xMin, Yard.xMax }) Pier(s, V(x, Mathf.Lerp(Yard.yMin, Yard.yMax, k / 4f)), 9, 36);
            // two great piers, an iron arch with the name leaning back so it reads from above, the gates standing open
            Pier(s, V(-50, Yard.yMax), 13, 62);
            Pier(s, V(50, Yard.yMax), 13, 62);
            s.Wall("World/arch", V(-50, Yard.yMax), V(50, Yard.yMax), 58, 70, 0, 1, 0, 1, LabStage.Raised + 5, 1.35f, null, false, V(0, -34));
            foreach (float x in new[] { -1f, 1 })
                s.Wall("World/gate", V(40 * x, Yard.yMax), V(26 * x, Yard.yMax - 38), 2, 56, 0, 1, 0, 1, south, 1.2f, null, false);
            s.Light(V(0, Yard.yMax - 4), 120, .5f, new Color(1, .8f, .55f));
        }

        static void Pier(LabStage s, Vector2 at, float half, float h)
        {
            var r = new Rect(at.x - half, at.y - half, half * 2, half * 2);
            var c = Corners(r);
            for (int i = 0; i < 4; i++)
                s.Wall("World/chapel_front", c[(i + 1) % 4], c[i], 0, h, .25f, .25f + half * 2 / 112f, .02f, .02f + h / 116f, 20, i == 2 ? .9f : i == 0 ? .66f : .78f);
            // the cap: only the stone itself, without the shadow painted round it
            s.Flat("Painted/pier", at, half * 2 * 68f / 48f, 1000 + (int)at.y * 2 + 4, h + .6f);
            s.Solid.Add(r);
            s.Shadow(r, h, .28f);
        }

        // ------------------------------------------------------------------ the chapel

        /// <summary>A nave with lancet windows under a steep slate roof, and a tower and spire over the door, facing the gate.</summary>
        static Rect Chapel(LabStage s, Vector2 at)
        {
            const float half = 50, eaves = 52, ridge = 104, deep = 150;
            float north = at.y - deep / 2, south = at.y + deep / 2;
            const string front = "World/chapel_front", side = "World/chapel_side", tower = "World/chapel_tower", slate = "World/slate";
            const float t2 = 22, tall = 140, peak = 214;
            var nave = Between(at.x - half, north, at.x + half, south);
            var foot = new Rect(at.x - t2, south - 16, t2 * 2, t2 * 2);
            var house = s.Shell(nave, side, () =>
            {
                s.Wall(side, V(at.x + half, south), V(at.x + half, north), 0, eaves, 0, 3, 0, 1, LabStage.Walls, .8f, side + "_lit");
                s.Wall(side, V(at.x - half, north), V(at.x - half, south), 0, eaves, 0, 3, 0, 1, LabStage.Walls, .95f, side + "_lit");
                void Gable(float y, float tone, bool lit)
                {
                    var p = new[] { V(-half, 0), V(half, 0), V(half, eaves), V(0, ridge), V(-half, eaves) };
                    var v = Array.ConvertAll(p, q => LabMap.At(V(at.x + q.x, y), q.y));
                    var uv = Array.ConvertAll(p, q => V(q.x / 112 + .5f, q.y / 116));
                    var col = Array.ConvertAll(p, q => { float k = tone * (q.y > 1 ? 1 : .72f); return new Color(k, k, k); });
                    var t = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4 };
                    s.Surface(LabArt.World(front, 0, true), LabStage.Walls, v, uv, col, t);
                    if (lit) s.Surface(LabArt.World(front + "_lit", 2, false, true, true), LabStage.Walls + 1, v, uv, Array.ConvertAll(p, _ => Color.white), t);
                }
                Gable(north, .72f, false);
                Gable(south, 1, true);
                foreach (float w in new[] { -1f, 1 })
                {
                    // the west slope faces the light
                    float o = half + 7, low = eaves - 6, n = north - 5, b = south + 5, u = (b - n) / 110;
                    var tone = w < 0 ? new Color(1.25f, 1.25f, 1.28f) : new Color(.72f, .74f, .84f);
                    s.Quad(LabArt.World(slate, 1, true), LabStage.Roofs, new[] { (V(at.x, n), ridge + 2, V(0, 0)), (V(at.x, b), ridge + 2, V(u, 0)), (V(at.x + o * w, b), low, V(u, .62f)), (V(at.x + o * w, n), low, V(0, .62f)) }, tone);
                }
                s.Tile("white", Between(at.x - 1.6f, north - 5, at.x + 1.6f, south + 5), 64, LabStage.Roofs + 1, new Color(.42f, .45f, .52f), ridge + 2.5f, 1);

                var c = Corners(foot);
                float[] shade = { .7f, .8f, 1, .95f };
                for (int i = 0; i < 4; i++)
                    s.Wall(tower, c[(i + 1) % 4], c[i], i == 2 ? 0 : 40, tall, 0, 1, 0, i == 2 ? 1 : 100f / 140, LabStage.Walls + 2, shade[i], i == 2 ? tower + "_lit" : null);
                Vector2 mid = foot.center;
                float[] slope = { 1.15f, .7f, .85f, 1.35f };
                for (int i = 0; i < 4; i++)
                {
                    Vector2 a = mid + (c[i] - mid) * 1.1f, b = mid + (c[(i + 1) % 4] - mid) * 1.1f;
                    var col = new Color(slope[i], slope[i], slope[i] * 1.06f);
                    s.Surface(LabArt.World(slate, 1, true), LabStage.Roofs + 2, new[] { LabMap.At(a, tall), LabMap.At(b, tall), LabMap.At(mid, peak) }, new[] { V(0, 0), V(.42f, 0), V(.21f, .7f) }, new[] { col, col, col }, new[] { 0, 1, 2 });
                }
                var gold = new Color(.86f, .72f, .40f);
                s.Tile("white", Between(mid.x - 1.3f, mid.y - 8, mid.x + 1.3f, mid.y + 8), 64, LabStage.Roofs + 4, gold, peak + 4, 1);
                s.Tile("white", Between(mid.x - 5.5f, mid.y - 4, mid.x + 5.5f, mid.y - 1.4f), 64, LabStage.Roofs + 4, gold, peak + 4, 1);
                s.Shadow(nave, ridge);
            });
            house.Wide = 50;
            house.Tall = eaves;
            house.Night = new Color(.30f, .27f, .34f);
            s.Furnish(house, "floor_marble", new Color(.50f, .46f, .40f), new[] { ('S', at.x, 28f) }, _ => Nave(s, at, south));
            house.Doors.Add(V(at.x, foot.yMax + 14));

            // steps, and the light that falls from door and windows
            s.Tile("Ref/city/sidewalk", Between(at.x - 20, foot.yMax, at.x + 20, foot.yMax + 14), 96, LabStage.Detail, new Color(1.1f, 1.08f, 1.02f));
            s.Light(V(at.x, foot.yMax + 16), 92, .6f, new Color(1, .76f, .46f));
            foreach (float w in new[] { -1f, 1 })
                for (int k = 0; k < 3; k++) s.Light(V(at.x + (half + 18) * w, north + 25 + k * 50), 66, .42f, new Color(1, .68f, .48f), true, .08f);
            return Between(nave.xMin - 22, nave.yMin - 16, nave.xMax + 22, foot.yMax + 16);
        }

        /// <summary>Under the roof: pews on both sides of the aisle, the altar to the north, the foot of the tower about the door.</summary>
        static void Nave(LabStage s, Vector2 at, float south)
        {
            s.Tile("Ref/interiors/floor_marble", Between(at.x - 22, south, at.x + 22, south + 28), 128, LabStage.Ground + 4);
            foreach (float w in new[] { -1f, 1 })
            {
                s.Block(w < 0 ? Between(at.x - 22, south, at.x - 16, south + 28) : Between(at.x + 16, south, at.x + 22, south + 28));
                for (int k = 0; k < 5; k++)
                {
                    var p = V(at.x + 26 * w, at.y - 18 + k * 18);
                    s.Own("pew_short", p);
                    s.Solid.Add(new Rect(p.x - 15, p.y - 5, 30, 10));
                }
                s.Own("candle_stand", V(at.x + 28 * w, at.y - 35));
                s.Light(V(at.x + 28 * w, at.y - 35), 70, .5f, new Color(1, .72f, .36f), false, .16f);
                // coloured light off the windows
                for (int k = 0; k < 3; k++) s.Light(V(at.x + 38 * w, at.y - 50 + k * 50), 46, .34f, k == 1 ? new Color(.45f, .55f, 1) : new Color(1, .42f, .34f), false);
            }
            s.Tile("Ref/interiors/floor_carpet", Between(at.x - 9, at.y - 40, at.x + 9, south + 28), 128, LabStage.Ground + 5);
            s.Piece("altar", 74, V(at.x, at.y - 53));
            s.Light(V(at.x, at.y - 46), 100, .5f, new Color(1, .80f, .52f), false);
            s.Light(V(at.x, at.y + 30), 110, .45f, new Color(1, .76f, .48f), false);
            s.Person("evening_a", V(at.x, at.y - 34), 90);
            s.Person("lady_a", V(at.x + 24, at.y + 1), 270, true);
            s.Person("lady_a", V(at.x - 30, at.y + 19), 270, true);
            s.Person("gent_a", V(at.x - 18, at.y + 19), 270, true);
            s.Person("worker_a", V(at.x + 28, at.y + 55), 270, true);
        }
    }
}
