using System.Collections.Generic;
using UnityEngine;

// Optional future defender. Place this component at its feet and check
// blocksEnemies only for real physical defenders, never incorporeal spirits.
public sealed class RoadBlocker : MonoBehaviour
{
    public bool blocksEnemies = true;
    [Min(.05f)] public float width = .55f;
    [Min(.05f)] public float depth = .45f;
    static readonly HashSet<RoadBlocker> active = new HashSet<RoadBlocker>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){active.Clear();}
    void OnEnable(){active.Add(this);}
    void OnDisable(){active.Remove(this);}

    public static bool LaneBlocked(float fromX,float laneY,float lookAhead,float unitDepth)
    {
        foreach(var b in active)
        {
            if(b==null||!b.blocksEnemies)continue;
            var p=b.transform.position;
            float dx=fromX-p.x;
            if(dx < -b.width*.5f || dx > lookAhead+b.width*.5f)continue;
            if(Mathf.Abs(p.y-laneY)<(b.depth+unitDepth)*.5f)return true;
        }
        return false;
    }
    public static float Avoid(WaveSpawner road,float x,float requestedLane,float depth,float lookAhead)
    {
        if(active.Count==0||!LaneBlocked(x,requestedLane,lookAhead,depth))return requestedLane;
        int origin=RoadDepth.NearestLane(road,requestedLane), count=RoadDepth.LaneCount(road);
        for(int step=1;step<count;step++)
        {
            int lower=origin-step,upper=origin+step;
            if(lower>=0)
            {
                float y=RoadDepth.LaneY(road,lower);
                if(!LaneBlocked(x,y,lookAhead,depth))return y;
            }
            if(upper<count)
            {
                float y=RoadDepth.LaneY(road,upper);
                if(!LaneBlocked(x,y,lookAhead,depth))return y;
            }
        }
        return requestedLane;
    }
}
