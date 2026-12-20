using System;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Virtual wheat stock with per-band bookkeeping: each strip depletes where the
    /// player (or combine) actually cuts, standing stalks swap to cut stubble when a
    /// strip runs out, and sowing replants strips from the near edge.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WheatPatch : MonoBehaviour
    {
        private GameObject[] bands = Array.Empty<GameObject>();
        private GameObject[] standing = Array.Empty<GameObject>();
        private GameObject[] stubble = Array.Empty<GameObject>();
        private WheatStrip[] strips = Array.Empty<WheatStrip>();
        private long[] stock = Array.Empty<long>();
        private long totalUnits = 1000000;
        private long remainingUnits = 1000000;
        private float originZ;
        private float bandDepth = 4.5f;

        public bool Harvested => remainingUnits <= 0;
        public long Remaining => remainingUnits;
        public long Total => totalUnits;
        public GameObject[] Bands => bands;

        public void Configure(
            GameObject[] fieldBands,
            GameObject[] standingRoots,
            GameObject[] stubbleRoots,
            WheatStrip[] stripComponents,
            long total,
            long remaining,
            long[] persistedStock)
        {
            bands = fieldBands ?? Array.Empty<GameObject>();
            standing = standingRoots ?? Array.Empty<GameObject>();
            stubble = stubbleRoots ?? Array.Empty<GameObject>();
            strips = stripComponents ?? Array.Empty<WheatStrip>();
            totalUnits = Math.Max(1, total);
            remainingUnits = Math.Max(0L, Math.Min(totalUnits, remaining));

            int count = bands.Length;
            stock = new long[count];
            if (count > 0)
            {
                originZ = bands[0].transform.position.z;
                if (count > 1)
                {
                    bandDepth = Mathf.Abs(bands[1].transform.position.z - originZ);
                    if (bandDepth < .01f) bandDepth = 4.5f;
                }
            }

            long capacity = count > 0 ? (totalUnits + count - 1) / count : 0L;
            if (persistedStock != null && persistedStock.Length == count)
            {
                long sum = 0;
                for (int i = 0; i < count; i++)
                {
                    stock[i] = Math.Max(0L, persistedStock[i]);
                    sum += stock[i];
                }
                if (sum > remainingUnits) DrainFront(sum - remainingUnits);
                else if (sum < remainingUnits) FillBack(remainingUnits - sum, capacity);
            }
            else
            {
                // No usable per-band history (fresh game or field size changed):
                // keep the untouched acreage at the far end, cut strips near the player.
                FillBack(remainingUnits, capacity);
            }

            var collider = GetComponent<BoxCollider>();
            collider.isTrigger = true;
            RefreshVisuals();
        }

        /// <summary>Snapshot for the save file.</summary>
        public long[] GetBandStock() => (long[])stock.Clone();

        /// <summary>Ceiling per-strip capacity so every unit fits into whole strips.</summary>
        private long BandCapacity => stock.Length > 0 ? (totalUnits + stock.Length - 1) / stock.Length : 0L;

        public long Harvest(long requested) => Harvest(requested, Vector3.zero);

        /// <summary>Depletes the strip under <paramref name="worldPoint"/> first, then its neighbours.</summary>
        public long Harvest(long requested, Vector3 worldPoint)
        {
            if (requested <= 0 || remainingUnits <= 0 || stock.Length == 0) return 0;
            long left = Math.Min(requested, remainingUnits);
            long taken = 0;
            int start = IndexFor(worldPoint);
            int count = stock.Length;
            for (int delta = 0; delta < count && left > 0; delta++)
            {
                if (delta == 0)
                {
                    taken += TakeAt(start, ref left);
                    continue;
                }
                int far = start + delta;
                if (far < count) taken += TakeAt(far, ref left);
                if (left > 0)
                {
                    int near = start - delta;
                    if (near >= 0) taken += TakeAt(near, ref left);
                }
            }
            if (taken <= 0) return 0;
            remainingUnits -= taken;
            RefreshVisuals();
            return taken;
        }

        public bool Harvest() => Harvest(1) > 0;

        public void AddUnits(long amount)
        {
            if (amount <= 0) return;
            totalUnits += amount;
            remainingUnits += amount;
            FillBack(amount, BandCapacity);
            RefreshVisuals();
        }

        /// <summary>Re-plants missing units without changing the field total; strips refill from the near edge.</summary>
        public void Restore(long units)
        {
            if (units <= 0) return;
            long capacity = BandCapacity;
            long left = Math.Min(units, Math.Max(0L, totalUnits - remainingUnits));
            long planted = left;
            for (int i = 0; i < stock.Length && left > 0; i++)
            {
                if (stock[i] >= capacity) continue;
                long put = Math.Min(capacity - stock[i], left);
                stock[i] += put;
                left -= put;
            }
            remainingUnits += planted - left;
            RefreshVisuals();
        }

        public void SetTotal(long total, long remaining)
        {
            totalUnits = Math.Max(1, total);
            remainingUnits = Math.Max(0L, Math.Min(totalUnits, remaining));
            Array.Clear(stock, 0, stock.Length);
            FillBack(remainingUnits, BandCapacity);
            RefreshVisuals();
        }

        public void SetVisible(bool value)
        {
            long capacity = BandCapacity;
            long sum = 0;
            for (int i = 0; i < stock.Length; i++)
            {
                stock[i] = value ? capacity : 0;
                sum += stock[i];
            }
            remainingUnits = value ? sum : 0;
            RefreshVisuals();
        }

        private int IndexFor(Vector3 worldPoint)
        {
            if (stock.Length == 0) return 0;
            int index = Mathf.FloorToInt((worldPoint.z - originZ) / bandDepth);
            return Mathf.Clamp(index, 0, stock.Length - 1);
        }

        private long TakeAt(int index, ref long left)
        {
            if (index < 0 || index >= stock.Length || stock[index] <= 0 || left <= 0) return 0;
            long take = Math.Min(stock[index], left);
            stock[index] -= take;
            left -= take;
            return take;
        }

        private void FillBack(long amount, long capacity)
        {
            long left = amount;
            for (int i = stock.Length - 1; i >= 0 && left > 0; i--)
            {
                long put = Math.Min(Math.Max(0L, capacity - stock[i]), left);
                stock[i] += put;
                left -= put;
            }
        }

        private void DrainFront(long amount)
        {
            long left = amount;
            for (int i = 0; i < stock.Length && left > 0; i--)
            {
                long take = Math.Min(stock[i], left);
                stock[i] -= take;
                left -= take;
            }
        }

        private void RefreshVisuals()
        {
            long capacity = BandCapacity;
            for (int i = 0; i < stock.Length; i++)
            {
                bool growing = stock[i] > 0;
                var full = i < standing.Length ? standing[i] : null;
                if (full != null && full.activeSelf != growing) full.SetActive(growing);
                var cut = i < stubble.Length ? stubble[i] : null;
                if (cut != null && cut.activeSelf == growing) cut.SetActive(!growing);
                if (i < strips.Length && strips[i] != null)
                    strips[i].SetRatio(capacity > 0 ? (float)stock[i] / capacity : 0f);
            }
        }
    }
}
