using UnityEngine;

namespace DartsProCareer
{
    public class AimSwaySystem
    {
        readonly BalanceConfig config;
        float phaseA, phaseB, phaseC, phaseD;
        public Vector2 Current { get; private set; }
        public float Amplitude { get; private set; }

        public AimSwaySystem(BalanceConfig config, int seed = 20261224)
        {
            this.config = config;
            var rng = new System.Random(seed);
            phaseA = (float)rng.NextDouble() * 20f;
            phaseB = (float)rng.NextDouble() * 20f;
            phaseC = (float)rng.NextDouble() * 20f;
            phaseD = (float)rng.NextDouble() * 20f;
        }

        public Vector2 Evaluate(float time, PlayerAttributes attr, float fatigue, float pressure, float equipmentStability)
        {
            float stabilityFactor = Mathf.Lerp(1.55f, 0.22f, Mathf.Clamp01(attr.stability / 100f));
            float focusFactor = Mathf.Lerp(1.18f, 0.78f, Mathf.Clamp01(attr.focus / 100f));
            float fatigueFactor = 1f + Mathf.Clamp01(fatigue) * config.fatigueSwayMultiplier;
            float pressureFactor = 1f + Mathf.Clamp01(pressure) * Mathf.Lerp(0.85f, 0.22f, Mathf.Clamp01(attr.focus / 100f));
            float equipmentFactor = Mathf.Clamp(1f - equipmentStability * 0.035f, 0.82f, 1.12f);
            Amplitude = Mathf.Max(config.minimumSwayAmplitude,
                config.baseSwayAmplitude * stabilityFactor * focusFactor * fatigueFactor * pressureFactor * equipmentFactor);

            // Overlapping incommensurate waves: organic hand movement, never a
            // simple random teleport and never completely still.
            float x = Mathf.Sin(time * 1.37f + phaseA) * 0.58f
                    + Mathf.Sin(time * 2.91f + phaseB) * 0.27f
                    + Mathf.Sin(time * 5.13f + phaseC) * 0.15f;
            float y = Mathf.Cos(time * 1.13f + phaseD) * 0.62f
                    + Mathf.Sin(time * 3.37f + phaseA) * 0.25f
                    + Mathf.Cos(time * 4.71f + phaseB) * 0.13f;
            Current = new Vector2(x, y) * Amplitude;
            return Current;
        }
    }

    public class FatigueSystem
    {
        readonly BalanceConfig config;
        public float Value { get; private set; }
        public FatigueSystem(BalanceConfig config, float initial = 0f)
        { this.config = config; Value = Mathf.Clamp01(initial); }

        public void Update(float deltaTime, bool aiming, PlayerAttributes attr, float pressure)
        {
            if (deltaTime <= 0f) return;
            if (aiming)
            {
                float conditioning = Mathf.Lerp(1.35f, 0.55f, Mathf.Clamp01((attr.stability + attr.focus) * 0.005f));
                Value += config.fatigueRate * conditioning * (1f + pressure * 0.45f) * deltaTime;
            }
            else
            {
                float recovery = Mathf.Lerp(0.75f, 1.35f, Mathf.Clamp01(attr.consistency / 100f));
                Value -= config.recoveryRate * recovery * deltaTime;
            }
            Value = Mathf.Clamp(Value, 0f, config.maximumFatigue);
        }
        public void AddThrowEffort(float power) => Value = Mathf.Clamp(Value + 0.006f + power * 0.008f, 0f, config.maximumFatigue);
        public void Reset(float value = 0f) => Value = Mathf.Clamp01(value);
    }

    public static class PressureSystem
    {
        public static float Evaluate(MatchSession session, PlayerAttributes attr)
        {
            if (session == null || session.kind == SessionKind.Training) return 0.08f;
            float pressure = 0.12f + session.opponentAverage / 220f;
            if (session.playerScore <= 170) pressure += 0.18f;
            if (session.playerScore <= 60) pressure += 0.16f;
            if (session.playerLegs == session.legsToWin - 1) pressure += 0.20f;
            if (session.opponentLegs == session.legsToWin - 1) pressure += 0.24f;
            if (session.opponentScore < session.playerScore) pressure += 0.08f;
            pressure *= Mathf.Lerp(1.18f, 0.62f, Mathf.Clamp01(attr.focus / 100f));
            return Mathf.Clamp01(pressure);
        }
    }

    public class PowerSystem
    {
        readonly BalanceConfig config;
        public float Value { get; private set; } = 0.68f;
        public float ConfirmedValue { get; private set; } = 0.68f;
        public bool Charging { get; private set; }
        float direction = 1f;
        float noisePhase;

        public PowerSystem(BalanceConfig config) { this.config = config; }
        public void Begin()
        {
            Charging = true; direction = 1f; Value = 0.34f;
            noisePhase = Random.value * 20f;
        }
        public float Update(float deltaTime, PlayerAttributes attr, float fatigue, float pressure)
        {
            if (!Charging) return Value;
            float control = Mathf.Clamp01(attr.powerControl / 100f);
            float speed = Mathf.Lerp(1.25f, 0.72f, control) * (1f + fatigue * 0.28f + pressure * 0.18f);
            Value += direction * speed * deltaTime;
            // A small hand tremor is visible on the meter; Power Control calms it.
            float tremor = Mathf.Sin(Time.time * 17f + noisePhase) * Mathf.Lerp(0.018f, 0.003f, control) * (1f + fatigue);
            if (Value >= 1f) { Value = 1f; direction = -1f; }
            if (Value <= 0.18f) { Value = 0.18f; direction = 1f; }
            return Mathf.Clamp01(Value + tremor);
        }
        public float Confirm(PlayerAttributes attr, float fatigue, System.Random rng = null)
        {
            Charging = false;
            float sigma = Mathf.Lerp(0.045f, 0.008f, Mathf.Clamp01(attr.powerControl / 100f)) * (1f + fatigue * 0.8f);
            float error = Gaussian(rng) * sigma;
            ConfirmedValue = Mathf.Clamp01(Value + error);
            Value = ConfirmedValue;
            return ConfirmedValue;
        }
        public float SpeedFor(float power) => Mathf.Lerp(config.minimumSpeed, config.maximumSpeed, Mathf.Clamp01(power));
        public float IdealPower => config.idealPower;
        public void Reset() { Charging = false; Value = ConfirmedValue = config.idealPower; }
        static float Gaussian(System.Random rng)
        {
            double u1 = 1.0 - (rng != null ? rng.NextDouble() : Random.value);
            double u2 = 1.0 - (rng != null ? rng.NextDouble() : Random.value);
            return (float)(System.Math.Sqrt(-2.0 * System.Math.Log(u1)) * System.Math.Cos(2.0 * System.Math.PI * u2));
        }
    }
}
