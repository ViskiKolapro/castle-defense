using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Only Crossbowman uses this runtime. The legacy red path remains in Hero/Projectile.
public sealed class ThunderCombat : MonoBehaviour
{
    Hero owner;
    float cooldownEnd, cooldownLength, overloadEnd;
    readonly List<ThunderClone> clones = new List<ThunderClone>();
    RectTransform bar;
    Image barFill;
    Canvas barCanvas;
    Vector2 barLocalOffset;
    public bool Overloaded => owner != null && owner.crossbowActiveEvolution == 3 && Time.time < overloadEnd;
    void Awake() { owner=GetComponent<Hero>(); }
    bool BattleActive {
        get {
            var g=GameStateManager.Instance;
            return g==null || (g.currentState==GameStateManager.GameState.Battle && (g.waveSpawner==null || g.waveSpawner.IsWaveActive));
        }
    }
    public bool TryUltimate()
    {
        if(owner==null || !owner.IsThunder || !owner.isPurchased || !owner.isInstalled || !BattleActive || Time.time<cooldownEnd) return false;
        var castle=FindAnyObjectByType<Castle>();
        if(castle==null || !castle.SpendMana(owner.crossbowActiveEvolution==3?250:500)) return false;
        bool second=owner.crossbowActiveEvolution==4;
        cooldownLength=second?30f:15f; cooldownEnd=Time.time+cooldownLength;
        if(!second) overloadEnd=Time.time+7f;
        else SpawnTwins(castle);
        return true;
    }
    public void ResetCombat()
    {
        cooldownEnd=overloadEnd=0; cooldownLength=0;
        foreach(var c in clones) if(c!=null) Destroy(c.gameObject);
        clones.Clear();
        if(bar!=null) bar.gameObject.SetActive(false);
    }
    void OnDisable() { ResetCombat(); }
    void OnDestroy() { ResetCombat(); if(bar!=null)Destroy(bar.gameObject); }
    bool EnsureBar()
    {
        if(bar!=null&&barFill!=null)return true;
        foreach(var hero in FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(hero==null||hero==owner||!hero.TryGetUltimateBarTemplate(out RectTransform template,out Vector2 offset))continue;
            // Copy the actual authored Image hierarchy, including its size,
            // sprite, tint, borders, material, pivot and anchors.
            var copy=Instantiate(template.gameObject,template.parent,false);
            copy.name="CrossbowmanUltimateBarBG";
            bar=copy.GetComponent<RectTransform>();
            foreach(var im in copy.GetComponentsInChildren<Image>(true))
            {
                im.raycastTarget=false;
                if(im.name=="BowMasterUltimateBarFill"||im.name=="HeroUltimateBarFill")
                {
                    barFill=im;im.gameObject.name="CrossbowmanUltimateBarFill";
                }
            }
            if(barFill==null){Destroy(copy);bar=null;continue;}
            barFill.type=Image.Type.Filled;
            barFill.fillMethod=Image.FillMethod.Horizontal;
            barFill.fillOrigin=(int)Image.OriginHorizontal.Left;
            barFill.fillClockwise=true;
            barCanvas=copy.GetComponentInParent<Canvas>(true);
            barLocalOffset=offset;
            return true;
        }
        return false;
    }
    void FollowBar()
    {
        if(bar==null||!(bar.parent is RectTransform parent)||Camera.main==null)return;
        Camera cam=Camera.main;
        Canvas canvas=barCanvas!=null?barCanvas.rootCanvas:null;
        Camera uiCamera=canvas==null||canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:(canvas.worldCamera!=null?canvas.worldCamera:cam);
        Vector2 screen=cam.WorldToScreenPoint(owner.transform.position);
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,screen,uiCamera,out Vector2 local))
        {
            Vector2 p=local+barLocalOffset;
            bar.localPosition=new Vector3(p.x,p.y,bar.localPosition.z);
        }
    }
    public void RefreshBar()
    {
        if(owner==null)return;
        var state=GameStateManager.Instance;
        bool show=owner.IsThunder&&owner.isInstalled&&owner.isPurchased&&state!=null&&
            state.currentState==GameStateManager.GameState.Battle;
        if(!show){if(bar!=null)bar.gameObject.SetActive(false);return;}
        if(!EnsureBar())return;
        bar.gameObject.SetActive(true);
        float progress=cooldownLength>0?1f-Mathf.Clamp01((cooldownEnd-Time.time)/cooldownLength):1f;
        barFill.fillAmount=progress;
        FollowBar();
    }
    void LateUpdate()
    {
        if(bar!=null&&bar.gameObject.activeInHierarchy&&owner!=null)FollowBar();
    }
    void Update()
    {
        if(owner==null || !owner.IsThunder || !owner.isInstalled) { if(bar!=null) bar.gameObject.SetActive(false); return; }
        if(Overloaded && Time.frameCount%12==0) {
            var sr=owner.GetComponent<SpriteRenderer>();
            if(sr!=null) ThunderFx.Arc(sr.bounds.center+Vector3.up*sr.bounds.extents.y*.35f,sr.bounds.center+Vector3.right*sr.bounds.extents.x*.8f,false,.14f);
        }
    }
    void SpawnTwins(Castle castle)
    {
        foreach(var c in clones) if(c!=null) Destroy(c.gameObject);
        clones.Clear();
        var heroBody=owner.GetComponent<SpriteRenderer>();
        var castleBody=castle.GetComponent<SpriteRenderer>();
        var waves=FindAnyObjectByType<WaveSpawner>();
        float height=heroBody!=null?heroBody.bounds.size.y:.8f;
        float width=heroBody!=null?heroBody.bounds.size.x:.8f;
        float right=castleBody!=null?castleBody.bounds.max.x:castle.transform.position.x;
        float center=waves!=null?waves.roadCenterY:castle.transform.position.y;
        float half=waves!=null?waves.roadHeight*.5f:1.5f;
        // Pull both spirits toward the center without changing their X or scale.
        float offset=Mathf.Max(height*.52f,(half-height*.5f)*.48f);
        for(int i=0;i<2;i++) {
            var go=new GameObject("ThunderClone_"+(i+1));
            go.transform.position=new Vector3(right+width*.5f+owner.thunderCloneGap,center+(i==0?offset:-offset),owner.transform.position.z);
            var c=go.AddComponent<ThunderClone>();
            c.Setup(this,owner,heroBody,height);
            clones.Add(c);
        }
    }
    public Enemy SelectTarget(Vector3 origin,bool avoidExpectedDead=false)
    {
        // Same selection rule as Hero: retain the current target until invalid,
        // then choose a random living target, avoiding reserved lethal hits.
        var candidates=new List<Enemy>();
        foreach(var e in FindObjectsByType<Enemy>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(e!=null&&!e.IsDead&&(!avoidExpectedDead||!e.IsExpectedDead))candidates.Add(e);
        return candidates.Count>0?candidates[Random.Range(0,candidates.Count)]:null;
    }
    public void Fire(Vector3 fallbackOrigin,Enemy primary,bool spirit)
    {
        // Legacy Hero call enters here. Both main hero and clones use the
        // same sprite-relative shot origins and shared projectile setup.
        FireFromAim(owner!=null?owner.GetComponent<SpriteRenderer>():null,fallbackOrigin,primary,spirit);
    }
    public void FireFromAim(SpriteRenderer shooter,Vector3 fallbackOrigin,Enemy primary,bool spirit)
    {
        if(owner==null || !owner.IsThunder || owner.projectilePrefab==null || primary==null || primary.IsDead) return;
        bool upgraded=owner.crossbowActiveEvolution==4;
        float current=owner.EffectiveDamage*(spirit?.5f:1f);
        var candidates=new List<Enemy>();
        foreach(var e in FindObjectsByType<Enemy>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(e!=null && !e.IsDead && e!=primary) candidates.Add(e);
        candidates.Sort((a,b)=>((Vector2)(a.transform.position-primary.transform.position)).sqrMagnitude.CompareTo(((Vector2)(b.transform.position-primary.transform.position)).sqrMagnitude));
        int count=upgraded?3:1;
        for(int i=0;i<count;i++) {
            Enemy target=i==0?primary:i-1<candidates.Count?candidates[i-1]:primary;
            bool crit=owner.combatType!=CombatUnitType.Siege && Random.value<owner.EffectiveCritChance;
            float raw=current*(crit?Mathf.Max(1f,owner.critMultiplier):1f);
            float prepared=target.PrepareIncomingDamage(raw,spirit,!spirit,out CombatHitFlags flags);
            if(crit && prepared>0) flags|=CombatHitFlags.Critical;
            target.ReserveIncomingDamage(prepared);
            Vector3 start=ShotOrigin(shooter,fallbackOrigin,upgraded,i,spirit);
            Vector2 direction=(Vector2)(ThunderFx.EnemyCenter(target)-start);
            float angle=direction.sqrMagnitude>.000001f?Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg:0f;
            var go=Instantiate(owner.projectilePrefab,start,Quaternion.Euler(0,0,angle));
            if(!go.activeSelf)go.SetActive(true);
            var p=go.GetComponent<Projectile>(); if(p==null)p=go.AddComponent<Projectile>();
            p.SetThunder(target,prepared,current,owner.projectileSpeed,flags,upgraded,spirit,owner.thunderChainRadius,
                spirit?owner.crossbowCloneBolt:owner.crossbowThunderBolt,owner.crossbowTrailMaterial,
                spirit?owner.thunderCloneBoltGlow:owner.thunderBoltGlow,shooter!=null?(Component)shooter:owner,owner.heroName);
        }
    }
    // Calibrated from the actual Aim artwork. The projectile sprite's center
    // appears on the loaded shaft, not at the character pivot/in empty space.
    // Sprite rect / pivot / PPU conversions remain valid for imported scales.
    static Vector3 ShotOrigin(SpriteRenderer sr,Vector3 fallback,bool triple,int index,bool spirit)
    {
        if(sr==null||sr.sprite==null)return fallback;
        Sprite sprite=sr.sprite;
        float x=triple?(spirit?.84f:.83f):.84f;
        float y=triple?(spirit?.657f:.65f):.61f;
        if(triple)y+=(1-index)*(spirit?.031f:.031f);
        Vector2 q=new Vector2(sprite.rect.width*x,sprite.rect.height*y)-sprite.pivot;
        if(sr.flipX)q.x=-q.x;if(sr.flipY)q.y=-q.y;
        return sr.transform.TransformPoint(new Vector3(q.x/sprite.pixelsPerUnit,q.y/sprite.pixelsPerUnit,0f));
    }
    public static void Impact(Enemy initial,float ownerDamage,bool upgraded,bool spirit,float radius,string statsSource = null,string statsOwner = null)
    {
        if(initial==null)return;
        if(!initial.IsDead) {
            initial.ApplyElectro(1f);
            if(upgraded) initial.ApplyShock(.9f,.5f,3f);
        }
        // Snapshot alive candidates at each stage. No global visited collection:
        // a later branch may return to the first target or converge on another.
        var frontier=new List<Enemy>{initial};
        float magic=.3f*ownerDamage+300f;
        for(int stage=1;stage<=2;stage++) {
            var next=new List<Enemy>();
            foreach(var source in frontier) {
                if(source==null)continue;
                Vector3 from=source.transform.position;
                var targets=new List<Enemy>();
                foreach(var target in FindObjectsByType<Enemy>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)) {
                    if(target==null || target==source || target.IsDead)continue;
                    if(radius>0 && Vector2.Distance(from,target.transform.position)>radius)continue;
                    targets.Add(target);
                }
                targets.Sort((a,b)=>((Vector2)(a.transform.position-from)).sqrMagnitude.CompareTo(((Vector2)(b.transform.position-from)).sqrMagnitude));
                int n=Mathf.Min(2,targets.Count);
                for(int i=0;i<n;i++) {
                    var t=targets[i]; if(t==null || t.IsDead)continue;
                    ThunderFx.ChainArc(source,t,stage,spirit);
                    // Magic never rolls a physical dodge, miss, crit or block.
                    t.TakePreparedDamage(magic,statsSource,spirit,"Цепная молния",statsOwner);
                    if(!t.IsDead) {
                        t.ApplyElectro(stage==1?.5f:.25f);
                        if(upgraded) { float strength=Mathf.Pow(.6f,stage); t.ApplyShock(.9f*strength,.5f*strength,3f); }
                    }
                    next.Add(t);
                }
            }
            frontier=next;
            if(frontier.Count==0)break;
        }
    }
}
