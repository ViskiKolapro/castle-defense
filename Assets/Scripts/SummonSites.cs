using UnityEngine;
using System.Collections.Generic;

// Random continuous coordinates. Keep a short reservation across overlapping casts.
internal static class SummonSites {
    struct Spot {internal Vector2 at; internal float until;}
    static readonly List<Spot> used=new List<Spot>(32);
    internal static void Reset()=>used.Clear();
    internal static Vector2 Next(Rect road,WaveSpawner wave){
        float now=Time.time;
        for(int i=used.Count-1;i>=0;i--)if(used[i].until<=now)used.RemoveAt(i);
        float far=road.xMin+road.width*.25f;
        float h=road.height;
        float best=-1;
        Vector2 pick=road.center;
        for(int i=0;i<56;i++){
            float y=Random.Range(road.yMin+.085f*h,road.yMax-.065f*h);
            float near=Mathf.Max(road.xMin,ForestKeep.ContactX(y,road.xMin))+.16f*h;
            if(near>=far)near=Mathf.Lerp(road.xMin,far,.75f);
            var p=new Vector2(Random.Range(near,far),y);
            float score=2;
            foreach(var s in used){
                var d=p-s.at;
                float x=d.x/(.193f*h),dy=d.y/(.127f*h);
                score=Mathf.Min(score,x*x+dy*dy);
            }
            if(score>best){best=score;pick=p;}
            if(best>=1)break;
        }
        used.Add(new Spot{at=pick,until=now+2.25f});
        return pick;
    }
}
