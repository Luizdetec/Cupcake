using UnityEngine;
using Batch = Mare.PortTown.Batch;

namespace Mare
{
    internal sealed class Market
    {
        const uint Pine = 0xCA8150, Rim = 0xF7B96F, Dark = 0x75423B, Blue = 0x246069;
        const uint Linen = 0xFFE9BE, Brass = 0xFFC362;
        readonly Batch wood = new();
        readonly System.Random random = new(715);

        public void Stand(float x, float z, float width, float top, int index)
        {
            bool bakery = x < -20;
            bool low = top < 1.5f;
            float left = x - width * .5f, right = x + width * .5f;
            float front = z - 1.04f;
            float sill = low ? top : .84f;
            uint paint = index % 3 == 0 ? Blue : index % 3 == 1 ? 0x9F4A3Cu : 0x4D7775u;
            wood.Box(x, .02f, z, width - .10f, sill - .1f, 1.92f, Dark);
            int planks = Mathf.RoundToInt(width / .228f);
            for (int i = 0; i < planks; i++)
            {
                float w = width / planks;
                wood.Box(left + w * (i + .5f), .10f, front + .09f, w - .016f, sill - .18f, .09f, i % 3 == 1 ? 0xA25B3Eu : 0xB76B47u);
                wood.Box(left + w * (i + .5f), sill - .078f, z, w - .008f, .075f, 2.06f, i % 3 == 1 ? Rim : Pine);
            }
            wood.Box(x, .03f, front + .036f, width, .13f, .12f, Dark);
            wood.Box(x, sill - .15f, front + .033f, width, .12f, .124f, paint);
            wood.Box(x, sill - .051f, front + .02f, width, .049f, .134f, Rim);
            foreach (int side in new[] { -1, 1 })
            {
                float post = x + (width * .5f - .08f) * side;
                wood.Box(post, 0, front + .09f, .13f, sill, .205f, Dark);
                wood.Box(post, .09f, front - .024f, .139f, .076f, .03f, Brass);
                if (low) continue;
                wood.Box(post, sill, front + .25f, .093f, top - sill - .07f, .102f, Dark);
                wood.Box(post, sill, z + .88f, .098f, top - sill, .105f, Dark);
                wood.Rod(new(post, top - .23f, front + .23f), new(post - side * .34f, top - .1f, front + .23f), .042f, .042f, Pine);
                wood.Rod(new(post, sill, front + .25f), new(post, sill + .11f, front + .25f), .082f, .082f, Brass);
            }
            float plaque = sill * .50f;
            wood.Box(x, plaque - .167f, front, .74f, .34f, .053f, Rim);
            wood.Box(x, plaque - .142f, front - .033f, .68f, .288f, .044f, paint);
            var center = new Vector3(x, plaque, front - .064f);
            if (bakery)
            {
                wood.Crown(center.x, center.y, center.z, .21f, .099f, .042f, Brass);
                for (int i = -1; i < 2; i++)
                {
                    var pt = center + new Vector3(i * .09f, .006f, -.047f);
                    wood.Rod(pt + new Vector3(-.023f, -.039f, 0), pt + new Vector3(.023f, .05f, 0), .008f, .008f, Linen);
                }
            }
            else
            {
                wood.Crown(x + .02f, plaque, center.z, .168f, .097f, .033f, Linen);
                wood.Tri(center + new Vector3(-.21f, -.092f, 0), center + new Vector3(-.21f, .092f, 0), center + new Vector3(-.086f, 0, 0), Linen);
                wood.Crown(x + .112f, plaque + .02f, center.z - .033f, .02f, .022f, .012f, Dark);
            }
            if (low)
            {
                wood.Floor(left + .09f, right - .09f, front + .02f, front + .135f, top - .001f, Linen);
                return;
            }
            Produce(x, front, width, sill, bakery, index);
            uint canvas = index % 3 == 0 ? 0x2F9290u : index % 3 == 1 ? 0xC25042u : 0xD68439u;
            float span = width / 9;
            for (int stripe = 0; stripe < 9; stripe++)
            {
                uint color = stripe % 2 == 0 ? canvas : Linen;
                float a = left + span * stripe;
                float b = a + span;
                wood.Quad(new(a, top - .054f, front), new(a, top, front + 1.6f), new(b, top, front + 1.6f), new(b, top - .054f, front), color);
                wood.Floor(a, b, front + 1.6f, front + 2.08f, top, color);
                for (int j = 0; j < 6; j++)
                {
                    float u = j / 6f, v = (j + 1) / 6f;
                    float hem = top - .147f;
                    wood.Quad(new(a + u * span, hem - .11f * Mathf.Sin(Mathf.PI * u), front), new(a + u * span, top - .054f, front), new(a + v * span, top - .054f, front), new(a + v * span, hem - .11f * Mathf.Sin(Mathf.PI * v), front), color);
                }
            }
            wood.Quad(new(left, top - .052f, front), new(left, top - .048f, front + .115f),
                new(right, top - .048f, front + .115f), new(right, top - .052f, front), Linen);
            wood.Box(x, top - .12f, z, width, .059f, 2, Dark);
            wood.Box(x, top - .128f, front + .008f, width, .023f, .043f, Brass);
            wood.Box(left + .014f, top - .137f, z, .05f, .14f, 2.07f, Dark);
            wood.Box(right - .014f, top - .137f, z, .05f, .14f, 2.07f, Dark);
        }

