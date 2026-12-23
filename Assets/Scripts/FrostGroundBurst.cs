using UnityEngine;

// One scene-local pool for the small ground reaction on fresh hard freezes.
// No physics, colliders, damage, gameplay RNG or per-monster particle systems.
public sealed class FrostGroundBurst : MonoBehaviour
{
    const int GroundSlots=32, Capacity=128;
    struct Piece
    {
        public SpriteRenderer view;
        public Vector3 origin;
        public float age,life,dx,dy,lift,width,height,tilt,spin;
        public int kind; // 0 = ground fracture, 1 = soil chip, 2 = ice chip
        public bool active;
    }

    static FrostGroundBurst instance;
    readonly Piece[] pieces=new Piece[Capacity];
    int groundCursor,debrisCursor=GroundSlots,groundUsed,debrisUsed;
    uint counter;
    Camera cam;
    Sprite crack,soil,ice;
    Texture2D crackTex,soilTex,iceTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics(){instance=null;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void WarmAtSceneLoad()
    {
        if(GameStateManager.Instance!=null)
        {
            FrostStatusVisual.WarmArt();
            Ensure();
        }
    }

    static FrostGroundBurst Ensure()
    {
        if(instance!=null)return instance;
        var root=new GameObject("Ice eruption · pooled ground particles");
        instance=root.AddComponent<FrostGroundBurst>();
        instance.Build();
        return instance;
    }
    void Build()
    {
        cam=Camera.main;
        crack=BuildCrack(out crackTex);
        soil=BuildChip(false,out soilTex);
        ice=BuildChip(true,out iceTex);
        for(int i=0;i<Capacity;i++)
        {
            var go=new GameObject(i<GroundSlots?"Ground fracture":"Small fragment");
            go.transform.SetParent(transform,false);
            var sr=go.AddComponent<SpriteRenderer>();
            sr.enabled=false;
            go.SetActive(false);
            pieces[i].view=sr;
        }
    }

    public static void Emit(Vector3 feet,float height,float width,SpriteRenderer source)
    {
        var game=GameStateManager.Instance;
        if(game!=null&&(game.currentState!=GameStateManager.GameState.Battle||
            (game.waveSpawner!=null&&!game.waveSpawner.IsWaveActive)))return;

        Camera camera=instance!=null&&instance.cam!=null?instance.cam:Camera.main;
        if(camera!=null)
        {
            Vector3 v=camera.WorldToViewportPoint(feet);
            if(v.x<-.06f||v.x>1.06f||v.y<-.06f||v.y>1.06f)return;
        }
        Ensure().Burst(feet,Mathf.Max(.15f,height),Mathf.Max(.15f,width),source);
    }

    static float Hash(uint seed)
    {
        // A local integer hash; no mutation of UnityEngine.Random.
        unchecked
        {
            seed^=seed>>16;seed*=0x7feb352du;
            seed^=seed>>15;seed*=0x846ca68bu;
            seed^=seed>>16;
            return (seed&0x00ffffffu)/16777216f;
        }
    }
    int Claim(bool ground)
    {
        int begin=ground?0:GroundSlots,end=ground?GroundSlots:Capacity;
        if((ground?groundUsed:debrisUsed)>=end-begin)return -1;
        int cursor=ground?groundCursor:debrisCursor;
        int count=end-begin;
        for(int i=0;i<count;i++)
        {
            int index=begin+(cursor-begin+i)%count;
            if(pieces[index].active)continue;
            int next=begin+(index-begin+1)%count;
            if(ground){groundCursor=next;groundUsed++;}
            else{debrisCursor=next;debrisUsed++;}
            return index;
        }
        return -1;
    }

    void Burst(Vector3 feet,float h,float w,SpriteRenderer source)
    {
        uint seed=unchecked(++counter*2654435761u);
        float s=Mathf.Clamp(h,.50f,2.2f);
        int g=Claim(true);
        if(g>=0)
        {
            ref Piece p=ref pieces[g];
            p.kind=0;
            p.origin=feet+new Vector3(0,-.025f*s,0);
            p.age=0;p.life=.48f+Hash(seed)*.12f;
            p.width=Mathf.Clamp(w*.83f,.20f,2.0f);
            p.height=Mathf.Clamp(s*.26f,.09f,.58f);
            p.tilt=(Hash(seed+2u)-.5f)*10f;p.spin=0f;
            SetView(ref p,crack,source,RoadDepth.GroundOrder+1);
        }

        // Three little bits of soil and two tiny ice fragments, no debris cloud.
        // Saturation only drops optional particles; the ice cage always rises.
        for(int i=0;i<5;i++)
        {
            int k=Claim(false);if(k<0)break;
            uint a=unchecked(seed+(uint)(i+1)*374761393u);
            bool frozen=i>=3;
            float side=((i&1)==0?-1f:1f);
            ref Piece p=ref pieces[k];
            p.kind=frozen?2:1;
            p.age=0;p.life=(frozen?.32f:.25f)+Hash(a+1u)*.13f;
            p.tilt=Hash(a+2u)*360f;p.spin=side*(100f+Hash(a+3u)*135f);
            float size=s*(frozen?.072f:.052f)*(.75f+Hash(a+4u)*.50f);
            size=Mathf.Clamp(size,.024f,frozen?.15f:.10f);
            p.width=size*(frozen?.67f:1.1f);
            p.height=size*(frozen?1.55f:.82f);
            p.origin=feet+new Vector3(side*w*(.10f+Hash(a+5u)*.13f),.018f*s,0);
            p.dx=side*s*(.14f+.20f*Hash(a+6u));
            p.dy=-s*(.025f+.075f*Hash(a+7u));
            p.lift=s*(frozen?.22f:.15f)*(1f+.6f*Hash(a+8u));
            SetView(ref p,frozen?ice:soil,source,RoadDepth.FrontOrder+1);
        }
    }

    static void SetView(ref Piece p,Sprite image,SpriteRenderer source,int order)
    {
        if(source!=null)
        {
            p.view.sharedMaterial=source.sharedMaterial;
            p.view.sortingLayerID=source.sortingLayerID;
        }
        p.view.sprite=image;
        p.view.sortingOrder=order;
        p.active=true;
        Draw(ref p);
        p.view.gameObject.SetActive(true);
        p.view.enabled=true;
    }

    static void Draw(ref Piece p)
    {
        float u=Mathf.Clamp01(p.age/p.life);
        Transform t=p.view.transform;
        if(p.kind==0)
        {
            float open=Mathf.SmoothStep(.52f,1f,Mathf.Clamp01(p.age/.12f));
            float alpha=Mathf.SmoothStep(.6f,1f,Mathf.Clamp01(p.age/.065f))*
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.36f,1f,u)));
            t.position=p.origin;
            t.localScale=new Vector3(p.width*open,p.height*open,1f);
            t.rotation=Quaternion.Euler(0,0,p.tilt);
            p.view.color=new Color(1f,1f,1f,alpha*.86f);
        }
        else
        {
            float arc=4f*u*(1f-u);
            t.position=p.origin+new Vector3(p.dx*u,p.dy*u+p.lift*arc,0);
            float fade=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.48f,1f,u));
            float shrink=Mathf.Lerp(1f,.72f,u);
            t.localScale=new Vector3(p.width*shrink,p.height*shrink,1f);
            t.rotation=Quaternion.Euler(0,0,p.tilt+p.spin*u);
            p.view.color=new Color(1f,1f,1f,fade*(p.kind==1?.92f:.83f));
        }
    }

    void LateUpdate()
    {
        var game=GameStateManager.Instance;
        bool clear=game!=null&&(game.currentState==GameStateManager.GameState.Menu||
            (game.currentState!=GameStateManager.GameState.Paused&&game.waveSpawner!=null&&!game.waveSpawner.IsWaveActive));
        float dt=Time.deltaTime;
        for(int i=0;i<Capacity;i++)
        {
            if(!pieces[i].active)continue;
            ref Piece p=ref pieces[i];
            p.age+=dt;
            if(clear||p.age>=p.life)
            {
                p.active=false;
                p.view.enabled=false;p.view.gameObject.SetActive(false);
                if(i<GroundSlots)groundUsed--;else debrisUsed--;
            }
            else if(dt>0f)Draw(ref p);
        }
    }

    static Texture2D Texture(int n,string name)
    {
        return new Texture2D(n,n,TextureFormat.RGBA32,false)
        {name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    }
    static Sprite MakeSprite(Texture2D texture,int n,Color32[] pixels)
    {
        texture.SetPixels32(pixels);texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect);
    }

    // Tiny low-detail chips, deliberately matching the warm brown road and
    // existing blue ice palette instead of using solid visible squares.
    static Sprite BuildChip(bool frozen,out Texture2D tex)
    {
        const int n=24;
        tex=Texture(n,frozen?"Tiny ice splinter":"Broken soil");
        var data=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f-n*.5f)/(n*.5f),v=(y+.5f-n*.5f)/(n*.5f);
            float angle=Mathf.Atan2(v,u);
            float edge=.78f+.08f*Mathf.Sin(angle*5f+1.2f)+.09f*Mathf.Sin(angle*3f);
            float r=frozen?Mathf.Abs(u)*.94f+Mathf.Abs(v)*.80f:Mathf.Sqrt(u*u+v*v);
            float opacity=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(edge-.07f,edge+.06f,r));
            float light=Mathf.Clamp01(.55f+(-u+v)*.20f+.18f*Mathf.PerlinNoise(x*.35f,y*.35f));
            Color col=frozen?Color.Lerp(new Color(.12f,.43f,.66f),new Color(.78f,.96f,1f),light):
                Color.Lerp(new Color(.30f,.18f,.085f),new Color(.77f,.52f,.27f),light);
            col.a=opacity;data[y*n+x]=col;
        }
        return MakeSprite(tex,n,data);
    }
    static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
    {
        Vector2 d=b-a;
        float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));
        return (p-a-d*t).magnitude;
    }

    // Small fractured-ground decal with branched, uneven fissures. It is drawn
    // in the soil layer, never as a rectangle on top of the mob.
    static Sprite BuildCrack(out Texture2D tex)
    {
        const int n=72,rays=6;
        tex=Texture(n,"Fractured soil under ice");
        Vector2[] a=new Vector2[rays*3],b=new Vector2[rays*3];
        for(int i=0;i<rays;i++)
        {
            float angle=(i+.08f*Mathf.Sin(i*4.7f))*Mathf.PI*2f/rays;
            Vector2 dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            Vector2 tangent=new Vector2(-dir.y,dir.x);
            Vector2 middle=dir*(.37f+.08f*Mathf.Sin(i*2.1f))+tangent*.08f*Mathf.Sin(i*3.2f);
            Vector2 tip=dir*(.73f+.15f*Mathf.Sin(i*4.1f+2f))+tangent*.06f;
            a[i*3]=dir*.07f;b[i*3]=middle;
            a[i*3+1]=middle;b[i*3+1]=tip;
            a[i*3+2]=middle;b[i*3+2]=middle+dir*.24f+tangent*(i%2==0?.23f:-.23f);
        }
        var data=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            Vector2 p=new Vector2((x+.5f-n*.5f)/(n*.5f),(y+.5f-n*.5f)/(n*.5f));
            float d=1f,rad=p.magnitude;
            for(int i=0;i<a.Length;i++)d=Mathf.Min(d,SegmentDistance(p,a[i],b[i]));
            float edge=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.62f,.99f,rad));
            float dark=(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.018f,.057f,d)))*edge;
            float highlight=(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.005f,.021f,d)))*
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.17f,.60f,rad)));
            Color c=Color.Lerp(new Color(.22f,.13f,.07f),new Color(.63f,.88f,.98f),highlight*.75f);
            c.a=Mathf.Clamp01(dark*.74f+highlight*.25f);
            data[y*n+x]=c;
        }
        return MakeSprite(tex,n,data);
    }

    void OnDestroy()
    {
        if(instance==this)instance=null;
        if(crack!=null)Destroy(crack);if(soil!=null)Destroy(soil);if(ice!=null)Destroy(ice);
        if(crackTex!=null)Destroy(crackTex);if(soilTex!=null)Destroy(soilTex);if(iceTex!=null)Destroy(iceTex);
    }
}
