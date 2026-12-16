using System;
using UnityEngine;
#if ENABLE_PICO_XR_SDK
using ByteDance.PICO.XR;
#endif

namespace Spacefly
{
    /// <summary>
    /// Reads PICO OS 6 hand joints directly (no controllers), derives a
    /// handlebar-style steering vector and pinch gesture, and draws a light
    /// constellation hand plus an optional menu pointer.
    /// </summary>
    public sealed class SpaceflyHands : MonoBehaviour
    {
        public sealed class HandState
        {
            public bool IsLeft;
            public bool Tracked;
            public bool WasTracked;
            public float LastSeenTime;
            public bool NeedsNeutral;
            public bool HasCalibrationSample;
            public Vector3 CalibrationSample;
            public bool PinchHeld;
            public bool PinchStarted;
            public bool PinchEnded;
            public bool PinchBlocked;
            public float PinchStrength;
            public float PinchDistance;
            public bool AimValid;
            public Vector3 Palm;
            public Vector3 Wrist;
            public Vector3 IndexTip;
            public Vector3 ThumbTip;
            public Vector3 IndexProximal;
            public Vector3 IndexDistal;
            public Vector3 MiddleTip;
            public Quaternion PalmRotation;
            public Vector3 AimPosition;
            public Quaternion AimRotation;
            public Color Color;
            public readonly Vector3[] Joints = new Vector3[26];
            public readonly float[] JointRadii = new float[26];
#if ENABLE_PICO_XR_SDK
            public HandJointLocations JointLocations;
            public HandAimState AimState;
#endif
        }

        private sealed class HandVisual
        {
            public Transform Root;
            public Transform[] Joints;
            public LineRenderer[] Bones;
            public LineRenderer Pointer;
            public Material JointMaterial;
            public Material LineMaterial;
            public Material PointerMaterial;
            public bool Visible;
        }

        public readonly HandState Left = new HandState { IsLeft = true, Color = SpaceflyStyle.HandLeft };
        public readonly HandState Right = new HandState { IsLeft = false, Color = SpaceflyStyle.HandRight };

        public bool RealTracked
        {
            get { return Left.Tracked || Right.Tracked; }
        }

        public bool BothTracked
        {
            get { return Left.Tracked && Right.Tracked; }
        }

        public bool Simulated { get; private set; }
        public bool PinchHeld { get; private set; }
        public bool PinchStarted { get; private set; }
        public Vector2 Steer { get; private set; }
        public float LastRealTrackTime { get; private set; }
        public bool Calibrated { get; private set; }

        private Camera cam;
        private Transform trackingRoot;
        private Mesh sphereMesh;
        private HandVisual leftVisual;
        private HandVisual rightVisual;

        private bool hasLeftNeutral;
        private bool hasRightNeutral;
        private Vector3 leftNeutral;
        private Vector3 rightNeutral;
        private float leftStableTime;
        private float rightStableTime;
        private bool calibrationFrozen;

        private bool simRequested;
        private Vector2 simSteer;
        private bool simPinch;
        private bool simPrevPinch;
        private bool simPinchStarted;
        private bool simPinchEnded;
        private bool nativeWarningLogged;

        private const int JointPalm = 0;
        private const int JointWrist = 1;
        private const int JointThumbTip = 5;
        private const int JointIndexProximal = 7;
        private const int JointIndexDistal = 9;
        private const int JointIndexTip = 10;
        private const int JointMiddleTip = 15;

        private static readonly int[] BoneFrom =
        {
            1, 2, 3, 4,
            1, 6, 7, 8, 9,
            1, 11, 12, 13, 14,
            1, 16, 17, 18, 19,
            1, 21, 22, 23, 24
        };

        private static readonly int[] BoneTo =
        {
            2, 3, 4, 5,
            6, 7, 8, 9, 10,
            11, 12, 13, 14, 15,
            16, 17, 18, 19, 20,
            21, 22, 23, 24, 25
        };

        public void Initialize(Camera camera, Transform handTrackingRoot)
        {
            cam = camera;
            trackingRoot = handTrackingRoot;
            sphereMesh = BuildSphereMesh(8, 6, 1f);
            leftVisual = BuildVisual(Left, "Left Hand Visual");
            rightVisual = BuildVisual(Right, "Right Hand Visual");
            Recalibrate();
        }

