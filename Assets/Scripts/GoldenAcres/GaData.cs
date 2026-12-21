using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>Deterministic LCG matching the farm_html prototype's random().</summary>
    public sealed class GaRandom
    {
        private uint seed;

        public GaRandom(uint seedValue)
        {
            seed = seedValue;
        }

        public double Next()
        {
            seed = seed * 1664525u + 1013904223u;
            return seed / 4294967296.0;
        }

        public float Range(float min, float max) => min + (max - min) * (float)Next();
        public int Int(int maxExclusive) => (int)(Next() * maxExclusive);
    }

    public enum GaLandmark
    {
        House,
        Windmill,
        Barn,
        Silo,
        Tractor,
        Orchard,
        Hay,
        Gate,
        Trough,
        Shed,
        Balloon,
        Wheat,
        Combine
    }

    public sealed class GaLandmarkInfo
    {
        public GaLandmark Id;
        public string Name;
        public string Kind;
        public float X;
        public float Z;
        public string Description;
        public string Action;
        public string Alternate;
    }

    /// <summary>World layout ported one-to-one from farm_html/src/farm/data.ts.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GaData
    {
        // The 512 m × 512 m wheat field: 256×256 tiles of 2×2 m, 64 ears each —
        // 4,194,304 procedural plants (port of farm_html/src/farm/data.ts).
        public const int FieldSeed = 20260814;
        public const int CropColumns = 256;
        public const int CropRows = 256;
        public const int CropTotal = CropColumns * CropRows;
        public const float TileSize = 2f;
        public const int PlantsPerTileSide = 8;
        public const int StalksPerTile = PlantsPerTileSide * PlantsPerTileSide;
        public const int WheatTotal = CropTotal * StalksPerTile;
        public const float PlantSpacing = TileSize / PlantsPerTileSide;
        public const int PlantColumns = CropColumns * PlantsPerTileSide;
        public const float FieldWidth = CropColumns * TileSize;
        public const float FieldBack = 3f;
        public const float FieldFront = FieldBack + CropRows * TileSize;
        public const float FieldLeftEdge = -18.75f;
        public const float FieldEdgeShift = 34.3f;
        public const float FieldBendLength = 30f;
        public const float FieldBendPower = 1.05f;
        public const float ChunkSizeM = 8f;
        public const int ChunkColumns = 64;

        public static float FieldLeft(float z)
        {
            float t = Mathf.Clamp((z - FieldBack) / FieldBendLength, 0f, 1f);
            return FieldLeftEdge + FieldEdgeShift * Mathf.Pow(t, FieldBendPower);
        }

        public static float FieldRight(float z) => FieldLeft(z) + FieldWidth;

        /// <summary>Field coordinates: u across [0,1], v along [0,1] (port of fieldPoint).</summary>
        public static Vector2 FieldPoint(float u, float v)
        {
            float z = FieldBack + v * (FieldFront - FieldBack);
            return new Vector2(FieldLeft(z) + u * FieldWidth, z);
        }

        /// <summary>Tile index at a world point, or -1 outside the field (port of cropAt).</summary>
        public static int CropAt(float x, float z)
        {
            float left = FieldLeft(z);
            if (float.IsNaN(x) || float.IsNaN(z) || z < FieldBack || z >= FieldFront || x < left || x >= left + FieldWidth) return -1;
            return Mathf.FloorToInt((z - FieldBack) / TileSize) * CropColumns
                 + Mathf.FloorToInt((x - left) / TileSize);
        }

        /// <summary>World centre (x, z) of a tile (port of cropCenter).</summary>
        public static Vector2 CropCenter(int index)
        {
            float z = FieldBack + ((Mathf.FloorToInt(index / (float)CropColumns) + 0.5f) / CropRows) * (FieldFront - FieldBack);
            float left = FieldLeft(z);
            return new Vector2(left + ((index % CropColumns) + 0.5f) * TileSize, z);
        }

        /// <summary>Deterministic per-plant hash in [0, 1) (port of plantNoise).</summary>
        public static float PlantNoise(int index, int salt = 0)
        {
            unchecked
            {
                int n = (int)((uint)(index + FieldSeed + salt) * 1664525u) + 1013904223;
                n ^= (int)((uint)n >> 16);
                n = (int)((uint)n * 2246822519u);
                uint r = (uint)(n ^ (int)((uint)n >> 13));
                return r / 4294967296f;
            }
        }

        /// <summary>World (x, z) of a plant column/row (port of plantPosition).</summary>
        public static Vector2 PlantPosition(int column, int row)
        {
            int index = row * PlantColumns + column;
            float z = FieldBack + (row + 0.17f + PlantNoise(index, 19) * 0.66f) * PlantSpacing;
            float x = FieldLeft(z) + (column + 0.17f + PlantNoise(index, 73) * 0.66f) * PlantSpacing;
            return new Vector2(x, z);
        }

        /// <summary>Flat over the wheat field, rolling hills elsewhere (port of terrainY).</summary>
        public static float TerrainY(float x, float z)
        {
            if (z >= FieldBack - 1f && z <= FieldFront + 4f && x >= FieldLeft(z) - 5f && x <= FieldRight(z) + 5f) return 0f;
            float radius = Mathf.Max(Mathf.Abs(x) - 24f, -z - 21f, z - 37f, 0f);
            float weight = Mathf.Min(1f, radius / 19f);
            return weight * (2.0f + 1.55f * Mathf.Sin(x * 0.075f + z * 0.07f) + 1.55f * Mathf.Cos(z * 0.115f - x * 0.055f));
        }

        public static readonly GaLandmarkInfo[] Landmarks =
        {
            new GaLandmarkInfo { Id = GaLandmark.House, Name = "Farmhouse", Kind = "HOMESTEAD", X = -12.8f, Z = -11.4f, Description = "The heart of Golden Acres. The porch looks out over the fields, and the windows are warm when the sun goes down.", Action = "Turn off the lights", Alternate = "Turn on the lights" },
            new GaLandmarkInfo { Id = GaLandmark.Windmill, Name = "Windmill", Kind = "FARM LANDMARK", X = -2.65f, Z = -12.5f, Description = "This old wind pump has kept water flowing on the farm for generations. On a breezy day, the wheel hardly rests.", Action = "Stop the wheel", Alternate = "Start the wheel" },
            new GaLandmarkInfo { Id = GaLandmark.Barn, Name = "Red Barn", Kind = "FARM LANDMARK", X = 7.65f, Z = -10.7f, Description = "Built from red-painted pine, the barn keeps the tools dry and the hay sweet. Open the doors to peek inside.", Action = "Open the doors", Alternate = "Close the doors" },
            new GaLandmarkInfo { Id = GaLandmark.Silo, Name = "Grain Silo", Kind = "GRAIN STORAGE", X = 14.45f, Z = -13.55f, Description = "The tall, ribbed silo keeps the wheat dry. Your harvested ears are counted here as you work.", Action = "Check the grain", Alternate = "" },
            new GaLandmarkInfo { Id = GaLandmark.Tractor, Name = "Tractor", Kind = "FARM EQUIPMENT", X = 14.8f, Z = -3.95f, Description = "A reliable old green tractor. Give it a start and watch it take a slow drive around the barnyard.", Action = "Start the tractor", Alternate = "Park the tractor" },
            new GaLandmarkInfo { Id = GaLandmark.Orchard, Name = "Old Orchard", Kind = "FARM LANDMARK", X = -17.35f, Z = 1.15f, Description = "Cool shade and the scent of ripe apples. Give the old tree a gentle shake and see what falls.", Action = "Shake the tree", Alternate = "" },
            new GaLandmarkInfo { Id = GaLandmark.Hay, Name = "Hay Bales", Kind = "FARM SUPPLIES", X = 17.2f, Z = -7.6f, Description = "Freshly baled hay, drying in the evening sun. Turn a bale to see the spiral left by the baler.", Action = "Roll a bale", Alternate = "" },
            new GaLandmarkInfo { Id = GaLandmark.Gate, Name = "Farm Gate", Kind = "PASTURE", X = -13.2f, Z = -5.95f, Description = "The wooden gate marks the way from the homestead into the pasture.", Action = "Open the gate", Alternate = "Close the gate" },
            new GaLandmarkInfo { Id = GaLandmark.Trough, Name = "Water Trough", Kind = "PASTURE", X = -7.75f, Z = -6.25f, Description = "Clean water from the wind pump collects here. Touch the surface to send ripples across it.", Action = "Take a drink", Alternate = "" },
            new GaLandmarkInfo { Id = GaLandmark.Shed, Name = "Tool Shed", Kind = "WORKSHOP", X = 23.1f, Z = -9.95f, Description = "A quiet little workshop at the edge of the farmyard, filled with hand tools and spare parts. The workbench here can improve your gear.", Action = "Light the lantern", Alternate = "Dim the lantern" },
            new GaLandmarkInfo { Id = GaLandmark.Balloon, Name = "Valley Balloon", Kind = "VALLEY LANDMARK", X = 27.6f, Z = -48.1f, Description = "The evening balloon drifts above the valley on the same breeze that turns the windmill.", Action = "Wave to the balloon", Alternate = "" },
            new GaLandmarkInfo { Id = GaLandmark.Wheat, Name = "Wheat Field", Kind = "HARVEST", X = 4.5f, Z = 9.3f, Description = "The wheat is golden and ready to pick. Walk up and gather ears one by one with your sickle.", Action = "Gather an ear", Alternate = "" },
            new GaLandmarkInfo { Id = GaLandmark.Combine, Name = "Combine Harvester", Kind = "FARM EQUIPMENT", X = 28.5f, Z = -13f, Description = "A big red combine that swallows whole rows of wheat. Buy it at the workbench and drive it through the field — the header does the rest.", Action = "Drive the combine", Alternate = "" },
        };

        public static readonly GaLandmark[] Markers = { GaLandmark.House, GaLandmark.Windmill, GaLandmark.Barn, GaLandmark.Wheat };

        private static readonly Dictionary<GaLandmark, GaLandmarkInfo> ById = BuildIndex();

        private static Dictionary<GaLandmark, GaLandmarkInfo> BuildIndex()
        {
            var map = new Dictionary<GaLandmark, GaLandmarkInfo>();
            foreach (var info in Landmarks) map[info.Id] = info;
            return map;
        }

        public static GaLandmarkInfo Info(GaLandmark id) => ById[id];
    }
}
