using System.Collections.Generic;
using UnityEngine;

// Immutable membership snapshots keep nested damage callbacks safe. Dead units
// are ignored by each query, even during their short death animation.
internal static class EnemyRoster
{
    static readonly List<Enemy> members=new List<Enemy>(256);
    static readonly List<Enemy> picks=new List<Enemy>(256);
    static Enemy[] snapshot;
    static Enemy best;
    static int lastFrame=-1;
    internal static void Reserved(Enemy e){if(e!=best)Changed();}
    internal static void Changed(){lastFrame=-1;best=null;}
    // At the gate, finish the lowest remaining HP first. On the road compare
    // actual wall gaps, not X positions (diagonal wall and different body sizes).
    internal static bool Ahead(Enemy e,Enemy other)
    {
        if(!other)return true;
        int band=e.ThreatBand,previous=other.ThreatBand;
        if(band!=previous)return band<previous;
        if(band==2 && e.WallGap!=other.WallGap)return e.WallGap<other.WallGap;
        return e.ExpectedHealth<other.ExpectedHealth;
    }
    public static Enemy Defend()
    {
        // Reserving on the current best only lowers its remaining health.
        // Once lethal, the very next archer must rescan even in the same frame.
        if(lastFrame==Time.frameCount && (object.ReferenceEquals(best,null) ||
           (best && !best.IsExpectedDead)))return best;
        lastFrame=Time.frameCount;
        best=null;
        foreach(var e in All)
            if(e && !e.IsExpectedDead && Ahead(e,best))best=e;
        return best;
    }
    public static Enemy[] All=>snapshot??(snapshot=members.ToArray());
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){members.Clear();picks.Clear();snapshot=null;Changed();}
    public static void Add(Enemy e){members.Add(e);snapshot=null;Changed();}
    public static void Remove(Enemy e){if(members.Remove(e))snapshot=null;Changed();}
    public static Enemy Pick(bool avoidReserved,bool fallback=false)
    {
        picks.Clear();
        foreach(var e in All)
            if(e && !e.IsDead && (!avoidReserved||!e.IsExpectedDead))picks.Add(e);
        if(picks.Count==0 && avoidReserved && fallback)return Pick(false);
        if(picks.Count==0)return null;
        var choice=picks[Random.Range(0,picks.Count)];
        picks.Clear();return choice;
    }
    public static void Closest(Enemy except,Vector2 from,float radius,out Enemy first,out Enemy second)
    {
        first=second=null;
        float a=float.PositiveInfinity,b=a;float limit=radius*radius;
        foreach(var e in All)
        {
            if(!e||e==except||e.IsDead)continue;
            float d=((Vector2)e.transform.position-from).sqrMagnitude;
            if(d>=b || (radius>0 && d>limit))continue;
            if(d<a){second=first;b=a;first=e;a=d;}
            else {second=e;b=d;}
        }
    }
}
