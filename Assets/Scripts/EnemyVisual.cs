using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public enum EnemyAppearance { Normal, Fast, Tank, BossA, BossB }

// Only presentation. Combat, rewards and prefab collision geometry stay in Enemy.
public sealed class EnemyVisual : MonoBehaviour
{
    sealed class Frames
    {
        public Sprite idle;
        public readonly Sprite[] walk=new Sprite[8];
        public Sprite windup, strike, recover, hit;
    }
    static readonly Dictionary<EnemyAppearance,Frames> cache=new Dictionary<EnemyAppearance,Frames>();
    static Sprite shadowSprite;
    static uint spawnSequence;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache(){cache.Clear();shadowSprite=null;spawnSequence=0u;}

    SpriteRenderer original, render, shadow;
    SortingGroup group;
    Transform feet, motion, figure;
    Vector3 shadowScale;
    Frames frames;
    WaveSpawner road;
    EnemyAppearance appearance;
    float height, originalHeight, stride, phase, distanceSinceTick, strikeAge=99f, strikeLength=.2f;
    float windProgress, leanNow, shiftNow, liftNow, squashNow=1f;
    bool strikeFresh;
    float lastHit=-100f, dyingAt=-1f;
    bool moving, winding, frozen, ready;
    public bool Ready => ready;
    public float Height => ready?height:0f;
    // Visual scale must not shift lane centres, collider origins or spell targets.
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
    static Frames Art(EnemyAppearance kind)
    {
        if(cache.TryGetValue(kind,out var found))return found;
        string name=kind.ToString();
        var f=new Frames();
        f.idle=Load(name,EnemyFramePivots.Get(name));
        // Eight genuinely distinct walk drawings. The former three drawings
        // remain as a safe fallback for an incomplete asset import.
        var old=new Sprite[3];
        for(int i=0;i<3;i++)
        {
            string path=name+"/Walk"+i;
            old[i]=Load(path,EnemyFramePivots.Get(path))??f.idle;
        }
        int[] backup={0,0,1,1,2,2,1,1};
        for(int i=0;i<f.walk.Length;i++)
        {
            string path=name+"/SmoothWalk"+i;
            f.walk[i]=Load(path,EnemyFramePivots.Get(path))??old[backup[i]];
        }
        string wind=name+"/Windup",strike=name+"/Strike",hit=name+"/Hit",recover=name+"/Recover";
        f.windup=Load(wind,EnemyFramePivots.Get(wind))??f.idle;
        f.strike=Load(strike,EnemyFramePivots.Get(strike))??f.idle;
        f.recover=Load(recover,EnemyFramePivots.Get(recover))??f.idle;
        f.hit=Load(hit,EnemyFramePivots.Get(hit))??f.idle;
        if(f.idle==null)Debug.LogWarning("Enemy art missing: Assets/Resources/Enemies/"+name+".png");
        cache[kind]=f;
        return f;
    }
    public static void Warmup()
    {
        foreach(EnemyAppearance k in System.Enum.GetValues(typeof(EnemyAppearance)))Art(k);
        MakeShadow();
    }
    static Sprite MakeShadow()
    {
        if(shadowSprite!=null)return shadowSprite;
        const int w=64,h=32;
        var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
        texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
        var p=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            float a=(x+.5f-w*.5f)/(w*.5f), b=(y+.5f-h*.5f)/(h*.5f);
            float alpha=Mathf.Pow(Mathf.Clamp01(1-a*a-b*b),1.7f)*.34f;
            p[y*w+x]=new Color32(42,28,17,(byte)Mathf.RoundToInt(255*alpha));
        }
        texture.SetPixels32(p);texture.Apply(false,true);
        shadowSprite=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),64f,0,SpriteMeshType.FullRect);
        return shadowSprite;
    }

    public bool Setup(EnemyAppearance kind,WaveSpawner spawner)
    {
        if(ready)return true;
        appearance=kind;road=spawner;frames=Art(kind);
        original=GetComponent<SpriteRenderer>();
        if(original==null||frames.idle==null)return false;
        float h=Mathf.Max(.1f,road!=null?road.roadHeight:4f);
        // Readable sizes relative to actual road width, not the camera resolution.
        float ratio=kind==EnemyAppearance.Fast?.145f:kind==EnemyAppearance.Tank?.23f:
            (kind==EnemyAppearance.BossA||kind==EnemyAppearance.BossB)?.43f:.18f;
        originalHeight=h*ratio;
        height=originalHeight*1.5f;
        // Longer heavy steps and a quick, light goblin run. Phase follows actual
        // travelled distance, including chill, lane shifts and 3x battle speed.
        float nominalSpeed=Mathf.Max(.05f,GetComponent<Enemy>().moveSpeed);
        float cycle=kind==EnemyAppearance.Fast?.48f:kind==EnemyAppearance.Tank?.86f:
            (kind==EnemyAppearance.BossA||kind==EnemyAppearance.BossB)?1.0f:.66f;
        stride=Mathf.Clamp(nominalSpeed*cycle,height*.28f,height*1.10f);
        uint seed=unchecked(++spawnSequence*2654435761u);
        phase=(seed&1023u)/1024f;
        float sy=Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.y));
        var anchor=new GameObject("RoadFeet");
        feet=anchor.transform;feet.SetParent(transform,false);feet.localPosition=new Vector3(0,-originalHeight*.5f/sy,0);
        group=anchor.AddComponent<SortingGroup>();
        group.sortingLayerID=original.sortingLayerID;group.sortingOrder=RoadDepth.Order(feet.position.y,road);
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
        shadow.sharedMaterial=original.sharedMaterial;shadow.sprite=MakeShadow();shadow.sortingLayerID=original.sortingLayerID;
        shadow.sortingOrder=RoadDepth.GroundOrder+1;
        float sx=Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.x));
        shade.transform.localScale=new Vector3(height*.68f/sx,height*.22f/(sy*shadow.sprite.bounds.size.y),1);
        shadowScale=shade.transform.localScale;
        original.sortingOrder=RoadDepth.ReferenceOrder;
        original.forceRenderingOff=true; // The original renderer still provides stable bounds to combat code.
        ready=true;Show(frames.idle);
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
        winding=false;windProgress=0f;strikeAge=0f;strikeFresh=true;
        strikeLength=Mathf.Clamp(cadence*.44f,.075f,.32f);
    }
    public void Hit()
    {
        // Continuous DOTs and very dense volleys must not restart the same flinch each frame.
        if(Time.time-lastHit<.28f)return;
        lastHit=Time.time;
    }
    public void Death()
    {
        dyingAt=Time.time;moving=winding=false;
    }
    void Show(Sprite sprite)
    {
        if(sprite==null||render==null)return;
        render.sprite=sprite;
        float sx=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.x));
        float sy=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.y));
        // Each draw is anchored at the foot pivot. Fit all poses to a common
        // height, keeping their aspect ratio rather than stretching the character.
        float scale=height*EnemyFramePivots.HeightRatio(sprite.name.Substring("Enemy_".Length))/Mathf.Max(.01f,sprite.bounds.size.y);
        figure.localScale=new Vector3(scale/sx,scale/sy,1);
    }
    void LateUpdate()
    {
        if(!ready||render==null)return;
        int order=RoadDepth.Order(feet.position.y,road);
        if(group.sortingOrder!=order)group.sortingOrder=order;
        float dt=Time.deltaTime;
        if(dt<=0f)return;
        if(dyingAt>=0f)
        {
            float u=Mathf.Clamp01((Time.time-dyingAt)/.28f);
            float fall=Mathf.SmoothStep(0f,1f,u);
            motion.localRotation=Quaternion.Euler(0,0,-68f*fall);
            motion.localScale=new Vector3(1f+.04f*fall,1f-.13f*fall,1f);
            render.color=new Color(1f,1f,1f,1f-Mathf.SmoothStep(0f,1f,u));
            if(shadow!=null)shadow.color=new Color(1f,1f,1f,1f-u);
            return;
        }
        // Hard immobilisation freezes the exact current pose, not an idle snap.
        float hit=Time.time-lastHit;
        if(frozen)
        {
            distanceSinceTick=0f;
            render.color=Color.Lerp(new Color(1f,.63f,.55f,1f),Color.white,Mathf.Clamp01(hit/.15f));
            return;
        }
        float unwrapped=phase+distanceSinceTick/Mathf.Max(.01f,stride);
        int contact=Mathf.FloorToInt(unwrapped*2f);
        bool footfall=moving&&contact>Mathf.FloorToInt(phase*2f);
        phase=Mathf.Repeat(unwrapped,1f);distanceSinceTick=0f;
        if(footfall)EnemyFootDust.Emit(feet.position,height,original,(contact&1)==0);

        bool fast=appearance==EnemyAppearance.Fast;
        bool heavy=appearance==EnemyAppearance.Tank||appearance==EnemyAppearance.BossA||appearance==EnemyAppearance.BossB;
        float wave=Mathf.Sin(phase*Mathf.PI*2f);
        float weight=.5f-.5f*Mathf.Cos(phase*Mathf.PI*4f);
        float breathing=Mathf.Sin(Time.time*(heavy?3.1f:4.1f)+phase*6.283f);
        Sprite frame=frames.idle;
        float lean=breathing*.45f,shift=0f,lift=0f,squash=1f+.009f*breathing;
        float damp=17f;

        if(strikeAge<strikeLength||strikeFresh)
        {
            float u=strikeFresh?0f:Mathf.Clamp01(strikeAge/strikeLength);
            strikeFresh=false;
            frame=u<.32f?frames.strike:u<.88f?frames.recover:frames.idle;
            float impact=1f-Mathf.SmoothStep(0f,1f,u);
            shift=-height*(heavy?.10f:.075f)*impact;
            lean=(heavy?6f:4.8f)*impact;
            squash=1f-.035f*impact;
            damp=32f;
        }
        else if(winding)
        {
            float u=Mathf.SmoothStep(0f,1f,windProgress);
            frame=windProgress>.12f?frames.windup:frames.idle;
            shift=height*.037f*u;lean=-4f*u;squash=1f+.025f*u;
            damp=25f;
        }
        else if(moving)
        {
            frame=frames.walk[Mathf.Clamp(Mathf.FloorToInt(phase*8f),0,7)];
            lean=(fast?3.1f:heavy?1.1f:1.8f)*wave+(fast?1.4f:.3f);
            shift=height*(heavy?.006f:.012f)*wave;
            // Weight transfer without sliding the planted foot off the road.
            lift=fast?height*.016f*weight:0f;
            squash=1f+(fast?.035f:heavy?.012f:.023f)*(weight-.5f);
        }
        // Flinch returns continuously to whatever pose the mob is currently in.
        if(hit<.23f&&strikeAge>=strikeLength&&!winding)
        {
            float u=Mathf.Clamp01(hit/.23f);
            float recoil=Mathf.Sin(Mathf.PI*Mathf.Pow(u,.58f));
            if(hit<.105f)frame=frames.hit;
            shift+=height*.055f*recoil;lean-=4f*recoil;
            squash-=.022f*recoil;damp=26f;
        }
        if(frame!=render.sprite)Show(frame);
        float smooth=1f-Mathf.Exp(-damp*dt);
        shiftNow=Mathf.Lerp(shiftNow,shift,smooth);
        liftNow=Mathf.Lerp(liftNow,lift,smooth);
        leanNow=Mathf.Lerp(leanNow,lean,smooth);
        squashNow=Mathf.Lerp(squashNow,squash,smooth);
        float sx=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.x)),sy=Mathf.Max(.0001f,Mathf.Abs(feet.lossyScale.y));
        motion.localPosition=new Vector3(shiftNow/sx,liftNow/sy,0);
        motion.localRotation=Quaternion.Euler(0,0,leanNow);
        motion.localScale=new Vector3(1f+(1f-squashNow)*.35f,squashNow,1);
        render.color=Color.Lerp(new Color(1f,.63f,.55f,1f),Color.white,Mathf.Clamp01(hit/.15f));
        if(shadow!=null)
        {
            float spread=moving?1f+.045f*(1f-weight):1f+.008f*breathing;
            shadow.transform.localScale=new Vector3(shadowScale.x*spread,shadowScale.y/spread,1f);
            shadow.color=new Color(1f,1f,1f,1f-(fast&&moving?.12f*weight:0f));
        }
        strikeAge+=dt;
    }
}
