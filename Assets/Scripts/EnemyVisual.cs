using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public enum EnemyAppearance { Normal, Fast, Tank, BossA, BossB }

public sealed class EnemyVisual : MonoBehaviour
{
    static readonly Dictionary<EnemyAppearance,Sprite> cache=new Dictionary<EnemyAppearance,Sprite>();
    OrcRig rig;
    internal bool SetShock(float strength,float seed)=>rig!=null&&rig.SetShock(strength,seed);
    static Sprite shadowSprite;
    static uint spawnSequence;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache(){cache.Clear();shadowSprite=null;spawnSequence=0u;}

    SpriteRenderer original, render, shadow;
    SortingGroup group;
    Transform feet, motion, figure;
    Vector3 shadowScale;
    Sprite art;
    WaveSpawner road;
    EnemyAppearance appearance;
    float height, originalHeight, stride, phase, distanceSinceTick, strikeAge=99f, strikeLength=.2f;
    float windProgress, leanNow, shiftNow, liftNow, squashNow=1f;
    bool strikeFresh,nextKick,currentKick;
    float lastHit=-100f, dyingAt=-1f;
    bool moving, winding, frozen, ready;
    public bool Ready => ready;
    public static float OldTank(float roadHeight)=>roadHeight*.23f*1.5f;
    public bool Heavy => appearance==EnemyAppearance.Tank||appearance==EnemyAppearance.BossA||appearance==EnemyAppearance.BossB;
    public float WallReach {get;private set;}
    public float Height => ready?height:0f;
    public float FootOffset => ready?originalHeight*.5f:0f;
    public float HeadY => FootY+height;
    public Bounds DisplayBounds => render!=null&&render.sprite!=null?render.bounds:new Bounds(transform.position,Vector3.one);
    public float FootY => transform.position.y-FootOffset;
    public float FootprintDepth => originalHeight*(appearance==EnemyAppearance.Fast?.22f:.30f);

