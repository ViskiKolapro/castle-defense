using UnityEngine;

public sealed class ThunderArcVisual : MonoBehaviour
{
    static int effectSequence;
    static readonly System.Collections.Generic.Stack<ThunderArcVisual> pool=new System.Collections.Generic.Stack<ThunderArcVisual>(32);
    public static int Created {get;private set;}
    public static int Reused {get;private set;}
    bool simple,visible;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetArcs(){pool.Clear();effectSequence=Created=Reused=0;}
    internal static void Play(Enemy from,Enemy to,int stage,bool spirit)
    {
        Acquire().Setup(from,to,stage,spirit);
    }
    static ThunderArcVisual Acquire(){
        ThunderArcVisual arc=null;
        while(pool.Count>0&&!arc)arc=pool.Pop();
        if(!arc)
        {
            arc=new GameObject("WhiteThunderBounce").AddComponent<ThunderArcVisual>();
            Created++;
        }
        else {arc.gameObject.SetActive(true);Reused++;}
        return arc;
    }
    UnityEngine.Rendering.SortingGroup depthGroup;
    static WaveSpawner road;
    void Depth(Enemy hit, Vector3 contact)
    {
        if(!road)road=Object.FindAnyObjectByType<WaveSpawner>();
        if(!depthGroup)depthGroup=gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
        float y=hit ? hit.GroundFeetY : contact.y;
        transform.position=new Vector3(contact.x,y,0);
        depthGroup.sortingLayerID=RoadDepth.Layer(road);
        depthGroup.sortingOrder=RoadDepth.Order(y,road);
    }
    StormMage caster;
    bool direct;
    public static void Bolt(Vector3 start,Vector3 end,StormMage hand,Enemy victim,int index){
        var arc=Acquire();arc.caster=hand;arc.direct=true;
        arc.Depth(victim,end);arc.source=null;arc.target=victim;arc.a=start;arc.b=end;
        arc.born=MotionPass.Now;arc.delay=index*.018f;arc.life=index==0?.19f:.33f;
        arc.scale=index==0?1.28f:2.7f;arc.width=index==0?.034f:.072f;
        arc.seed=(++effectSequence%10000)*.3187f;arc.simple=false;
        int n=index==0?26:32;
        arc.points=arc.strokeBuffers[n]??(arc.strokeBuffers[n]=new Vector3[n]);
        int layer=victim&&victim.BodySprite?victim.BodySprite.sortingLayerID:hand?hand.GetComponent<SpriteRenderer>().sortingLayerID:0;
        arc.halo=arc.Prepare(arc.halo,"Plasma",layer,51);
        arc.core=arc.Prepare(arc.core,"Filament",layer,52);
        for(int k=0;k<2;k++){
            arc.branchCore[k]=arc.Prepare(arc.branchCore[k],"Fork",layer,52);
            arc.branchHalo[k]=arc.Prepare(arc.branchHalo[k],"Glow",layer,51);
        }
        arc.initialized=true;arc.SetVisible(false);
    }
    void Release()
    {
        caster=null;direct=false;initialized=false;source=target=null;
        gameObject.SetActive(false);
        if(pool.Count<48)pool.Push(this);
        else Destroy(gameObject);
    }
    LineRenderer Prepare(LineRenderer line,string id,int layer,int order)
    {
        if(!line)return ThunderFx.Stroke(transform,id,layer,order);
        line.sortingLayerID=layer;line.sortingOrder=order;
        return line;
    }
    Enemy source,target;
    Vector3 a,b;
    LineRenderer core,halo;
    readonly LineRenderer[] branchCore=new LineRenderer[2], branchHalo=new LineRenderer[2];
    Vector3[] points;
    readonly Vector3[][] strokeBuffers=new Vector3[33][];
    readonly Vector3[][] branches={new Vector3[6],new Vector3[5]};
    float born,delay,life,width,seed,scale;
    bool initialized;
    public void Setup(Enemy from,Enemy to,int stage,bool spirit)
    {
        Depth(to,ThunderFx.EnemyCenter(to));source=from;target=to;a=ThunderFx.EnemyCenter(from);b=ThunderFx.EnemyCenter(to);
        born=MotionPass.Now;delay=stage==1?0f:.055f;life=stage==1?.29f:.23f;
        var sr=to.BodySprite;
        int layer=sr!=null?sr.sortingLayerID:0;
        int order=sr!=null?Mathf.Max(45,sr.sortingOrder+8):45;
        scale=sr!=null?Mathf.Clamp(sr.bounds.size.y,.4f,1.6f):1f;
        width=(stage==1?.056f:.034f)*scale*(spirit?1.08f:1f);
        seed=(++effectSequence % 10000)*.0317f;
        simple=Time.timeScale>=2.5f;
        int n=simple?12:Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a,b)*7f)+7,10,32);
        points=strokeBuffers[n]??(strokeBuffers[n]=new Vector3[n]);
        halo=Prepare(halo,"WhiteBloom",layer,order);
        core=Prepare(core,"WhiteCore",layer,order+1);
        if(!simple)for(int i=0;i<2;i++)
        {
            branchHalo[i]=Prepare(branchHalo[i],"BranchBloom",layer,order);
            branchCore[i]=Prepare(branchCore[i],"BranchCore",layer,order+1);
        }
        initialized=true;
        SetVisible(delay==0f);
        if(visible)Render(0f);
    }
    void SetVisible(bool on)
    {
        visible=on;
        core.enabled=halo.enabled=on;
        for(int i=0;i<2;i++)
        {
            if(branchCore[i])branchCore[i].enabled=on&&!simple;
            if(branchHalo[i])branchHalo[i].enabled=on&&!simple;
        }
    }
    void LateUpdate()
    {
        if(!initialized)return;
        float t=MotionPass.Now-born-delay;
        if(t<0f)return;
        if(t>=life){Release();return;}
        if(caster)a=caster.Hand;
        if(source!=null)a=ThunderFx.EnemyCenter(source);
        if(target!=null){b=ThunderFx.EnemyCenter(target);Depth(target,b);}
        if(!visible)SetVisible(true);
        Render(t);
    }
    float Noise(float k,float time)
    {
        return Mathf.PerlinNoise(seed+k*1.721f,time*19f+seed*.11f)*2f-1f;
    }
    void Render(float t)
    {
        Vector2 d=(Vector2)(b-a);float length=d.magnitude;
        Vector2 dir=length>.001f?d/length:Vector2.right;
        Vector2 side=new Vector2(-dir.y,dir.x);
        float jagged=Mathf.Min(length*.15f,.20f*scale);
        points[0]=a;points[points.Length-1]=b;
        for(int i=1;i<points.Length-1;i++){
            float u=i/(float)(points.Length-1);
            float n=direct ? Noise(i*.32f,t*.24f)*.95f+Noise(i*2,t*.39f)*.55f : Noise(i,t)*.65f+Noise(i*.43f,t*.71f)*.35f;
            points[i]=Vector3.Lerp(a,b,u)+(Vector3)(side*n*jagged*Mathf.Sin(Mathf.PI*u));
        }
        float fade=Mathf.Clamp01((life-t)/Mathf.Max(.06f,life*.6f));
        float flicker=.84f+.16f*Mathf.Abs(Mathf.Sin(t*100f+seed));
        float opacity=fade*flicker;
        CastleWorld.Flash(a,b,opacity*(width>.045f?.83f:.56f));
        ThunderFx.Draw(halo,points,width*3.6f,new Color(.16f,.55f,1,(direct?.6f:.32f)*opacity),new Color(.22f,.65f,1,.38f*opacity));
        ThunderFx.Draw(core,points,width,new Color(1,1,1,opacity),new Color(1,1,1,.9f*opacity));
        if(simple)return;
        for(int k=0;k<2;k++){
            Vector3[] branch=branches[k];
            int at=Mathf.Clamp(Mathf.RoundToInt((points.Length-1)*(k==0?.35f:.67f)),1,points.Length-2);
            Vector3 start=points[at];branch[0]=start;
            float reach=Mathf.Min(length*.20f,.34f*scale)*(k==0?1f:.7f);
            Vector2 aim=(dir*.75f+side*(k==0?1f:-1f)).normalized;
            for(int j=1;j<branch.Length;j++){
                float u=j/(float)(branch.Length-1);
                branch[j]=start+(Vector3)(aim*(u*reach)+side*(Noise(j+10+k*7,t)*.10f*scale*Mathf.Sin(Mathf.PI*u)));
            }
            ThunderFx.Draw(branchHalo[k],branch,width*1.8f,new Color(1,1,1,.22f*opacity),new Color(1,1,1,0));
            ThunderFx.Draw(branchCore[k],branch,width*.60f,new Color(1,1,1,.85f*opacity),new Color(1,1,1,.08f*opacity));
        }
    }
}
