using System;
using UnityEngine;

namespace Chicago.Lab
{
    /// <summary>
    /// What stands inside the street's houses. Each is laid out from its front door: x along the front, d how far in, so the
    /// same flat fits a house on either side of the street.
    /// </summary>
    public class LabRooms
    {
        readonly LabStage s;
        readonly Rect r;
        readonly bool south;        // the front door is on the south side
        float W => r.width;
        float D => r.height;

        LabRooms(LabStage stage, Rect inner, bool frontSouth) { s = stage; r = inner; south = frontSouth; }

        public enum Kind { Flat, Office, Grocery, Barber, Workshop, Billiards, Club }

        static readonly Color Green = new(.20f, .29f, .24f), Blue = new(.23f, .27f, .36f), Cream = new(.46f, .41f, .32f), Rose = new(.42f, .26f, .26f), Red = new(.36f, .13f, .14f);

        /// <summary>Opens a house on the street: door at `at` on its front.</summary>
        public static void Fit(LabStage s, LabBuilding b, Kind kind, bool frontSouth, float at, float width = 32)
        {
            var (floor, paper) = kind switch
            {
                Kind.Flat => ("floor_boards", ((int)b.Area.x & 1) == 0 ? Green : Rose),
                Kind.Office => ("floor_boards", Cream),
                Kind.Grocery => ("floor_tile", Cream),
                Kind.Barber => ("floor_tile", Green),
                Kind.Workshop => ("floor_concrete", Blue),
                Kind.Billiards => ("floor_boards", Green),
                _ => ("floor_carpet", Red)
            };
            s.Furnish(b, floor, paper, new[] { (frontSouth ? 'S' : 'N', at, width) }, inner =>
            {
                var f = new LabRooms(s, inner, frontSouth);
                switch (kind)
                {
                    case Kind.Flat: f.Flat(); break;
                    case Kind.Office: f.Office(); break;
                    case Kind.Grocery: f.Grocery(); break;
                    case Kind.Barber: f.Barber(); break;
                    case Kind.Workshop: f.Workshop(); break;
                    case Kind.Billiards: f.Billiards(); break;
                    default: f.Club(); break;
                }
            });
        }

        // ------------------------------------------------------------------ from the front door's point of view

        Vector2 P(float x, float d) => new(r.center.x + x, south ? r.yMax - d : r.yMin + d);
        /// <summary>0: its back to the far wall; 90: to the right on the map; 270: to the left; 180: to the street.</summary>
        int T(int turn) => south ? turn : (540 - turn) % 360;
        void Put(string name, float w, float x, float d, int turn = 0, bool solid = true) => s.Piece(name, w, P(x, d), T(turn), solid, name == "rug" ? 5 : null);
        void Seat(float x, float d, int turn) => s.Prop("Ref/interiors/chair", 16, "chair_" + T(turn) / 45, P(x, d), T(turn) * Mathf.Deg2Rad, 0, 400);
        void Who(string who, float x, float d, float towards, bool seated = false) => s.Person(who, P(x, d), south ? towards : -towards, seated);
        void Lamp(float x, float d, float radius = 130, float energy = .85f) => s.Light(P(x, d), radius, energy, new Color(1, .76f, .48f), false);
        void Thing(string name, float w, float x, float d, float round)
        {
            s.Prop("Ref/props/" + name, w, name, P(x, d));
            s.Round.Add((P(x, d), round));
        }
        void Across(float d, params float[] gaps) => s.Partition(P(-W / 2, d), P(W / 2, d), Array.ConvertAll(gaps, g => r.center.x + g));
        void Along(float x, float d0, float d1, params float[] gaps) => s.Partition(P(x, d0), P(x, d1), Array.ConvertAll(gaps, g => P(0, g).y));
        void Floor(string name, float x0, float x1, float d0, float d1)
        {
            Vector2 a = P(x0, d0), b = P(x1, d1);
            s.Tile("Ref/interiors/" + name, Rect.MinMaxRect(a.x, Mathf.Min(a.y, b.y), b.x, Mathf.Max(a.y, b.y)), 128, LabStage.Ground + 5);
        }

        // ------------------------------------------------------------------ the rooms

