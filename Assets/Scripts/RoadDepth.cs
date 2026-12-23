using UnityEngine;
using UnityEngine.Rendering;

// One depth convention for every character whose feet are on the road.
// Ground decals + resting arrows stay below the actors, flying shots stay above.
public static class RoadDepth
{
    public const int GroundOrder = 19;
    public const int ReferenceOrder = 22;
    public const int BackOrder = 23, FrontOrder = 28;

    public static void ConfigureCamera()
    {
        var camera = Camera.main;
        if(camera == null) return;
        camera.transparencySortMode = TransparencySortMode.CustomAxis;
        camera.transparencySortAxis = Vector3.up;
    }

    public static int Order(float feetY, WaveSpawner road)
    {
        float centre = road != null ? road.roadCenterY : 0f;
        float h = Mathf.Max(.01f, road != null ? road.roadHeight : 4f);
        float front = Mathf.Clamp01((centre + h*.5f - feetY)/h);
        return Mathf.RoundToInt(Mathf.Lerp(BackOrder, FrontOrder, front));
    }

    public static int LaneCount(WaveSpawner road) => Mathf.Clamp(road != null ? road.roadLaneCount : 7, 3, 15);
    public static float LaneY(WaveSpawner road, int index)
    {
        int count = LaneCount(road);
        float centre = road != null ? road.roadCenterY : 0f;
        float height = Mathf.Max(.01f, road != null ? road.roadHeight : 4f);
        // Feet stay inside the road instead of touching its painted edges.
        return centre + height * Mathf.Lerp(-.38f,.38f,Mathf.Clamp(index,0,count-1)/(float)(count-1));
    }
    public static int NearestLane(WaveSpawner road,float y)
    {
        int count=LaneCount(road);
        float f=Mathf.InverseLerp(LaneY(road,0),LaneY(road,count-1),y);
        return Mathf.Clamp(Mathf.RoundToInt(f*(count-1)),0,count-1);
    }
    public static float Snap(WaveSpawner road,float y) => LaneY(road,NearestLane(road,y));
}

