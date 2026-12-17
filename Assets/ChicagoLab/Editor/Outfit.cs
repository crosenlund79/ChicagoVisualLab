using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Lab.EditorTools
{
    /// <summary>A joint or a part of a figure. Right-handed space as in the original baker: forward -Z, up +Y, right +X, metres.</summary>
    public class Joint
    {
        public Vector3 Pos, Rot, Scale = Vector3.one;   // Rot in degrees, applied Y * X * Z
        public Mesh Mesh;
        public Cloth Cloth;
        public readonly List<Joint> Children = new();

        public Matrix4x4 Local
        {
            get
            {
                float x = Rot.x * Mathf.Deg2Rad, y = Rot.y * Mathf.Deg2Rad, z = Rot.z * Mathf.Deg2Rad;
                float cx = Mathf.Cos(x), sx = Mathf.Sin(x), cy = Mathf.Cos(y), sy = Mathf.Sin(y), cz = Mathf.Cos(z), sz = Mathf.Sin(z);
                Matrix4x4 ry = Matrix4x4.identity, rx = Matrix4x4.identity, rz = Matrix4x4.identity, s = Matrix4x4.identity, t = Matrix4x4.identity;
                ry.m00 = cy; ry.m02 = sy; ry.m20 = -sy; ry.m22 = cy;
                rx.m11 = cx; rx.m12 = -sx; rx.m21 = sx; rx.m22 = cx;
                rz.m00 = cz; rz.m01 = -sz; rz.m10 = sz; rz.m11 = cz;
                s.m00 = Scale.x; s.m11 = Scale.y; s.m22 = Scale.z;
                t.m03 = Pos.x; t.m13 = Pos.y; t.m23 = Pos.z;
                return t * ry * rx * rz * s;
            }
        }
    }

    /// <summary>What a part is made of.</summary>
    public class Cloth
    {
        public string Hex, Pattern;
        public Color Color;
        public float Rough, Metal;
        public int Number;
    }

    /// <summary>What somebody wears: the fields of APPEARANCES in the original's bake.gd.</summary>
    public class Outfit
    {
        public bool Woman, CollarUp, Double, Belt, Brass, Garters, BareArms;
        public float Tall = 1, Girth = 1, Length, HatSize = 1;
        public string Skin, Hair, HairCut, Hat, HatColor, HatBand, Kind, Coat, Pattern = "", Shirt = "e8e4d8", Tie, TieColor, Legs, Shoes, ShoeColor,
            Gloves, Moustache, Apron, Square;
        public string[][] Extras = Array.Empty<string[]>();

        static string[][] With(params string[] items) => Array.ConvertAll(items, i => i.Split(':'));

        /// <summary>The lab's cast: the four the comparison asks for, and three more to people the rooms.</summary>
        public static readonly Dictionary<string, Outfit> All = new()
        {
            ["mercer"] = new()
            {
                Tall = 1.03f, Girth = .98f, Skin = "d9a88a", Hair = "2e1f14", HairCut = "short", Hat = "fedora", HatColor = "5c3f29", HatBand = "17110c", HatSize = 1.12f,
                Kind = "overcoat", Coat = "3f4d66", Length = .62f, Belt = true, Double = true, CollarUp = true, Pattern = "herringbone", Shirt = "ebe6d6",
                Tie = "tie", TieColor = "9e1f19", Legs = "28282f", Shoes = "oxford", ShoeColor = "1a120c", Extras = With("scarf:d8cfb4")
            },
            ["cop"] = new()
            {
                Tall = 1.05f, Girth = 1.06f, Skin = "e0ad8c", Hair = "3f2e1f", HairCut = "short", Moustache = "3f2e1f", Hat = "police", HatColor = "1a213f",
                Kind = "greatcoat", Coat = "1f2a52", Length = .6f, Double = true, Brass = true, Shirt = "8a93a8", Legs = "171d38", Shoes = "boot", ShoeColor = "0f0d0c",
                Extras = With("star", "sam_browne", "nightstick", "holster")
            },
            ["gent_a"] = new()
            {
                Tall = 1.02f, Girth = .96f, Skin = "e2b394", Hair = "5a3b22", HairCut = "slick", Hat = "fedora", HatColor = "74787d", HatBand = "222226", HatSize = .95f,
                Kind = "suit", Coat = "6c7078", Length = .24f, Square = "f0ece0", Shirt = "eae8e0", Tie = "tie", TieColor = "2f4a7a", Legs = "6c7078", Shoes = "oxford", ShoeColor = "17110d"
            },
            ["lady_a"] = new()
            {
                Woman = true, Skin = "eab9a0", Hair = "73311a", HairCut = "bob", Hat = "small_hat", HatColor = "1a1416", HatBand = "d6ab4c",
                Kind = "coatdress", Coat = "7e1f26", Length = .6f, Belt = true, Legs = "b18c78", Shoes = "heel", ShoeColor = "2a0f0f", Gloves = "1f1919",
                Extras = With("stole:e2d8c4", "handbag:1f1919")
            },
            ["bartender"] = new()
            {
                Girth = 1.08f, Skin = "dcaa8c", Hair = "1f1712", HairCut = "slick", Moustache = "1f1712", Kind = "waistcoat", Coat = "1c1b1f", Garters = true, Apron = "eeeae0",
                Shirt = "f1ede2", Tie = "bow", TieColor = "15141a", Legs = "1c1b1f", Shoes = "oxford", ShoeColor = "0d0b0b"
            },
            ["evening_a"] = new()
            {
                Woman = true, Tall = 1.02f, Girth = .92f, Skin = "f2cdb8", Hair = "1d1614", HairCut = "waves", Kind = "gown", Coat = "a6a7b2", Length = .9f, BareArms = true,
                Legs = "a6a7b2", Shoes = "heel", ShoeColor = "a6a7b2", Gloves = "e8e4dc", Extras = With("wrap:2a2433", "pearls")
            },
            ["worker_a"] = new()
            {
                Tall = .98f, Girth = 1.02f, Skin = "d4a184", Hair = "4d3320", HairCut = "short", Hat = "flat_cap", HatColor = "4f4b42", Kind = "jacket", Coat = "6b5138", Length = .18f,
                Pattern = "tweed", Shirt = "c9c0a6", Legs = "5e5e62", Shoes = "boot", ShoeColor = "33221a", Extras = With("scarf:8a3426")
            }
        };
    }
}
