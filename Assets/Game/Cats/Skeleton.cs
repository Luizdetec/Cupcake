using UnityEngine;

namespace Mare
{
    public sealed partial class CatRig
    {
        enum Bone
        {
            Hip, Coat, Head, EarL, EarR, EyeL, EyeR,
            SleeveL, CuffL, SleeveR, CuffR, ThighL, ShinL, BootL, ThighR, ShinR, BootR,
            Tail, Bend, Curl, Knot, Scarf, Fringe,
            BrowL, BrowR, PupilL, PupilR, Lids, Mouth, Chin, Pendant, Count
        }

        const float HipHeight = .535f, Arm = .235f, Leg = .226f, Ankle = .105f;

        readonly struct Anchor
        {
            public readonly Bone Parent;
            public readonly string Name;
            public readonly Vector3 Offset, Origin;
            public Anchor(string name, Bone parent, Vector3 offset, Vector3 origin)
            {
                Name = name; Parent = parent; Offset = offset; Origin = origin;
            }
        }

        sealed partial class Costume
        {
            void Assemble()
            {
                void Add(Bone id, string name, Bone parent, Vector3 at)
                {
                    var root = parent == Bone.Count ? Vector3.zero : Rig[(int)parent].Origin;
                    Rig[(int)id] = new Anchor(name, parent, at, root + at);
                }
                Add(Bone.Hip, "Hips", Bone.Count, new(0, HipHeight, 0));
                Add(Bone.Coat, "Coat", Bone.Hip, Vector3.zero);
                Add(Bone.Head, "Face", Bone.Coat, new(0, .841f, .027f));
                for (int side = -1; side <= 1; side += 2)
                {
                    bool l = side < 0;
                    Add(l ? Bone.EarL : Bone.EarR, l ? "Left ear" : "Right ear", Bone.Head, new(.232f * side, .131f, 0));
                    Add(l ? Bone.EyeL : Bone.EyeR, l ? "Left eye" : "Right eye", Bone.Head, new(0, .032f, 0));
                    Add(l ? Bone.BrowL : Bone.BrowR, l ? "Left brow" : "Right brow", Bone.Head, Front(side * .15f, .137f));
                    Add(l ? Bone.PupilL : Bone.PupilR, l ? "Left pupil" : "Right pupil",
                        l ? Bone.EyeL : Bone.EyeR, new(side * .136f, 0, 0));
                    var sleeve = l ? Bone.SleeveL : Bone.SleeveR;
                    Add(sleeve, l ? "Left sleeve" : "Right sleeve", Bone.Coat, new(side * Shoulder, .409f, 0));
                    Add(l ? Bone.CuffL : Bone.CuffR, l ? "Left cuff" : "Right cuff", sleeve, Vector3.down * Arm);
                    var thigh = l ? Bone.ThighL : Bone.ThighR;
                    var shin = l ? Bone.ShinL : Bone.ShinR;
                    Add(thigh, l ? "Left leg" : "Right leg", Bone.Hip, new(side * .136f * Width, 0, 0));
                    Add(shin, l ? "Left shin" : "Right shin", thigh, Vector3.down * Leg);
                    Add(l ? Bone.BootL : Bone.BootR, l ? "Left boot" : "Right boot", shin, Vector3.down * Leg);
                }
                Add(Bone.Tail, "Tail", Bone.Hip, new(0, .052f, -.125f));
                Add(Bone.Bend, "Tail bend", Bone.Tail, new(.185f, .014f, -.411f));
                Add(Bone.Curl, "Tail tip", Bone.Bend, new(.124f, .272f, -.176f));
                Add(Bone.Knot, "Knot", Bone.Coat, new(-.201f, .551f, -.148f));
                Add(Bone.Scarf, "Scarf", Bone.Knot, new Vector3(-.148f, .014f, -.301f) * ribbon);
                Add(Bone.Fringe, "Scarf end", Bone.Scarf, new Vector3(-.136f, -.047f, -.232f) * ribbon);
                Add(Bone.Lids, "Closed lids", Bone.Head, Vector3.zero);
                Add(Bone.Mouth, "Mouth", Bone.Head, new(0, -.122f, .337f));
                Add(Bone.Chin, "Chin", Bone.Head, Vector3.zero);
                Add(Bone.Pendant, "Pendant", Bone.EarL, new(-.201f, .066f, -.036f));
            }
        }
    }
}
