using UnityEngine;

namespace OrchardShift
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WheatPatch : MonoBehaviour
    {
        private MeshRenderer[] fieldRenderers;
        private bool harvested;
        public bool Harvested => harvested;

        public void Configure(MeshRenderer[] renderers, bool alreadyHarvested)
        {
            fieldRenderers = renderers;
            GetComponent<BoxCollider>().isTrigger = true;
            SetVisible(!alreadyHarvested);
        }

        public bool Harvest()
        {
            if (harvested) return false;
            harvested = true;
            SetVisible(false);
            return true;
        }

        public void SetVisible(bool value)
        {
            harvested = !value;
            if (fieldRenderers == null) return;
            foreach (var renderer in fieldRenderers)
                if (renderer != null) renderer.enabled = value;
        }
    }
}