        /// <summary>Drop the neutral pose and wait for the next stable hand pose.</summary>
        public void Recalibrate()
        {
            hasLeftNeutral = false;
            hasRightNeutral = false;
            leftStableTime = 0f;
            rightStableTime = 0f;
            Left.NeedsNeutral = false;
            Right.NeedsNeutral = false;
            Left.HasCalibrationSample = false;
            Right.HasCalibrationSample = false;
            calibrationFrozen = false;
            Calibrated = false;
            Steer = Vector2.zero;
        }

        /// <summary>
        /// Hold calibration during the launch/resume countdown so the neutral
        /// pose is captured once the player has raised their hands to fly.
        /// </summary>
        public void BeginCountdownCalibration()
        {
            Recalibrate();
            calibrationFrozen = true;
        }

        /// <summary>Capture the handlebar pose now that the countdown has ended.</summary>
        public void EndCountdownCalibration()
        {
            calibrationFrozen = false;
            Recalibrate();
        }

        /// <summary>
        /// Editor preview fallback. It is ignored whenever real PICO hand data
        /// is available, so device play stays hands-only.
        /// </summary>
        public void Simulate(Vector2 steer, bool pinch)
        {
            simRequested = true;
            simSteer = steer;
            simPinch = pinch;
        }

        public void Tick(float dt, float time)
        {
            ReadRealHand(Left, time);
            ReadRealHand(Right, time);

            bool realTracked = RealTracked;
            if (realTracked) LastRealTrackTime = time;
            Simulated = simRequested && !realTracked;

            if (Simulated)
            {
                simPinchStarted = simPinch && !simPrevPinch;
                simPinchEnded = !simPinch && simPrevPinch;
                simPrevPinch = simPinch;
                PinchHeld = simPinch;
                PinchStarted = simPinchStarted;
                simRequested = false;
                UpdateSteer(dt, simSteer);
                UpdateVisual(leftVisual, Left, false);
                UpdateVisual(rightVisual, Right, false);
                return;
            }

            simPrevPinch = false;
            simPinchStarted = false;
            simPinchEnded = false;
            simRequested = false;

            PinchHeld = Left.PinchHeld || Right.PinchHeld;
            PinchStarted = Left.PinchStarted || Right.PinchStarted;
            UpdateSteer(dt, Vector2.zero);
            UpdateVisual(leftVisual, Left, true);
            UpdateVisual(rightVisual, Right, true);
        }

        public void SetPointer(HandState hand, bool visible, bool bright, float length)
        {
            HandVisual visual = hand == Left ? leftVisual : rightVisual;
            if (visual == null || visual.Pointer == null) return;
            bool show = visible && hand.Tracked && !Simulated;
            visual.Pointer.enabled = show;
            if (!show) return;

            Vector3 origin = hand.AimPosition;
            Vector3 dir = hand.AimRotation * Vector3.forward;
            if (dir.sqrMagnitude < 0.001f) dir = cam.transform.forward;
            dir.Normalize();
            visual.Pointer.SetPosition(0, origin);
            visual.Pointer.SetPosition(1, origin + dir * length);
            float alpha = bright ? 0.95f : 0.42f;
            Color c = Color.Lerp(hand.Color, Color.white, bright ? 0.5f : 0f);
            visual.PointerMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(c, alpha));
            visual.PointerMaterial.SetFloat("_Intensity", bright ? 2.2f : 1.1f);
        }

