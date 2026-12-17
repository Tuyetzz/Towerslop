using System.Collections.Generic;
using UnityEngine;

namespace Towerslop.Visuals
{
    /// <summary>Shared flat-colour materials for prototype visuals. Avoids one material per object.</summary>
    public static class MatFactory
    {
        static readonly Dictionary<Color, Material> OpaqueCache = new Dictionary<Color, Material>();
        static Shader _lit;
        static Material _lineBase;

        static Shader LitShader
        {
            get
            {
                if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Standard");
                return _lit;
            }
        }

        /// <summary>One shared material per colour.</summary>
        public static Material Opaque(Color color)
        {
            if (OpaqueCache.TryGetValue(color, out var cached) && cached != null) return cached;
            var m = NewOpaque(color);
            m.name = "Opaque " + ColorUtility.ToHtmlStringRGB(color);
            OpaqueCache[color] = m;
            return m;
        }

        /// <summary>A fresh material instance that can be recoloured freely.</summary>
        public static Material NewOpaque(Color color)
        {
            var m = new Material(LitShader) { name = "Opaque" };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        /// <summary>Fresh unlit material for LineRenderer strokes. Tint via line start/end colour.</summary>
        public static Material Line(Color color)
        {
            if (_lineBase == null)
            {
                _lineBase = new Material(Shader.Find("Sprites/Default")) { name = "Line" };
            }
            var m = new Material(_lineBase) { color = color };
            return m;
        }

        /// <summary>Flat unlit material for custom meshes (path dots and arrows).</summary>
        public static Material UnlitFlat(Color color, bool doubleSided)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var m = new Material(shader) { name = "UnlitFlat" };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (doubleSided && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // 0 = render both faces
            return m;
        }
    }
}
