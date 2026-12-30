using UnityEngine;
using UnityEngine.Rendering;

public static class RoadDepth
{
    public const int GroundOrder = 19;
    public const int ReferenceOrder = 22;
    public const int BackOrder = 23, FrontOrder = 29;

    public static void ConfigureCamera()
    {
        var camera = Camera.main;
        if(camera == null) return;
        camera.transparencySortMode = TransparencySortMode.CustomAxis;
        camera.transparencySortAxis = Vector3.up;
    }

    public static int Layer(WaveSpawner road){
        if(road && road.enemyPrefab && road.enemyPrefab.TryGetComponent<SpriteRenderer>(out var source))
            return source.sortingLayerID;
        return 0;
    }

    public static SortingGroup Pack(SpriteRenderer body,WaveSpawner road){
        var anchor=new GameObject("Road contact");
        anchor.transform.SetParent(body.transform.parent,false);
        var group=anchor.AddComponent<SortingGroup>();
        group.sortingLayerID=Layer(road);
        body.transform.SetParent(anchor.transform,false);
        body.sortingOrder=0;
        return group;
    }

    public static void Place(SortingGroup group,Vector3 feet,WaveSpawner road){
        group.transform.position=feet;
        int order=Order(feet.y,road);
        if(group.sortingOrder!=order)group.sortingOrder=order;
    }

    public static int Order(float feetY, WaveSpawner road)
    {
        float centre = road != null ? road.roadCenterY : 0f;
        float h = Mathf.Max(.01f, road != null ? road.roadHeight : 4f);
        float front = Mathf.InverseLerp(centre+h*.38f,centre-h*.38f,feetY);
        return Mathf.RoundToInt(Mathf.Lerp(BackOrder, FrontOrder, front));
    }

    public static int LaneCount(WaveSpawner road) => Mathf.Clamp(road != null ? road.roadLaneCount : 7, 3, 15);
    public static float LaneY(WaveSpawner road, int index)
    {
        int count = LaneCount(road);
        float centre = road != null ? road.roadCenterY : 0f;
        float height = Mathf.Max(.01f, road != null ? road.roadHeight : 4f);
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