        private void ReadRealHand(HandState hand, float time)
        {
            bool wasTracked = hand.Tracked;
            bool ok = false;
#if ENABLE_PICO_XR_SDK
            if (trackingRoot != null)
            {
                HandType type = hand.IsLeft ? HandType.HandLeft : HandType.HandRight;
                try
                {
                    ok = PXR_HandTracking.GetJointLocations(type, ref hand.JointLocations);
                    if (ok && (hand.JointLocations.isActive == 0 || hand.JointLocations.jointLocations == null
                        || hand.JointLocations.jointLocations.Length < 26))
                    {
                        ok = false;
                    }
                    if (ok)
                    {
                        bool aimOk = PXR_HandTracking.GetAimState(type, ref hand.AimState);
                        HandAimStatus requiredAim = HandAimStatus.AimComputed | HandAimStatus.AimRayValid;
                        if (aimOk && (hand.AimState.aimStatus & requiredAim) == requiredAim)
                        {
                            hand.AimValid = true;
                            hand.AimPosition = trackingRoot.TransformPoint(hand.AimState.aimRayPose.Position.ToVector3());
                            hand.AimRotation = trackingRoot.rotation * hand.AimState.aimRayPose.Orientation.ToQuat();
                        }
                        else
                        {
                            hand.AimValid = false;
                        }
                    }
                }
                catch (Exception ex)
                {
                    ok = false;
                    if (!nativeWarningLogged)
                    {
                        nativeWarningLogged = true;
                        Debug.LogWarning("[Spacefly] PICO hand tracking unavailable: " + ex.Message);
                    }
                }
            }
#endif
            hand.WasTracked = wasTracked;
            if (!ok)
            {
                hand.Tracked = false;
                hand.PinchHeld = false;
                hand.PinchStarted = false;
                hand.PinchEnded = false;
                hand.PinchBlocked = true;
                hand.PinchStrength = 0f;
                hand.AimValid = false;
                return;
            }

#if !ENABLE_PICO_XR_SDK
            return;
#else
            hand.Tracked = true;
            float previousSeen = hand.LastSeenTime;
            hand.LastSeenTime = time;
            if (!wasTracked && time - previousSeen > 0.35f) hand.NeedsNeutral = true;

            for (int i = 0; i < 26; i++)
            {
                hand.Joints[i] = trackingRoot.TransformPoint(hand.JointLocations.jointLocations[i].pose.Position.ToVector3());
                hand.JointRadii[i] = hand.JointLocations.jointLocations[i].radius;
            }

            hand.Palm = hand.Joints[JointPalm];
            hand.Wrist = hand.Joints[JointWrist];
            hand.ThumbTip = hand.Joints[JointThumbTip];
            hand.IndexTip = hand.Joints[JointIndexTip];
            hand.IndexProximal = hand.Joints[JointIndexProximal];
            hand.IndexDistal = hand.Joints[JointIndexDistal];
            hand.MiddleTip = hand.Joints[JointMiddleTip];
            hand.PalmRotation = trackingRoot.rotation * hand.JointLocations.jointLocations[JointPalm].pose.Orientation.ToQuat();

            hand.PinchDistance = Vector3.Distance(hand.IndexTip, hand.ThumbTip);
            hand.PinchStrength = Mathf.InverseLerp(0.058f, 0.018f, hand.PinchDistance);

            if (!wasTracked)
            {
                hand.PinchBlocked = true;
                hand.PinchHeld = false;
                hand.PinchStarted = false;
                hand.PinchEnded = false;
            }

            bool rawPinch = hand.PinchDistance <= (hand.PinchHeld ? 0.042f : 0.028f);
            if (hand.PinchBlocked)
            {
                rawPinch = false;
                if (hand.PinchDistance > 0.048f) hand.PinchBlocked = false;
            }

            hand.PinchStarted = rawPinch && !hand.PinchHeld;
            hand.PinchEnded = !rawPinch && hand.PinchHeld;
            hand.PinchHeld = rawPinch;

            if (!hand.AimValid)
            {
                Vector3 dir = hand.IndexTip - hand.IndexDistal;
                if (dir.sqrMagnitude < 0.000001f) dir = hand.PalmRotation * Vector3.forward;
                if (dir.sqrMagnitude < 0.000001f) dir = cam.transform.forward;
                hand.AimPosition = hand.IndexTip;
                hand.AimRotation = Quaternion.LookRotation(dir.normalized, cam.transform.up);
            }
#endif
        }

        private void UpdateSteer(float dt, Vector2 simulatedSteer)
        {
            if (Simulated)
            {
                Vector2 target = new Vector2(Mathf.Clamp(simulatedSteer.x, -1f, 1f), Mathf.Clamp(simulatedSteer.y, -1f, 1f));
                Steer = Vector2.Lerp(Steer, target, 1f - Mathf.Exp(-dt * 9f));
                return;
            }

            if (calibrationFrozen)
            {
                Steer = Vector2.Lerp(Steer, Vector2.zero, 1f - Mathf.Exp(-dt * 10f));
                return;
            }

            UpdateNeutral(Left, ref hasLeftNeutral, ref leftNeutral, ref leftStableTime, dt);
            UpdateNeutral(Right, ref hasRightNeutral, ref rightNeutral, ref rightStableTime, dt);
            Calibrated = hasLeftNeutral || hasRightNeutral;
            if (!Calibrated)
            {
                Steer = Vector2.Lerp(Steer, Vector2.zero, 1f - Mathf.Exp(-dt * 6f));
                return;
            }

            Vector2 sum = Vector2.zero;
            int count = 0;
            if (Left.Tracked && hasLeftNeutral)
            {
                Vector3 delta = Left.Palm - leftNeutral;
                sum += new Vector2(delta.x / 0.30f, delta.y / 0.20f);
                count++;
            }
            if (Right.Tracked && hasRightNeutral)
            {
                Vector3 delta = Right.Palm - rightNeutral;
                sum += new Vector2(delta.x / 0.30f, delta.y / 0.20f);
                count++;
            }

            Vector2 targetSteer = count > 0 ? sum / count : Vector2.zero;
            targetSteer.x = ApplyDeadzone(targetSteer.x, 0.055f);
            targetSteer.y = ApplyDeadzone(targetSteer.y, 0.055f);
            targetSteer.x = Mathf.Clamp(targetSteer.x, -1f, 1f);
            targetSteer.y = Mathf.Clamp(targetSteer.y, -1f, 1f);
            Steer = Vector2.Lerp(Steer, targetSteer, 1f - Mathf.Exp(-dt * 9f));
        }

