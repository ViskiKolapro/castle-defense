using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Presentation only. This object lives and dies with BattleScene.
// Hero creation runs in Start; the first scan happens in the first LateUpdate.
[DefaultExecutionOrder(31000)]
public sealed class CastleWorld : MonoBehaviour
{
    public enum Kind { Terrain,Tower,Hero,Archer,Orc,Boss,Spirit,Dragon,Ice }
    public enum Shot { Arrow,Gold,Storm,Fire,Frost }
    public enum Detail { Original,Light,Full }

    [Header("F8 · Full / Original / Light")]
    public Detail quality=Detail.Full;
    [Range(0,1.5f)] public float sunlight=1;
    [Range(0,1.5f)] public float localLights=1;
    [Range(0,1.5f)] public float shade=1;
    [Range(-.08f,.12f)] public float towerFootOffset=.008f;
    [Range(0,128)] public int crowdShadowLimit=64;
    [Range(0,32)] public int missileShadowLimit=16;
    [Range(0,32)] public int iceShadowLimit=12;

    struct Subject
    {
        public SpriteRenderer body;
        public WorldShadows.Prop prop;
        public Hero hero;
        public Kind kind;
        public Transform feet;
        public Material previous;
        public MaterialPropertyBlock previousBlock;
    }
    struct PoolLight { public Vector2 p,extent,core; public Vector3 rgb; }
    struct GroundSpot { public Vector3 p; public float width,depth,opacity; public int layer; }

