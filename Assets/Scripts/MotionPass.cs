using UnityEngine;
using System.Collections.Generic;

// Render clock for cosmetic animation. Gameplay still runs on scaled time.
[DefaultExecutionOrder(31500)]
public sealed class MotionPass : MonoBehaviour
{
    static MotionPass instance;
    static int tick=-1;
    static double clock;
    public static float Step=>Mathf.Min(Time.deltaTime,Mathf.Min(Time.unscaledDeltaTime*1.38f,.05f));
    public static float Now
    {
        get
        {
            if(tick!=Time.frameCount){tick=Time.frameCount;clock+=Step;}
            return (float)clock;
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState(){tick=-1;clock=0;instance=null;}
    const int Limit=192;
    readonly List<Vector3> points=new List<Vector3>(Limit*4);
    readonly List<Color32> colors=new List<Color32>(Limit*4);
    readonly List<int> triangles=new List<int>(Limit*6);
    static readonly Color[] inks={
        new Color(.49f,.32f,.17f,.35f),new Color(1,.76f,.27f,.51f),
        new Color(.73f,.91f,1,.48f),new Color(.42f,.86f,1,.52f),new Color(1,.48f,.12f,.58f)};
    Mesh mesh;
    MeshRenderer ink;
    Material material;
    void Awake()
    {
        var shader=Resources.Load<Shader>("CastleWorld/ShotSweep");
        if(!shader || !shader.isSupported){enabled=false;return;}
        mesh=new Mesh{name="Flight paths"};
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        ink=gameObject.AddComponent<MeshRenderer>();
        ink.sortingOrder=32;
        ink.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        ink.receiveShadows=false;
        material=new Material(shader){hideFlags=HideFlags.DontSave};
        ink.sharedMaterial=material;
    }
    public static void Sweep(Vector3 from,Vector3 to,int kind)
    {
        if(Time.timeScale<=1.01f)return;
        Vector3 axis=to-from;
        axis.z=0;
        float distance=axis.magnitude;
        if(distance<.075f || distance>6f)return;
        if(!instance)instance=new GameObject("Continuous flight").AddComponent<MotionPass>();
        if(instance.enabled && instance.points.Count<Limit*4)instance.Push(to,axis/distance,distance,kind);
    }
    // A tapered stroke bridges a fraction of the displacement inside this frame.
    // No trail objects or copies of the projectile are left behind.
    void Push(Vector3 tip,Vector3 dir,float length,int kind)
    {
        int n=points.Count;
        float width=kind<2?.014f:kind==4?.052f:.031f;
        Vector3 edge=new Vector3(-dir.y,dir.x,0)*width;
        Vector3 tail=tip-dir*Mathf.Min(length*.99f,2.3f);
        Color c=inks[kind];
        c.a*=Mathf.SmoothStep(0,1,(length-.065f)*4.4f);
        Color clear=c;clear.a=0;
        points.Add(tail-edge*.14f);points.Add(tail+edge*.14f);
        points.Add(tip+edge);points.Add(tip-edge);
        colors.Add(clear);colors.Add(clear);colors.Add(c);colors.Add(c);
        triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
        triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
    }
    void LateUpdate()
    {
        if(tick!=Time.frameCount){tick=Time.frameCount;clock+=Step;}
        ink.enabled=points.Count>0;
        if(!ink.enabled)return;
        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0,true);
        points.Clear();colors.Clear();triangles.Clear();
    }
    void OnDestroy()
    {
        if(instance==this)instance=null;
        if(material)Destroy(material);
        if(mesh)Destroy(mesh);
    }
}
