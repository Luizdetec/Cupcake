using UnityEngine;
using static Mare.Batch;
using static Mare.Prop;
using static Mare.TownKit;

namespace Mare
{
    public sealed class PortTown
    {
        const float Sea = -0.72f;
        const float BakeryFront = 5.54f, HarbourFront = 5.735f;

        // Porto Ronrom's streets, west to east. Each list is built in order into its district's mesh,
        // and pieces with a random spread draw from the shared generator, so the order is part of the town.
        static readonly Prop[] Bakery =
        {
            House(-40.42f, 9.12f, 5.64f, 5.4f, 5.55f, 0xE8BA9C, 0x658282, 2),
            Olive(-36.15f, 7.92f, 1.61f),
            Shop(-31.25f, 8.08f, 7.2f, 5.08f, 5.92f, 0xF2C38D, 0x558578, 3)
        };
        static readonly Prop[] TrainingRow =
        {
            House(-25.7f, 9.7f, 2.65f, 4.55f, 4.62f, 0xCF9076, 0x567F88, 1),
            House(-11.2f, 9.05f, 4.65f, 5.35f, 7.0f, 0xF4CC9B, 0x577C81, 2)
        };
        static readonly Prop[] WestStreet =
        {
            Olive(-22.8f, 7.2f, 1.42f),
            Olive(-14.25f, 9.35f, 1.8f),
            Pennants(V(-27.55f, 5.55f, 5.65f), V(-12.07f, 6.03f, 6.26f), 18),
            Lantern(-28.27f, 1.93f, BakeryFront - .33f, .86f),
            Lantern(-34.57f, 1.91f, BakeryFront - .33f, .82f),
            Pot(-30.35f, 5.02f, .97f, 0xE35F60),
            Pot(-28.25f, 5.02f, 1.29f, 0xF5994A),
            Vine(-34.65f, 3.29f, BakeryFront - .316f, 1.37f, 1.05f),
            Vine(-28.97f, 3.3f, BakeryFront - .297f, 1.34f, .85f),
            Lantern(-25.01f, 1.89f, 7.08f, .78f),
            Vine(-26.84f, 2.44f, 7.25f, 1.36f, .86f),
            Vine(-13.43f, 2.59f, 6.21f, 1.42f, .83f),
            Pot(-9.61f, 5.76f, 1.12f, 0xF56269),
            Lantern(-10.21f, 1.92f, 6.05f, .83f),
            Pot(-23.44f, 5.62f, 1.35f, 0xE94361),
            Pot(-22.51f, 5.204f, .91f, 0xF89845),
            Pot(-14.71f, 5.44f, 1.18f, 0xDF4561),
            Pot(-15.519f, 5.189f, .78f, 0xFF904A)
        };
        static readonly Prop[] Harbour =
        {
            House(10.98f, 8.87f, 4.75f, 4.9f, 6.4f, 0xE5B47D, 0x5C858C, 2),
            House(15.8f, 10.04f, 4.61f, 5.9f, 7.55f, 0xDC9A82, 0x547B77, 2),
            House(20.2f, 8.53f, 3.6f, 4.05f, 4.62f, 0xEAC097, 0x566E8B, 1),
            Shop(24.02f, 8.04f, 4.73f, 4.61f, 5.38f, 0xEACB9D, 0x467771, 2)
        };
        static readonly Prop[] EastStreet =
        {
            Vine(8.79f, 2.78f, 6.18f, 1.33f, 1.23f),
            Vine(11.88f, 3.03f, 6.211f, 1.44f, 1.26f),
            Lantern(11.94f, 1.84f, 6.079f, .78f),
            Pot(8.987f, 5.72f, 1.22f, 0xF67D59),
            Pot(9.71f, 5.63f, .83f, 0xDC4464),
            Vine(13.68f, 2.64f, 6.90f, 1.57f, .89f),
            Lantern(16.82f, 1.89f, 6.75f, .85f),
            Pot(17.53f, 6.57f, 1.09f, 0xE54C63),
            Vine(17.18f, 3.05f, 6.935f, .902f, 1.08f),
            Pot(18.787f, 5.93f, 1.22f, 0xFFB04C),
            Vine(18.59f, 2.468f, 6.34f, 1.37f, 1.08f),
            Pot(21.139f, 5.87f, 1.064f, 0xD24768),
            Lantern(21.142f, 1.82f, 6.166f, .812f),
            Vine(21.694f, 2.85f, HarbourFront - .22f, .738f, .92f),
            Vine(25.85f, 3.07f, HarbourFront - .174f, .596f, 1.05f),
            Lantern(24.203f, 1.911f, HarbourFront - .348f, .842f),
            Pot(24.205f, 5.129f, .892f, 0xF14F63),
            Pot(22.047f, 5.04f, 1.029f, 0xE54364),
            Barrel(26.279f, 5.29f, .994f),
            Barrel(26.713f, 6.04f, .721f),
            LifeRing(26.18f, 1.578f, 5.661f, .302f)
        };
        static readonly Prop[] BellTowers =
        {
            Tower(-17.2f, 17.4f, 1.88f, 3.40f, 10.10f, 0xE9BC8E, 0x507D81),
            Tower(3.55f, 23.25f, 3.82f, 3.95f, 10.28f, 0xE3C5A1, 0x9D675C),
            Tower(-32.9f, 26.85f, 3.82f, 2.97f, 8.2f, 0xDFB89B, 0x5D7881)
        };

        readonly TownKit kit = new(new System.Random(91));
        readonly Material paint;
        readonly Transform root;
        readonly Material bay;
        readonly int boatData = Shader.PropertyToID("_Boat");
        readonly Transform boatFlag;
        readonly Transform pierFlag;

        public Transform Boat { get; }

        public PortTown(Transform parent)
        {
            root = Child(parent, "Port of Maré", Vector3.zero);
            paint = Ink.Paint("FFFFFF");
            bay = new Material(Resources.Load<Shader>("Bay")) { name = "Baía de Ronrom" };
            BuildSea();
            pierFlag = BuildShore();
            BuildSkyline();
            BuildWest();
            BuildArena();
            BuildEast();
            Boat = Child(root, "La Sardina", V(35, 0, 0));
            boatFlag = BuildBoat();
        }

