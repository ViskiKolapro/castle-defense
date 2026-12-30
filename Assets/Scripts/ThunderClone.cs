using UnityEngine;
using UnityEngine.Rendering;

public sealed class ThunderClone : MonoBehaviour
{
    Hero owner; ThunderCombat combat; SpriteRenderer body, glow;
    float expires, nextShot, shootAt, readyAt, lastCadence; Enemy target; bool pending;
    bool hasShot;
    Sprite pearl;
    Material spectral;
    float lastKick=-10f,hoverPhase;
    void OnDestroy(){if(spectral)Destroy(spectral);}
    void MakePearl(SpriteRenderer sr)
    {
        var p=new MaterialPropertyBlock();
        sr.GetPropertyBlock(p);p.SetFloat("_CDKind",6f);
        sr.sharedMaterial=spectral;sr.SetPropertyBlock(p);
    }
    SortingGroup roadGroup; Transform groundPivot; WaveSpawner road;
    public void Setup(ThunderCombat runtime,Hero hero,SpriteRenderer source,float height)
    {
        owner=hero; combat=runtime; expires=Time.time+15f;
        var shader=Resources.Load<Shader>("CastleWorld/WorldSprite");
        if(shader&&shader.isSupported)pearl=Resources.Load<Sprite>("ForestKeep/Watch/Cross4");
        Vector3 scale=owner.transform.lossyScale;
        if(pearl)
        {
            float size=ForestKeep.Active?TowerMiniature.Scale(pearl,ForestKeep.SlotEdge):height/pearl.bounds.size.y;
            scale=new Vector3(size,size,1);
            height=pearl.bounds.size.y*size;
            spectral=new Material(shader){name="Spirit · pearl",hideFlags=HideFlags.DontSave};
            hoverPhase=transform.position.y*3.26f;
        }
        transform.localScale=new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),1);
        road=GameStateManager.Instance!=null?GameStateManager.Instance.waveSpawner:null;
        var anchor=new GameObject("SpiritGroundFeet");
        groundPivot=anchor.transform;groundPivot.SetParent(transform,false);
        float localHeight=height/Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.y));
        groundPivot.localPosition=new Vector3(0,-localHeight*.5f,0);
        roadGroup=anchor.AddComponent<SortingGroup>();
        roadGroup.sortingLayerID=RoadDepth.Layer(road);
        roadGroup.sortingOrder=RoadDepth.Order(groundPivot.position.y,road);
        var visual=new GameObject("SpiritBody");
        visual.transform.SetParent(groundPivot,false);
        visual.transform.localPosition=new Vector3(0,localHeight*.5f,0);
        body=visual.AddComponent<SpriteRenderer>();body.sprite=pearl?pearl:hero.crossbowCloneReady;
        if(source!=null){body.sharedMaterial=source.sharedMaterial;body.sortingLayerID=source.sortingLayerID;}
        body.sortingOrder=0;body.spriteSortPoint=SpriteSortPoint.Pivot;
        glow=ThunderFx.AddGlow(body,owner.thunderCloneGlow,true);
        if(pearl){MakePearl(body);MakePearl(glow);}
        CastleWorld.Bind(body,CastleWorld.Kind.Spirit,groundPivot);
        CreateMotes(localHeight);
        nextShot=Time.time;
    }
    void Update()
    {
        if(owner==null||combat==null||owner.crossbowActiveEvolution!=4||!owner.isInstalled||Time.time>=expires) { Destroy(gameObject);return; }
        if(glow!=null) {
            Color c=glow.color;c.a=owner.thunderCloneGlow*(.75f+.25f*Mathf.Sin(Time.time*12f)); glow.color=c;
        }
        var gs=GameStateManager.Instance;
        if(gs!=null && (gs.currentState!=GameStateManager.GameState.Battle || (gs.waveSpawner!=null&&!gs.waveSpawner.IsWaveActive)))return;
        float cadence=owner.EffectiveAttackCooldown;
        if(lastCadence>0f && !Mathf.Approximately(cadence,lastCadence)){
            float scale=cadence/lastCadence;
            if(nextShot>Time.time)nextShot=Time.time+(nextShot-Time.time)*scale;
            if(pending&&shootAt>Time.time)shootAt=Time.time+(shootAt-Time.time)*scale;
            if(readyAt>Time.time)readyAt=Time.time+(readyAt-Time.time)*scale;
        }
        lastCadence=cadence;
        if(pending && Time.time>=shootAt) {
            if(target==null||target.IsDead||(hasShot&&target.IsExpectedDead)) {
                target=combat.SelectTarget(transform.position,true);hasShot=false;
            }
            if(target!=null&&!target.IsDead) {
                SetSprite(owner.crossbowCloneAim);
                combat.FireFromAim(body,transform.position,target,true);
                if(Time.time-lastKick>.17f)lastKick=Time.time;
                hasShot=true;
            }
            pending=false;
        }
        if(!pending && Time.time>=readyAt) SetSprite(owner.crossbowCloneReady);
        if(Time.time<nextShot || pending)return;
        if(target==null||target.IsDead) { target=combat.SelectTarget(transform.position);hasShot=false; }
        if(target!=null&&hasShot&&target.IsExpectedDead) { target=combat.SelectTarget(transform.position,true);hasShot=false; }
        if(target==null)return;
        float draw=Mathf.Min(Mathf.Max(0f,owner.drawTime),cadence*.6f);
        nextShot=Time.time+cadence; shootAt=Time.time+draw;
        readyAt=shootAt+Mathf.Min(Mathf.Max(0f,owner.releaseTime),Mathf.Max(0f,cadence-draw));
        pending=true; SetSprite(owner.crossbowCloneAim);
    }
    static Sprite mist;
    SpriteRenderer pool;
    readonly SpriteRenderer[] motes=new SpriteRenderer[7];
    float unit;
    SpriteRenderer LightDot(string title,int order)
    {
        var dot=new GameObject(title).AddComponent<SpriteRenderer>();
        dot.transform.SetParent(groundPivot,false);
        dot.sprite=mist;
        dot.sortingLayerID=body.sortingLayerID;
        dot.sortingOrder=order;
        return dot;
    }
    void CreateMotes(float height)
    {
        if(!mist)
        {
            const int n=48;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=FilterMode.Bilinear;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=(x+.5f)/24f-1,v=(y+.5f)/24f-1;
                float a=Mathf.Clamp01(1-u*u-v*v);
                tex.SetPixel(x,y,new Color(1,1,1,a*a*a));
            }
            tex.Apply(false,true);
            mist=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
            mist.name="Spirit soft contact";
        }
        unit=height;
        pool=LightDot("Ground shimmer",-3);
        pool.transform.localPosition=new Vector3(-.06f,.038f,0)*unit;
        pool.transform.localScale=new Vector3(1.04f,.245f,1)*unit;
        for(int i=0;i<motes.Length;i++)motes[i]=LightDot("Ion",i%3==0?-2:2);
        Drift();
    }
    void Drift()
    {
        if(!pool)return;
        float clock=Time.time+transform.position.y*.41f;
        pool.color=new Color(.24f,.83f,1,.28f+.04f*Mathf.Sin(clock*3));
        for(int i=0;i<motes.Length;i++){
            float t=Mathf.Repeat(clock*(.55f+i*.044f)+i*.38197f,1);
            float a=Mathf.Sin(t*Mathf.PI);
            float x=(i%2==0?1:-1)*(.22f+.12f*Mathf.Sin(i*3.71f+clock*2+t))-.04f;
            var d=motes[i];
            d.transform.localPosition=new Vector3(x,.018f+t*(.27f+.11f*i),0)*unit;
            d.transform.localScale=new Vector3(.049f,.083f,1)*(unit*a);
            d.color=new Color(.56f+.43f*a,.94f,1,.89f*a*a);
        }
    }

    void LateUpdate()
    {
        Drift();
        if(pearl && body)
        {
            float t=Mathf.Clamp01((Time.time-lastKick)/.19f);
            float kick=Mathf.Sin(Mathf.PI*t)*(1-t);
            float hover=.03f+.018f*Mathf.Sin(3.1f*Time.time+hoverPhase);
            body.transform.SetLocalPositionAndRotation(
                pearl.bounds.size.y*new Vector3(-.056f*kick,.5f+hover,0),
                Quaternion.Euler(0,0,3.3f*kick));
        }
        if(groundPivot!=null&&roadGroup!=null)roadGroup.sortingOrder=RoadDepth.Order(groundPivot.position.y,road);
    }
    void SetSprite(Sprite s) { if(pearl)return; if(body!=null)body.sprite=s; if(glow!=null)glow.sprite=s; }
}