        void Flat()
        {
            float h = W / 2, mid = Mathf.Round(D * .5f);
            bool wide = W > 230;
            Floor("floor_carpet", -h, h, 0, mid);
            Floor("floor_tile", 0, h, mid, D);
            Across(mid, -W * .25f, W * .25f);
            Along(0, mid, D);
            Put("rug", 72, -h + 58, mid * .5f, 0, false);
            Put("couch", 52, -h + 11, mid * .5f, 270);
            Put("side_table", 30, -h + 50, mid * .5f);
            Put("armchair", 22, h - 14, mid * .26f, 90);
            Put("sideboard", 56, h - 12, mid * .66f, 90);
            s.Prop("Ref/interiors/radio", 18, "radio", P(h - 12, mid * .5f), 0, 0, 3000);
            Put("coat_rack", 18, -h + 11, 10);
            if (wide) { Put("palm", 28, h - 18, mid - 18); Put("cabinet", 30, -h + 18, mid - 15); }
            Put("bed", 34, -h + 20, D - 33);
            if (wide) Put("wardrobe", 46, -h + 66, D - 13); else Put("cabinet", 30, -h + 56, D - 13);
            Put("radiator", 44, -14, mid + (D - mid) * .55f, 90);
            Put("flat_table", 50, W * .25f, mid + (D - mid) * .48f);
            Put("stove", 26, h - 14, D - 13);
            Put("cabinet", 30, h - 46, D - 13);
            Who("lady_a", h - 24, D - 34, -60);
            Who("gent_a", h - 18, mid * .26f, 180, true);
            Lamp(-h + 50, mid * .5f); Lamp(h - 40, mid * .5f, 110, .6f); Lamp(W * .25f, mid + (D - mid) * .5f, 120, .95f); Lamp(-W * .25f, D - 30, 90, .5f);
        }

        void Office()
        {
            float h = W / 2, mid = Mathf.Round(D * .52f);
            Across(mid, W * .3f);
            Put("desk", 72, -W * .12f, mid * .62f);
            Seat(-W * .12f, mid * .62f + 27, 0);
            for (int k = 0; k < 3; k++) Put("filing_cabinet", 22, -h + 11, 18 + k * 23, 270);
            Put("armchair", 22, h - 14, 24, 90);
            Put("armchair", 22, h - 14, 50, 90);
            Put("coat_rack", 18, h - 12, mid - 14);
            Put("radiator", 44, -h + 30, 9, 180);
            Put("desk", 72, -W * .16f, D - 44);
            Seat(-W * .16f, D - 17, 0);
            Put("safe", 20, h - 13, D - 13);
            Put("filing_cabinet", 22, h - 38, D - 12);
            Put("palm", 28, -h + 17, mid + 20);
            Who("gent_a", -W * .12f, mid * .62f + 27, 90, true);
            Who("cop", W * .12f, 34, -120);
            Who("evening_a", -W * .16f, D - 17, 90, true);
            Lamp(-W * .12f, mid * .55f, 130, 1); Lamp(h - 24, 36, 90, .5f); Lamp(-W * .16f, D - 44, 120, .9f);
        }

        void Grocery()
        {
            float h = W / 2, mid = Mathf.Round(Mathf.Min(D * .64f, 138));
            Across(mid, -W * .22f);
            Floor("floor_boards", -h, h, mid, D);
            Put("shop_counter", 96, h - 56, 80, 90);
            Put("shelf_grocery", 118, h - 11, 72, 90);
            Put("produce", 60, -h + 14, 38, 270);
            Put("sacks", 28, -h + 17, 88);
            Thing("barrel", 20, -h + 13, mid - 14, 9);
            Put("shelf_grocery", 118, -h + 61, D - 11);
            foreach (var (x, d) in new[] { (h - 18f, D - 18f), (h - 18, D - 45), (h - 45, D - 46) }) Thing("crate", 26, x, d, 12);
            Thing("barrel", 20, -h + 13, D - 36, 9);
            Who("bartender", h - 34, 82, 180);
            Who("lady_a", 2, 66, 0);
            Who("gent_a", -h + 40, 46, 180);
            Who("worker_a", h - 76, D - 38, 0);
            Lamp(0, 60, 140, 1); Lamp(h - 34, 96, 110, .6f); Lamp(0, D - 34, 100, .55f);
        }

