using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mare
{
    internal sealed class Batch
    {
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Transform Child(Transform parent, string name, Vector3 position)
        {
            Transform result = new GameObject(name).transform;
            result.SetParent(parent, false);
            result.localPosition = position;
            return result;
        }

        public static uint Shade(uint color, float scale)
        {
            uint r = (uint)Mathf.Clamp(Mathf.RoundToInt((color >> 16) * scale), 0, 255);
            uint g = (uint)Mathf.Clamp(Mathf.RoundToInt(((color >> 8) & 255) * scale), 0, 255);
            uint b = (uint)Mathf.Clamp(Mathf.RoundToInt((color & 255) * scale), 0, 255);
            return (r << 16) | (g << 8) | b;
        }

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
}