        public void Animate(float time)
        {
            Vector3 pos = Boat.localPosition;
            float wake = Mathf.SmoothStep(0, 1, (pos.x - 35) * 0.5f) * Mathf.SmoothStep(0, 1, (63 - pos.x) * 0.5f);
            bay.SetVector(boatData, new Vector4(pos.x, pos.z, time, wake));
            boatFlag.localRotation = Quaternion.Euler(Mathf.Sin(time * 3.2f) * 9f, Mathf.Sin(time * 2.3f) * 12f, 0);
            pierFlag.localRotation = Quaternion.Euler(0, 11f * Mathf.Sin(time * 2.1f), 4f + 6f * Mathf.Sin(time * 2.8f));
        }

        void BuildSea()
        {
            var sea = new Batch();
            sea.Floor(-143, 150, -125, 156, Sea, 0x56BDBE);
            sea.Make(root, bay, "Baía de Ronrom", false);
        }

        Transform BuildShore()
        {
            var shore = new Batch();
            shore.Box(-10.5f, -1.2f, 11.5f, 75, 1.189f, 32.3f, Mortar);
            shore.Floor(-48, 27, -4.31f, 27.65f, -.007f, 0xCFA68B);
            for (int row = 0; row < 23; row++)
            {
                float z = -4.22f + row * .617f;
                for (float x = -47.98f; x < 26.62f;)
                {
                    float end = x + kit.Roll(.74f, 1.51f);
                    if (end > 26.26f) end = 26.64f;
                    float d = kit.Roll(.58f, .599f);
                    float cut = Mathf.Min(kit.Roll(.045f, .12f), (end - x) * .17f);
                    float r = cut * kit.Roll(.58f, 1.28f);
                    float edge = Mathf.Clamp01((Mathf.Abs(z) - 2.6f) * .36f);
                    uint color = Shade(row % 5 == 0 ? 0xEAC298u : 0xE9C59Fu, kit.Roll(.955f, 1.05f) - edge * .086f);
                    const float top = -.002f;
                    shore.Floor(x + cut, end - r, z, z + d, top, color);
                    shore.Quad(V(x + cut, top, z), V(x, top, z + cut), V(x, top, z + d - r), V(x + cut, top, z + d), color);
                    shore.Quad(V(end - r, top, z), V(end - r, top, z + d), V(end, top, z + d - cut), V(end, top, z + r), color);
                    shore.Quad(V(x + cut, -.006f, z - .017f), V(x + cut, top, z), V(end - r, top, z), V(end - r, -.006f, z - .017f), Shade(color, .85f));
                    if (kit.Roll(0, 1) > .36f)
                        shore.Tri(V(x + cut, 0, z + d - .05f), V(x + cut * .68f, 0, z + d - r * .43f), V(end - 1.35f * r, 0, z + d - .013f), Shade(color, 1.055f));
                    if (kit.Roll(0, 1) > .58f)
                    {
                        float px = kit.Roll(x + cut, end - r - .15f);
                        float pz = kit.Roll(z + .07f, z + .35f);
                        shore.Tri(V(px, 0, pz), V(px + .06f, 0, pz + .047f), V(px + .14f, 0, pz + .018f), Shade(color, .88f));
                        shore.Tri(V(px + .09f, 0, pz + .067f), V(px + .1f, 0, pz + .098f), V(px + .16f, 0, pz + .07f), Shade(color, .94f));
                    }
                    x = end + .021f;
                }
            }

            for (int k = 0; k < 75; k++)
            {
                float x = k - 47.5f;
                uint cap = Shade(Cream, kit.Roll(.86f, 1.02f));
                shore.Box(x, -.235f, -4.495f, .98f, .235f, .49f, cap);
                shore.Face(x - .43f, x + .43f, -.062f, -.037f, -4.743f, Shade(cap, 1.09f));
                float offset = k < 74 ? .35f : .16f;
                shore.Box(x + offset, -.527f, -4.584f, k < 74 ? .979f : .66f, .269f, .218f, Shade(Limestone, kit.Roll(.84f, 1.01f)));
                shore.Box(x, -.86f, -4.579f, .97f, .309f, .228f, Shade(0xAF8873, kit.Roll(.87f, 1.04f)));
                if (k % 4 == 0)
                {
                    shore.Face(x - .14f, x + .14f, -.208f, -.075f, -4.745f, Teal);
                    shore.Quad(V(x - .083f, -.14f, -4.749f), V(x, -.084f, -4.749f), V(x + .083f, -.14f, -4.749f), V(x, -.195f, -4.749f), Cream);
                }
            }
            shore.Box(-47.83f, -.529f, -4.584f, .325f, .269f, .218f, Limestone);
            for (int k = 0; k < 32; k++)
            {
                float z = -3.75f + k;
                shore.Box(26.836f, -.24f, z, .328f, .24f, .98f, Shade(Limestone, kit.Roll(.94f, 1.12f)));
            }
            foreach (float x in new[] { -34.6f, -27.4f, -23.8f, -14.5f, -8.2f, -5.9f, -2.6f, 2.5f, 5.9f, 8.7f, 11.1f, 16.97f, 20.4f, 24.4f })
            {
                for (int i = 0; i < 9; i++)
                {
                    float px = x + kit.Roll(-.74f, .74f);
                    float pz = kit.Roll(3.351f, 4.746f);
                    if (px * px + pz * pz < 20 || (px + 19) * (px + 19) + pz * pz < 20) continue;
                    Vector3 p = V(px, .002f, pz);
                    float a = kit.Roll(-Mathf.PI, Mathf.PI);
                    Vector3 u = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * kit.Roll(.043f, .075f);
                    Vector3 v = V(-u.z, 0, u.x) * .54f;
                    shore.Quad(p - u, p + v, p + u, p - v, i % 3 == 0 ? 0xB77657u : i % 2 == 0 ? 0xDF8C70u : 0xDB6D68u);
                }
            }
            shore.Make(root, paint, "Cais de pedra e calçada de arenito");
            return BuildPier();
        }

