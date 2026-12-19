using UnityEngine;
using static Mare.Batch;

namespace Mare
{
    internal enum Piece { House, Shop, Tower, Olive, Pennants, Lantern, Pot, Vine, Barrel, LifeRing }

    // One piece of a town layout: what it is, where it stands and how it is dressed.
    internal readonly struct Prop
    {
        public readonly Piece Piece;
        public readonly Vector3 At, To;
        public readonly float Width, Height, Depth, Size;
        public readonly uint Color, Trim;
        public readonly int Count;

        Prop(Piece piece, Vector3 at, float size = 0, uint color = 0, float width = 0, float height = 0, float depth = 0,
            uint trim = 0, int count = 0, Vector3 to = default)
        {
            Piece = piece; At = at; To = to; Size = size; Color = color;
            Width = width; Height = height; Depth = depth; Trim = trim; Count = count;
        }

        public static Prop House(float x, float z, float w, float d, float h, uint plaster, uint trim, int bays) =>
            new(Piece.House, V(x, 0, z), width: w, depth: d, height: h, color: plaster, trim: trim, count: bays);
        public static Prop Shop(float x, float z, float w, float d, float h, uint plaster, uint trim, int bays) =>
            new(Piece.Shop, V(x, 0, z), width: w, depth: d, height: h, color: plaster, trim: trim, count: bays);
        public static Prop Tower(float x, float z, float y, float w, float h, uint plaster, uint cloth) =>
            new(Piece.Tower, V(x, y, z), width: w, height: h, color: plaster, trim: cloth);
        public static Prop Olive(float x, float z, float size) => new(Piece.Olive, V(x, 0, z), size);
        public static Prop Pennants(Vector3 left, Vector3 right, int count) => new(Piece.Pennants, left, to: right, count: count);
        public static Prop Lantern(float x, float y, float z, float size) => new(Piece.Lantern, V(x, y, z), size);
        public static Prop Pot(float x, float z, float size, uint flowers) => new(Piece.Pot, V(x, 0, z), size, flowers);
        public static Prop Vine(float x, float y, float z, float span, float drop) => new(Piece.Vine, V(x, y, z), width: span, height: drop);
        public static Prop Barrel(float x, float z, float size) => new(Piece.Barrel, V(x, 0, z), size);
        public static Prop LifeRing(float x, float y, float z, float radius) => new(Piece.LifeRing, V(x, y, z), radius);
    }

    // The pieces Porto Ronrom is built from. Pieces with a random spread draw from the one generator
    // the whole town shares, so the order of the calls is part of the result.
    internal sealed class TownKit
    {
        public const uint Cream = 0xFFDEA6;
        public const uint Limestone = 0xE8B789;
        public const uint Mortar = 0xB98770;
        public const uint Indigo = 0x29334D;
        public const uint Teal = 0x427F7C;
        public const uint Gold = 0xF1BD64;
        public const uint Tile = 0xC66C51;

        readonly System.Random random;

        public TownKit(System.Random random) => this.random = random;