        private void UpdateNeutral(HandState hand, ref bool hasNeutral, ref Vector3 neutral, ref float stableTime, float dt)
        {
            if (!hand.Tracked)
            {
                stableTime = 0f;
                return;
            }
            if (hand.NeedsNeutral)
            {
                hand.NeedsNeutral = false;
                hasNeutral = false;
                stableTime = 0f;
            }
            if (hasNeutral) return;

            if (hand.HasCalibrationSample && Vector3.Distance(hand.Palm, hand.CalibrationSample) > 0.035f)
            {
                stableTime = 0f;
            }
            hand.CalibrationSample = hand.Palm;
            hand.HasCalibrationSample = true;

            stableTime += dt;
            if (stableTime >= 0.16f)
            {
                neutral = hand.Palm;
                hasNeutral = true;
            }
        }

        private static float ApplyDeadzone(float value, float deadzone)
        {
            if (Mathf.Abs(value) <= deadzone) return 0f;
            float sign = value > 0f ? 1f : -1f;
            return sign * (Mathf.Abs(value) - deadzone) / (1f - deadzone);
        }

        private HandVisual BuildVisual(HandState hand, string name)
        {
            HandVisual visual = new HandVisual();
            Shader surfaceShader = Shader.Find("Spacefly/Surface");
            Shader additiveShader = Shader.Find("Spacefly/Additive");
            if (surfaceShader == null) surfaceShader = Shader.Find("Sprites/Default");
            if (additiveShader == null) additiveShader = Shader.Find("Sprites/Default");

            visual.JointMaterial = new Material(surfaceShader);
            visual.JointMaterial.name = name + " Joints";
            visual.JointMaterial.SetColor("_BaseColor", hand.Color * 0.25f);
            visual.JointMaterial.SetColor("_EmissionColor", hand.Color);
            visual.JointMaterial.SetFloat("_EmissionStrength", 1.7f);
            visual.JointMaterial.SetColor("_RimColor", SpaceflyStyle.WithAlpha(Color.white, 0.7f));
            visual.JointMaterial.SetFloat("_RimPower", 2f);

            visual.LineMaterial = new Material(additiveShader);
            visual.LineMaterial.name = name + " Bones";
            visual.LineMaterial.SetTexture("_MainTex", Texture2D.whiteTexture);
            visual.LineMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(hand.Color, 0.7f));
            visual.LineMaterial.SetFloat("_Intensity", 1.5f);

