using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OrchardShift
{
    /// <summary>Planar collision volume (rotated box in XZ, or a circle when IsCircle).</summary>
    public sealed class GaCollider
    {
        public Vector3 Center;
        public Vector2 HalfExtents;
        public float YawRad;
        public float Radius;
        public bool IsCircle;
        public bool Dynamic;
    }

    /// <summary>
    /// First-person controller: pointer-lock mouse look, WASD walk with sprint
    /// and a small jump, terrain following and push-out collision against the
    /// farm buildings. The camera sits 1.66 m above the feet.
    /// </summary>
    public sealed class GaPlayer : MonoBehaviour
    {
        public Camera Cam;
        public float EyeHeight = 1.66f;
        /// <summary>Upgrade multiplier applied to walk/sprint speed.</summary>
        public float SpeedMultiplier = 1f;
        public readonly List<GaCollider> Colliders = new List<GaCollider>();

        private float yaw;
        private float pitch;
        private float targetYaw;
        private float targetPitch;
        private Vector3 velocity;
        private float verticalVelocity;
        private bool grounded = true;
        private Vector3 lastMouse;

        public Vector3 Position => transform.position;

        public Vector3 Forward3D
        {
            get
            {
                float cp = Mathf.Cos(pitch);
                return new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(pitch), Mathf.Cos(yaw) * cp);
            }
        }

        public float HeadingDeg
        {
            get
            {
                // 0 = facing -Z (north), 90 = screen-right when facing north.
                float deg = Mathf.Atan2(-Mathf.Sin(yaw), -Mathf.Cos(yaw)) * Mathf.Rad2Deg;
                return (deg + 360f) % 360f;
            }
        }

        private void Awake()
        {
            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
            Cam = camGo.AddComponent<Camera>();
            Cam.nearClipPlane = 0.16f;
            Cam.farClipPlane = 2400f;
            Cam.fieldOfView = 46.4f;
            Cam.allowHDR = true;
            var cameraData = camGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
        }

        public void Teleport(Vector3 position, float yawRad, float pitchRad)
        {
            transform.position = position;
            yaw = targetYaw = yawRad;
            pitch = targetPitch = pitchRad;
            velocity = Vector3.zero;
            verticalVelocity = 0f;
            grounded = true;
            ApplyRotation();
        }

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            if (Cam != null)
                Cam.transform.localRotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg, 0f, 0f);
        }

        private static float Damp(float current, float target, float lambda, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-lambda * dt));
        }

        public void UpdatePlayer(float dt, bool lookEnabled, bool moveEnabled)
        {
            if (lookEnabled)
            {
                // Axis deltas work under pointer lock (mousePosition freezes there).
                // Default "Mouse X/Y" sensitivity is 0.1, so 0.85 deg per axis unit
                // reproduces the prototype's ~0.085 deg/px feel.
                const float sens = 0.85f * Mathf.Deg2Rad;
                targetYaw += Input.GetAxis("Mouse X") * sens;
                targetPitch += Input.GetAxis("Mouse Y") * sens;
                if (Input.GetKey(KeyCode.LeftArrow)) targetYaw -= 1.7f * dt;
                if (Input.GetKey(KeyCode.RightArrow)) targetYaw += 1.7f * dt;
                if (Input.GetKey(KeyCode.UpArrow)) targetPitch += 1.15f * dt;
                if (Input.GetKey(KeyCode.DownArrow)) targetPitch -= 1.15f * dt;
                targetPitch = Mathf.Clamp(targetPitch, -1.54f, 1.54f);
            }
            else
            {
            }

            yaw = DampAngle(yaw, targetYaw, 40f, dt);
            pitch = Damp(pitch, targetPitch, 40f, dt);
            ApplyRotation();

            var pos = transform.position;
            var forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
            var desired = Vector3.zero;
            if (moveEnabled)
            {
                if (Input.GetKey(KeyCode.W)) desired += forward;
                if (Input.GetKey(KeyCode.S)) desired -= forward;
                if (Input.GetKey(KeyCode.D)) desired += right;
                if (Input.GetKey(KeyCode.A)) desired -= right;
            }
            if (desired.sqrMagnitude > 1f) desired.Normalize();
            float speed = 4.3f * SpeedMultiplier * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 1.7f : 1f);
            var targetVelocity = desired * speed;
            float blend = 1f - Mathf.Exp(-10f * dt);
            velocity.x = Mathf.Lerp(velocity.x, targetVelocity.x, blend);
            velocity.z = Mathf.Lerp(velocity.z, targetVelocity.z, blend);

            pos += velocity * dt;

            float groundY = GaData.TerrainY(pos.x, pos.z);
            if (grounded)
            {
                if (moveEnabled && Input.GetKeyDown(KeyCode.Space))
                {
                    verticalVelocity = 4.6f;
                    grounded = false;
                    pos.y += verticalVelocity * dt;
                }
                else
                {
                    pos.y = Damp(pos.y, groundY, 20f, dt);
                }
            }
            if (!grounded)
            {
                verticalVelocity -= 14f * dt;
                pos.y += verticalVelocity * dt;
                if (pos.y <= groundY)
                {
                    pos.y = groundY;
                    verticalVelocity = 0f;
                    grounded = true;
                }
            }

            pos.x = Mathf.Clamp(pos.x, -105f, 105f);
            pos.z = Mathf.Clamp(pos.z, -105f, 105f);
            pos = ResolveCollisions(pos);
            transform.position = pos;
        }

        private static float DampAngle(float current, float target, float lambda, float dt)
        {
            float diff = Mathf.Repeat(target - current + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
            return current + diff * (1f - Mathf.Exp(-lambda * dt));
        }

        private Vector3 ResolveCollisions(Vector3 pos)
        {
            const float radius = 0.35f;
            foreach (var col in Colliders)
            {
                if (col.IsCircle)
                {
                    float dx = pos.x - col.Center.x;
                    float dz = pos.z - col.Center.z;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    float minDist = col.Radius + radius;
                    if (dist < minDist)
                    {
                        if (dist < 1e-4f)
                        {
                            pos.x = col.Center.x + minDist;
                        }
                        else
                        {
                            pos.x = col.Center.x + dx / dist * minDist;
                            pos.z = col.Center.z + dz / dist * minDist;
                        }
                    }
                }
                else
                {
                    float cos = Mathf.Cos(-col.YawRad);
                    float sin = Mathf.Sin(-col.YawRad);
                    float rx = pos.x - col.Center.x;
                    float rz = pos.z - col.Center.z;
                    float lx = rx * cos + rz * sin;
                    float lz = -rx * sin + rz * cos;
                    float cx = Mathf.Clamp(lx, -col.HalfExtents.x, col.HalfExtents.x);
                    float cz = Mathf.Clamp(lz, -col.HalfExtents.y, col.HalfExtents.y);
                    if (Mathf.Abs(lx - cx) < 1e-6f && Mathf.Abs(lz - cz) < 1e-6f)
                    {
                        // Inside the box: push out along the shallowest axis.
                        float penX = col.HalfExtents.x - Mathf.Abs(lx);
                        float penZ = col.HalfExtents.y - Mathf.Abs(lz);
                        if (penX < penZ) cx = Mathf.Sign(lx == 0f ? 1f : lx) * (col.HalfExtents.x + radius);
                        else cz = Mathf.Sign(lz == 0f ? 1f : lz) * (col.HalfExtents.y + radius);
                        lx = cx; lz = cz;
                    }
                    else
                    {
                        float dx = lx - cx;
                        float dz = lz - cz;
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        if (dist < radius && dist > 1e-6f)
                        {
                            lx = cx + dx / dist * radius;
                            lz = cz + dz / dist * radius;
                        }
                        else
                        {
                            continue;
                        }
                    }
                    float cos2 = Mathf.Cos(col.YawRad);
                    float sin2 = Mathf.Sin(col.YawRad);
                    pos.x = col.Center.x + lx * cos2 + lz * sin2;
                    pos.z = col.Center.z - lx * sin2 + lz * cos2;
                }
            }
            return pos;
        }
    }
}
