using UnityEngine;

namespace Spacefly
{
    /// <summary>
    /// Entry point for Spacefly: Comet Run. It owns the run state machine and
    /// drives the procedural world, hands, HUD, and audio components.
    /// </summary>
    public sealed class SpaceflyGame : MonoBehaviour
    {
        private const float CountdownDuration = 3.0f;
        private const float ResumeCountdownDuration = 2.0f;
        private const float FirstRingZ = 24f;
        private const float RingSpacing = 18f;
        private const float SpawnZ = 78f;
        private const float DeactivateZ = -4f;
        private const float ShipMaxX = 2.1f;
        private const float ShipMaxY = 1.2f;

        private Camera cam;
        private SpaceflyHands hands;
        private SpaceflyWorld world;
        private SpaceflyHud hud;
        private SpaceflyAudio audioSys;

        private GamePhase phase = GamePhase.Menu;
        private float stateTime;
        private float countdown;
        private int lastCountdownNumber;
        private bool resumeAfterCountdown;
        private bool built;

        private float elapsed;
        private float speed;
        private float boostEnergy;
        private bool boosting;
        private Vector2 shipOffset;

        private int score;
        private int bestScore;
        private int combo;
        private int maxCombo;
        private int shields;
        private int ringsPassed;
        private int ringsSeen;
        private int perfects;
        private int dustCollected;
        private int sector;

        private float hitFlash;
        private bool muted;
        private RunSummary lastSummary;

        private System.Random random;
        private RingObject newestRing;
        private bool hasPreviousRing;
        private float lastSpawnedX;
        private float lastSpawnedY;
        private float lastSpawnedZ;
        private int spawnedRingCount;

        private RingObject nextRing;
        private bool hasNextRing;
        private float ringAlignment;
        private Color reticleColor = SpaceflyStyle.White;
        private float reticlePulse;

        private float launchCooldown;
        private float muteCooldown;
        private bool editorSim;

        private void Start()
        {
            Build();
        }

        private void Build()
        {
            cam = Camera.main;
            if (cam == null)
            {
                Camera found = FindFirstObjectByType<Camera>();
                cam = found;
            }
            if (cam == null)
            {
                GameObject cameraGo = new GameObject("Spacefly Camera");
                cam = cameraGo.AddComponent<Camera>();
                cameraGo.AddComponent<AudioListener>();
                cameraGo.tag = "MainCamera";
            }

            Transform handRoot = cam.transform.parent != null ? cam.transform.parent : cam.transform;

            audioSys = gameObject.AddComponent<SpaceflyAudio>();
            audioSys.Build();

            world = gameObject.AddComponent<SpaceflyWorld>();
            world.Build(cam);

            hands = gameObject.AddComponent<SpaceflyHands>();
            hands.Initialize(cam, handRoot);

            hud = gameObject.AddComponent<SpaceflyHud>();
            hud.Build(cam);

            bestScore = PlayerPrefs.GetInt("Spacefly.Best", 0);
            muted = PlayerPrefs.GetInt("Spacefly.Muted", 0) == 1;
            audioSys.SetMuted(muted);
            random = new System.Random(20261229);

            built = true;
            EnterMenu();
        }

        private void Update()
        {
            if (!built) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float time = Time.time;

            PrepareEditorSimulation();
            hands.Tick(dt, time);

            switch (phase)
            {
                case GamePhase.Menu:
                    TickMenu(dt, time);
                    break;
                case GamePhase.Countdown:
                    TickCountdown(dt, time);
                    break;
                case GamePhase.Flying:
                    TickFlying(dt, time);
                    break;
                case GamePhase.Paused:
                    TickPaused(dt, time);
                    break;
                case GamePhase.Finished:
                    TickFinished(dt, time);
                    break;
            }
        }

        private void EnterMenu()
        {
            phase = GamePhase.Menu;
            stateTime = 0f;
            resumeAfterCountdown = false;
            editorSim = false;
            ResetRunState();
            world.ResetPools();
            world.SetTrackOffset(Vector2.zero);
            world.SetReticleVisible(false);
            world.SetCockpitVisible(true);
            world.SetPalette(SpaceflyStyle.Sectors[0], true);
            AlignFlightRoot();
            hands.Recalibrate();
            hands.SetPointer(hands.Left, false, false, 0f);
            hands.SetPointer(hands.Right, false, false, 0f);
            audioSys.SetBoostLevel(0f);
            hud.ShowMenu(MenuMode.Title, default(RunSummary), muted, bestScore);
            hud.SetMuted(muted);
        }