        Transform BuildPier()
        {
            var b = new Batch();
            b.Box(29.50f, -.245f, 0, 4.97f, .196f, 9.0f, 0x73473E);
            for (int j = 0; j < 26; j++)
            {
                float z = (j - 12.5f) * .348f;
                float right = kit.Roll(31.983f, 32.038f);
                uint oak = Shade(j % 5 == 0 ? 0xB87D5Eu : 0xCB9367u, kit.Roll(.91f, 1.08f));
                b.Box((right + 27.004f) / 2, -.165f, z, right - 27.004f, .165f, .334f, oak);
                b.Floor(27.024f, right - .047f, z - .166f, z - .145f, .001f, Shade(oak, 1.17f));
                for (int k = 0; k < 4; k++)
                {
                    float bolt = 27.2f + k * 1.52f;
                    b.Floor(bolt, bolt + .033f, z - .041f, z - .003f, .003f, 0x704942);
                    float x = bolt + kit.Roll(-.115f, k == 3 ? -.063f : .26f);
                    float grain = z + kit.Roll(.024f, .109f);
                    b.Tri(V(x, .002f, grain), V(x + (k == 3 ? .094f : .23f), .002f, grain + .017f), V(Mathf.Min(x + kit.Roll(.37f, 1.2f), right - .02f), .002f, grain - .008f), Shade(oak, k % 2 == 0 ? 1.15f : .89f));
                }
                if (j % 3 == 0)
                {
                    float x = kit.Roll(27.5f, 31.4f);
                    b.Quad(V(x - .14f, .002f, z - .097f), V(x - .01f, .002f, z - .05f), V(x + .19f, .002f, z - .066f), V(x + .04f, .002f, z - .118f), Shade(oak, .83f));
                }
            }
            b.Box(29.5f, -.405f, -4.388f, 4.966f, .212f, .229f, 0x914F3D);
            b.Box(29.5f, -.367f, -4.502f, 4.989f, .048f, .023f, 0xDF9F65);
            b.Box(31.84f, -.376f, 0, .235f, .164f, 8.94f, 0x855347);
            for (int k = 0; k < 6; k++)
            {
                float z = -4.22f + k * 1.688f;
                b.Rod(V(31.81f, -1.17f, z), V(31.81f, -.178f, z), .20f, .172f, 0x71483F);
                b.Rod(V(27.38f, -1.16f, z), V(27.38f, -.184f, z), .215f, .192f, 0x72463D);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = 27.46f + i * 2.13f;
                kit.Mooring(b, x, 4.65f, .95f);
                kit.Mooring(b, x, -4.64f, .33f);
                if (i < 2) kit.Rope(b, V(x, .81f, 4.65f), V(x + 2.13f, .81f, 4.65f), .30f, .026f);
            }
            kit.LifeRing(b, 28.32f, -.31f, -4.56f, .29f);
            kit.LifeRing(b, 30.85f, .246f, 4.61f, .25f);
            b.Rod(V(28.32f, -.011f, -4.45f), V(28.32f, -.025f, -4.555f), .022f, .022f, 0xFFE3AB);
            b.Rod(V(30.85f, .55f, 4.65f), V(30.85f, .486f, 4.615f), .022f, .022f, 0xFFE3AB);
            const float signX = 28.525f, pierZ = 4.65f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = signX + 1.065f * side;
                b.Box(x, 0, pierZ, .196f, 3.33f, .207f, 0x8A5143);
                b.Rod(V(x, 2.79f, pierZ), V(x - side * .47f, 3.31f, pierZ), .092f, .085f, 0x9C5F47, 6);
                b.Rod(V(x - side * .485f, 3.26f, pierZ - .05f), V(x - side * .485f, 3.07f, pierZ - .05f), .026f, .026f, Indigo, 6);
            }
            b.Box(signX, 3.24f, pierZ, 2.51f, .194f, .262f, 0xA66D4B);
            b.Box(signX, 2.43f, pierZ - .051f, 1.71f, .664f, .164f, Gold);
            b.Box(signX, 2.49f, pierZ - .135f, 1.58f, .544f, .062f, 0x306768);
            kit.Inscription(b, "CAIS", signX, 2.58f, pierZ - .181f, .35f, Cream);
            kit.Lantern(b, 27.46f, 1.96f, pierZ - .235f, .89f);
            b.Rod(V(29.59f, 3.38f, pierZ), V(29.59f, 3.67f, pierZ), .053f, .04f, 0x8A5143, 6);
            b.Crown(29.59f, 3.67f, pierZ, .084f, .088f, .084f, Gold);
            b.Make(root, paint, "Píer da Sardinha");

            var flag = new Batch();
            Vector3 hoistTop = V(0, 0, 0), hoistBottom = V(0, -.51f, 0);
            Vector3 upper = V(1.04f, .035f, -.03f), lower = V(.98f, -.45f, -.065f);
            Vector3 notch = V(.77f, -.21f, -.105f);
            Vector3 bandUpper = Vector3.Lerp(hoistTop, upper, .37f) - V(0, 0, .035f);
            Vector3 bandLower = Vector3.Lerp(hoistBottom, lower, .37f) - V(0, 0, .057f);
            flag.Quad(hoistTop, bandUpper, bandLower, hoistBottom, Cream);
            flag.Quad(bandUpper, upper, notch, bandLower, 0x307779);
            flag.Tri(bandLower, notch, lower, 0x307779);
            flag.Quad(hoistBottom, bandLower, bandUpper, hoistTop, Shade(Cream, .94f));
            flag.Quad(bandLower, notch, upper, bandUpper, Teal);
            flag.Tri(lower, notch, bandLower, Teal);
            Transform ensign = flag.Make(root, paint, "Bandeira do cais", false);
            ensign.localPosition = V(29.59f, 3.61f, pierZ);
            return ensign;
        }

