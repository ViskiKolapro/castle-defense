using UnityEngine;
using System.Collections.Generic;

// No renderer is parented to a unit: combat GetComponentsInChildren, status
// sorting groups and hit-test bounds can never pick up a projected copy.
public sealed class WorldShadows
{
    sealed class Slot
    {
        public Transform basis, pose;
        public SpriteRenderer ink;
    }
    readonly List<Slot> pool=new List<Slot>(160);
    readonly Transform root;
    readonly Material sharp,soft,flight;
    readonly Texture2D mask;
    readonly Sprite oval;
    int used,last;
    float density;
    WorldIrradiance grid;
    float night,gain;
    internal void SetLighting(WorldIrradiance map,float darkness,float localGain)
    {
        grid=map;night=darkness;gain=localGain;
    }

    static Material Ink(Shader shader,float blur)
    {
        var m=new Material(shader){hideFlags=HideFlags.DontSave};
        m.SetFloat("_Blur",blur);
        return m;
    }
    public WorldShadows(Transform owner,Shader shader)
    {
        root=owner;
        sharp=Ink(shader,0);soft=Ink(shader,1.25f);flight=Ink(shader,2.7f);
        const int n=64;
        mask=new Texture2D(n,n,TextureFormat.RGBA32,false,true)
            {name="Contact falloff",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,hideFlags=HideFlags.DontSave};
        var texels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float dx=(x+.5f)*2/n-1,dy=(y+.5f)*2/n-1;
            float a=Mathf.Clamp01(1-dx*dx-dy*dy);
            texels[y*n+x]=new Color32(255,255,255,(byte)(255*a*a));
        }
        mask.SetPixels32(texels);mask.Apply(false,true);
        oval=Sprite.Create(mask,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        oval.hideFlags=HideFlags.DontSave;
    }
    public void Begin(float amount){used=0;density=amount;}
    public void End()
    {
        for(int i=used;i<last;i++)
        {
            pool[i].ink.enabled=false;
            pool[i].ink.sprite=null;
        }
        last=used;
    }
    public void Dispose()
    {
        Free(oval);Free(mask);Free(sharp);Free(soft);Free(flight);
    }
    static void Free(Object obj)
    {
        if(!obj)return;
        if(Application.isPlaying)Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }
    Slot Get(Sprite sprite,int layer,int order,Material mat,float alpha)
    {
        Slot s;
        if(used==pool.Count)
        {
            var basis=new GameObject("Ground projection");
            if(!Application.isPlaying)basis.hideFlags=HideFlags.HideAndDontSave;
            basis.transform.SetParent(root,false);
            var pose=new GameObject("Silhouette");
            if(!Application.isPlaying)pose.hideFlags=HideFlags.HideAndDontSave;
            pose.transform.SetParent(basis.transform,false);
            s=new Slot{basis=basis.transform,pose=pose.transform,ink=pose.AddComponent<SpriteRenderer>()};
            pool.Add(s);
        }
        else s=pool[used];
        used++;
        var r=s.ink;
        if(r.sharedMaterial!=mat)r.sharedMaterial=mat;
        if(r.sprite!=sprite)r.sprite=sprite;
        if(r.sortingLayerID!=layer)r.sortingLayerID=layer;
        if(r.sortingOrder!=order)r.sortingOrder=order;
        r.color=new Color(1,1,1,Mathf.Clamp01(density*alpha));
        if(!r.enabled)r.enabled=true;
        return s;
    }
    public enum Prop { None, Cask, Sign, Fence, Oak, Pine, Stones, Stand, Rail, ArrowCask }
    public static Prop Identify(Sprite sprite)
    {
        if(!sprite)return Prop.None;
        switch(sprite.name)
        {
            case "ArrowBarrel":return Prop.ArrowCask;
            case "Cask":return Prop.Cask;
            case "ArrowStand":return Prop.Stand;
            case "Rail":return Prop.Rail;
            case "Sign":return Prop.Sign;
            case "Yard":return Prop.Fence;
            case "Oak":case "Grove oak":return Prop.Oak;
            case "Pine":return Prop.Pine;
            case "Stones":return Prop.Stones;
            default:return Prop.None;
        }
    }
    // Draw onto the ground directly behind the prop. The sign's feet have
    // separate contact marks, with a gap under the suspended board.
    public void Decor(SpriteRenderer r,Prop kind,bool projected)
    {
        if(kind==Prop.None||!r||!r.sprite||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)return;
        float a=r.color.a;
        if(a<.005f)return;
        var b=r.sprite.bounds;
        var t=r.transform;
        float w=b.size.x*Mathf.Abs(t.lossyScale.x), h=b.size.y*Mathf.Abs(t.lossyScale.y);
        int layer=r.sortingLayerID,order=r.sortingOrder-1;
        Vector3 Ground(float u,float v)
        {
            if(r.flipX)u=1-u;
            if(r.flipY)v=1-v;
            return t.TransformPoint(b.min+new Vector3(b.size.x*u,b.size.y*v,0));
        }
        var foot=Ground(.5f,.07f);
        bool rack=kind==Prop.Stand;
        bool rail=kind==Prop.Rail;
        float density=.32f;
        switch(kind)
        {
            case Prop.Cask:
                foot=Ground(.5f,.064f);
                Contact(foot,layer,order,w*1.26f,h*.23f,.65f*a);
                Contact(foot,layer,order,w*.99f,h*.12f,.88f*a);
                break;
            case Prop.ArrowCask:
                foot=Ground(.5f,.025f);
                Contact(foot,layer,order,w*1.58f,h*.31f,.68f*a);
                Contact(foot+Vector3.right*(w*.08f),layer,order,w*1.36f,h*.25f,.58f*a);
                Contact(foot,layer,order,w*1.04f,h*.126f,.94f*a);
                break;
            case Prop.Stand:case Prop.Sign:
                if(rack)
                {
                    foot=Ground(.5f,.024f);
                    Contact(foot,layer,order,w*1.38f,h*.22f,.69f*a);
                    Contact(Ground(.07f,.043f),layer,order,w*.27f,h*.11f,.84f*a);
                    Contact(Ground(.50f,.095f),layer,order,w*.24f,h*.09f,.70f*a);
                    Contact(Ground(.925f,.043f),layer,order,w*.27f,h*.11f,.84f*a);
                    break;
                }
                foot=Ground(.43f,.073f);
                Contact(Ground(.237f,.075f),layer,order,.40f*w,.144f*h,.82f*a);
                Contact(Ground(.615f,.075f),layer,order,.40f*w,.144f*h,.82f*a);
                density=.39f;
                break;
            case Prop.Rail:case Prop.Fence:
                if(rail)
                {
                    foot=Ground(.5f,.034f);
                    Contact(foot,layer,order,w*1.09f,h*.25f,.56f*a);
                    Contact(Ground(.08f,.06f),layer,order,w*.21f,h*.19f,.78f*a);
                    Contact(Ground(.92f,.06f),layer,order,w*.21f,h*.19f,.78f*a);
                    break;
                }
                Contact(foot,layer,order,w*1.18f,h*.28f,.65f*a);
                Contact(Ground(.68f,.064f),layer,order,w*.35f,h*.14f,.75f*a);
                break;
            case Prop.Oak:case Prop.Pine:
                bool pine=kind==Prop.Pine;
                float baseWidth=w*(pine?.46f:.61f);
                Contact(foot,layer,order,baseWidth,h*.095f,.70f*a);
                Contact(foot+Vector3.right*h*.084f,layer,order,w*.96f,h*.17f,.33f*a);
                density=.16f;
                break;
            case Prop.Stones:
                Contact(foot,layer,order,w*1.1f,h*.21f,.61f*a);
                density=.19f;
                break;
        }
        if(projected)Cast(r,foot,order,density*a,.195f,17);
    }
    public void Contact(Vector3 ground,int layer,int order,float width,float depth,float alpha,float rotation=0f)
    {
        if(alpha<.005f||width<=0||depth<=0)return;
        var s=Get(oval,layer,order,sharp,alpha);
        s.basis.SetPositionAndRotation(ground,rotation==0?Quaternion.identity:Quaternion.Euler(0,0,rotation));
        s.basis.localScale=new Vector3(width,depth,1);
        s.pose.localPosition=Vector3.zero;s.pose.localRotation=Quaternion.identity;
        s.pose.localScale=Vector3.one;
        s.ink.flipX=false;s.ink.flipY=false;
    }
    // Rotate -> compress -> rotate back by the angle of the compressed X axis.
    // Both feet remain on the same baseline and even the death pose is retained.
    public void Cast(SpriteRenderer r,Vector3 basePoint,int order,float alpha,float pitch,float angle,
                     float altitude=0f,Sprite unit=null,float unitScale=1f)
    {
        if(alpha<.005f)return;
        // At night the sun cast recedes. Nearby sources pull the silhouette
        // away from the brighter side. Contact shadows stay under the feet.
        angle*=KeepSky.ShadowSide;
        pitch*=KeepSky.ShadowLength;
        alpha*=1f-.85f*KeepSky.Eclipse;
        if(grid!=null)
        {
            var light=gain>0?grid.Slope(basePoint):Vector2.zero;
            float strength=Mathf.Clamp01(light.y*gain*1.32f);
            float side=Mathf.Clamp(light.x*gain*2.5f,-1f,1f);
            float bias=(.22f+.78f*night)*strength;
            angle=Mathf.Lerp(angle*(1f-(.88f-.48f*KeepSky.Light)*night),side*28f,bias);
            pitch*=1f-.48f*night+.33f*strength*night;
            alpha*=1f-(.80f-.22f*KeepSky.Light)*night+strength*(.08f+.96f*night);
        }
        bool high=altitude>0;
        var s=Get(unit?unit:r.sprite,r.sortingLayerID,order,high?flight:soft,alpha);
        float a=angle*Mathf.Deg2Rad, sn=Mathf.Sin(a),cs=Mathf.Cos(a);
        float q=Mathf.Sqrt(cs*cs+pitch*pitch*sn*sn);
        float undo=Mathf.Atan2(pitch*sn,cs)*Mathf.Rad2Deg;
        var tilt=Quaternion.Euler(0,0,-angle);
        var t=r.transform;
        Vector3 origin=basePoint+Vector3.right*(altitude*.23f*Mathf.Clamp(angle/20f,-1,1));
        s.basis.SetPositionAndRotation(origin,Quaternion.Euler(0,0,undo));
        s.basis.localScale=new Vector3(1/q,pitch/q,1);
        Vector3 offset=t.position-basePoint;
        if(unit)offset=new Vector3(-unit.bounds.center.x,-unit.bounds.min.y,0)*unitScale;
        offset.y-=altitude;
        s.pose.localPosition=tilt*offset;
        s.pose.localRotation=tilt*t.rotation;
        s.pose.localScale=unit?new Vector3(unitScale,unitScale,1):t.lossyScale;
        s.ink.flipX=r.flipX;s.ink.flipY=r.flipY;
    }
}
