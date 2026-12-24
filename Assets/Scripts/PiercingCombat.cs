using System.Collections.Generic;
using UnityEngine;

// Enemies in this project are moved by Transform and do not have colliders.
// Use a swept segment against their actual body renderer bounds, not homing targets.
public static class PiercingCombat
{
    public struct Hit { public Enemy enemy; public float fraction; }
    struct Body { public Enemy enemy; public Bounds bounds; public Vector2 velocity; }
    static readonly List<Body> bodies = new List<Body>(256);
    // One broad-phase rectangle per moving target for all bolts this frame.
    struct Sweep { public float x0,x1,y0,y1; public Vector2 shift; }
    static readonly List<Sweep> sweeps=new List<Sweep>(256);
    static int cachedFrame = -1;
    static bool lateSnapshot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { cachedFrame = -1; bodies.Clear();sectors.Clear();Tests=Possible=0;Volleys=0; }

    static void Cache(bool late = false)
    {
        if (cachedFrame == Time.frameCount && (!late || lateSnapshot)) return;
        cachedFrame = Time.frameCount; lateSnapshot = late;
        bodies.Clear();sweeps.Clear();
        float dt=Time.deltaTime;
        foreach (Enemy e in EnemyRoster.All)
        {
            if (e == null || e.IsDead) continue;
            var sr=e.BodySprite;
            if (sr == null || sr.sprite == null) continue;
            Bounds b = sr.bounds;
            Vector2 v=e.PiercingVelocity;
            bodies.Add(new Body { enemy=e,bounds=b,velocity=v });
            if(late)
            {
                var min=b.min;var max=b.max;var shift=v*dt;
                sweeps.Add(new Sweep{shift=shift,
                    x0=min.x-Mathf.Max(shift.x,0),x1=max.x-Mathf.Min(shift.x,0),
                    y0=min.y-Mathf.Max(shift.y,0),y1=max.y-Mathf.Min(shift.y,0)});
            }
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
    static readonly System.Comparison<Hit> order=(a,b)=>a.fraction.CompareTo(b.fraction);
    public static void GetHits(Vector2 from, Vector2 to, HashSet<Enemy> seen, List<Hit> result)
    {
        Cache(true); result.Clear();
        float x0=Mathf.Min(from.x,to.x)-.001f,x1=Mathf.Max(from.x,to.x)+.001f;
        float y0=Mathf.Min(from.y,to.y)-.001f,y1=Mathf.Max(from.y,to.y)+.001f;
        Vector2 delta=to-from;
        for(int i=0;i<sweeps.Count;i++)
        {
            var sweep=sweeps[i];
            if(sweep.x0>x1||sweep.x1<x0||sweep.y0>y1||sweep.y1<y0)continue;
            var b=bodies[i];
            if (b.enemy == null || b.enemy.IsDead || !b.enemy.gameObject.activeInHierarchy || seen.Contains(b.enemy)) continue;
            // Bounds are current at the end of this frame. Sweep relative to the enemy's movement.
            Bounds previous = b.bounds;
            previous.center -= (Vector3)sweep.shift;
            if (Intersect(from,delta-sweep.shift,previous, 1f, out float t))
                result.Add(new Hit { enemy = b.enemy, fraction = t });
        }
        if(result.Count>1)result.Sort(order);
    }
    // One 2-degree bin per direction. Keep each actual angle and score in its
    // original order, including duplicates. The bins never quantize a shot.
    static readonly int[] heads=new int[91];
    static readonly List<float> candidates=new List<float>(512);
    struct Sector { public int first,last; public Body body; }
    static readonly List<Sector> sectors=new List<Sector>(256);
    static int[] links=new int[512];
    static float[] scores=new float[512];
    static Vector2[] rays=new Vector2[512];
    static int Bin(float a)=>Mathf.Clamp((int)((a+90f)*.5f),0,90);
    public static long Tests{get;private set;}
    public static long Possible{get;private set;}
    public static int Volleys{get;private set;}
    public static float ChooseAngle(Vector2 origin, float speed, float spread)
    {
        Cache();
        float bestAngle = 0f, bestScore = -1f;
        int count = spread > 0 ? 3 : 1;
        // Regular candidates plus exact led aim angles to centers and near edges.
        candidates.Clear();sectors.Clear();
        for (int i = -68; i <= 68; i += 2) candidates.Add(i);
        foreach (Body b in bodies)
        {
            Vector2 delta = (Vector2)b.bounds.center - origin;
            float distance=delta.magnitude;
            float travel=distance/speed;
            // For a positive closing-speed lower bound, the projectile must
            // pass even the farthest corner by this time. The extra margins
            // handle tangent tests and float rounding. Never shorten hit tests.
            if(b.enemy&&!b.enemy.IsDead)
            {
                float closing=speed-b.velocity.magnitude;
                float horizon=closing>.001f?Mathf.Min(2f,(distance+((Vector2)b.bounds.extents).magnitude+.002f)/closing+.001f):2f;
                Vector2 d=horizon*b.velocity;
                Vector2 low=(Vector2)b.bounds.min-origin+Vector2.Min(d,Vector2.zero)-Vector2.one*.001f;
                Vector2 high=(Vector2)b.bounds.max-origin+Vector2.Max(d,Vector2.zero)+Vector2.one*.001f;
                int left=0,right=heads.Length-1;
                if(high.x<0)right=-1;
                else if(low.x>0)
                {
                    left=Bin(Mathf.Atan2(low.y,low.y<0?low.x:high.x)*Mathf.Rad2Deg-.05f);
                    right=Bin(Mathf.Atan2(high.y,high.y<0?high.x:low.x)*Mathf.Rad2Deg+.05f);
                }
                sectors.Add(new Sector{first=left,last=right,body=b});
            }
            Vector2 led = delta + b.velocity * travel;
            float a = Mathf.Atan2(led.y, led.x) * Mathf.Rad2Deg;
            if (Mathf.Abs(a) > 78f) continue;
            candidates.Add(a);
            if (count == 3) { candidates.Add(a - spread); candidates.Add(a + spread); }
        }
        int n=candidates.Count;
        if(scores.Length<n)
        {
            int size=Mathf.NextPowerOfTwo(n);
            links=new int[size];scores=new float[size];rays=new Vector2[size];
        }
        System.Array.Clear(scores,0,n);
        int tests=0;
        for(int i=0;i<count;i++)
        {
            for(int k=0;k<heads.Length;k++)heads[k]=-1;
            int valid=0;
            for(int k=0;k<n;k++)
            {
                float a=candidates[k];
                if(Mathf.Abs(a)>78f-spread)continue;
                float degrees=a+(count==3?(i-1)*spread:0f);
                float angle=degrees*Mathf.Deg2Rad;
                rays[k]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*speed;
                int bucket=Bin(degrees);
                links[k]=heads[bucket];heads[bucket]=k;valid++;
            }
            Possible+=(long)valid*sectors.Count;
            foreach(var sector in sectors)
            {
                var b=sector.body;
                var lo=b.bounds.min;var hi=b.bounds.max;
                for(int bucket=sector.first;bucket<=sector.last;bucket++)
                    for(int k=heads[bucket];k>=0;k=links[k])
                    {
                        tests++;
                        Vector2 v=rays[k]-b.velocity;
                        float t=0f,end=2f;
                        if(Axis(origin.x,v.x,lo.x,hi.x,ref t,ref end)&&
                           Axis(origin.y,v.y,lo.y,hi.y,ref t,ref end))
                            scores[k]+=1f+.12f/(1f+t);
                    }
            }
        }
        Tests+=tests;Volleys++;
        for(int k=0;k<n;k++)
        {
            float a=candidates[k];
            if(Mathf.Abs(a)>78f-spread)continue;
            float score=scores[k]-Mathf.Abs(a)*.0001f;
            if(score>bestScore){bestScore=score;bestAngle=a;}
        }
        return bestAngle;
    }
}
