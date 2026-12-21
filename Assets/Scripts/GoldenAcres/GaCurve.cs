using System;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Centripetal Catmull-Rom curve ported from three.js CatmullRomCurve3,
    /// with arc-length parameterisation (getPointAt / getTangentAt).
    /// </summary>
    public sealed class GaCatmullRom
    {
        private readonly Vector3[] points;
        private readonly bool closed;
        private float[] lengths;
        private float totalLength;

        public GaCatmullRom(Vector3[] curvePoints, bool isClosed = false)
        {
            points = curvePoints;
            closed = isClosed;
        }

        public float Length
        {
            get
            {
                EnsureLengths();
                return totalLength;
            }
        }

        public Vector3 GetPoint(float t)
        {
            var pts = points;
            int l = pts.Length;
            float p = (l - (closed ? 0 : 1)) * t;
            int intPoint = Mathf.FloorToInt(p);
            float weight = p - intPoint;

            if (closed)
            {
                intPoint += intPoint > 0 ? 0 : (Mathf.FloorToInt(Mathf.Abs(intPoint) / (float)l) + 1) * l;
            }
            else if (weight == 0f && intPoint == l - 1)
            {
                intPoint = l - 2;
                weight = 1f;
            }

            Vector3 p0, p1, p2, p3;
            if (closed || intPoint > 0)
            {
                p0 = pts[(intPoint - 1) % l];
            }
            else
            {
                p0 = pts[0] * 2f - pts[1];
            }
            p1 = pts[intPoint % l];
            p2 = pts[(intPoint + 1) % l];
            if (closed || intPoint < l - 2)
            {
                p3 = pts[(intPoint + 2) % l];
            }
            else
            {
                p3 = pts[l - 1] * 2f - pts[l - 2];
            }

            // Centripetal (alpha = 0.25) Barry-Goldman formulation, as in three.js.
            float dt0 = Vector3.Distance(p0, p1);
            float dt1 = Vector3.Distance(p1, p2);
            float dt2 = Vector3.Distance(p2, p3);
            if (dt1 < 1e-4f) dt1 = 1e-4f;
            if (dt0 < 1e-4f) dt0 = 1e-4f;
            if (dt2 < 1e-4f) dt2 = 1e-4f;
            dt0 = Mathf.Pow(dt0, 0.25f);
            dt1 = Mathf.Pow(dt1, 0.25f);
            dt2 = Mathf.Pow(dt2, 0.25f);

            float t0 = 0f;
            float t1 = dt0;
            float t2 = dt0 + dt1;
            float t3 = dt0 + dt1 + dt2;
            float tt = t1 + weight * dt1;

            Vector3 a1 = (t1 - tt) / (t1 - t0) * p0 + (tt - t0) / (t1 - t0) * p1;
            Vector3 a2 = (t2 - tt) / (t2 - t1) * p1 + (tt - t1) / (t2 - t1) * p2;
            Vector3 a3 = (t3 - tt) / (t3 - t2) * p2 + (tt - t2) / (t3 - t2) * p3;
            Vector3 b1 = (t2 - tt) / (t2 - t0) * a1 + (tt - t0) / (t2 - t0) * a2;
            Vector3 b2 = (t3 - tt) / (t3 - t1) * a2 + (tt - t1) / (t3 - t1) * a3;
            return (t2 - tt) / (t2 - t1) * b1 + (tt - t1) / (t2 - t1) * b2;
        }

        private void EnsureLengths()
        {
            if (lengths != null) return;
            const int divisions = 200;
            lengths = new float[divisions + 1];
            Vector3 previous = GetPoint(0f);
            totalLength = 0f;
            for (int i = 1; i <= divisions; i++)
            {
                Vector3 point = GetPoint(i / (float)divisions);
                totalLength += Vector3.Distance(previous, point);
                lengths[i] = totalLength;
                previous = point;
            }
        }

        private float GetUtoT(float u)
        {
            EnsureLengths();
            float target = u * totalLength;
            int low = 0;
            int high = lengths.Length - 1;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (lengths[mid] < target) low = mid + 1;
                else high = mid;
            }
            int index = low;
            if (index <= 0) return 0f;
            float segment = lengths[index] - lengths[index - 1];
            float t = (index - 1) / (float)(lengths.Length - 1);
            if (segment > 1e-9f)
            {
                t += (target - lengths[index - 1]) / segment / (lengths.Length - 1);
            }
            return Mathf.Clamp01(t);
        }

        public Vector3 GetPointAt(float u)
        {
            return GetPoint(GetUtoT(Mathf.Clamp01(u)));
        }

        public Vector3 GetTangentAt(float u)
        {
            float t = GetUtoT(Mathf.Clamp01(u));
            const float delta = 0.0001f;
            float t1 = Mathf.Max(0f, t - delta);
            float t2 = Mathf.Min(1f, t + delta);
            Vector3 tangent = GetPoint(t2) - GetPoint(t1);
            return tangent.sqrMagnitude > 1e-12f ? tangent.normalized : Vector3.forward;
        }
    }
}
