using System;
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
        readonly Transform[] glints = new Transform[4];
        readonly Transform boatFlag;

        public Transform Boat { get; }

        public PortTown(Transform parent)
        {
            root = Child(parent, "Port of Maré", Vector3.zero);
            paint = Ink.Paint("FFFFFF");
            BuildSea();
            BuildShore();
            BuildSkyline();
            BuildWest();
            BuildArena();
            BuildEast();
            Boat = Child(root, "La Sardina", V(35, 0, 0));
            boatFlag = BuildBoat();
        }

        public void Animate(float time)
        {
            for (int i = 0; i < glints.Length; i++)
            {
                float phase = time * (0.74f + i * 0.17f) + i * 2.13f;
                glints[i].localPosition = V(Mathf.Sin(phase) * 0.34f, Mathf.Sin(phase * 1.38f) * 0.015f, Mathf.Cos(phase) * 0.46f);
            }

            boatFlag.localRotation = Quaternion.Euler(Mathf.Sin(time * 3.2f) * 9f, Mathf.Sin(time * 2.3f) * 12f, 0);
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

        sealed class Batch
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
                    Quad(lowA, lowB, highB, highA, rgb);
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
            static uint Water(float x, float z)
            {
                float coast = Math.Max(Math.Max(x - 28f, -47f - x), Math.Max(-5.3f - z, z - 26f));
                float dist = Math.Max(0, coast);
                float near = 1 / (1 + dist * 0.074f);
                near *= near;
                uint r = (uint)Mathf.Lerp(56, 116, near);
                uint g = (uint)Mathf.Lerp(150, 202, near);
                uint b = (uint)Mathf.Lerp(159, 182, near);
                return (r << 16) | (g << 8) | b;
            }
            float[] eastings = { -143, -60, -47, -21, 26, 31, 36, 42, 51, 62, 82, 109, 150 };
            float[] northings = { -125, -63, -33, -20, -12, -7, -3, 4, 17, 27, 42, 71, 156 };
            for (int i = 1; i < eastings.Length; i++)
            {
                for (int j = 1; j < northings.Length; j++)
                {
                    float x0 = eastings[i - 1], x1 = eastings[i];
                    float z0 = northings[j - 1], z1 = northings[j];
                    sea.Quad(V(x0, Sea, z0), V(x0, Sea, z1), V(x1, Sea, z1), V(x1, Sea, z0),
                        Water(x0, z0), Water(x0, z1), Water(x1, z1), Water(x1, z0));
                }
            }
            for (int i = 0; i < 38; i++)
            {
                float x = Roll(-55, 80);
                float z = Roll(-30, 57);
                float w = Roll(3.5f, 15);
                float d = Roll(0.42f, 2.6f);
                float y = Sea + 0.009f + i * 0.00015f;
                uint rgb = Shade(Water(x, z), i % 2 == 0 ? 1.047f : 0.961f);
                sea.Quad(V(x - w / 2, y, z), V(x - w * 0.16f, y, z + d), V(x + w / 2, y, z + d * 0.45f), V(x + w * 0.16f, y, z - d * 0.7f), rgb);
            }
            sea.Make(root, paint, "Turquoise bay", false);

            for (int g = 0; g < glints.Length; g++)
            {
                var sparkle = new Batch();
                for (int i = 0; i < 172; i++)
                {
                    float x = Roll(-48, 119);
                    float z = Roll(-23, 40);
                    if (x < 27 && z > -4.9f && z < 26) continue;
                    float w = Roll(0.17f, 1.95f);
                    float d = Roll(0.022f, 0.104f);
                    float y = Sea + 0.047f;
                    uint rgb = i % 9 == 0 ? 0xDEFFE8u : i % 3 == 0 ? 0xACEBDDu : 0x7BCCBFu;
                    sparkle.Quad(V(x - w / 2, y, z), V(x, y, z + d), V(x + w / 2, y, z), V(x + w * 0.16f, y, z - d), rgb);
                }
                glints[g] = sparkle.Make(root, paint, "Moving light on water", false);
            }
        }

        void BuildShore()
        {
            var shore = new Batch();
            shore.Box(-10.5f, -1.2f, 10.8f, 75, 1.18f, 30.9f, Mortar);
            shore.Floor(-48, 27, -4.5f, 27.5f, -0.003f, 0xD2A084);

            for (int row = 0; row < 24; row++)
            {
                float z = -4.42f + row * 0.56f;
                for (float x = -47.98f; x < 26.9f;)
                {
                    float width = row % 2 == 0 ? Roll(0.67f, 1.33f) : Roll(0.85f, 1.48f);
                    float right = Mathf.Min(26.97f, x + width);
                    float corner = Mathf.Min(0.11f, (right - x) * 0.17f);
                    float length = Roll(0.504f, 0.527f);
                    uint color = Shade(row % 5 == 0 ? 0xE1BA95u : 0xE8C29Cu, Roll(0.92f, 1.07f));
                    float y = -0.001f;
                    shore.Floor(x + corner, right - corner, z, z + length, y, color);
                    shore.Quad(V(x + corner, y, z), V(x, y, z + corner), V(x, y, z + length - corner), V(x + corner, y, z + length), color);
                    shore.Quad(V(right - corner, y, z), V(right - corner, y, z + length), V(right, y, z + length - corner), V(right, y, z + corner), color);
                    x += width + 0.028f;
                }
            }

            for (int k = 0; k < 75; k++)
            {
                float x = k - 47.5f;
                shore.Box(x, -0.25f, -4.47f, 0.97f, 0.25f, 0.45f, Shade(Cream, Roll(0.87f, 1.04f)));
                shore.Box(x + (k % 2 == 0 ? 0.19f : -0.19f), -0.57f, -4.47f, 0.72f, 0.28f, 0.12f, Shade(Limestone, Roll(0.86f, 1.02f)));
                if (k % 2 == 0) shore.Floor(x - 0.76f, x + 0.45f, -5.02f, -4.87f, Sea + 0.05f, 0xA8E4D0);
            }

            shore.Box(26.86f, -0.43f, 11.6f, 0.33f, 0.43f, 32.15f, Limestone);
            shore.Box(29.50f, -0.19f, 0, 5.00f, 0.18f, 9.00f, 0x9D725D);
            for (int j = 0; j < 26; j++)
            {
                float z = j * 0.344f - 4.3f;
                uint oak = Shade(j % 5 == 0 ? 0xAB785Du : 0xC4966Fu, Roll(0.88f, 1.08f));
                shore.Box(29.48f, -0.16f, z, 5.10f, 0.16f, 0.324f, oak);
                for (int k = 0; k < 4; k++)
                {
                    float bolt = 27.17f + k * 1.55f;
                    shore.Floor(bolt, bolt + 0.037f, z - 0.042f, z - 0.003f, 0.001f, 0x77534C);
                }
            }

            for (int k = 0; k < 6; k++)
            {
                float z = -4.32f + k * 1.73f;
                shore.Rod(V(31.81f, -1.17f, z), V(31.81f, 0, z), 0.23f, 0.19f, 0x804F42);
                shore.Rod(V(27.38f, -1.16f, z), V(27.38f, -0.14f, z), 0.24f, 0.19f, 0x72463D);
            }
            shore.Make(root, paint, "Quay, paving and timber pier");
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
            float half = w * 0.5f;
            Arch(b, x, y, f - 0.024f, half, h - half, 0.083f, 0xF9D8A5, Indigo);
            b.Face(x - half + 0.10f, x + half - 0.10f, y + 0.10f, y + h - half * 0.47f, f - 0.034f, 0x537A83);
            b.Face(x - half + 0.10f, x + 0.014f, y + 0.10f, y + h - half * 0.49f, f - 0.038f, 0x71949A);
            b.Box(x, y + 0.10f, f - 0.05f, 0.041f, h - half * 0.44f, 0.075f, Indigo);
            b.Box(x, y + h * 0.53f, f - 0.05f, w - 0.1f, 0.038f, 0.075f, Indigo);
            for (int i = -1; i <= 1; i += 2)
            {
                float side = x + i * (half + w * 0.156f);
                b.Box(side, y + 0.048f, f - 0.065f, w * 0.30f, h * 0.78f, 0.083f, trim);
                for (int n = 0; n < 6; n++)
                    b.Box(side, y + 0.14f + n * h * 0.106f, f - 0.114f, w * 0.23f, 0.030f, 0.030f, Shade(trim, 0.74f));
                b.Box(side, y + h * 0.75f, f - 0.112f, w * 0.31f, 0.048f, 0.032f, Shade(trim, 1.11f));
            }
            b.Box(x, y - 0.102f, f - 0.095f, w + 0.22f, 0.092f, 0.29f, Cream);
            if (!flower) return;
            b.Box(x, y - 0.15f, f - 0.27f, w * 0.86f, 0.21f, 0.24f, 0xAC6251);
            b.Box(x, y + 0.026f, f - 0.274f, w * 0.95f, 0.055f, 0.28f, 0xCF8261);
            for (int i = 0; i < 5; i++)
            {
                float px = x + w * (i * 0.16f - 0.32f);
                float py = y + 0.09f + i % 3 * 0.048f;
                b.Crown(px, py, f - 0.29f, w * 0.16f, 0.16f, 0.11f, 0x67875A, 5);
                b.Crown(px + 0.029f, py + 0.13f, f - 0.353f, 0.073f, 0.075f, 0.069f, i % 2 == 0 ? 0xE58C95u : 0xF3C060u, 5);
            }
        }

        static void Door(Batch b, float x, float y, float z, float w, float h, uint color)
        {
            Arch(b, x, y, z - 0.015f, w / 2, h - w / 2, 0.14f, Cream, Indigo);
            Arch(b, x, y + 0.05f, z - 0.028f, w * 0.441f, h - w / 2 - 0.095f, 0.040f, Shade(color, 0.79f), color);
            for (int i = 1; i < 5; i++)
            {
                float line = x - w * 0.44f + i * w * 0.176f;
                b.Face(line, line + 0.025f, y + 0.06f, y + h - w * 0.46f, z - 0.052f, Shade(color, 0.81f));
            }
            b.Crown(x + w * 0.22f, y + h * 0.43f, z - 0.09f, 0.043f, 0.05f, 0.037f, Gold, 7);
            b.Box(x, y, z - 0.11f, w + 0.38f, 0.097f, 0.37f, Limestone);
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
            b.Box(x, baseY + h - 0.43f, z, w + 0.17f, 0.105f, d + 0.125f, Shade(plaster, 1.10f));
            int levels = h > 6.6f ? 2 : 1;
            for (int i = 0; i < levels; i++)
            {
                float balconyY = baseY + h - 2.24f - i * 2.37f;
                b.Box(x, balconyY - 0.27f, z, w + 0.07f, 0.08f, d + 0.13f, Shade(plaster, 0.9f));
                for (int j = 0; j < bays; j++)
                {
                    float center = x - w * 0.5f + (j + 0.5f) * w / bays;
                    Shutter(b, center, balconyY, front, Mathf.Min(1.23f, w / bays * 0.53f), 1.43f, trim, (i + j + bays) % 3 != 0);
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

            for (int i = 0; i < 10; i++)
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

        static void Pennants(Batch b, Vector3 left, Vector3 right, int count)
        {
            uint[] colors = { 0xB95857, 0xE5AF58, 0x4B8588, 0xD78569, 0xE9D19D, 0x66789C };
            Vector3 Point(float t) => Vector3.Lerp(left, right, t) - V(0, Mathf.Sin(Mathf.PI * t) * 0.72f, 0);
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
                    case 'F': strokes = new[] { "101959", "1454" }; break;
                    case 'O': strokes = new[] { "204051584919180120" }; break;
                    case 'R': strokes = new[] { "1019495855441450" }; break;
                    case 'N': strokes = new[] { "10195059" }; break;
                    case 'P': strokes = new[] { "10194958554414" }; break;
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
                        if (a != c) b.Rod(a, c, height * 0.046f, height * 0.046f, color, 5);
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
            for (int i = 0; i < 9; i++)
            {
                float x = -33.83f + i * 0.35f;
                b.Crown(x, 1.08f + (i % 2) * 0.18f, f - 0.313f, 0.154f, 0.132f, 0.07f, i % 2 == 0 ? 0xEFBA70u : 0xE8A260u, 6);
                b.Face(x - 0.026f, x + 0.018f, 1.11f + (i % 2) * 0.18f, 1.19f + (i % 2) * 0.18f, f - 0.39f, 0xFFF1AF);
            }
            for (int i = 0; i < 3; i++)
                b.Box(-33.46f + i * 1.07f, 0.748f, f - 0.287f, 0.079f, 1.62f, 0.095f, 0x774A49);
            b.Box(-32.39f, 1.62f, f - 0.287f, 3.33f, 0.086f, 0.10f, 0x774A49);

            b.Box(-32.29f, 3.11f, f - 0.10f, 2.8f, 0.73f, 0.17f, 0xB57B50);
            b.Box(-32.29f, 3.19f, f - 0.197f, 2.6f, 0.57f, 0.08f, 0x4D6D69);
            Inscription(b, "FORNO", -32.28f, 3.30f, f - 0.252f, 0.33f, 0xFFDA9B);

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
            b.Make(root, paint, "Baker and old training courtyard");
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
                b.Box(px, 0, z, pier, spring + 0.08f, depth, color);
                b.Box(px, 0, z, pier + 0.13f, 0.24f, depth + 0.16f, Shade(color, 0.92f));
                b.Box(px, spring - 0.11f, z, pier + 0.11f, 0.14f, depth + 0.13f, Cream);
            }

            float front = z - depth / 2 - 0.025f;
            float back = z + depth / 2;
            Arch(b, x, 0.23f, front, radius, spring - 0.23f, surround, color);
            Arch(b, x, 0.23f, back, radius, spring - 0.23f, surround, color);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 12, c = (i + 1) * Mathf.PI / 12;
                Vector3 Point(float angle, float r, float side) => V(x + Mathf.Cos(angle) * r, spring + Mathf.Sin(angle) * r, side);
                b.Quad(Point(a, radius, front), Point(a, radius, back), Point(c, radius, back), Point(c, radius, front), Shade(color, 0.77f));
                Vector3 right = Point(a, radius + surround, front);
                Vector3 left = Point(c, radius + surround, front);
                float cap = spring + radius + 0.315f;
                b.Quad(left, V(left.x, cap, front), V(right.x, cap, front), right, Shade(color, 0.94f));
                Vector3 thickness = V(0, 0, back - front);
                b.Quad(right + thickness, V(right.x, cap, back), V(left.x, cap, back), left + thickness, Shade(color, 0.94f));
            }
            b.Box(x, spring + radius + 0.28f, z, span + 0.25f, 0.165f, depth + 0.16f, Cream);
            b.Box(x, spring + radius + 0.445f, z, span + 0.22f, 0.16f, depth + 0.07f, Tile);
        }

        void BuildArena()
        {
            var b = new Batch();
            FloorRing(b, 4.32f, 4.32f, 0.008f, 72, 0xEAC296, 0xE8BD92);
            FloorRing(b, 4.32f, 0.13f, 0.012f, 72, 0xB67460, 0xA96757);
            FloorRing(b, 4.16f, 0.09f, 0.014f, 72, Cream, 0xF4D3A2);
            FloorRing(b, 4.04f, 0.18f, 0.013f, 72, 0x638283, 0x75918C);
            FloorRing(b, 3.82f, 0.07f, 0.015f, 72, 0xC38568, 0xBD7B61);
            FloorRing(b, 0.88f, 0.072f, 0.017f, 36, 0xA27667, 0xA27667);
            FloorRing(b, 1.24f, 0.043f, 0.016f, 48, 0xF8DBA8, 0xF8DBA8);
            for (int i = 0; i < 16; i++)
            {
                float angle = i * (Mathf.PI / 8);
                Vector3 tip = V(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (i % 4 == 0 ? 3.48f : 1.10f);
                Vector3 side = V(Mathf.Sin(angle), 0, -Mathf.Cos(angle)) * (i % 4 == 0 ? 0.30f : 0.14f);
                Vector3 center = V(0, 0.019f, 0);
                b.Tri(center, center + tip, center + side, i % 4 == 0 ? 0xB37E69u : 0xD49E79u);
                b.Tri(center, center - side, center + tip, i % 4 == 0 ? 0xF4D1A0u : 0xF5D7A8u);
            }

            for (int i = -1; i <= 1; i++)
            {
                float x = i * 4.19f;
                Arcade(b, x, 8.78f, i == 0 ? 3.02f : 2.44f, i == 0 ? 2.32f : 1.57f, 0.74f, 0xDFAE86);
                if (i == 0) continue;
                for (int j = 0; j < 4; j++)
                {
                    float z = 5.70f + j * 0.59f;
                    b.Box(x, 0, z + 0.35f, 3.5f, 0.28f + j * 0.34f, 0.74f, Limestone);
                    b.Box(x, 0.28f + j * 0.34f, z + 0.29f, 3.47f, 0.10f, 0.72f, Cream);
                    b.Box(x, 0.38f + j * 0.34f, z + 0.26f, 3.17f, 0.075f, 0.36f, i > 0 ? 0xB96558u : 0x55857Du);
                }
            }

            Banner(b, 0, 4.46f, 8.30f, 1.05f, 1.25f, 0xAC565A);
            Olive(b, -7.82f, 8.0f, 0, 1.85f);
            Olive(b, 7.82f, 8.2f, 0, 1.73f);
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * 6.9f;
                b.Rod(V(x, 0, 5.8f), V(x, 5.22f, 5.8f), 0.075f, 0.045f, 0x8E594D);
                b.Crown(x, 5.25f, 5.8f, 0.109f, 0.137f, 0.107f, Gold);
                Banner(b, x, 4.98f, 5.62f, 0.76f, 1.53f, i > 0 ? 0xB96558u : 0x4F817Du);
            }
            Pennants(b, V(-6.9f, 4.98f, 5.81f), V(-0.35f, 4.39f, 8.36f), 11);
            Pennants(b, V(0.35f, 4.39f, 8.36f), V(6.9f, 4.98f, 5.81f), 11);
            b.Make(root, paint, "Tournament mosaic and limestone stands");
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
            b.Make(root, paint, "Harbormaster and lantern tower");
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
            float[] heights = { -0.88f, -0.60f, -0.34f, -0.06f, 0.21f, 0.41f, 0.67f };
            float[] beam = { 0.31f, 0.50f, 0.69f, 0.82f, 0.91f, 0.98f, 1.00f };
            uint[] paintwork = { 0x7E473D, 0xAC6750, 0xC38262, 0x416F75, 0x547C7E, 0xE2B583 };
            Vector3 Hull(int i, int j, int side)
            {
                float x = station[i] * Mathf.Lerp(0.89f, 1, (float)j / (heights.Length - 1));
                float y = heights[j] + sheer[i] * Mathf.Lerp(1.45f, 1f, (float)j / (heights.Length - 1));
                return V(x, y, side * widths[i] * beam[j]);
            }

            for (int i = 0; i < station.Length - 1; i++)
            {
                for (int j = 0; j < heights.Length - 1; j++)
                {
                    b.Quad(Hull(i, j, -1), Hull(i, j + 1, -1), Hull(i + 1, j + 1, -1), Hull(i + 1, j, -1), Shade(paintwork[j], i % 2 == 0 ? 1.02f : 0.98f));
                    b.Quad(Hull(i + 1, j, 1), Hull(i + 1, j + 1, 1), Hull(i, j + 1, 1), Hull(i, j, 1), Shade(paintwork[j], 0.90f));
                }

                for (int plank = 0; plank < 7; plank++)
                {
                    float a = plank / 7f * 2 - 1;
                    float c = (plank + 1) / 7f * 2 - 1;
                    float wi = widths[i], wj = widths[i + 1];
                    b.Quad(V(station[i], 0.65f, wi * a), V(station[i], 0.65f, wi * c - 0.007f),
                        V(station[i + 1], 0.65f, wj * c - 0.007f), V(station[i + 1], 0.65f, wj * a), Shade(0xD7AB7C, 0.88f + plank * 0.031f));
                }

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
            b.Box(-1.87f, 0.65f, 0.03f, 0.54f, 0.24f, 1.37f, 0xAC7453);
            b.Box(-1.87f, 0.89f, 0.03f, 0.66f, 0.058f, 1.46f, 0xD4A173);
            b.Box(1.53f, 0.65f, 0, 0.69f, 0.092f, 0.72f, 0x9A6D54);
            for (int k = 0; k < 4; k++)
                b.Box(1.53f + k * 0.13f - 0.18f, 0.742f, 0, 0.081f, 0.026f, 0.57f, 0xCB9B74);

            for (int i = 1; i < station.Length - 1; i++)
            {
                Vector3 a = Hull(i, 6, 1);
                Vector3 tip = a + V(0, 0.24f, -0.035f);
                b.Rod(a, tip, 0.045f, 0.036f, 0x9A6656, 6);
                if (i < station.Length - 2)
                    b.Rod(tip - V(0, 0.052f, 0), Hull(i + 1, 6, 1) + V(0, 0.188f, -0.035f), 0.022f, 0.022f, 0xD2BA90, 5);
            }

            const float mastX = 0.20f;
            const float mastZ = 0.08f;
            b.Rod(V(mastX, 0.65f, mastZ), V(mastX, 5.03f, mastZ), 0.085f, 0.048f, 0x99634B, 10);
            b.Rod(V(mastX, 1.58f, mastZ - 0.04f), V(-2.27f, 1.54f, mastZ - 0.08f), 0.052f, 0.037f, 0x9C674D);
            b.Rod(V(mastX, 4.82f, mastZ), V(2.80f, 0.98f, 0), 0.017f, 0.014f, 0x64574F, 5);
            b.Rod(V(-2.22f, 1.56f, -0.02f), V(-2.45f, 0.86f, 0.20f), 0.019f, 0.016f, 0x776253, 5);
            b.Rod(V(mastX, 4.74f, mastZ), V(0.89f, 1.01f, 1.04f), 0.016f, 0.016f, 0x776253, 5);
            b.Rod(V(mastX, 4.74f, mastZ), V(0.89f, 0.75f, -1.04f), 0.016f, 0.016f, 0x776253, 5);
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
                    -0.01f - Mathf.Sin(u * Mathf.PI) * (1 - v) * 0.34f);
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
                    uint tint = j == 1 ? 0xBC6F59u : Shade(0xFFF0C9, 0.967f + (i % 3) * 0.012f);
                    SailPanel(Mainsail(u, v), Mainsail(nu, v), Mainsail(nu, nv), Mainsail(u, nv), tint);
                    if (i < 10)
                    {
                        float t = i / 10f, nt = (i + 1) / 10f;
                        SailPanel(Jib(t, v), Jib(t, nv), Jib(nt, nv), Jib(nt, v), j == 1 ? 0x6C9694u : Shade(0xF9DEAC, 0.95f + (i % 3) * 0.016f));
                    }
                }
            }

            Vector3 Crest(float x, float y) => Mainsail(0.49f - x * 0.18f, 0.45f + y * 0.098f) + V(0, 0, -0.023f);
            const uint crest = 0xBC725D;
            for (int i = 0; i < 32; i++)
            {
                float a = i * 2 * Mathf.PI / 32, c = (i + 1) * 2 * Mathf.PI / 32;
                b.Quad(Crest(Mathf.Cos(a) * 1.23f, Mathf.Sin(a) * 1.23f), Crest(Mathf.Cos(a) * 1.08f, Mathf.Sin(a) * 1.08f),
                    Crest(Mathf.Cos(c) * 1.08f, Mathf.Sin(c) * 1.08f), Crest(Mathf.Cos(c) * 1.23f, Mathf.Sin(c) * 1.23f), crest);
                b.Tri(Crest(0, -0.07f), Crest(Mathf.Cos(c) * 0.71f, -0.07f + Mathf.Sin(c) * 0.52f), Crest(Mathf.Cos(a) * 0.71f, -0.07f + Mathf.Sin(a) * 0.52f), crest);
            }
            b.Tri(Crest(-0.67f, 0.03f), Crest(-0.61f, 0.88f), Crest(-0.13f, 0.37f), crest);
            b.Tri(Crest(0.13f, 0.37f), Crest(0.61f, 0.88f), Crest(0.67f, 0.03f), crest);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = Crest(side * 0.25f, 0.035f) + V(0, 0, -0.009f);
                Vector3 c = Crest(side * 0.47f, 0.035f) + V(0, 0, -0.009f);
                b.Rod(a, c, 0.017f, 0.017f, 0xFFF0C9, 6);
            }
            b.Crown(mastX, 5.03f, mastZ, 0.081f, 0.10f, 0.081f, Gold);
            b.Make(Boat, paint, "Painted hull, planked deck and canvas");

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
