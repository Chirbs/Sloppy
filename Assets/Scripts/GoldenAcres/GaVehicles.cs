using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    public sealed class GaCombine
    {
        public GameObject Root;
        public GameObject Reel;
        public List<GaWheel> Wheels = new List<GaWheel>();
    }

    /// <summary>Buyable machinery built from the same primitive builders as
    /// the tractor (front of every vehicle faces local -X).</summary>
    public static class GaVehicles
    {
        /// <summary>Red combine harvester with a spinning header reel, parked
        /// east of the shed. Driven by GaGame once purchased.</summary>
        public static GaCombine MakeCombine(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Combine);
            float groundY = GaData.TerrainY(info.X, info.Z);
            var root = GaGeo.Group(scene, "Combine", info.X, groundY, info.Z);
            root.transform.rotation = Quaternion.Euler(0f, 38f, 0f);
            var body = GaGeo.Group(root.transform, "Body");
            var bt = body.transform;

            var red = GaStructures.PlainLit("#a83226");
            var redDark = GaStructures.PlainLit("#7e241b");

            // Main hull and grain tank.
            GaGeo.Box(bt, red, 5.4f, 1.5f, 2.3f, 0.2f, 1.85f, 0f);
            GaGeo.Box(bt, redDark, 5.6f, 0.35f, 2.4f, 0.2f, 1.05f, 0f);
            GaGeo.Box(bt, red, 3.6f, 0.75f, 2.05f, 0.7f, 2.95f, 0f);
            GaGeo.Box(bt, redDark, 3.7f, 0.1f, 2.15f, 0.7f, 3.36f, 0f);

            // Cab: glass band with pillars and roof.
            GaGeo.Box(bt, red, 1.5f, 0.5f, 2.1f, -2.05f, 2.15f, 0f);
            GaGeo.Box(bt, m.Glass, 1.35f, 1.05f, 1.95f, -2.0f, 2.95f, 0f);
            GaGeo.Box(bt, red, 1.5f, 0.14f, 2.1f, -2.0f, 3.55f, 0f);
            foreach (float px in new[] { -2.62f, -1.38f })
            foreach (float pz in new[] { -0.94f, 0.94f })
                GaGeo.Box(bt, redDark, 0.09f, 1.05f, 0.09f, px, 2.95f, pz);
            foreach (float side in new[] { -1f, 1f })
                GaGeo.Box(bt, m.Lamp, 0.08f, 0.12f, 0.3f, -2.78f, 2.05f, side * 0.75f);

            // Feeder house sloping down to the header.
            var feeder = GaGeo.Box(bt, red, 1.5f, 0.8f, 1.5f, -3.15f, 0.95f, 0f);
            feeder.transform.rotation = Quaternion.Euler(0f, 0f, 18f);

            // Header platform with cutter bar and side panels.
            GaGeo.Box(bt, m.Metal, 1.0f, 0.22f, 4.4f, -3.9f, 0.42f, 0f);
            GaGeo.Box(bt, redDark, 0.18f, 0.5f, 4.4f, -4.35f, 0.62f, 0f);
            foreach (float side in new[] { -1f, 1f })
                GaGeo.Box(bt, red, 1.0f, 0.55f, 0.08f, -3.9f, 0.7f, side * 2.2f);

            // Reel: rotating group with six bats across the header.
            var reel = GaGeo.Group(bt, "Reel", -4.05f, 1.05f, 0f);
            var reelAxle = GaGeo.Cylinder(reel.transform, m.Metal, 0.05f, 0.05f, 4.3f, 0f, 0f, 0f, 10);
            reelAxle.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                var bat = GaGeo.Group(reel.transform, "Bat");
                bat.transform.rotation = Quaternion.Euler(0f, 0f, i * 60f);
                GaGeo.Box(bat.transform, m.Yellow, 0.05f, 0.20f, 4.3f, 0.42f, 0f, 0f);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var disc = GaGeo.Cylinder(reel.transform, redDark, 0.48f, 0.48f, 0.05f, 0f, 0f, side * 2.12f, 18);
                disc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // Unloading auger folded along the top, exhaust stack, cab ladder.
            var auger = GaGeo.Cylinder(bt, redDark, 0.11f, 0.11f, 3.4f, 1.1f, 3.5f, -1.2f, 10);
            auger.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            GaGeo.Cylinder(bt, m.Dark, 0.06f, 0.07f, 1.1f, 1.9f, 3.6f, 0.7f, 8);
            for (int k = 0; k < 3; k++)
                GaGeo.Box(bt, m.Metal, 0.34f, 0.05f, 0.5f, -1.7f, 0.7f + k * 0.55f, -1.28f);
            GaGeo.Box(bt, m.Metal, 0.05f, 1.7f, 0.05f, -1.85f, 1.45f, -1.5f);
            GaGeo.Box(bt, m.Metal, 0.05f, 1.7f, 0.05f, -1.55f, 1.45f, -1.5f);

            // Rear lights.
            foreach (float side in new[] { -1f, 1f })
                GaGeo.Box(bt, GaStructures.PlainLit("#7e1d12"), 0.08f, 0.12f, 0.3f, 2.82f, 1.9f, side * 0.85f);

            var combine = new GaCombine { Root = root, Reel = reel };
            foreach (bool back in new[] { false, true })
            foreach (float side in new[] { -1f, 1f })
            {
                float r = back ? 0.52f : 0.85f;
                float wide = back ? 0.34f : 0.5f;
                var tire = GaGeo.Group(root.transform, "Wheel", back ? 2.0f : -1.7f, r, side * (back ? 1.05f : 1.18f));
                var wt = tire.transform;
                var tireBody = GaGeo.Cylinder(wt, m.Tire, r - 0.04f, r - 0.04f, wide, 0f, 0f, 0f, 24);
                tireBody.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var hub = GaGeo.Cylinder(wt, redDark, r * 0.5f, r * 0.5f, wide * 1.06f, 0f, 0f, 0f, 18);
                hub.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                combine.Wheels.Add(new GaWheel { Group = tire, Radius = r });
            }
            return combine;
        }
    }
}
