using UnityEngine;

// Cheap shared, purely cosmetic footstep particles. No particles are actors,
// no physics, no gameplay RNG, no instantiate/destroy for individual steps.
public sealed class EnemyFootDust : MonoBehaviour
{
    const int Capacity=72;
    struct Puff
    {
        public SpriteRenderer sprite;
        public Vector3 origin;
        public float age,life,size,drift;
        public bool active;
    }
    static EnemyFootDust instance;
    static Sprite dust;
    readonly Puff[] pool=new Puff[Capacity];
    int cursor,sequence;
    Camera cam;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics(){instance=null;dust=null;}

    static Sprite Art()
    {
        if(dust!=null)return dust;
        const int n=48;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
        t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f-n*.5f)/(n*.5f),v=(y+.5f-n*.5f)/(n*.5f);
            float cloud=Mathf.Clamp01(1f-u*u-v*v);
            float noise=.72f+.28f*Mathf.PerlinNoise(x*.19f,y*.19f);
            pixels[y*n+x]=new Color32(211,170,112,(byte)Mathf.RoundToInt(255f*Mathf.Pow(cloud,1.8f)*noise));
        }
        t.SetPixels32(pixels);t.Apply(false,true);
        dust=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect);
        return dust;
    }

    public static void Emit(Vector3 feet,float size,SpriteRenderer source,bool leftFoot)
    {
        var g=GameStateManager.Instance;
        if(g!=null&&(g.currentState!=GameStateManager.GameState.Battle||
            (g.waveSpawner!=null&&!g.waveSpawner.IsWaveActive)))return;
        if(instance==null)
        {
            var go=new GameObject("Enemy footsteps · pooled dust");
            instance=go.AddComponent<EnemyFootDust>();
            instance.cam=Camera.main;
        }
        instance.Spawn(feet,size,source,leftFoot);
    }
    void Spawn(Vector3 at,float size,SpriteRenderer source,bool leftFoot)
    {
        if(cam==null)cam=Camera.main;
        if(cam!=null)
        {
            var v=cam.WorldToViewportPoint(at);
            if(v.x<-.025f||v.x>1.025f||v.y<-.025f||v.y>1.025f)return;
        }
        int slot=-1;
        for(int i=0;i<Capacity;i++)
        {
            int j=(cursor+i)%Capacity;
            if(!pool[j].active){slot=j;break;}
        }
        if(slot<0)return; // visual budget, never a CPU/GC workload per monster
        cursor=(slot+1)%Capacity;
        var p=pool[slot];
        if(p.sprite==null)
        {
            var go=new GameObject("Dust");go.transform.SetParent(transform,false);
            p.sprite=go.AddComponent<SpriteRenderer>();p.sprite.sprite=Art();
        }
        if(source!=null)
        {
            p.sprite.sharedMaterial=source.sharedMaterial;
            p.sprite.sortingLayerID=source.sortingLayerID;
        }
        p.sprite.sortingOrder=RoadDepth.GroundOrder+1;
        float variant=(sequence++%11)/10f;
        p.origin=at+new Vector3(leftFoot?-.05f*size:.12f*size,.015f*size,0);
        p.age=0;p.life=Mathf.Lerp(.24f,.39f,variant);
        p.size=Mathf.Clamp(size*.12f,.045f,.22f);
        p.drift=Mathf.Lerp(.055f,.13f,variant)*size;
        p.active=true;
        p.sprite.gameObject.SetActive(true);pool[slot]=p;Draw(ref pool[slot]);
    }

    static void Draw(ref Puff p)
    {
        float u=Mathf.Clamp01(p.age/p.life);
        float spread=Mathf.Lerp(.75f,1.75f,Mathf.SmoothStep(0,1,u));
        var tr=p.sprite.transform;
        tr.position=p.origin+new Vector3(p.drift*u,p.size*.20f*u,0);
        tr.localScale=new Vector3(p.size*spread,p.size*spread*.45f,1);
        float alpha=Mathf.Sin(Mathf.PI*Mathf.Sqrt(u))*.38f;
        p.sprite.color=new Color(1,1,1,alpha);
    }
    void LateUpdate()
    {
        var g=GameStateManager.Instance;
        bool clear=g!=null&&(g.currentState==GameStateManager.GameState.Menu||
            (g.currentState!=GameStateManager.GameState.Paused&&g.waveSpawner!=null&&!g.waveSpawner.IsWaveActive));
        float dt=MotionPass.Step;
        for(int i=0;i<Capacity;i++)
        {
            if(!pool[i].active)continue;
            ref Puff p=ref pool[i];
            p.age+=dt;
            if(clear||p.age>=p.life)
            {
                p.active=false;p.sprite.gameObject.SetActive(false);continue;
            }
            if(dt>0f)Draw(ref p);
        }
    }
    void OnDestroy(){if(instance==this)instance=null;}
}