        private void ResetRunState()
        {
            elapsed = 0f;
            speed = 0f;
            boostEnergy = 1f;
            boosting = false;
            shipOffset = Vector2.zero;
            score = 0;
            combo = 0;
            maxCombo = 0;
            shields = SpaceflyRules.MaxShields;
            ringsPassed = 0;
            ringsSeen = 0;
            perfects = 0;
            dustCollected = 0;
            sector = 0;
            hitFlash = 0f;
            random = new System.Random(20261229);
            newestRing = null;
            hasPreviousRing = false;
            lastSpawnedX = 0f;
            lastSpawnedY = 0f;
            lastSpawnedZ = 0f;
            spawnedRingCount = 0;
            nextRing = null;
            hasNextRing = false;
            ringAlignment = 0f;
            reticleColor = SpaceflyStyle.White;
            reticlePulse = 0f;
            launchCooldown = 0f;
            muteCooldown = 0f;
        }

        private void StartCountdown()
        {
            if (phase == GamePhase.Countdown || phase == GamePhase.Flying) return;

            ResetRunState();
            resumeAfterCountdown = false;
            phase = GamePhase.Countdown;
            stateTime = 0f;
            countdown = CountdownDuration;
            lastCountdownNumber = 3;

            AlignFlightRoot();
            world.ResetPools();
            world.SetTrackOffset(Vector2.zero);
            world.SetReticleVisible(true);
            world.SetCockpitVisible(true);
            world.SetPalette(SpaceflyStyle.Sectors[0], true);

            SpawnInitialTrack();
            hands.BeginCountdownCalibration();
            hands.SetPointer(hands.Left, false, false, 0f);
            hands.SetPointer(hands.Right, false, false, 0f);
            audioSys.SetBoostLevel(0f);

            hud.ShowHud();
            hud.SetCountdown("3", SpaceflyStyle.White);
            UpdateTargeting();
            audioSys.PlayBeep();
        }

        private void BeginFlight()
        {
            resumeAfterCountdown = false;
            phase = GamePhase.Flying;
            stateTime = 0f;
            elapsed = 0f;
            speed = SpaceflyRules.BaseSpeedSlow;
            boosting = false;
            boostEnergy = 1f;
            sector = 0;
            hands.EndCountdownCalibration();
            world.SetPalette(SpaceflyStyle.Sectors[0], true);
            hud.SetCountdown("FLY!", SpaceflyStyle.Gold);
            hud.ShowBanner("SECTOR 1  —  " + SpaceflyStyle.Sectors[0].Name, SpaceflyStyle.Sectors[0].Accent, 2.2f);
            audioSys.PlayGo();
        }

        private void TickMenu(float dt, float time)
        {
            stateTime += dt;
            UpdateMenuButtons(dt, time, true);
            if (phase != GamePhase.Menu) return;

            world.Tick(dt, time, 2.6f, 0f, Mathf.Sin(time * 0.35f) * 0.22f, 0f, 0f, SpaceflyStyle.Cyan, 0.2f);
            hud.UpdateMenu(dt, time);

            if (editorSim && stateTime > 1.4f)
            {
                StartCountdown();
            }
        }

        private void TickCountdown(float dt, float time)
        {
            stateTime += dt;
            countdown -= dt;

            if (countdown <= 0f)
            {
                if (resumeAfterCountdown)
                {
                    resumeAfterCountdown = false;
                    phase = GamePhase.Flying;
                    stateTime = 0f;
                    speed = SpaceflyRules.BaseSpeed(elapsed);
                    boosting = false;
                    hands.EndCountdownCalibration();
                    audioSys.PlayGo();
                    hud.SetCountdown("FLY!", SpaceflyStyle.Gold);
                }
                else
                {
                    BeginFlight();
                }
                return;
            }

            int number = Mathf.Max(1, Mathf.CeilToInt(countdown));
            if (number != lastCountdownNumber)
            {
                lastCountdownNumber = number;
                hud.SetCountdown(number.ToString(), SpaceflyStyle.White);
                audioSys.PlayBeep();
            }

            world.SetTrackOffset(shipOffset);
            UpdateTargeting();
            world.Tick(dt, time, 0.45f, 0f, 0f, 0f, 0f, reticleColor, reticlePulse);
            UpdateHudFromState(dt, time);
        }

