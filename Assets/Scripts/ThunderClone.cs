using UnityEngine;
using UnityEngine.Rendering;

// A visual combat copy only: no Hero, no health, no collider, no slots, no save record.
public sealed class ThunderClone : MonoBehaviour
{
    Hero owner; ThunderCombat combat; SpriteRenderer body, glow;
    float expires, nextShot, shootAt, readyAt; Enemy target; bool pending;
    bool hasShot;
    SortingGroup roadGroup; Transform groundPivot; WaveSpawner road;
    public void Setup(ThunderCombat runtime,Hero hero,SpriteRenderer source,float height)
    {
        owner=hero; combat=runtime; expires=Time.time+15f;
        Vector3 scale=owner.transform.lossyScale;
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
        body=visual.AddComponent<SpriteRenderer>();body.sprite=hero.crossbowCloneReady;
        if(source!=null){body.sharedMaterial=source.sharedMaterial;body.sortingLayerID=source.sortingLayerID;}
        body.sortingOrder=0;body.spriteSortPoint=SpriteSortPoint.Pivot;
        glow=ThunderFx.AddGlow(body,owner.thunderCloneGlow,true);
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
        if(groundPivot!=null&&roadGroup!=null)roadGroup.sortingOrder=RoadDepth.Order(groundPivot.position.y,road);
    }
    void SetSprite(Sprite s) { if(body!=null)body.sprite=s; if(glow!=null)glow.sprite=s; }
}
