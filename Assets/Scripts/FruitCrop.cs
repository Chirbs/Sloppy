using UnityEngine;

namespace OrchardShift
{
    [RequireComponent(typeof(Collider))]
    public sealed class FruitCrop : MonoBehaviour
    {
        [SerializeField] private string cropName = "Яблоко";
        [SerializeField] private int sellValue = 3;
        private bool harvested;

        public string CropName => cropName;
        public int SellValue => sellValue;
        public bool IsHarvested => harvested;

        public void Configure(string displayName, int value)
        {
            cropName = displayName;
            sellValue = value;
            var collider = GetComponent<Collider>();
            collider.isTrigger = true;
        }

        public bool Harvest()
        {
            if (harvested) return false;
            harvested = true;
            gameObject.SetActive(false);
            return true;
        }

        public void Regrow()
        {
            harvested = false;
            gameObject.SetActive(true);
        }
    }
}
