using UnityEngine;

// Cosmetic only: actual control and its duration are still governed by Enemy.
// Draw after the enemy's pose, but before the compact status HUD.
[DefaultExecutionOrder(100)]
public sealed class FrostStatusVisual : MonoBehaviour
{
    const float RiseSeconds=.24f;
    const int RevealSteps=16;
    static readonly Sprite[] revealFrames=new Sprite[RevealSteps];
    static Sprite fullIce;
    Enemy enemy;
    SpriteRenderer shell,flake,body;
    Transform depthParent;
    bool wasFrozen;
    float riseStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetArt()
    {
        fullIce=null;
        System.Array.Clear(revealFrames,0,revealFrames.Length);
    }

    // Reveal the top of the crystal first, then the portion that was still
    // beneath the soil. All slices share the same existing texture atlas.
    // No texture copy, shader change or per-frame Sprite.Create.
    internal static void WarmArt()
    {
        Sprite source=FrostArt.Fx(3);
        if(source==null)return;
        if(fullIce==source&&revealFrames[0]!=null)return;
        for(int i=0;i<RevealSteps-1;i++)
            if(revealFrames[i]!=null)Destroy(revealFrames[i]);
        fullIce=source;
        Rect r=source.rect;
        for(int i=0;i<RevealSteps-1;i++)
        {
            float f=Mathf.Lerp(.07f,1f,i/(RevealSteps-1f));
            float h=Mathf.Clamp(Mathf.Round(r.height*f),1f,r.height);
            // Sprite.rect is in bottom-left texture coordinates.
            var crop=new Rect(r.x,r.yMax-h,r.width,h);
            revealFrames[i]=Sprite.Create(source.texture,crop,new Vector2(.5f,.5f),
                source.pixelsPerUnit,0,SpriteMeshType.FullRect);
        }
        revealFrames[RevealSteps-1]=source;
    }

    static Sprite Reveal(float growth)
    {
        if(fullIce==null||revealFrames[0]==null)WarmArt();
        int index=Mathf.Clamp(Mathf.RoundToInt(growth*(RevealSteps-1)),0,RevealSteps-1);
        return revealFrames[index]!=null?revealFrames[index]:fullIce;
    }

    void Awake()
    {
        enemy=GetComponent<Enemy>();
        body=GetComponent<SpriteRenderer>();
    }

    SpriteRenderer Create(string id,Sprite sprite,int order,Transform parent=null)
    {
        var go=new GameObject(id);
        go.transform.SetParent(parent!=null?parent:transform,false);
        var sr=go.AddComponent<SpriteRenderer>();
        sr.sprite=sprite;
        if(body!=null){sr.sharedMaterial=body.sharedMaterial;sr.sortingLayerID=body.sortingLayerID;}
        sr.sortingOrder=order;
        sr.enabled=false;
        return sr;
    }

    void EnsureShell()
    {
        // The cage belongs to the enemy's depth group, so front-row enemies and
        // foreground flames can occlude it naturally instead of every cage
        // appearing above every unit on the battlefield.
        if(depthParent==null)depthParent=transform.Find("RoadFeet");
        Transform parent=depthParent!=null?depthParent:transform;
        int order=depthParent!=null?2:(body!=null?body.sortingOrder+1:34);
        if(shell==null)shell=Create("IceCage",FrostArt.Fx(3),order,parent);
        else if(shell.transform.parent!=parent)shell.transform.SetParent(parent,true);
        shell.sortingOrder=order;
        CastleWorld.Bind(shell,CastleWorld.Kind.Ice);
    }
    float FeetY(Bounds bounds)
    {
        float y=enemy.GroundFeetY;
        // Fallback for old prefabs lacking the road-feet art anchor.
        return depthParent!=null?y:bounds.min.y;
    }
    void BeginRise()
    {
        EnsureShell();
        wasFrozen=true;
        riseStarted=Time.time;
        if(shell.sprite==null)return;
        Bounds b=enemy.DisplayBounds;
        float h=Mathf.Max(.15f,b.size.y);
        float w=Mathf.Max(.15f,b.size.x);
        Vector3 feet=new Vector3(enemy.transform.position.x,FeetY(b),enemy.transform.position.z);
        FrostGroundBurst.Emit(feet,h,w,body);
    }

