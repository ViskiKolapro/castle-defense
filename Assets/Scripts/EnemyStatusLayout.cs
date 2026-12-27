using System;
using System.Collections.Generic;
using UnityEngine;

// One HUD anchor over the actual painted model, independent of old prefab bounds.
// Distinct effects still have distinct icons; the layout alone is shared.
[DefaultExecutionOrder(1000)]
public sealed class EnemyStatusLayout : MonoBehaviour
{
    internal static readonly Color32 Hostile=new Color32(245,48,53,255);
    internal static readonly Color32 Friendly=new Color32(62,228,88,255);
    public const float BarScale=.5f;
    public const float IconScale=1f/1.5f;
    const int PerRow=6;
    static Sprite pixel;
    Enemy enemy;
    SpriteRenderer body, bg, fill;
    float oldWidth,oldHeight,hp;
    bool hpVisible;
    readonly List<Entry> entries=new List<Entry>(8);
    readonly List<Entry> visible=new List<Entry>(8);
    readonly Dictionary<Transform,Entry> byTarget=new Dictionary<Transform,Entry>();
    int serial;
    sealed class Entry
    {
        public Transform target;
        public SpriteRenderer sprite;
        public Action<Vector3,float> draw;
        public float size,pop=1f;
        public int priority,serial;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetArt(){pixel=null;}
    void Awake()
    {
        enemy=GetComponent<Enemy>();
        body=GetComponent<SpriteRenderer>();
        Measure();
    }
    void Measure()
    {
        Transform old=enemy!=null?enemy.healthBarFill:null;
        if(old!=null&&old.parent!=null)
        {
            var sr=old.GetComponent<SpriteRenderer>();
            Vector2 sz=sr!=null&&sr.sprite!=null?(Vector2)sr.sprite.bounds.size:Vector2.one;
            // The previous Enemy.UpdateHealthBar authored full local size 1.1 x .1.
            oldWidth=Mathf.Abs(old.parent.lossyScale.x)*1.1f*sz.x;
            oldHeight=Mathf.Abs(old.parent.lossyScale.y)*.1f*sz.y;
        }
        else
        {
            oldWidth=body!=null?body.bounds.size.x:1f;
            oldHeight=.1f;
        }
        oldWidth=Mathf.Max(.06f,oldWidth);
        oldHeight=Mathf.Max(.02f,oldHeight);
    }
    public float LegacyWidth=>oldWidth;
    public float BarWidth=>oldWidth*BarScale;
    public float BarHeight=>oldHeight*BarScale;
    public float Small(float original)=>Mathf.Max(.025f,original*IconScale);
    static Sprite Pixel()
    {
        if(pixel!=null)return pixel;
        var t=Texture2D.whiteTexture;
        pixel=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),t.width,0,SpriteMeshType.FullRect);
        return pixel;
    }
    SpriteRenderer MakeBar(string name,Color color,int order)
    {
        var go=new GameObject(name);go.transform.SetParent(transform,false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=Pixel();sr.color=color;
        if(body!=null){sr.sharedMaterial=body.sharedMaterial;sr.sortingLayerID=body.sortingLayerID;}
        sr.sortingOrder=order;return sr;
    }
    public void SetHealth(float fraction,bool show)
    {
        hp=Mathf.Clamp01(fraction);
        bool next=show&&hp>0f;
        if(next==hpVisible&&(!next||(bg&&fill)))return;
        hpVisible=next;
        if(!hpVisible)
        {
            if(bg!=null)bg.gameObject.SetActive(false);
            if(fill!=null)fill.gameObject.SetActive(false);
            return;
        }
        if(bg==null)
        {
            bg=MakeBar("CompactHpBase",new Color32(69,22,26,245),45);
            fill=MakeBar("CompactHpValue",Hostile,46);
        }
        bg.gameObject.SetActive(true);fill.gameObject.SetActive(true);
    }
    Vector3 Anchor()
    {
        float top=enemy!=null?enemy.StatusHeadY:(body!=null?body.bounds.max.y:transform.position.y+.5f);
        return new Vector3(transform.position.x,top+.055f+BarHeight*.5f,transform.position.z);
    }
    static void WorldSize(Transform t,float w,float h)
    {
        var p=t.parent!=null?t.parent.lossyScale:Vector3.one;
        t.localScale=new Vector3(w/Mathf.Max(.0001f,Mathf.Abs(p.x)),h/Mathf.Max(.0001f,Mathf.Abs(p.y)),1f);
    }
    void UpdateBar(Vector3 p)
    {
        if(!hpVisible||bg==null||fill==null)return;

        bg.transform.position=p;
        WorldSize(bg.transform,BarWidth,BarHeight);
        float w=BarWidth*hp;
        fill.transform.position=p+Vector3.left*((BarWidth-w)*.5f);
        WorldSize(fill.transform,Mathf.Max(.00001f,w),BarHeight);
    }
    Entry Register(Transform target,float size,int priority)
    {
        if(target==null)return null;
        if(!byTarget.TryGetValue(target,out var e))
        {
            e=new Entry{target=target,priority=priority,serial=serial++};
            byTarget.Add(target,e);entries.Add(e);
            entries.Sort((a,b)=>a.priority!=b.priority?a.priority.CompareTo(b.priority):a.serial.CompareTo(b.serial));
        }
        e.size=Mathf.Max(.025f,size);return e;
    }
    public void Icon(SpriteRenderer sprite,float size,int priority)
    {
        if(sprite==null)return;
        var e=Register(sprite.transform,size,priority);
        e.sprite=sprite;if(sprite.sortingOrder!=55)sprite.sortingOrder=55;
    }
    internal void Forget(Transform root)
    {
        if(!byTarget.TryGetValue(root,out var e))return;
        entries.Remove(e);byTarget.Remove(root);
    }
    public void Root(Transform root,float size,float pop,int priority)
    {
        var e=Register(root,size,priority);
        if(e!=null)e.pop=pop;
    }
    public void Custom(Transform root,float size,int priority,Action<Vector3,float> render)
    {
        var e=Register(root,size,priority);
        if(e!=null)e.draw=render;
    }
    public void Hide()
    {
        SetHealth(0f,false);
        foreach(var e in entries)
            if(e.target!=null)e.target.gameObject.SetActive(false);
    }
    void LateUpdate()
    {
        if(enemy==null||enemy.IsDead){Hide();return;}
        if(!hpVisible&&entries.Count==0)return;
        visible.Clear();
        for(int i=entries.Count-1;i>=0;i--)
        {
            var e=entries[i];
            if(e.target==null)
            {
                byTarget.Remove(e.target);entries.RemoveAt(i);continue;
            }
        }
        foreach(var e in entries)
            if(e.target.gameObject.activeInHierarchy&&(e.sprite==null||e.sprite.enabled))visible.Add(e);
        if(!hpVisible&&visible.Count==0)return;
        Vector3 anchor=Anchor();
        if(hpVisible)UpdateBar(anchor);
        if(visible.Count==0)return;
        // If health is full, retain the same anchor but omit the invisible bar.
        float bottom=anchor.y+BarHeight*.5f+.035f;
        for(int start=0;start<visible.Count;start+=PerRow)
        {
            int end=Mathf.Min(visible.Count,start+PerRow);
            float width=0f,rowHeight=0f;
            for(int i=start;i<end;i++)
            {
                var e=visible[i];width+=e.size;
                if(i>start)width+=.027f;
                rowHeight=Mathf.Max(rowHeight,e.size);
            }
            float x=anchor.x-width*.5f;
            for(int i=start;i<end;i++)
            {
                var e=visible[i];
                Vector3 pos=new Vector3(x+e.size*.5f,bottom+rowHeight*.5f,anchor.z);
                if(e.draw!=null)e.draw(pos,e.size);
                else
                {
                    e.target.position=pos;
                    if(e.sprite!=null&&e.sprite.sprite!=null)
                    {
                        var sz=e.sprite.sprite.bounds.size;
                        float factor=e.size/Mathf.Max(.001f,Mathf.Max(sz.x,sz.y));
                        WorldSize(e.target,factor,factor);
                    }
                    else WorldSize(e.target,e.size*e.pop,e.size*e.pop);
                }
                x+=e.size+.027f;
            }
            bottom+=rowHeight+.025f;
        }
    }
}
