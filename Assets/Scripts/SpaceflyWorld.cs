using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spacefly
{
    public sealed class RingObject
    {
        public Transform Root;
        public Transform Body;
        public Transform Halo;
        public Material BodyMaterial;
        public Material HaloMaterial;
        public Material RuneMaterial;
        public Transform[] Runes;

        public bool Active;
        public float X;
        public float Y;
        public float Z;
        public float Radius;
        public bool Evaluated;
        public bool IsTarget;
        public float Flash;
        public float Spin;

        public void SetPose(float x, float y, float z, float radius)
        {
            X = x;
            Y = y;
            Z = z;
            Radius = radius;
            Evaluated = false;
            IsTarget = false;
            Flash = 0f;
            Spin = 0f;
            Root.localPosition = new Vector3(x, y, z);
            Root.localRotation = Quaternion.identity;
            Root.localScale = Vector3.one * radius;
            Root.gameObject.SetActive(true);
            Active = true;
        }

        public void Deactivate()
        {
            Active = false;
            IsTarget = false;
            Root.gameObject.SetActive(false);
        }
    }

    public sealed class DustObject
    {
        public Transform Root;
        public Transform Crystal;
        public Transform Glow;
        public Material CrystalMaterial;
        public Material GlowMaterial;

        public bool Active;
        public bool Collected;
        public float X;
        public float Y;
        public float Z;
        public float BobPhase;
        public float Spin;

        public void SetPose(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
            Collected = false;
            Active = true;
            BobPhase = (x * 3.1f + y * 5.7f + z * 0.13f);
            Root.localPosition = new Vector3(x, y, z);
            Root.gameObject.SetActive(true);
            Crystal.localScale = Vector3.one * 0.15f;
            Glow.gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            Active = false;
            Root.gameObject.SetActive(false);
        }
    }

    public sealed class RockObject
    {
        public Transform Root;
        public Transform Body;
        public Transform Glow;
        public Material BodyMaterial;
        public Material GlowMaterial;

        public bool Active;
        public bool Hit;
        public float X;
        public float Y;
        public float Z;
        public float Radius;
        public Vector3 SpinAxis;

        public void SetPose(float x, float y, float z, float radius)
        {
            X = x;
            Y = y;
            Z = z;
            Radius = radius;
            Hit = false;
            Active = true;
            SpinAxis = new Vector3(0.35f + (x + 2f) * 0.11f, 0.8f, 0.25f + (y + 1f) * 0.17f).normalized;
            Root.localPosition = new Vector3(x, y, z);
            Root.localRotation = Quaternion.Euler(x * 37f, y * 53f, z * 11f);
            Root.localScale = Vector3.one * (radius / SpaceflyRules.RockRadius);
            Root.gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            Active = false;
            Root.gameObject.SetActive(false);
        }
    }

    internal sealed class SparkObject
    {
        public Transform Root;
        public Transform Mesh;
        public Material Material;
        public Vector3 Velocity;
        public float Life;
        public float MaxLife;
        public bool Active;
    }

    /// <summary>
    /// Builds and animates the whole Spacefly environment from primitives and
    /// generated textures. No authored prefabs or art packages are required.
    /// </summary>
    public sealed class SpaceflyWorld : MonoBehaviour
    {
        public Transform FlightRoot;
        public Transform TrackRoot;
        public Transform BackgroundRoot;
        public Transform CockpitRoot;
        public Transform ReticleRoot;

        public readonly List<RingObject> Rings = new List<RingObject>();
        public readonly List<DustObject> Dusts = new List<DustObject>();
        public readonly List<RockObject> Rocks = new List<RockObject>();

        private Camera cam;
        private Texture2D glowTexture;
        private Material skyMaterial;
        private Material planetMaterial;
        private Material moonMaterial;
        private Material planetRingMaterial;
        private Material sunCoreMaterial;
        private Material sunGlowMaterial;
        private Material starCoolMaterial;
        private Material starWarmMaterial;
        private Material cockpitHullMaterial;
        private Material cockpitTrimMaterial;
        private Material cockpitGlowMaterial;
        private Material reticleMaterial;
        private Transform planetRoot;
        private Transform sunGlow;
        private Transform cockpitVisual;
        private Transform reticleRing;
        private readonly List<Transform> stars = new List<Transform>();
        private readonly List<float> starSizes = new List<float>();
        private readonly List<float> starDepths = new List<float>();
        private readonly List<SparkObject> sparks = new List<SparkObject>();
        private Transform sparksRoot;
        private System.Random buildRandom;

        private Mesh torusMesh;
        private Mesh haloMesh;
        private Mesh reticleMesh;
        private Mesh crystalMesh;
        private Mesh quadMesh;
        private Mesh sphereLowMesh;
        private Mesh sphereHighMesh;
        private Mesh planetRingMesh;
        private Mesh[] rockMeshes;

        private Color currentPrimary;
        private Color currentSecondary;
        private Color currentAccent;
        private Color currentDust;
        private Color currentSkyTint;
        private Color currentPlanetBase;
        private Color currentPlanetRim;
        private Color currentStarColor;
        private SectorPalette targetPalette;
        private bool paletteReady;

        private const int RingPoolSize = 12;
        private const int DustPoolSize = 26;
        private const int RockPoolSize = 12;
        private const int SparkPoolSize = 32;
        private const int StarCount = 170;

        public void Build(Camera targetCamera)
        {
            cam = targetCamera;
            buildRandom = new System.Random(7741);
            glowTexture = Resources.Load<Texture2D>("Spacefly/Textures/glow");
            if (glowTexture == null) glowTexture = Texture2D.whiteTexture;

            BuildMeshes();
            BuildSky();
            BuildRoots();
            BuildBackground();
            BuildStarfield();
            BuildCockpit();
            BuildReticle();
            BuildRingPool();
            BuildDustPool();
            BuildRockPool();
            BuildSparkPool();

            SetPalette(SpaceflyStyle.Sectors[0], true);
        }

        public void SetFlightTransform(Vector3 position, Quaternion rotation)
        {
            FlightRoot.position = position;
            FlightRoot.rotation = rotation;
        }

        public void SetTrackOffset(Vector2 shipOffset)
        {
            TrackRoot.localPosition = new Vector3(-shipOffset.x, -shipOffset.y, 0f);
        }

        public void SetReticleVisible(bool visible)
        {
            if (ReticleRoot != null) ReticleRoot.gameObject.SetActive(visible);
        }

        public void SetCockpitVisible(bool visible)
        {
            if (CockpitRoot != null) CockpitRoot.gameObject.SetActive(visible);
        }

        public void ResetPools()
        {
            for (int i = 0; i < Rings.Count; i++) Rings[i].Deactivate();
            for (int i = 0; i < Dusts.Count; i++) Dusts[i].Deactivate();
            for (int i = 0; i < Rocks.Count; i++) Rocks[i].Deactivate();
            for (int i = 0; i < sparks.Count; i++)
            {
                sparks[i].Active = false;
                sparks[i].Root.gameObject.SetActive(false);
            }
        }

        public void SetPalette(SectorPalette palette, bool instant)
        {
            if (palette == null) return;
            targetPalette = palette;
            if (!instant && paletteReady) return;

            currentPrimary = palette.Primary;
            currentSecondary = palette.Secondary;
            currentAccent = palette.Accent;
            currentDust = palette.Dust;
            currentSkyTint = palette.SkyTint;
            currentPlanetBase = palette.PlanetBase;
            currentPlanetRim = palette.PlanetRim;
            currentStarColor = palette.StarColor;
            paletteReady = true;
            ApplyPalette();
        }

        public void Tick(float dt, float time, float starSpeed, float boostLevel, float bank, float pitch,
            float hitFlash, Color reticleColor, float reticlePulse)
        {
            if (cam == null) return;

            if (dt > 0f && targetPalette != null)
            {
                float blend = 1f - Mathf.Exp(-dt * 1.1f);
                currentPrimary = Color.Lerp(currentPrimary, targetPalette.Primary, blend);
                currentSecondary = Color.Lerp(currentSecondary, targetPalette.Secondary, blend);
                currentAccent = Color.Lerp(currentAccent, targetPalette.Accent, blend);
                currentDust = Color.Lerp(currentDust, targetPalette.Dust, blend);
                currentSkyTint = Color.Lerp(currentSkyTint, targetPalette.SkyTint, blend);
                currentPlanetBase = Color.Lerp(currentPlanetBase, targetPalette.PlanetBase, blend);
                currentPlanetRim = Color.Lerp(currentPlanetRim, targetPalette.PlanetRim, blend);
                currentStarColor = Color.Lerp(currentStarColor, targetPalette.StarColor, blend);
            }
            ApplyPalette();

            AnimateBackground(dt, time, starSpeed, boostLevel);
            AnimateStars(dt, starSpeed, boostLevel);
            AnimateRings(dt, time);
            AnimateDust(dt, time);
            AnimateRocks(dt, time);
            AnimateSparks(dt);
            AnimateCockpit(dt, time, bank, pitch, hitFlash, boostLevel);
            AnimateReticle(dt, time, hitFlash, reticleColor, reticlePulse);
        }

        public void Burst(Vector3 flightLocalPosition, Color color, int count, float speed)
        {
            if (sparksRoot == null) return;
            int emitted = 0;
            for (int i = 0; i < sparks.Count && emitted < count; i++)
            {
                SparkObject spark = sparks[i];
                if (spark.Active) continue;

                float angle = NextFloat() * Mathf.PI * 2f;
                float elevation = (NextFloat() - 0.5f) * 1.4f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), elevation).normalized;
                spark.Root.localPosition = flightLocalPosition + dir * (0.05f + NextFloat() * 0.12f);
                spark.Root.localScale = Vector3.one * (0.045f + NextFloat() * 0.075f);
                spark.Root.localRotation = Quaternion.Euler(NextFloat() * 360f, NextFloat() * 360f, NextFloat() * 360f);
                spark.Velocity = dir * (speed * (0.45f + NextFloat() * 0.9f)) + new Vector3(0f, 0f, 0.8f);
                spark.MaxLife = 0.55f + NextFloat() * 0.5f;
                spark.Life = spark.MaxLife;
                spark.Material.SetColor("_Color", color);
                spark.Material.SetFloat("_Intensity", 2.4f);
                spark.Active = true;
                spark.Root.gameObject.SetActive(true);
                emitted++;
            }
        }

        private void ApplyPalette()
        {
            if (!paletteReady) return;

            if (skyMaterial != null) skyMaterial.SetColor("_Tint", currentSkyTint);
            if (planetMaterial != null)
            {
                planetMaterial.SetColor("_BaseColor", currentPlanetBase * 0.85f);
                planetMaterial.SetColor("_RimColor", currentPlanetRim);
                planetMaterial.SetColor("_EmissionColor", currentPlanetRim);
                planetMaterial.SetFloat("_EmissionStrength", 0.06f);
            }
            if (planetRingMaterial != null)
            {
                planetRingMaterial.SetColor("_BaseColor", currentAccent * 0.28f);
                planetRingMaterial.SetColor("_EmissionColor", currentAccent);
                planetRingMaterial.SetFloat("_EmissionStrength", 0.8f);
                planetRingMaterial.SetColor("_RimColor", currentPrimary);
            }
            if (moonMaterial != null)
            {
                moonMaterial.SetColor("_BaseColor", Color.Lerp(currentPlanetBase, SpaceflyStyle.White, 0.45f) * 0.8f);
                moonMaterial.SetColor("_RimColor", currentAccent);
            }
            if (sunCoreMaterial != null)
            {
                sunCoreMaterial.SetColor("_EmissionColor", Color.Lerp(currentAccent, Color.white, 0.55f));
                sunCoreMaterial.SetColor("_BaseColor", currentAccent * 0.7f);
                sunCoreMaterial.SetColor("_RimColor", currentPrimary);
            }
            if (sunGlowMaterial != null)
            {
                sunGlowMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(Color.Lerp(currentAccent, currentPrimary, 0.4f), 0.55f));
            }
            if (starCoolMaterial != null)
            {
                starCoolMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(Color.Lerp(SpaceflyStyle.White, currentStarColor, 0.55f), 0.9f));
            }
            if (starWarmMaterial != null)
            {
                starWarmMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(Color.Lerp(currentAccent, Color.white, 0.35f), 0.9f));
            }
            if (cockpitHullMaterial != null)
            {
                cockpitHullMaterial.SetColor("_RimColor", SpaceflyStyle.WithAlpha(currentPrimary, 0.55f));
            }
            if (cockpitTrimMaterial != null)
            {
                cockpitTrimMaterial.SetColor("_BaseColor", currentPrimary * 0.35f);
                cockpitTrimMaterial.SetColor("_EmissionColor", currentPrimary);
                cockpitTrimMaterial.SetColor("_RimColor", currentAccent);
            }
            if (cockpitGlowMaterial != null)
            {
                cockpitGlowMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(currentPrimary, 0.8f));
            }
            for (int i = 0; i < Rings.Count; i++)
            {
                RingObject ring = Rings[i];
                if (!ring.Active) continue;
                ring.BodyMaterial.SetColor("_BaseColor", Color.Lerp(currentPrimary, currentSecondary, 0.25f) * 0.35f);
                ring.BodyMaterial.SetColor("_RimColor", currentAccent);
                ring.RuneMaterial.SetColor("_BaseColor", currentAccent * 0.4f);
                ring.RuneMaterial.SetColor("_EmissionColor", currentAccent);
                ring.HaloMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(currentPrimary, 0.9f));
            }
            for (int i = 0; i < Dusts.Count; i++)
            {
                DustObject dust = Dusts[i];
                if (!dust.Active) continue;
                dust.CrystalMaterial.SetColor("_BaseColor", currentDust * 0.35f);
                dust.CrystalMaterial.SetColor("_EmissionColor", currentDust);
                dust.CrystalMaterial.SetColor("_RimColor", SpaceflyStyle.White);
                dust.GlowMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(currentDust, 0.85f));
            }
        }

        private void AnimateBackground(float dt, float time, float starSpeed, float boostLevel)
        {
            if (planetRoot != null) planetRoot.Rotate(0f, 1.1f * dt, 0f, Space.Self);
            if (sunGlow != null)
            {
                float pulse = 1f + 0.035f * Mathf.Sin(time * 0.8f);
                sunGlow.localScale = Vector3.one * (26f * pulse);
            }
        }

        private void AnimateStars(float dt, float starSpeed, float boostLevel)
        {
            Quaternion face = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            float stretch = 1f + starSpeed * 0.105f;
            for (int i = 0; i < stars.Count; i++)
            {
                Transform star = stars[i];
                Vector3 p = star.localPosition;
                p.z -= starSpeed * dt;
                if (p.z < 0.9f)
                {
                    p.z = 68f + NextFloat() * 14f;
                    p.x = (NextFloat() - 0.5f) * 46f;
                    p.y = (NextFloat() - 0.5f) * 26f;
                }
                star.localPosition = p;

                Vector3 radial = Vector3.ProjectOnPlane(star.position - cam.transform.position, cam.transform.forward);
                if (radial.sqrMagnitude < 0.0001f) radial = cam.transform.up;
                star.rotation = Quaternion.LookRotation(face * Vector3.forward, radial.normalized);

                Vector3 s = star.localScale;
                s.x = starSizes[i];
                s.y = starSizes[i] * (1f + (stretch - 1f) * starDepths[i]);
                s.z = 1f;
                star.localScale = s;
            }
            if (starCoolMaterial != null) starCoolMaterial.SetFloat("_Intensity", 1.0f + boostLevel * 1.8f);
            if (starWarmMaterial != null) starWarmMaterial.SetFloat("_Intensity", 1.0f + boostLevel * 1.8f);
        }

        private void AnimateRings(float dt, float time)
        {
            for (int i = 0; i < Rings.Count; i++)
            {
                RingObject ring = Rings[i];
                if (!ring.Active) continue;

                if (ring.Flash > 0f) ring.Flash = Mathf.Max(0f, ring.Flash - dt * 2.4f);
                float targetPulse = ring.IsTarget ? 0.5f + 0.5f * Mathf.Sin(time * 5.2f) : 0f;
                ring.Spin += dt * (0.18f + (ring.IsTarget ? 0.32f : 0f) + ring.Flash * 1.6f);
                ring.Root.localPosition = new Vector3(ring.X, ring.Y, ring.Z);
                float scale = ring.Radius * (1f + 0.012f * targetPulse + 0.085f * Mathf.Sin(ring.Flash * Mathf.PI));
                ring.Root.localScale = Vector3.one * scale;
                ring.Root.localRotation = Quaternion.Euler(0f, 0f, ring.Spin * 14f);

                Color flashColor = Color.Lerp(currentPrimary, Color.white, ring.Flash * 0.85f);
                float strength = (ring.IsTarget ? 2.3f + 1.4f * targetPulse : 1.25f) + ring.Flash * 4.2f;
                ring.BodyMaterial.SetColor("_EmissionColor", flashColor);
                ring.BodyMaterial.SetFloat("_EmissionStrength", strength);
                ring.RuneMaterial.SetColor("_EmissionColor", Color.Lerp(currentAccent, Color.white, ring.Flash));
                ring.RuneMaterial.SetFloat("_EmissionStrength", 2.0f + ring.Flash * 3f + targetPulse * 1.2f);
                ring.HaloMaterial.SetColor("_Color", SpaceflyStyle.WithAlpha(flashColor, 0.85f));
                ring.HaloMaterial.SetFloat("_Intensity", 0.9f + targetPulse * 1.2f + ring.Flash * 3.2f);
            }
        }

        private void AnimateDust(float dt, float time)
        {
            Quaternion face = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            for (int i = 0; i < Dusts.Count; i++)
            {
                DustObject dust = Dusts[i];
                if (!dust.Active || dust.Collected) continue;

                dust.Spin += dt * 110f;
                dust.Root.localPosition = new Vector3(dust.X, dust.Y + Mathf.Sin(time * 2.1f + dust.BobPhase) * 0.07f, dust.Z);
                dust.Crystal.localRotation = Quaternion.Euler(dust.Spin * 0.35f, dust.Spin, dust.Spin * 0.2f);
                dust.Glow.rotation = face;
                float pulse = 0.92f + 0.14f * Mathf.Sin(time * 3.4f + dust.BobPhase);
                dust.Glow.localScale = Vector3.one * (0.95f * pulse);
                dust.GlowMaterial.SetFloat("_Intensity", 1.05f + 0.35f * pulse);
            }
        }

        private void AnimateRocks(float dt, float time)
        {
            Quaternion face = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            for (int i = 0; i < Rocks.Count; i++)
            {
                RockObject rock = Rocks[i];
                if (!rock.Active) continue;

                rock.Root.localPosition = new Vector3(rock.X, rock.Y, rock.Z);
                rock.Root.Rotate(rock.SpinAxis, 28f * dt, Space.Self);
                rock.Glow.rotation = face;
                float pulse = 0.85f + 0.2f * Mathf.Sin(time * 3.8f + rock.X * 2f + rock.Y);
                rock.Glow.localScale = Vector3.one * (1.65f * pulse);
                rock.GlowMaterial.SetFloat("_Intensity", 0.55f + 0.25f * pulse);
                rock.BodyMaterial.SetFloat("_EmissionStrength", 0.12f + 0.1f * pulse);
            }
        }

        private void AnimateSparks(float dt)
        {
            for (int i = 0; i < sparks.Count; i++)
            {
                SparkObject spark = sparks[i];
                if (!spark.Active) continue;

                spark.Life -= dt;
                if (spark.Life <= 0f)
                {
                    spark.Active = false;
                    spark.Root.gameObject.SetActive(false);
                    continue;
                }
                spark.Velocity += -spark.Velocity * Mathf.Min(1f, 1.6f * dt);
                spark.Root.localPosition += spark.Velocity * dt;
                float life01 = spark.Life / spark.MaxLife;
                spark.Root.localScale *= Mathf.Max(0f, 1f - 1.4f * dt);
                Color color = spark.Material.GetColor("_Color");
                color.a = Mathf.Clamp01(life01 * 1.4f);
                spark.Material.SetColor("_Color", color);
            }
        }

        private void AnimateCockpit(float dt, float time, float bank, float pitch, float hitFlash, float boostLevel)
        {
            if (cockpitVisual == null) return;
            float shakeX = Mathf.Sin(time * 73f) * 0.012f * hitFlash;
            float shakeY = Mathf.Cos(time * 59f) * 0.010f * hitFlash;
            cockpitVisual.localPosition = new Vector3(shakeX, -Mathf.Abs(bank) * 0.006f + shakeY, 0f);
            cockpitVisual.localRotation = Quaternion.Euler(pitch * 3.0f, 0f, -bank * 6.5f);
            if (cockpitGlowMaterial != null)
            {
                cockpitGlowMaterial.SetFloat("_Intensity", 0.9f + boostLevel * 1.2f + 0.12f * Mathf.Sin(time * 6f));
            }
        }

        private void AnimateReticle(float dt, float time, float hitFlash, Color color, float pulse)
        {
            if (ReticleRoot == null) return;
            if (reticleMaterial != null)
            {
                reticleMaterial.SetColor("_Color", color);
                reticleMaterial.SetFloat("_Intensity", 1.2f + pulse * 1.1f);
            }
            float shakeX = Mathf.Sin(time * 73f) * 0.010f * hitFlash;
            float shakeY = Mathf.Cos(time * 59f) * 0.008f * hitFlash;
            ReticleRoot.localPosition = new Vector3(shakeX, shakeY, 1.5f);
            ReticleRoot.localScale = Vector3.one * (1f + 0.05f * pulse + 0.025f * Mathf.Sin(time * 4.5f));
            if (reticleRing != null) reticleRing.localRotation = Quaternion.Euler(0f, 0f, time * 18f);
        }

        private void BuildMeshes()
        {
            torusMesh = BuildTorus(1f, 0.06f, 64, 12);
            haloMesh = BuildTorus(1f, 0.013f, 64, 6);
            reticleMesh = BuildTorus(1f, 0.028f, 48, 6);
            planetRingMesh = BuildTorus(1f, 0.012f, 72, 6);
            crystalMesh = BuildCrystal();
            quadMesh = BuildQuad();
            sphereLowMesh = BuildSphere(10, 7, 1f);
            sphereHighMesh = BuildSphere(28, 18, 1f);
            rockMeshes = new Mesh[3];
            for (int i = 0; i < rockMeshes.Length; i++) rockMeshes[i] = BuildRock(i * 97 + 13);
        }

        private void BuildSky()
        {
            Texture2D skyTexture = Resources.Load<Texture2D>("Spacefly/Textures/space_sky");
            if (skyTexture == null) skyTexture = Texture2D.blackTexture;

            skyMaterial = CreateMaterial("Sky", "Spacefly/Skybox");
            skyMaterial.SetTexture("_MainTex", skyTexture);
            skyMaterial.SetColor("_Tint", Color.white);
            skyMaterial.SetFloat("_Exposure", 1.08f);
            RenderSettings.skybox = skyMaterial;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.42f, 0.58f);
            RenderSettings.fog = false;
        }

        private void BuildRoots()
        {
            GameObject flight = new GameObject("Spacefly Flight Root");
            FlightRoot = flight.transform;
            FlightRoot.SetParent(transform, false);
            FlightRoot.position = cam.transform.position;
            FlightRoot.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);

            GameObject track = new GameObject("Track Root");
            TrackRoot = track.transform;
            TrackRoot.SetParent(FlightRoot, false);

            GameObject background = new GameObject("Background Root");
            BackgroundRoot = background.transform;
            BackgroundRoot.SetParent(FlightRoot, false);

            GameObject sparksGo = new GameObject("Sparks Root");
            sparksRoot = sparksGo.transform;
            sparksRoot.SetParent(FlightRoot, false);
        }

        private void BuildBackground()
        {
            planetMaterial = CreateSurface("Planet Surface", Color.white, Color.white, 0.05f, Color.white, 2.2f);
            planetRoot = new GameObject("Ringed Planet").transform;
            planetRoot.SetParent(BackgroundRoot, false);
            planetRoot.localPosition = new Vector3(-13.5f, 8.4f, 61f);

            Transform planet = MakeMeshObject("Planet", sphereHighMesh, planetMaterial, planetRoot,
                Vector3.zero, Vector3.one * 7.2f, Quaternion.Euler(18f, -30f, 12f));

            planetRingMaterial = CreateSurface("Planet Ring", Color.white, Color.white, 0.7f, Color.white, 2.0f);
            MakeMeshObject("Planet Ring", planetRingMesh, planetRingMaterial, planetRoot,
                Vector3.zero, Vector3.one * 11.4f, Quaternion.Euler(67f, 14f, 22f));

            moonMaterial = CreateSurface("Moon", Color.white, Color.black, 0f, Color.white, 2.4f);
            MakeMeshObject("Moon", sphereLowMesh, moonMaterial, BackgroundRoot,
                new Vector3(17.5f, 12.5f, 71f), Vector3.one * 1.85f, Quaternion.identity);

            sunCoreMaterial = CreateSurface("Sun Core", Color.white, Color.white, 2.6f, Color.white, 2f);
            MakeMeshObject("Sun Core", sphereLowMesh, sunCoreMaterial, BackgroundRoot,
                new Vector3(21f, 15f, 82f), Vector3.one * 1.8f, Quaternion.identity);

            sunGlowMaterial = CreateAdditive("Sun Glow", SpaceflyStyle.WithAlpha(SpaceflyStyle.Gold, 0.55f), 1.25f);
            sunGlow = MakeMeshObject("Sun Glow", quadMesh, sunGlowMaterial, BackgroundRoot,
                new Vector3(21f, 15f, 83f), Vector3.one * 26f, Quaternion.identity);
        }

        private void BuildStarfield()
        {
            starCoolMaterial = CreateAdditive("Star Cool", SpaceflyStyle.WithAlpha(Color.white, 0.9f), 1f);
            starWarmMaterial = CreateAdditive("Star Warm", SpaceflyStyle.WithAlpha(SpaceflyStyle.Gold, 0.9f), 1f);
            Transform root = new GameObject("Starfield").transform;
            root.SetParent(FlightRoot, false);

            for (int i = 0; i < StarCount; i++)
            {
                Material mat = (i % 5 == 0) ? starWarmMaterial : starCoolMaterial;
                Transform star = MakeMeshObject("Star " + i, quadMesh, mat, root,
                    new Vector3((NextFloat() - 0.5f) * 46f, (NextFloat() - 0.5f) * 26f, 2f + NextFloat() * 74f),
                    Vector3.one, Quaternion.Euler(0f, 0f, NextFloat() * 360f));
                float size = 0.035f + NextFloat() * 0.045f;
                stars.Add(star);
                starSizes.Add(size);
                starDepths.Add(0.8f + NextFloat() * 0.6f);
                star.localScale = new Vector3(size, size, 0.7f);
            }
        }

        private void BuildCockpit()
        {
            GameObject rootGo = new GameObject("Spacefly Cockpit");
            CockpitRoot = rootGo.transform;
            CockpitRoot.SetParent(cam.transform, false);
            CockpitRoot.localPosition = Vector3.zero;
            CockpitRoot.localRotation = Quaternion.identity;

            cockpitVisual = new GameObject("Cockpit Visual").transform;
            cockpitVisual.SetParent(CockpitRoot, false);

            cockpitHullMaterial = CreateSurface("Cockpit Hull", SectorPalette.Hex("#0A1326"), Color.black, 0f,
                SpaceflyStyle.WithAlpha(SpaceflyStyle.Cyan, 0.55f), 2.8f);
            cockpitHullMaterial.SetVector("_LightDir", new Vector4(-0.35f, 0.55f, -0.75f, 0f));
            cockpitTrimMaterial = CreateSurface("Cockpit Trim", SpaceflyStyle.Cyan * 0.35f, SpaceflyStyle.Cyan, 2.4f,
                SpaceflyStyle.White, 2.0f);
            cockpitGlowMaterial = CreateAdditive("Cockpit Glow", SpaceflyStyle.WithAlpha(SpaceflyStyle.Cyan, 0.8f), 1f);

            Material hull = cockpitHullMaterial;
            Material trim = cockpitTrimMaterial;

            MakeBox("Center Spine", hull, cockpitVisual, new Vector3(0f, -0.50f, 0.64f),
                new Vector3(0.055f, 0.035f, 1.05f), Quaternion.Euler(3f, 0f, 0f));
            MakeBox("Console", hull, cockpitVisual, new Vector3(0f, -0.62f, 0.38f),
                new Vector3(0.38f, 0.035f, 0.20f), Quaternion.Euler(12f, 0f, 0f));
            MakeBox("Console Trim", trim, cockpitVisual, new Vector3(0f, -0.588f, 0.475f),
                new Vector3(0.21f, 0.012f, 0.028f), Quaternion.Euler(12f, 0f, 0f));

            MakeBox("Left Strut", hull, cockpitVisual, new Vector3(-0.17f, -0.535f, 0.48f),
                new Vector3(0.04f, 0.03f, 0.38f), Quaternion.Euler(-4f, -9f, 0f));
            MakeBox("Right Strut", hull, cockpitVisual, new Vector3(0.17f, -0.535f, 0.48f),
                new Vector3(0.04f, 0.03f, 0.38f), Quaternion.Euler(-4f, 9f, 0f));

            MakeBox("Left Wing", hull, cockpitVisual, new Vector3(-0.28f, -0.44f, 0.59f),
                new Vector3(0.052f, 0.032f, 0.95f), Quaternion.Euler(-8f, -16f, 0f));
            MakeBox("Right Wing", hull, cockpitVisual, new Vector3(0.28f, -0.44f, 0.59f),
                new Vector3(0.052f, 0.032f, 0.95f), Quaternion.Euler(-8f, 16f, 0f));
            MakeBox("Left Wing Trim", trim, cockpitVisual, new Vector3(-0.375f, -0.405f, 0.62f),
                new Vector3(0.018f, 0.018f, 0.86f), Quaternion.Euler(-8f, -16f, 0f));
            MakeBox("Right Wing Trim", trim, cockpitVisual, new Vector3(0.375f, -0.405f, 0.62f),
                new Vector3(0.018f, 0.018f, 0.86f), Quaternion.Euler(-8f, 16f, 0f));

            Vector3 leftTip = new Vector3(-0.52f, -0.31f, 1.035f);
            Vector3 rightTip = new Vector3(0.52f, -0.31f, 1.035f);
            MakeMeshObject("Left Wingtip", sphereLowMesh, trim, cockpitVisual, leftTip, Vector3.one * 0.055f, Quaternion.identity);
            MakeMeshObject("Right Wingtip", sphereLowMesh, trim, cockpitVisual, rightTip, Vector3.one * 0.055f, Quaternion.identity);
            MakeMeshObject("Left Wing Glow", quadMesh, cockpitGlowMaterial, cockpitVisual, leftTip, Vector3.one * 0.40f, Quaternion.identity);
            MakeMeshObject("Right Wing Glow", quadMesh, cockpitGlowMaterial, cockpitVisual, rightTip, Vector3.one * 0.40f, Quaternion.identity);
        }

        private void BuildReticle()
        {
            GameObject rootGo = new GameObject("Spacefly Reticle");
            ReticleRoot = rootGo.transform;
            ReticleRoot.SetParent(cam.transform, false);
            ReticleRoot.localPosition = new Vector3(0f, 0f, 1.5f);
            ReticleRoot.localRotation = Quaternion.identity;

            reticleMaterial = CreateAdditive("Reticle", SpaceflyStyle.WithAlpha(SpaceflyStyle.White, 0.95f), 1.4f);
            Material mat = reticleMaterial;

            GameObject ringGo = new GameObject("Reticle Ring");
            reticleRing = ringGo.transform;
            reticleRing.SetParent(ReticleRoot, false);
            MakeMeshObject("Ring Mesh", reticleMesh, mat, reticleRing, Vector3.zero, Vector3.one * 0.095f, Quaternion.identity);

            MakeMeshObject("Center Dot", sphereLowMesh, mat, ReticleRoot, Vector3.zero, Vector3.one * 0.013f, Quaternion.identity);
            MakeBox("Tick Top", mat, ReticleRoot, new Vector3(0f, 0.075f, 0f), new Vector3(0.006f, 0.034f, 0.004f), Quaternion.identity);
            MakeBox("Tick Bottom", mat, ReticleRoot, new Vector3(0f, -0.075f, 0f), new Vector3(0.006f, 0.034f, 0.004f), Quaternion.identity);
            MakeBox("Tick Left", mat, ReticleRoot, new Vector3(-0.075f, 0f, 0f), new Vector3(0.034f, 0.006f, 0.004f), Quaternion.identity);
            MakeBox("Tick Right", mat, ReticleRoot, new Vector3(0.075f, 0f, 0f), new Vector3(0.034f, 0.006f, 0.004f), Quaternion.identity);
            ReticleRoot.gameObject.SetActive(false);
        }

        private void BuildRingPool()
        {
            for (int i = 0; i < RingPoolSize; i++)
            {
                RingObject ring = new RingObject();
                ring.Root = new GameObject("Ring " + i).transform;
                ring.Root.SetParent(TrackRoot, false);

                ring.BodyMaterial = CreateSurface("Ring Body " + i, Color.white, Color.white, 1.5f, Color.white, 2.1f);
                ring.HaloMaterial = CreateAdditive("Ring Halo " + i, Color.white, 1f);
                ring.RuneMaterial = CreateSurface("Ring Rune " + i, Color.white, Color.white, 2.2f, Color.white, 1.8f);

                ring.Body = MakeMeshObject("Body", torusMesh, ring.BodyMaterial, ring.Root, Vector3.zero, Vector3.one, Quaternion.identity);
                ring.Halo = MakeMeshObject("Halo", haloMesh, ring.HaloMaterial, ring.Root, Vector3.zero, Vector3.one * 1.035f, Quaternion.identity);

                ring.Runes = new Transform[8];
                for (int r = 0; r < ring.Runes.Length; r++)
                {
                    float angle = (r / (float)ring.Runes.Length) * Mathf.PI * 2f;
                    Vector3 pos = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 1.0f;
                    ring.Runes[r] = MakeMeshObject("Rune " + r, crystalMesh, ring.RuneMaterial, ring.Root, pos,
                        Vector3.one * 0.07f, Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f));
                }

                ring.Root.gameObject.SetActive(false);
                Rings.Add(ring);
            }
        }

        private void BuildDustPool()
        {
            for (int i = 0; i < DustPoolSize; i++)
            {
                DustObject dust = new DustObject();
                dust.Root = new GameObject("Stardust " + i).transform;
                dust.Root.SetParent(TrackRoot, false);

                dust.CrystalMaterial = CreateSurface("Stardust Crystal " + i, Color.white, Color.white, 2.2f, Color.white, 1.8f);
                dust.GlowMaterial = CreateAdditive("Stardust Glow " + i, Color.white, 1.1f);

                dust.Crystal = MakeMeshObject("Crystal", crystalMesh, dust.CrystalMaterial, dust.Root, Vector3.zero,
                    Vector3.one * 0.15f, Quaternion.identity);
                dust.Glow = MakeMeshObject("Glow", quadMesh, dust.GlowMaterial, dust.Root, Vector3.zero,
                    Vector3.one * 0.95f, Quaternion.identity);

                dust.Root.gameObject.SetActive(false);
                Dusts.Add(dust);
            }
        }

        private void BuildRockPool()
        {
            for (int i = 0; i < RockPoolSize; i++)
            {
                RockObject rock = new RockObject();
                rock.Root = new GameObject("Debris " + i).transform;
                rock.Root.SetParent(TrackRoot, false);

                rock.BodyMaterial = CreateSurface("Debris Rock " + i, SectorPalette.Hex("#2A2338"), SpaceflyStyle.Coral, 0.12f,
                    SpaceflyStyle.Coral, 1.9f);
                rock.GlowMaterial = CreateAdditive("Debris Glow " + i, SpaceflyStyle.WithAlpha(SpaceflyStyle.Coral, 0.7f), 0.7f);

                rock.Body = MakeMeshObject("Body", rockMeshes[i % rockMeshes.Length], rock.BodyMaterial, rock.Root,
                    Vector3.zero, Vector3.one, Quaternion.identity);
                rock.Glow = MakeMeshObject("Warning Glow", quadMesh, rock.GlowMaterial, rock.Root, Vector3.zero,
                    Vector3.one * 1.65f, Quaternion.identity);

                rock.Root.gameObject.SetActive(false);
                Rocks.Add(rock);
            }
        }

        private void BuildSparkPool()
        {
            for (int i = 0; i < SparkPoolSize; i++)
            {
                SparkObject spark = new SparkObject();
                spark.Root = new GameObject("Spark " + i).transform;
                spark.Root.SetParent(sparksRoot, false);
                spark.Material = CreateAdditive("Spark Material " + i, Color.white, 2.4f);
                spark.Material.SetTexture("_MainTex", Texture2D.whiteTexture);
                spark.Mesh = MakeMeshObject("Spark Mesh", crystalMesh, spark.Material, spark.Root, Vector3.zero,
                    Vector3.one, Quaternion.identity);
                spark.Root.gameObject.SetActive(false);
                sparks.Add(spark);
            }
        }

        private Material CreateMaterial(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[Spacefly] Missing shader " + shaderName + "; falling back to Sprites/Default.");
                shader = Shader.Find("Sprites/Default");
            }
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("UI/Default");
            Material material = new Material(shader);
            material.name = name;
            return material;
        }

        private Material CreateSurface(string name, Color baseColor, Color emission, float emissionStrength,
            Color rim, float rimPower)
        {
            Material material = CreateMaterial(name, "Spacefly/Surface");
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_EmissionColor", emission);
            material.SetFloat("_EmissionStrength", emissionStrength);
            material.SetColor("_RimColor", rim);
            material.SetFloat("_RimPower", rimPower);
            material.SetVector("_LightDir", new Vector4(0.35f, 0.55f, 0.75f, 0f));
            return material;
        }

        private Material CreateAdditive(string name, Color color, float intensity)
        {
            Material material = CreateMaterial(name, "Spacefly/Additive");
            material.SetTexture("_MainTex", glowTexture);
            material.SetColor("_Color", color);
            material.SetFloat("_Intensity", intensity);
            return material;
        }

        private Transform MakeMeshObject(string name, Mesh mesh, Material material, Transform parent,
            Vector3 localPosition, Vector3 localScale, Quaternion localRotation)
        {
            GameObject go = new GameObject(name);
            Transform t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localRotation = localRotation;
            t.localScale = localScale;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return t;
        }

        private Transform MakeBox(string name, Material material, Transform parent, Vector3 localPosition,
            Vector3 localScale, Quaternion localRotation)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Transform t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localRotation = localRotation;
            t.localScale = localScale;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return t;
        }

        private float NextFloat()
        {
            return (float)buildRandom.NextDouble();
        }

        // ------------------------------------------------------------------
        // Procedural meshes
        // ------------------------------------------------------------------

        private static Mesh BuildTorus(float majorRadius, float minorRadius, int majorSegments, int minorSegments)
        {
            int cols = majorSegments + 1;
            int rows = minorSegments + 1;
            Vector3[] vertices = new Vector3[cols * rows];
            Vector3[] normals = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            int[] triangles = new int[majorSegments * minorSegments * 6];

            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)majorSegments;
                float theta = u * Mathf.PI * 2f;
                float ct = Mathf.Cos(theta);
                float st = Mathf.Sin(theta);
                for (int j = 0; j < rows; j++)
                {
                    float v = j / (float)minorSegments;
                    float phi = v * Mathf.PI * 2f;
                    float cp = Mathf.Cos(phi);
                    float sp = Mathf.Sin(phi);
                    int index = i * rows + j;
                    vertices[index] = new Vector3((majorRadius + minorRadius * cp) * ct,
                        (majorRadius + minorRadius * cp) * st, minorRadius * sp);
                    normals[index] = new Vector3(cp * ct, cp * st, sp);
                    uvs[index] = new Vector2(u * 4f, v);
                }
            }

            int ti = 0;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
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
            mesh.name = "Spacefly Torus";
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildCrystal()
        {
            const int sides = 6;
            Vector3[] vertices = new Vector3[sides * 2 + 2];
            vertices[0] = new Vector3(0f, 1f, 0f);
            vertices[1] = new Vector3(0f, -1f, 0f);
            for (int i = 0; i < sides; i++)
            {
                float angle = (i / (float)sides) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 0.55f, 0f, Mathf.Sin(angle) * 0.55f);
                vertices[2 + i] = p;
                vertices[2 + sides + i] = p;
            }
            int[] triangles = new int[sides * 6];
            int ti = 0;
            for (int i = 0; i < sides; i++)
            {
                int ringA = 2 + i;
                int ringB = 2 + ((i + 1) % sides);
                triangles[ti++] = 0;
                triangles[ti++] = ringB;
                triangles[ti++] = ringA;
                int ringA2 = 2 + sides + i;
                int ringB2 = 2 + sides + ((i + 1) % sides);
                triangles[ti++] = 1;
                triangles[ti++] = ringA2;
                triangles[ti++] = ringB2;
            }
            Mesh mesh = new Mesh();
            mesh.name = "Spacefly Crystal";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildQuad()
        {
            Mesh mesh = new Mesh();
            mesh.name = "Spacefly Quad";
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.normals = new[]
            {
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSphere(int lonSegments, int latSegments, float radius)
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
                float ct = Mathf.Cos(theta);
                float st = Mathf.Sin(theta);
                for (int j = 0; j < rows; j++)
                {
                    float v = j / (float)latSegments;
                    float phi = (v - 0.5f) * Mathf.PI;
                    float cp = Mathf.Cos(phi);
                    float sp = Mathf.Sin(phi);
                    Vector3 n = new Vector3(cp * ct, sp, cp * st);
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
            mesh.name = "Spacefly Sphere";
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildRock(int seed)
        {
            System.Random random = new System.Random(seed);
            int lonSegments = 12;
            int latSegments = 8;
            int cols = lonSegments + 1;
            int rows = latSegments + 1;
            Vector3[] vertices = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            int[] triangles = new int[lonSegments * latSegments * 6];
            float phaseA = (float)random.NextDouble() * 6.28f;
            float phaseB = (float)random.NextDouble() * 6.28f;

            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)lonSegments;
                float theta = u * Mathf.PI * 2f;
                for (int j = 0; j < rows; j++)
                {
                    float v = j / (float)latSegments;
                    float phi = (v - 0.5f) * Mathf.PI;
                    Vector3 dir = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi),
                        Mathf.Cos(phi) * Mathf.Sin(theta));
                    float lump = 0.78f + 0.16f * Mathf.Sin(dir.x * 5.3f + phaseA) + 0.14f * Mathf.Sin(dir.y * 7.1f + phaseB)
                        + 0.10f * Mathf.Sin(dir.z * 6.2f + phaseA * 0.5f);
                    int index = i * rows + j;
                    vertices[index] = dir * (0.5f * Mathf.Clamp(lump, 0.55f, 1.08f));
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
            mesh.name = "Spacefly Rock";
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
