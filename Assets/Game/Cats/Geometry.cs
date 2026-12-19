using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Mare
{
    public sealed partial class CatRig
    {
        readonly struct Ring
        {
            public readonly float Height, Width, Depth, Z, X, Tilt, Joint;
            public readonly Color32 Color;
            public Ring(float y, float width, float depth, Color32 color, float z = 0, float x = 0, float tilt = 0, float joint = 0)
            {
                Height = y; Width = width; Depth = depth; Color = color;
                Z = z; X = x; Tilt = tilt; Joint = joint;
            }
            public Vector3 At(float s, float c) => new(X + Width * s, Height + Tilt * Width * s, Z + Depth * c);
        }

        readonly struct Node
        {
            public readonly Vector3 At;
            public readonly float Radius, Joint;
            public readonly Color32 Color;
            public Node(Vector3 at, float radius, Color32 color, float joint = 0)
            {
                At = at; Radius = radius; Color = color; Joint = joint;
            }
        }

        sealed class Geometry
        {
            readonly Anchor[] rig;
            readonly List<Vector3> vertices = new(), normals = new();
            readonly List<Color32> colors = new();
            readonly List<int> indices = new();
            readonly List<BoneWeight> weights = new();
            Vector3 origin;
            int bone;
            public int Count => vertices.Count;

            public Geometry(Anchor[] rig) => this.rig = rig;
            public void Attach(Bone id)
            {
                bone = (int)id;
                origin = rig[bone].Origin;
            }

            public void Add(Vector3 at, Vector3 normal, Color32 color, float joint = 0)
            {
                vertices.Add(at + origin);
                normals.Add(normal);
                colors.Add(color);
                if (rig == null) return;
                int offset = (int)joint;
                float weight = joint - offset;
                weights.Add(new BoneWeight
                {
                    boneIndex0 = bone + offset,
                    boneIndex1 = weight > 0 ? bone + offset + 1 : 0,
                    weight0 = 1 - weight,
                    weight1 = weight
                });
            }

            public void Face(int a, int b, int c)
            {
                Vector3 n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (n.sqrMagnitude < 1e-16f) return;
                if (Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0) (b, c) = (c, b);
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            public void Join(int start, int rows, int cols, bool wrap)
            {
                for (int i = 0; i < rows - 1; ++i)
                    for (int j = 0; j < (wrap ? cols : cols - 1); ++j)
                    {
                        int a = start + i * cols + j, b = start + i * cols + (j + 1) % cols;
                        Face(a, b, a + cols);
                        Face(b, b + cols, a + cols);
                    }
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 color)
            {
                int start = Count;
                Add(a, normal, color); Add(b, normal, color); Add(c, normal, color); Add(d, normal, color);
                Face(start, start + 1, start + 2); Face(start, start + 2, start + 3);
            }

            public void Diamond(Vector3 center, float width, float height, Color32 color)
            {
                Vector3 x = Vector3.right * width, y = Vector3.up * height;
                Quad(center - x, center + y, center + x, center - y, center.z < 0 ? Vector3.back : Vector3.forward, color);
            }

            public void Profile(int sides, params Ring[] rings)
            {
                int start = Count;
                for (int i = 0; i < rings.Length; ++i)
                {
                    Ring r = rings[i], prev = rings[Max(0, i - 1)], next = rings[Min(rings.Length - 1, i + 1)];
                    for (int j = 0; j < sides; ++j)
                    {
                        float s = Sin(2 * PI * j / sides), c = Cos(2 * PI * j / sides);
                        Vector3 tangent = new(r.Width * c, r.Width * c * r.Tilt, -r.Depth * s);
                        Vector3 n = Vector3.Cross(tangent, next.At(s, c) - prev.At(s, c)).normalized;
                        Add(r.At(s, c), n, r.Color, r.Joint);
                    }
                }
                Join(start, rings.Length, sides, true);
                for (int edge = 0; edge < 2; ++edge)
                {
                    int row = edge * (rings.Length - 1);
                    Ring r = rings[row];
                    int cap = Count;
                    for (int j = 0; j < sides; ++j)
                        Add(vertices[start + row * sides + j] - origin, edge == 0 ? Vector3.down : Vector3.up, r.Color, r.Joint);
                    for (int j = 1; j < sides - 1; ++j) Face(cap, cap + j, cap + j + 1);
                }
            }

            public void Blob(Vector3 center, float rx, float ry, float rz, Color32 color, float roll = 0, int n = 12)
            {
                var rotation = Quaternion.Euler(0, 0, roll);
                int start = Count, rows = Max(4, n / 2 + 1);
                for (int i = 0; i <= rows; ++i)
                {
                    float t = PI * (i / (float)rows - .5f);
                    for (int j = 0; j < n; ++j)
                    {
                        float a = 2 * PI * j / n;
                        float x = Cos(t) * Sin(a), y = Sin(t), z = Cos(t) * Cos(a);
                        Vector3 normal = new Vector3(x / rx, y / ry, z / rz).normalized;
                        Add(center + rotation * new Vector3(rx * x, ry * y, rz * z), rotation * normal, color);
                    }
                }
                Join(start, rows + 1, n, true);
            }

            public void Bar(Vector3 a, Vector3 b, float radius, Color32 color) =>
                Sweep(7, 1, new(a, radius, color), new(b, radius, color));

            public void Curve(Vector3 a, Vector3 b, Vector3 c, float r0, float r1, Color32 color,
                float depth = 1, int steps = 6, int sides = 6)
            {
                var path = new Node[steps + 1];
                for (int j = 0; j <= steps; ++j)
                {
                    float t = j / (float)steps;
                    path[j] = new Node(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t),
                        Lerp(r0, r1, t), color);
                }
                Sweep(sides, depth, path);
            }

            public void Hoop(Vector3 center, float radius, float wire, Color32 color, float ratio = 1)
            {
                var path = new Node[19];
                for (int i = 0; i < path.Length; ++i)
                {
                    float a = 2 * PI * i / (path.Length - 1);
                    path[i] = new Node(center + new Vector3(Cos(a), Sin(a) * ratio, 0) * radius, wire, color);
                }
                Sweep(5, 1, path);
            }

            public void Sweep(int sides, float depth, params Node[] path)
            {
                int start = Count;
                Vector3 axis = Vector3.forward;
                for (int i = 0; i < path.Length; ++i)
                {
                    Node p = path[i], a = path[Max(0, i - 1)], b = path[Min(path.Length - 1, i + 1)];
                    Vector3 forward = (b.At - a.At).normalized;
                    if (Abs(Vector3.Dot(axis, forward)) > .995f)
                        axis = Abs(forward.y) < .98f ? Vector3.up : Vector3.right;
                    axis = Vector3.ProjectOnPlane(axis, forward).normalized;
                    Vector3 other = Vector3.Cross(forward, axis);
                    float slope = (a.Radius - b.Radius) / Max(.0001f, (b.At - a.At).magnitude);
                    for (int j = 0; j < sides; ++j)
                    {
                        Vector3 s = axis * Sin(2 * PI * j / sides), c = other * Cos(2 * PI * j / sides);
                        Vector3 normal = (s / depth + c + forward * slope).normalized;
                        Add(p.At + (s * depth + c) * p.Radius, normal, p.Color, p.Joint);
                    }
                }
                Join(start, path.Length, sides, true);
            }

            public Mesh Finish(string name)
            {
                Mesh mesh = new() { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0, true);
                if (rig != null)
                {
                    var inverseBind = new Matrix4x4[rig.Length];
                    for (int i = 0; i < rig.Length; ++i)
                        inverseBind[i] = Matrix4x4.Translate(-rig[i].Origin);
                    mesh.bindposes = inverseBind;
                    mesh.boneWeights = weights.ToArray();
                }
                else mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