        public float Roll(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        public void Place(Batch b, Prop[] props)
        {
            foreach (var p in props)
            {
                Vector3 at = p.At;
                switch (p.Piece)
                {
                    case Piece.House or Piece.Shop:
                        House(b, at.x, at.z, p.Width, p.Depth, p.Height, p.Color, p.Trim, p.Count, p.Piece == Piece.Shop);
                        break;
                    case Piece.Tower: Tower(b, at.x, at.z, at.y, p.Width, p.Height, p.Color, p.Trim); break;
                    case Piece.Olive: Olive(b, at.x, at.z, at.y, p.Size); break;
                    case Piece.Pennants: Pennants(b, at, p.To, p.Count); break;
                    case Piece.Lantern: Lantern(b, at.x, at.y, at.z, p.Size); break;
                    case Piece.Pot: Pot(b, at.x, at.y, at.z, p.Size, p.Color); break;
                    case Piece.Vine: Vine(b, at.x, at.y, at.z, p.Width, p.Height); break;
                    case Piece.Barrel: Barrel(b, at.x, at.y, at.z, p.Size); break;
                    case Piece.LifeRing: LifeRing(b, at.x, at.y, at.z, p.Size); break;
                }
            }
        }

        public void Rope(Batch b, Vector3 a, Vector3 c, float slack, float radius)
        {
            Vector3 p = a;
            for (int i = 1; i <= 9; i++)
            {
                float f = i / 9f;
                Vector3 q = Vector3.Lerp(a, c, f) - V(0, 4 * f * (1 - f) * slack, 0);
                b.Rod(p, q, radius, radius, 0xE2BC87, 5);
                p = q;
            }
        }

        public void Mooring(Batch b, float x, float z, float h)
        {
            b.Rod(V(x, -1.04f, z), V(x, h, z), .152f, .129f, 0x8A5143, 10);
            for (int i = 0; i < 3; i++)
            {
                float y = h - .27f + i * .054f;
                b.Rod(V(x, y, z), V(x, y + .046f, z), .148f, .153f, i % 2 == 0 ? 0xD9AC78u : 0xECC892u, 10);
            }
            b.Rod(V(x, h - .067f, z), V(x, h + .012f, z), .142f, .142f, 0x563F42, 10);
            b.Rod(V(x, h + .012f, z), V(x, h + .024f, z), .111f, .109f, 0xD79A68, 10);
        }

        public void LifeRing(Batch b, float x, float y, float z, float r)
        {
            Vector3 Point(float angle) => V(x + r * Mathf.Cos(angle), y + r * Mathf.Sin(angle), z);
            for (int i = 0; i < 24; i++)
                b.Rod(Point(i * Mathf.PI / 12), Point((i + 1) * Mathf.PI / 12), .205f * r, .205f * r, i % 6 < 3 ? 0xE75D47u : 0xFFEABE, 6);
        }

        public void Arch(Batch b, float x, float baseY, float z, float radius, float spring, float trim, uint stone, uint fill = 0)
        {
            float y = baseY + spring;
            b.Face(x - radius - trim, x - radius, baseY, y, z, stone);
            b.Face(x + radius, x + radius + trim, baseY, y, z, stone);
            if (fill != 0) b.Face(x - radius, x + radius, baseY, y, z + 0.009f, fill);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 12;
                float c = (i + 1) * Mathf.PI / 12;
                Vector3 ai = V(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius, z);
                Vector3 ci = V(x + Mathf.Cos(c) * radius, y + Mathf.Sin(c) * radius, z);
                Vector3 ao = V(x + Mathf.Cos(a) * (radius + trim), y + Mathf.Sin(a) * (radius + trim), z);
                Vector3 co = V(x + Mathf.Cos(c) * (radius + trim), y + Mathf.Sin(c) * (radius + trim), z);
                b.Quad(ai, ci, co, ao, Shade(stone, i % 3 == 0 ? 0.93f : 1.01f));
                if (fill != 0)
                {
                    Vector3 inset = V(0, 0, 0.009f);
                    b.Tri(V(x, y, z + inset.z), ci + inset, ai + inset, fill);
                }
            }
        }

        public void Shutter(Batch b, float x, float y, float f, float w, float h, uint trim, bool flower)
        {
            float half = w * .5f;
            Arch(b, x, y, f - .056f, half, h - half, .089f, Cream, Indigo);
            b.Face(x - half + .086f, x + half - .086f, y + .078f, y + h - half * .60f, f - .065f, 0x345D72);
            b.Face(x - half + .086f, x - .012f, y + .078f, y + h - half * .62f, f - .069f, flower ? 0xE79656u : 0x65919C);
            b.Tri(V(x - half + .087f, y + h * .45f, f - .079f), V(x - half + .087f, y + h - half * .64f, f - .079f), V(x - .03f, y + h - half * .64f, f - .079f), flower ? 0xFFCC77u : 0x8CB5B1);
            b.Tri(V(x + .04f, y + .12f, f - .075f), V(x + .04f, y + h * .53f, f - .075f), V(x + half - .089f, y + h * .53f, f - .075f), flower ? 0xD38A54u : 0x507E89);
            b.Box(x, y + .048f, f - .08f, .044f, h - half * .40f, .082f, Indigo);
            b.Box(x, y + h * .53f, f - .084f, w - .09f, .046f, .083f, Indigo);
            for (int i = -1; i <= 1; i += 2)
            {
                float side = x + i * (half + w * .156f);
                b.Box(side, y + .048f, f - .08f, w * .30f, h * .76f, .083f, trim);
                for (int n = 0; n < 6; n++)
                    b.Box(side, y + .13f + n * h * .102f, f - .129f, w * .23f, .032f, .034f, Shade(trim, .72f));
                b.Box(side, y + h * .74f, f - .136f, w * .31f, .049f, .039f, Shade(trim, 1.16f));
            }
            b.Box(x, y - .10f, f - .103f, w + .22f, .093f, .29f, Cream);
            if (!flower) return;
            b.Box(x, y - .15f, f - .27f, w * .86f, .21f, .24f, 0xAC6251);
            b.Box(x, y + .026f, f - .274f, w * .95f, .055f, .28f, 0xDC8660);
            for (int i = 0; i < 5; i++)
            {
                float px = x + w * (i * .16f - .32f);
                float py = y + .09f + i % 3 * .054f;
                b.Crown(px, py, f - .30f, w * .16f, .155f, .121f, i % 2 == 0 ? 0x50795Du : 0x84A454u, 5);
                Blossom(b, V(px + .029f, py + .093f, f - .406f), .062f, i % 2 == 0 ? 0xF15670u : 0xFFAD69u);
            }
        }