        void Produce(float x, float front, float width, float y, bool bakery, int index)
        {
            float tray = (width - .34f) / 3;
            for (int i = -1; i <= 1; i++)
            {
                float middle = x + i * tray;
                for (int row = 0; row < 3; row++)
                {
                    float baseY = y + .155f + row * .084f;
                    float depth = front + .33f + row * .27f;
                    wood.Box(middle, baseY - .18f, depth, tray - .025f, .113f, .34f, Pine);
                    for (int j = -1; j <= 1; j++)
                    {
                        float px = middle + tray * .29f * j;
                        bool fruit = !bakery && (i + index) % 2 == 0;
                        uint color = bakery ? 0xEEAD54u : fruit ? 0xE85137u : i > 0 ? 0x96B361u : 0xFAB643u;
                        wood.Crown(px, baseY, depth, .107f, bakery ? .091f : .13f, bakery ? .165f : .105f, color);
                        if (!bakery && random.Next(3) != 0)
                            wood.Crown(px + .04f, baseY + .121f, depth, .071f, .038f, .056f, 0x35765A);
                    }
                }
                wood.Box(middle, y, front + .148f, tray - .025f, .144f, .056f, Dark);
                wood.Box(middle, y + .135f, front + .143f, tray - .02f, .032f, .064f, Rim);
            }
        }

        public void Finish(Transform root) => wood.Make(root, Ink.Paint("FFFFFF"), "Feira do Sol");

        public static Transform Scroll(Transform root)
        {
            var b = new Batch();
            b.Box(0, -.25f, 0, .412f, .50f, .028f, Linen);
            b.Face(-.181f, .181f, -.205f, .205f, -.018f, 0xF8D486);
            for (int side = -1; side <= 1; side += 2)
            {
                float y = side * .24f;
                b.Rod(new(-.24f, y, 0), new(.24f, y, 0), .047f, .047f, 0xC76A32, 12);
                b.Rod(new(-.209f, y, 0), new(.209f, y, 0), .053f, .053f, 0xFFB75B, 12);
            }
            for (int i = 0; i < 7; i++)
                b.Crown(-.12f + i * .037f, -.12f + .036f * i + .034f * Mathf.Sin(i * 1.2f), -.025f, .014f, .017f, .012f, Dark, 6);
            b.Crown(.093f, .079f, -.052f, .084f, .108f, .05f, 0xAE322C, 10);
            b.Crown(.093f, .079f, -.098f, .039f, .055f, .022f, Brass, 6);
            return b.Make(root, Ink.Paint("FFFFFF"), "Carta náutica", false);
        }
    }
}
