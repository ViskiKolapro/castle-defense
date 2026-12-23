using UnityEngine;
using System.Collections.Generic;

// Local to one caster. An inactive pool holds only renderer objects, no timers.
// Scaled battle time drives flight, fade and thaw even at 3x.
public sealed class FrostEffects
{
    readonly SpriteRenderer owner;
    GameObject root;
    readonly Stack<SpriteRenderer> free=new Stack<SpriteRenderer>();
    readonly List<SpriteRenderer> all=new List<SpriteRenderer>();
    struct Puff
    {
        public SpriteRenderer sr;
        public Vector3 start,scale,drift;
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
        live.Add(new Puff{sr=sr,born=Time.time,life=life,start=t.position,scale=t.localScale,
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
        Fade(Acquire(5,p,size,size,39),.24f,.97f,.68f,Vector3.zero,0,20);
        for(int i=0;i<4;i++)
        {
            float angle=i*90f+28f;
            var v=new Vector3(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad)*.75f,0);
            Fade(Acquire(1,p,size*.26f,size*.11f,38),.26f,.95f,-.15f,v*size*.64f,angle,25);
        }
    }
    public void Field(Vector2 center,Vector2 size,bool strip,float seconds,int layer,int order)
    {
        Vector3 pos=new Vector3(center.x,center.y,owner!=null?owner.transform.position.z:0f);
        int cells=strip?Mathf.Max(3,Mathf.CeilToInt(size.x/(size.y*1.15f))):1;
        float dx=size.x/cells;
        for(int i=0;i<cells;i++)
        {
            Vector3 spot=pos+Vector3.right*((i+.5f)*dx-size.x*.5f);
            float width=strip?Mathf.Min(dx*1.5f,dx*(1+Mathf.Min(i,cells-i-1))):size.x;
            var rune=Acquire(4,spot,width,size.y,order);
            rune.sortingLayerID=layer;
            Fade(rune,seconds,strip ? .53f:.82f,.13f,Vector3.zero,0,0,.76f);
            if(strip&&i>0)
            {
                var bridge=Acquire(5,spot-Vector3.right*dx*.5f,dx*1.55f,size.y*.94f,order);
                bridge.sortingLayerID=layer;
                Fade(bridge,seconds,.62f,.19f,Vector3.zero,0,0,.71f);
            }
            int count=strip?5:10;
            for(int k=0;k<count;k++)
            {
                float a=2*Mathf.PI*(k+.31f*i)/count;
                var v=new Vector3(dx*Mathf.Cos(a)*.39f,size.y*Mathf.Sin(a)*.36f,0);
                float scale=.10f+.07f*Mathf.Abs(Mathf.Sin(3.7f*i+2.2f*k));
                var glint=Acquire(2,spot+v,scale,scale,order+2);
                glint.sortingLayerID=layer;
                Fade(glint,seconds*(.54f+.44f*scale/.17f),.94f,.40f,Vector3.up*(scale*1.7f),a*57.3f,84f,.28f);
            }
            if(!strip||i%2==0)Burst(spot,strip ? .73f:1.2f);
        }
    }
    public void Tick()
    {
        for(int i=live.Count-1;i>=0;i--)
        {
            var p=live[i];
            float f=(Time.time-p.born)/p.life;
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
        live.Clear();
        foreach(var sr in all)Release(sr);
    }
    public void Dispose()
    {
        live.Clear();free.Clear();all.Clear();
        if(root!=null)Object.Destroy(root);
    }
}
