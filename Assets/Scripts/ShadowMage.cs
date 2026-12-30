using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(-48)]
public sealed class ShadowMage:MonoBehaviour {
    public const string Title="Тень",Reborn="Перерождённые";
    public const int Gold=7500,Cap=100;
    public const float Cooldown=20f,ArmorLoss=5f,ConeFraction=.8f;
    public static float CapturePeriod(int stage)=>stage==0?10f:15f;
    public float Period=>CapturePeriod(Stage);
    public static float CryPercent(int stage)=>.5f+.25f*stage;
    public static int ManaAt(int stage,int level)=>100+50*stage+level;
    public static float Strength(int stage,int level){
        if(stage==0)return 0f;
        int unlock=stage==1?10:20;
        return Mathf.Lerp(stage==1?.5f:1.1f,1.5f,Mathf.InverseLerp(unlock,Cap,level));
    }
    [field: SerializeField] public int Mask{get;private set;}
    [field: SerializeField] public int Stage{get;private set;}
    public int Mana=>ManaAt(Stage,hero.heroLevel);
    public float Ratio=>Strength(Stage,hero.heroLevel);
    Hero hero;
    static ShadowMage active;
    WaveSpawner wave;
    GameObject root;
    Rect road;
    SpriteRenderer[] bars;
    SpriteRenderer cry,illusion,aura,contact;
    Vector3 echoFeet;
    UnityEngine.Rendering.SortingGroup echoGroup;
    Material soundless,gate;
    Vector2 origin;
    float visibleStart,visibleRange;
    float next,ready,start,range;
    int ticks;
    readonly List<Bound> souls=new List<Bound>();
    readonly List<Enemy> targets=new List<Enemy>();
    readonly List<Enemy> marked=new List<Enemy>();
    public static void Ensure(HeroSlotManager slots){
        var panel=slots.heroPanel;
        if(!panel)foreach(var p in FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(p.name=="HeroPanel"){panel=p;break;}
        if(!panel||panel.shadeCasterHero||!panel.heroListPanel)return;
        var go=new GameObject(Title);go.SetActive(false);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=UmbraArt.Form(0,true);r.sortingOrder=21;
        if(slots.bowMaster&&slots.bowMaster.TryGetComponent<SpriteRenderer>(out var b)){
            r.sortingLayerID=b.sortingLayerID;r.sharedMaterial=b.sharedMaterial;r.sortingOrder=b.sortingOrder;
        }
        var h=go.AddComponent<Hero>();h.heroName=Title;h.heroLevel=0;h.maxHeroLevel=Cap;
        h.damage=h.damagePerLevel=0;h.attackCooldown=1;h.purchasePrice=Gold;h.firstUpgradeCost=20;h.upgradeCostIncrease=10;
        h.isInstalled=h.isPurchased=false;h.installedSlot=0;h.ultimateUnlocked=true;h.ultimateCooldown=Cooldown;
        h.readySprite=h.releaseSprite=h.aimSprite=r.sprite;
        go.AddComponent<BoxCollider2D>().size=Vector2.one;
        go.AddComponent<HeroClickOpenPanel>().heroPanel=panel;
        go.AddComponent<ShadowMage>().hero=h;
        go.SetActive(true);h.SetInstalled(false);panel.shadeCasterHero=h;
        SupportHeroSetup.EnsureInRoster(slots,h);SupportHeroSetup.EnsureButton(panel,h);SupportHeroSetup.Reflow(panel);
    }
    SpriteRenderer Make(string label,Sprite sprite,int order){
        var go=new GameObject(label);go.transform.SetParent(root.transform,false);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;
        r.sortingLayerID=GetComponent<SpriteRenderer>().sortingLayerID;return r;
    }
    void Bars(){
        var sr=GetComponent<SpriteRenderer>();
        var feet=ForestKeep.HeroFoot(hero,sr);
        float h=ForestKeep.Active?ForestKeep.SlotEdge:sr.bounds.size.y;
        for(int i=0;i<4;i++){
            var r=bars[i];r.enabled=true;if(!r.enabled)continue;
            float f=i%2==0?1:1-Mathf.Clamp01(i==1?(next-Time.time)/Period:(ready-Time.time)/Cooldown);
            r.transform.position=feet+new Vector3((f-1)*.32f*h,h*(1.03f+.075f*(i/2)),0);
            r.transform.localScale=new Vector3(.64f*h*f,(i%2==0?.056f:.034f)*h,1);
        }
    }
    public void Restore(int mask,int stage){
        ResetWave();Mask=mask&6;if((Mask&4)!=0)Mask|=2;
        Stage=stage>=1&&stage<=2&&(Mask&(1<<stage))!=0?stage:0;
        hero.ultimateUnlocked=true;
        GetComponent<SpriteRenderer>().sprite=hero.readySprite=hero.releaseSprite=hero.aimSprite=UmbraArt.Form(Stage,true);
        TowerMiniature.Refresh();
    }
    bool Battle=>hero&&hero.isPurchased&&hero.isInstalled&&GameStateManager.Instance&&
        GameStateManager.Instance.currentState==GameStateManager.GameState.Battle&&
        GameStateManager.Instance.waveSpawner&&GameStateManager.Instance.waveSpawner.IsWaveActive;
    public void Begin(){
        if(WaveSpawner.FinalScene)return;
        if(active==this||!Battle||!Castle.BattleCastle)return;
        wave=GameStateManager.Instance.waveSpawner;road=IceMageCombat.Road(Castle.BattleCastle);
        if(!root){
            root=new GameObject("Тень • волна");
            bars=new SpriteRenderer[4];
            for(int i=0;i<4;i++){
                bars[i]=Make("Таймер",ThunderFx.Pixel,65+i);
                bars[i].color=i%2==0?new Color(.05f,.015f,.04f):i==1?new Color(1,.16f,.27f):new Color(.7f,.4f,1);
            }
            soundless=new Material(Resources.Load<Shader>("Umbra/Cry"));
            gate=new Material(Resources.Load<Shader>("Umbra/Hands"));
            illusion=Make("Отголосок Тени",null,30);
            echoGroup=RoadDepth.Pack(illusion,wave);
            aura=Make("Дыхание",ThunderFx.Orb,-1);
            aura.transform.SetParent(echoGroup.transform,false);
            contact=Make("Опора Тени",EnemyVisual.MakeShadow(),RoadDepth.BackOrder-1);
            contact.enabled=illusion.enabled=aura.enabled=false;
            cry=Make("Крик души",ThunderFx.Pixel,31);
            cry.sharedMaterial=soundless;cry.enabled=false;
        }
        root.SetActive(true);next=Time.time+Period;ready=0;ticks=20;active=this;Bars();
    }
    static bool Alive(Enemy e)=>e&&e.isActiveAndEnabled&&!e.IsDead;
    static Vector2 Feet(Enemy e)=>new Vector2(e.transform.position.x,e.GroundFeetY);
    bool Inside(Enemy e){
        Vector2 d=Feet(e)-origin;
        return d.x>=0&&d.x<=range&&Mathf.Abs(d.y)<=road.height*(.075f+.45f*d.x/range);
    }
    public bool Cast(){
        if(!Battle||SpellAim.Busy||Time.time<ready||!Castle.BattleCastle)return false;
        Begin();
        float wall=Mathf.Max(road.xMin,ForestKeep.ContactX(road.center.y,road.xMin));
        origin=new Vector2(wall+road.height*.21f,road.center.y);
        var cam=Camera.main;
        float spawn=cam&&cam.orthographic?road.xMax+wave.spawnOutsideScreen:wave.spawnPoint?wave.spawnPoint.position.x:road.xMax;
        range=ConeFraction*Mathf.Max(.01f,spawn-origin.x);
        bool found=false;
        foreach(var e in EnemyRoster.All)if(Alive(e)&&Inside(e)){found=true;break;}
        if(!found||!Castle.BattleCastle.SpendMana(Mana))return false; KeepAudio.Play("cry");
        start=Time.time;ready=start+Cooldown;ticks=0;

        illusion.sprite=UmbraArt.Form(Stage,true);
        contact.enabled=illusion.enabled=aura.enabled=true;
        var bounds=illusion.sprite.bounds;
        float hood=Stage==0?.864f:Stage==1?.848f:.838f;
        float trim=Mathf.Min(range*.5f,(hood-.665f)*bounds.size.x*road.height*.325f);
        visibleStart=origin.x+trim;
        visibleRange=range-trim;
        cry.transform.position=origin+Vector2.right*(trim+.5f*visibleRange);
        cry.transform.localScale=new Vector3(visibleRange,road.height*1.14f,1);
        Vector3 mouthOffset=Vector3.Scale(bounds.size,new Vector3(.065f,.694f,0));
        echoFeet=(Vector3)origin-mouthOffset*(road.height*.325f);
        contact.transform.position=echoFeet;
        contact.transform.localScale=new Vector3(.29f,.117f,1)*road.height;
        RoadDepth.Place(echoGroup,echoFeet,wave);
        aura.sortingOrder=illusion.sortingOrder-1;
        Echo(0);
        cry.enabled=true;soundless.SetFloat("_Age",0);
        hero.PlayCastPose();Bars();return true;
    }
    void Echo(float age){
        float pulse=Mathf.Sin(age*3.1f);
        float f=Mathf.SmoothStep(0,1,age/.16f)*Mathf.SmoothStep(0,1,(5-age)/.25f);
        float h=road.height*.325f;
        illusion.transform.localScale=new Vector3(h,h*(1+.006f*pulse),h);
        illusion.transform.rotation=Quaternion.identity;
        var b=illusion.sprite.bounds;
        Vector3 sole=b.min+Vector3.Scale(b.size,new Vector3(.60f,.016f,0));
        illusion.transform.position=echoFeet-illusion.transform.TransformVector(sole);
        contact.color=new Color(1,1,1,.82f*f);
        illusion.color=new Color(1,.42f,.62f,.86f*f);
        aura.transform.position=illusion.transform.position;
        aura.transform.localScale=Vector3.one*h*1.55f;
        aura.color=new Color(.85f,.02f,.27f,.46f*f);
        Shader.SetGlobalVector("_SoulHeat",new Vector4(visibleStart,origin.y,visibleRange,road.height));
        Shader.SetGlobalFloat("_SoulClock",age);
    }
    void Silence(){
        if(cry)cry.enabled=false;
        if(illusion)illusion.enabled=false;
        if(aura)aura.enabled=false;
        if(contact)contact.enabled=false;
        Shader.SetGlobalVector("_SoulHeat",Vector4.zero);
    }
    void Scream(float now){
        float age=now-start;Echo(age);
        soundless.SetFloat("_Age",age);
        if(Stage==2&&age<5)foreach(var e in EnemyRoster.All)
            if(Alive(e)&&Inside(e)&&e.frailUntil<start+5){
                e.frailUntil=start+5;marked.Add(e);
            }
        while(ticks<20&&age>=(ticks+1)*.25f){
            ticks++;
            foreach(var e in EnemyRoster.All){
                if(Alive(e)&&Inside(e))e.TakeMagic(e.maxHealth*(CryPercent(Stage)*.01f),Title,false,null,Title);
                if(active!=this)return;
            }
        }
        if(ticks==20){Silence();ClearMarks();}
    }
    void ClearMarks(){foreach(var e in marked)if(e)e.frailUntil=0;marked.Clear();}
    void Capture(){
        targets.Clear();
        foreach(var e in EnemyRoster.All)if(Alive(e)&&!e.IsBoss&&road.Contains(Feet(e)))targets.Add(e);
        int count=Mathf.Min(targets.Count,Stage==0?1:3);
        if(count>0){hero.PlayCastPose();}
        for(int i=0;i<count;i++){
            int pick=Random.Range(0,targets.Count);var e=targets[pick];targets.RemoveAt(pick);
            if(!Alive(e))continue;
            var soul=new Bound(this,e);
            souls.Add(soul);
            e.swallowed=true;
            e.TakePreparedDamage(e.currentHealth,Title,false,null,Title,true);
            if(active!=this)return;
        }
        targets.Clear();
    }
    void Update(){
        if(WaveSpawner.FinalScene)return;
        if(GameStateManager.Instance&&GameStateManager.Instance.currentState==GameStateManager.GameState.Paused)return;
        if(!Battle){if(active==this)ResetWave();return;}
        if(SpellAim.Busy||Time.deltaTime<=0)return;
        Begin();if(active!=this)return;
        float now=Time.time;
        if(ticks<20)Scream(now);
        if(active!=this)return;
        if(!WaveSpawner.FinalScene&&now>=next){next+=Period;Capture();}
        if(active!=this)return;
        Bars();
        for(int i=souls.Count-1;i>=0;i--){
            var s=souls[i];bool keep=s.Tick(this,now);
            if(active!=this)return;
            if(!keep){s.Release();souls.RemoveAt(i);}
        }
    }
    internal static AlliedSummon Defender(Enemy e){
        var other=Necromancer.Defender(e);
        if(!active)return other;
        Vector2 p=Feet(e);float reach=active.road.height*(e.combatType==CombatUnitType.Melee?.2f:.52f);
        float best=other==null?reach*reach:(other.pos-p).sqrMagnitude;
        foreach(var s in active.souls)if(s.live&&s.hp>0){
            float d=(s.pos-p).sqrMagnitude;
            if(d<best){other=s;best=d;}
        }
        return other;
    }
    sealed class Bound:AlliedSummon{
        internal bool live;
        internal float hp;
        readonly EnemyVisual model;
        readonly SpriteRenderer body,oval,hands,bar;
        readonly float born,power,speed,interval,crit,mult,max;
        readonly float armor,resist,magicArmor,regen,dodge,block,blockedShare;
        internal override float Mitigate(float raw,bool magic)=>magic?
            raw*(1f-resist)*Enemy.ArmorFactor(magicArmor):raw*Enemy.ArmorFactor(armor);
        readonly bool melee;
        readonly Vector2 exit;
        readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        Enemy foe;
        float attack,scan,impactAt,deadAt;
        bool winding;
        bool rising;
        internal Bound(ShadowMage n,Enemy e){
            born=Time.time;pos=Feet(e);exit=SummonSites.Next(n.road,n.wave);
            float scale=n.Stage==0?1f:n.Ratio;
            hp=max=e.maxHealth*scale;power=e.attackDamage*scale;
            speed=e.moveSpeed*scale;interval=Mathf.Max(.05f,e.attackCooldown/scale);
            armor=e.physicalArmor*scale;magicArmor=e.magicArmor*scale;
            resist=Mathf.Clamp01(e.magicResistance*scale);regen=e.BaseRegen*scale;
            crit=Mathf.Clamp01(e.critChance*scale);mult=1f+(e.critMultiplier-1f)*scale;
            dodge=Mathf.Clamp01(Enemy.UniversalDodgeChance*scale);
            block=Mathf.Clamp01(e.blockChance*scale);blockedShare=Mathf.Clamp01(e.blockDamageReduction*scale);
            melee=e.combatType==CombatUnitType.Melee;
            body=n.Make(Reborn,null,25);
            model=body.gameObject.AddComponent<EnemyVisual>();
            model.Setup(e.AppearanceKind,n.wave);
            oval=n.Make("Провал",ThunderFx.Pixel,22);
            hands=n.Make("Руки",ThunderFx.Pixel,30);
            oval.sharedMaterial=hands.sharedMaterial=n.gate;
            bar=n.Make("ХП",ThunderFx.Pixel,35);bar.color=EnemyStatusLayout.Friendly;bar.enabled=false;
            Place();Portal(0);
        }
        void Place(){body.transform.position=pos+Vector2.up*model.FootOffset;}
        void Portal(float u){
            float h=model.Height;
            oval.transform.position=pos;hands.transform.position=pos+Vector2.up*h*.4f;
            oval.transform.localScale=new Vector3(h*1.48f,h*.44f,1);
            hands.transform.localScale=new Vector3(h*1.4f,h*.97f,1);
            props.SetFloat("_Lift",u);props.SetFloat("_Hands",0);oval.SetPropertyBlock(props);
            props.SetFloat("_Hands",1);hands.SetPropertyBlock(props);
            model.Depth=Mathf.SmoothStep(0,1,u);
        }
        internal override void Hit(float damage,float fromX,bool ranged,float fromY){
            if(!live||hp<=0)return;
            float hit=Defend(damage,melee,body,dodge,block,blockedShare);
            if(hit>0){hp-=hit;model.Hit();if(hp<=0){deadAt=Time.time;bar.enabled=false;model.Death();}}
        }
        internal bool Tick(ShadowMage n,float now){
            float age=now-born;
            if(age<.48f){Portal(age/.48f);return true;}
            if(hp<=0)return now-deadAt<.28f;
            if(n.Stage==0||age>=11.48f)return false;
            if(!rising){rising=true; KeepAudio.Play("reborn");pos=exit;model.Returned=model.LookRight=true;Place();}
            if(age<1.48f){Portal(1-(age-.48f));return true;}
            if(!live){live=true;model.Depth=0;oval.enabled=hands.enabled=false;bar.enabled=true;}
            hp=Mathf.Min(max,hp+regen*Time.deltaTime);
            if(!Alive(foe)&&winding){winding=false;model.Windup(false);}
            if(!winding&&(now>=scan||!Alive(foe))){
                scan=now+.2f;foe=null;float best=float.PositiveInfinity;
                foreach(var e in EnemyRoster.All)if(Alive(e)&&e.transform.position.x<=n.road.xMax){
                    float d=(Feet(e)-pos).sqrMagnitude;if(d<best){best=d;foe=e;}
                }
            }
            float step=0;
            if(foe){
                var diff=Feet(foe)-pos;model.LookRight=diff.x>=0;
                float reach=n.road.height*(melee?.13f:1.42f);
                if(!winding&&diff.magnitude>reach){
                    step=Mathf.Min(speed*Time.deltaTime,diff.magnitude-reach*.95f);
                    pos+=diff.normalized*step;Place();
                }else{
                    float wind=Mathf.Min(.3f,interval*.37f);
                    if(!winding&&now+wind>=attack){
                        impactAt=Mathf.Max(attack,now+wind);
                        winding=true;
                    }
                    if(winding)model.Windup(true,1-Mathf.Clamp01((impactAt-now)/wind));
                    if(winding&&now>=impactAt){
                    attack=impactAt+interval;winding=false;model.Strike(interval);
                    if(diff.magnitude<=reach*1.28f){
                    float dmg=foe.PrepareIncomingDamage(power*(Random.value<crit?mult:1),false,!melee,out var flags);
                    CombatFeedback.Show(foe,flags);
                    if(dmg>0)foe.TakePreparedDamage(dmg,Reborn,true,null,Title,hit:flags);
                    if(active!=n)return false;
                    }
                    }
                }
            }
            model.Movement(step>0,step,false);
            bar.transform.position=pos+Vector2.up*(model.Height*1.03f)+Vector2.left*(model.Height*.33f*(1-hp/max));
            bar.transform.localScale=new Vector3(model.Height*.66f*hp/max,.035f,1);return true;
        }
        internal void Release(){
            if(body)Object.Destroy(body.gameObject);
            if(oval)Object.Destroy(oval.gameObject);
            if(hands)Object.Destroy(hands.gameObject);
            if(bar)Object.Destroy(bar.gameObject);
        }
    }
    public void ResetWave(){
        if(active==this)active=null;
        foreach(var s in souls)s.Release();souls.Clear();targets.Clear();ClearMarks();
        if(root)root.SetActive(false);Silence();
        ticks=20;ready=0;
    }
    void OnDisable(){ResetWave();}
    void OnDestroy(){if(root)Destroy(root);if(soundless)Destroy(soundless);if(gate)Destroy(gate);}
}
