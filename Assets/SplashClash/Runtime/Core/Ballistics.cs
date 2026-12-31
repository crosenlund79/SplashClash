using UnityEngine;

namespace SplashClash
{
    /// <summary>Shared by projectiles, trajectory preview and AI, so what is previewed is what flies.</summary>
    public static class Ballistics
    {
        public const float Gravity = 9.81f;

        public static void Step(ref Vector3 pos, ref Vector3 vel, float gravityScale, float dt)
        {
            Vector3 g = Vector3.down * (Gravity * gravityScale);
            pos += vel * dt + g * (0.5f * dt * dt);
            vel += g * dt;
        }

        /// <summary>Launch velocity of fixed speed that lands on the target using the low arc; the 45 degree throw when out of range.</summary>
        public static bool Solve(Vector3 from, Vector3 to, float speed, float gravityScale, out Vector3 velocity)
        {
            Vector3 d = to - from;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            float x = flat.magnitude, g = Gravity * gravityScale, v2 = speed * speed;
            if (x < 0.05f) { velocity = (d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.down) * speed; return true; }
            flat /= x;
            float root = v2 * v2 - g * (g * x * x + 2f * d.y * v2);
            float tan;
            bool reachable = root >= 0f;
            if (reachable) tan = (v2 - Mathf.Sqrt(root)) / (g * x);
            else tan = v2 / (g * x) > 1f ? 1f : Mathf.Clamp(v2 / (g * x), 0.75f, 1f);
            float a = Mathf.Atan(tan);
            velocity = (flat * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * speed;
            return reachable;
        }

        public static float FlightTime(Vector3 from, Vector3 to, Vector3 velocity)
        {
            float h = new Vector2(velocity.x, velocity.z).magnitude;
            return h < 0.1f ? 0.5f : new Vector2(to.x - from.x, to.z - from.z).magnitude / h;
        }
    }
}
