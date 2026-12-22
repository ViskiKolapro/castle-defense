using UnityEngine;

// A visual combat copy only: no Hero, no health, no collider, no slots, no save record.
public sealed class ThunderClone : MonoBehaviour
{
    Hero owner; ThunderCombat combat; SpriteRenderer body, glow;
    float expires, nextShot, shootAt, readyAt; Enemy target; bool pending;
    bool hasShot;
    public void Setup(ThunderCombat runtime,Hero hero,SpriteRenderer source,float height)
    {
        owner=hero; combat=runtime; expires=Time.time+15f;
        body=gameObject.AddComponent<SpriteRenderer>(); body.sprite=hero.crossbowCloneReady;
        if(source!=null) { body.sharedMaterial=source.sharedMaterial; body.sortingLayerID=source.sortingLayerID; body.sortingOrder=source.sortingOrder+1; }
        Vector3 scale=owner.transform.lossyScale;
        transform.localScale=new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),1);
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
    void SetSprite(Sprite s) { if(body!=null)body.sprite=s; if(glow!=null)glow.sprite=s; }
}
