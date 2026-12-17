using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab
{
    public enum Exhibit { LineUp, Street, Speakeasy, Cemetery }

    /// <summary>The exhibits, laid out in code in the game's map pixels. The cemetery is in LabCemetery.</summary>
    public static class LabScenes
    {
        public static LabStage Build(Exhibit exhibit, Transform root)
        {
            var s = new LabStage(root);
            switch (exhibit)
            {
                case Exhibit.LineUp: LineUp(s); break;
                case Exhibit.Street: Street(s); break;
                case Exhibit.Speakeasy: Speakeasy(s); break;
                default: LabCemetery.Build(s); break;
            }
            return s;
        }

        static Vector2 V(float x, float y) => new(x, y);
        static Rect Between(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);

        // ------------------------------------------------------------------ the same four people, three ways

        public static readonly float[] LineRows = { -118, -8, 102 };

        static void LineUp(LabStage s)
        {
            s.Tile("Ref/city/sidewalk", Between(-900, -600, 900, 600), 192, LabStage.Ground);
            for (int row = 0; row < 3; row++)
            for (int who = 0; who < 4; who++)
            {
                string name = LabFigure.Cast[who];
                float x = -330 + who * 190, y = LineRows[row];
                var style = (PeopleStyle)row;
                s.Person(name, V(x - 46, y), 90).Always = style;
                s.Person(name, V(x - 4, y), 45).Always = style;
                s.Person(name, V(x + 38, y), 0).Always = style;
                var f = s.Person(name, V(x + 84, y), 0);
                f.Always = style;
                f.OnTheSpot = true;
            }
            foreach (float x in new[] { -420f, -140, 140, 420 })
            foreach (float y in new[] { -190f, 170 })
                s.Light(V(x, y), 330, .62f, new Color(1, .82f, .58f));
            s.Start = V(0, 190);
            s.Limits = Between(-520, -290, 520, 290);
            s.Shots.Add(("wide", V(8, -8), 1.2f));
            s.Shots.Add(("close", V(-242, -8), 2.4f));
        }

        // ------------------------------------------------------------------ A: a street

        static void Street(LabStage s)
        {
            const float R = 92, W = 156;                // half the road, and where the buildings begin
            const float X0 = 330, X1 = 490, XW = 60;    // the cross street and its sidewalks
            s.Tile("Ref/city/asphalt", Between(-1100, -R, 1200, R), 256, LabStage.Ground);
            s.Tile("Ref/city/asphalt", Between(X0, -900, X1, 900), 256, LabStage.Ground);
            foreach (bool up in new[] { true, false })
            {
                float a = up ? -W : R, b = up ? -R : W;
                s.Tile("Ref/city/sidewalk", Between(-1100, a, X0, b), 192, LabStage.Ground + 1);
                s.Tile("Ref/city/sidewalk", Between(X1, a, 1200, b), 192, LabStage.Ground + 1);
                s.Strip("Ref/city/curb", up ? V(X0, -R) : V(-1100, R), up ? V(-1100, -R) : V(X0, R), 8, 64, LabStage.Detail);
                s.Strip("Ref/city/curb", up ? V(1200, -R) : V(X1, R), up ? V(X1, -R) : V(1200, R), 8, 64, LabStage.Detail);
                float o = up ? -900 : W, e = up ? -W : 900;
                s.Tile("Ref/city/sidewalk", Between(X0 - XW, o, X0, e), 192, LabStage.Ground + 1);
                s.Tile("Ref/city/sidewalk", Between(X1, o, X1 + XW, e), 192, LabStage.Ground + 1);
                s.Strip("Ref/city/curb", V(X0, up ? -R : 900), V(X0, up ? -900 : R), 8, 64, LabStage.Detail);
                s.Strip("Ref/city/curb", V(X1, up ? -900 : R), V(X1, up ? -R : 900), 8, 64, LabStage.Detail);
            }
            // streetcar rails and crosswalks, then the alley between two buildings
            foreach (float y in new[] { -22f, 22 }) s.Strip("Ref/city/rails", V(-1100, y), V(1200, y), 22, 64, LabStage.Detail + 1);
            var paint = new Color(.82f, .80f, .72f, .5f);
            for (int k = 0; k < 9; k++)
            {
                s.Tile("white", Between(X0 - 30, -R + 10 + k * 20, X0 - 8, -R + 20 + k * 20), 64, LabStage.Detail + 2, paint);
                s.Tile("white", Between(X1 + 8, -R + 10 + k * 20, X1 + 30, -R + 20 + k * 20), 64, LabStage.Detail + 2, paint);
            }
            s.Tile("Ref/city/cobbles", Between(-196, -900, -120, -W), 112, LabStage.Ground + 1);

            s.Building(Between(-820, -W - 210, -590, -W), 3, "brick_red", "gravel", "party", "rear", ("chimney", 40, 50, 27), ("vent", 150, 90, 17));
            s.Building(Between(-590, -W - 190, -400, -W), 4, "greystone", "tar", "party", "rear", ("skylight", 96, 92, 54), ("chimney", 160, 40, 27));
            s.Building(Between(-400, -W - 220, -196, -W), 3, "tenement", "gravel", "brick_red", "rear", ("water_tank", 60, 100, 58), ("vent", 150, 60, 17), ("chimney", 170, 150, 27));
            s.Building(Between(-120, -W - 200, 84, -W), 2, "club", "tar", "brick_brown", "rear", ("skylight", 70, 90, 54), ("vent", 150, 120, 17), ("chimney", 30, 160, 27));
            s.Building(Between(84, -W - 230, X0 - XW, -W), 4, "brick_brown", "gravel", "party", "rear", ("water_tank", 120, 80, 58), ("chimney", 30, 60, 27));
            s.Building(Between(X1 + XW, -W - 260, 900, -W), 5, "greystone", "tar", "greystone", "rear", ("skylight", 120, 110, 54), ("chimney", 220, 60, 27));
            s.Building(Between(-820, W, -520, W + 220), 3, "brick_brown", "tar", "party", "tenement", ("chimney", 60, 60, 27), ("skylight", 190, 110, 54));
            s.Building(Between(-520, W, -260, W + 240), 2, "brick_red", "gravel", "party", "brick_red", ("vent", 60, 50, 17), ("water_tank", 170, 120, 58));
            s.Building(Between(-260, W, -20, W + 210), 3, "tenement", "tar", "party", "brick_brown", ("chimney", 50, 60, 27), ("vent", 170, 80, 17));
            s.Building(Between(-20, W, X0 - XW, W + 230), 2, "greystone", "gravel", "brick_red", "greystone", ("skylight", 150, 100, 54), ("chimney", 240, 60, 27));
            s.Building(Between(X1 + XW, W, 900, W + 240), 3, "brick_red", "tar", "brick_red", "tenement", ("water_tank", 90, 100, 58));

            foreach (float x in new[] { -640f, -420, -220, 20, 240, 590, 800 }) s.Lamp(V(x, -R - 12));
            foreach (float x in new[] { -540f, -310, -90, 130, 540, 720 }) s.Lamp(V(x, R + 12));
            // the club's sign and two shop windows spill onto the sidewalk
            s.Light(V(-18, -W + 14), 120, .75f, new Color(1, .42f, .34f));
            s.Light(V(150, -W + 16), 90, .5f, new Color(1, .78f, .46f));
            s.Light(V(-300, -W + 16), 90, .5f, new Color(1, .78f, .46f));

            // street furniture, in both treatments
            void Thing(string name, float w, float x, float y, float turn = 0)
            {
                s.Prop("Ref/props/" + name, w, name, V(x, y), turn);
                if (w < 40) s.Round.Add((V(x, y), w * .4f));
            }
            Thing("hydrant", 15, 64, -R - 11); Thing("hydrant", 15, -160, R + 11);
            Thing("mailbox", 16, 224, -R - 13); Thing("call_box", 18, 258, -W + 13);
            Thing("trash_can", 18, 46, -W + 12); Thing("trash_can", 18, -66, R + 14); Thing("trash_can", 18, -206, -W + 12);
            Thing("newsstand", 46, 126, -W + 20); Thing("newsstand", 46, -380, -W + 20);
            Thing("crate", 26, -180, -205, .08f); Thing("crate", 26, -156, -214, -.1f); Thing("crate", 26, -182, -232, .04f);
            Thing("barrel", 20, -134, -196); Thing("barrel", 20, -134, -220);
            s.Solid.Add(Between(103, -152, 149, -121));
            s.Solid.Add(Between(-403, -152, -357, -121));
            int n = 0;
            foreach (var p in new[] { V(98, -112), V(162, -116), V(-40, -70), V(186, 72), V(-120, 120), V(-250, -118), V(60, 124), V(-340, 128), V(-150, -178), V(310, -40), V(560, 110), V(-10, 34) })
                s.Prop("Ref/decals/litter", 18, "newspaper_" + n % 6, p, n++ * 1.7f, 0, 2);
            var rnd = new System.Random(32);
            // stains, soot and rubble only: that sheet's papers and boxes would stay painted among the pixel ones
            int[] dirt = { 2, 4, 7, 8, 10, 11 };
            for (int k = 0; k < 26; k++) Grime(s, V(rnd.Next(-700, 850), rnd.Next(-150, 150)), dirt[rnd.Next(6)], (float)rnd.NextDouble() * 6);
            foreach (var p in new[] { V(-130, 50), V(250, -56), V(410, 130) }) s.Flat("Ref/decals/manhole", p, 24, LabStage.Decal + 1);
            foreach (var p in new[] { V(-20, 76), V(200, -74), V(-380, 70), V(450, -60) }) s.Flat("Ref/decals/puddle", p, 84, LabStage.Decal, 0, 0, p.x, new Color(1.3f, 1.3f, 1.3f, .42f));

            s.Car("sedan_maroon", 94, V(-110, -70), 0);
            s.Car("police", 80, V(190, 70), 180);
            s.Car("coupe_b", 80, V(-260, 70), 180);
            s.Car("sedan_black", 94, V(-420, -70), 0);
            s.Car("taxi", 80, V(0, 44), 0, 96, 1900, 1337);
            s.Car("coupe_b", 80, V(0, -42), 180, 84, 1900, 1627);
            s.Car("sedan_black", 94, V(445, 0), 90, 78, 1500, 420);

            s.Walker("gent_a", 74, 3, V(-330, -118), V(250, -118));
            s.Walker("lady_a", 66, 9, V(230, -134), V(-300, -134));
            s.Walker("worker_a", 78, 4, V(-420, 124), V(300, 124));
            s.Walker("evening_a", 60, 13, V(280, 138), V(-240, 138));
            s.Walker("gent_a", 70, 22, V(315, 110), V(315, -110), V(300, -300), V(300, 110));
            s.Person("cop", V(252, -108), 120);
            s.Person("lady_a", V(-52, -136), 20);
            s.Person("gent_a", V(-28, -132), 190);
            s.Person("bartender", V(160, -126), 170);
            s.Person("worker_a", V(-166, -186), 70);

            s.Mist(Between(-1000, -600, 1100, 600), new Color(.62f, .66f, .74f, .26f), .13f, 26, LabStage.Haze).gameObject.name = "Fog";
            s.Start = V(90, -100);
            s.Limits = Between(-780, -420, 860, 420);
            s.Shots.Add(("wide", V(30, -30), 1.2f));
            s.Shots.Add(("close", V(70, -100), 2.4f));
            s.Shots.Add(("driving", V(30, -30), .97f));     // a zoom where an art pixel is not a whole number of screen pixels
        }

        static void Grime(LabStage s, Vector2 at, int frame, float turn)
        {
            float c = Mathf.Cos(turn) * 15, d = Mathf.Sin(turn) * 15;
            (Vector2, float, Vector2) P(float x, float y) => (at + V(x * c - y * d, x * d + y * c), 0, new Vector2((frame + x * .49f + .5f) / 12f, y * .5f + .5f));
            s.Quad(LabArt.World("Ref/decals/grime"), LabStage.Decal, new[] { P(-1, -1), P(1, -1), P(1, 1), P(-1, 1) });
        }

        // ------------------------------------------------------------------ B: a speakeasy

        static void Speakeasy(LabStage s)
        {
            var room = Between(-330, -200, 330, 200);
            var brass = new Color(.62f, .46f, .2f);
            s.Lights.Room = new Color(.36f, .34f, .42f);
            s.Tile("Ref/interiors/floor_parquet", room, 128, LabStage.Ground);
            s.Tile("Ref/interiors/floor_gaming", Between(120, 40, 330, 200), 128, LabStage.Ground + 1);
            s.Tile("white", Between(117, 37, 120, 200), 64, LabStage.Ground + 2, brass);
            s.Tile("white", Between(117, 37, 330, 40), 64, LabStage.Ground + 2, brass);

            // walls with a dado, cut away at the top as the game's rooms are
            Color wood = new(.30f, .16f, .10f), paper = new(.36f, .13f, .14f), top = new(.07f, .05f, .05f);
            void Inner(Vector2 a, Vector2 b, float tone)
            {
                Panel(s, a, b, 0, 14, wood * tone, wood * tone * 1.25f);
                Panel(s, a, b, 14, 16, brass * tone, brass * tone);
                Panel(s, a, b, 16, 40, paper * tone, paper * tone * 1.1f);
            }
            Inner(V(room.xMin, room.yMin), V(room.xMax, room.yMin), 1);
            Inner(V(room.xMax, room.yMin), V(room.xMax, room.yMax), .85f);
            Inner(V(room.xMax, room.yMax), V(room.xMin, room.yMax), .7f);
            Inner(V(room.xMin, room.yMax), V(room.xMin, room.yMin), .85f);
            foreach (var r in new[] { Between(-900, -700, 900, room.yMin), Between(-900, room.yMax, 900, 700), Between(-900, room.yMin, room.xMin, room.yMax), Between(room.xMax, room.yMin, 900, room.yMax) })
            {
                s.Tile("white", r, 64, LabStage.Roofs, top, 40, 2, true);
                s.Solid.Add(r);
            }

            void Both(string name, float w, Vector2 at, float turn = 0, int? order = null) => s.Prop("Ref/interiors/" + name, w, name, at, turn, 0, order);
            Both("back_bar", 180, V(-130, -190));
            Both("bar_counter", 180, V(-130, -138));
            s.Solid.Add(Between(-220, -150, -40, -126));
            s.Solid.Add(Between(-220, -200, -40, -181));
            for (int k = 0; k < 6; k++) { Both("stool", 14, V(-202 + k * 29, -114), 0, 500); s.Round.Add((V(-202 + k * 29, -114), 3)); }
            Both("bandstand", 60, V(300, -90), 0, 10);
            Both("piano", 56, V(232, -152));
            s.Solid.Add(Between(206, -170, 260, -134));
            Both("microphone", 20, V(262, -84));
            Both("rug", 72, V(-250, 30), 0, 5);
            foreach (var p in new[] { V(-312, -182), V(-312, 182), V(96, -182), V(312, 182) }) { Both("palm", 28, p); s.Round.Add((p, 8)); }
            Both("coat_rack", 18, V(-312, 120));
            Both("coat_rack", 18, V(-312, 98));
            foreach (var p in new[] { V(-28, -128), V(112, 186), V(-318, -60) }) Both("spittoon", 9, p);

            void Table(Vector2 at, string name, float w, float reach, params float[] seats)
            {
                Both(name, w, at, 0, 450);      // whoever sits there is drawn over it, as in the game
                s.Round.Add((at, w * .34f));
                // the club tables are painted with three chairs of their own
                foreach (float deg in name == "table_club" ? new float[0] : seats)
                {
                    // the chair's back is on the far side from the table
                    Vector2 c = at + LabMap.Direction(deg * Mathf.Deg2Rad) * reach;
                    int eighth = Mathf.RoundToInt((deg + 90) / 45f) & 7;
                    s.Prop("Ref/interiors/chair", 16, "chair_" + eighth, c, (deg + 90) * Mathf.Deg2Rad, 0, 400);
                }
            }
            void Sit(string who, Vector2 at, float reach, float deg) => s.Person(who, at + LabMap.Direction(deg * Mathf.Deg2Rad) * (reach - 2), deg + 180, true);
            var tables = new[] { V(-250, 30), V(-125, 72), V(5, 12), V(-195, 146), V(15, 136), V(120, -60) };
            foreach (var t in tables) Table(t, "table_club", 56, 22);
            Table(V(225, 118), "card_table", 50, 24, 90, 270);
            // loose chairs along the wall and at the bar's end
            foreach (var (c, eighth) in new[] { (V(-60, 186), 4), (V(-38, 186), 4), (V(-316, -10), 6), (V(-316, 12), 6), (V(150, -176), 0) })
                s.Prop("Ref/interiors/chair", 16, "chair_" + eighth, c, eighth * Mathf.PI / 4, 0, 400);
            // on the tables' own chairs, which stand at 171, 44 and 287 degrees
            Sit("gent_a", tables[0], 24, 171); Sit("lady_a", tables[0], 24, 44);
            Sit("evening_a", tables[1], 24, 287); Sit("gent_a", tables[1], 24, 171);
            Sit("lady_a", tables[2], 24, 171); Sit("evening_a", tables[2], 24, 287); Sit("worker_a", tables[2], 24, 44);
            Sit("gent_a", tables[4], 24, 44);
            Sit("evening_a", tables[5], 24, 171); Sit("lady_a", tables[5], 24, 287);
            Sit("gent_a", V(225, 118), 26, 0); Sit("worker_a", V(225, 118), 26, 90); Sit("evening_a", V(225, 118), 26, 180); Sit("cop", V(225, 118), 26, 270);
            s.Person("bartender", V(-130, -162), 90);
            s.Person("worker_a", V(-173, -110), 270);
            s.Person("evening_a", V(-86, -108), 255);
            s.Person("evening_a", V(276, -82), 180);
            s.Person("gent_a", V(204, -152), 0, true);
            s.Person("cop", V(66, 84), 200);
            s.Walker("bartender", 58, 2, V(-30, -98), V(-60, 108), V(90, 70), V(60, -60));
            s.Walker("lady_a", 52, 8, V(-296, -92), V(60, -94), V(60, -30), V(-60, -60));

            // pools of warm light over the tables, the bar and the band
            void Pool(Vector2 at, float r, float e, Color c) => s.Light(at, r, e, c, false);
            var amber = new Color(1, .72f, .42f);
            foreach (var p in tables) Pool(p, 150, .78f, amber);
            Pool(V(225, 118), 150, 1.0f, new Color(1, .86f, .6f));
            foreach (float x in new[] { -190f, -130, -70 }) Pool(V(x, -158), 130, .6f, new Color(1, .78f, .48f));
            Pool(V(268, -84), 130, 1.05f, new Color(1, .84f, .82f));
            Pool(V(-280, -130), 90, .35f, new Color(.8f, .5f, .34f));
            s.Mist(Between(-320, -190, 320, 190), new Color(.72f, .64f, .58f, .15f), .42f, 30, LabStage.Haze).gameObject.name = "Fog";

            s.Start = V(-60, -60);
            s.Limits = Between(-322, -176, 322, 192);
            s.Shots.Add(("wide", V(0, 0), 1.2f));
            s.Shots.Add(("close", V(-60, -30), 2.4f));
        }

        static void Panel(LabStage s, Vector2 a, Vector2 b, float h0, float h1, Color low, Color high)
        {
            low.a = high.a = 1;
            s.Quad(LabArt.World("white", 0, true), LabStage.Walls, new[] { (a, h0, Vector2.zero), (b, h0, Vector2.zero), (b, h1, Vector2.zero), (a, h1, Vector2.zero) }, low, low, high, high);
        }
    }
}