        private void TickFlying(float dt, float time)
        {
            stateTime += dt;
            elapsed += dt;

            bool wantsBoost = hands.PinchHeld && boostEnergy > 0.015f;
            boosting = wantsBoost;
            if (boosting)
            {
                boostEnergy = SpaceflyRules.BoostAfterTick(boostEnergy, dt);
                if (boostEnergy <= 0f)
                {
                    boostEnergy = 0f;
                    boosting = false;
                }
            }

            speed = Mathf.MoveTowards(speed, SpaceflyRules.SpeedFor(elapsed, boosting), 22f * dt);

            Vector2 targetOffset = new Vector2(hands.Steer.x * ShipMaxX, hands.Steer.y * ShipMaxY);
            shipOffset = Vector2.Lerp(shipOffset, targetOffset, 1f - Mathf.Exp(-dt * 10f));
            world.SetTrackOffset(shipOffset);

            float dz = speed * dt;
            for (int i = 0; i < world.Rings.Count; i++)
            {
                if (world.Rings[i].Active) world.Rings[i].Z -= dz;
            }
            for (int i = 0; i < world.Dusts.Count; i++)
            {
                if (world.Dusts[i].Active) world.Dusts[i].Z -= dz;
            }
            for (int i = 0; i < world.Rocks.Count; i++)
            {
                if (world.Rocks[i].Active) world.Rocks[i].Z -= dz;
            }

            if (newestRing != null && newestRing.Active && newestRing.Z <= SpawnZ - RingSpacing)
            {
                SpawnNextRing();
            }

            for (int i = 0; i < world.Rings.Count; i++)
            {
                RingObject ring = world.Rings[i];
                if (ring.Active && !ring.Evaluated && ring.Z <= 0f)
                {
                    EvaluateRing(ring);
                }
            }

            for (int i = 0; i < world.Dusts.Count; i++)
            {
                DustObject dust = world.Dusts[i];
                if (dust.Active && !dust.Collected && dust.Z <= 0f)
                {
                    EvaluateDust(dust);
                }
            }

            for (int i = 0; i < world.Rocks.Count; i++)
            {
                RockObject rock = world.Rocks[i];
                if (rock.Active && !rock.Hit && rock.Z <= 0f)
                {
                    EvaluateRock(rock);
                    if (shields <= 0)
                    {
                        FinishRun(false);
                        return;
                    }
                }
            }

            for (int i = 0; i < world.Rings.Count; i++)
            {
                RingObject ring = world.Rings[i];
                if (ring.Active && ring.Z < DeactivateZ) ring.Deactivate();
            }
            for (int i = 0; i < world.Dusts.Count; i++)
            {
                DustObject dust = world.Dusts[i];
                if (dust.Active && dust.Z < DeactivateZ) dust.Deactivate();
            }
            for (int i = 0; i < world.Rocks.Count; i++)
            {
                RockObject rock = world.Rocks[i];
                if (rock.Active && rock.Z < DeactivateZ) rock.Deactivate();
            }

            int newSector = SpaceflyRules.SectorAt(elapsed);
            if (newSector != sector)
            {
                sector = newSector;
                world.SetPalette(SpaceflyStyle.Sectors[sector], false);
                hud.ShowBanner("SECTOR " + (sector + 1) + "  —  " + SpaceflyStyle.Sectors[sector].Name,
                    SpaceflyStyle.Sectors[sector].Accent, 2.4f);
            }

            hitFlash = Mathf.Max(0f, hitFlash - dt * 2.2f);
            UpdateTargeting();

            float bank = shipOffset.x / ShipMaxX;
            float pitch = shipOffset.y / ShipMaxY;
            world.Tick(dt, time, speed, boosting ? 1f : 0f, bank, pitch, hitFlash, reticleColor,
                Mathf.Clamp01(reticlePulse + (boosting ? 0.35f : 0f)));
            audioSys.SetBoostLevel(boosting ? 1f : 0f);

            if (stateTime > 0.65f) hud.SetCountdown(string.Empty, SpaceflyStyle.White);
            UpdateHudFromState(dt, time);

            if (elapsed >= SpaceflyRules.RunDuration)
            {
                elapsed = SpaceflyRules.RunDuration;
                FinishRun(true);
            }
        }

