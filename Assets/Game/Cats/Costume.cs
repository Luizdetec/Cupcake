using UnityEngine;
using static UnityEngine.Mathf;

namespace Mare
{
    public sealed partial class CatRig
    {
        static readonly Color32 InkDark = C(0x261F32), Ivory = C(0xFFF1D3), Gold = C(0xF3AB46);
        static readonly Color32 Brass = C(0xBA6A33), Glint = C(0xFFF4A6), Cream = C(0xFFE0BB), Milk = C(0xFFE6C6);

        static Color32 C(uint rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static Color32 Tone(Color32 c, float k) => new((byte)Min(255, c.r * k),
            (byte)Min(255, c.g * k), (byte)Min(255, c.b * k), 255);

        sealed partial class Costume
        {
            public readonly string Name;
            public readonly Look Look;
            public readonly Mesh Body, Weapon;
            public readonly Anchor[] Rig = new Anchor[(int)Bone.Count];
            public readonly float Width, Shoulder;
            public readonly Vector3 Point;
            readonly Color32 fur, marking, dark, coat, lining, sash, boots, iris;
            readonly float ribbon, cheek, cheekFlare;

            public Costume(Look look)
            {
                Look = look;
                Name = look.Name; Width = look.Width;
                (fur, marking, dark, coat, lining, sash, boots, iris) = (C(look.Fur), C(look.Marking), C(look.Dark),
                    C(look.Coat), C(look.Lining), C(look.Sash), C(look.Boots), C(look.Iris));
                Shoulder = .265f * Width;
                cheek = .398f + .127f * (Width - 1);
                cheekFlare = look.CheekFlare;
                ribbon = look.Scarf;
                Point = look.Point;
                Assemble();
                var g = new Geometry(Rig);
                Jacket(g);
                Head(g);
                for (int side = -1; side <= 1; side += 2)
                {
                    Ear(g, side);
                    Eye(g, side);
                    Sleeve(g, side);
                    Boot(g, side);
                }
                Tail(g);
                if (ribbon > 0) Scarf(g);
                Body = g.Finish(Name + " • costume");
                if (look.Armed) Weapon = Blade();
            }

            Color32 Pick(Swatch swatch) => swatch switch
            {
                Swatch.Fur => fur, Swatch.Marking => marking, Swatch.Dark => dark,
                Swatch.Ivory => Ivory, Swatch.Cream => Cream, _ => Milk
            };

            static bool On(Sides sides, int side) => (sides & (side < 0 ? Sides.Left : Sides.Right)) != 0;

            void Jacket(Geometry g)
            {
                g.Attach(Bone.Coat);
                float w = Width;
                var thread = Look.GoldBraid ? Gold : lining;
                var seam = Tone(coat, .75f);
                var vest = Look.Garb == Garb.SailorShirt ? Ivory : Look.Garb == Garb.Waistcoat ? Tone(lining, .91f) : coat;
                var belt = Tone(boots, .83f);
                float skirt = Look.Skirt;
                float waist = Look.Waist;
                g.Profile(20,
                    new(-.064f, .207f * w, .151f, seam, -.017f),
                    new(-.049f, skirt * w, .175f, seam, -.019f),
                    new(-.033f, skirt * w, .178f, thread, -.017f),
                    new(-.018f, (skirt - .004f) * w, .176f, coat, -.015f),
                    new(.09f, waist * w, .167f, coat),
                    new(.135f, .224f * w, .164f, seam),
                    new(.18f, .227f * w, .167f, vest),
                    new(.302f, .259f * w, .196f, vest),
                    new(.399f, .255f * w, .183f, vest),
                    new(.456f, .211f * w, .157f, vest),
                    new(.523f, .141f, .123f, fur));
                g.Profile(20, new(.068f, .248f * w, .177f, belt),
                    new(.083f, .252f * w, .18f, boots), new(.143f, .242f * w, .178f, belt),
                    new(.154f, .226f * w, .169f, Tone(boots, 1.45f)));
                g.Profile(14, new(.42f, .154f, .124f, fur), new(.669f, .124f, .11f, fur));

                if (Look.Garb == Garb.SailorShirt)
                {
                    for (int k = 0; k < 4; ++k)
                    {
                        float h = .166f + .073f * k;
                        float r = .165f + .034f * Sin((h - .13f) * 9.5f);
                        g.Profile(20, new(h, .265f * w, r, coat), new(h + .033f, .264f * w, r + .006f, coat));
                    }
                }
                if (Look.Lapels)
                {
                    g.Profile(12, new(.18f, .019f, .019f, Cream, .17f), new(.255f, .077f, .044f, Ivory, .17f),
                        new(.353f, .106f, .056f, Cream, .164f), new(.453f, .109f, .05f, Ivory, .142f));
                    for (int r = 0; r < 3; ++r)
                    {
                        float h = .272f + .055f * r;
                        g.Blob(new(0, h, .209f - .004f * r), .063f + .009f * r, .035f, .022f, Ivory, 0, 10);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * w;
                        var a = new Vector3(.061f * x, .182f, .189f);
                        var b = new Vector3(.188f * x, .391f, .15f);
                        var c = new Vector3(.114f * x, .449f, .171f);
                        var fold = new Vector3(.067f * x, .327f, .213f);
                        g.Quad(a, b, c, fold, new Vector3(side * .26f, .09f, 1).normalized, Tone(coat, 1.3f));
                        g.Bar(a, b, .011f, thread);
                        g.Bar(b, c, .011f, thread);
                        g.Curve(c, new(.048f * x, .399f, .212f), fold, .01f, .003f, thread, .63f);
                        for (int k = 0; k < 2; ++k)
                            g.Blob(new((.124f + .039f * k) * x, .217f + .067f * k, .161f),
                                .019f, .019f, .014f, Gold, 0, 8);
                        g.Curve(new(.13f * x, .034f, -.157f), new(.073f * x, .28f, -.211f),
                            new(.178f * x, .399f, -.122f), .006f, .009f, Tone(lining, .93f));
                        g.Bar(new(.102f * x, .389f, -.166f), new(0, .211f, -.202f), .009f, thread);
                    }
                    var star = new Vector3(0, .315f, -.205f);
                    g.Blob(star, .052f, .052f, .01f, Gold, 0, 10);
                    g.Blob(star + Vector3.back * .008f, .036f, .036f, .01f, coat, 0, 10);
                    g.Diamond(star + Vector3.back * .021f, .02f, .072f, Glint);
                }
                if (Look.Apron is uint cloth)
                {
                    var apron = C(cloth);
                    g.Profile(14, new(-.048f, .214f, .042f, Tone(apron, .83f), .147f),
                        new(-.024f, .231f, .054f, apron, .155f), new(.141f, .175f, .05f, apron, .163f),
                        new(.281f, .153f, .041f, apron, .175f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        g.Bar(new(.13f * side, .254f, .206f), new(.179f * side, .458f, .136f), .029f, boots);
                        g.Blob(new(.132f * side, .283f, .219f), .021f, .021f, .012f, Gold, 0, 8);
                    }
                    g.Curve(new(-.142f, .144f, .192f), new(0, .077f, .245f), new(.14f, .144f, .192f), .009f, .008f, boots);
                }
                else
                {
                    g.Blob(new(0, .113f, .178f), .067f, .052f, .019f, Gold);
                    g.Blob(new(0, .113f, .19f), .044f, .033f, .014f, boots);
                    g.Diamond(new(0, .113f, .207f), .022f, .031f, Gold);
                }
                if (Look.Satchel)
                {
                    g.Curve(new(-.19f, .449f, .11f), new(0, .242f, .328f), new(.236f, .074f, .08f), .034f, .032f, boots);
                    g.Curve(new(-.19f, .449f, -.11f), new(0, .266f, -.328f), new(.234f, .083f, -.092f), .034f, .033f, boots);
                    g.Blob(new(.222f, .019f, .12f), .148f, .143f, .086f, boots, 8);
                    g.Blob(new(.218f, .062f, .165f), .141f, .075f, .056f, C(0xC3753C), 8);
                    g.Diamond(new(.215f, .032f, .221f), .031f, .042f, Gold);
                }

                float wrap = Look.SashWrap;
                g.Profile(24, new(.409f, .183f * wrap, .177f, Tone(sash, .55f)),
                    new(.446f, .253f * wrap, .217f, Tone(sash, .78f), 0, 0, -.115f),
                    new(.491f, .265f * wrap, .228f, sash, 0, 0, -.071f),
                    new(.52f, .249f * wrap, .218f, Tone(sash, .78f), 0, 0, .008f),
                    new(.548f, .261f * wrap, .221f, Tone(sash, 1.16f), 0, 0, .084f),
                    new(.589f, .214f * wrap, .191f, sash, 0, 0, .138f),
                    new(.605f, .14f, .14f, Tone(sash, .73f)));
                if (Look.Collar)
                    StandingCollar(g, thread);
                if (ribbon > 0)
                {
                    g.Blob(new(-.19f, .548f, -.154f), .104f, .088f, .083f, Tone(sash, .81f), -12);
                    g.Curve(new(.224f, .562f, .084f), new(.089f, .416f, .36f),
                        new(-.193f, .492f, .136f), .038f, .059f, Tone(sash, 1.06f), .74f, 10, 9);
                }
                else
                {
                    for (int side = -1; side <= 1; side += 2)
                        g.Blob(new(.081f * side, .431f, .207f), .09f, .054f, .036f, sash,
                            Look.BowTilt * side);
                    g.Blob(new(0, .444f, .228f), .051f, .058f, .051f, Tone(sash, 1.16f));
                }
            }

            void StandingCollar(Geometry g, Color32 braid)
            {
                const int sections = 18;
                float high = Look.CollarHeight;
                float width = Look.CollarWidth;
                for (int side = -1; side <= 1; side += 2)
                {
                    int start = g.Count;
                    for (int i = 0; i <= sections; ++i)
                    {
                        float a = Lerp(.68f, 2 * PI - .68f, i / (float)sections);
                        float x = Sin(a), z = Cos(a);
                        float y = high - .055f * Max(0, z);
                        var normal = new Vector3(x, -.19f, z).normalized * side;
                        float shell = .004f * side;
                        g.Add(new(x * (.207f + shell), .426f, z * (.189f + shell)), normal, Tone(coat, .76f));
                        g.Add(new(x * (width + shell - .006f), y - .024f, z * (.249f + shell)), normal, Tone(coat, 1.21f));
                        g.Add(new(x * (width + shell), y - .013f, z * (.251f + shell)), normal, Tone(braid, .82f));
                        g.Add(new(x * (width + shell), y, z * (.252f + shell)), normal, braid);
                    }
                    g.Join(start, sections + 1, 4, false);
                }
            }

            void Sleeve(Geometry g, int side)
            {
                g.Attach(side < 0 ? Bone.SleeveL : Bone.SleeveR);
                float w = Sqrt(Width);
                bool shirt = Look.Garb == Garb.SailorShirt;
                var textile = shirt ? Ivory : coat;
                var braid = Look.GoldBraid ? Gold : lining;
                g.Profile(12, new(-.324f, .085f, .083f, textile, joint: 1),
                    new(-.276f, .088f, .084f, textile, joint: .93f),
                    new(-.231f, .087f * w, .089f, Tone(textile, .83f), joint: .46f),
                    new(-.194f, .089f * w, .091f, textile, joint: .09f),
                    new(-.141f, .102f * w, .102f, textile),
                    new(-.081f, .124f * w, .119f, shirt ? coat : Tone(coat, 1.21f)),
                    new(-.011f, .117f * w, .119f, textile),
                    new(.052f, .079f, .086f, textile), new(.067f, .018f, .018f, textile));
                if (Look.Epaulettes != Epaulettes.None)
                {
                    bool captain = Look.Epaulettes == Epaulettes.Fringed;
                    var pad = captain ? Gold : Tone(coat, 1.3f);
                    float cap = captain ? 1.18f : 1.06f;
                    float offset = (captain ? .024f : .014f) * side;
                    g.Profile(14, new(-.077f, .126f * w, .129f, Tone(braid, .71f), 0, offset, .25f * side),
                        new(-.058f, .131f * w * cap, .135f, braid, 0, offset, .23f * side),
                        new(-.035f, .131f * w * cap, .135f, pad, 0, offset, .22f * side),
                        new(.029f, .12f * w * cap, .124f, pad, 0, offset, .15f * side),
                        new(.071f, .079f, .078f, pad),
                        new(.081f, .02f, .02f, pad));
                    if (captain)
                        for (int k = -3; k <= 3; ++k)
                        {
                            float a = k * .435f;
                            Vector3 edge = new(.166f * Cos(a) * side, -.025f, .128f * Sin(a));
                            g.Curve(edge, edge + new Vector3(.018f * side, -.057f, 0),
                                edge + new Vector3(.003f * side, -.107f, -.007f), .016f, .007f,
                                k % 2 == 0 ? Gold : Brass, .9f, 4, 5);
                        }
                    else
                        g.Diamond(new(0, -.016f, .14f), .023f, .036f, Gold);
                }
                g.Attach(side < 0 ? Bone.CuffL : Bone.CuffR);
                g.Profile(12, new(-.174f, .076f, .073f, boots), new(-.156f, .101f, .096f, braid),
                    new(-.14f, .106f, .101f, braid), new(-.126f, .106f, .103f, boots),
                    new(-.067f, .096f, .094f, Tone(boots, 1.17f)), new(-.052f, .093f, .092f, braid),
                    new(-.044f, .086f, .087f, boots));
                var paw = Pick(Look.Paws);
                g.Blob(new(0, -.211f, .008f), .081f, .09f, .076f, paw);
                g.Blob(new(-side * .049f, -.207f, .058f), .043f, .047f, .039f, paw, 0, 8);
                for (int k = -1; k <= 1; ++k)
                    g.Blob(new(k * .041f, -.261f, .038f), .03f, .034f, .032f, paw, 0, 8);
            }

            void Boot(Geometry g, int side)
            {
                float w = Sqrt(Width);
                var trim = Look.GoldBraid ? Gold : lining;
                var pants = Tone(coat, .73f);
                g.Attach(side < 0 ? Bone.ThighL : Bone.ThighR);
                g.Profile(14, new(-.282f, .08f, .079f, pants, joint: 1),
                    new(-.228f, .096f * w, .1f, pants, joint: .5f),
                    new(-.171f, .113f * w, .113f, Tone(pants, 1.22f), joint: .05f),
                    new(-.076f, .126f * w, .129f, pants), new(.06f, .109f * w, .11f, pants));
                g.Attach(side < 0 ? Bone.ShinL : Bone.ShinR);
                g.Profile(14, new(-.245f, .082f, .08f, boots), new(-.184f, .097f, .093f, boots),
                    new(-.12f, .09f, .092f, Tone(boots, 1.27f)), new(-.06f, .109f, .103f, boots),
                    new(-.039f, .128f * w, .126f, Tone(boots, 1.35f), 0, 0, .056f * side),
                    new(.013f, .116f * w, .117f, Tone(boots, 1.18f), 0, 0, .07f * side),
                    new(.024f, .112f * w, .116f, trim, 0, 0, .062f * side));
                g.Bar(new(-.053f, -.078f, .085f), new(.053f, -.094f, .087f), .011f, trim);
                g.Bar(new(-.049f, -.132f, .085f), new(.052f, -.147f, .085f), .01f, trim);
                g.Attach(side < 0 ? Bone.BootL : Bone.BootR);
                float toe = Look.Toe;
                g.Profile(16, new(-Ankle, .102f * w, .147f, InkDark, .056f),
                    new(-.094f, .117f * w * toe, .177f, InkDark, .061f),
                    new(-.078f, .12f * w * toe, .183f, Tone(boots, .84f), .063f),
                    new(-.061f, .117f * w * toe, .178f, boots, .065f),
                    new(-.019f, .112f * w * toe, .169f, boots, .063f),
                    new(.008f, .101f * w, .147f, Tone(boots, 1.27f), .055f),
                    new(.04f, .086f * w, .111f, boots, .022f),
                    new(.078f, .076f * w, .082f, boots));
            }

            float Ruff(float y) => Exp(-Pow((y + .107f) / .141f, 2));

            float Radius(float y) => cheek * (1 - .105f * y - 1.31f * y * y + cheekFlare * Ruff(y));
            Vector3 Front(float x, float y, float raise = 0)
            {
                float u = x / Radius(y), v = (y + .012f) / .315f;
                return new Vector3(x, y, .012f + .327f * Sqrt(Max(0, 1 - u * u - v * v)) + raise);
            }

            bool Has(Markings pattern) => (Look.Markings & pattern) != 0;

            Color32 Fur(Vector3 p, float a)
            {
                if (Has(Markings.Spot))
                {
                    if (p.z <= 0) return fur;
                    // A small, off-centre patch on her right, above the eye.
                    float u = (p.x - .074f - .13f * (p.y - .215f)) / .041f;
                    float v = (p.y - .215f) / .056f;
                    return Color32.Lerp(marking, fur, InverseLerp(.48f, 1.48f, u * u + v * v));
                }
                float y = p.y + .012f * Sin(13 * a + .35f) + .008f * Cos(19 * a);
                float x = Abs(p.x);
                if (y < -.1f + .054f * Max(0, Cos(a)) && p.z > -.05f) return marking;
                if (Has(Markings.Mask) && p.z > .156f && y < .138f && x < .211f + y * .24f) return dark;
                if (Has(Markings.Patch) && p.x > .112f - y && p.z > -.134f) return dark;
                if (Has(Markings.Blaze) && x < .059f - .33f * y && p.z > 0) return marking;
                if (Has(Markings.Bars) && p.z > 0 && x < .083f - .27f * y && y < .119f) return marking;
                if (Has(Markings.Cap) && y > .098f && p.x < -.055f + .42f * y)
                    return Tone(dark, 1.25f);
                if (p.z < -.064f && y > .04f && Cos(7 * a + 3 * y) > .61f) return Tone(dark, 1.08f);
                return fur;
            }

            void Head(Geometry g)
            {
                g.Attach(Bone.Head);
                int sides = Look.HeadSides;
                int rows = Look.HeadRows;
                int start = g.Count;
                for (int k = 0; k <= rows; ++k)
                {
                    float t = PI * (k / (float)rows - .5f);
                    float y = .315f * Sin(t) - .012f;
                    float width = Radius(y);
                    float slope = cheek * (-.105f - 2.62f * y - 2 * (y + .107f) / (.141f * .141f) * cheekFlare * Ruff(y));
                    float rise = .315f * Cos(t);
                    for (int j = 0; j < sides; ++j)
                    {
                        float a = 2 * PI * j / sides;
                        float s = Sin(a), c = Cos(a);
                        Vector3 p = new(width * Cos(t) * s, y, .012f + .327f * Cos(t) * c);
                        Vector3 normal = new(.327f * rise * s,
                            .327f * (width * Sin(t) - slope * rise * Cos(t) * s * s), width * rise * c);
                        var pigment = Fur(p, a);
                        g.Add(p, normal.normalized, y < -.21f ? Tone(pigment, .93f) : pigment);
                    }
                }
                g.Join(start, rows + 1, sides, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    CheekRuff(g, side);
                    if (Look.CheekStripes)
                    {
                        for (int j = 0; j < 2; ++j)
                        {
                            float h = .026f - j * .059f;
                            g.Curve(new(.383f * side, h, .073f), new(.355f * side, h - .029f, .209f),
                                Front((.267f - .018f * j) * side, h - .04f, .005f), .033f, .001f, dark, .65f);
                        }
                    }
                    if (Look.Crease)
                    {
                        g.Curve(Front(.117f * side, .264f), Front(.097f * side, .219f, .042f),
                            Front(.061f * side, .151f, .006f), .027f, .001f, dark, .52f);
                    }
                    var bone = side < 0 ? Bone.BrowL : Bone.BrowR;
                    g.Attach(bone);
                    Vector3 Brow(float x, float y, float z) => Front(x * side, y, z) - Rig[(int)bone].Offset;
                    if (Look.Brows is Brows.Bushy or Brows.White)
                    {
                        var brow = Look.Brows == Brows.White ? Ivory : dark;
                        g.Curve(Brow(.07f, .108f, .01f), Brow(.147f, .202f, .06f),
                            Brow(.244f, .133f, .01f), .021f, .003f, brow, .68f);
                    }
                    else
                    {
                        var brow = Look.Brows == Brows.Shaded ? Color32.Lerp(fur, dark, .62f) : Tone(fur, .66f);
                        g.Curve(Brow(.084f, .136f, .009f), Brow(.13f, .177f, .024f),
                            Brow(.215f, .142f, .006f), .014f, .004f, brow, .49f);
                    }
                    g.Attach(Bone.Head);
                }
                if (Look.Forelock)
                {
                    var forelock = Pick(Look.ForelockTint);
                    for (int k = 0; k < 3; ++k)
                    {
                        float x = .065f * (k - 1);
                        float sweep = Look.ForelockSweep;
                        g.Curve(new(x, .243f, .082f), new(x - .032f, .328f, .09f),
                            new(x - sweep, .357f - .037f * Abs(k - 1), .048f),
                            .048f, .001f, k == 0 ? forelock : fur, .69f, 6, 8);
                    }
                }
                Muzzle(g);
                Millinery(g);
            }

            void CheekRuff(Geometry g, int side)
            {
                float flare = Look.Ruff;
                float fall = Look.RuffDrop;
                for (int k = 0; k < 3; ++k)
                {
                    float y = -.024f - .065f * k;
                    float width = Radius(y);
                    float reach = flare * (1 - .165f * k);
                    var color = k == 2 ? Pick(Look.RuffTip) : fur;
                    g.Curve(new((width - .14f) * side, y + .012f, .126f),
                        new((width + .033f) * side, y - .042f - fall * .6f, .146f - .027f * k),
                        new((width + reach) * side, y + .036f - .042f * k - fall, .017f - .021f * k),
                        .086f - .012f * k, .001f, color, .72f, 7, 8);
                }
            }

            void Muzzle(Geometry g)
            {
                var white = Pick(Look.Muzzle);
                var lip = C(0x713046);
                float jaw = Look.Chin;
                g.Attach(Bone.Mouth);
                g.Blob(new(0, -.032f, 0), .099f, .074f, .027f, lip, 0, 16);
                g.Blob(new(0, -.061f, .021f), .058f, .027f, .009f, C(0xEF806E));
                for (int side = -1; side <= 1; side += 2)
                    g.Curve(new(.06f * side, -.014f, .032f), new(.059f * side, -.027f, .033f),
                        new(.053f * side, -.042f, .029f), .011f, .001f, Ivory);
                g.Attach(Bone.Chin);
                g.Blob(new(0, -.177f, .262f), .146f * jaw, .093f * jaw, .088f, white, 0, 14);
                if (Look.Goatee)
                {
                    g.Curve(new(0, -.182f, .237f), new(0, -.299f, .291f),
                        new(-.025f, -.377f, .241f), .079f, .002f, white, .63f, 7, 10);
                    g.Curve(new(.032f, -.174f, .262f), new(.092f, -.283f, .28f),
                        new(.064f, -.334f, .226f), .05f, .002f, white, .63f);
                }
                g.Attach(Bone.Head);
                for (int side = -1; side <= 1; side += 2)
                {
                    float pad = Look.Jowls;
                    g.Blob(new(.074f * side, -.099f, .306f), .128f * pad, .084f, .071f, white, -9 * side, 16);
                    if (Look.Muttonchops)
                        g.Curve(new(.034f * side, -.094f, .335f), new(.154f * side, -.171f, .381f),
                            new(.258f * side, -.071f, .285f), .069f, .002f, white, .77f, 9, 10);
                    g.Curve(new(0, -.111f, .376f), new(.059f * side, -.165f, .38f),
                        new(.116f * side, -.118f, .365f), .0065f, .004f, lip, .7f, 9);
                    for (int j = 0; j < 3; ++j)
                    {
                        Vector3 root = new((.116f + .012f * (j % 2)) * side, -.071f - .022f * j, .369f - .004f * j);
                        g.Blob(root, .008f, .006f, .004f, C(0xAB6D52), 0, 6);
                        g.Curve(root + Vector3.right * side * .009f,
                            new(.309f * side, -.036f - .044f * j, .391f - .015f * j),
                            new((.511f - .033f * j) * side, -.015f - .096f * j, .222f - .013f * j),
                            .0048f, .0012f, Ivory, 1, 7, 4);
                    }
                }
                g.Bar(new(0, -.069f, .38f), new(0, -.114f, .376f), .0056f, lip);
                bool darkNose = Look.DarkNose;
                g.Profile(12, new(-.082f, .006f, .005f, darkNose ? InkDark : lip, .382f),
                    new(-.047f, .044f, .017f, darkNose ? Tone(dark, .7f) : C(0xB04C4D), .382f),
                    new(-.036f, .042f, .019f, darkNose ? dark : C(0xE9886B), .379f),
                    new(-.028f, .024f, .012f, darkNose ? Tone(dark, 1.5f) : C(0xFFAD88), .377f));
                g.Blob(new(.014f, -.036f, .397f), .013f, .004f, .003f, Cream, 12, 6);
            }

            void Eye(Geometry g, int side)
            {
                if (Look.Scar && side < 0)
                {
                    g.Attach(Bone.Head);
                    g.Curve(Front(-.069f, .02f, .009f), Front(-.154f, .051f, .051f),
                        Front(-.265f, .025f, .008f), .012f, .005f, InkDark);
                    g.Curve(Front(-.12f, .156f, .011f), Front(-.169f, .018f, .051f),
                        Front(-.22f, -.055f, .011f), .009f, .004f, C(0x883F43));
                    return;
                }
                g.Attach(Bone.Lids);
                g.Curve(Front(.049f * side, .017f, .01f), Front(.146f * side, .096f, .049f),
                    Front(.267f * side, .025f, .01f), .012f, .006f, InkDark, .67f, 10);
                g.Attach(side < 0 ? Bone.EyeL : Bone.EyeR);
                const float halfWidth = .108f;
                float upper = Look.LidUpper;
                float lower = Look.LidLower;
                float angle = Look.EyeTilt;
                float Base(float x) => .032f + (x - .153f) / halfWidth * angle;
                float Arc(float x) => Pow(Max(0, 1 - Pow((x - .153f) / halfWidth, 2)), .62f);
                Vector3 origin = Vector3.up * .032f;
                Vector3 At(float x, float y, float depth) => Front(x * side, y, depth) - origin;
                Vector3 outward = new Vector3(side * .34f, .38f, 1).normalized;
                var liner = C(0x241A26);
                var milk = C(0xFFF4CC);

                void Band(float a, float b, int n, float z, Color32 bottom, Color32 top,
                    System.Func<float, Vector2> limits)
                {
                    int first = g.Count;
                    for (int j = 0; j <= n; ++j)
                    {
                        float x = Lerp(a, b, j / (float)n);
                        Vector2 span = limits(x);
                        g.Add(At(x, span.x, z), outward, bottom);
                        g.Add(At(x, span.y, z), outward, top);
                    }
                    g.Join(first, n + 1, 2, false);
                }
                Band(.04f, .267f, 22, .007f, liner, liner, x =>
                    new(Base(x) - Arc(x) * lower - .008f, Base(x) + Arc(x) * upper + .017f));
                Band(.049f, .259f, 24, .011f, milk, C(0xEDB68A), x =>
                    new(Base(x) - Arc(x) * lower, Base(x) + Arc(x) * upper));
                float lash = Look.Lash;
                Band(.229f, lash, 10, .016f, liner, liner, x =>
                {
                    float t = (x - .229f) / (lash - .229f);
                    return new Vector2(Base(x) + (.008f + .041f * (1 - t)) * (1 - t),
                        Base(x) + .066f * (1 - t));
                });
                void Disk(float x, float y, float rx, float ry, float z, Color32 bottom, Color32 top)
                {
                    Band(x - rx, x + rx, rx < .02f ? 8 : 16, z, bottom, top, at =>
                    {
                        float span = ry * Sqrt(Max(0, 1 - Pow((at - x) / rx, 2)));
                        float y0 = Base(at) - Arc(at) * lower;
                        float y1 = Base(at) + Arc(at) * upper;
                        return new Vector2(Clamp(y - span, y0, y1), Clamp(y + span, y0, y1));
                    });
                }
                float ey = Look.EyeHeight;
                Disk(.139f, ey, .071f, .084f, .014f, Tone(iris, .49f), liner);
                var reflection = C(Look.Catchlight);
                Disk(.139f, ey, .062f, .073f, .017f, Color32.Lerp(iris, reflection, .53f), Tone(iris, .56f));
                Disk(.136f + .019f * side, ey + .027f, .015f, .016f, .029f, Ivory, C(0xFFFFFF));
                Disk(.136f - .029f * side, ey - .018f, .007f, .007f, .029f, Ivory, reflection);
                var pupil = side < 0 ? Bone.PupilL : Bone.PupilR;
                g.Attach(pupil);
                origin += Rig[(int)pupil].Offset;
                Disk(.136f, ey + .009f, Look.Pupil, .049f, .023f, InkDark, C(0x130F1B));
            }

            void Ear(Geometry g, int side)
            {
                g.Attach(side < 0 ? Bone.EarL : Bone.EarR);
                bool darkEar = On(Look.DarkEars, side);
                var shell = darkEar ? dark : fur;
                var edge = Tone(shell, .72f);
                var rose = C(Look.EarPink);
                float height = Look.EarHeight, breadth = Look.EarBreadth, rake = Look.EarRake;
                Vector3 EarPoint(float t, float a)
                {
                    float u = Sin(a), z = Cos(a);
                    float width = breadth * Pow(1 - t, .8f) + .001f;
                    float cavity = .078f * Sin(PI * t) * Pow(Max(0, z), 5);
                    return new Vector3(side * (rake * t + .019f * Sin(t * PI) + width * u),
                        -.021f + height * t + .047f * u * (1 - t),
                        .019f - .039f * t + (.13f * (1 - t) + .001f) * z - .44f * width * u - cavity);
                }

                const int rows = 14, cols = 16;
                int start = g.Count;
                for (int k = 0; k <= rows; ++k)
                {
                    float t = k / (float)rows;
                    for (int j = 0; j < cols; ++j)
                    {
                        float a = 2 * PI * j / cols;
                        float cavity = Ramp(darkEar ? .5f : .34f, .9f, Cos(a))
                            * Ramp(.13f, .33f, t) * (1 - Ramp(.84f, .98f, t));
                        var rim = Color32.Lerp(shell, edge, (1 - Abs(Cos(a))) * .8f);
                        var interior = Color32.Lerp(Tone(rose, .79f), Cream, .46f * (1 - t));
                        var pigment = Color32.Lerp(rim, interior, cavity);
                        const float arcStep = .01f;
                        const float heightStep = .005f;
                        float lower = Max(0, t - heightStep), upper = Min(1, t + heightStep);
                        Vector3 tangent = (EarPoint(t, a + arcStep) - EarPoint(t, a - arcStep)) / (2 * arcStep);
                        Vector3 heightwise = (EarPoint(upper, a) - EarPoint(lower, a)) / (upper - lower);
                        var normal = Vector3.Cross(tangent, heightwise) * side;
                        g.Add(EarPoint(t, a), normal.normalized, pigment);
                    }
                }
                g.Join(start, rows + 1, cols, true);
                for (int k = 0; k < 2; ++k)
                {
                    float x = .038f * k * side;
                    g.Curve(new(x, .048f, .116f), new(x + .027f * side, .103f, .113f),
                        new(x + .035f * side, .184f - k * .048f, .047f), .026f, .001f, Cream, .64f);
                }
                if (On(Look.Earrings, side))
                    g.Hoop(new(.169f * side, .099f, -.036f), .045f, .01f, Gold);
                if (Look.Pendant && side < 0)
                {
                    g.Attach(Bone.Pendant);
                    g.Blob(Vector3.zero, .015f, .015f, .015f, Glint, 0, 8);
                    g.Profile(6, new(-.105f, .003f, .003f, Brass), new(-.079f, .032f, .026f, Gold),
                        new(-.072f, .035f, .027f, Glint), new(-.065f, .033f, .026f, sash),
                        new(-.024f, .014f, .012f, Tone(sash, 1.3f)), new(-.019f, .017f, .015f, Gold),
                        new(-.005f, .009f, .009f, Glint));
                }
            }

            void Millinery(Geometry g)
            {
                switch (Look.Hat)
                {
                    case Hat.SailorCap:
                        g.Profile(20, new(.219f, .231f, .232f, coat), new(.254f, .235f, .228f, coat),
                            new(.269f, .268f, .244f, Ivory), new(.336f, .282f, .251f, Ivory),
                            new(.382f, .18f, .173f, Cream));
                        g.Diamond(new(0, .296f, .254f), .036f, .042f, Gold);
                        break;
                    case Hat.Beanie:
                        g.Blob(new(0, .277f, -.023f), .317f, .159f, .258f, sash, 0, 16);
                        g.Blob(new(0, .217f, -.013f), .341f, .064f, .273f, Tone(sash, .81f), 0, 16);
                        g.Blob(new(0, .452f, -.044f), .066f, .064f, .066f, Ivory);
                        break;
                    case Hat.Flower:
                        for (int petal = 0; petal < 5; ++petal)
                        {
                            float a = petal * 2 * PI / 5;
                            g.Blob(new(-.266f + .053f * Cos(a), .214f + .053f * Sin(a), .173f),
                                .042f, .04f, .031f, sash, 0, 8);
                        }
                        g.Blob(new(-.266f, .214f, .196f), .033f, .033f, .029f, Glint);
                        break;
                    case Hat.Bicorne:
                    {
                        float side = Look.HatSide;
                        g.Profile(28, new(.147f, .345f, .283f, Tone(sash, .65f), .003f, 0, -.036f * side),
                            new(.159f, .355f, .29f, sash, .003f, 0, -.04f * side),
                            new(.194f, .349f, .26f, Tone(sash, 1.16f), .003f, 0, -.039f * side),
                            new(.236f, .324f, .225f, sash, .002f, 0, -.044f * side),
                            new(.245f, .303f, .194f, Tone(sash, .66f), 0, 0, -.055f * side));
                        g.Blob(new(.32f * side, .173f, -.045f), .089f, .083f, .097f, sash);
                        for (int i = 0; i < 2; ++i)
                        {
                            g.Curve(new(.34f * side, .171f, -.059f),
                                new(.464f * side, .318f - .224f * i, -.146f),
                                new((.503f - i * .022f) * side, .236f - .199f * i, -.29f),
                                .056f, .007f, i == 0 ? sash : Tone(sash, .79f), .63f, 8, 7);
                        }
                        g.Diamond(new(-.086f * side, .186f, .268f), .035f, .023f, Gold);
                        break;
                    }
                    case Hat.Pencil:
                        g.Bar(new(-.287f, .083f, .008f), new(-.413f, .266f, .051f), .019f, Gold);
                        g.Bar(new(-.403f, .251f, .051f), new(-.423f, .281f, .053f), .021f, C(0xF18E80));
                        break;
                    case Hat.Toque or Hat.BigToque:
                    {
                        bool large = Look.Hat == Hat.BigToque;
                        float size = large ? .291f : .187f;
                        float h = large ? .387f : .438f;
                        g.Profile(20, new(.202f, size * .94f, .196f, Cream), new(.224f, size, .239f, Ivory),
                            new(h - .041f, size * .95f, .209f, Cream), new(h, size, .214f, Ivory));
                        g.Blob(new(0, h + .028f, -.03f), size * 1.19f, .105f, .251f, Ivory, 0, 16);
                        for (int k = 0; k < 8; ++k)
                        {
                            float a = k * PI / 4;
                            g.Blob(new(size * .83f * Sin(a), h + .033f, .17f * Cos(a)), size * .44f,
                                .079f + .013f * Cos(3 * a), .101f, k % 2 == 0 ? Ivory : C(0xFFE9CB), 0, 10);
                        }
                        break;
                    }
                    case Hat.Cloche:
                        g.Blob(new(.017f, .285f, -.026f), .388f, .131f, .287f, coat, -15, 20);
                        g.Blob(new(0, .23f, .016f), .341f, .045f, .264f, Tone(coat, .73f), -12, 18);
                        for (int k = 0; k < 6; ++k)
                        {
                            float a = k * PI / 3;
                            g.Blob(new(.24f + .047f * Cos(a), .237f + .047f * Sin(a), .187f), .033f,
                                .031f, .028f, C(0xBE8CE0), 0, 8);
                        }
                        g.Blob(new(.24f, .237f, .211f), .025f, .025f, .019f, Glint);
                        break;
                    case Hat.Cap:
                        g.Blob(new(0, .199f, .198f), .321f, .034f, .154f, InkDark, 6, 18);
                        g.Blob(new(-.032f, .287f, -.017f), .364f, .156f, .276f, coat, 8, 20);
                        g.Blob(new(0, .216f, 0), .335f, .061f, .266f, boots, 6, 18);
                        g.Quad(new(-.068f, .239f, .259f), new(.068f, .239f, .259f), new(.068f, .317f, .259f),
                            new(-.068f, .317f, .259f), Vector3.forward, Gold);
                        for (int side = -1; side <= 1; side += 2)
                            g.Bar(new(.063f * side, .314f, .262f), new(0, .269f, .263f), .006f, boots);
                        break;
                }
                if (Look.Spectacles)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        g.Hoop(new(.14f * side, -.022f, .356f), .083f, .006f, Gold, .57f);
                        g.Curve(new(.223f * side, -.022f, .356f), new(.225f * side, -.319f, .314f),
                            new(.33f * side, -.157f, -.026f), .006f, .005f, Gold);
                    }
                    g.Curve(new(-.057f, -.019f, .36f), new(0, .014f, .37f), new(.057f, -.019f, .36f), .006f, .006f, Gold);
                }
            }

            void Tail(Geometry g)
            {
                g.Attach(Bone.Tail);
                Color32 tip = Pick(Look.TailTip);
                var mid = Pick(Look.TailMid);
                var band = Pick(Look.TailBand);
                float w = Look.TailGirth;
                float curl = Look.TailCurl;
                g.Sweep(12, 1,
                    new(new(0, 0, 0), .078f, dark),
                    new(new(.042f, -.011f, -.149f), .076f * w, dark),
                    new(new(.112f, -.012f, -.289f), .075f * w, dark, .09f),
                    new(new(.15f, .003f, -.358f), .077f * w, fur, .32f),
                    new(new(.185f, .025f, -.411f), .078f * w, fur, .55f),
                    new(new(.227f, .061f, -.472f), .081f * w, fur, .77f),
                    new(new(.26f, .101f, -.518f), .083f * w, mid, .95f),
                    new(new(.288f, .163f, -.561f), .087f * w, mid, 1.04f),
                    new(new(.303f, .239f, -.58f), .089f * w, fur, 1.27f),
                    new(new(.315f, .315f, -.581f), .092f * w, fur, 1.58f),
                    new(new(.335f, .381f, -.569f), .094f * w, band, 1.82f),
                    new(new(.368f, .434f, -.541f), .091f * w, band, 1.95f),
                    new(new(.413f, .469f + .55f * curl, -.504f), .084f * w, tip, 2),
                    new(new(.466f + .35f * curl, .478f + .75f * curl, -.469f), .071f * w, tip, 2),
                    new(new(.514f + .65f * curl, .467f + .93f * curl, -.447f), .051f * w, tip, 2),
                    new(new(.545f + curl, .446f + curl, -.438f), .024f * w, tip, 2),
                    new(new(.555f + curl, .434f + curl, -.437f), .001f, tip, 2));
            }

            void Scarf(Geometry g)
            {
                g.Attach(Bone.Knot);
                const int rows = 22, cols = 9;
                for (int end = 0; end < 2; ++end)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int start = g.Count;
                        for (int i = 0; i <= rows; ++i)
                        {
                            float t = i / (float)rows;
                            for (int j = 0; j < cols; ++j)
                            {
                                float u = j / (float)(cols - 1) * 2 - 1;
                                float s = t * (1 - .086f * Pow(t, 6) * (1 - Abs(u)));
                                float phase = s * 7.7f - end * .63f;
                                float width = (.067f + .024f * Sin(t * PI) + .013f * t) * (1 - .27f * end);
                                float angle = .21f + .54f * Cos(s * 5.1f + end);
                                Vector3 center = new(-.451f * s + .029f * Sin(phase) + .168f * s * end,
                                    .076f * Sin(phase) - .051f * s - .169f * s * end, -s * (.81f - .156f * end));
                                Vector3 transverse = new(Sin(angle), Cos(angle), -.28f * Sin(angle));
                                Vector3 normal = Vector3.Cross(new Vector3(-.48f, .64f * Cos(phase), -.9f), transverse).normalized;
                                Vector3 at = center * ribbon + transverse * (u * width)
                                    + normal * (.012f * Cos(5.5f * u + 1.6f * s) + .004f * side);
                                float tint = .93f + .148f * Cos(4.8f * u + 2 * s) - .126f * end;
                                if (j == 1 || j == cols - 2 || i == rows - 2) tint = 1.31f;
                                g.Add(at, normal * side, Tone(sash, tint), Clamp(t * 2.46f - .178f, 0, 2));
                            }
                        }
                        g.Join(start, rows + 1, cols, false);
                    }
                }
            }

