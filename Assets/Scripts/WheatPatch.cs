using System;
using UnityEngine;

namespace OrchardShift
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WheatPatch : MonoBehaviour
    {
        private GameObject[] bands = Array.Empty<GameObject>();
        private long totalUnits = 1000000;
        private long remainingUnits = 1000000;
        public bool Harvested => remainingUnits <= 0;
        public long Remaining => remainingUnits;
        public long Total => totalUnits;
        public GameObject[] Bands => bands;

        public void Configure(GameObject[] fieldBands, long total, long remaining)
        {
            bands = fieldBands ?? Array.Empty<GameObject>();
            totalUnits = Math.Max(1, total);
            remainingUnits = Math.Max(0L, Math.Min(totalUnits, remaining));
            UpdateFootprint();
            var collider = GetComponent<BoxCollider>();
            collider.isTrigger = true;
            RefreshBands();
        }

        public long Harvest(long requested)
        {
            if (requested <= 0 || remainingUnits <= 0) return 0;
            long harvested = Math.Min(requested, remainingUnits);
            remainingUnits -= harvested;
            RefreshBands();
            return harvested;
        }

        public bool Harvest() => Harvest(1) > 0;

        public void AddUnits(long amount)
        {
            if (amount <= 0) return;
            totalUnits += amount;
            remainingUnits += amount;
            UpdateFootprint();
            RefreshBands();
        }

        /// <summary>Re-plants missing units without changing the field total.</summary>
        public void Restore(long units)
        {
            if (units <= 0) return;
            remainingUnits = Math.Min(totalUnits, remainingUnits + units);
            RefreshBands();
        }

        public void SetTotal(long total, long remaining)
        {
            totalUnits = Math.Max(1, total);
            remainingUnits = Math.Max(0L, Math.Min(totalUnits, remaining));
            UpdateFootprint();
            RefreshBands();
        }

        public void SetVisible(bool value)
        {
            remainingUnits = value ? totalUnits : 0;
            RefreshBands();
        }

        private void UpdateFootprint()
        {
            // The builder sizes the plot physically (band count grows with the field);
            // the patch itself always stays at unit scale.
            transform.localScale = Vector3.one;
        }

        private void RefreshBands()
        {
            if (bands == null || bands.Length == 0) return;
            int visibleBands = Mathf.CeilToInt((float)remainingUnits / totalUnits * bands.Length);
            for (int i = 0; i < bands.Length; i++)
                if (bands[i] != null && bands[i].activeSelf != (i < visibleBands)) bands[i].SetActive(i < visibleBands);
        }
    }
}