    static Sprite Load(string path, Vector2 pivot)
    {
        var tex=Resources.Load<Texture2D>("Enemies/"+path);
        if(tex==null)
        {
            var imported=Resources.Load<Sprite>("Enemies/"+path);
            if(imported==null)return null;
            tex=imported.texture;
        }
        var result=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),pivot,100f,0,SpriteMeshType.FullRect);
        result.name="Enemy_"+path;
        return result;
    }
    static Sprite Art(EnemyAppearance kind)
    {
        if(cache.TryGetValue(kind,out var existing))return existing;
        string name=kind.ToString();
        var sprite=Load(name,EnemyFramePivots.Get(name));
        if(!sprite)Debug.LogWarning("Enemy art missing: Assets/Resources/Enemies/"+name+".png");
        cache[kind]=sprite;
        return sprite;
    }
    public static void Warmup()
    {
        foreach(EnemyAppearance k in System.Enum.GetValues(typeof(EnemyAppearance)))Art(k);
        MakeShadow();
    }
    internal static Sprite MakeShadow()
    {
        if(shadowSprite!=null)return shadowSprite;
        const int w=96,h=48;
        var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
        texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
        var p=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            float a=(x+.5f-w*.5f)/(w*.5f), b=(y+.5f-h*.5f)/(h*.5f);
            float d=a*a+b*b;
            float alpha=.39f*Mathf.Pow(Mathf.Clamp01(1-d),1.35f)+.24f*Mathf.Exp(-3.7f*a*a-11*b*b);
            p[y*w+x]=new Color32(35,23,20,(byte)Mathf.RoundToInt(255*alpha));
        }
        texture.SetPixels32(p);texture.Apply(false,true);
        shadowSprite=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),w,0,SpriteMeshType.FullRect);
        return shadowSprite;
    }

    public bool Setup(EnemyAppearance kind,WaveSpawner spawner)
    {
        if(ready)return true;
        appearance=kind;road=spawner;art=Art(kind);
        original=GetComponent<SpriteRenderer>();
        if(original==null||art==null)return false;
        float h=Mathf.Max(.1f,road!=null?road.roadHeight:4f);
        float ratio=kind==EnemyAppearance.Fast?.145f:kind==EnemyAppearance.Tank?.23f:
            (kind==EnemyAppearance.BossA||kind==EnemyAppearance.BossB)?.43f:.18f;
        originalHeight=h*ratio;
        height=Heavy?OldTank(h)*(kind==EnemyAppearance.Tank?2:4):originalHeight*1.5f;
        WallReach=height*Mathf.Max(.05f,(-art.bounds.min.x/art.bounds.size.y)-.075f);
        float nominalSpeed=Mathf.Max(.05f,TryGetComponent<Enemy>(out var unit)?unit.moveSpeed:2f);
        float cycle=kind==EnemyAppearance.Fast?.48f:kind==EnemyAppearance.Tank?.86f:
            (kind==EnemyAppearance.BossA||kind==EnemyAppearance.BossB)?1.0f:.66f;
        stride=Mathf.Clamp(nominalSpeed*cycle,height*.28f,height*1.10f);
        uint seed=unchecked(++spawnSequence*2654435761u);
        phase=(seed&1023u)/1024f;
        float sy=Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.y));
        var anchor=new GameObject("RoadFeet");
        feet=anchor.transform;feet.SetParent(transform,false);feet.localPosition=new Vector3(0,-originalHeight*.5f/sy,0);
        group=anchor.AddComponent<SortingGroup>();
        group.sortingLayerID=RoadDepth.Layer(road);group.sortingOrder=RoadDepth.Order(feet.position.y,road);
        var pose=new GameObject("Eased pose");
        motion=pose.transform;motion.SetParent(feet,false);
        var body=new GameObject("Animated enemy");
        figure=body.transform;figure.SetParent(motion,false);
        render=body.AddComponent<SpriteRenderer>();
        render.sharedMaterial=original.sharedMaterial;render.sortingLayerID=original.sortingLayerID;
        render.sortingOrder=0;render.spriteSortPoint=SpriteSortPoint.Pivot;

        var shade=new GameObject("Foot shadow");
        shade.transform.SetParent(transform,false);shade.transform.position=feet.position;
        shadow=shade.AddComponent<SpriteRenderer>();
        shadow.sprite=MakeShadow();shadow.sortingLayerID=original.sortingLayerID;
        shadow.sortingOrder=RoadDepth.BackOrder-1;
        float sx=Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.x));
        shade.transform.localScale=new Vector3(height*(Heavy?1.03f:.88f)/sx,height*(Heavy?.245f:.21f)/(sy*shadow.sprite.bounds.size.y),1);
        shadowScale=shade.transform.localScale;
        original.sortingOrder=RoadDepth.ReferenceOrder;
        original.forceRenderingOff=true; 
        ready=true;Show(art);
        rig=OrcRig.Create(figure,render,kind);
        if(rig==null)Debug.LogWarning("OrcSkin.shader недоступен. Используется исходный спрайт.",this);
        CastleWorld.Bind(render,kind==EnemyAppearance.BossA||kind==EnemyAppearance.BossB ? CastleWorld.Kind.Boss : CastleWorld.Kind.Orc,feet);
        return true;
    }

    public void Movement(bool isMoving,float distance,bool immobilized)
    {
        moving=isMoving;distanceSinceTick+=Mathf.Max(0,distance);frozen=immobilized;
        if(isMoving||immobilized){winding=false;windProgress=0f;}
    }
    public void Windup(bool value,float progress=0f){winding=value;windProgress=value?Mathf.Clamp01(progress):0f;}
    public void Strike(float cadence)
    {
        currentKick=appearance==EnemyAppearance.Tank&&nextKick;
        nextKick=appearance==EnemyAppearance.Tank&&!currentKick;
        winding=false;windProgress=0f;strikeAge=0f;strikeFresh=true;
        strikeLength=Mathf.Clamp(cadence*.42f/Mathf.Max(1,Time.timeScale*.69f),.11f,.33f);
    }
    float poseHit=-100;
    public void Hit()
    {
        if(Time.time-lastHit<.28f)return;
        lastHit=Time.time;poseHit=MotionPass.Now;
    }
    bool finalFall,landed;
    float ageOfFall,sideOfFall;
    void LastPose(float dt){
        ageOfFall+=Time.unscaledDeltaTime;
        bool boss=appearance==EnemyAppearance.BossA||appearance==EnemyAppearance.BossB;
        float duration=boss?.82f:appearance==EnemyAppearance.Tank?.66f:appearance==EnemyAppearance.Fast?.39f:.51f;
        float t=Mathf.Clamp01(ageOfFall/duration);
        float stagger=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.43f));
        float down=Mathf.Clamp01((t-.16f)/.84f);
        float roll=down*down*(1.6f-.6f*down);
        float bounce=Mathf.Sin(Mathf.PI*Mathf.Clamp01((ageOfFall-duration)/.14f));
        if(!landed&&t>=1){
            landed=true;
            EnemyFootDust.Emit(feet.position+Vector3.right*sideOfFall*height*.35f,height,original,sideOfFall>0);
        }
        float opacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(boss?1.16f:1.02f,1.58f,ageOfFall));
        rig?.Animate(dt,phase,false,0,0,0,stagger);
        float xs=Mathf.Max(.001f,Mathf.Abs(feet.lossyScale.x));
        float ys=Mathf.Max(.001f,Mathf.Abs(feet.lossyScale.y));
        motion.localPosition=new Vector3(sideOfFall*height*(.055f*stagger+.055f*roll)/xs,
            height*(.06f*roll-.04f*stagger)/ys,0);
        motion.localRotation=Quaternion.Euler(0,0,-sideOfFall*(6*stagger+86*roll-3*bounce));
        motion.localScale=new Vector3(LookRight?-1:1,1-.11f*stagger-.07f*roll,1);
        render.color=new Color(1,1,1,opacity);
        rig?.Colorize(render.color);
        if(shadow){
            shadow.transform.position=feet.position+Vector3.right*sideOfFall*height*.43f*roll;
            shadow.transform.localScale=Vector3.Scale(shadowScale,new Vector3(1+.34f*roll,1,1));
            shadow.color=new Color(1,1,1,opacity);
        }
    }
    public void Death(bool last=false)
    {
        finalFall=last;landed=false;ageOfFall=0;
        sideOfFall=1;
        if(last&&Camera.main&&Camera.main.WorldToViewportPoint(feet.position+Vector3.right*height).x>.98f)sideOfFall=-1;
        dyingAt=Time.time;moving=winding=false;
    }
    void Show(Sprite sprite)
    {
        if(sprite==null||render==null)return;
        render.sprite=sprite;
        float sx=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.x));
        float sy=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.y));
        float scale=height/Mathf.Max(.01f,sprite.bounds.size.y);
        figure.localScale=new Vector3(scale/sx,scale/sy,1);
    }
    internal bool LookRight;
    internal bool Returned;
    float depth;
    internal float Depth{
        get=>depth;
        set{
            if(depth>0&&value<=0&&motion){motion.localScale=new Vector3(LookRight?-1:1,1,1);motion.localRotation=Quaternion.identity;if(shadow)shadow.color=Color.white;}
            depth=value;
        }
    }
    internal bool Mad;
    void LateUpdate()
    {
        if(!ready||render==null)return;
        int order=RoadDepth.Order(feet.position.y,road);
        if(group.sortingOrder!=order)group.sortingOrder=order;
        float dt=MotionPass.Step;
        if(dt<=0f)return;
        if(dyingAt>=0f)
        {
            if(finalFall){LastPose(dt);return;}
            float age=Time.time-dyingAt;
            float u=Mathf.Clamp01(age/.28f);
            float fall=Mathf.SmoothStep(0f,1f,u);
            motion.localRotation=Quaternion.Euler(0,0,-68f*fall);
            motion.localScale=new Vector3(1f+.04f*fall,1f-.13f*fall,1f);

            render.color=new Color(1f,1f,1f,1f-Mathf.SmoothStep(0f,1f,u));
            rig?.Colorize(render.color);
            if(shadow!=null)shadow.color=new Color(1f,1f,1f,1f-u);
            return;
        }
        float hit=MotionPass.Now-poseHit;
        if(Depth>0){
            float f=1-Mathf.Clamp01(Depth);
            motion.localScale=new Vector3((LookRight?-1:1)*Mathf.Sqrt(f),f,1);
            motion.localRotation=Quaternion.Euler(0,0,12*Mathf.Sin(Depth*9));
            if(shadow)shadow.color=new Color(1,1,1,f);
            rig?.Animate(dt,phase,false,0,0,0,0,Mathf.Clamp01(Depth*3));
            render.color=Returned?new Color(1.4f,.22f,.26f):Color.white;
            rig?.Colorize(render.color);return;
        }
        if(frozen)
        {
            distanceSinceTick=0f;
            render.color=Color.Lerp(new Color(1.6f,.67f,.48f,1f),Returned?new Color(1.4f,.22f,.26f):Mad?new Color(.88f,.52f,1):Color.white,Mathf.Clamp01(hit/.15f));
            rig?.Colorize(render.color);
            return;
        }
        float cycles=distanceSinceTick/Mathf.Max(.01f,stride);
        float cap=Mathf.Min(.095f,Time.unscaledDeltaTime*(appearance==EnemyAppearance.Fast?3.15f:Heavy?1.75f:2.45f));
        float advance=Mathf.Min(cycles,cap);
        float reach=1f;
        float unwrapped=phase+advance;
        int contact=Mathf.FloorToInt(unwrapped*2f);
        bool footfall=moving&&contact>Mathf.FloorToInt(phase*2f);
        phase=Mathf.Repeat(unwrapped,1f);distanceSinceTick=0f;
        if(footfall)EnemyFootDust.Emit(feet.position,height,original,(contact&1)==0);

        bool fast=appearance==EnemyAppearance.Fast;
        bool heavy=appearance==EnemyAppearance.Tank||appearance==EnemyAppearance.BossA||appearance==EnemyAppearance.BossB;
        float wave=Mathf.Sin(phase*Mathf.PI*2f);
        float weight=.5f-.5f*Mathf.Cos(phase*Mathf.PI*4f);
        float breathing=Mathf.Sin(MotionPass.Now*(heavy?3.1f:4.1f)+phase*6.283f);
        float uStrike=Mathf.Clamp01(strikeAge/strikeLength);
        float recovery=1f-Mathf.SmoothStep(0f,1f,uStrike);
        float prepare=winding?Mathf.SmoothStep(0,1,windProgress):0;
        float down=winding?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,1f,windProgress)):0;
        float impact=Mathf.Max(down,strikeFresh?1f:recovery);
        strikeFresh=false;
        float flinch=0;
        if(hit<.23f)flinch=Mathf.Sin(Mathf.PI*Mathf.Pow(Mathf.Clamp01(hit/.23f),.64f))*(1-.7f*impact);
        bool kick=winding?nextKick:currentKick;
        rig?.Animate(dt,phase,moving,reach*stride/height,prepare*(1-down),impact,flinch,0,kick);
        float lean=0,shift=0,lift=0,squash=1,damp=19;
        if(rig!=null){
            float load=prepare*(1-down);
            shift=kick?height*(.009f*load+.025f*flinch):height*(.038f*load-.065f*impact+.025f*flinch);
            lean=kick?-1.8f*impact-3f*flinch:-3.8f*load+5.5f*impact-3f*flinch;
            squash=1f;
            damp=32;
        }
        if(rig==null)
        {
            lean=(moving?wave*2:breathing*.48f)-4*prepare+6*impact-3*flinch;
            shift=height*(.04f*prepare-.07f*impact+.04f*flinch);
            lift=moving?.014f*height*weight:0;
            squash=1f;
        }
        float smooth=1f-Mathf.Exp(-damp*dt);
        shiftNow=Mathf.Lerp(shiftNow,shift,smooth);
        liftNow=Mathf.Lerp(liftNow,lift,smooth);
        leanNow=Mathf.Lerp(leanNow,lean,smooth);
        squashNow=Mathf.Lerp(squashNow,squash,smooth);
        float sx=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.x)),sy=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.y));
        motion.localPosition=new Vector3(shiftNow/sx,liftNow/sy,0);
        motion.localRotation=Quaternion.Euler(0,0,leanNow);
        motion.localScale=new Vector3((LookRight?-1:1)*(1f+(1f-squashNow)*.35f),squashNow,1);
        render.color=Color.Lerp(new Color(1.6f,.67f,.48f,1f),Returned?new Color(1.4f,.22f,.26f):Mad?new Color(.88f,.52f,1):Color.white,Mathf.Clamp01(hit/.15f));
        rig?.Colorize(render.color);
        if(shadow!=null)
        {
            float spread=moving?1f+.045f*(1f-weight):1f+.008f*breathing;
            shadow.transform.localScale=new Vector3(shadowScale.x*spread,shadowScale.y/spread,1f);
            shadow.color=new Color(1f,1f,1f,1f-(fast&&moving?.12f*weight:0f));
        }
        strikeAge+=Mathf.Min(Time.deltaTime,Time.unscaledDeltaTime*1.12f);
    }
}