        void Barber()
        {
            float h = W / 2, mid = Mathf.Round(D * .6f), x = W > 230 ? -12 : 0;
            Across(mid, W * .41f);
            Floor("floor_boards", -h, h, mid, D);
            Put("barber_counter", 150, x, mid - 14);
            foreach (float k in new[] { -48f, 0, 48 }) Put("barber_chair", 32, x + k, mid - 52, 270);
            for (int k = 0; k < 4; k++) Seat(-h + 10, 24 + k * 19, 270);
            Put("coat_rack", 18, h - 12, 12);
            Put("cabinet", 30, h - 14, 46, 90);
            s.Prop("Ref/interiors/radio", 18, "radio", P(h - 14, 46), 0, 0, 3000);
            Put("card_table", 50, -h * .35f, mid + (D - mid) * .5f);
            Put("bed", 34, -h + 33, D - 20, 90);
            Put("stove", 26, h - 16, D - 14);
            Thing("crate", 26, h - 46, D - 16, 12);
            Who("gent_a", x, mid - 52, 90, true);
            Who("bartender", x + 24, mid - 50, 180);
            Who("worker_a", -h + 13, 43, 0, true);
            Who("cop", -h * .35f + 26, mid + (D - mid) * .5f, 180, true);
            Who("worker_a", -h * .35f - 26, mid + (D - mid) * .5f, 0, true);
            Lamp(x - 40, mid - 46, 120, .95f); Lamp(x + 50, mid - 46, 120, .95f); Lamp(-h * .35f, mid + (D - mid) * .5f, 110, .9f);
        }

        void Workshop()
        {
            float h = W / 2;
            Put("workbench", 92, -h + 14, 70, 270);
            Put("workbench", 92, 6, D - 14);
            Put("workbench", 92, h - 14, 66, 90);
            Put("stove", 26, -h + 15, D - 14);
            foreach (var (x, d) in new[] { (h - 18f, D - 18f), (h - 18, D - 45), (h - 45, D - 44) }) Thing("crate", 26, x, d, 12);
            foreach (var (x, d) in new[] { (-h + 14f, 14f), (-h + 14, 136) }) Thing("barrel", 20, x, d, 9);
            Put("sacks", 28, -20, 84);
            Who("worker_a", 8, D - 40, 90);
            Who("worker_a", -h + 38, 74, 180);
            Lamp(0, 70, 150, .9f); Lamp(6, D - 36, 110, .8f);
        }

        void Billiards()
        {
            float h = W / 2, x = Mathf.Min(62, h - 66);
            foreach (float k in new[] { -x, x }) { Put("billiard_table", 96, k, 84); Lamp(k, 84, 115, 1.05f); }
            Put("sideboard", 56, -h + 34, D - 12);
            Put("couch", 52, 30, D - 12);
            Put("armchair", 22, 72, D - 14);
            Put("side_table", 30, h - 20, D - 20);
            Put("coat_rack", 18, -h + 11, 11);
            Put("palm", 28, h - 17, 17);
            foreach (float d in new[] { 140f, 160 }) Seat(-h + 10, d, 270);
            foreach (float k in new[] { 12f, -12 }) { s.Piece("stool", 14, P(-h + 80 + k, D - 24), 0, false, 500); }
            Who("gent_a", -x - 20, 124, -90); Who("worker_a", x + 30, 44, 90); Who("evening_a", 0, 92, 10); Who("bartender", -h + 34, D - 34, -90);
            Who("cop", 34, D - 15, 90, true);
            Lamp(-h + 50, D - 30, 110, .6f); Lamp(40, D - 24, 100, .55f);
        }

        void Club()
        {
            float h = W / 2;
            void Table(float x, float d) { s.Prop("Ref/interiors/table_club", 56, "table_club", P(x, d), 0, 0, 450); s.Round.Add((P(x, d), 17)); Lamp(x, d, 110, .8f); }
            Table(-h + 36, 46); Table(-h + 36, 112); Table(h - 40, 92);
            Put("sideboard", 56, -h + 40, D - 12);
            s.Prop("Ref/interiors/piano", 56, "piano", P(h - 36, D - 30));
            s.Solid.Add(new Rect(P(h - 36, D - 30) - new Vector2(27, 17), new Vector2(54, 34)));
            Put("palm", 28, h - 16, 16); Put("palm", 28, 8, D - 16);
            // chairs at 171, 44 and 287 degrees belong to the table's own picture
            void Sit(string who, float x, float d, float deg) => s.Person(who, P(x, d) + LabMap.Direction(deg * Mathf.Deg2Rad) * 22, deg + 180, true);
            Sit("gent_a", -h + 36, 46, 171); Sit("lady_a", -h + 36, 46, 44); Sit("evening_a", -h + 36, 112, 287); Sit("lady_a", h - 40, 92, 171); Sit("gent_a", h - 40, 92, 44);
            Who("bartender", -h + 40, D - 36, -90);
            Who("evening_a", h - 66, D - 34, 0, true);
            Lamp(-h + 44, D - 26, 100, .7f); Lamp(h - 40, D - 34, 100, .75f);
        }
    }
}