            visual.PointerMaterial = new Material(additiveShader);
            visual.PointerMaterial.name = name + " Pointer";
            visual.PointerMaterial.SetTexture("_MainTex", Texture2D.whiteTexture);
            visual.PointerMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(hand.Color, 0.5f));
            visual.PointerMaterial.SetFloat("_Intensity", 1.2f);

            GameObject root = new GameObject(name);
            visual.Root = root.transform;
            visual.Root.SetParent(transform, false);

            visual.Joints = new Transform[26];
            for (int i = 0; i < 26; i++)
            {
                GameObject joint = new GameObject("Joint " + i);
                joint.transform.SetParent(visual.Root, false);
                MeshFilter filter = joint.AddComponent<MeshFilter>();
                filter.sharedMesh = sphereMesh;
                MeshRenderer renderer = joint.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = visual.JointMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                visual.Joints[i] = joint.transform;
            }

            visual.Bones = new LineRenderer[BoneFrom.Length];
            for (int i = 0; i < BoneFrom.Length; i++)
            {
                GameObject boneGo = new GameObject("Bone " + i);
                boneGo.transform.SetParent(visual.Root, false);
                LineRenderer line = boneGo.AddComponent<LineRenderer>();
                ConfigureLine(line, visual.LineMaterial, 0.0065f, 0.004f);
                visual.Bones[i] = line;
            }

            GameObject pointerGo = new GameObject("Pointer");
            pointerGo.transform.SetParent(visual.Root, false);
            LineRenderer pointer = pointerGo.AddComponent<LineRenderer>();
            ConfigureLine(pointer, visual.PointerMaterial, 0.011f, 0.003f);
            pointer.startColor = Color.white;
            pointer.endColor = new Color(1f, 1f, 1f, 0.08f);
            pointer.enabled = false;
            visual.Pointer = pointer;

            visual.Root.gameObject.SetActive(false);
            return visual;
        }

        private static void ConfigureLine(LineRenderer line, Material material, float startWidth, float endWidth)
        {
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sharedMaterial = material;
            line.startWidth = startWidth;
            line.endWidth = endWidth;
            line.startColor = Color.white;
            line.endColor = Color.white;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            line.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        private void UpdateVisual(HandVisual visual, HandState hand, bool allowVisible)
        {
            if (visual == null) return;
            bool show = allowVisible && hand.Tracked && !Simulated;
            if (visual.Visible != show)
            {
                visual.Visible = show;
                visual.Root.gameObject.SetActive(show);
            }
            if (!show)
            {
                if (visual.Pointer != null) visual.Pointer.enabled = false;
                return;
            }

            for (int i = 0; i < 26; i++)
            {
                Transform joint = visual.Joints[i];
                float radius = hand.JointRadii[i];
                float scale = Mathf.Clamp(radius * 1.55f, 0.009f, 0.024f);
                if (i == JointPalm) scale = Mathf.Max(scale, 0.016f);
                joint.position = hand.Joints[i];
                joint.localScale = Vector3.one * scale;
            }

            for (int i = 0; i < visual.Bones.Length; i++)
            {
                LineRenderer bone = visual.Bones[i];
                bone.SetPosition(0, hand.Joints[BoneFrom[i]]);
                bone.SetPosition(1, hand.Joints[BoneTo[i]]);
            }

            float pinch = hand.PinchStrength;
            Color jointColor = Color.Lerp(hand.Color, Color.white, pinch * 0.65f);
            visual.JointMaterial.SetColor("_EmissionColor", jointColor);
            visual.JointMaterial.SetFloat("_EmissionStrength", 1.5f + pinch * 2.2f);
            visual.LineMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(Color.Lerp(hand.Color, Color.white, pinch * 0.5f), 0.62f + pinch * 0.3f));
        }

        private static Mesh BuildSphereMesh(int lonSegments, int latSegments, float radius)
        {
            int cols = lonSegments + 1;
            int rows = latSegments + 1;
            Vector3[] vertices = new Vector3[cols * rows];
            Vector3[] normals = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            int[] triangles = new int[lonSegments * latSegments * 6];

            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)lonSegments;
                float theta = u * Mathf.PI * 2f;
                for (int j = 0; j < rows; j++)
                {
                    float v = j / (float)latSegments;
                    float phi = (v - 0.5f) * Mathf.PI;
                    Vector3 n = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi),
                        Mathf.Cos(phi) * Mathf.Sin(theta));
                    int index = i * rows + j;
                    vertices[index] = n * radius;
                    normals[index] = n;
                    uvs[index] = new Vector2(u, v);
                }
            }

            int ti = 0;
            for (int i = 0; i < lonSegments; i++)
            {
                for (int j = 0; j < latSegments; j++)
                {
                    int a = i * rows + j;
                    int b = (i + 1) * rows + j;
                    int c = i * rows + (j + 1);
                    int d = (i + 1) * rows + (j + 1);
                    triangles[ti++] = a;
                    triangles[ti++] = b;
                    triangles[ti++] = c;
                    triangles[ti++] = b;
                    triangles[ti++] = d;
                    triangles[ti++] = c;
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "Spacefly Hand Sphere";
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            Destroy(sphereMesh);
            DestroyVisual(leftVisual);
            DestroyVisual(rightVisual);
        }

        private static void DestroyVisual(HandVisual visual)
        {
            if (visual == null) return;
            Destroy(visual.JointMaterial);
            Destroy(visual.LineMaterial);
            Destroy(visual.PointerMaterial);
        }
    }
}
