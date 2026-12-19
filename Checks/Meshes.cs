// Fingerprints what the player sees: every cat's costume, skeleton, sabre and poses, and every mesh of the town.
// A refactor must leave every line of the output unchanged. An art change must update Checks/meshes.txt in the same commit.
// Run with "unity command script eval --file Checks/Meshes.cs" in Play mode, after the game has started.
using Mare;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

ulong hash = 14695981039346656037UL;
void Mix(long value)
{
    for (int i = 0; i < 8; i++)
    {
        hash ^= (byte)(value >> (i * 8));
        hash *= 1099511628211UL;
    }
}
void Number(float value) => Mix(BitConverter.SingleToInt32Bits(value));
void Point(Vector3 value) { Number(value.x); Number(value.y); Number(value.z); }
void Turn(Quaternion value) { Number(value.x); Number(value.y); Number(value.z); Number(value.w); }
void Word(string value)
{
    foreach (char c in value) Mix(c);
    Mix(-1);
}
string Take()
{
    string result = hash.ToString("x16");
    hash = 14695981039346656037UL;
    return result;
}
void Paint(Material material)
{
    Word(material.shader.name);
    var color = material.GetColor("_BaseColor");
    Number(color.r); Number(color.g); Number(color.b); Number(color.a);
    Number(material.GetFloat("_Edge"));
}
void Shape(Mesh mesh, bool skinned)
{
    foreach (var v in mesh.vertices) Point(v);
    foreach (var n in mesh.normals) Point(n);
    foreach (var c in mesh.colors32) Mix(c.r | c.g << 8 | c.b << 16 | c.a << 24);
    foreach (var uv in mesh.uv) { Number(uv.x); Number(uv.y); }
    Mix(mesh.subMeshCount);
    foreach (int i in mesh.triangles) Mix(i);
    if (!skinned) return;
    foreach (var w in mesh.boneWeights)
    {
        Mix(w.boneIndex0); Mix(w.boneIndex1); Mix(w.boneIndex2); Mix(w.boneIndex3);
        Number(w.weight0); Number(w.weight1); Number(w.weight2); Number(w.weight3);
    }
    foreach (var m in mesh.bindposes)
        for (int i = 0; i < 16; i++) Number(m[i]);
}

if (!Application.isEditor || !Application.isPlaying) throw new InvalidOperationException("Execute em Play no Editor.");
var lines = new List<string>();
// The game arms the hero and every rival. Nobody else ever holds a sabre.
var armable = new HashSet<Cat>(Rivals.All.Select(r => r.Cat)) { Cat.Cupcake };
const float dt = 1 / 60f;
foreach (Cat role in Enum.GetValues(typeof(Cat)))
{
    var cat = new CatRig(null, role);
    try
    {
        var body = cat.Root.GetComponent<SkinnedMeshRenderer>();
        var bones = body.bones;
        Word(body.sharedMesh.name);
        Shape(body.sharedMesh, true);
        Paint(body.sharedMaterial);
        string mesh = Take();

        foreach (var bone in bones)
        {
            Word(bone.name);
            Word(bone.parent.name);
            Point(bone.localPosition); Turn(bone.localRotation); Point(bone.localScale);
        }
        string skeleton = Take();

        string sword = "none";
        var weapon = cat.Tip != null ? cat.Tip.parent : null;
        if (weapon != null)
        {
            Word(weapon.name);
            Word(weapon.parent.name);
            Point(weapon.localPosition);
            Point(cat.Tip.localPosition);
            var filter = weapon.GetComponent<MeshFilter>();
            Word(filter.sharedMesh.name);
            Shape(filter.sharedMesh, false);
            Paint(weapon.GetComponent<MeshRenderer>().sharedMaterial);
            sword = Take();
        }

        var target = new Vector3(1.37f, 1.02f, .41f);
        cat.Place(Vector3.zero, 90);
        foreach (bool armed in armable.Contains(role) ? new[] { false, true } : new[] { false })
        foreach (Act act in Enum.GetValues(typeof(Act)))
        {
            const int frames = 24;
            for (int i = 0; i < frames; i++)
            {
                float phase = i / (frames - 1f);
                var velocity = act is Act.Idle or Act.Dodge && i < frames / 2 ? new Vector3(2.6f, 0, -.9f) : Vector3.zero;
                cat.Root.position += velocity * dt;
                cat.Turn(i < frames / 2 ? Vector3.right : Vector3.back, dt, armed, act.IsStrike());
                cat.Pose(dt, velocity, armed, act, phase, act == Act.Hurt ? 1 - phase : 0,
                    armed || act == Act.Talk ? cat.Root.position + target : null);
                foreach (var bone in bones) { Point(bone.localPosition); Turn(bone.localRotation); Point(bone.localScale); }
                if (armed) Turn(weapon.localRotation);
            }
        }
        lines.Add($"{role} mesh={mesh} bones={skeleton} sword={sword} pose={Take()}");
    }
    finally
    {
        UnityEngine.Object.Destroy(cat.Root.gameObject);
    }
}

var game = UnityEngine.Object.FindAnyObjectByType<CupcakeGame>();
if (game == null) throw new InvalidOperationException("O jogo ainda não começou.");
foreach (string group in new[] { "Port of Maré", "Atalhos" })
{
    var root = game.transform.Find(group);
    if (root == null) throw new InvalidOperationException($"{group} não existe.");
    for (int i = 0; i < root.childCount; i++)
    {
        var top = root.GetChild(i);
        int meshes = 0;
        foreach (var filter in top.GetComponentsInChildren<MeshFilter>(true))
        {
            var t = filter.transform;
            string path = t.name;
            for (var p = t.parent; p != root; p = p.parent) path = p.name + "/" + path;
            Word(path);
            // The charts bob up and down on the market roofs, so only their place on the ground is fixed.
            Number(t.localPosition.x);
            if (t.name != "Carta náutica") Number(t.localPosition.y);
            Number(t.localPosition.z);
            var material = filter.GetComponent<MeshRenderer>().sharedMaterial;
            Word(material.name);
            if (material.HasFloat("_Edge")) Paint(material);
            Word(filter.sharedMesh.name);
            Shape(filter.sharedMesh, false);
            meshes++;
        }
        lines.Add($"{group}/{top.name} meshes={meshes} hash={Take()}");
    }
}
return string.Join("\n", lines);
