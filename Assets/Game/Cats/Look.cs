using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    public enum Cat
    {
        Cupcake, Bruma, Lila, Balu, Bento, Tito, Pingo, Nuvem, Farofa,
        Sailor, Ginger, Rosette, Beanie, Patch, Snow
    }

    // A colour taken from the cat's own palette or from the shared trim colours.
    public enum Swatch { Fur, Marking, Dark, Ivory, Cream, Milk }

    [System.Flags]
    public enum Sides { None = 0, Left = 1, Right = 2, Both = 3 }

    // Fur patterns on the head, tested in this order. A spot replaces all the others.
    [System.Flags]
    public enum Markings { None = 0, Spot = 1, Mask = 2, Patch = 4, Blaze = 8, Bars = 16, Cap = 32 }

    public enum Garb { Jacket, SailorShirt, Waistcoat }

    public enum Epaulettes { None, Pads, Fringed }

    public enum Brows { Thin, Shaded, Bushy, White }

    public enum Hat { None, SailorCap, Beanie, Flower, Bicorne, Pencil, Toque, BigToque, Cloche, Cap }

    // Everything that makes one cat look unlike another. A new cat is one entry in Looks.
    public sealed class Look
    {
        public string Name;
        public uint Fur, Marking, Dark, Coat, Lining, Sash, Boots, Iris;
        public float Width = 1;
        public bool Smiling;
        // Only an armed cat is built with a sabre and a blade tip.
        public bool Armed;

        public int HeadSides = 48, HeadRows = 22;
        public float CheekFlare = .06f;
        public Markings Markings;
        public bool CheekStripes;
        public bool Crease = true;
        public Brows Brows;
        public bool Forelock;
        public Swatch ForelockTint = Swatch.Fur;
        public float ForelockSweep = .107f;
        public float Ruff = .072f, RuffDrop;
        public Swatch RuffTip = Swatch.Marking;

        public Swatch Muzzle = Swatch.Milk;
        public float Chin = 1, Jowls = 1;
        public bool Goatee, Muttonchops, DarkNose;

        public bool Scar;
        public float LidUpper = .081f, LidLower = .048f, EyeTilt = .019f, EyeHeight = .039f, Pupil = .02f, Lash = .293f;
        public uint Catchlight = 0xFFF4A6;

        public float EarHeight = .408f, EarBreadth = .16f, EarRake = .103f;
        public uint EarPink = 0xF6927E;
        public Sides DarkEars, Earrings;
        public bool Pendant;
        public Hat Hat;
        public float HatSide = -1;
        public bool Spectacles;

        public Garb Garb;
        public float Skirt = .282f, Waist = .238f, SashWrap = .9f;
        public bool Lapels, GoldBraid, Satchel;
        public uint? Apron;
        public Epaulettes Epaulettes;
        public bool Collar;
        public float CollarHeight = .585f, CollarWidth = .264f;
        // Length of the scarf tails. Without a scarf the cat wears a bow, tilted by BowTilt.
        public float Scarf;
        public float BowTilt = -33;
        public Swatch Paws = Swatch.Ivory;
        public float Toe = 1;

        public float TailGirth = 1, TailCurl;
        public Swatch TailMid = Swatch.Fur, TailBand = Swatch.Dark, TailTip = Swatch.Marking;

        public Vector3 Point = new(-.091f, 0, 1.036f);
        public float Guard = 1, BladeWidth = .055f;
        public bool Foil, KnuckleBow;
        public uint Steel = 0xA5DDEF;
        // Widest angle, in degrees, a thrust can turn to follow its target.
        public float ThrustAim = 44;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Looks
    {
        public static Look Of(Cat cat) => All[cat];

        static readonly Dictionary<Cat, Look> All = new()
        {
            [Cat.Cupcake] = new()
            {
                Name = "Cupcake", Fur = 0xFFF9F2, Marking = 0xBE885C, Dark = 0x4A302E, Coat = 0x233E64,
                Lining = 0xED9E3D, Sash = 0x0DBFB7, Boots = 0x522F41, Iris = 0x319CFA, Width = 1f,
                Armed = true,
                HeadSides = 80, HeadRows = 32, CheekFlare = .09f, Markings = Markings.Spot, Crease = false,
                Brows = Brows.Shaded, Forelock = true, ForelockSweep = .067f, Ruff = .104f, RuffTip = Swatch.Fur,
                Muzzle = Swatch.Fur, DarkNose = true,
                LidUpper = .086f, Catchlight = 0xB1F5FF,
                EarHeight = .456f, EarBreadth = .151f, EarRake = .112f, DarkEars = Sides.Both,
                Earrings = Sides.Left, Pendant = true,
                Skirt = .292f, SashWrap = 1.07f, Lapels = true, GoldBraid = true, Epaulettes = Epaulettes.Pads,
                Scarf = 1, Paws = Swatch.Fur, Toe = .91f,
                TailCurl = .038f, TailMid = Swatch.Dark, TailBand = Swatch.Fur, TailTip = Swatch.Dark,
                KnuckleBow = true
            },
            [Cat.Bruma] = new()
            {
                Name = "Mentor", Fur = 0x928D9F, Marking = 0xE9DBC9, Dark = 0x57546C, Coat = 0x2E405B,
                Lining = 0x6CA6A7, Sash = 0xC6363C, Boots = 0x43344A, Iris = 0xFFB82F, Width = 1.05f,
                Armed = true,
                CheekFlare = .065f, CheekStripes = true, Brows = Brows.White,
                Forelock = true, ForelockTint = Swatch.Marking, Ruff = .13f, RuffDrop = .045f,
                Muzzle = Swatch.Ivory, Goatee = true,
                Scar = true, LidUpper = .05f, LidLower = .035f, EyeTilt = .024f, EyeHeight = .032f, Pupil = .014f,
                EarHeight = .421f, EarBreadth = .156f, EarRake = .109f, EarPink = 0xCA8983,
                Hat = Hat.Bicorne,
                Lapels = true, GoldBraid = true, Epaulettes = Epaulettes.Pads, Collar = true, Scarf = .68f,
                TailGirth = .9f,
                Point = new(-.058f, 0, .995f), BladeWidth = .042f
            },
            [Cat.Lila] = new()
            {
                Name = "Swift", Fur = 0xC8AFDF, Marking = 0xF8DBDA, Dark = 0x60507D, Coat = 0x684088,
                Lining = 0xCE80A8, Sash = 0xED3A52, Boots = 0x482C58, Iris = 0xC9EB51, Width = .9f,
                Armed = true,
                CheekFlare = .045f, Markings = Markings.Cap, Brows = Brows.Bushy, Forelock = true, Ruff = .112f,
                Chin = .88f, Jowls = .91f,
                LidUpper = .052f, EyeTilt = .038f, Lash = .318f,
                EarHeight = .445f, EarBreadth = .132f, EarRake = .143f, Earrings = Sides.Both,
                Hat = Hat.Bicorne, HatSide = 1,
                Skirt = .252f, Waist = .219f, Lapels = true, Collar = true, Scarf = .81f,
                Paws = Swatch.Cream, Toe = .91f,
                TailGirth = .76f, TailCurl = .055f,
                Point = new(0, 0, 1.205f), Guard = .78f, BladeWidth = .033f, Foil = true
            },
            [Cat.Balu] = new()
            {
                Name = "Bruiser", Fur = 0xD77B38, Marking = 0xFFD9A0, Dark = 0x8A4134, Coat = 0x3F7254,
                Lining = 0xABBE6B, Sash = 0xFFBC2F, Boots = 0x493442, Iris = 0xE6D447, Width = 1.19f,
                Armed = true,
                CheekFlare = .16f, Markings = Markings.Bars, CheekStripes = true, Ruff = .077f, RuffDrop = .045f,
                Chin = 1.16f, Jowls = 1.16f,
                LidUpper = .046f, LidLower = .035f, EyeTilt = .024f,
                EarHeight = .327f, EarBreadth = .167f, EarRake = .128f,
                Hat = Hat.BigToque,
                Garb = Garb.Waistcoat, Apron = 0xFFF1D3, Epaulettes = Epaulettes.Pads, Scarf = .51f,
                Paws = Swatch.Marking,
                TailGirth = 1.28f,
                Point = new(-.135f, 0, 1.145f), Guard = 1.12f, BladeWidth = .097f, Steel = 0x9BB4CD
            },
            [Cat.Bento] = new()
            {
                Name = "Captain", Fur = 0x323044, Marking = 0xFFF1D8, Dark = 0x201E34, Coat = 0x1F2D4D,
                Lining = 0xD99B3F, Sash = 0xBD3345, Boots = 0x332339, Iris = 0xCED842, Width = 1.12f,
                Armed = true,
                CheekFlare = .13f, Crease = false, Brows = Brows.White, Forelock = true,
                Ruff = .109f, RuffDrop = .045f, RuffTip = Swatch.Fur,
                Muzzle = Swatch.Ivory, Chin = 1.16f, Muttonchops = true,
                LidUpper = .05f, LidLower = .035f, EyeTilt = .024f, EyeHeight = .032f, Pupil = .014f,
                EarHeight = .396f, EarBreadth = .173f, EarRake = .108f, EarPink = 0xCA8983, Earrings = Sides.Right,
                Skirt = .313f, Lapels = true, GoldBraid = true, Epaulettes = Epaulettes.Fringed,
                Collar = true, CollarHeight = .625f, CollarWidth = .294f, BowTilt = 21,
                TailGirth = 1.14f,
                Point = new(-.155f, 0, 1.331f), Guard = 1.21f, BladeWidth = .071f, KnuckleBow = true, ThrustAim = 27
            },
            [Cat.Tito] = new()
            {
                Name = "Boat seller", Fur = 0xEA8738, Marking = 0xFFDFB8, Dark = 0x9C4230, Coat = 0x35577C,
                Lining = 0xEFB569, Sash = 0xDE372D, Boots = 0x683835, Iris = 0xF9C438, Width = 1.02f,
                Smiling = true, Markings = Markings.Bars, CheekStripes = true, Forelock = true,
                Hat = Hat.Pencil, Garb = Garb.SailorShirt, Apron = 0xA65D38, Paws = Swatch.Marking
            },
            [Cat.Pingo] = new()
            {
                Name = "Villager", Fur = 0xEFA043, Marking = 0xFFE2B7, Dark = 0xA45135, Coat = 0x4976A0,
                Lining = 0x93C7C6, Sash = 0xEE6944, Boots = 0x4C4054, Iris = 0xAFC747, Width = .96f,
                Smiling = true, Markings = Markings.Bars, CheekStripes = true,
                Hat = Hat.Toque, Garb = Garb.SailorShirt, Apron = 0xFFF1D3, Paws = Swatch.Marking
            },
            [Cat.Nuvem] = new()
            {
                Name = "Villager", Fur = 0xA7A6BF, Marking = 0xFFF0E1, Dark = 0x695977, Coat = 0x984E80,
                Lining = 0xE2A2AA, Sash = 0xFFD178, Boots = 0x56395E, Iris = 0xF3BA58, Width = .97f,
                Markings = Markings.Cap, Hat = Hat.Cloche, Spectacles = true
            },
            [Cat.Farofa] = new()
            {
                Name = "Villager", Fur = 0xC86838, Marking = 0xFFD495, Dark = 0x81373B, Coat = 0x38806F,
                Lining = 0xB7CA78, Sash = 0xEC7049, Boots = 0x613C39, Iris = 0xC9DB52, Width = 1.03f,
                Markings = Markings.Bars, CheekStripes = true, Hat = Hat.Cap, Satchel = true, Paws = Swatch.Marking
            },
            [Cat.Sailor] = new()
            {
                Name = "Sailor", Fur = 0xF0D2AD, Marking = 0xFFF1CD, Dark = 0x643F4B, Coat = 0x25456C,
                Lining = 0xA2D8DA, Sash = 0x11B59E, Boots = 0x503347, Iris = 0x6EC7E3, Width = 1.1f,
                Markings = Markings.Mask, DarkEars = Sides.Both, Hat = Hat.SailorCap, Garb = Garb.SailorShirt
            },
            [Cat.Ginger] = new()
            {
                Name = "Ginger", Fur = 0xD0652F, Marking = 0xFFE4AC, Dark = 0x74352C, Coat = 0xAC3343,
                Lining = 0xF0AC47, Sash = 0xFFD053, Boots = 0x6D3C37, Iris = 0xB7D859, Width = .94f,
                Smiling = true, Markings = Markings.Bars, CheekStripes = true, Forelock = true, Paws = Swatch.Marking
            },
            [Cat.Rosette] = new()
            {
                Name = "Rosette", Fur = 0x343450, Marking = 0xFFF4DA, Dark = 0x25223D, Coat = 0xE69B3C,
                Lining = 0xFED67F, Sash = 0xCC3556, Boots = 0x48334F, Iris = 0x97DF9C, Width = .93f,
                Markings = Markings.Blaze, Hat = Hat.Flower
            },
            [Cat.Beanie] = new()
            {
                Name = "Beanie", Fur = 0x9AA4B3, Marking = 0xF2E5DA, Dark = 0x4F526A, Coat = 0x296D60,
                Lining = 0xABDDB2, Sash = 0xE8703A, Boots = 0x574139, Iris = 0xECB848, Width = 1.14f,
                Smiling = true, Markings = Markings.Bars, CheekStripes = true, Hat = Hat.Beanie, Paws = Swatch.Marking
            },
            [Cat.Patch] = new()
            {
                Name = "Patch", Fur = 0xEAC092, Marking = 0xFFF2D9, Dark = 0x733C34, Coat = 0x393C71,
                Lining = 0xEB935D, Sash = 0xF16E8F, Boots = 0x4B2943, Iris = 0x7CCFBA, Width = 1.01f,
                Markings = Markings.Patch, DarkEars = Sides.Right, Lapels = true
            },
            [Cat.Snow] = new()
            {
                Name = "Snow", Fur = 0xFFF2E1, Marking = 0xFFEBE3, Dark = 0xC48988, Coat = 0x815DAC,
                Lining = 0xEBB4B1, Sash = 0xF7BE52, Boots = 0x4D3D6E, Iris = 0x7BB5DD, Width = .92f,
                Smiling = true, Forelock = true
            }
        };
    }
}
