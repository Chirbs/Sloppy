using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Soft additive glow placed at the sun's direction — the golden-hour flare
    /// that the panorama's sun deserves. Faces the camera every frame.
    /// </summary>
    public sealed class SunGlare : MonoBehaviour
    {
        private Camera cam;

        public static void Create(Transform parent, Vector3 toSun)
        {
            var go = new GameObject("Sun glare");
            go.transform.SetParent(parent, false);
            go.transform.position = toSun.normalized * 420f;
            go.transform.localScale = Vector3.one * 80f;
            go.AddComponent<MeshFilter>().sharedMesh = FarmFx.SharedQuad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = BuildMaterial();
            go.AddComponent<SunGlare>();
        }

        private static Material BuildMaterial()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
            {
                mainTexture = RadialTexture(),
                color = new Color(1f, .93f, .78f, .5f)
            };
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return material;
        }

        private static Texture2D RadialTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float half = (size - 1) * .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Clamp01(1f - d);
                float glow = core * core * core;              // tight bright centre
                float halo = Mathf.Clamp01(1f - d * 1.6f) * .45f; // wide soft halo
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt((glow + halo) * 255f), 0, 255);
                pixels[y * size + x] = new Color32(255, 246, 224, a);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