    public void Refresh(bool firstFreeze=false)
    {
        // A late status refresh cannot recreate an ice shell on a corpse.
        if(enemy==null||enemy.IsDead){ClearOnDeath();return;}
        enabled=true;
        if(flake==null)flake=Create("FrostStatus",FrostArt.Fx(2),55);
        if(enemy.IsFrozen&&(firstFreeze||!wasFrozen))
            BeginRise();
        DrawStatus();
    }

    // Enemy.Die calls this synchronously, before the delayed corpse animation.
    public void ClearOnDeath()
    {
        if(shell!=null){shell.enabled=false;shell.gameObject.SetActive(false);Destroy(shell.gameObject);shell=null;}
        if(flake!=null){flake.enabled=false;flake.gameObject.SetActive(false);Destroy(flake.gameObject);flake=null;}
        wasFrozen=false;
        enabled=false;
    }
    void OnDisable()
    {
        if(shell!=null)shell.enabled=false;
        if(flake!=null)flake.enabled=false;
        wasFrozen=false;
    }
    void LateUpdate(){DrawStatus();}

    void DrawStatus()
    {
        if(enemy==null||enemy.IsDead){ClearOnDeath();return;}
        if(!enemy.HasFrost)
        {
            enabled=false;
            return;
        }
        bool frozen=enemy.IsFrozen;
        if(frozen&&!wasFrozen)BeginRise();
        if(!frozen)wasFrozen=false;

        var bounds=enemy.DisplayBounds;
        float width=Mathf.Max(.15f,bounds.size.x),height=Mathf.Max(.15f,bounds.size.y);
        float originalHeight=body!=null?body.bounds.size.y:height;
        float size=enemy.StatusHud.Small(Mathf.Clamp(originalHeight*.38f,.16f,.3f));
        if(shell!=null)
        {
            shell.enabled=frozen;
            if(frozen&&shell.sprite!=null)
            {
                float u=Mathf.Clamp01((Time.time-riseStarted)/RiseSeconds);
                float growth=1f-Mathf.Pow(1f-u,2.5f);
                float spread=Mathf.SmoothStep(.84f,1f,u);
                Sprite visiblePart=Reveal(growth);
                if(visiblePart!=null)shell.sprite=visiblePart;
                // Bottom remains fixed in the road; the ice pushes upwards.
                // This is not a centered pop or a floating overlay.
                float bottom=FeetY(bounds)-height*.045f;
                float fullHeight=Mathf.Max(height*1.18f,bounds.max.y-bottom+height*.08f);
                float actualHeight=fullHeight*Mathf.Lerp(.07f,1f,growth);
                float actualWidth=Mathf.Max(width*1.25f,height*.82f)*spread;
                Vector3 center=new Vector3(bounds.center.x,bottom+actualHeight*.5f,bounds.center.z);
                Place(shell,center,actualWidth,actualHeight);
                float alpha=Mathf.Lerp(.28f,.72f,growth)+.045f*Mathf.Sin(Time.time*10f)*u;
                shell.color=new Color(Mathf.Lerp(.97f,.86f,u),.97f,1f,Mathf.Clamp01(alpha));
            }
        }

        if(flake==null)flake=Create("FrostStatus",FrostArt.Fx(2),55);
        flake.enabled=true;
        flake.color=frozen?Color.white:new Color(.51f,.87f,1f);
        enemy.StatusHud.Icon(flake,size,30);
    }

    static void Place(SpriteRenderer sr,Vector3 p,float w,float h)
    {
        if(sr.sprite==null)return;
        var parent=sr.transform.parent;
        var scale=parent!=null?parent.lossyScale:Vector3.one;
        var s=sr.sprite.bounds.size;
        sr.transform.position=p;
        sr.transform.localScale=new Vector3(w/Mathf.Max(.001f,Mathf.Abs(scale.x)*s.x),
            h/Mathf.Max(.001f,Mathf.Abs(scale.y)*s.y),1);
    }
}
