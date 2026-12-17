using UnityEngine;

namespace CumillaCity.City
{
    public static class ShaderUtil
    {
        private static Shader _cached;
        public static Shader Lit
        {
            get
            {
                if (_cached != null) return _cached;
                _cached = Shader.Find("Standard")
                    ?? Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Legacy Shaders/Diffuse")
                    ?? Shader.Find("Unlit/Color")
                    ?? Shader.Find("Sprites/Default")
                    ?? Resources.Load<Shader>("XenoFallback");
                if (_cached == null)
                    Debug.LogError("XENO: no shader found at all");
                return _cached;
            }
        }
        public static Material Mat(Color color)
        {
            var s = Lit;
            // Last resort: default material of a primitive (never null shader)
            if (s == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var m = new Material(tmp.GetComponent<Renderer>().sharedMaterial) { color = color };
                Object.Destroy(tmp);
                return m;
            }
            return new Material(s) { color = color };
        }
    }
}
