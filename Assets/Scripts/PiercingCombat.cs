using System.Collections.Generic;
using UnityEngine;

// Enemies in this project are moved by Transform and do not have colliders.
// Use a swept segment against their actual body renderer bounds, not homing targets.
public static class PiercingCombat
{
    public struct Hit { public Enemy enemy; public float fraction; }
    struct Body { public Enemy enemy; public Bounds bounds; public Vector2 velocity; }
    static readonly List<Body> bodies = new List<Body>();
    static int cachedFrame = -1;
    static bool lateSnapshot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { cachedFrame = -1; bodies.Clear(); }

    static void Cache(bool late = false)
    {
        if (cachedFrame == Time.frameCount && (!late || lateSnapshot)) return;
        cachedFrame = Time.frameCount; lateSnapshot = late;
        bodies.Clear();
        foreach (Enemy e in Object.FindObjectsByType<Enemy>(FindObjectsInactive.Exclude))
        {
            if (e == null || e.IsDead) continue;
            var sr = e.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) continue;
            Bounds b = sr.bounds;
            bodies.Add(new Body { enemy = e, bounds = b, velocity = e.PiercingVelocity });
        }
    }

    static bool Axis(float origin, float velocity, float min, float max, ref float lo, ref float hi)
    {
        if (Mathf.Abs(velocity) < 0.00001f) return origin >= min && origin <= max;
        float a = (min - origin) / velocity, b = (max - origin) / velocity;
        if (a > b) { float tmp = a; a = b; b = tmp; }
        lo = Mathf.Max(lo, a); hi = Mathf.Min(hi, b);
        return lo <= hi;
    }
    static bool Intersect(Vector2 origin, Vector2 velocity, Bounds box, float maxT, out float t)
    {
        t = 0f; float hi = maxT;
        return Axis(origin.x, velocity.x, box.min.x, box.max.x, ref t, ref hi) &&
               Axis(origin.y, velocity.y, box.min.y, box.max.y, ref t, ref hi);
    }
    public static void GetHits(Vector2 from, Vector2 to, HashSet<Enemy> seen, List<Hit> result)
    {
        Cache(true); result.Clear();
        foreach (Body b in bodies)
        {
            if (b.enemy == null || b.enemy.IsDead || !b.enemy.gameObject.activeInHierarchy || seen.Contains(b.enemy)) continue;
            // Bounds are current at the end of this frame. Sweep relative to the enemy's movement.
            Bounds previous = b.bounds;
            previous.center -= (Vector3)(b.velocity * Time.deltaTime);
            if (Intersect(from, to - from - b.velocity * Time.deltaTime, previous, 1f, out float t))
                result.Add(new Hit { enemy = b.enemy, fraction = t });
        }
        result.Sort((a, b) => a.fraction.CompareTo(b.fraction));
    }
    public static float ChooseAngle(Vector2 origin, float speed, float spread)
    {
        Cache();
        float bestAngle = 0f, bestScore = -1f;
        int count = spread > 0 ? 3 : 1;
        // Regular candidates plus exact led aim angles to centers and near edges.
        var candidates = new List<float>(100 + bodies.Count * 3);
        for (int i = -68; i <= 68; i += 2) candidates.Add(i);
        foreach (Body b in bodies)
        {
            Vector2 delta = (Vector2)b.bounds.center - origin;
            float travel = delta.magnitude / speed;
            Vector2 led = delta + b.velocity * travel;
            float a = Mathf.Atan2(led.y, led.x) * Mathf.Rad2Deg;
            if (Mathf.Abs(a) > 78f) continue;
            candidates.Add(a);
            if (count == 3) { candidates.Add(a - spread); candidates.Add(a + spread); }
        }
        foreach (float a in candidates)
        {
            if (Mathf.Abs(a) > 78f - spread) continue;
            float score = 0;
            for (int i = 0; i < count; i++)
            {
                float angle = (a + (count == 3 ? (i - 1) * spread : 0f)) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                foreach (Body b in bodies)
                {
                    if (b.enemy == null || b.enemy.IsDead) continue;
                    if (Intersect(origin, dir * speed - b.velocity, b.bounds, 2f, out float t))
                        score += 1f + 0.12f / (1f + t);
                }
            }
            score -= Mathf.Abs(a) * 0.0001f;
            if (score > bestScore) { bestScore = score; bestAngle = a; }
        }
        return bestAngle;
    }
}
