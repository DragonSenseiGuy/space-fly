using System;

namespace Spacefly
{
    /// <summary>
    /// Pure scoring and flight rules. Kept free of Unity types so the game's
    /// contract can be checked with plain C# tests as well as in play mode.
    /// </summary>
    public static class SpaceflyRules
    {
        public const float RunDuration = 75f;
        public const float SectorDuration = 25f;
        public const int SectorCount = 3;

        public const int MaxCombo = 8;
        public const int MaxShields = 3;
        public const int StartingBoost = 1;

        public const float RingRadius = 1.75f;
        public const float ShipClearance = 0.35f;
        public const float PerfectRadius = 0.65f;
        public const float DustRadius = 0.75f;
        public const float RockRadius = 0.48f;

        public const float BaseSpeedSlow = 13f;
        public const float BaseSpeedFast = 19f;
        public const float BoostSpeedMultiplier = 1.35f;
        public const float BoostScoreMultiplier = 1.5f;
        public const float BoostDrainPerSecond = 0.20f;
        public const float DustBoostGain = 0.12f;
        public const float RockBoostLoss = 0.25f;

        public const int BaseRingScore = 100;
        public const int PerfectBonus = 50;
        public const int DustScore = 25;
        public const int CompletionBonus = 500;
        public const int ShieldBonus = 250;

        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        public static float TimeLeft(float elapsed)
        {
            float left = RunDuration - elapsed;
            return left > 0f ? left : 0f;
        }

        public static float BaseSpeed(float elapsed)
        {
            return BaseSpeedSlow + (BaseSpeedFast - BaseSpeedSlow) * Clamp01(elapsed / RunDuration);
        }

        public static float SpeedFor(float elapsed, bool boosting)
        {
            return BaseSpeed(elapsed) * (boosting ? BoostSpeedMultiplier : 1f);
        }

        public static int SectorAt(float elapsed)
        {
            if (elapsed < 0f) return 0;
            int sector = (int)(elapsed / SectorDuration);
            if (sector >= SectorCount) return SectorCount - 1;
            return sector;
        }

        /// <summary>0 at the start of a sector, 1 at the end.</summary>
        public static float SectorProgress(float elapsed)
        {
            float within = elapsed - SectorAt(elapsed) * SectorDuration;
            return Clamp01(within / SectorDuration);
        }

        public static bool PassesRing(float dx, float dy, float radius)
        {
            float passRadius = radius - ShipClearance;
            if (passRadius <= 0f) return false;
            return dx * dx + dy * dy <= passRadius * passRadius;
        }

        public static bool IsPerfect(float dx, float dy)
        {
            return dx * dx + dy * dy <= PerfectRadius * PerfectRadius;
        }

        public static bool CollectsDust(float dx, float dy)
        {
            return dx * dx + dy * dy <= DustRadius * DustRadius;
        }

        public static bool HitsRock(float dx, float dy, float rockRadius)
        {
            float hitRadius = rockRadius + ShipClearance;
            return dx * dx + dy * dy <= hitRadius * hitRadius;
        }

        /// <summary>
        /// Advances the combo and returns the points for one ring. A miss is
        /// handled by the caller through <see cref="ComboAfterMiss"/>.
        /// </summary>
        public static int RingScore(int comboBefore, bool perfect, bool boosting, out int newCombo)
        {
            newCombo = Math.Min(MaxCombo, Math.Max(0, comboBefore) + 1);
            int points = BaseRingScore * newCombo;
            if (perfect) points += PerfectBonus * newCombo;
            if (boosting) points = (int)Math.Round(points * BoostScoreMultiplier, MidpointRounding.AwayFromZero);
            return points;
        }

        public static int ComboAfterMiss()
        {
            return 0;
        }

        public static int FinishBonus(bool completed, int shields)
        {
            if (!completed) return 0;
            return CompletionBonus + Math.Max(0, shields) * ShieldBonus;
        }

        public static float BoostAfterDust(float boost)
        {
            return Clamp01(boost + DustBoostGain);
        }

        public static float BoostAfterRock(float boost)
        {
            float value = boost - RockBoostLoss;
            return value > 0f ? value : 0f;
        }

        public static float BoostAfterTick(float boost, float dt)
        {
            float value = boost - BoostDrainPerSecond * dt;
            return value > 0f ? value : 0f;
        }
    }
}
