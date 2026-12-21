using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// One harvest strip's visuals. As the virtual stock drops, the standing stalk
    /// mesh is thinned stalk-by-stalk (each stalk's vertices sink out of sight), and
    /// the ground tint slides from full wheat to cut soil. Regrowth rebuilds the
    /// deterministic seed-based mesh, so no per-vertex base positions are stored.
    /// </summary>
    public sealed class WheatStrip : MonoBehaviour
    {
        private const int StalkVerts = 8;   // two quads per stalk
        private const int HeadVerts = 20;   // five grain quads per stalk
        private static readonly Color SoilTint = new Color(.52f, .45f, .33f);

        private MeshFilter stalkFilter;
        private MeshFilter headFilter;
        private Renderer bedRenderer;
        private Vector3[] stalkVertices;
        private Vector3[] headVertices;
        private int stalkCount;
        private int hidden;
        private int bandIndex;
        private float width;
        private float depth;
        private bool built;

        public void Initialize(int band, float fieldWidth, float bandDepth, int count,
            MeshFilter stalks, MeshFilter heads, Renderer bed)
        {
            bandIndex = band;
            width = fieldWidth;
            depth = bandDepth;
            stalkCount = Mathf.Max(1, count);
            stalkFilter = stalks;
            headFilter = heads;
            bedRenderer = bed;
            stalkVertices = stalks != null && stalks.sharedMesh != null ? stalks.sharedMesh.vertices : null;
            headVertices = heads != null && heads.sharedMesh != null ? heads.sharedMesh.vertices : null;
            built = stalkVertices != null && headVertices != null &&
                stalkVertices.Length == stalkCount * StalkVerts && headVertices.Length == stalkCount * HeadVerts;
            if (!built) Debug.LogError("Wheat strip vertex layout does not match its harvest state.");
            hidden = 0;
        }

        /// <summary>Stock ratio for this strip: 1 = untouched, 0 = fully cut.</summary>
        public void SetRatio(float ratio)
        {
            if (!built) return;
            ratio = Mathf.Clamp01(ratio);
            int targetHidden = Mathf.Clamp(Mathf.FloorToInt((1f - ratio) * stalkCount), 0, stalkCount);

            if (targetHidden < hidden)
            {
                RebuildMeshes();
                hidden = 0;
            }
            if (targetHidden > hidden)
            {
                HideRange(hidden, targetHidden);
                hidden = targetHidden;
            }

            if (bedRenderer != null && bedRenderer.sharedMaterial != null)
                bedRenderer.sharedMaterial.color = Color.Lerp(SoilTint, Color.white, ratio);
        }

        private void HideRange(int from, int to)
        {
            for (int stalk = from; stalk < to; stalk++)
            {
                int stalkBase = stalk * StalkVerts;
                for (int v = 0; v < StalkVerts; v++)
                    stalkVertices[stalkBase + v].y = -10f;
                int headBase = stalk * HeadVerts;
                for (int v = 0; v < HeadVerts; v++)
                    headVertices[headBase + v].y = -10f;
            }
            if (stalkFilter != null && stalkFilter.sharedMesh != null)
                stalkFilter.sharedMesh.SetVertices(stalkVertices);
            if (headFilter != null && headFilter.sharedMesh != null)
                headFilter.sharedMesh.SetVertices(headVertices);
        }

        private void RebuildMeshes()
        {
            var stalkMesh = WheatWorldBuilder.BuildWheatMesh(false, bandIndex, stalkCount, width, depth);
            var headMesh = WheatWorldBuilder.BuildWheatMesh(true, bandIndex, stalkCount, width, depth);
            if (stalkFilter != null)
            {
                var previous = stalkFilter.sharedMesh;
                stalkFilter.sharedMesh = stalkMesh;
                if (previous != null) Destroy(previous);
            }
            if (headFilter != null)
            {
                var previous = headFilter.sharedMesh;
                headFilter.sharedMesh = headMesh;
                if (previous != null) Destroy(previous);
            }
            stalkVertices = stalkMesh.vertices;
            headVertices = headMesh.vertices;
        }
    }
}