        private void TickPaused(float dt, float time)
        {
            stateTime += dt;
            UpdateMenuButtons(dt, time, true);
            if (phase != GamePhase.Paused) return;

            world.Tick(dt, time, 0.35f, 0f, 0f, 0f, 0f, SpaceflyStyle.Cyan, 0.15f);
            hud.UpdateMenu(dt, time);

            if (editorSim && stateTime > 0.9f)
            {
                ResumeFromPause();
            }
        }

        private void TickFinished(float dt, float time)
        {
            stateTime += dt;
            UpdateMenuButtons(dt, time, true);
            if (phase != GamePhase.Finished) return;

            world.Tick(dt, time, 1.8f, 0f, Mathf.Sin(time * 0.3f) * 0.2f, 0f, 0f, SpaceflyStyle.Gold, 0.2f);
            hud.UpdateMenu(dt, time);

            if (editorSim && stateTime > 4.5f)
            {
                StartCountdown();
            }
        }

        private void PauseGame()
        {
            if (!built) return;
            if (phase != GamePhase.Flying && phase != GamePhase.Countdown) return;

            phase = GamePhase.Paused;
            stateTime = 0f;
            boosting = false;
            speed = 0f;
            audioSys.SetBoostLevel(0f);
            hands.Recalibrate();
            hands.SetPointer(hands.Left, false, false, 0f);
            hands.SetPointer(hands.Right, false, false, 0f);
            world.SetReticleVisible(false);
            hud.ShowMenu(MenuMode.Paused, default(RunSummary), muted, bestScore);
        }

        private void ResumeFromPause()
        {
            if (phase != GamePhase.Paused) return;

            resumeAfterCountdown = true;
            phase = GamePhase.Countdown;
            stateTime = 0f;
            countdown = ResumeCountdownDuration;
            lastCountdownNumber = 2;
            AlignFlightRoot();
            world.SetTrackOffset(shipOffset);
            world.SetReticleVisible(true);
            hands.BeginCountdownCalibration();
            hands.SetPointer(hands.Left, false, false, 0f);
            hands.SetPointer(hands.Right, false, false, 0f);
            audioSys.SetBoostLevel(0f);
            hud.ShowHud();
            hud.SetCountdown("2", SpaceflyStyle.White);
            UpdateTargeting();
            audioSys.PlayBeep();
        }

        private void FinishRun(bool completed)
        {
            if (phase == GamePhase.Finished) return;

            phase = GamePhase.Finished;
            stateTime = 0f;
            boosting = false;
            speed = 0f;

            int bonus = SpaceflyRules.FinishBonus(completed, shields);
            score += bonus;

            bool newBest = score > bestScore;
            if (newBest)
            {
                bestScore = score;
                PlayerPrefs.SetInt("Spacefly.Best", bestScore);
                PlayerPrefs.Save();
            }

            lastSummary = new RunSummary
            {
                Score = score,
                Best = bestScore,
                NewBest = newBest,
                RingsPassed = ringsPassed,
                RingsSeen = ringsSeen,
                Perfects = perfects,
                Stardust = dustCollected,
                MaxCombo = maxCombo,
                Shields = shields,
                Completed = completed,
                Bonus = bonus
            };

            world.ResetPools();
            world.SetTrackOffset(Vector2.zero);
            world.SetReticleVisible(false);
            world.SetPalette(SpaceflyStyle.Sectors[sector], false);
            hands.Recalibrate();
            hands.SetPointer(hands.Left, false, false, 0f);
            hands.SetPointer(hands.Right, false, false, 0f);
            audioSys.SetBoostLevel(0f);
            if (completed) audioSys.PlayFinish();
            else audioSys.PlayMiss();
            hud.ShowMenu(MenuMode.Results, lastSummary, muted, bestScore);
            hud.SetMuted(muted);
        }