        void BuildWest()
        {
            var b = new Batch();
            kit.Place(b, Bakery);
            const float f = BakeryFront;
            b.Box(-32.38f, 0.58f, f - 0.092f, 3.58f, 1.93f, 0.17f, 0x935345);
            b.Box(-32.38f, 0.75f, f - 0.21f, 3.31f, 1.60f, 0.094f, 0x574C54);
            b.Face(-33.96f, -30.79f, 1.32f, 2.25f, f - 0.278f, 0xB58663);
            b.Face(-33.96f, -30.79f, 0.85f, 1.28f, f - 0.28f, 0xCE9B6F);
            for (int row = 0; row < 2; row++)
            {
                float shelf = .918f + row * .81f;
                b.Box(-32.38f, shelf - .087f, f - .342f, 3.34f, .087f, .223f, 0x8D503A);
                b.Box(-32.38f, shelf - .061f, f - .462f, 3.36f, .038f, .037f, Gold);
                for (int i = 0; i < 8; i++)
                {
                    float x = -33.76f + i * .394f;
                    b.Crown(x, shelf + .081f, f - .364f, .18f, .128f, .113f, i % 2 == row ? 0xF0B560u : 0xDF8A43u, 7);
                    for (int notch = -1; notch <= 1; notch++)
                    {
                        float px = x + notch * .071f;
                        b.Rod(V(px - .016f, shelf + .093f, f - .477f), V(px + .018f, shelf + .172f, f - .426f), .011f, .012f, 0xFFF2AB, 4);
                    }
                }
            }
            for (int i = 0; i < 3; i++)
                b.Box(-33.165f + i * .789f, .761f, f - .304f, .065f, 1.61f, .091f, 0x774A49);

            b.Box(-32.29f, 3.11f, f - 0.10f, 2.8f, 0.622f, 0.17f, 0xB57B50);
            b.Box(-32.29f, 3.19f, f - 0.197f, 2.6f, 0.472f, 0.08f, 0x4D6D69);
            kit.Inscription(b, "FORNO", -32.28f, 3.276f, f - 0.252f, 0.292f, 0xFFDA9B);

            for (int i = 0; i < 17; i++)
            {
                float x = -34.45f + i * 0.255f;
                uint rgb = i % 2 == 0 ? 0xB95E57u : 0xFAE3AFu;
                b.Quad(V(x, 2.74f, 4.40f), V(x, 3.09f, f - 0.06f), V(x + 0.255f, 3.09f, f - 0.06f), V(x + 0.255f, 2.74f, 4.40f), rgb);
                b.Face(x, x + 0.255f, 2.61f, 2.75f, 4.40f, rgb);
                b.Tri(V(x, 2.61f, 4.40f), V(x + 0.255f, 2.61f, 4.40f), V(x + 0.1275f, 2.545f, 4.40f), rgb);
            }
            b.Box(-32.27f, 0, 5.31f, 4.17f, 0.097f, 0.53f, 0xE2B28E);

            kit.Place(b, TrainingRow);
            for (int j = 0; j < 3; j++)
            {
                float x = -23.15f + j * 3.86f;
                b.Box(x, 0, 10.05f, 3.8f, 2.35f, 0.60f, 0xC99876);
                b.Box(x, 2.35f, 10.05f, 3.86f, 0.12f, 0.81f, Cream);
                b.Box(x, 2.47f, 10.05f, 3.86f, 0.14f, 0.71f, 0xBE7655);
                kit.Arch(b, x, 0.32f, 9.724f, 1.13f, 0.49f, 0.18f, 0xE7B88D, 0x9E7A67);
                b.Box(x, 0.20f, 9.66f, 2.85f, 0.15f, 0.55f, 0xDEAC83);
            }
            b.Box(-18.7f, 0, 7.07f, 3.18f, 0.31f, 0.69f, 0xD4A580);
            b.Box(-18.7f, 0.28f, 7.07f, 3.32f, 0.12f, 0.79f, Cream);
            kit.Place(b, WestStreet);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -19 + side * 2.8f;
                b.Rod(V(x, 0, 6.049f), V(x, 3.37f, 6.049f), .11f, .079f, 0x965748);
                b.Rod(V(x, 2.91f, 6.049f), V(x - side * .46f, 3.21f, 6.049f), .056f, .056f, 0x965748, 6);
                b.Crown(x, 3.38f, 6.049f, .101f, .153f, .101f, Gold);
                kit.Banner(b, x, 2.52f, 5.97f, .761f, 1.47f, Teal);
                b.Box(x, 0, 5.87f, 1.24f, .46f, .63f, 0xAF5440);
                b.Box(x, .429f, 5.87f, 1.30f, .082f, .693f, Limestone);
                kit.Garland(b, V(x - .615f, .569f, 5.73f), 1.23f, 4, 0xE4516C);
                kit.Lantern(b, x + side * .857f, 1.54f, 5.92f, .91f, true);
            }
            b.Box(-19, 3.18f, 6.049f, 5.8f, .205f, .235f, 0x965748);
            for (int side = -1; side <= 1; side += 2)
                b.Box(-19 + side, 2.72f, 5.97f, .052f, .54f, .11f, Gold);
            b.Box(-19, 2.18f, 5.91f, 2.86f, .614f, .187f, 0xAF7653);
            b.Box(-19, 2.236f, 5.818f, 2.71f, .497f, .068f, 0x3D6967);
            kit.Inscription(b, "TREINO", -19, 2.315f, 5.772f, .331f, Cream);
            b.Rod(V(-19, 3.43f, 5.97f), V(-19, 3.43f, 5.799f), .388f, .377f, Gold, 12);
            b.Rod(V(-19, 3.43f, 5.8f), V(-19, 3.43f, 5.754f), .318f, .322f, 0x3D6967, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 grip = V(-19 + side * .156f, 3.28f, 5.712f);
                Vector3 guard = V(-19 + side * .09f, 3.353f, 5.712f);
                Vector3 cross = V(side * .077f, .062f, 0);
                b.Rod(grip, guard, .026f, .025f, Gold, 6);
                b.Rod(guard - cross, guard + cross, .027f, .027f, Gold, 6);
                b.Rod(guard, V(-19 - side * .169f, 3.627f, 5.712f), .039f, .013f, Cream, 6);
            }
            kit.Garland(b, V(-20.29f, .48f, 7.29f), 3.18f, 8, 0xED8258);
            for (int i = 0; i < 3; i++)
            {
                float x = -19.55f + i * .84f;
                b.Rod(V(x, .399f, 6.915f), V(x, 1.42f, 6.915f), .056f, .051f, 0x9B6046);
                for (int n = 0; n < 4; n++)
                    b.Rod(V(x, 1.37f, 6.81f - n * .04f), V(x, 1.37f, 6.774f - n * .04f), .362f - .083f * n, .362f - .083f * n, n % 2 == 0 ? 0xFADEAFu : 0xBC4C42u, 14);
                b.Rod(V(x, 1.37f, 6.79f), V(x, 1.37f, 6.952f), .046f, .051f, 0x613D37);
            }
            // The street is closed off where Cupcake can walk no further: posts and a rope from the sea wall to the houses.
            const float closed = -36.05f;
            for (int i = 0; i < 5; i++)
            {
                float z = -4.05f + i * 2.2f;
                kit.Mooring(b, closed, z, .95f);
                if (i < 4) kit.Rope(b, V(closed, .81f, z), V(closed, .81f, z + 2.2f), .30f, .026f);
            }
            kit.Barrel(b, closed - .55f, 0, -3.3f, .82f);
            kit.Barrel(b, closed - .5f, 0, 3.9f, .9f);
            kit.Barrel(b, closed - .5f, .75f, 3.9f, .7f);
            b.Make(root, paint, "Padaria e pátio de treino");

        }

        void BuildArena()
        {
            var practice = new Batch();
            kit.Compass(practice, true);
            practice.Make(root, paint, "Pátio de treino", false).localPosition = V(-19, 0, 0);
            var mosaic = new Batch();
            kit.Compass(mosaic, false);
            mosaic.Make(root, paint, "Rosa dos ventos", false);

            var b = new Batch();
            kit.Arcade(b, 0, 8.78f, 3.02f, 2.32f, .74f, 0xDFAE86);
            const uint tournament = 0x9E4350;
            b.Box(0, 2.03f, 8.31f, 3.82f, .558f, .246f, 0xC08C68);
            b.Box(0, 2.089f, 8.194f, 3.68f, .439f, .095f, tournament);
            kit.Inscription(b, "TORNEIO", 0, 2.153f, 8.126f, .31f, Cream);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 1.44f * side;
                kit.Banner(b, x, 3.89f, 8.169f, .65f, 1.29f, tournament);
                b.Crown(x, 2.276f, 8.12f, .073f, .073f, .037f, Gold, 6);
            }
            for (int j = 0; j < 6; j++)
            {
                float y = .121f * j;
                float z = 5.17f + .52f * j;
                b.Box(0, 0, z, 3.83f, y + .115f, .519f, Limestone);
                b.Box(0, y + .093f, z - .208f, 3.86f, .042f, .13f, Cream);
                b.Box(0, y - .006f, z, 1.67f, .149f, .556f, 0x9E4350);
                for (int side = -1; side <= 1; side += 2)
                    b.Box(.722f * side, y - .006f, z, .056f, .154f, .568f, Gold);
            }
            b.Box(0, 0, 9.12f, 3.86f, .718f, 2.168f, 0xDAA47F);
            b.Box(0, .717f, 9.12f, 1.68f, .031f, 2.185f, 0x9D444C);
            b.Box(0, .744f, 9.67f, 3, .86f, .24f, 0xA5524B);
            b.Box(0, 1.60f, 9.67f, 3.08f, .135f, .30f, Gold);
            kit.Emblem(b, 0, 1.19f, 9.527f, .363f, Cream, 0xA5524B);

            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * 4.2f;
                uint cloth = i > 0 ? 0xBC4E49u : 0x237979u;
                kit.Arcade(b, x, 8.78f, 2.44f, 1.57f, .74f, 0xDFAE86);
                for (int j = 0; j < 4; j++)
                {
                    float z = 6.08f + j * .585f;
                    float h = .28f + j * .34f;
                    b.Box(x, 0, z, 3.56f, h, .584f, Limestone);
                    b.Box(x, h, z - .026f, 3.58f, .10f, .643f, Cream);
                    b.Box(x, h + .10f, z, 3.19f, .09f, .421f, cloth);
                }
                b.Box(x, 0, 5.48f, 3.61f, .378f, .612f, 0xBD7D5F);
                b.Box(x, .378f, 5.47f, 3.68f, .076f, .686f, Cream);
                b.Box(x, .454f, 5.494f, 3.59f, .071f, .549f, cloth);
                b.Box(x, .081f, 5.13f, 3.46f, .324f, .133f, Shade(cloth, .87f));
                for (int j = 0; j < 9; j++)
                {
                    float tag = x + (j - 4) * .382f;
                    Vector3 p = V(tag, .146f, 5.050f);
                    uint ribbon = j % 3 == 1 ? 0xFFD078u : Cream;
                    b.Tri(p + V(-.135f, .218f, 0), p + V(.135f, .218f, 0), p - V(0, .065f, .023f), ribbon);
                }
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float px = x + edge * 1.969f;
                    b.Box(px, 0, 5.754f, .472f, .59f, .758f, 0xC2825E);
                    b.Box(px, .59f, 5.762f, .55f, .135f, .823f, Cream);
                    kit.Lantern(b, px, 1.51f, 5.658f, .93f, true, .715f);
                    kit.Pot(b, px, 0, 4.988f, .97f, edge == i ? 0xE65579u : 0xF9684Du);
                    kit.Garland(b, V(px - .56f, .401f, 5.228f), 1.12f, 4, 0xE54F69);
                    kit.Foliage(b, V(px - i * .39f, .14f, 4.93f), .282f, 0xFF9A5E);
                }
                b.Box(1.39f * i, 0, 6.342f, .71f, .439f, 2.45f, 0xC47759);
                b.Box(1.39f * i, .439f, 6.339f, .791f, .074f, 2.54f, Cream);
                kit.Garland(b, V(1.39f * i - .451f, .581f, 5.29f), .902f, 3, 0xE03761);
                for (int n = 0; n < 5; n++)
                    kit.Foliage(b, V(1.37f * i, .631f + .061f * n, 5.62f + .445f * n), .442f, n % 2 == 0 ? 0xDC4273u : 0xFF9662u);
                kit.Olive(b, i * 7.47f, 7.4f, 0, 1.64f);
                kit.Pot(b, i * 6.89f, 0, 5.37f, 1.57f, 0xEA4967);

                float pole = i * 6.76f;
                b.Rod(V(pole, 0, 5.84f), V(pole, 4.35f, 5.84f), .087f, .055f, 0x85524B);
                b.Crown(pole, 4.37f, 5.84f, .113f, .141f, .112f, Gold);
                kit.Banner(b, pole, 4.23f, 5.75f, .72f, 1.61f, cloth);
                kit.Pennants(b, V(pole, 3.31f, 5.84f), V(i * 1.82f, 3.1f, 8.37f), 10);
                kit.Vine(b, x - 1.22f, 3.51f, 8.265f, 2.44f, .85f);
            }
            kit.Pennants(b, V(-1.78f, 2.95f, 8.297f), V(1.78f, 2.95f, 8.297f), 8);
            b.Make(root, paint, "Tribunas do Torneio das Nove Vidas");
        }


        void BuildEast()
        {
            var b = new Batch();
            kit.Place(b, Harbour);
            const float f = HarbourFront;
            kit.Shutter(b, 22.95f, 0.76f, f, 1.21f, 1.43f, 0x4B7D79, true);
            b.Box(24.02f, 2.46f, f - 0.13f, 3.20f, 0.62f, 0.22f, 0x446E73);
            b.Box(24.02f, 2.42f, f - 0.16f, 3.32f, 0.05f, 0.24f, Gold);
            kit.Inscription(b, "PORTO", 24.02f, 2.58f, f - 0.25f, 0.344f, Cream);
            kit.Banner(b, 25.67f, 4.66f, f - 0.24f, 0.57f, 1.17f, 0xB46158);

            const float x = 25.24f;
            float z = 15.47f;
            b.Rod(V(x, 0, z), V(x, 6.57f, z), 1.18f, 0.83f, 0xEDD2A6, 12);
            b.Rod(V(x, 0.37f, z), V(x, 0.58f, z), 1.20f, 1.16f, Cream, 12);
            b.Rod(V(x, 4.00f, z), V(x, 4.75f, z), 1.00f, 0.942f, 0xBE7664, 12);
            b.Rod(V(x, 6.28f, z), V(x, 6.57f, z), 1.10f, 1.18f, Limestone, 12);
            b.Rod(V(x, 6.57f, z), V(x, 6.73f, z), 1.18f, 1.16f, Cream, 12);
            b.Rod(V(x, 6.73f, z), V(x, 7.73f, z), 0.70f, 0.70f, 0x9CC9BF, 12);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Vector3 c = V(x + Mathf.Cos(a) * 0.73f, 0, z + Mathf.Sin(a) * 0.73f);
                b.Rod(c + V(0, 6.68f, 0), c + V(0, 7.79f, 0), 0.064f, 0.064f, Indigo, 5);
            }
            b.Rod(V(x, 7.72f, z), V(x, 8.57f, z), 0.97f, 0.05f, 0xB56855, 12);
            b.Crown(x, 8.61f, z, 0.143f, 0.17f, 0.143f, Gold);
            kit.Place(b, EastStreet);
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = 24.02f + side * 1.254f;
                b.Quad(V(sx - .112f, 2.756f, f - .258f), V(sx, 2.877f, f - .258f), V(sx + .112f, 2.756f, f - .258f), V(sx, 2.637f, f - .258f), Gold);
            }
            b.Make(root, paint, "Mercado e Capitania do Porto");
        }

        void BuildSkyline()
        {
            var ridge = new Batch();
            ridge.Box(-9.7f, -0.1f, 20.95f, 53.0f, 1.87f, 13.0f, 0xD09B77);
            ridge.Box(-9.7f, 1.72f, 16.95f, 53.15f, 0.31f, 5.15f, 0xE4B089);
            ridge.Box(-11.1f, 1.55f, 27.2f, 48.3f, 2.25f, 8.5f, 0xB9967B);
            ridge.Box(-11.1f, 3.72f, 24.1f, 48.5f, 0.27f, 2.68f, 0xD3AF8C);

            for (int i = 0; i < 15; i++)
            {
                float x = -42.2f + i * 4.82f;
                float z = kit.Roll(31.2f, 35.5f);
                float y = kit.Roll(0.5f, 2.6f);
                ridge.Crown(x, y, z, kit.Roll(5.0f, 9.7f), kit.Roll(4.1f, 7.1f), kit.Roll(5.5f, 7.8f), Shade(0x819776, kit.Roll(0.87f, 1.17f)), 9);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = 39f + i * 11.6f;
                float z = kit.Roll(47f, 59f);
                ridge.Crown(x, Sea - 0.07f, z, kit.Roll(7f, 14f), kit.Roll(1.8f, 4.1f), kit.Roll(5.5f, 9f), Shade(0x79A4A0, kit.Roll(0.85f, 1.10f)), 7);
            }
            ridge.Make(root, paint, "Terraced ridge and outer islands");

            var city = new Batch();
            uint[] houses = { 0xEECAA1, 0xDAA58C, 0xE4BA92, 0xDEB38B, 0xCCA48B };
            uint[] shutters = { 0x53706C, 0x617887, 0x99645D };
            for (int i = 0; i < 15; i++)
            {
                float x = -38f + i * 3.86f;
                float z = kit.Roll(24.1f, 29.7f);
                float h = kit.Roll(4.2f, 7.6f);
                kit.House(city, x, z, kit.Roll(2.85f, 3.78f), kit.Roll(3.1f, 5f), h, houses[i % houses.Length], shutters[i % shutters.Length], 1, false, 3.83f);
            }

            for (int i = 0; i < 14; i++)
            {
                float x = -37.04f + i * 4.24f;
                float z = kit.Roll(16f, 20.6f);
                float h = kit.Roll(4.12f, 8.05f);
                kit.House(city, x, z, kit.Roll(3.11f, 4.35f), kit.Roll(3.42f, 5.76f), h, houses[(i + 3) % houses.Length], shutters[(i + 1) % shutters.Length], 2, false, 1.88f);
                if (i % 3 == 0) kit.Cypress(city, x + 2.04f, 1.89f, z - 1.82f, kit.Roll(4.8f, 6f));
            }
            city.Make(root, paint, "Hill houses and cypresses");

            var keep = new Batch();
            kit.Place(keep, BellTowers);
            keep.Make(root, paint, "Three tiled bell towers");
        }

        Transform BuildBoat()
        {
            var b = new Batch();
            float[] station = { -2.66f, -2.27f, -1.73f, -0.80f, 0.36f, 1.39f, 2.15f, 2.70f };
            float[] widths = { 0.39f, 0.87f, 1.13f, 1.20f, 1.14f, 0.91f, 0.57f, 0.045f };
            float[] sheer = { 0.24f, 0.13f, 0.045f, 0, 0, 0.055f, 0.14f, 0.36f };
            float[] heights = { -1.44f, -0.60f, -0.34f, -0.06f, 0.21f, 0.46f, 0.747f };
            float[] beam = { 0.31f, 0.50f, 0.69f, 0.82f, 0.91f, 0.98f, 1.00f };
            uint[] paintwork = { 0x673643, 0xA34C43, 0xBE6148, 0x214D60, 0x266D72, 0xEABB81 };
            Vector3 Hull(int i, int j, int side)
            {
                float x = station[i] * Mathf.Lerp(0.89f, 1, (float)j / (heights.Length - 1));
                float y = heights[j] + sheer[i] * Mathf.Lerp(1.45f, 1f, (float)j / (heights.Length - 1));
                return V(x, y, side * widths[i] * beam[j]);
            }

            Vector3 Deck(int i, float side) => V(station[i], .69f + Mathf.Max(0, sheer[i] - .076f), widths[i] * side);
            for (int i = 0; i < station.Length - 1; i++)
            {
                for (int j = 0; j < heights.Length - 1; j++)
                {
                    b.Quad(Hull(i, j, -1), Hull(i, j + 1, -1), Hull(i + 1, j + 1, -1), Hull(i + 1, j, -1), Shade(paintwork[j], i % 2 == 0 ? 1.02f : 0.98f));
                    b.Quad(Hull(i + 1, j, 1), Hull(i + 1, j + 1, 1), Hull(i, j + 1, 1), Hull(i, j, 1), Shade(paintwork[j], 0.90f));
                }

                b.Quad(Hull(i, 0, -1), Hull(i + 1, 0, -1), Hull(i + 1, 0, 1), Hull(i, 0, 1), paintwork[0]);
                for (int plank = 0; plank < 11; plank++)
                {
                    float a = plank / 11f * 2 - 1;
                    float c = (plank + 1) / 11f * 2 - 1;
                    b.Quad(Deck(i, a), Deck(i, c - .018f), Deck(i + 1, c - .018f), Deck(i + 1, a), Shade(0xD8A06B, .88f + plank % 3 * .064f));
                    b.Quad(Deck(i, c - .018f), Deck(i, c), Deck(i + 1, c), Deck(i + 1, c - .018f), 0x975940);
                }
                b.Quad(Deck(i, 1), Hull(i, 6, 1), Hull(i + 1, 6, 1), Deck(i + 1, 1), 0xA66848);
                b.Quad(Deck(i + 1, -1), Hull(i + 1, 6, -1), Hull(i, 6, -1), Deck(i, -1), 0xB56E45);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 u = Hull(i, 6, side);
                    Vector3 v = Hull(i + 1, 6, side);
                    b.Rod(u, v, 0.059f, 0.054f, 0x754B48, 6);
                    Vector3 a = Vector3.Lerp(Hull(i, 4, side), Hull(i, 5, side), 0.51f);
                    Vector3 c = Vector3.Lerp(Hull(i + 1, 4, side), Hull(i + 1, 5, side), 0.51f);
                    b.Rod(a + V(0, 0, side * 0.025f), c + V(0, 0, side * 0.025f), 0.022f, 0.021f, Gold, 5);
                }
            }
            for (int j = 0; j < heights.Length - 1; j++)
            {
                int end = station.Length - 1;
                b.Quad(Hull(0, j, 1), Hull(0, j + 1, 1), Hull(0, j + 1, -1), Hull(0, j, -1), Shade(paintwork[j], 0.89f));
                b.Quad(Hull(end, j, -1), Hull(end, j + 1, -1), Hull(end, j + 1, 1), Hull(end, j, 1), Shade(paintwork[j], 0.89f));
            }
            b.Quad(Deck(0, -1), Hull(0, 6, -1), Hull(0, 6, 1), Deck(0, 1), 0xBC8056);
            b.Quad(Deck(7, 1), Hull(7, 6, 1), Hull(7, 6, -1), Deck(7, -1), 0xBC8056);
            b.Rod(Hull(0, 6, -1), Hull(0, 6, 1), .064f, .064f, 0x754B48);
            b.Box(-1.87f, 0.65f, 0.03f, 0.54f, 0.24f, 1.37f, 0xAC7453);
            b.Box(-1.87f, 0.89f, 0.03f, 0.66f, 0.058f, 1.46f, 0xD4A173);
            b.Box(1.68f, 0.67f, .25f, .61f, .139f, .54f, 0x9A6D54);
            for (int k = 0; k < 4; k++)
                b.Box(1.68f + k * .13f - .18f, .809f, .25f, .081f, .026f, .43f, 0xCB9B74);

            for (int i = 1; i < station.Length - 1; i++)
            {
                Vector3 a = Hull(i, 6, 1);
                Vector3 tip = a + V(0, 0.24f, -0.035f);
                b.Rod(a, tip, 0.045f, 0.036f, 0x9A6656, 6);
                if (i < station.Length - 2)
                    b.Rod(tip - V(0, 0.052f, 0), Hull(i + 1, 6, 1) + V(0, 0.188f, -0.035f), 0.022f, 0.022f, 0xD2BA90, 5);
            }

            const float mastX = 0.20f;
            const float mastZ = 0.19f;
            b.Rod(V(mastX, 0.65f, mastZ), V(mastX, 5.03f, mastZ), 0.085f, 0.048f, 0x99634B, 10);
            b.Rod(V(mastX, 1.58f, mastZ - 0.04f), V(-2.27f, 1.54f, mastZ - 0.08f), 0.052f, 0.037f, 0x9C674D);
            b.Rod(V(mastX, 4.82f, mastZ), V(2.80f, 1.03f, 0), 0.017f, 0.014f, 0x64574F, 5);
            b.Rod(V(-2.22f, 1.56f, -0.02f), Hull(0, 6, 1), 0.019f, 0.016f, 0x776253, 5);
            b.Rod(V(mastX, 4.74f, mastZ), Hull(5, 6, 1), 0.016f, 0.016f, 0x776253, 5);
            b.Rod(V(mastX, 4.74f, mastZ), Hull(4, 6, -1), 0.016f, 0.016f, 0x776253, 5);
            b.Rod(V(2.42f, 0.93f, 0), V(2.95f, 1.03f, 0), 0.075f, 0.046f, 0x89564B);
            b.Crown(2.86f, 1.05f, 0, 0.116f, 0.112f, 0.09f, Gold);

            Vector3 Mainsail(float u, float v)
            {
                float width = 2.31f * Mathf.Pow(1 - v, 0.89f) + 0.054f;
                float x = mastX - 0.075f - u * width;
                float y = 1.68f + v * 3.04f + u * 0.13f * (1 - v);
                float z = mastZ - Mathf.Sin(u * Mathf.PI) * Mathf.Sin((v * 0.78f + 0.10f) * Mathf.PI) * 0.52f - 0.10f;
                return V(x, y, z);
            }
            Vector3 Jib(float u, float v)
            {
                float right = Mathf.Lerp(2.54f, 0.43f, v);
                float left = Mathf.Lerp(0.52f, 0.40f, v);
                return V(Mathf.Lerp(left, right, u), 1.18f + v * 3.06f + u * 0.10f,
                    0.21f + (1 - v) * (.51f * (1 - u) + .04f) - Mathf.Sin(u * Mathf.PI) * (1 - v) * .083f);
            }

            void SailPanel(Vector3 a, Vector3 c, Vector3 d, Vector3 e, uint tint)
            {
                b.Quad(a, c, d, e, tint);
                b.Quad(e, d, c, a, Shade(tint, 0.93f));
            }

            for (int i = 0; i < 15; i++)
            {
                float u = i / 15f, nu = (i + 1) / 15f;
                for (int j = 0; j < 16; j++)
                {
                    float v = j / 16f, nv = (j + 1) / 16f;
                    uint tint = j == 1 ? 0xC65244u : j == 3 ? 0xE9AC5Cu : Shade(0xFFF0C9, 0.967f + (i % 3) * 0.012f);
                    SailPanel(Mainsail(u, v), Mainsail(nu, v), Mainsail(nu, nv), Mainsail(u, nv), tint);
                    if (i < 10)
                    {
                        float t = i / 10f, nt = (i + 1) / 10f;
                        SailPanel(Jib(t, v), Jib(t, nv), Jib(nt, nv), Jib(nt, v), j == 1 ? 0x357B7Bu : j == 3 ? 0xE9AC5Cu : Shade(0xF9DEAC, 0.95f + (i % 3) * 0.016f));
                    }
                }
            }

            Vector3 Crest(float x, float y) => Mainsail(0.50f - x * 0.232f, 0.42f + y * 0.113f) + V(0, 0, -0.059f);
            Vector3 EyePatch(float angle, float r) => Crest(Mathf.Cos(angle) * .71f * r, -.07f + Mathf.Sin(angle) * .52f * r);
            const uint crest = 0xB44D42;
            for (int i = 0; i < 32; i++)
            {
                float a = i * 2 * Mathf.PI / 32, c = (i + 1) * 2 * Mathf.PI / 32;
                b.Quad(Crest(Mathf.Cos(a) * 1.23f, Mathf.Sin(a) * 1.23f), Crest(Mathf.Cos(a) * 1.08f, Mathf.Sin(a) * 1.08f),
                    Crest(Mathf.Cos(c) * 1.08f, Mathf.Sin(c) * 1.08f), Crest(Mathf.Cos(c) * 1.23f, Mathf.Sin(c) * 1.23f), crest);
                b.Tri(Crest(0, -.07f), EyePatch(c, .51f), EyePatch(a, .51f), crest);
                b.Quad(EyePatch(a, .51f), EyePatch(c, .51f), EyePatch(c, 1), EyePatch(a, 1), crest);
            }
            b.Tri(Crest(-0.67f, 0.03f), Crest(-0.61f, 0.88f), Crest(-0.13f, 0.37f), crest);
            b.Tri(Crest(0.13f, 0.37f), Crest(0.61f, 0.88f), Crest(0.67f, 0.03f), crest);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = Crest(side * 0.25f, 0.035f) + V(0, 0, -0.027f);
                Vector3 c = Crest(side * 0.47f, 0.035f) + V(0, 0, -0.027f);
                b.Rod(a, c, 0.017f, 0.017f, 0xFFF0C9, 6);
            }
            b.Crown(mastX, 5.03f, mastZ, 0.081f, 0.10f, 0.081f, Gold);
            for (int i = 1; i <= 5; i++)
            {
                Vector3 a = Hull(i, 6, -1);
                b.Rod(a + V(0, -.12f, -.011f), a + V(0, -.12f, -.055f), .047f, .041f, Gold);
            }
            for (int i = 0; i < 3; i++)
            {
                float y = .795f + i * .066f;
                b.Rod(V(mastX, y, mastZ), V(mastX, y + .053f, mastZ), .109f, .107f, 0xDBB079, 10);
            }
            for (int i = 0; i < 2; i++)
            {
                float px = i == 0 ? -.991f : .989f;
                float pz = i == 0 ? -1.228f : -1.056f;
                b.Rod(V(px, .762f, pz + .091f), V(px, .55f, pz), .024f, .024f, 0x845B45);
                kit.LifeRing(b, px, .241f, pz, .277f);
            }
            b.Rod(V(-2.307f, .723f, .59f), V(-2.307f, 1.395f, .59f), .035f, .041f, Indigo);
            kit.Lantern(b, -2.307f, 1.204f, .335f, .570f);
            for (int i = 0; i < 3; i++)
            {
                float r = .165f + i * .044f;
                for (int k = 0; k < 14; k++)
                {
                    Vector3 P(int n) => V(-.83f + r * Mathf.Cos(n * Mathf.PI / 7), .721f, -.568f + r * Mathf.Sin(n * Mathf.PI / 7));
                    b.Rod(P(k), P(k + 1), .024f, .024f, 0xF3D099, 5);
                }
            }
            b.Rod(Mainsail(0, 1), V(mastX, 4.77f, mastZ), .022f, .022f, 0x996848);
            b.Rod(Mainsail(1, 0), V(-2.26f, 1.54f, .105f), .022f, .022f, 0x996848);
            b.Rod(Mainsail(0, 0), V(mastX, 1.581f, .155f), .022f, .022f, 0x996848);
            b.Rod(Jib(0, 1), V(mastX, 4.507f, mastZ), .018f, .018f, 0xA67450);
            b.Rod(Jib(0, 0), V(mastX, .78f, mastZ), .019f, .019f, 0x996848);
            b.Rod(Jib(1, 0), V(2.748f, 1.028f, 0), .02f, .02f, 0x996848);
            b.Make(Boat, paint, "Sardinha, convés e velame");


            var pennant = new Batch();
            pennant.Quad(V(0.03f, -0.04f, 0), V(0, 0.04f, 0), V(-0.52f, 0.105f, -0.015f), V(-0.51f, 0.02f, -0.03f), 0xBA6558);
            Vector3 a1 = V(0, 0.04f, 0), a2 = V(0.03f, -0.28f, 0), a3 = V(-0.85f, -0.10f, -0.019f);
            pennant.Tri(a1, a2, a3, 0xBA6558);
            pennant.Tri(a3, a2, a1, 0xA75F53);
            Transform flag = pennant.Make(Boat, paint, "Mast pennant", false);
            flag.localPosition = V(mastX, 4.97f, mastZ);
            return flag;
        }
    }
}