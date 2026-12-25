using UnityEngine;

namespace DartsProCareer
{
    public struct DartFlightState
    {
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion rotation;
        public Vector3 angularVelocity;
        public float age;
        public bool bounced;
    }

    /// <summary>
    /// Deterministic fixed-step flight model. It deliberately does not use
    /// frame-rate dependent Rigidbody integration for scoring: the same launch
    /// produces the same board position at 30, 60 or 120 FPS.
    /// </summary>
    public class DartFlightModel
    {
        readonly BalanceConfig config;
        public DartFlightState State { get; private set; }
        public float MassKg { get; }
        public const float FixedDelta = 1f / 240f;

        public DartFlightModel(BalanceConfig config, Vector3 start, Vector3 velocity, float massKg, Vector3 angularVelocity)
        {
            this.config = config;
            MassKg = Mathf.Clamp(massKg, 0.012f, 0.040f);
            State = new DartFlightState {
                position = start,
                velocity = velocity,
                rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up),
                angularVelocity = angularVelocity,
                age = 0f,
                bounced = false
            };
        }

        public DartFlightState Step(float deltaTime = FixedDelta)
        {
            var s = State;
            float speed = s.velocity.magnitude;
            // Quadratic air drag. Heavier darts are marginally less affected.
            float drag = config.dragCoefficient * (0.023f / MassKg);
            Vector3 acceleration = new Vector3(0f, -config.gravity, 0f) - s.velocity * (drag * speed);
            s.position += s.velocity * deltaTime + 0.5f * acceleration * deltaTime * deltaTime;
            s.velocity += acceleration * deltaTime;
            s.age += deltaTime;

            // The dart weathervanes into its velocity vector, with a small
            // decaying fishtail from the release.
            if (s.velocity.sqrMagnitude > 0.01f)
            {
                Quaternion aligned = Quaternion.LookRotation(s.velocity.normalized, Vector3.up);
                float fishtail = Mathf.Sin(s.age * 34f) * 0.035f * Mathf.Exp(-s.age * 5.5f);
                Quaternion roll = Quaternion.AngleAxis(fishtail * Mathf.Rad2Deg, s.velocity.normalized);
                s.rotation = roll * aligned;
            }
            State = s;
            return s;
        }

        public void BounceFromBoard(Vector3 hitPoint, System.Random rng)
        {
            var s = State;
            s.bounced = true;
            s.position = hitPoint + new Vector3(0f, 0f, 0.018f);
            float randomX = rng != null ? (float)(rng.NextDouble() - 0.5) : Random.Range(-0.5f, 0.5f);
            s.velocity = new Vector3(randomX * 0.55f, 0.45f, Mathf.Abs(s.velocity.z) * 0.34f);
            s.angularVelocity = new Vector3(7f, randomX * 9f, 4f);
            State = s;
        }

        public void StepBounced(float deltaTime)
        {
            var s = State;
            s.velocity += new Vector3(0f, -config.gravity, 0f) * deltaTime;
            s.position += s.velocity * deltaTime;
            if (s.position.y < 0.035f)
            {
                s.position.y = 0.035f;
                s.velocity.y = Mathf.Abs(s.velocity.y) * 0.28f;
                s.velocity.x *= 0.72f; s.velocity.z *= 0.72f;
                s.angularVelocity *= 0.65f;
            }
            Quaternion spin = Quaternion.Euler(s.angularVelocity * Mathf.Rad2Deg * deltaTime);
            s.rotation = spin * s.rotation;
            s.age += deltaTime;
            State = s;
        }

        public static Vector3 LaunchVelocity(Vector3 start, Vector3 aimPoint, float speed, BalanceConfig config, float lateralVelocity = 0f)
        {
            Vector3 delta = aimPoint - start;
            float horizontalDistance = Mathf.Max(0.1f, Mathf.Abs(delta.z));
            float nominalSpeed = Mathf.Lerp(config.minimumSpeed, config.maximumSpeed, config.idealPower);
            float flightTime = horizontalDistance / Mathf.Max(1f, speed);
            float nominalTime = horizontalDistance / nominalSpeed;
            // Compensate gravity for the ideal power. A weaker or stronger
            // throw therefore lands naturally low or high.
            return new Vector3(
                delta.x / flightTime + lateralVelocity,
                delta.y / flightTime + 0.5f * config.gravity * nominalTime,
                delta.z / flightTime);
        }
    }
}