        private void UpdateTargeting()
        {
            RingObject best = null;
            for (int i = 0; i < world.Rings.Count; i++)
            {
                RingObject ring = world.Rings[i];
                ring.IsTarget = false;
                if (ring.Active && !ring.Evaluated && ring.Z > -0.5f)
                {
                    if (best == null || ring.Z < best.Z) best = ring;
                }
            }

            nextRing = best;
            hasNextRing = best != null;
            if (!hasNextRing)
            {
                ringAlignment = 0f;
                reticleColor = SpaceflyStyle.White;
                reticlePulse = 0f;
                return;
            }

            best.IsTarget = true;
            float dx = best.X - shipOffset.x;
            float dy = best.Y - shipOffset.y;
            ringAlignment = Mathf.Sqrt(dx * dx + dy * dy);
            if (ringAlignment <= SpaceflyRules.PerfectRadius)
            {
                reticleColor = SpaceflyStyle.Gold;
                reticlePulse = 1f;
            }
            else if (ringAlignment <= SpaceflyRules.RingRadius - SpaceflyRules.ShipClearance)
            {
                reticleColor = SpaceflyStyle.Mint;
                reticlePulse = 0.6f;
            }
            else
            {
                reticleColor = SpaceflyStyle.Sectors[sector].Primary;
                reticlePulse = 0.2f;
            }
        }

        private void EvaluateRing(RingObject ring)
        {
            ring.Evaluated = true;
            ringsSeen++;

            float dx = ring.X - shipOffset.x;
            float dy = ring.Y - shipOffset.y;
            if (SpaceflyRules.PassesRing(dx, dy, ring.Radius))
            {
                bool perfect = SpaceflyRules.IsPerfect(dx, dy);
                int newCombo;
                int points = SpaceflyRules.RingScore(combo, perfect, boosting, out newCombo);
                combo = newCombo;
                if (combo > maxCombo) maxCombo = combo;
                score += points;
                ringsPassed++;
                if (perfect) perfects++;

                ring.Flash = 1f;
                audioSys.PlayChime(combo);
                if (perfect) audioSys.PlayPerfect();

                Color burstColor = perfect ? SpaceflyStyle.Gold : SpaceflyStyle.Sectors[sector].Primary;
                world.Burst(new Vector3(dx, dy, 1.35f), burstColor, perfect ? 16 : 10, perfect ? 3.2f : 2.3f);
                hud.ShowPopup((perfect ? "PERFECT  +" : "+") + points,
                    perfect ? SpaceflyStyle.Gold : SpaceflyStyle.White, 146f);
                reticlePulse = 1f;
            }
            else
            {
                combo = 0;
                audioSys.PlayMiss();
                hud.ShowPopup("MISS", SpaceflyStyle.Coral, 140f);
                reticlePulse = 0f;
            }
        }

        private void EvaluateDust(DustObject dust)
        {
            float dx = dust.X - shipOffset.x;
            float dy = dust.Y - shipOffset.y;
            if (!SpaceflyRules.CollectsDust(dx, dy)) return;

            dust.Collected = true;
            dust.Deactivate();
            dustCollected++;
            score += SpaceflyRules.DustScore;
            boostEnergy = SpaceflyRules.BoostAfterDust(boostEnergy);
            audioSys.PlayDust();
            Color dustColor = SpaceflyStyle.Sectors[sector].Dust;
            hud.ShowPopup("STARDUST  +" + SpaceflyRules.DustScore, dustColor, 120f);
            world.Burst(new Vector3(dx, dy, 1.35f), dustColor, 8, 1.8f);
        }

        private void EvaluateRock(RockObject rock)
        {
            float dx = rock.X - shipOffset.x;
            float dy = rock.Y - shipOffset.y;
            if (!SpaceflyRules.HitsRock(dx, dy, rock.Radius)) return;

            rock.Hit = true;
            rock.Deactivate();
            shields = Mathf.Max(0, shields - 1);
            combo = 0;
            boostEnergy = SpaceflyRules.BoostAfterRock(boostEnergy);
            hitFlash = 1f;
            audioSys.PlayHit();
            hud.ShowPopup("SHIELD  -1", SpaceflyStyle.Coral, 150f);
            world.Burst(new Vector3(dx, dy, 1.35f), SpaceflyStyle.Coral, 18, 3.5f);
        }

        private void SpawnInitialTrack()
        {
            newestRing = null;
            hasPreviousRing = false;
            spawnedRingCount = 0;

            SpawnRingAt(FirstRingZ, 0f, 0f);
            SpawnRingAt(FirstRingZ + RingSpacing, 0.8f, 0.25f);
            SpawnRingAt(FirstRingZ + RingSpacing * 2f, -0.8f, -0.2f);
            SpawnRingAt(SpawnZ, 0.6f, 0.5f);
        }

