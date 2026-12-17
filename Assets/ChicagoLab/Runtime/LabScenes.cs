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
            s.Finish();
            return s;
        }

        static Vector2 V(float x, float y) => new(x, y);
        static Rect Between(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);

        // ------------------------------------------------------------------ the same four people, four ways

        public static readonly float[] LineRows = { -118, -8, 102, 212 };
        public const float CarRows = 360, SizeRow = CarRows + 400;
        /// <summary>One car at every size beside Danny, with what ChicagoUnity has now for comparison.</summary>
        public static readonly (float size, float x, string text)[] SizeLine =
            { (1, -400, "100 %  the lab so far"), (1.1f, -205, "110 %"), (1.2f, 0, "120 %"), (LabCar.GameSize, 235, "150 %  ChicagoUnity today (U005)") };
        public static readonly string[] CarRow = { "sedan_maroon", "sedan_black", "lefty", "coupe", "coupe_b", "police", "taxi" };

        static void LineUp(LabStage s)
        {
            s.Tile("Ref/city/sidewalk", Between(-1300, -700, 1300, 1300), 192, LabStage.Ground);
            for (int row = 0; row < 4; row++)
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
            foreach (float y in new[] { -190f, 150 })
                s.Light(V(x, y), 330, .62f, new Color(1, .82f, .58f));
            // south of the people: every car in every treatment, and one of each turning on the spot
            for (int style = 0; style < 4; style++)
            {
                for (int n = 0; n < CarRow.Length; n++)
                {
                    float x = -300 + n * 108 - (n > 1 ? 14 : 0);
                    var car = s.Car(CarRow[n], V(x, CarRows + style * 62), 0);
                    car.Always = (CarStyle)style;
                    car.Give = V(x - 8, 0);         // larger cars move apart
                }
            }
            for (int style = 0; style < 4; style++)
            {
                var car = s.Car("coupe", V(-270 + style * 180, CarRows + 286), 0);
                car.Always = (CarStyle)style;
                car.Spin = .42f;
            }
            foreach (var (size, x, _) in SizeLine)
            {
                s.Car("sedan_maroon", V(x, SizeRow), 0).AlwaysSize = size;
                s.Person("mercer", V(x - 20, SizeRow - 22 - 17 * size), 90);
                s.Person("lady_a", V(x + 24, SizeRow - 22 - 17 * size), 60);
            }
            foreach (float x in new[] { -360f, -120, 120, 360 })
            foreach (float y in new[] { 330f, 520, 680, 800 })
                s.Light(V(x, y), 330, .62f, new Color(1, .82f, .58f));
            s.Start = V(0, 190);
            s.Limits = Between(-520, -290, 520, 820);
            s.Shots.Add(("cars", V(8, CarRows + 140), 1.2f));
            s.Shots.Add(("carsclose", V(-196, CarRows + 93), 2.2f));
            s.Shots.Add(("wide", V(8, 47), 1.2f));
            s.Shots.Add(("close", V(-242, 47), 2.4f));
            s.Shots.Add(("sizes", V(-40, SizeRow - 20), 1.2f));
        }

        // ------------------------------------------------------------------ A: a street

        static void Street(LabStage s)
        {
            const float R = LabStage.HalfRoad, W = 156;                // half the road, and where the buildings begin
            const float X0 = 330, X1 = 490, XW = 60;    // the cross street and its sidewalks
            // yards behind the houses, seen once the roofs are off
            s.Tile("Ref/city/cobbles", Between(-1100, -900, 1200, 900), 112, LabStage.Ground - 1, new Color(.72f, .72f, .76f));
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

            var flat1 = s.Building(Between(-820, -W - 210, -640, -W), 3, "brick_red", "gravel", "party", "rear", ("chimney", 40, 50, 27), ("vent", 130, 90, 17));
            var office = s.Building(Between(-640, -W - 190, -400, -W), 4, "greystone", "tar", "party", "rear", ("skylight", 96, 92, 54), ("chimney", 190, 40, 27));
            var flat2 = s.Building(Between(-400, -W - 220, -196, -W), 3, "tenement", "gravel", "brick_red", "rear", ("water_tank", 60, 100, 58), ("vent", 150, 60, 17), ("chimney", 170, 150, 27));
            var club = s.Building(Between(-120, -W - 200, 84, -W), 2, "club", "tar", "brick_brown", "rear", ("skylight", 70, 90, 54), ("vent", 150, 120, 17), ("chimney", 30, 160, 27));
            var grocery = s.Building(Between(84, -W - 230, X0 - XW, -W), 4, "brick_brown", "gravel", "party", "rear", ("water_tank", 120, 80, 58), ("chimney", 30, 60, 27));
            var office2 = s.Building(Between(X1 + XW, -W - 260, 900, -W), 5, "greystone", "tar", "greystone", "rear", ("skylight", 120, 110, 54), ("chimney", 220, 60, 27));
            var flat3 = s.Building(Between(-820, W, -520, W + 220), 3, "brick_brown", "tar", "party", "tenement", ("chimney", 60, 60, 27), ("skylight", 190, 110, 54));
            var barber = s.Building(Between(-520, W, -260, W + 240), 2, "brick_red", "gravel", "party", "brick_red", ("vent", 60, 50, 17), ("water_tank", 170, 120, 58));
            var workshop = s.Building(Between(-260, W, -20, W + 210), 3, "tenement", "tar", "party", "brick_brown", ("chimney", 50, 60, 27), ("vent", 170, 80, 17));
            var billiards = s.Building(Between(-20, W, X0 - XW, W + 230), 2, "greystone", "gravel", "brick_red", "greystone", ("skylight", 150, 100, 54), ("chimney", 240, 60, 27));
            var flat4 = s.Building(Between(X1 + XW, W, 900, W + 240), 3, "brick_red", "tar", "brick_red", "tenement", ("water_tank", 90, 100, 58));
            // doors stand where the facade pictures have them painted
            LabRooms.Fit(s, flat1, LabRooms.Kind.Flat, true, -692);
            LabRooms.Fit(s, office, LabRooms.Kind.Office, true, -475);
            LabRooms.Fit(s, flat2, LabRooms.Kind.Flat, true, -285);
            LabRooms.Fit(s, club, LabRooms.Kind.Club, true, 8, 46);
            LabRooms.Fit(s, grocery, LabRooms.Kind.Grocery, true, 207.5f, 28);
            LabRooms.Fit(s, office2, LabRooms.Kind.Office, true, 715);
            LabRooms.Fit(s, flat3, LabRooms.Kind.Flat, false, -634.6f);
            LabRooms.Fit(s, barber, LabRooms.Kind.Barber, false, -388);
            LabRooms.Fit(s, workshop, LabRooms.Kind.Workshop, false, -143.5f, 28);
            LabRooms.Fit(s, billiards, LabRooms.Kind.Billiards, false, 105);
            LabRooms.Fit(s, flat4, LabRooms.Kind.Flat, false, 785.4f);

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

            // traffic keeps to the right; the cabriolet comes from the west and turns south at the corner
            s.Park("sedan_maroon", V(-110, R), V(0, -1), 0);
            s.Park("police", V(190, -R), V(0, 1), 180);
            s.Park("lefty", V(-246, R), V(0, -1), 0);
            s.Park("coupe", V(-8, -R), V(0, 1), 180);
            s.Park("sedan_black", V(-420, -R), V(0, 1), 180);
            s.Park("coupe_b", V(120, R), V(0, -1), 0);
            // (every lap takes 23.75 seconds, so nobody ever meets anybody at the crossing)
            s.Drive("taxi", V(0, 0), 0, 80, 1900, 1514);
            s.Drive("coupe_b", V(0, 0), 180, 80, 1900, 1564);
            s.Car("sedan_black", V(450, 0), 270, 1500 / 23.75f, 1500, 1208);
            List<(Vector2, float, float)> Corner(float size) => LabCar.Road(44, V(-900, LabStage.Lane(size)), V(372, LabStage.Lane(size)), V(372, 800));
            s.Cars.Add(s.Ride = new LabCar(s, "coupe", V(-900, 33), 0, Corner(1)[^1].Item3 / 23.75f, 0, 34, Corner));
            s.Extent = Between(-1100, -900, 1200, 900);

            s.Walker("gent_a", 74, 3, V(-330, -118), V(250, -118));
            s.Walker("lady_a", 66, 9, V(230, -134), V(-300, -134));
            s.Walker("worker_a", 78, 4, V(-420, 124), V(300, 124));
            s.Walker("evening_a", 60, 13, V(280, 138), V(-240, 138));
            s.Walker("gent_a", 70, 22, V(300, -120), V(300, -420));
            s.Person("cop", V(252, -108), 120);
            s.Person("lady_a", V(-52, -136), 20);
            s.Person("gent_a", V(-28, -132), 190);
            s.Person("bartender", V(160, -126), 170);
            s.Person("worker_a", V(-166, -186), 70);

            s.Mist(Between(-1000, -600, 1100, 600), new Color(.62f, .66f, .74f, .26f), .13f, 26, LabStage.Haze);
            s.Start = V(90, -100);
            s.Limits = Between(-780, -420, 860, 420);
            s.Shots.Add(("wide", V(30, -30), 1.2f));
            s.Shots.Add(("close", V(70, -100), 2.4f));
            s.Shots.Add(("north", V(10, -150), 1.2f));
            s.Shots.Add(("south", V(-120, 140), 1.2f));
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
            Outside(s);
            var club = s.Building(Between(-338, -208, 338, 208), 2, "club", "tar", "brick_brown", "rear", ("skylight", 150, 130, 54), ("skylight", 480, 130, 54), ("chimney", 60, 60, 27), ("vent", 330, 90, 17), ("water_tank", 590, 300, 58), ("vent", 250, 320, 17));
            club.Night = new Color(.36f, .34f, .42f);
            s.Furnish(club, "floor_parquet", new Color(.36f, .13f, .14f), new[] { ('S', 46f, 46f), ('E', 22f, 32f) }, _ => Lounge(s));
            var garage = s.Building(Between(338, -208, 594, 208), 2, "garage", "gravel", "brick_brown", "rear", ("chimney", 40, 60, 27), ("vent", 180, 150, 17));
            s.Furnish(garage, "floor_concrete", new Color(.30f, .30f, .31f), new[] { ('S', 404f, 92f), ('S', 529f, 92f), ('W', 22f, 32f) }, _ => Garage(s));
            s.Mist(Between(-700, -400, 900, 620), new Color(.62f, .66f, .74f, .26f), .13f, 26, LabStage.Haze);

            s.Start = V(-60, -60);
            s.Limits = Between(-560, -262, 800, 504);
            s.Shots.Add(("wide", V(0, 0), 1.2f));
            s.Shots.Add(("front", V(200, 240), 1.2f));
            s.Shots.Add(("garage", V(440, 70), 1.2f));
            s.Shots.Add(("garageclose", V(470, 90), 2.4f));
            s.Shots.Add(("close", V(-60, -30), 2.4f));
        }

        /// <summary>The street in front, the alley behind and the neighbours, closed for good.</summary>
        static void Outside(LabStage s)
        {
            const float kerb = 270, road = kerb + LabStage.HalfRoad * 2, middle = kerb + LabStage.HalfRoad;
            s.Tile("Ref/city/cobbles", Between(-1100, -600, 1300, kerb), 112, LabStage.Ground);
            s.Tile("Ref/city/sidewalk", Between(-1100, 208, 1300, kerb), 192, LabStage.Ground + 1);
            s.Tile("Ref/city/asphalt", Between(-1100, kerb, 1300, road), 256, LabStage.Ground + 1);
            s.Tile("Ref/city/sidewalk", Between(-1100, road, 1300, road + 62), 192, LabStage.Ground + 1);
            s.Strip("Ref/city/curb", V(1300, kerb), V(-1100, kerb), 8, 64, LabStage.Detail);
            s.Strip("Ref/city/curb", V(-1100, road), V(1300, road), 8, 64, LabStage.Detail);
            // a worn driveway from the garage doors to the street
            s.Tile("Ref/interiors/floor_concrete", Between(350, 208, 582, kerb + 4), 128, LabStage.Detail + 1, new Color(1.5f, 1.48f, 1.45f));
            s.Building(Between(-640, -208, -338, 208), 3, "greystone", "gravel", "brick_red", "rear", ("chimney", 60, 60, 27), ("skylight", 170, 200, 54));
            s.Building(Between(594, -208, 860, 208), 4, "brick_red", "tar", "brick_red", "rear", ("water_tank", 90, 120, 58), ("vent", 180, 300, 17));
            string[] faces = { "brick_red", "tenement", "brick_brown", "greystone" };
            for (int k = 0; k < 7; k++)
            {
                float x = -840 + k * 260;
                s.Building(Between(x, road + 62, x + 260, road + 270), 2 + k % 3, "brick_red", k % 2 == 0 ? "tar" : "gravel", "party", faces[k % 4], ("chimney", 60, 60, 27), ("vent", 180, 110, 17));
                s.Building(Between(x, -600, x + 260, -272), 3 + k % 2, "brick_brown", k % 2 == 0 ? "gravel" : "tar", "party", "rear", ("skylight", 120, 210, 54));
            }
            foreach (float x in new[] { -460f, -230, -30, 150, 640 }) s.Lamp(V(x, kerb - 12));
            foreach (float x in new[] { -350f, -110, 250, 470, 700 }) s.Lamp(V(x, road + 12));
            s.Light(V(46, 222), 110, .75f, new Color(1, .42f, .34f));
            void Thing(string name, float w, float x, float y)
            {
                s.Prop("Ref/props/" + name, w, name, V(x, y));
                s.Round.Add((V(x, y), w * .4f));
            }
            Thing("hydrant", 15, -90, kerb - 11); Thing("mailbox", 16, 210, kerb - 13); Thing("trash_can", 18, 320, 222); Thing("call_box", 18, -190, 221);
            foreach (var (x, y) in new[] { (-60f, -226f), (-34, -226), (-58, -252), (470, -226) }) Thing("crate", 26, x, y);
            foreach (var (x, y) in new[] { (20f, -224f), (500, -224) }) Thing("barrel", 20, x, y);
            s.Park("sedan_maroon", V(-150, kerb), V(0, 1), 180);
            s.Park("coupe", V(130, kerb), V(0, 1), 180);
            s.Park("police", V(-290, road), V(0, -1), 0);
            s.Park("lefty", V(330, road), V(0, -1), 0);
            s.Park("coupe_b", V(620, kerb), V(0, 1), 180);
            s.Ride = s.Drive("taxi", V(0, middle), 0, 90, 2000, 1250);
            s.Drive("sedan_black", V(0, middle), 180, 84, 2000, 300);
            s.Extent = Between(-1100, -600, 1300, road + 270);
            s.Walker("gent_a", 70, 4, V(-480, 250), V(330, 250));
            s.Walker("lady_a", 64, 20, V(300, 232), V(-420, 232));
            s.Walker("worker_a", 74, 9, V(-400, road + 34), V(640, road + 34));
            s.Person("cop", V(84, 226), 120);
            s.Person("evening_a", V(8, 228), 60);
        }

        /// <summary>Next door, through a door behind the gaming room: two cars, a bench and a load that isn't cough syrup.</summary>
        static void Garage(LabStage s)
        {
            s.Car("sedan_black", V(404, 112), 90);
            s.Car("coupe_b", V(529, 96), 270);
            s.Piece("workbench", 92, V(420, -187));
            s.Piece("workbench", 92, V(572, -60), 90);
            s.Piece("stove", 26, V(359, -186));
            s.Piece("safe", 20, V(575, -187));
            void Crate(float x, float y) { s.Prop("Ref/props/crate", 26, "crate", V(x, y)); s.Solid.Add(new Rect(x - 11, y - 11, 22, 22)); }
            foreach (var (x, y) in new[] { (490f, -184f), (516, -184), (542, -184), (503, -158), (529, -158), (360, -120), (360, -94) }) Crate(x, y);
            foreach (var (x, y) in new[] { (358f, -62f), (358, -40), (574, 12) }) { s.Prop("Ref/props/barrel", 20, "barrel", V(x, y)); s.Round.Add((V(x, y), 9)); }
            s.Prop("Ref/props/trash_can", 18, "trash_can", V(578, 190));
            s.Round.Add((V(578, 190), 7));
            s.Person("worker_a", V(424, -160), 270);
            s.Person("worker_a", V(446, 36), 120);
            s.Person("gent_a", V(474, 150), 200);
            s.Walker("worker_a", 60, 3, V(516, -128), V(462, -40), V(400, 20), V(462, -40));
            void Bulb(float x, float y, float r, float e) => s.Light(V(x, y), r, e, new Color(1, .84f, .6f), false);
            Bulb(420, -150, 130, .95f); Bulb(404, 70, 150, .9f); Bulb(529, 60, 150, .9f); Bulb(530, -130, 130, .7f); Bulb(460, -40, 130, .6f);
        }

        static void Lounge(LabStage s)
        {
            var room = Between(-330, -200, 330, 200);
            var brass = new Color(.62f, .46f, .2f);
            s.Tile("Ref/interiors/floor_gaming", Between(120, 40, 330, 200), 128, LabStage.Ground + 6);
            s.Tile("white", Between(117, 37, 120, 200), 64, LabStage.Ground + 7, brass);
            s.Tile("white", Between(117, 37, 330, 40), 64, LabStage.Ground + 7, brass);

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
            s.Mist(Between(-320, -190, 320, 190), new Color(.72f, .64f, .58f, .15f), .42f, 30, LabStage.Haze);
        }
    }
}