    static CastleWorld active;
    static readonly Vector3 Heat=new Vector3(1f,.33f,.066f);
    static readonly Vector3 Cold=new Vector3(.14f,.59f,1f);
    static readonly Vector3 Arc=new Vector3(.51f,.78f,1f);
    static readonly int Surface=Shader.PropertyToID("_CDKind");
    readonly List<Subject> subjects=new List<Subject>(256);
    readonly HashSet<SpriteRenderer> known=new HashSet<SpriteRenderer>();
    readonly List<PoolLight> lights=new List<PoolLight>(288);
    readonly List<GroundSpot> spots=new List<GroundSpot>(32);
    MaterialPropertyBlock block;
    Material world;
    WorldShadows shadows;
    WorldIrradiance field;
    Camera view;
    WaveSpawner road;
    SpriteRenderer castle;
    bool scanned,applied,ready;
    int orcs,ice,embers,attached;
    Material stock;
    readonly byte[] density=new byte[40*20];
    float floorY,ceilingY,wallX;
    // One clock for the entire play session. Waves, menus, pausing combat
    // and simulation speed do not reset or accelerate the sky.
    KeepSky sky;
    static readonly int Night=Shader.PropertyToID("_KeepNight");
    static readonly int Twilight=Shader.PropertyToID("_KeepTwilight");
    static readonly int NightColor=Shader.PropertyToID("_KeepNightTint");
    static readonly int UnitColor=Shader.PropertyToID("_KeepUnitTint");
    float lastNight=-1,lastEclipse=-1,lastLight=-1,lastBlood=-1;
    double nextPausedPass;
    double nextQuietFrame;
    public static bool FilterEnabled=>TowerMiniature.Enabled;
    public static int FilterCount=>TowerMiniature.Count;
    public static void ToggleFilter()=>TowerMiniature.Toggle();
#if UNITY_EDITOR
    public static bool SkyReady=>active&&active.isActiveAndEnabled&&active.sky!=null&&active.sky.Ready&&Camera.main&&Camera.main.orthographic;
    public static bool PreviewTransition()
    {
        if(!active||!active.isActiveAndEnabled||active.quality==Detail.Original)return false;
        KeepSky.Preview(KeepSky.Night<.5f?280:580);
        return true;
    }
#endif
    static void Sky(float night)
    {
        float dusk=4f*night*(1-night);
        Shader.SetGlobalFloat(Night,night);
        Shader.SetGlobalFloat(Twilight,dusk);
        // Match the art in gamma and linear Unity projects.
        Color terrain=Color.Lerp(Color.white,new Color(.316f,.418f,.68f),night);
        Color units=Color.Lerp(Color.white,new Color(.64f,.718f,.91f),night);
        terrain*=new Color(1+.235f*dusk,1-.044f*dusk,1-.19f*dusk);
        units*=new Color(1+.088f*dusk,1-.025f*dusk,1-.105f*dusk);
        if(active && (active.quality!=Detail.Original||KeepSky.Previewing) && active.isActiveAndEnabled)
        {
            terrain=Color.Lerp(terrain,new Color(.47f,.55f,.77f),KeepSky.Eclipse);
            units=Color.Lerp(units,new Color(.74f,.78f,.9f),KeepSky.Eclipse);
            terrain+=new Color(.105f,.131f,.16f,0)*(night*KeepSky.Light);
            units+=new Color(.07f,.085f,.08f,0)*(night*KeepSky.Light);
            terrain=Color.Lerp(terrain,new Color(.58f,.285f,.33f),night*KeepSky.Blood);
            units=Color.Lerp(units,new Color(.95f,.68f,.63f),night*KeepSky.Blood);
        }
        bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
        Shader.SetGlobalVector(NightColor,linear?terrain.linear:terrain);
        Shader.SetGlobalVector(UnitColor,linear?units.linear:units);
    }
    bool Full=>quality==Detail.Full;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Subscribe()
    {
        active=null;KeepSky.ResetClock();Sky(0);
        SceneManager.sceneLoaded-=Loaded;
        SceneManager.sceneLoaded+=Loaded;
    }
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(active!=null||scene.name!="BattleScene"||!Application.isPlaying)return;
        var go=new GameObject("Castle World · F8");
        if(go.scene!=scene)SceneManager.MoveGameObjectToScene(go,scene);
        go.AddComponent<CastleWorld>();
        ForestKeep.Mount();
    }
    void Awake()
    {
        var surface=Resources.Load<Shader>("CastleWorld/WorldSprite");
        var ink=Resources.Load<Shader>("CastleWorld/WorldShade");
        if(!surface||!ink||!surface.isSupported||!ink.isSupported)
        {
            Debug.LogWarning("Castle World: shaders unavailable. Original visuals retained.");
            enabled=false;return;
        }
        world=new Material(surface){name="Castle World · shared",hideFlags=HideFlags.DontSave};
        block=new MaterialPropertyBlock();
        shadows=new WorldShadows(transform,ink);
        field=new WorldIrradiance(world);
        active=this;ready=true;sky=new KeepSky(transform);
    }
    void Scan()
    {
        road=FindAnyObjectByType<WaveSpawner>();
        var tower=FindAnyObjectByType<Castle>();
        var backdrop=GameObject.Find("Background");
        if(backdrop!=null)Bind(backdrop.GetComponent<SpriteRenderer>(),Kind.Terrain);
        if(tower!=null)
        {
            castle=tower.GetComponent<SpriteRenderer>();
            if(castle)stock=castle.sharedMaterial;
            Bind(castle,Kind.Tower);
        }
        var heroes=new List<Hero>();
        var archers=new List<CityArcherUnit>();
        foreach(var root in gameObject.scene.GetRootGameObjects())
        {
            root.GetComponentsInChildren<Hero>(true,heroes);
            foreach(var hero in heroes)Bind(hero.GetComponent<SpriteRenderer>(),Kind.Hero);
            root.GetComponentsInChildren<CityArcherUnit>(true,archers);
            foreach(var archer in archers)Bind(archer.GetComponent<SpriteRenderer>(),Kind.Archer);
        }
        scanned=true;
    }
    public static void Bind(SpriteRenderer r,Kind kind,Transform feet=null)
    {
        var w=active;
        if(!w||!w.isActiveAndEnabled||!r||!w.known.Add(r))return;
        var original=r.sharedMaterial;
        if(original==w.world && w.stock)original=w.stock;
        var s=new Subject{body=r,kind=kind,feet=feet,previous=original};
        if(kind==Kind.Hero)s.hero=r.GetComponent<Hero>();
        if(kind==Kind.Terrain)
        {
            s.prop=WorldShadows.Identify(r.sprite);
            switch(r.gameObject.name)
            {
                case "Arrow stand":s.prop=WorldShadows.Prop.Stand;break;
                case "Arrow barrel":s.prop=WorldShadows.Prop.ArrowCask;break;
                case "Fence":s.prop=WorldShadows.Prop.Rail;break;
            }
        }
        if(r.HasPropertyBlock())
        {
            s.previousBlock=new MaterialPropertyBlock();
            r.GetPropertyBlock(s.previousBlock);
        }
        w.subjects.Add(s);
        // Delay binding until the visual pass, outside attack and spawn callbacks.
    }
    void Light(Subject s)
    {
        var r=s.body;
        if(!r)return;
        r.sharedMaterial=world;
        block.Clear();
        if(s.previousBlock!=null)r.GetPropertyBlock(block);
        float kind=s.kind==Kind.Terrain?1:s.kind==Kind.Ice?4:s.kind==Kind.Tower?3:2;
        if(s.kind==Kind.Spirit && r.sprite && r.sprite.name=="Cross4")kind=6;
        if(kind==1 && r.sprite && r.sprite.name=="Hills" && r.gameObject.name!="Background")kind=5;
        block.SetFloat(Surface,kind);
        r.SetPropertyBlock(block);
    }
    void SetActiveVisuals(bool on)
    {
        if(applied==on)
        {
            if(on)for(;attached<subjects.Count;attached++)Light(subjects[attached]);
            return;
        }
        applied=on;attached=on?subjects.Count:0;
        foreach(var s in subjects)
        {
            if(!s.body)continue;
            if(on)Light(s);
            else if(s.body.sharedMaterial==world)
            {
                s.body.sharedMaterial=s.previous;
                s.body.SetPropertyBlock(s.previousBlock);
            }
        }
    }
    void OnApplicationQuit(){KeepSky.Save();}
    void OnApplicationPause(bool value){if(value)KeepSky.Save();}
    void OnDisable()
    {
        if(sky!=null){KeepSky.Save();sky.Hide();}
        SetActiveVisuals(false);
        Shader.SetGlobalFloat("_KeepStrength",0f);Sky(0);lastNight=-1;
        if(shadows!=null){shadows.Begin(0);shadows.End();}
        lights.Clear();spots.Clear();
    }
    void OnDestroy()
    {
        if(sky!=null)sky.Dispose();
        if(active==this)active=null;
        if(shadows!=null)shadows.Dispose();
        if(field!=null)field.Dispose();
        if(world)Destroy(world);
    }
    void Queue(Vector2 p,Vector2 extent,Vector3 rgb,Vector2 core=default)
    {
        if(lights.Count<240||(extent.x>.77f&&lights.Count<288))lights.Add(new PoolLight{p=p,extent=extent,rgb=rgb,core=core});
    }
    public static void Ember(Vector2 p)
    {
        var w=active;
        if(!w||!w.isActiveAndEnabled||w.embers>=48)return;
        w.embers++;
        w.Queue(p,new Vector2(.52f,.66f),Heat*(.39f+.05f*Mathf.Sin(Time.time*13+p.x*3)));
    }
    public static void FireField(Rect area,bool oval,float age,float travel,float life)
    {
        var w=active;
        if(!w||!w.isActiveAndEnabled||age<0||age>=travel+life)return;
        float from=travel>0?Mathf.Clamp01((age-life)/travel):0;
        float to=travel>0?Mathf.Clamp01(age/travel):1;
        if(to<=from)return;
        float pulse=.93f+.045f*Mathf.Sin(Time.time*13+area.x)+.025f*Mathf.Sin(Time.time*21);
        float k=pulse*Mathf.Clamp01(age/.11f)*Mathf.Clamp01((life+travel-age)/.4f);
        if(oval)
            w.Queue(area.center,area.size*.63f+Vector2.one*.36f,Heat*(.83f*k));
        else
        {
            float span=(to-from)*area.width;
            var p=new Vector2(area.xMin+(to+from)*.5f*area.width,area.center.y+.12f);
            w.Queue(p,new Vector2(.72f,.93f),Heat*(.58f*k),new Vector2(span*.5f,area.height*.46f));
            if(to<1)w.Queue(new Vector2(area.xMin+area.width*to,p.y),new Vector2(.85f,1f),
                            Heat*(.86f*k),new Vector2(0,area.height*.38f));
        }
    }
    public static void ColdField(Vector2 p,Vector2 size,float alpha)
    {
        if(active&&active.isActiveAndEnabled)active.Queue(p,size*.68f+Vector2.one*.4f,Cold*(alpha*.73f));
    }
    public static void Flash(Vector2 a,Vector2 b,float energy)
    {
        var w=active;
        if(!w||!w.isActiveAndEnabled)return;
        int steps=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a,b)/.44f),1,7);
        for(int i=0;i<=steps;i++)w.Queue(Vector2.Lerp(a,b,i/(float)steps),Vector2.one*.81f,Arc*energy);
    }
    public static void Meteor(Vector2 head,Vector2 impact,float progress,bool small)
    {
        var w=active;
        if(!w||!w.isActiveAndEnabled)return;
        float s=small?.58f:1f;
        w.Queue(head,Vector2.one*(1.45f*s),Heat*.86f);
        w.Queue(impact,new Vector2(1.65f,.86f)*s,Heat*(progress*progress*.92f));
    }
    public static void Missile(Vector3 p,Shot type,float above=.36f,int layer=0)
    {
        var w=active;
        if(!w||!w.isActiveAndEnabled||w.quality==Detail.Original)return;
        if(type!=Shot.Arrow)
        {
            var color=type==Shot.Fire?Heat:type==Shot.Frost?Cold:type==Shot.Storm?Arc:new Vector3(1,.64f,.19f);
            w.Queue(p,Vector2.one*(type==Shot.Fire?.72f:.53f),color*(type==Shot.Gold?.31f:.54f));
        }
        if(!w.Full||w.spots.Count>=w.missileShadowLimit||p.x<w.wallX)return;
        float y=Mathf.Clamp(p.y-above,w.floorY,w.ceilingY);
        float h=p.y-y;
        if(h<.03f||h>1.45f)return;
        float a=(1-h/1.45f)*.24f;
        w.spots.Add(new GroundSpot{p=new Vector3(p.x+h*.20f,y,p.z),width=type==Shot.Arrow?.32f:.21f,
                  depth=.064f+h*.038f,opacity=a,layer=layer});
    }
    void LateUpdate()
    {
        try { RenderFrame(); }
        catch(System.Exception error)
        {
            // Isolate presentation failures; keep the playable original scene.
            enabled=false;
            Debug.LogException(error,this);
        }
    }
    void RenderFrame()
    {
        if(!ready)return;

        if(!scanned)Scan();
        if(!view)view=Camera.main;
        bool change=false;
#if ENABLE_INPUT_SYSTEM
        change=Keyboard.current!=null&&Keyboard.current.f8Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        change=Input.GetKeyDown(KeyCode.F8);
#endif
        if(change)
        {
            quality=Full?Detail.Original:quality==Detail.Original?Detail.Light:Detail.Full;
            Debug.Log("Castle World · "+quality);
        }
        embers=0;
        bool draw=(quality!=Detail.Original||KeepSky.Previewing)&&view&&view.orthographic;
        bool paused=GameStateManager.Instance!=null&&GameStateManager.Instance.currentState==GameStateManager.GameState.Paused;
        sky.Tick(view,draw);
        float clockNight=KeepSky.Night;
        float night=draw?clockNight:0f;
        if(paused&&applied&&draw&&!change&&lastNight==night&&Time.unscaledTimeAsDouble<nextPausedPass)
        {lights.Clear();spots.Clear();return;}
        if(paused)nextPausedPass=Time.unscaledTimeAsDouble+.067;
        if(lastNight!=night || change || lastEclipse!=KeepSky.Eclipse || lastLight!=KeepSky.Light || lastBlood!=KeepSky.Blood)
        {
            Sky(night);lastNight=night;lastEclipse=KeepSky.Eclipse;
            lastLight=KeepSky.Light;lastBlood=KeepSky.Blood;
        }
        float gain=localLights*(1+.52f*night);
        // Only the quiet menu can reuse its previous shadow and torch pass.
        // Never drop a queued flash, shot, combat frame, or a quality change.
        bool quiet=draw && applied && !change && lights.Count==0 && spots.Count==0 &&
                   attached==subjects.Count && GameStateManager.Instance &&
                   GameStateManager.Instance.currentState==GameStateManager.GameState.Menu;
        if(quiet && Time.unscaledTimeAsDouble<nextQuietFrame)return;
        nextQuietFrame=quiet?Time.unscaledTimeAsDouble+1.0/30.0:0;
        SetActiveVisuals(draw);
        Shader.SetGlobalFloat("_KeepStrength",draw ? gain : 0f);
        float cy=road?road.roadCenterY:-1,h=road?road.roadHeight:4;
        floorY=cy-h*.5f;ceilingY=cy+h*.5f;
        wallX=castle?castle.bounds.max.x:float.NegativeInfinity;
        shadows.Begin(shade);orcs=ice=0;
        if(draw)
        {
            field.Begin(view,world);
            {
                Shader.SetGlobalTexture("_KeepLight",world.GetTexture("_CDLight"));
                Shader.SetGlobalVector("_KeepView",world.GetVector("_CDView"));
                ForestKeep.Lights(field,night);
            }
            System.Array.Clear(density,0,density.Length);
            world.SetVector("_CDRoad",new Vector4(floorY,1/Mathf.Max(.1f,h),0,0));
            if(castle)
            {
                Bounds rect=castle.bounds;
                world.SetVector("_CDTower",new Vector4(rect.min.x,rect.min.y,
                    1/Mathf.Max(.01f,rect.size.x),1/Mathf.Max(.01f,rect.size.y)));
            }
            world.SetFloat("_CDStrength",gain);
            world.SetFloat("_SkyDirection",KeepSky.ShadowSide);
            world.SetFloat("_CDSun",sunlight*(1-(.84f-.12f*KeepSky.Light)*night)*(1-.83f*KeepSky.Eclipse));
            world.SetFloat("_CDTime",Time.time);
            foreach(var light in lights)field.Paint(light.p,light.extent,light.rgb,light.core);
            shadows.SetLighting(field,night,gain);
        }
        // Compact in place. Preserve spawn order for a stable crowded-wave budget.
        int count=0;
        for(int i=0;i<subjects.Count;i++)
        {
            var s=subjects[i];
            var r=s.body;
            if(!r){known.Remove(r);continue;}
            if(count!=i)subjects[count]=s;
            count++;
            if(!draw||!r.enabled||!r.gameObject.activeInHierarchy||!r.sprite||(r.forceRenderingOff&&s.kind!=Kind.Orc&&s.kind!=Kind.Boss&&s.kind!=Kind.Archer&&s.kind!=Kind.Hero))continue;
            Present(s,cy);
        }
        if(count<subjects.Count)subjects.RemoveRange(count,subjects.Count-count);
        attached=draw?count:0;
        if(draw)
        {
            if(Full)BeastMaster.ProjectPack(shadows);
            if(Full)foreach(var p in spots)
                shadows.Contact(p.p,p.layer,RoadDepth.GroundOrder+1,p.width,p.depth,p.opacity);
            field.End();
        }
        shadows.End();
        lights.Clear();spots.Clear();
    }
    void Present(Subject s,float roadY)
    {
        if(s.kind==Kind.Terrain)
        {
            if(s.prop!=WorldShadows.Prop.None)shadows.Decor(s.body,s.prop,Full);
            return;
        }
        if(s.kind==Kind.Orc&&(!Full||orcs>=crowdShadowLimit))return;
        var r=s.body;
        Bounds b=r.bounds;
        float w=b.size.x,h=b.size.y,a=r.color.a;
        if(a<=.005f||w<=0||h<=0)return;
        Vector3 foot=s.feet?s.feet.position:new Vector3(b.center.x,b.min.y,b.center.z);
        int layer=r.sortingLayerID,back=r.sortingOrder-1;
        const int ground=RoadDepth.GroundOrder+1;
        switch(s.kind)
        {
            case Kind.Tower:
                foot.y+=h*towerFootOffset;
                if(ForestKeep.Active)
                {
                    // Short cast to the right, away from the viewer. Contact follows the stone base.
                    if(Full)shadows.Cast(r,foot,back,.155f*a,.108f,10);
                    var basePoint=foot-Vector3.right*(.045f*w);
                    shadows.Contact(basePoint+Vector3.right*w*.052f,layer,back,w*1.18f,h*.082f,.46f*a);
                    shadows.Contact(basePoint,layer,back,w*1.04f,h*.036f,.79f*a);
                    var side=new Vector3(.128f*w,.244f*h,0);
                    var edge=foot+Vector3.right*.365f*w+side*.5f;
                    float slope=Mathf.Atan2(side.y,side.x)*Mathf.Rad2Deg;
                    shadows.Contact(edge,layer,back,side.magnitude*1.42f,w*.175f,.55f*a,slope);
                    shadows.Contact(edge,layer,back,side.magnitude*1.21f,w*.088f,.96f*a,slope);
                    break;
                }
                if(Full)shadows.Cast(r,foot,back,.30f*a,.128f,20);
                shadows.Contact(foot+Vector3.right*w*.049f,layer,back,w*1.36f,h*.129f,.40f*a);
                shadows.Contact(foot,layer,back,w*1.19f,h*.043f,.73f*a);
                // Narrow occlusion across the bottom course of stone.
                shadows.Contact(foot+Vector3.up*h*.006f,layer,back+2,w*1.07f,h*.033f,.24f*a);
                if(!ForestKeep.Active){ Lamp(b,.055f,.10f,0); Lamp(b,.235f,.10f,1.42f); }
                break;
            case Kind.Hero:
            {
                Sprite unit=ForestKeep.Active && r.forceRenderingOff?TowerMiniature.Get(s.hero):null;
                float scale=1;
                if(unit)
                {
                    foot=ForestKeep.HeroFoot(s.hero,r);
                    scale=TowerMiniature.Scale(unit,ForestKeep.SlotEdge);
                    w=unit.bounds.size.x*scale;h=unit.bounds.size.y*scale;
                }
                foot.y+=.016f*h;
                shadows.Contact(foot,layer,back,Mathf.Min(.99f*w,h*.98f),h*.19f,.84f*a);
                shadows.Contact(foot,layer,back,Mathf.Min(.66f*w,h*.67f),h*.075f,.65f*a);
                if(Full)shadows.Cast(r,foot,back,.28f*a,.108f,10,0,unit,scale);
                break;
            }
            case Kind.Archer:
                var boots=r.sprite==ArcherSkin.Guard?new Vector3(.012f,.205f,.804f):UIPortraitTrim.BootLine(r.sprite);
                foot.y+=boots.x*h;
                foot.x+=((boots.y+boots.z)*.5f-.5f)*w;
                float gap=(boots.z-boots.y)*(r.sprite==ArcherSkin.Guard?.5f:.29f);
                shadows.Contact(foot,layer,back,1.17f*w,.188f*h,.90f*a);
                shadows.Contact(foot-Vector3.right*gap*w,layer,back,.43f*w,.078f*h,.95f*a);
                shadows.Contact(foot+Vector3.right*gap*w,layer,back,.43f*w,.078f*h,.95f*a);
                if(Full)shadows.Cast(r,foot,back,.22f*a,.108f,10);
                break;
            case Kind.Orc:
            case Kind.Boss:
                // EnemyVisual already supplies the contact oval and weight shift.
                if(!Full)break;
                if(s.kind==Kind.Orc)
                {
                    int col=Mathf.Clamp(Mathf.FloorToInt((foot.x-wallX)*3f),0,39);
                    int row=Mathf.Clamp(Mathf.FloorToInt((foot.y-floorY)*4f),0,19);
                    int cell=40*row+col;
                    int overlap=density[cell]++;
                    if(overlap>=3)break;
                    a/=1+overlap*1.5f;
                    orcs++;
                }
                shadows.Cast(r,foot,ground,s.kind==Kind.Boss?.32f*a:.23f*a,.108f,10);
                break;
            case Kind.Spirit:
                shadows.Contact(foot,layer,ground,w*.97f,.22f*h,.70f*a);
                if(Full)shadows.Cast(r,foot,ground,.16f*a,.16f,20);
                field.Paint(b.center,new Vector2(w,h)*.84f,Arc*(a*(.29f+.045f*Mathf.Sin(10*Time.time))));
                break;
            case Kind.Dragon:
                foot.y=roadY;
                float lift=Mathf.Max(.06f,b.center.y-roadY);
                float softness=1/(1+.27f*lift);
                shadows.Contact(foot+Vector3.right*(.23f*lift),layer,ground,w*1.21f,h*.56f,.38f*a*softness);
                if(Full)shadows.Cast(r,foot,ground,.42f*a*softness,.38f,20,lift);
                field.Paint(b.center+new Vector3(w*.39f,-h*.11f),Vector2.one*(h*.65f),Heat*(a*.65f));
                break;
            case Kind.Ice:
                if(Full&&ice++<iceShadowLimit)
                {
                    shadows.Contact(foot,layer,ground,w*1.14f,h*.22f,.43f*a);
                    shadows.Cast(r,foot,ground,.23f*a,.185f,20);
                }
                field.Paint(foot,new Vector2(w*.97f,h*.72f),Cold*(a*.62f));
                break;
        }
    }
    void Lamp(Bounds b,float x,float y,float phase)
    {
        float t=Time.time+phase;
        float power=.49f+.05f*Mathf.Sin(11.3f*t)+.029f*Mathf.Sin(18.7f*t);
        field.Paint(b.min+new Vector3(b.size.x*x,b.size.y*y),Vector2.one*(b.size.x*.142f),Heat*power);
    }
}