        private void SpawnNextRing()
        {
            if (newestRing == null) return;

            float newZ = newestRing.Z + RingSpacing;
            float nx = Mathf.Clamp(newestRing.X + NextRange(-0.95f, 0.95f), -1.7f, 1.7f);
            float ny = Mathf.Clamp(newestRing.Y + NextRange(-0.65f, 0.65f), -0.95f, 0.95f);
            SpawnRingAt(newZ, nx, ny);
        }

        private RingObject SpawnRingAt(float z, float x, float y)
        {
            RingObject ring = null;
            for (int i = 0; i < world.Rings.Count; i++)
            {
                if (!world.Rings[i].Active)
                {
                    ring = world.Rings[i];
                    break;
                }
            }
            if (ring == null) return null;

            ring.SetPose(x, y, z, SpaceflyRules.RingRadius);

            if (hasPreviousRing)
            {
                SpawnDustBetween(lastSpawnedX, lastSpawnedY, lastSpawnedZ, x, y, z);

                float predictedPass = elapsed + z / 18f;
                int predictedSector = SpaceflyRules.SectorAt(Mathf.Min(SpaceflyRules.RunDuration - 0.01f, predictedPass));
                if (spawnedRingCount >= 6 && predictedSector >= 1 && (spawnedRingCount % 2 == 0 || predictedSector >= 2))
                {
                    SpawnRockBesideRing(x, y, z);
                }
            }

            lastSpawnedX = x;
            lastSpawnedY = y;
            lastSpawnedZ = z;
            hasPreviousRing = true;
            spawnedRingCount++;
            newestRing = ring;
            return ring;
        }

        private void SpawnDustBetween(float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax;
            float dy = by - ay;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            float px = length > 0.01f ? -dy / length : 1f;
            float py = length > 0.01f ? dx / length : 0f;
            float side = (spawnedRingCount % 2 == 0) ? 1f : -1f;

            for (int k = 0; k < 2; k++)
            {
                float t = k == 0 ? 0.34f : 0.67f;
                float offset = (k == 0 ? 0.82f : -0.82f) * side;
                float x = Mathf.Clamp(Mathf.Lerp(ax, bx, t) + px * offset, -1.75f, 1.75f);
                float y = Mathf.Clamp(Mathf.Lerp(ay, by, t) + py * offset, -1.0f, 1.0f);
                float z = Mathf.Lerp(az, bz, t);

                DustObject dust = null;
                for (int i = 0; i < world.Dusts.Count; i++)
                {
                    if (!world.Dusts[i].Active)
                    {
                        dust = world.Dusts[i];
                        break;
                    }
                }
                if (dust != null) dust.SetPose(x, y, z);
            }
        }

        private void SpawnRockBesideRing(float ringX, float ringY, float ringZ)
        {
            float angle = NextFloat() * Mathf.PI * 2f;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float radius = 1.88f + NextFloat() * 0.20f;
                float x = ringX + Mathf.Cos(angle) * radius;
                float y = ringY + Mathf.Sin(angle) * radius;
                if (x >= -1.95f && x <= 1.95f && y >= -1.15f && y <= 1.15f)
                {
                    float dx = x - ringX;
                    float dy = y - ringY;
                    if (dx * dx + dy * dy >= 1.78f * 1.78f)
                    {
                        RockObject rock = null;
                        for (int i = 0; i < world.Rocks.Count; i++)
                        {
                            if (!world.Rocks[i].Active)
                            {
                                rock = world.Rocks[i];
                                break;
                            }
                        }
                        if (rock != null)
                        {
                            rock.SetPose(x, y, ringZ + NextRange(-0.6f, 0.6f), SpaceflyRules.RockRadius);
                        }
                        return;
                    }
                }
                angle += 2.399963f;
            }
        }

        private void UpdateHudFromState(float dt, float time)
        {
            float timeLeft = SpaceflyRules.TimeLeft(elapsed);
            hud.UpdateHud(dt, timeLeft, score, bestScore, combo, shields, boostEnergy, boosting, sector,
                SpaceflyStyle.Sectors[sector].Name, ringAlignment, hasNextRing, hands.RealTracked, hands.BothTracked,
                hands.Calibrated, phase == GamePhase.Countdown, editorSim || hands.Simulated, hitFlash);
        }