        public void Door(Batch b, float x, float y, float z, float w, float h, uint color)
        {
            float lintel = h - w * .5f;
            Arch(b, x, y, z - .075f, w * .5f, lintel, .134f, Cream, Indigo);
            Arch(b, x, y + .05f, z - .108f, w * .44f, lintel - .09f, .039f, Shade(color, .68f), 0xEDA257);
            b.Face(x - w * .44f, x + w * .44f, y + .064f, y + lintel, z - .112f, Shade(color, .681f));
            for (int i = 0; i < 5; i++)
            {
                float left = x - w * .44f + i * w * .176f;
                b.Face(left, left + w * .176f - .014f, y + .07f, y + lintel, z - .116f, Shade(color, i % 2 == 0 ? 1 : .94f));
            }
            b.Box(x, y + lintel - .069f, z - .111f, w * .90f, .086f, .081f, Shade(color, .72f));
            b.Box(x, y + .154f, z - .121f, w * .899f, .082f, .084f, Shade(color, .81f));
            b.Box(x, y + h - .042f, z - .081f, .183f, .205f, .151f, 0xFFE0A4);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(x + side * (w * .50f + .066f), y + lintel - .067f, z - .086f, .189f, .112f, .146f, Limestone);
                b.Box(x + side * (w * .50f + .066f), y + .069f, z - .079f, .177f, .251f, .159f, Shade(Limestone, .91f));
                b.Rod(V(x, y + lintel, z - .127f), V(x + side * .301f * w, y + lintel + .274f * w, z - .127f), .022f, .018f, Indigo, 5);
            }
            b.Rod(V(x, y + lintel, z - .127f), V(x, y + lintel + .411f * w, z - .127f), .022f, .018f, Indigo, 5);
            b.Box(x + w * .27f, y + h * .35f, z - .132f, .117f, .235f, .049f, Shade(color, .54f));
            b.Crown(x + w * .27f, y + h * .413f, z - .175f, .058f, .062f, .053f, Gold, 7);
            b.Box(x, y, z - .164f, w + .42f, .104f, .399f, Limestone);
            b.Box(x, y + .104f, z - .165f, w + .45f, .038f, .417f, Cream);
        }

        public void Lantern(Batch b, float x, float y, float z, float size, bool pole = false, float baseY = 0)
        {
            Vector3 P(float h) => V(x, y + h * size, z);
            if (pole)
            {
                b.Rod(V(x, baseY, z), P(-.23f), .074f * size, .051f * size, Indigo);
                b.Rod(V(x, baseY + .014f, z), V(x, baseY + .31f * size, z), .127f * size, .095f * size, Indigo);
                b.Rod(P(-.38f), P(-.322f), .092f * size, .08f * size, Gold);
            }
            else
            {
                b.Box(x, y + .29f * size, z + .34f, .129f * size, .31f * size, .125f, Indigo);
                b.Rod(P(.456f), P(.456f) + V(0, 0, .33f), .031f, .039f, Indigo);
                b.Rod(P(.321f), P(.48f), .028f, .031f, Indigo);
            }
            b.Rod(P(-.261f), P(-.186f), .077f * size, .171f * size, Indigo, 6);
            b.Rod(P(-.19f), P(.165f), .139f * size, .173f * size, 0xFFCF6D, 6);
            b.Rod(P(.156f), P(.198f), .205f * size, .205f * size, 0x9E593F, 6);
            b.Rod(P(.198f), P(.346f), .207f * size, .039f * size, Indigo, 6);
            b.Crown(x, y + .342f * size, z, .058f * size, .068f * size, .058f * size, Gold);
            for (int i = -1; i <= 1; i += 2)
                b.Rod(P(-.19f) + V(.071f * i, 0, -.122f) * size, P(.17f) + V(.088f * i, 0, -.15f) * size, .014f * size, .014f * size, Indigo, 5);
        }