            Mesh Blade()
            {
                var g = new Geometry(null);
                g.Bar(new(0, 0, -.147f), new(0, 0, .13f), .031f, boots);
                var wrap = new Node[31];
                for (int i = 0; i < wrap.Length; ++i)
                {
                    float t = i / (float)(wrap.Length - 1);
                    float a = 10 * PI * t;
                    wrap[i] = new Node(new Vector3(.03f * Sin(a), .03f * Cos(a), Lerp(-.121f, .091f, t)),
                        .0065f, Tone(boots, 1.53f));
                }
                g.Sweep(5, 1, wrap);
                bool foil = Look.Foil;
                float guard = Look.Guard;
                g.Blob(new(0, 0, -.145f), .047f * guard, .043f * guard, foil ? .055f : .042f, Gold, 0, 10);
                g.Blob(new(0, 0, .116f), .101f * guard, .069f * guard, .044f, Brass, 0, 12);
                g.Blob(new(0, 0, .143f), .107f * guard, .074f * guard, .024f, Gold, 0, 12);
                g.Curve(new(-.152f * guard, 0, .178f), new(0, 0, .117f), new(.121f * guard, 0, .157f),
                    .024f, .018f, Gold, .8f, 7, 7);
                if (Look.KnuckleBow)
                {
                    g.Curve(new(.097f * guard, 0, .154f), new(.229f * guard, 0, -.083f), new(0, 0, -.142f),
                        .024f, .017f, Gold, .76f, 12, 8);
                    g.Blob(new(0, .062f, .131f), .038f, .021f, .034f, sash);
                }
                float width = Look.BladeWidth;
                float[] crossSection = { -1, -.64f, .46f, 1 };
                float[] bevel = { 0, .31f, .24f, 0 };
                var flats = C(Look.Steel);
                Color32[] steel = { Tone(flats, .9f), flats, C(0xFFFFED) };
                const int slices = 16;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int facet = 0; facet < steel.Length; ++facet)
                    {
                        int start = g.Count;
                        float slope = (bevel[facet + 1] - bevel[facet]) / (crossSection[facet + 1] - crossSection[facet]);
                        var normal = new Vector3(-slope, side, 0).normalized;
                        var color = side > 0 ? steel[facet] : Tone(steel[facet], .88f);
                        for (int k = 0; k <= slices; ++k)
                        {
                            float t = k / (float)slices;
                            Vector3 center = new(Point.x * t * t * t, 0, Lerp(.15f, Point.z, t));
                            float span = width * (1 - .19f * t + .16f * Sin(PI * t)) * (1 - Ramp(foil ? .68f : .79f, 1, t));
                            for (int edge = facet; edge <= facet + 1; ++edge)
                                g.Add(center + new Vector3(crossSection[edge], bevel[edge] * side, 0) * span, normal, color);
                        }
                        g.Join(start, slices + 1, 2, false);
                    }
                }
                return g.Finish(Name + " • sabre");
            }
        }
    }
}
