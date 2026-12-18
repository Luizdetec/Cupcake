using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mare
{
    public sealed class PortTown
    {
        const float Sea = -0.72f;
        const uint Cream = 0xFFDEA6;
        const uint Limestone = 0xE8B789;
        const uint Mortar = 0xB98770;
        const uint Indigo = 0x29334D;
        const uint Teal = 0x427F7C;
        const uint Gold = 0xF1BD64;
        const uint Tile = 0xC66C51;

        readonly System.Random random = new System.Random(91);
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

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Child(Transform parent, string name, Vector3 position)
        {
            Transform result = new GameObject(name).transform;
            result.SetParent(parent, false);
            result.localPosition = position;
            return result;
        }

        float Roll(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        static uint Shade(uint color, float scale)
        {
            uint r = (uint)Mathf.Clamp(Mathf.RoundToInt((color >> 16) * scale), 0, 255);
            uint g = (uint)Mathf.Clamp(Mathf.RoundToInt(((color >> 8) & 255) * scale), 0, 255);
            uint b = (uint)Mathf.Clamp(Mathf.RoundToInt((color & 255) * scale), 0, 255);
            return (r << 16) | (g << 8) | b;
        }

        internal sealed class Batch
        {
            readonly List<Vector3> positions = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> indices = new List<int>();

            void Vertex(Vector3 position, Vector3 normal, uint rgb)
            {
                positions.Add(position);
                normals.Add(normal);
                colors.Add(new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, uint rgb)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int i = positions.Count;
                Vertex(a, n, rgb);
                Vertex(b, n, rgb);
                Vertex(c, n, rgb);
                indices.Add(i);
                indices.Add(i + 1);
                indices.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, uint rgb)
            {
                Quad(a, b, c, d, rgb, rgb, rgb, rgb);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, uint ca, uint cb, uint cc, uint cd)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int i = positions.Count;
                Vertex(a, n, ca);
                Vertex(b, n, cb);
                Vertex(c, n, cc);
                Vertex(d, n, cd);
                indices.Add(i);
                indices.Add(i + 1);
                indices.Add(i + 2);
                indices.Add(i);
                indices.Add(i + 2);
                indices.Add(i + 3);
            }

            public void Floor(float x0, float x1, float z0, float z1, float y, uint rgb)
            {
                Quad(V(x0, y, z0), V(x0, y, z1), V(x1, y, z1), V(x1, y, z0), rgb);
            }

            public void Face(float x0, float x1, float y0, float y1, float z, uint rgb)
            {
                Quad(V(x0, y0, z), V(x0, y1, z), V(x1, y1, z), V(x1, y0, z), rgb);
            }

            public void Box(float x, float y, float z, float w, float h, float d, uint rgb)
            {
                float x0 = x - w / 2, x1 = x + w / 2;
                float z0 = z - d / 2, z1 = z + d / 2;
                float top = y + h;
                Floor(x0, x1, z0, z1, top, Shade(rgb, 1.04f));
                Face(x0, x1, y, top, z0, rgb);
                Quad(V(x1, y, z0), V(x1, top, z0), V(x1, top, z1), V(x1, y, z1), Shade(rgb, 0.91f));
                Quad(V(x1, y, z1), V(x1, top, z1), V(x0, top, z1), V(x0, y, z1), Shade(rgb, 0.9f));
                Quad(V(x0, y, z1), V(x0, top, z1), V(x0, top, z0), V(x0, y, z0), Shade(rgb, 0.95f));
                Quad(V(x0, y, z1), V(x0, y, z0), V(x1, y, z0), V(x1, y, z1), Shade(rgb, 0.77f));
            }

            public void Rod(Vector3 from, Vector3 to, float bottom, float top, uint rgb, int sides = 8)
            {
                Vector3 axis = (to - from).normalized;
                Vector3 tangent = Vector3.Cross(Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up, axis).normalized;
                Vector3 bitangent = Vector3.Cross(axis, tangent);
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    float b = (i + 1) * Mathf.PI * 2 / sides;
                    Vector3 u = tangent * Mathf.Cos(a) + bitangent * Mathf.Sin(a);
                    Vector3 v = tangent * Mathf.Cos(b) + bitangent * Mathf.Sin(b);
                    Vector3 lowA = from + u * bottom;
                    Vector3 lowB = from + v * bottom;
                    Vector3 highA = to + u * top;
                    Vector3 highB = to + v * top;
                    if (top == 0) Tri(lowA, lowB, to, rgb);
                    else Quad(lowA, lowB, highB, highA, rgb);
                    if (top > 0f) Tri(to, highA, highB, rgb);
                    Tri(from, lowB, lowA, Shade(rgb, 0.87f));
                }
            }

            public void Crown(float x, float y, float z, float rx, float ry, float rz, uint rgb, int sides = 8)
            {
                var center = V(x, y, z);
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    float b = (i + 1) * Mathf.PI * 2 / sides;
                    Vector3 u = V(Mathf.Cos(a) * rx, 0, Mathf.Sin(a) * rz);
                    Vector3 v = V(Mathf.Cos(b) * rx, 0, Mathf.Sin(b) * rz);
                    Vector3 shift = V(0, ry * 0.53f, 0);
                    Quad(center + u, center + u * 0.73f + shift, center + v * 0.73f + shift, center + v, rgb);
                    Tri(center + u * 0.73f + shift, center + V(0, ry, 0), center + v * 0.73f + shift, Shade(rgb, 1.09f));
                    Tri(center + u, center + v, center - V(0, ry * 0.65f, 0), Shade(rgb, 0.79f));
                }
            }

            public Transform Make(Transform parent, Material material, string name, bool castShadows = true)
            {
                Transform obj = Child(parent, name, Vector3.zero);
                var mesh = new Mesh { name = name };
                if (positions.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(positions);
                mesh.SetColors(colors);
                mesh.SetNormals(normals);
                mesh.SetTriangles(indices, 0);
                obj.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = obj.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                return obj;
            }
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
                    float end = x + Roll(.74f, 1.51f);
                    if (end > 26.26f) end = 26.64f;
                    float d = Roll(.58f, .599f);
                    float cut = Mathf.Min(Roll(.045f, .12f), (end - x) * .17f);
                    float r = cut * Roll(.58f, 1.28f);
                    float edge = Mathf.Clamp01((Mathf.Abs(z) - 2.6f) * .36f);
                    uint color = Shade(row % 5 == 0 ? 0xEAC298u : 0xE9C59Fu, Roll(.955f, 1.05f) - edge * .086f);
                    const float top = -.002f;
                    shore.Floor(x + cut, end - r, z, z + d, top, color);
                    shore.Quad(V(x + cut, top, z), V(x, top, z + cut), V(x, top, z + d - r), V(x + cut, top, z + d), color);
                    shore.Quad(V(end - r, top, z), V(end - r, top, z + d), V(end, top, z + d - cut), V(end, top, z + r), color);
                    shore.Quad(V(x + cut, -.006f, z - .017f), V(x + cut, top, z), V(end - r, top, z), V(end - r, -.006f, z - .017f), Shade(color, .85f));
                    if (Roll(0, 1) > .36f)
                        shore.Tri(V(x + cut, 0, z + d - .05f), V(x + cut * .68f, 0, z + d - r * .43f), V(end - 1.35f * r, 0, z + d - .013f), Shade(color, 1.055f));
                    if (Roll(0, 1) > .58f)
                    {
                        float px = Roll(x + cut, end - r - .15f);
                        float pz = Roll(z + .07f, z + .35f);
                        shore.Tri(V(px, 0, pz), V(px + .06f, 0, pz + .047f), V(px + .14f, 0, pz + .018f), Shade(color, .88f));
                        shore.Tri(V(px + .09f, 0, pz + .067f), V(px + .1f, 0, pz + .098f), V(px + .16f, 0, pz + .07f), Shade(color, .94f));
                    }
                    x = end + .021f;
                }
            }

            for (int k = 0; k < 75; k++)
            {
                float x = k - 47.5f;
                uint cap = Shade(Cream, Roll(.86f, 1.02f));
                shore.Box(x, -.235f, -4.495f, .98f, .235f, .49f, cap);
                shore.Face(x - .43f, x + .43f, -.062f, -.037f, -4.743f, Shade(cap, 1.09f));
                float offset = k < 74 ? .35f : .16f;
                shore.Box(x + offset, -.527f, -4.584f, k < 74 ? .979f : .66f, .269f, .218f, Shade(Limestone, Roll(.84f, 1.01f)));
                shore.Box(x, -.86f, -4.579f, .97f, .309f, .228f, Shade(0xAF8873, Roll(.87f, 1.04f)));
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
                shore.Box(26.836f, -.24f, z, .328f, .24f, .98f, Shade(Limestone, Roll(.94f, 1.12f)));
            }
            foreach (float x in new[] { -34.6f, -27.4f, -23.8f, -14.5f, -8.2f, -5.9f, -2.6f, 2.5f, 5.9f, 8.7f, 11.1f, 16.97f, 20.4f, 24.4f })
            {
                for (int i = 0; i < 9; i++)
                {
                    float px = x + Roll(-.74f, .74f);
                    float pz = Roll(3.351f, 4.746f);
                    if (px * px + pz * pz < 20 || (px + 19) * (px + 19) + pz * pz < 20) continue;
                    Vector3 p = V(px, .002f, pz);
                    float a = Roll(-Mathf.PI, Mathf.PI);
                    Vector3 u = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * Roll(.043f, .075f);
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
                float right = Roll(31.983f, 32.038f);
                uint oak = Shade(j % 5 == 0 ? 0xB87D5Eu : 0xCB9367u, Roll(.91f, 1.08f));
                b.Box((right + 27.004f) / 2, -.165f, z, right - 27.004f, .165f, .334f, oak);
                b.Floor(27.024f, right - .047f, z - .166f, z - .145f, .001f, Shade(oak, 1.17f));
                for (int k = 0; k < 4; k++)
                {
                    float bolt = 27.2f + k * 1.52f;
                    b.Floor(bolt, bolt + .033f, z - .041f, z - .003f, .003f, 0x704942);
                    float x = bolt + Roll(-.115f, k == 3 ? -.063f : .26f);
                    float grain = z + Roll(.024f, .109f);
                    b.Tri(V(x, .002f, grain), V(x + (k == 3 ? .094f : .23f), .002f, grain + .017f), V(Mathf.Min(x + Roll(.37f, 1.2f), right - .02f), .002f, grain - .008f), Shade(oak, k % 2 == 0 ? 1.15f : .89f));
                }
                if (j % 3 == 0)
                {
                    float x = Roll(27.5f, 31.4f);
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
                Mooring(b, x, 4.65f, .95f);
                Mooring(b, x, -4.64f, .33f);
                if (i < 2) Rope(b, V(x, .81f, 4.65f), V(x + 2.13f, .81f, 4.65f), .30f, .026f);
            }
            LifeRing(b, 28.32f, -.31f, -4.56f, .29f);
            LifeRing(b, 30.85f, .246f, 4.61f, .25f);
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
            Inscription(b, "CAIS", signX, 2.58f, pierZ - .181f, .35f, Cream);
            Lantern(b, 27.46f, 1.96f, pierZ - .235f, .89f);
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

        static void Rope(Batch b, Vector3 a, Vector3 c, float slack, float radius)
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

        static void Mooring(Batch b, float x, float z, float h)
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

        static void LifeRing(Batch b, float x, float y, float z, float r)
        {
            Vector3 Point(float angle) => V(x + r * Mathf.Cos(angle), y + r * Mathf.Sin(angle), z);
            for (int i = 0; i < 24; i++)
                b.Rod(Point(i * Mathf.PI / 12), Point((i + 1) * Mathf.PI / 12), .205f * r, .205f * r, i % 6 < 3 ? 0xE75D47u : 0xFFEABE, 6);
        }


        static void Arch(Batch b, float x, float baseY, float z, float radius, float spring, float trim, uint stone, uint fill = 0)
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

        static void Shutter(Batch b, float x, float y, float f, float w, float h, uint trim, bool flower)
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

        static void Door(Batch b, float x, float y, float z, float w, float h, uint color)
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

        static void Lantern(Batch b, float x, float y, float z, float size, bool pole = false, float baseY = 0)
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

        static void Blossom(Batch b, Vector3 p, float r, uint color)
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

        void Foliage(Batch b, Vector3 p, float r, uint flowers)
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

        void Vine(Batch b, float x, float y, float z, float span, float drop)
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

        void Pot(Batch b, float x, float y, float z, float s, uint flowers)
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

        void Garland(Batch b, Vector3 start, float width, int count, uint flowers)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = start + V(width * (i + .5f) / count, Roll(-.041f, .065f), Roll(-.04f, .058f));
                Foliage(b, p, width / count * Roll(.64f, .86f), i % 3 == 0 ? 0xFFA13Eu : flowers);
            }
        }


        void Roof(Batch b, float x, float y, float z, float w, float d, float height, uint color, float shift = 0)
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

        void House(Batch b, float x, float z, float w, float d, float h, uint plaster, uint trim, int bays, bool shop, float baseY = 0)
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

        static void Cat(Batch b, float x, float y, float z, float r, uint color, uint eyes)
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

        static void Banner(Batch b, float x, float top, float z, float w, float h, uint cloth)
        {
            b.Rod(V(x - w * 0.65f, top + 0.036f, z), V(x + w * 0.65f, top + 0.036f, z), 0.051f, 0.051f, Gold);
            b.Face(x - w / 2, x + w / 2, top - h * 0.79f, top, z, cloth);
            b.Tri(V(x - w / 2, top - h * 0.79f, z), V(x + w / 2, top - h * 0.79f, z), V(x, top - h, z - 0.036f), cloth);
            b.Face(x - w * 0.437f, x - w * 0.395f, top - h * 0.79f, top - 0.075f, z - 0.006f, Gold);
            b.Face(x + w * 0.395f, x + w * 0.437f, top - h * 0.79f, top - 0.075f, z - 0.006f, Gold);
            Cat(b, x, top - h * 0.44f, z - 0.023f, w * 0.24f, Cream, cloth);
        }

        static void Pennants(Batch b, Vector3 left, Vector3 right, int count, float dip = .72f)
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

        void Olive(Batch b, float x, float z, float y, float size)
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

        static void Cypress(Batch b, float x, float y, float z, float h)
        {
            b.Rod(V(x, y, z), V(x, y + h * 0.36f, z), h * 0.035f, h * 0.027f, 0x7E6550);
            b.Crown(x, y + h * 0.44f, z, h * 0.16f, h * 0.40f, h * 0.14f, 0x4C7767);
            b.Crown(x + h * 0.03f, y + h * 0.66f, z - h * 0.02f, h * 0.126f, h * 0.34f, h * 0.10f, 0x6A8869);
        }

        static void Inscription(Batch b, string text, float x, float y, float z, float height, uint color)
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

        void BuildWest()
        {
            var b = new Batch();
            House(b, -40.42f, 9.12f, 5.64f, 5.4f, 5.55f, 0xE8BA9C, 0x658282, 2, false);
            Olive(b, -36.15f, 7.92f, 0, 1.61f);
            House(b, -31.25f, 8.08f, 7.2f, 5.08f, 5.92f, 0xF2C38D, 0x558578, 3, true);
            const float f = 5.54f;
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
            Inscription(b, "FORNO", -32.28f, 3.276f, f - 0.252f, 0.292f, 0xFFDA9B);

            for (int i = 0; i < 17; i++)
            {
                float x = -34.45f + i * 0.255f;
                uint rgb = i % 2 == 0 ? 0xB95E57u : 0xFAE3AFu;
                b.Quad(V(x, 2.74f, 4.40f), V(x, 3.09f, f - 0.06f), V(x + 0.255f, 3.09f, f - 0.06f), V(x + 0.255f, 2.74f, 4.40f), rgb);
                b.Face(x, x + 0.255f, 2.61f, 2.75f, 4.40f, rgb);
                b.Tri(V(x, 2.61f, 4.40f), V(x + 0.255f, 2.61f, 4.40f), V(x + 0.1275f, 2.545f, 4.40f), rgb);
            }
            b.Box(-32.27f, 0, 5.31f, 4.17f, 0.097f, 0.53f, 0xE2B28E);

            House(b, -25.7f, 9.7f, 2.65f, 4.55f, 4.62f, 0xCF9076, 0x567F88, 1, false);
            House(b, -11.2f, 9.05f, 4.65f, 5.35f, 7.0f, 0xF4CC9B, 0x577C81, 2, false);
            for (int j = 0; j < 3; j++)
            {
                float x = -23.15f + j * 3.86f;
                b.Box(x, 0, 10.05f, 3.8f, 2.35f, 0.60f, 0xC99876);
                b.Box(x, 2.35f, 10.05f, 3.86f, 0.12f, 0.81f, Cream);
                b.Box(x, 2.47f, 10.05f, 3.86f, 0.14f, 0.71f, 0xBE7655);
                Arch(b, x, 0.32f, 9.724f, 1.13f, 0.49f, 0.18f, 0xE7B88D, 0x9E7A67);
                b.Box(x, 0.20f, 9.66f, 2.85f, 0.15f, 0.55f, 0xDEAC83);
            }
            b.Box(-18.7f, 0, 7.07f, 3.18f, 0.31f, 0.69f, 0xD4A580);
            b.Box(-18.7f, 0.28f, 7.07f, 3.32f, 0.12f, 0.79f, Cream);
            Olive(b, -22.8f, 7.2f, 0, 1.42f);
            Olive(b, -14.25f, 9.35f, 0, 1.8f);
            Pennants(b, V(-27.55f, 5.55f, 5.65f), V(-12.07f, 6.03f, 6.26f), 18);
            Lantern(b, -28.27f, 1.93f, f - .33f, .86f);
            Lantern(b, -34.57f, 1.91f, f - .33f, .82f);
            Pot(b, -30.35f, 0, 5.02f, .97f, 0xE35F60);
            Pot(b, -28.25f, 0, 5.02f, 1.29f, 0xF5994A);
            Vine(b, -34.65f, 3.29f, f - .316f, 1.37f, 1.05f);
            Vine(b, -28.97f, 3.3f, f - .297f, 1.34f, .85f);
            Lantern(b, -25.01f, 1.89f, 7.08f, .78f);
            Vine(b, -26.84f, 2.44f, 7.25f, 1.36f, .86f);
            Vine(b, -13.43f, 2.59f, 6.21f, 1.42f, .83f);
            Pot(b, -9.61f, 0, 5.76f, 1.12f, 0xF56269);
            Lantern(b, -10.21f, 1.92f, 6.05f, .83f);

            Pot(b, -23.44f, 0, 5.62f, 1.35f, 0xE94361);
            Pot(b, -22.51f, 0, 5.204f, .91f, 0xF89845);
            Pot(b, -14.71f, 0, 5.44f, 1.18f, 0xDF4561);
            Pot(b, -15.519f, 0, 5.189f, .78f, 0xFF904A);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -19 + side * 2.8f;
                b.Rod(V(x, 0, 6.049f), V(x, 3.37f, 6.049f), .11f, .079f, 0x965748);
                b.Rod(V(x, 2.91f, 6.049f), V(x - side * .46f, 3.21f, 6.049f), .056f, .056f, 0x965748, 6);
                b.Crown(x, 3.38f, 6.049f, .101f, .153f, .101f, Gold);
                Banner(b, x, 2.52f, 5.97f, .761f, 1.47f, Teal);
                b.Box(x, 0, 5.87f, 1.24f, .46f, .63f, 0xAF5440);
                b.Box(x, .429f, 5.87f, 1.30f, .082f, .693f, Limestone);
                Garland(b, V(x - .615f, .569f, 5.73f), 1.23f, 4, 0xE4516C);
                Lantern(b, x + side * .857f, 1.54f, 5.92f, .91f, true);
            }
            b.Box(-19, 3.18f, 6.049f, 5.8f, .205f, .235f, 0x965748);
            for (int side = -1; side <= 1; side += 2)
                b.Box(-19 + side, 2.72f, 5.97f, .052f, .54f, .11f, Gold);
            b.Box(-19, 2.18f, 5.91f, 2.86f, .614f, .187f, 0xAF7653);
            b.Box(-19, 2.236f, 5.818f, 2.71f, .497f, .068f, 0x3D6967);
            Inscription(b, "TREINO", -19, 2.315f, 5.772f, .331f, Cream);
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
            Garland(b, V(-20.29f, .48f, 7.29f), 3.18f, 8, 0xED8258);
            for (int i = 0; i < 3; i++)
            {
                float x = -19.55f + i * .84f;
                b.Rod(V(x, .399f, 6.915f), V(x, 1.42f, 6.915f), .056f, .051f, 0x9B6046);
                for (int n = 0; n < 4; n++)
                    b.Rod(V(x, 1.37f, 6.81f - n * .04f), V(x, 1.37f, 6.774f - n * .04f), .362f - .083f * n, .362f - .083f * n, n % 2 == 0 ? 0xFADEAFu : 0xBC4C42u, 14);
                b.Rod(V(x, 1.37f, 6.79f), V(x, 1.37f, 6.952f), .046f, .051f, 0x613D37);
            }
            b.Make(root, paint, "Padaria e pátio de treino");

        }

        static void FloorRing(Batch b, float radius, float width, float y, int count, uint light, uint dark)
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

        static void Arcade(Batch b, float x, float z, float w, float spring, float depth, uint color)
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

        static void Compass(Batch b, bool training)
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

        void BuildArena()
        {
            var practice = new Batch();
            Compass(practice, true);
            practice.Make(root, paint, "Pátio de treino", false).localPosition = V(-19, 0, 0);
            var mosaic = new Batch();
            Compass(mosaic, false);
            mosaic.Make(root, paint, "Rosa dos ventos", false);

            var b = new Batch();
            Arcade(b, 0, 8.78f, 3.02f, 2.32f, .74f, 0xDFAE86);
            const uint tournament = 0x9E4350;
            b.Box(0, 2.03f, 8.31f, 3.82f, .558f, .246f, 0xC08C68);
            b.Box(0, 2.089f, 8.194f, 3.68f, .439f, .095f, tournament);
            Inscription(b, "TORNEIO", 0, 2.153f, 8.126f, .31f, Cream);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 1.44f * side;
                Banner(b, x, 3.89f, 8.169f, .65f, 1.29f, tournament);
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
            Cat(b, 0, 1.19f, 9.527f, .363f, Cream, 0xA5524B);

            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * 4.2f;
                uint cloth = i > 0 ? 0xBC4E49u : 0x237979u;
                Arcade(b, x, 8.78f, 2.44f, 1.57f, .74f, 0xDFAE86);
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
                    Lantern(b, px, 1.51f, 5.658f, .93f, true, .715f);
                    Pot(b, px, 0, 4.988f, .97f, edge == i ? 0xE65579u : 0xF9684Du);
                    Garland(b, V(px - .56f, .401f, 5.228f), 1.12f, 4, 0xE54F69);
                    Foliage(b, V(px - i * .39f, .14f, 4.93f), .282f, 0xFF9A5E);
                }
                b.Box(1.39f * i, 0, 6.342f, .71f, .439f, 2.45f, 0xC47759);
                b.Box(1.39f * i, .439f, 6.339f, .791f, .074f, 2.54f, Cream);
                Garland(b, V(1.39f * i - .451f, .581f, 5.29f), .902f, 3, 0xE03761);
                for (int n = 0; n < 5; n++)
                    Foliage(b, V(1.37f * i, .631f + .061f * n, 5.62f + .445f * n), .442f, n % 2 == 0 ? 0xDC4273u : 0xFF9662u);
                Olive(b, i * 7.47f, 7.4f, 0, 1.64f);
                Pot(b, i * 6.89f, 0, 5.37f, 1.57f, 0xEA4967);

                float pole = i * 6.76f;
                b.Rod(V(pole, 0, 5.84f), V(pole, 4.35f, 5.84f), .087f, .055f, 0x85524B);
                b.Crown(pole, 4.37f, 5.84f, .113f, .141f, .112f, Gold);
                Banner(b, pole, 4.23f, 5.75f, .72f, 1.61f, cloth);
                Pennants(b, V(pole, 3.31f, 5.84f), V(i * 1.82f, 3.1f, 8.37f), 10);
                Vine(b, x - 1.22f, 3.51f, 8.265f, 2.44f, .85f);
            }
            Pennants(b, V(-1.78f, 2.95f, 8.297f), V(1.78f, 2.95f, 8.297f), 8);
            b.Make(root, paint, "Tribunas do Torneio das Nove Vidas");
        }


        void BuildEast()
        {
            var b = new Batch();
            House(b, 10.98f, 8.87f, 4.75f, 4.9f, 6.4f, 0xE5B47D, 0x5C858C, 2, false);
            House(b, 15.8f, 10.04f, 4.61f, 5.9f, 7.55f, 0xDC9A82, 0x547B77, 2, false);
            House(b, 20.2f, 8.53f, 3.6f, 4.05f, 4.62f, 0xEAC097, 0x566E8B, 1, false);
            House(b, 24.02f, 8.04f, 4.73f, 4.61f, 5.38f, 0xEACB9D, 0x467771, 2, true);
            float f = 5.735f;
            Shutter(b, 22.95f, 0.76f, f, 1.21f, 1.43f, 0x4B7D79, true);
            b.Box(24.02f, 2.46f, f - 0.13f, 3.20f, 0.62f, 0.22f, 0x446E73);
            b.Box(24.02f, 2.42f, f - 0.16f, 3.32f, 0.05f, 0.24f, Gold);
            Inscription(b, "PORTO", 24.02f, 2.58f, f - 0.25f, 0.344f, Cream);
            Banner(b, 25.67f, 4.66f, f - 0.24f, 0.57f, 1.17f, 0xB46158);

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
            Vine(b, 8.79f, 2.78f, 6.18f, 1.33f, 1.23f);
            Vine(b, 11.88f, 3.03f, 6.211f, 1.44f, 1.26f);
            Lantern(b, 11.94f, 1.84f, 6.079f, .78f);
            Pot(b, 8.987f, 0, 5.72f, 1.22f, 0xF67D59);
            Pot(b, 9.71f, 0, 5.63f, .83f, 0xDC4464);
            Vine(b, 13.68f, 2.64f, 6.90f, 1.57f, .89f);
            Lantern(b, 16.82f, 1.89f, 6.75f, .85f);
            Pot(b, 17.53f, 0, 6.57f, 1.09f, 0xE54C63);
            Vine(b, 17.18f, 3.05f, 6.935f, .902f, 1.08f);
            Pot(b, 18.787f, 0, 5.93f, 1.22f, 0xFFB04C);
            Vine(b, 18.59f, 2.468f, 6.34f, 1.37f, 1.08f);
            Pot(b, 21.139f, 0, 5.87f, 1.064f, 0xD24768);
            Lantern(b, 21.142f, 1.82f, 6.166f, .812f);
            Vine(b, 21.694f, 2.85f, f - .22f, .738f, .92f);
            Vine(b, 25.85f, 3.07f, f - .174f, .596f, 1.05f);
            Lantern(b, 24.203f, 1.911f, f - .348f, .842f);
            Pot(b, 24.205f, 0, 5.129f, .892f, 0xF14F63);
            Pot(b, 22.047f, 0, 5.04f, 1.029f, 0xE54364);
            Barrel(b, 26.279f, 0, 5.29f, .994f);
            Barrel(b, 26.713f, 0, 6.04f, .721f);
            LifeRing(b, 26.18f, 1.578f, 5.661f, .302f);
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = 24.02f + side * 1.254f;
                b.Quad(V(sx - .112f, 2.756f, f - .258f), V(sx, 2.877f, f - .258f), V(sx + .112f, 2.756f, f - .258f), V(sx, 2.637f, f - .258f), Gold);
            }
            b.Make(root, paint, "Mercado e Capitania do Porto");
        }

        static void Barrel(Batch b, float x, float y, float z, float s)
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
                float z = Roll(31.2f, 35.5f);
                float y = Roll(0.5f, 2.6f);
                ridge.Crown(x, y, z, Roll(5.0f, 9.7f), Roll(4.1f, 7.1f), Roll(5.5f, 7.8f), Shade(0x819776, Roll(0.87f, 1.17f)), 9);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = 39f + i * 11.6f;
                float z = Roll(47f, 59f);
                ridge.Crown(x, Sea - 0.07f, z, Roll(7f, 14f), Roll(1.8f, 4.1f), Roll(5.5f, 9f), Shade(0x79A4A0, Roll(0.85f, 1.10f)), 7);
            }
            ridge.Make(root, paint, "Terraced ridge and outer islands");

            var city = new Batch();
            uint[] houses = { 0xEECAA1, 0xDAA58C, 0xE4BA92, 0xDEB38B, 0xCCA48B };
            uint[] shutters = { 0x53706C, 0x617887, 0x99645D };
            for (int i = 0; i < 15; i++)
            {
                float x = -38f + i * 3.86f;
                float z = Roll(24.1f, 29.7f);
                float h = Roll(4.2f, 7.6f);
                House(city, x, z, Roll(2.85f, 3.78f), Roll(3.1f, 5f), h, houses[i % houses.Length], shutters[i % shutters.Length], 1, false, 3.83f);
            }

            for (int i = 0; i < 14; i++)
            {
                float x = -37.04f + i * 4.24f;
                float z = Roll(16f, 20.6f);
                float h = Roll(4.12f, 8.05f);
                House(city, x, z, Roll(3.11f, 4.35f), Roll(3.42f, 5.76f), h, houses[(i + 3) % houses.Length], shutters[(i + 1) % shutters.Length], 2, false, 1.88f);
                if (i % 3 == 0) Cypress(city, x + 2.04f, 1.89f, z - 1.82f, Roll(4.8f, 6f));
            }
            city.Make(root, paint, "Hill houses and cypresses");

            var keep = new Batch();
            Tower(keep, -17.2f, 17.4f, 1.88f, 3.40f, 10.10f, 0xE9BC8E, 0x507D81);
            Tower(keep, 3.55f, 23.25f, 3.82f, 3.95f, 10.28f, 0xE3C5A1, 0x9D675C);
            Tower(keep, -32.9f, 26.85f, 3.82f, 2.97f, 8.2f, 0xDFB89B, 0x5D7881);
            keep.Make(root, paint, "Three tiled bell towers");
        }

        void Tower(Batch b, float x, float z, float y, float w, float h, uint plaster, uint cloth)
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
                LifeRing(b, px, .241f, pz, .277f);
            }
            b.Rod(V(-2.307f, .723f, .59f), V(-2.307f, 1.395f, .59f), .035f, .041f, Indigo);
            Lantern(b, -2.307f, 1.204f, .335f, .570f);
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