        public void Blossom(Batch b, Vector3 p, float r, uint color)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = 1.257f * i;
                Vector3 u = V(Mathf.Cos(a), Mathf.Sin(a), .1f) * r;
                Vector3 v = V(-u.y, u.x, 0) * .45f;
                b.Quad(p, p + u * .69f + v, p + u, p + u * .69f - v, Shade(color, 1 + .124f * Mathf.Sin(a)));
            }
            b.Quad(p + V(-.21f, 0, -.09f) * r, p + V(0, .22f, -.09f) * r, p + V(.21f, 0, -.09f) * r, p + V(0, -.21f, -.09f) * r, 0xFFDF80);
        }

        public void Foliage(Batch b, Vector3 p, float r, uint flowers)
        {
            b.Crown(p.x, p.y, p.z, r * .85f, r * .57f, r * .58f, 0x34695B, 6);
            for (int i = 0; i < 13; i++)
            {
                float a = 2.40f * i + p.x * 3f + p.z * 7f;
                float radius = Roll(.42f, 1.10f) * r;
                Vector3 start = p + V(Mathf.Cos(a) * .24f, Mathf.Sin(a) * .10f, -.38f) * r;
                Vector3 leaf = V(Mathf.Cos(a), Mathf.Sin(a) * .75f, -.34f) * radius;
                Vector3 half = V(-leaf.y, leaf.x, 0).normalized * r * .18f;
                Vector3 mid = start + leaf * .55f - V(0, 0, .043f);
                uint green = i % 3 == 0 ? 0x4B926Bu : i % 2 == 0 ? 0x83AA4Du : 0x33765Bu;
                b.Tri(start, mid + half, start + leaf, green);
                b.Tri(start, start + leaf, mid - half, Shade(green, .81f));
                if ((i == 0 || i == 3 || i == 6 || i == 8 || i == 11) && flowers != 0)
                    Blossom(b, p + V(Mathf.Cos(a) * .67f, Mathf.Sin(a) * .42f + .09f, -.80f) * r, r * Roll(.27f, .385f), i % 2 == 0 ? flowers : Shade(flowers, 1.14f));
            }
        }

        public void Vine(Batch b, float x, float y, float z, float span, float drop)
        {
            Vector3 a = V(x, y, z);
            for (int side = 0; side <= 1; side++)
            {
                float px = x + span * side;
                b.Rod(V(px, y, z), V(px, y, z + .383f), .039f, .047f, 0x704938, 5);
            }
            for (int n = 0; n <= 8; n++)
            {
                float t = n / 8f;
                Vector3 p = V(x + span * t, y - .18f * Mathf.Sin(t * Mathf.PI), z - .05f * Mathf.Cos(t * 5));
                if (n > 0) b.Rod(a, p, .042f, .035f, 0x674941, 5);
                a = p;
                Foliage(b, p, Roll(.223f, .343f), n % 3 == 0 ? 0xD33767u : 0xED5673u);
                if (n % 3 != 0) continue;
                float length = drop * Roll(.52f, 1f);
                Vector3 prev = p;
                for (float k = .18f; k < length; k += .213f)
                {
                    Vector3 q = p + V(.093f * Mathf.Sin(k * 6), -k, -.063f);
                    b.Rod(prev, q, .018f, .012f, 0x456044, 5);
                    Foliage(b, q, Roll(.164f, .211f) * (1 - .42f * k / length), k < length * .68f ? 0xCF3568u : 0);
                    prev = q;
                }
            }
        }

        public void Pot(Batch b, float x, float y, float z, float s, uint flowers)
        {
            Vector3 P(float h) => V(x, y + h * s, z);
            b.Rod(P(0), P(.08f), s * .22f, s * .235f, 0xA84B3D, 10);
            b.Rod(P(.08f), P(.37f), s * .22f, s * .36f, 0xC76144, 10);
            b.Rod(P(.37f), P(.59f), s * .36f, s * .283f, 0xE48958, 10);
            b.Rod(P(.46f), P(.516f), s * .34f, s * .322f, 0xFFE0A5, 10);
            b.Rod(P(.59f), P(.675f), s * .337f, s * .337f, 0xB95646, 10);
            Foliage(b, P(.772f), s * .463f, flowers);
            Foliage(b, P(.93f) + V(.104f, 0, .011f), s * .302f, flowers);
        }

        public void Garland(Batch b, Vector3 start, float width, int count, uint flowers)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = start + V(width * (i + .5f) / count, Roll(-.041f, .065f), Roll(-.04f, .058f));
                Foliage(b, p, width / count * Roll(.64f, .86f), i % 3 == 0 ? 0xFFA13Eu : flowers);
            }
        }

        public void Roof(Batch b, float x, float y, float z, float w, float d, float height, uint color, float shift = 0)
        {
            float left = x - w / 2 - 0.16f, right = x + w / 2 + 0.16f;
            float front = z - d / 2 - 0.27f, back = z + d / 2 + 0.22f, ridge = z + shift;
            b.Quad(V(left, y, front), V(left, y + height, ridge), V(right, y + height, ridge), V(right, y, front), color);
            b.Quad(V(right, y, back), V(right, y + height, ridge), V(left, y + height, ridge), V(left, y, back), Shade(color, 0.87f));
            b.Tri(V(left, y, back), V(left, y + height, ridge), V(left, y, front), Shade(color, 0.90f));
            b.Tri(V(right, y, front), V(right, y + height, ridge), V(right, y, back), Shade(color, 0.92f));

            int count = Mathf.RoundToInt(w / 0.24f);
            for (int i = 0; i <= count; i++)
            {
                float tx = Mathf.Lerp(left + 0.04f, right - 0.04f, (float)i / count);
                uint glaze = Shade(color, Roll(0.87f, 1.20f));
                b.Rod(V(tx, y + 0.018f, front - 0.042f), V(tx, y + height + 0.012f, ridge + 0.017f), 0.051f, 0.039f, glaze, 5);
                b.Rod(V(tx, y + height + 0.012f, ridge), V(tx, y + 0.02f, back), 0.044f, 0.052f, Shade(glaze, 0.86f), 5);
            }
            b.Rod(V(left - 0.06f, y + height + 0.025f, ridge), V(right + 0.06f, y + height + 0.025f, ridge), 0.098f, 0.091f, Shade(color, 1.13f));
            b.Box(x, y - 0.14f, front + 0.098f, w + 0.34f, 0.13f, 0.25f, 0x92574B);
            for (float bx = left + 0.2f; bx < right; bx += 0.7f)
                b.Box(bx, y - 0.27f, front + 0.24f, 0.13f, 0.20f, 0.44f, 0x8D5C54);
        }

        public void House(Batch b, float x, float z, float w, float d, float h, uint plaster, uint trim, int bays, bool shop, float baseY = 0)
        {
            float front = z - d / 2;
            b.Box(x, baseY, z, w, h, d, plaster);
            b.Box(x, baseY, z, w + 0.13f, 0.35f, d + 0.1f, Shade(plaster, 0.85f));
            if (baseY == 0)
            {
                b.Box(x, .346f, z, w + .16f, .076f, d + .119f, Shade(plaster, .963f));
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int row = 0; row < 9; row++)
                    {
                        float width = row % 2 == 0 ? .292f : .186f;
                        float px = x + side * (w * .5f - width * .5f + .013f);
                        b.Box(px, .456f + row * .294f, front - .033f, width, .266f, .078f, Shade(plaster, row % 3 == 0 ? 1.094f : 1.052f));
                    }
                }
            }
            b.Box(x, baseY + h - 0.43f, z, w + 0.17f, 0.105f, d + 0.125f, Shade(plaster, 1.10f));
            int levels = h > 6.6f ? 2 : 1;
            for (int i = 0; i < levels; i++)
            {
                float balconyY = baseY + h - 2.24f - i * 2.37f;
                b.Box(x, balconyY - 0.27f, z, w + 0.07f, 0.08f, d + 0.13f, Shade(plaster, 0.9f));
                for (int j = 0; j < bays; j++)
                {
                    float center = x - w * 0.5f + (j + 0.5f) * w / bays;
                    bool windowBox = (i + j + bays) % 3 != 0 && !(shop && bays == 3 && j == 1);
                    Shutter(b, center, balconyY, front, Mathf.Min(1.23f, w / bays * .53f), 1.43f, trim, windowBox);
                }
            }
            Door(b, shop ? x + w * 0.26f : x, baseY, front, shop ? 1.04f : 1.16f, Mathf.Min(2.25f, h * 0.43f), trim);
            if (!shop && w > 4.4f)
                Shutter(b, x - w * 0.30f, baseY + 0.84f, front, 0.73f, 1.07f, trim, false);

            Roof(b, x, baseY + h, z, w, d, 0.73f + w * 0.10f, Shade(Tile, Roll(0.89f, 1.08f)), d * 0.13f);
            float chimney = x + w * 0.26f;
            b.Box(chimney, baseY + h + 0.85f, z + 0.48f, 0.44f, 1.12f, 0.45f, Shade(plaster, 0.89f));
            b.Box(chimney, baseY + h + 1.97f, z + 0.48f, 0.56f, 0.13f, 0.57f, 0xB37158);
            b.Box(chimney, baseY + h + 2.10f, z + 0.48f, 0.39f, 0.082f, 0.38f, 0x634545);

            for (int i = 0; i < 10 && baseY > 0; i++)
            {
                float y = baseY + 0.41f + i * 0.34f;
                float edge = (i % 3 == 0 ? -1 : 1) * w * 0.5f;
                float start = i % 3 == 0 ? x + edge + 0.02f : x + edge - 0.34f;
                b.Face(start, start + 0.30f, y, y + 0.072f, front - 0.0035f, Shade(plaster, i % 2 == 0 ? 0.91f : 1.06f));
            }
        }

        public void Emblem(Batch b, float x, float y, float z, float r, uint color, uint eyes)
        {
            int slices = 12;
            for (int i = 0; i < slices; i++)
            {
                float a = i * 2 * Mathf.PI / slices;
                float c = (i + 1) * 2 * Mathf.PI / slices;
                b.Tri(V(x, y, z), V(x + Mathf.Cos(c) * r, y + Mathf.Sin(c) * r * 0.73f, z), V(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r * 0.73f, z), color);
            }
            b.Tri(V(x - r * 0.9f, y + 0.16f * r, z), V(x - r * 0.78f, y + r, z), V(x - r * 0.23f, y + r * 0.46f, z), color);
            b.Tri(V(x + r * 0.24f, y + 0.44f * r, z), V(x + r * 0.84f, y + r, z), V(x + r * 0.91f, y + r * 0.16f, z), color);
            b.Face(x - r * 0.49f, x - r * 0.24f, y, y + r * 0.12f, z - 0.006f, eyes);
            b.Face(x + r * 0.24f, x + r * 0.49f, y, y + r * 0.12f, z - 0.006f, eyes);
            for (int i = -1; i <= 1; i += 2)
            {
                float sign = i * r;
                b.Rod(V(x + sign * 0.66f, y - r * 0.17f, z - 0.012f), V(x + sign * 1.22f, y - r * 0.07f, z - 0.012f), r * 0.043f, r * 0.024f, color, 4);
                b.Rod(V(x + sign * 0.64f, y - r * 0.27f, z - 0.012f), V(x + sign * 1.17f, y - r * 0.35f, z - 0.012f), r * 0.043f, r * 0.024f, color, 4);
            }
        }

        public void Banner(Batch b, float x, float top, float z, float w, float h, uint cloth)
        {
            b.Rod(V(x - w * 0.65f, top + 0.036f, z), V(x + w * 0.65f, top + 0.036f, z), 0.051f, 0.051f, Gold);
            b.Face(x - w / 2, x + w / 2, top - h * 0.79f, top, z, cloth);
            b.Tri(V(x - w / 2, top - h * 0.79f, z), V(x + w / 2, top - h * 0.79f, z), V(x, top - h, z - 0.036f), cloth);
            b.Face(x - w * 0.437f, x - w * 0.395f, top - h * 0.79f, top - 0.075f, z - 0.006f, Gold);
            b.Face(x + w * 0.395f, x + w * 0.437f, top - h * 0.79f, top - 0.075f, z - 0.006f, Gold);
            Emblem(b, x, top - h * 0.44f, z - 0.023f, w * 0.24f, Cream, cloth);
        }

        public void Pennants(Batch b, Vector3 left, Vector3 right, int count, float dip = .72f)
        {
            uint[] colors = { 0xB95857, 0xE5AF58, 0x4B8588, 0xD78569, 0xE9D19D, 0x66789C };
            Vector3 Point(float t) => Vector3.Lerp(left, right, t) - V(0, Mathf.Sin(Mathf.PI * t) * dip, 0);
            for (int i = 0; i < count; i++)
            {
                Vector3 a = Point((float)i / count);
                Vector3 c = Point((float)(i + 1) / count);
                b.Rod(a, c, 0.016f, 0.016f, 0x896457, 5);
                Vector3 l = Vector3.Lerp(a, c, 0.23f);
                Vector3 r = Vector3.Lerp(a, c, 0.82f);
                Vector3 tip = Vector3.Lerp(l, r, 0.44f) + V(0.035f, -0.43f, -0.07f);
                b.Tri(l, r, tip, colors[i % colors.Length]);
                b.Tri(l, tip, r, Shade(colors[i % colors.Length], 0.89f));
            }
        }

        public void Olive(Batch b, float x, float z, float y, float size)
        {
            uint wood = 0x8D6554;
            Vector3 rootPosition = V(x, y, z);
            Vector3 fork = rootPosition + V(0.08f, size * 0.75f, 0.025f);
            b.Rod(rootPosition, fork, size * 0.10f, size * 0.051f, wood);
            for (int i = 0; i < 7; i++)
            {
                float a = 2.39996f * i;
                float spread = size * (i < 4 ? 0.45f : 0.26f);
                Vector3 leaves = fork + V(Mathf.Cos(a) * spread, size * (0.28f + i * 0.11f), Mathf.Sin(a) * spread);
                b.Rod(fork, leaves, size * 0.046f, size * 0.022f, wood, 5);
                uint green = i % 2 == 0 ? 0x78935Fu : 0x557B65u;
                b.Crown(leaves.x, leaves.y, leaves.z, size * Roll(0.38f, 0.52f), size * 0.30f, size * 0.36f, green);
            }
        }

        public void Cypress(Batch b, float x, float y, float z, float h)
        {
            b.Rod(V(x, y, z), V(x, y + h * 0.36f, z), h * 0.035f, h * 0.027f, 0x7E6550);
            b.Crown(x, y + h * 0.44f, z, h * 0.16f, h * 0.40f, h * 0.14f, 0x4C7767);
            b.Crown(x + h * 0.03f, y + h * 0.66f, z - h * 0.02f, h * 0.126f, h * 0.34f, h * 0.10f, 0x6A8869);
        }

        public void Inscription(Batch b, string text, float x, float y, float z, float height, uint color)
        {
            for (int i = 0; i < text.Length; i++)
            {
                string[] strokes;
                switch (text[i])
                {
                    case 'A': strokes = new[] { "1017395760", "1454" }; break;
                    case 'C': strokes = new[] { "5949291812204051" }; break;
                    case 'E': strokes = new[] { "59191050", "1454" }; break;
                    case 'F': strokes = new[] { "101959", "1454" }; break;
                    case 'I': strokes = new[] { "1959", "3930", "1050" }; break;
                    case 'O': strokes = new[] { "204051584929181120" }; break;
                    case 'R': strokes = new[] { "1019495855441450" }; break;
                    case 'N': strokes = new[] { "10195059" }; break;
                    case 'P': strokes = new[] { "10194958554414" }; break;
                    case 'S': strokes = new[] { "59492918162444545351402011" }; break;
                    case 'T': strokes = new[] { "0969", "3930" }; break;
                    default: continue;
                }

                foreach (string stroke in strokes)
                {
                    for (int j = 0; j + 3 < stroke.Length; j += 2)
                    {
                        Vector3 Point(int at)
                        {
                            float px = (stroke[at] - '0') * height / 9;
                            float py = (stroke[at + 1] - '0') * height / 9;
                            return V(x + (i - text.Length * 0.5f) * height * 0.87f + px, y + py, z);
                        }
                        Vector3 a = Point(j), c = Point(j + 2);
                        if (a != c) b.Rod(a, c, height * 0.066f, height * 0.066f, color, 5);
                    }
                }
            }
        }

        public void FloorRing(Batch b, float radius, float width, float y, int count, uint light, uint dark)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2 * Mathf.PI / count;
                float c = (i + 1) * 2 * Mathf.PI / count;
                float r = radius - width;
                Vector3 outerA = V(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                Vector3 outerC = V(Mathf.Cos(c) * radius, y, Mathf.Sin(c) * radius);
                uint color = i % 2 == 0 ? light : dark;
                if (r == 0) b.Tri(V(0, y, 0), outerC, outerA, color);
                else b.Quad(V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), V(Mathf.Cos(c) * r, y, Mathf.Sin(c) * r), outerC, outerA, color);
            }
        }

        public void Arcade(Batch b, float x, float z, float w, float spring, float depth, uint color)
        {
            float radius = w * 0.5f;
            float surround = 0.31f;
            float span = w + surround * 2;
            const float pier = 0.47f;
            for (int j = -1; j <= 1; j += 2)
            {
                float px = x + j * (radius + pier * 0.5f);
                b.Box(px, 0, z, pier, spring, depth, color);
                b.Box(px, 0, z, pier + 0.13f, 0.24f, depth + 0.16f, Shade(color, 0.92f));
                b.Box(px, spring - 0.11f, z, pier + 0.11f, 0.14f, depth + 0.13f, Cream);
            }

            float front = z - depth / 2 - 0.025f;
            float back = z + depth / 2;
            Arch(b, x, 0.23f, front, radius, spring - 0.23f, surround, color);

            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 12, c = (i + 1) * Mathf.PI / 12;
                Vector3 Point(float angle, float r, float side) => V(x + Mathf.Cos(angle) * r, spring + Mathf.Sin(angle) * r, side);
                b.Quad(Point(a, radius, front), Point(a, radius, back), Point(c, radius, back), Point(c, radius, front), Shade(color, 0.77f));
                Vector3 right = Point(a, radius + surround, front);
                Vector3 left = Point(c, radius + surround, front);
                float cap = spring + radius + 0.317f;
                b.Quad(left, V(left.x, cap, front), V(right.x, cap, front), right, Shade(color, 0.94f));
                Vector3 thickness = V(0, 0, back - front);
                b.Quad(right + thickness, V(right.x, cap, back), V(left.x, cap, back), left + thickness, Shade(color, 0.94f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float px = x + side * (radius + surround * .5f);
                b.Box(px, spring - .025f, z, surround, radius + .33f, depth - .04f, Shade(color, .88f));
            }
            b.Box(x, spring + radius + 0.28f, z, span + 0.25f, 0.165f, depth + 0.16f, Cream);
            b.Box(x, spring + radius + 0.445f, z, span + 0.22f, 0.16f, depth + 0.07f, Tile);
        }

        public void Compass(Batch b, bool training)
        {
            uint blue = training ? 0x718778u : 0x31707Au;
            uint red = training ? 0xBA8B6Fu : 0xB85C47u;
            uint sand = training ? 0xD9AD87u : 0xE7BB90u;
            const float rim = Duel.ArenaRadius;
            FloorRing(b, 4.39f, 4.39f, .003f, 96, sand, Shade(sand, 1.012f));
            FloorRing(b, 4.39f, .055f, .006f, 96, red, red);
            FloorRing(b, 4.335f, 4.335f - rim - .09f, .006f, 96, Cream, Shade(Cream, .93f));
            FloorRing(b, rim + .09f, .18f, .006f, 96, blue, Shade(blue, 1.08f));
            FloorRing(b, rim - .09f, .073f, .006f, 96, Cream, Cream);
            FloorRing(b, rim - .163f, .033f, .006f, 96, red, red);
            FloorRing(b, .86f, .05f, .007f, 48, Shade(sand, .87f), Shade(sand, .87f));
            FloorRing(b, .81f, .81f, .007f, 48, Shade(sand, .93f), Shade(sand, .93f));
            FloorRing(b, .736f, .036f, .01f, 48, Shade(sand, 1.1f), Shade(sand, 1.1f));

            Vector3 Polar(float a, float r, float y) => V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI / 24;
                uint tile = i % 6 == 0 ? Cream : Shade(Cream, .84f);
                b.Quad(Polar(a, rim - .066f, .01f), Polar(a + .035f, rim, .01f), Polar(a, rim + .066f, .01f), Polar(a - .035f, rim, .01f), tile);
                if (i % 6 != 0) continue;
                float reach = i % 12 == 0 ? 3.36f : 2.24f;
                Vector3 basePoint = Polar(a, .91f, .011f);
                Vector3 top = Polar(a, reach, .011f);
                b.Tri(basePoint, Polar(a + .162f, 1.135f, .011f), top, Shade(sand, .94f));
                b.Tri(basePoint, top, Polar(a - .162f, 1.135f, .011f), Shade(sand, 1.06f));
            }
            void Pad(float x, float z, float rx, float rz)
            {
                Vector3 center = V(x, .013f, z);
                Vector3 P(int j) => center + V(rx * Mathf.Cos(j * Mathf.PI / 6), 0, rz * Mathf.Sin(j * Mathf.PI / 6));
                for (int j = 0; j < 12; j++) b.Tri(center, P(j + 1), P(j), Shade(sand, .82f));
            }
            Pad(0, -.17f, .34f, .224f);
            for (int i = -1; i <= 1; i += 2)
            {
                Pad(i * .142f, .309f, .103f, .139f);
                Pad(i * .39f, .139f, .091f, .122f);
            }
        }

        public void Barrel(Batch b, float x, float y, float z, float s)
        {
            Vector3 P(float h) => V(x, y + h * s, z);
            b.Rod(P(.02f), P(.396f), .305f * s, .38f * s, 0x9C573A, 12);
            b.Rod(P(.396f), P(.777f), .38f * s, .305f * s, 0xBB7346, 12);
            b.Rod(P(.752f), P(.827f), .333f * s, .327f * s, Indigo, 12);
            b.Rod(P(.827f), P(.836f), .282f * s, .28f * s, 0xC58554, 12);
            b.Rod(P(0), P(.068f), .33f * s, .332f * s, Indigo, 12);
            b.Rod(P(.326f), P(.389f), .381f * s, .396f * s, 0x54414A, 12);
            b.Rod(P(.568f), P(.627f), .368f * s, .361f * s, 0x54414A, 12);

        }

        public void Tower(Batch b, float x, float z, float y, float w, float h, uint plaster, uint cloth)
        {
            float front = z - w * 0.5f;
            b.Box(x, y, z, w, h, w, plaster);
            b.Box(x, y + h - 2.92f, z, w + 0.27f, 0.17f, w + 0.26f, Cream);
            b.Box(x, y + h - 0.40f, z, w + 0.36f, 0.13f, w + 0.30f, Cream);
            for (int i = -1; i <= 1; i += 2)
            {
                float mullion = x + i * w * 0.23f;
                Arch(b, mullion, y + h - 2.61f, front - 0.039f, w * 0.144f, 1.14f, 0.109f, Cream, Indigo);
                b.Box(mullion, y + h - 2.67f, front - 0.10f, w * 0.38f, 0.10f, 0.195f, Cream);
                b.Rod(V(mullion, y + h - 2.04f, front - 0.055f), V(mullion, y + h - 1.47f, front - 0.055f), w * 0.096f, w * 0.048f, 0xAB8A56, 9);
            }
            Banner(b, x, y + h - 3.02f, front - 0.22f, w * 0.41f, 2.38f, cloth);
            Roof(b, x, y + h, z, w, w, w * 0.55f, Shade(Tile, 0.94f));
            b.Rod(V(x, y + h + w * 0.40f, z), V(x, y + h + w * 0.55f + 1.12f, z), 0.057f, 0.037f, 0x755E55);
            b.Crown(x, y + h + w * 0.55f + 1.14f, z, 0.108f, 0.112f, 0.109f, Gold);
            float flag = y + h + w * 0.55f + 0.93f;
            b.Tri(V(x, flag - 0.55f, z), V(x, flag, z), V(x + 1.31f, flag - 0.26f, z - 0.03f), cloth);
            b.Tri(V(x, flag - 0.55f, z), V(x + 1.31f, flag - 0.26f, z - 0.03f), V(x, flag, z), cloth);
        }
    }
}
