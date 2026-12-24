using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Visual only: the owning combat code remains the sole source of damage.
// One continuous shader per ground patch and a few depth layers of flowing fire.
// Sparks and smoke use a compact, recycled particle pool, not physics objects.
public sealed class FireMageGroundFireVfx : MonoBehaviour
{
    sealed class Surface
    {
        public SpriteRenderer renderer;
        public MaterialPropertyBlock props;
    }
    sealed class Particle
    {
        public SpriteRenderer renderer;
        public float x,y,phase,seed,size;
        public bool smoke;
    }
    static readonly int Wall=Shader.PropertyToID("_KeepWall"),Mode=Shader.PropertyToID("_Mode"),Shape=Shader.PropertyToID("_Shape"),
        Size=Shader.PropertyToID("_Size"),Timing=Shader.PropertyToID("_Timing"),
        Range=Shader.PropertyToID("_Range"),Seed=Shader.PropertyToID("_Seed"),Strength=Shader.PropertyToID("_Strength");
    readonly List<Surface> surfaces=new List<Surface>();
    readonly List<Particle> particles=new List<Particle>();
    // Shared GPU resources, warmed in loading instead of inside the first cast.
    static Material sharedFireMaterial,edgeMaterial;
    static MaterialPropertyBlock edgeProps;
    public static void ClipSprite(SpriteRenderer sr)
    {
        if(!ForestKeep.Active||!sr)return;
        if(!edgeMaterial)
        {
            var shader=Resources.Load<Shader>("CastleWorld/WorldSprite");
            if(!shader||!shader.isSupported)return;
            edgeMaterial=new Material(shader){name="Gate · cropped effects",hideFlags=HideFlags.DontSave};
            edgeProps=new MaterialPropertyBlock();
        }
        sr.sharedMaterial=edgeMaterial;
        sr.GetPropertyBlock(edgeProps);
        edgeProps.SetVector(Wall,ForestKeep.FireBoundary);
        edgeProps.SetFloat("_CDKind",-1);
        sr.SetPropertyBlock(edgeProps);
    }
    static Sprite sharedQuad;
    static bool warned;
    Material mat;
    Sprite quad;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetShared(){if(edgeMaterial)Destroy(edgeMaterial);edgeMaterial=null;edgeProps=null;sharedFireMaterial=null;sharedQuad=null;warned=false;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void WarmUpAtLoad(){EnsureShared();}
    static bool EnsureShared()
    {
        if(sharedFireMaterial!=null&&sharedQuad!=null)return true;
        var shader=Resources.Load<Shader>("ForestKeep/KeepGroundFire");
        if(shader==null||!shader.isSupported){
            if(!warned){warned=true;Debug.LogWarning("Fire Mage: living fire shader unavailable; using sprite fallback.");}
            return false;
        }
        sharedFireMaterial=new Material(shader){name="Living Ground Fire Shared"};
        var white=Texture2D.whiteTexture;
        sharedQuad=Sprite.Create(white,new Rect(0,0,white.width,white.height),new Vector2(.5f,.5f),white.height,0,SpriteMeshType.FullRect);
        // Compile/warm the single pass before the wave, where supported.
        try{sharedFireMaterial.SetPass(0);}catch(System.Exception e){Debug.LogWarning("Fire Mage shader warm-up: "+e.Message);}
        return true;
    }
    Rect area;
    float start,travel,duration,z;
    int layer;
    WaveSpawner road;
    bool ellipse,ready;
    static float Hash(float s){float f=Mathf.Sin(s*35.721f+16.128f)*43758.5453f;return f-Mathf.Floor(f);}

    public static bool Attach(Transform parent,Rect bounds,bool oval,float ignition,float sweep,float lifetime,float worldZ,int sortingLayer,int sortingOrder,float flameStrength=1f)
    {
        if(bounds.width<=.01f||bounds.height<=.01f||lifetime<=0)return false;
        if(!EnsureShared())return false;
        var go=new GameObject("LivingGroundFire");go.transform.SetParent(parent,false);
        var fx=go.AddComponent<FireMageGroundFireVfx>();
        fx.Configure(bounds,oval,ignition,sweep,lifetime,worldZ,sortingLayer,sortingOrder,flameStrength);
        return true;
    }
    void Configure(Rect bounds,bool oval,float ignition,float sweep,float lifetime,float worldZ,int sortingLayer,int sortingOrder,float flameStrength)
    {
        area=bounds;ellipse=oval;start=ignition;travel=Mathf.Max(0,sweep);duration=lifetime;z=worldZ;
        layer=sortingLayer;road=FindRoad();
        mat=sharedFireMaterial;quad=sharedQuad;

        // The soil always stays below characters. Do not group it with the fire:
        // the old root SortingGroup forced every tongue behind every enemy.
        SurfaceAt("Charred earth",area.center,area.size,0,RoadDepth.GroundOrder,0,1,71.3f,1);
        int lanes=RoadDepth.LaneCount(road);
        float laneStep=Mathf.Max(.12f,(RoadDepth.LaneY(road,lanes-1)-RoadDepth.LaneY(road,0))/(lanes-1));
        float cell;
        if(!ellipse)
        {
            // One fire bank in front of each actual lane, plus soft edge banks.
            // Sorting is evaluated at the feet of each bank, not its tall tip.
            cell=laneStep;
            for(int row=0;row<lanes;row++)
            {
                float laneY=RoadDepth.LaneY(road,row);
                if(laneY<area.yMin||laneY>area.yMax)continue;
                float baseY=Mathf.Max(area.yMin+.015f,laneY-cell*.24f);
                float seed=18.1f+row*21.7f;
                FlameRow(baseY,cell*(.94f+.37f*Hash(seed)),seed,flameStrength*(.90f+.1f*Hash(seed+3)));
            }
            FlameRow(area.yMin+cell*.09f,cell*.68f,343.8f,flameStrength*.73f);
            FlameRow(area.yMax-cell*.18f,cell*.75f,407.3f,flameStrength*.69f);
        }
        else
        {
            // Meteor craters use the same depth convention, clipped to their ellipse.
            int rows=Mathf.Clamp(Mathf.CeilToInt(area.height/laneStep),2,9);
            cell=area.height/rows;
            for(int row=0;row<rows;row++)
                FlameRow(area.yMin+(row+.15f)*cell,cell,18.1f+row*21.7f,flameStrength);
        }
        int embers=Mathf.Clamp(Mathf.CeilToInt(area.width*area.height*1.35f*flameStrength),5,65);
        int smoke=Mathf.Clamp(embers/4,2,14);
        for(int i=0;i<embers+smoke;i++)
        {
            bool isSmoke=i>=embers;float seed=25.2f+i*12.913f;
            float x=Hash(seed),y=Hash(seed+2.5f);
            if(ellipse){float a=Hash(seed+1)*Mathf.PI*2;float r=Mathf.Sqrt(Hash(seed+9))*.88f;x=.5f+Mathf.Cos(a)*r*.5f;y=.5f+Mathf.Sin(a)*r*.5f;}
            // Wisps and sparks float in front of bodies but never in front of the HUD.
            var sr=Renderer(isSmoke?"Rising smoke":"Flying ember",RoadDepth.FrontOrder+1);
            var props=new MaterialPropertyBlock();props.SetVector(Wall,ForestKeep.FireBoundary);props.SetFloat(Mode,isSmoke?3:2);props.SetFloat(Seed,seed);
            sr.SetPropertyBlock(props);sr.enabled=false;
            particles.Add(new Particle{renderer=sr,x=x,y=y,phase=Hash(seed+4.5f),seed=seed,
                size=isSmoke?Mathf.Clamp(cell*.65f,.20f,.60f):.035f+.055f*Hash(seed+6),smoke=isSmoke});
        }
        ready=true;Draw();
        Destroy(gameObject,Mathf.Max(.02f,start+travel+duration-Time.time));
    }
    internal static WaveSpawner FindRoad()
    {
        var gs=GameStateManager.Instance;
        if(gs!=null&&gs.waveSpawner!=null)return gs.waveSpawner;
        return FindAnyObjectByType<WaveSpawner>();
    }

    // SortingGroup root sits at the actual point on the soil. The camera's
    // existing custom Y-axis ordering resolves actors sharing a sorting bucket.
    internal static Transform DepthAnchor(Transform parent,Vector3 ground,int sortingLayer,WaveSpawner wave)
    {
        var go=new GameObject("Fire ground depth");
        go.transform.SetParent(parent,false);
        go.transform.position=ground;
        var group=go.AddComponent<SortingGroup>();
        group.sortingLayerID=sortingLayer;
        group.sortingOrder=RoadDepth.Order(ground.y,wave);
        return go.transform;
    }

    void FlameRow(float baseY,float cell,float seed,float strength)
    {
        float v=Mathf.Clamp01((baseY-area.yMin)/area.height);
        float halfX=ellipse?Mathf.Sqrt(Mathf.Max(.005f,1f-Mathf.Pow(v*2-1,2))):1f;
        float width=area.width*halfX;
        // Ground is still exposed between irregular flame tongues. At full power
        // fire reaches the legs, while heads, status icons and HP remain visible.
        float height=Mathf.Clamp(cell*1.36f,.19f,.90f)*Mathf.Lerp(.48f,1f,Mathf.Clamp01(strength));
        float fraction=(1-halfX)*.5f;
        var anchor=DepthAnchor(transform,new Vector3(area.center.x,baseY,z),layer,road);
        SurfaceAt("Depth-sorted flame",new Vector2(area.center.x,baseY+height*.5f),
            new Vector2(width,height),1,0,fraction,halfX,seed,.96f*strength,anchor);
    }
    SpriteRenderer Renderer(string label,int sort,Transform parent=null)
    {
        var go=new GameObject(label);go.transform.SetParent(parent!=null?parent:transform,false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=quad;sr.sharedMaterial=mat;
        sr.sortingLayerID=layer;sr.sortingOrder=Mathf.Clamp(sort,-32768,32767);return sr;
    }
    void SurfaceAt(string label,Vector2 pos,Vector2 size,float mode,int sort,float min,float span,float seed,float strength,Transform parent=null)
    {
        var sr=Renderer(label,sort,parent);
        sr.transform.position=new Vector3(pos.x,pos.y,z);
        sr.transform.localScale=new Vector3(size.x,size.y,1);
        var props=new MaterialPropertyBlock();
        props.SetVector(Wall,ForestKeep.FireBoundary);props.SetFloat(Mode,mode);props.SetFloat(Shape,ellipse?1:0);
        props.SetVector(Size,new Vector4(size.x,size.y,0,0));props.SetVector(Range,new Vector4(min,span,area.yMin,area.height));
        props.SetFloat(Seed,seed);props.SetFloat(Strength,strength);
        surfaces.Add(new Surface{renderer=sr,props=props});
    }
    void LateUpdate(){if(ready)Draw();}
    void Draw()
    {
        float now=Time.time;
        foreach(var s in surfaces){s.props.SetVector(Timing,new Vector4(start,travel,duration,now));s.renderer.SetPropertyBlock(s.props);}
        CastleWorld.FireField(area,ellipse,now-start,travel,duration);
        foreach(var p in particles)
        {
            float age=now-(start+travel*p.x);float remaining=duration-age;
            if(age<0||remaining<=0){p.renderer.enabled=false;continue;}
            float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(remaining/.46f));
            float u=Mathf.Repeat(age*(p.smoke?.78f:1.65f)+p.phase,1);
            float opacity=Mathf.Sin(u*Mathf.PI)*fade*Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.13f));
            float rise=(p.smoke?.95f:1.15f)*u;
            float sway=Mathf.Sin(u*3.3f+p.seed)*.10f;
            p.renderer.transform.position=new Vector3(Mathf.Lerp(area.xMin,area.xMax,p.x)+u*.30f+sway,
                Mathf.Lerp(area.yMin,area.yMax,p.y)+rise,z);
            float size=p.size*(p.smoke? .55f+u*1.18f:1-u*.65f);
            p.renderer.transform.localScale=new Vector3(size,size*(p.smoke?.90f:1.7f),1);
            p.renderer.transform.rotation=Quaternion.Euler(0,0,p.smoke?0:-24+sway*40);
            p.renderer.color=new Color(1,1,1,opacity*(p.smoke?.23f:.95f));p.renderer.enabled=opacity>.02f;
        }
    }
    // Scene-level shared resources remain available for every subsequent cast.
}
