using UnityEngine;
using System.Collections.Generic;

public sealed class FrostEffects
{
    static readonly int SealRect=Shader.PropertyToID("_KeepSealRect");
    static readonly int SealTime=Shader.PropertyToID("_KeepSealTime");
    static FrostEffects currentSeal;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSeal()
    {
        currentSeal=null;
        Shader.SetGlobalVector(SealTime,Vector4.zero);
        Shader.SetGlobalVector(SealRect,Vector4.zero);
    }
    readonly SpriteRenderer owner;
    GameObject root;
    readonly Stack<SpriteRenderer> free=new Stack<SpriteRenderer>();
    readonly List<SpriteRenderer> all=new List<SpriteRenderer>();
    struct Puff
    {
        public SpriteRenderer sr;
        public Vector3 start,scale,drift;
        public bool cosmetic;
        public float born,life,opacity,grow,spin,angle,hold;
    }
    readonly List<Puff> live=new List<Puff>();
    public FrostEffects(SpriteRenderer source){owner=source;}

    public SpriteRenderer Acquire(int sprite,Vector3 position,float width,float height,int order)
    {
        if(root==null)root=new GameObject("Ice Mage · effects");
        SpriteRenderer sr;
        if(free.Count>0)sr=free.Pop();
        else
        {
            var go=new GameObject("Frost");
            go.transform.SetParent(root.transform,false);
            sr=go.AddComponent<SpriteRenderer>();
            all.Add(sr);
            if(owner!=null)sr.sharedMaterial=owner.sharedMaterial;
        }
        sr.sprite=FrostArt.Fx(sprite);
        sr.sortingLayerID=owner!=null?owner.sortingLayerID:0;
        sr.sortingOrder=order;
        sr.color=Color.white;
        var size=sr.sprite!=null?sr.sprite.bounds.size:Vector3.one;
        sr.transform.localScale=new Vector3(width/Mathf.Max(.01f,size.x),height/Mathf.Max(.01f,size.y),1);
        sr.transform.SetPositionAndRotation(position,Quaternion.identity);
        sr.gameObject.SetActive(true);
        return sr;
    }
    public void Release(SpriteRenderer sr)
    {
        if(sr==null||!sr.gameObject.activeSelf)return;
        sr.gameObject.SetActive(false);free.Push(sr);
    }
    void Fade(SpriteRenderer sr,float life,float opacity,float grow,Vector3 drift,float angle=0,float spin=0,float hold=0)
    {
        var t=sr.transform;
        live.Add(new Puff{sr=sr,cosmetic=hold==0,born=hold==0?MotionPass.Now:Time.time,life=life,start=t.position,scale=t.localScale,
            opacity=opacity,grow=grow,drift=drift,angle=angle,spin=spin,hold=hold});
        t.localScale*=1-grow;
        t.rotation=Quaternion.Euler(0,0,angle);
        sr.color=new Color(1,1,1,opacity);
    }
    public void Wake(Vector3 p,float angle,bool shard)
    {
        if(live.Count>200)return;
        var sr=Acquire(shard?1:0,p,shard ? .41f:.18f,shard ? .10f:.18f,35);
        Fade(sr,.092f,.38f,-.18f,Vector3.down*.07f,angle,shard?0f:80f);
    }
    public void Burst(Vector3 p,float size)
    {
        Fade(Acquire(5,p,size,size*IceBalance.GroundAspect,39),.24f,.97f,.68f,Vector3.zero);
        for(int i=0;i<4;i++)
        {
            float angle=i*90f+28f;
            var v=new Vector3(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad)*IceBalance.GroundAspect,0);
            Fade(Acquire(1,p,size*.26f,size*.11f,38),.26f,.95f,-.15f,v*size*.64f,angle,25);
        }
    }
    static Sprite oval,lane;
    static Sprite GroundMark(bool strip)
    {
        Sprite existing=strip?lane:oval;
        if(existing)return existing;
        const int w=512,h=256;
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            float u=(2*x+1f)/w-1,v=(2*y+1f)/h-1;
            float d=strip?Mathf.Max(Mathf.Abs(v),Mathf.Abs(u)):Mathf.Sqrt(u*u+v*v);
            if(d>1)continue;
            float edge=Mathf.Exp(-Mathf.Pow((1-d)*47,2));
            float inner=Mathf.Exp(-Mathf.Pow((.91f-d)*98,2));
            float frost=.5f+.5f*Mathf.Cos(52*u+4*Mathf.Sin(19*v))*Mathf.Sin(36*v-15*u);
            float light=Mathf.Clamp01(.92f*edge+.53f*inner+.16f*frost);
            pixels[y*w+x]=new Color(.17f+.83f*light,.68f+.32f*light,1,.20f+.19f*d+.61f*light);
        }
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pixels);tex.Apply(false,true);
        var result=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        if(strip)lane=result;else oval=result;
        return result;
    }
    public void Field(Vector2 center,Vector2 size,bool strip,float seconds,int layer,int order)
    {
        Vector3 pos=new Vector3(center.x,center.y,owner!=null?owner.transform.position.z:0f);
        currentSeal=this;
        Shader.SetGlobalVector(SealRect,new Vector4(center.x,center.y,
            2f/Mathf.Max(.001f,size.x),2f/Mathf.Max(.001f,size.y)));
        Shader.SetGlobalVector(SealTime,new Vector4(Time.time,1f/Mathf.Max(.001f,seconds),strip?1f:0f,1f));
        if(!surface){
            var shader=Resources.Load<Shader>("ForestKeep/RoadIce");
            if(shader && shader.isSupported)surface=new Material(shader);
        }
        if(surface){
            if(root==null)root=new GameObject("Ice Mage · effects");
            if(!sheet){
                var go=new GameObject("Road ice");
                go.transform.SetParent(root.transform,false);
                sheet=go.AddComponent<SpriteRenderer>();
                sheet.sprite=ThunderFx.Pixel;
                sheet.sharedMaterial=surface;
            }
            sheet.sortingLayerID=layer;
            sheet.sortingOrder=order;
            sheet.transform.position=pos;
            sheet.transform.localScale=new Vector3(size.x,size.y,1);
            sheet.enabled=true;
            startTime=Time.time;
            lifetime=Mathf.Max(.001f,seconds);
            surface.SetVector("_IceShape",new Vector4(size.x,size.y,strip?1:0,Mathf.Repeat(center.x*7f+Time.time,29f)));
            surface.SetFloat("_IceAge",0f);
        }else{
            var rim=Acquire(4,pos,size.x,size.y,order);
            rim.sortingLayerID=layer;
            rim.sprite=GroundMark(strip);
            var dims=rim.sprite.bounds.size;
            rim.transform.localScale=new Vector3(size.x/dims.x,size.y/dims.y,1);
            Fade(rim,seconds,1,0,Vector3.zero,0,0,.87f);
        }
    }
    Material surface;
    SpriteRenderer sheet;
    float startTime,lifetime;
    public void Tick()
    {
        if(sheet && sheet.enabled && surface){
            float age=Mathf.Clamp01((Time.time-startTime)/lifetime);
            surface.SetFloat("_IceAge",age);
            if(age>=1f)sheet.enabled=false;
        }
        for(int i=live.Count-1;i>=0;i--)
        {
            var p=live[i];
            float f=((p.cosmetic?MotionPass.Now:Time.time)-p.born)/p.life;
            if(f>=1f){Release(p.sr);live.RemoveAt(i);continue;}
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(p.hold,1,f));
            float grow=1-p.grow*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(f*4)));
            var t=p.sr.transform;
            t.localScale=p.scale*grow;
            t.SetPositionAndRotation(p.start+p.drift*(2*f-f*f),Quaternion.Euler(0,0,p.angle+p.spin*f));
            p.sr.color=new Color(1,1,1,p.opacity*fade);
        }
    }
    public void Clear()
    {
        if(currentSeal==this)ResetSeal();
        if(sheet)sheet.enabled=false;
        live.Clear();
        foreach(var sr in all)Release(sr);
    }
    public void Dispose()
    {
        if(currentSeal==this)ResetSeal();
        live.Clear();free.Clear();all.Clear();
        if(surface)Object.Destroy(surface);
        if(root!=null)Object.Destroy(root);
    }
}
