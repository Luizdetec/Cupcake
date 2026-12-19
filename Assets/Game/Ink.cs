using System.Collections.Generic;
using UnityEngine;

namespace Mare
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Ink
    {
        public static readonly Color Navy = Tint("102238");
        public static readonly Color Paper = Tint("FFF1D1");
        public static readonly Color Gold = Tint("FFC369");
        public static readonly Color Mint = Tint("56E4CB");
        public static readonly Color Coral = Tint("FF725F");
        public static readonly Color Sea = Tint("19646B");
        public static readonly Color Shade = Tint("32405B");
        static readonly Dictionary<(string, bool), Material> Paints = new();

        public static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out var color);
            return color;
        }

        public static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static Material Paint(string hex) => Paint(hex, false);

        // The same paint with an ink line drawn around the silhouette.
        public static Material Outlined(string hex) => Paint(hex, true);

        static Material Paint(string hex, bool outline)
        {
            hex = hex.TrimStart('#');
            if (Paints.TryGetValue((hex, outline), out var mat) && mat) return mat;
            mat = new Material(Resources.Load<Shader>("Porcelain")) { name = "Tinta " + hex + (outline ? " com contorno" : "") };
            mat.SetColor("_BaseColor", Tint(hex));
            if (outline) mat.SetFloat("_Edge", 2.7f);
            Paints[(hex, outline)] = mat;
            return mat;
        }

        public static Vector3 XZ(this Vector2 pos, float height = 0) => new(pos.x, height, pos.y);
        public static Vector2 Flat(this Vector3 pos) => new(pos.x, pos.z);
    }
}
