using System;

namespace OrchardShift
{
    /// <summary>Central balance tables for the three-hour progression curve.</summary>
    public static class GameBalance
    {
        // ---- Hand tool: heads cut per press (level 0..8) ----
        public static readonly long[] ToolYield = { 1, 4, 12, 40, 130, 450, 1500, 5000, 16000 };
        public static readonly long[] ToolCost = { 12, 40, 130, 420, 1350, 4300, 13800, 44000 };
        public const int ToolMax = 8;

        // ---- Cart / sack: carry capacity (level 0..7) ----
        public static readonly long[] CartCapacity = { 12, 60, 300, 1500, 7500, 37500, 187500, 937500 };
        public static readonly long[] CartCost = { 40, 140, 490, 1700, 6000, 21000, 73500 };
        public const int CartMax = 7;

        // ---- Thresher: grain per second (auto) + burst per press = 10x ----
        public static readonly long[] ThreshRate = { 2, 15, 110, 850, 6500, 50000, 380000, 2900000 };
        public static readonly long[] ThreshCost = { 60, 210, 740, 2600, 9000, 31500, 110000 };
        public const int ThreshMax = 7;

        // ---- Cleaner: grain per second (auto) + burst per press = 10x ----
        public static readonly long[] CleanRate = { 3, 20, 140, 1000, 7000, 50000, 350000, 2500000 };
        public static readonly long[] CleanCost = { 100, 350, 1230, 4300, 15000, 52500, 184000 };
        public const int CleanMax = 7;

        public static int QualityFor(int cleanerLevel) => Math.Min(99, 72 + cleanerLevel * 6);

        // ---- Combine harvester (levels 1..6; 0 = not owned) ----
        public static readonly long[] CombineBuyCost = { 1500, 6000, 24000, 96000, 384000, 1536000 };
        public const int CombineMax = 6;
        public static long CombineHarvestRate(int level) => level <= 0 ? 0 : 4500L << (level - 1);
        public static long CombineBunker(int level) => level <= 0 ? 0 : 120000L << (level - 1);

        // ---- Field expansions: +1M units each, more strips, longer field ----
        public static readonly long[] FieldCost = { 800, 3200, 12800, 51200 };
        public const int FieldMax = 3;
        public const long ExpansionUnits = 1000000;
        public const long StarterUnits = 1000000;

        /// <summary>Seed price: half a coin per missing head.</summary>
        public static long SowCost(long missing) => Math.Max(1L, missing / 2L);

        // ---- Contracts (main line, then endless free market) ----
        public static readonly string[] ContractNames =
            { "Пробная поставка", "Заказ мельницы", "Пекарский контракт", "Мельничный кооператив", "Региональный элеватор", "Экспортная партия" };
        public static readonly long[] ContractTargets = { 25, 250, 2500, 25000, 250000, 1000000 };
        public static readonly int[] ContractGrades = { 65, 70, 76, 82, 88, 94 };
        public static readonly long[] ContractBonuses = { 100, 750, 6000, 50000, 400000, 3500000 };
        public const int MainContracts = 6;

        public static bool IsMainContract(int index) => index < MainContracts;

        public static long ContractTarget(int index)
        {
            if (index < MainContracts) return ContractTargets[index];
            int step = Math.Min(index - MainContracts, 4);
            return 100000L * (1L << step);
        }

        public static long ContractBonus(int index)
        {
            if (index < MainContracts) return ContractBonuses[index];
            return ContractTarget(index) * 3L;
        }

        public static int ContractGrade(int index) => index < MainContracts ? ContractGrades[index] : 90;

        public static string ContractName(int index) =>
            index < MainContracts ? ContractNames[index] : "Свободный рынок · партия " + (index - MainContracts + 1);

        // ---- Sale price ----
        public static long Payment(long quantity, int quality) =>
            Math.Max(0L, (long)(quantity * (1.0 + quality / 25.0)));

        public const long CoinCap = long.MaxValue / 4;
    }
}
