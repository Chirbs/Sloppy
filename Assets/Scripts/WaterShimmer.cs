using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Slow-scrolling ripple highlights on the pond: a procedural wave texture
    /// drifted across the smooth water surface so the glints move.
    /// </summary>
    public sealed class WaterShimmer : MonoBehaviour
    {
        private Material material;
        private static readonly Vector2 Speed = new Vector2(.011f, .007f);

        private void Start()
        {
            var pondRenderer = GetComponent<Renderer>();
            if (pondRenderer == null) return;
            material = pondRenderer.material;
            if (material.mainTexture == null)
                material.mainTexture = BuildRippleTexture();
            material.mainTextureScale = new Vector2(3f, 2f);
        }

        private void Update()
        {
            if (material == null) return;
            material.mainTextureOffset = material.mainTextureOffset + Speed * Time.deltaTime;
        }

        private static Texture2D BuildRippleTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fx = x / (float)size * Mathf.PI * 2f;
                float fy = y / (float)size * Mathf.PI * 2f;
                float wave = Mathf.Sin(fx * 3f + Mathf.Sin(fy * 2f) * 1.4f) * .5f
                           + Mathf.Sin(fy * 4f + fx * 1.5f) * .35f
                           + Mathf.Sin((fx + fy) * 5f) * .15f;
                byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(158f + wave * 64f), 70, 244);
                pixels[y * size + x] = new Color32(v, v, v, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