        private void UpdateMenuButtons(float dt, float time, bool allowClicks)
        {
            launchCooldown = Mathf.Max(0f, launchCooldown - dt);
            muteCooldown = Mathf.Max(0f, muteCooldown - dt);

            bool leftHover = false;
            bool rightHover = false;
            bool launchClicked = false;
            bool muteClicked = false;

            for (int b = 0; b < hud.Buttons.Count; b++)
            {
                MenuButton button = hud.Buttons[b];
                bool hover = false;
                Color hoverColor = Color.white;
                bool click = false;
                float cooldown = button.Id == "launch" ? launchCooldown : muteCooldown;

                for (int h = 0; h < 2; h++)
                {
                    SpaceflyHands.HandState hand = h == 0 ? hands.Left : hands.Right;
                    if (!hand.Tracked) continue;

                    bool handHover = false;
                    bool handClick = false;

                    float pokeDistance = Vector3.Distance(hand.IndexTip, button.Center);
                    if (pokeDistance <= button.Radius + 0.08f)
                    {
                        handHover = true;
                        if (allowClicks && cooldown <= 0f) handClick = true;
                    }

                    Vector3 dir = hand.AimRotation * Vector3.forward;
                    Vector3 toCenter = button.Center - hand.AimPosition;
                    float along = Vector3.Dot(toCenter, dir);
                    if (along > 0.05f && along < 5.5f)
                    {
                        float perpendicular = Vector3.Cross(dir, toCenter).magnitude;
                        if (perpendicular <= button.HitRadius)
                        {
                            handHover = true;
                            if (allowClicks && hand.PinchStarted && cooldown <= 0f) handClick = true;
                        }
                    }

                    if (handHover)
                    {
                        hover = true;
                        hoverColor = hand.Color;
                        if (h == 0) leftHover = true;
                        else rightHover = true;
                    }
                    if (handClick) click = true;
                }

                hud.SetButtonHover(button, hover, hoverColor);
                if (click)
                {
                    if (button.Id == "launch")
                    {
                        launchClicked = true;
                        launchCooldown = 0.65f;
                    }
                    else
                    {
                        muteClicked = true;
                        muteCooldown = 0.65f;
                    }
                    hud.PulseButton(button);
                }
            }

            bool menuVisible = phase == GamePhase.Menu || phase == GamePhase.Paused || phase == GamePhase.Finished;
            hands.SetPointer(hands.Left, menuVisible, leftHover, 2.8f);
            hands.SetPointer(hands.Right, menuVisible, rightHover, 2.8f);

            if (!allowClicks || editorSim) return;

            if (muteClicked) ToggleMute();
            if (launchClicked)
            {
                audioSys.PlayClick();
                if (phase == GamePhase.Menu || phase == GamePhase.Finished) StartCountdown();
                else if (phase == GamePhase.Paused) ResumeFromPause();
            }
        }

        private void ToggleMute()
        {
            muted = !muted;
            audioSys.SetMuted(muted);
            PlayerPrefs.SetInt("Spacefly.Muted", muted ? 1 : 0);
            PlayerPrefs.Save();
            hud.SetMuted(muted);
            if (!muted) audioSys.PlayClick();
        }

        private void AlignFlightRoot()
        {
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            world.SetFlightTransform(cam.transform.position, Quaternion.LookRotation(forward, Vector3.up));
        }

        private void PrepareEditorSimulation()
        {
            editorSim = false;
#if UNITY_EDITOR
            if (hands == null) return;
            if (hands.RealTracked) return;

            editorSim = true;
            Vector2 steer = Vector2.zero;
            bool pinch = false;

            if (phase == GamePhase.Flying)
            {
                RingObject target = null;
                for (int i = 0; i < world.Rings.Count; i++)
                {
                    RingObject ring = world.Rings[i];
                    if (ring.Active && !ring.Evaluated && ring.Z > -0.5f)
                    {
                        if (target == null || ring.Z < target.Z) target = ring;
                    }
                }
                if (target != null)
                {
                    float wobble = Mathf.Sin(Time.time * 1.7f) * 0.06f;
                    steer = new Vector2(
                        Mathf.Clamp(target.X / ShipMaxX + wobble, -1f, 1f),
                        Mathf.Clamp(target.Y / ShipMaxY + wobble * 0.5f, -1f, 1f));
                }
                pinch = boostEnergy > 0.18f && Mathf.Sin(Time.time * 0.85f + 0.4f) > 0.25f;
            }

            hands.Simulate(steer, pinch);
#endif
        }

        private float NextFloat()
        {
            return (float)random.NextDouble();
        }

        private float NextRange(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) PauseGame();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PauseGame();
        }
    }
}
