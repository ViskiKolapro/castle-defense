using UnityEngine;
using UnityEngine.Rendering;

// A visual combat copy only: no Hero, no health, no collider, no slots, no save record.
public sealed class ThunderClone : MonoBehaviour
{
    Hero owner; ThunderCombat combat; SpriteRenderer body, glow;
    float expires, nextShot, shootAt, readyAt; Enemy target; bool pending;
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
        // Use the same ground-foot sorting convention as enemies. Glow and
        // spirit remain a single depth unit; projectile muzzle stays unchanged.
        road=GameStateManager.Instance!=null?GameStateManager.Instance.waveSpawner:null;
        var anchor=new GameObject("SpiritGroundFeet");
        groundPivot=anchor.transform;groundPivot.SetParent(transform,false);
        float localHeight=height/Mathf.Max(.0001f,Mathf.Abs(transform.lossyScale.y));
        groundPivot.localPosition=new Vector3(0,-localHeight*.5f,0);
        roadGroup=anchor.AddComponent<SortingGroup>();
        roadGroup.sortingLayerID=source!=null?source.sortingLayerID:0;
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
        if(pending && Time.time>=shootAt) {
            if(target==null||target.IsDead||(hasShot&&target.IsExpectedDead)) {
                target=combat.SelectTarget(transform.position,true);hasShot=false;
            }
            if(target!=null&&!target.IsDead) {
                // Like Hero: fire only after Draw/Aim, never from the Ready pose.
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
        float cadence=owner.EffectiveAttackCooldown;
        float draw=Mathf.Min(Mathf.Max(0f,owner.drawTime),cadence*.6f);
        nextShot=Time.time+cadence; shootAt=Time.time+draw;
        readyAt=shootAt+Mathf.Min(Mathf.Max(0f,owner.releaseTime),Mathf.Max(0f,cadence-draw));
        pending=true; SetSprite(owner.crossbowCloneAim);
    }
    void LateUpdate()
    {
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
