using UnityEngine;
using System.Collections.Generic;

internal abstract class AlliedSummon
{
    internal Vector2 pos;
    internal abstract void Hit(float damage,float fromX,bool ranged,float fromY);
    internal virtual float Mitigate(float raw,bool magic)=>raw;
    protected static float Defend(float incoming,bool melee,SpriteRenderer unit,
        float dodge=Enemy.UniversalDodgeChance,float block=.25f,float blockedShare=.5f){
        if(Random.value<dodge){
            CombatFeedback.Show(unit,CombatHitFlags.Dodge);return 0;
        }
        if(melee&&Random.value<block){
            CombatFeedback.Show(unit,CombatHitFlags.Block);return incoming*(1f-blockedShare);
        }
        return incoming;
    }
}

[DefaultExecutionOrder(-49)]
public sealed class Necromancer:MonoBehaviour
{
    internal const float ArcherReach=1.46f;
    public const string Title="Некромант",Sword="Скелеты-мечники",Bow="Скелеты-лучники";
    public const float Period=15,Cooldown=25,Interval=.8f,Regen=1f,Armor=1f;
    public const int PassiveCount=3;
    public const float UndeadResistance=-.20f;
    public static float UndeadHit(float raw,bool magic)=>raw*(magic?1f-UndeadResistance:Enemy.ArmorFactor(Armor));
    [field: SerializeField] public int Stage{get;private set;}
    [field: SerializeField] public int Mask{get;private set;}
    public int Mana=>75+hero.heroLevel;
    public int Life=>Stage==1?10:7;
    public static float HealthAt(bool bow,int level)=>bow?40f+.5f*level:50f+level;
    public static int DamageAt(bool bow,int level)=>(bow?80:25)+level;
    public float Health(bool bow)=>HealthAt(bow,hero.heroLevel);
    public int Damage(bool bow)=>DamageAt(bow,hero.heroLevel);
    Hero hero;
    static Necromancer active;
    WaveSpawner wave;
    Rect road;
    float next,ready;

    GameObject root;
    SpriteRenderer[] bars;
    readonly List<Bone> army=new List<Bone>(24);
    readonly Stack<Bone> free=new Stack<Bone>();
    readonly List<Shot> flying=new List<Shot>();
    readonly Stack<Shot> arrows=new Stack<Shot>();
    public static void Ensure(HeroSlotManager slots){
        var panel=slots.heroPanel;
        if(!panel)foreach(var p in FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(p.name=="HeroPanel"){panel=p;break;}
        if(!panel||panel.necroHero||!panel.heroListPanel)return;
        var go=new GameObject(Title);go.SetActive(false);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=GraveArt.Form(0,true);r.sortingOrder=21;
        if(slots.bowMaster&&slots.bowMaster.TryGetComponent<SpriteRenderer>(out var b)){
            r.sortingLayerID=b.sortingLayerID;r.sharedMaterial=b.sharedMaterial;r.sortingOrder=b.sortingOrder;
        }
        var h=go.AddComponent<Hero>();h.heroName=Title;h.heroLevel=0;h.maxHeroLevel=300;
        h.damage=h.damagePerLevel=0;h.attackCooldown=1;h.purchasePrice=Hero.SummonerGold;h.firstUpgradeCost=20;h.upgradeCostIncrease=10;
        h.isInstalled=h.isPurchased=false;h.installedSlot=0;h.ultimateCooldown=Cooldown;
        h.readySprite=h.releaseSprite=h.aimSprite=r.sprite;
        go.AddComponent<BoxCollider2D>().size=Vector2.one;
        go.AddComponent<HeroClickOpenPanel>().heroPanel=panel;
        go.AddComponent<Necromancer>().hero=h;
        go.SetActive(true);h.SetInstalled(false);panel.necroHero=h;
        SupportHeroSetup.EnsureInRoster(slots,h);SupportHeroSetup.EnsureButton(panel,h);SupportHeroSetup.Reflow(panel);
    }
    public void Restore(int mask,int stage){
        ResetWave();Mask=mask&2;Stage=stage==1&&Mask==2?1:0;
        hero.ultimateUnlocked=Stage==1;
        GetComponent<SpriteRenderer>().sprite=hero.readySprite=hero.aimSprite=hero.releaseSprite=GraveArt.Form(Stage,true);
        TowerMiniature.Refresh();
    }
    bool Battle=>hero&&hero.isPurchased&&hero.isInstalled&&GameStateManager.Instance&&
        GameStateManager.Instance.currentState==GameStateManager.GameState.Battle&&
        GameStateManager.Instance.waveSpawner&&GameStateManager.Instance.waveSpawner.IsWaveActive;
    SpriteRenderer Make(string label,Sprite sprite,int order){
        var go=new GameObject(label);go.transform.SetParent(root.transform,false);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;
        r.sortingLayerID=GetComponent<SpriteRenderer>().sortingLayerID;return r;
    }
    public void Begin(){
        if(WaveSpawner.FinalScene)return;
        if(active==this||!Battle||!Castle.BattleCastle)return;
        wave=GameStateManager.Instance.waveSpawner;road=IceMageCombat.Road(Castle.BattleCastle);
        if(!root){
            root=new GameObject("Армия некроманта");
            bars=new SpriteRenderer[4];
            for(int i=0;i<4;i++){
                bars[i]=Make("Таймер",ThunderFx.Pixel,65+i);
                bars[i].color=i%2==0?new Color(.03f,.045f,.07f):i==1?new Color(.43f,1,.39f):new Color(.45f,.75f,1);
            }
        }
        GraveArt.Warm(Stage==1);
        root.SetActive(true);active=this;ready=0;next=Time.time+Period;
        KeepAudio.Play("bones");Summon(PassiveCount,false);hero.PlayCastPose();Bars();
    }
    public bool Cast(){
        if(!Battle||Stage!=1||SpellAim.Busy||Time.time<ready||!Castle.BattleCastle)return false;
        Begin();
        if(active!=this||!Castle.BattleCastle.SpendMana(Mana))return false;
        ready=Time.time+Cooldown;KeepAudio.Play("army"); Summon(5,false);Summon(5,true);hero.PlayCastPose();Bars();return true;
    }
    void Bars(){
        var sr=GetComponent<SpriteRenderer>();
        var feet=ForestKeep.HeroFoot(hero,sr);
        float h=ForestKeep.Active?ForestKeep.SlotEdge:sr.bounds.size.y;
        for(int i=0;i<4;i++){
            var r=bars[i];r.enabled=i<2||Stage==1;if(!r.enabled)continue;
            float f=i%2==0?1:1-Mathf.Clamp01(i==1?(next-Time.time)/Period:(ready-Time.time)/Cooldown);
            r.transform.position=feet+new Vector3((f-1)*.32f*h,h*(1.03f+.075f*(i/2)),0);
            r.transform.localScale=new Vector3(.64f*h*f,(i%2==0?.056f:.034f)*h,1);
        }
    }
    void Summon(int number,bool bow){

        for(int i=0;i<number;i++){
            var b=free.Count>0?free.Pop():new Bone(this);

            b.pos=SummonSites.Next(road,wave);
            b.bow=bow;b.hp=b.maximum=Health(bow);b.end=Time.time+Life;b.foe=null;b.scan=b.ready=b.walk=0;
            b.hurt=b.swing=-100;b.face=1;b.pending=false;
            b.body.gameObject.SetActive(true);b.ReadyRig();b.Draw(this,false);army.Add(b);
        }
    }
    static bool Alive(Enemy e)=>e&&!e.IsDead&&e.isActiveAndEnabled;
    static Vector2 Foot(Enemy e)=>new Vector2(e.transform.position.x,e.GroundFeetY);
    Enemy Closest(Vector2 pos){
        float best=float.PositiveInfinity;Enemy target=null;
        foreach(var e in EnemyRoster.All){
            if(!Alive(e)||e.transform.position.x>road.xMax+.08f)continue;
            float d=(Foot(e)-pos).sqrMagnitude;if(d<best){target=e;best=d;}
        }
        return target;
    }
    internal static AlliedSummon Defender(Enemy enemy){
        AlliedSummon target=VoidSummoner.Defender(enemy);
        if(!active)return target;
        var p=Foot(enemy);float range=active.road.height*(enemy.combatType==CombatUnitType.Melee?.2f:.52f);
        float best=target==null?range*range:(p-target.pos).sqrMagnitude;
        foreach(var b in active.army){
            if(b.hp<=0||Time.time>=b.end)continue;
            float d=(p-b.pos).sqrMagnitude;if(d<best){target=b;best=d;}
        }
        return target;
    }
    internal bool ArrowsInFlight {
        get {foreach(var a in flying)if(a.landed<0)return true;return false;}
    }
    void Update(){
        if(GameStateManager.Instance&&GameStateManager.Instance.currentState==GameStateManager.GameState.Paused)return;
        if(!Battle){if(active==this)ResetWave();return;}
        if(SpellAim.Busy||Time.deltaTime<=0)return;
        if(!WaveSpawner.FinalScene)Begin();
        if(active!=this)return;
        if(WaveSpawner.FinalScene){
            foreach(var b in army){b.Hide();free.Push(b);}
            army.Clear();
        }
        float now=Time.time;
        if(!WaveSpawner.FinalScene&&now>=next){next+=Period;KeepAudio.Play("bones");Summon(PassiveCount,false);hero.PlayCastPose();}
        Bars();
        for(int i=army.Count-1;i>=0;i--){
            var b=army[i];
            if(b.hp<=0&&now-b.hurt<.27f){
                float f=(now-b.hurt)/.27f;
                b.body.color=new Color(1,.44f,.35f,1-f);b.FadeShadow(f);
                b.body.transform.rotation=Quaternion.Euler(0,0,62*b.face*f);continue;
            }
            if(b.hp<=0||now>=b.end){b.Hide();army.RemoveAt(i);free.Push(b);continue;}
            b.hp=Mathf.Min(b.maximum,b.hp+Regen*Time.deltaTime);
            b.Step(this);
            if(active!=this)return;
        }
        for(int i=flying.Count-1;i>=0;i--){
            var shot=flying[i];
            if(!Advance(shot,now)){
                flying.RemoveAt(i);shot.r.enabled=false;arrows.Push(shot);
            }
            if(active!=this)return;
        }
    }
    void Strike(Enemy e,bool bow){if(!bow)KeepAudio.Play("sword");
        float amount=e.PrepareIncomingDamage(Damage(bow)*(Random.value<.01f?2:1),false,bow,out var result);
        CombatFeedback.Show(e,result);
        if(amount>0)e.TakePreparedDamage(amount,bow?Bow:Sword,true,null,Title,hit:result);
    }
    sealed class Shot{
        internal SpriteRenderer r;
        internal Enemy target;
        internal SpriteRenderer shooter;
        internal Vector2 from,to,last;
        internal float start,duration,ground,face,landed,dropArc;
        internal bool falling;
    }
    void Fire(Bone b){ KeepAudio.Play("bonearrow");
        var a=arrows.Count>0?arrows.Pop():new Shot{r=Make("Стрела скелета",GraveArt.Arrow,32)};
        float h=road.height*.217f;
        a.r.enabled=true;a.r.sortingOrder=32;a.r.color=Color.white;
        a.r.transform.localScale=Vector3.one*h*.55f;
        a.shooter=b.body;a.target=b.foe;a.face=b.face;a.falling=false;a.landed=-1;
        Vector2 feet=Foot(a.target);
        a.ground=feet.y;
        float forward=Mathf.Clamp((feet.x-b.pos.x)*b.face*.48f,0,.34f*h);
        a.from=b.pos+new Vector2(a.face*forward,h*.48f);
        a.to=feet+Vector2.up*(road.height*.096f);
        a.start=Time.time;a.duration=Mathf.Max(.09f,(a.to-a.from).magnitude/(road.height*5));
        a.last=a.from;a.r.transform.position=a.from;flying.Add(a);
    }
    bool Advance(Shot a,float now){
        if(a.landed>=0){
            float age=now-a.landed;
            a.r.color=new Color(1,1,1,Mathf.Clamp01(2-age));
            return age<2;
        }
        float t=Mathf.Clamp01((now-a.start)/a.duration);
        if(!a.falling&&Alive(a.target)){
            Vector2 feet=Foot(a.target);
            a.ground=feet.y;a.to=feet+Vector2.up*(road.height*.096f);
        }
        Vector2 d=a.to-a.from;
        float arc=a.falling?a.dropArc:.12f*d.magnitude;
        Vector2 p=Vector2.Lerp(a.from,a.to,t)+Vector2.up*(4*arc*t*(1-t));
        float angle=Mathf.Atan2(d.y+4*arc*(1-2*t),d.x);
        Vector2 axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        float half=.5f*a.r.transform.localScale.x;
        if(a.falling)p-=axis*(half*.90f*t*t);
        a.r.transform.SetPositionAndRotation(p,Quaternion.Euler(0,0,angle*Mathf.Rad2Deg));
        MotionPass.Sweep(a.last,p,0);a.last=p;
        CastleWorld.Missile(p,CastleWorld.Shot.Arrow);
        if(t<1)return true;
        if(a.falling){
            a.landed=now;a.r.sortingOrder=RoadDepth.GroundOrder;
            return true;
        }
        if(Alive(a.target)){
            float amount=a.target.PrepareIncomingDamage(Damage(true)*(Random.value<.01f?2:1),false,true,out var flags);
            if((flags&CombatHitFlags.Miss)!=0){
                if(a.shooter&&a.shooter.gameObject.activeInHierarchy)CombatFeedback.Show(a.shooter,flags);
            }else CombatFeedback.Show(a.target,flags);
            if(amount>0){
                a.target.TakePreparedDamage(amount,Bow,true,null,Title,hit:flags);
                return active!=this;
            }
        }
        a.target=null;a.falling=true;a.from=p;a.start=now;
        a.to=new Vector2(Mathf.Clamp(p.x+a.face*road.height*.21f,road.xMin,road.xMax),
                         Mathf.Clamp(a.ground,road.yMin,road.yMax));
        float slope=(d.y-4*arc)/Mathf.Max(.001f,Mathf.Abs(d.x));
        float run=Mathf.Abs(a.to.x-p.x);
        a.dropArc=Mathf.Clamp((run*slope+p.y-a.to.y)*.25f,.002f*road.height,.055f*road.height);
        a.duration=Mathf.Clamp(run/(road.height*2.2f),.075f,.15f);
        return true;
    }
    sealed class BowRig {
        const int N=28;
        static Mesh mesh;
        static Material paint;
        static Vector3[] bind;
        readonly Transform[] joints=new Transform[9];
        readonly SkinnedMeshRenderer skin;
        readonly SpriteRenderer loaded;
        readonly Transform root;
        readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
        float gait,phase,previous;
        static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        static BoneWeight Pair(int a,int b,float u){
            return u<=.5f?new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-u,weight1=u}:
                new BoneWeight{boneIndex0=b,boneIndex1=a,weight0=u,weight1=1-u};
        }
        static BoneWeight Link(float x,float y){
            if(y<.30f){
                int leg=x<.48f?2:4;
                return y<.15f?Pair(leg+1,leg,S(.045f,.15f,y)):Pair(leg,0,S(.15f,.30f,y));
            }
            if(x>.74f&&y>.32f)return Pair(7,8,S(.78f,.9f,x));
            if(x<.39f)return Pair(5,0,S(.13f,.39f,x));
            float band=S(.3f,.385f,y)*(1-S(.46f,.56f,y));
            return x<.69f?Pair(0,6,S(.39f,.61f,x)*band):Pair(6,7,S(.69f,.76f,x));
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear(){
            if(mesh)Object.Destroy(mesh);if(paint)Object.Destroy(paint);
            mesh=null;paint=null;
        }
        static void Bake(Sprite sprite,Shader shader){
            if(mesh&&paint)return;
            Bounds b=sprite.bounds;
            Vector3 P(float x,float y)=>b.min+Vector3.Scale(b.size,new Vector3(x,y,0));
            bind=new[]{P(.5f,.28f),P(.52f,.68f),P(.33f,.22f),P(.21f,.05f),
                       P(.69f,.22f),P(.77f,.05f),P(.25f,.47f),P(.48f,.42f),P(.84f,.4f)};
            var matrices=new Matrix4x4[bind.Length];
            for(int i=0;i<bind.Length;i++)matrices[i]=Matrix4x4.Translate(-bind[i]);
            var pts=new Vector3[(N+1)*(N+1)];var uv=new Vector2[pts.Length];var weights=new BoneWeight[pts.Length];
            var tris=new int[N*N*6];int k=0;
            Rect r=sprite.rect;
            for(int j=0;j<=N;j++)for(int i=0;i<=N;i++){
                float u=i/(float)N,v=j/(float)N;int id=j*(N+1)+i;
                if(j>=15){
                    float seam=j==15?132f:j==16?134f:j==17?137f:j==18?142.6f:
                               j==19?144.4f:j==20?144.6f:j==21?146f:j==22?148f:148.3f;
                    float px=i<=22?(seam-.28f)*(i/22f):
                        Mathf.Lerp(seam+.28f,179f,(i-23)/5f);
                    u=px/179f;
                    weights[id]=new BoneWeight{boneIndex0=i<=22?1:8,weight0=1f};
                }else weights[id]=Link(u,v);
                pts[id]=P(u,v);
                uv[id]=new Vector2((r.x+u*r.width)/sprite.texture.width,(r.y+v*r.height)/sprite.texture.height);
                if(i==N||j==N)continue;
                tris[k++]=id;tris[k++]=id+N+1;tris[k++]=id+1;
                tris[k++]=id+1;tris[k++]=id+N+1;tris[k++]=id+N+2;
            }
            mesh=new Mesh{name="Legion bow",vertices=pts,uv=uv,triangles=tris,bindposes=matrices,boneWeights=weights};
            paint=new Material(shader){mainTexture=sprite.texture};
        }
        public BowRig(SpriteRenderer body,Shader shader){
            Bake(GraveArt.Bone(true,true,0),shader);
            root=new GameObject("Стойка лучника").transform;
            root.gameObject.layer=body.gameObject.layer;root.SetParent(body.transform,false);
            for(int i=0;i<joints.Length;i++){
                var j=new GameObject("Joint "+i).transform;j.SetParent(root,false);j.localPosition=bind[i];joints[i]=j;
            }
            skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.rootBone=root;skin.bones=joints;skin.sharedMesh=mesh;skin.sharedMaterial=paint;
            skin.quality=SkinQuality.Bone2;skin.updateWhenOffscreen=true;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;skin.receiveShadows=false;
            skin.localBounds=new Bounds(new Vector3(0,.5f,0),new Vector3(2,1.7f,.2f));
            skin.sortingLayerID=body.sortingLayerID;
            var arrow=new GameObject("Стрела на тетиве");arrow.layer=body.gameObject.layer;
            arrow.transform.SetParent(root,false);loaded=arrow.AddComponent<SpriteRenderer>();
            loaded.sprite=GraveArt.Arrow;loaded.sortingLayerID=body.sortingLayerID;
        }
        public void Reset(bool on){
            root.gameObject.SetActive(on);loaded.enabled=false;phase=previous=gait=0;
        }
        public void Fade(Color color){
            loaded.enabled=false;tint.SetColor("_OrcTint",color);skin.SetPropertyBlock(tint);
        }
        void Joint(int i,float x,float y,float turn){
            joints[i].SetLocalPositionAndRotation(bind[i]+new Vector3(x,y,0),Quaternion.Euler(0,0,turn));
        }
        void Leg(int id,float step,float up){
            float stride=Mathf.Cos(step)*gait,lift=Mathf.Max(0,Mathf.Sin(step))*gait;
            Joint(id,.045f*stride+.036f*lift,.53f*up+.042f*lift,8*stride);
            Joint(id+1,.099f*stride,.076f*lift,-8*lift);
        }
        public void Pose(SpriteRenderer body,float walk,bool moving,float age,float face){
            float dt=MotionPass.Step;
            gait=Mathf.MoveTowards(gait,moving?1:0,dt*10);
            phase+=Mathf.Min((walk-previous)*6.283185f,dt*16);previous=walk;
            float draw=S(0,.245f,age)*(1-S(.26f,.36f,age));
            float kick=S(.26f,.32f,age)*(1-S(.32f,.55f,age));
            float up=.026f*gait*Mathf.Abs(Mathf.Sin(phase))+.007f*Mathf.Sin(MotionPass.Now*3+body.transform.position.x);
            float x=-.019f*draw-.018f*kick;
            Joint(0,x,up,2*draw-3*kick);
            Joint(1,x+.012f*draw,up+.009f*draw,-3*draw+2*kick);
            Leg(2,phase,up);Leg(4,phase+Mathf.PI,up);
            Joint(5,x,up+.022f*gait*Mathf.Sin(phase-.7f),-6*gait);
            Joint(6,x-.058f*draw,up+.049f*draw,5*draw);
            Joint(7,.032f*draw-.019f*kick,up+.052f*draw,3*draw);
            Joint(8,.037f*draw-.019f*kick,up+.052f*draw,1*draw-2*kick);
            root.localScale=new Vector3(face,1,1);skin.sortingOrder=body.sortingOrder;
            tint.SetColor("_OrcTint",body.color);skin.SetPropertyBlock(tint);
            bool nocked=age>=.045f&&age<.26f;
            if(loaded.enabled!=nocked)loaded.enabled=nocked;
            if(loaded.enabled){
                loaded.sortingOrder=skin.sortingOrder+1;loaded.color=body.color;
                loaded.transform.localPosition=new Vector3(.407f-.067f*draw,.395f+up+.052f*draw,0);
                loaded.transform.localScale=Vector3.one*.55f;
            }
        }
    }
    class Bone:AlliedSummon{
        internal bool bow,pending;
        internal float maximum,hp,end,ready,scan,hurt,swing,walk,face;
        internal Enemy foe;
        internal SpriteRenderer body;
        readonly SpriteRenderer bar,baseBar,shade;
        BowRig rig;
        readonly UnityEngine.Rendering.SortingGroup depth;
        internal void ReadyRig(){
            if(bow&&rig==null){
                Shader shader=Resources.Load<Shader>("ForestKeep/OrcSkin");
                if(shader&&shader.isSupported)rig=new BowRig(body,shader);
            }
            rig?.Reset(bow);
            body.forceRenderingOff=bow&&rig!=null;
        }
        internal Bone(Necromancer n){
            body=n.Make("Скелет",null,24);depth=RoadDepth.Pack(body,n.wave);bar=n.Make("ХП скелета",ThunderFx.Pixel,35);
            baseBar=n.Make("Здоровье",ThunderFx.Pixel,34);baseBar.color=new Color(.04f,.06f,.04f,.9f);
            bar.color=EnemyStatusLayout.Friendly;shade=n.Make("Тень",EnemyVisual.MakeShadow(),RoadDepth.BackOrder-1);
        }
        internal override float Mitigate(float raw,bool magic)=>UndeadHit(raw,magic);
        internal override void Hit(float damage,float fromX,bool ranged,float fromY){
            if(hp<=0||Time.time>=end)return;
            damage=Defend(damage,!bow,body);
            if(damage<=0)return;
            hp=Mathf.Max(0,hp-damage);hurt=Time.time;if(hp<=0)bar.enabled=baseBar.enabled=false;
        }
        internal void FadeShadow(float f){if(bow)rig?.Fade(body.color);shade.color=new Color(1,1,1,1-f);}        internal void Hide(){if(!body)return;body.gameObject.SetActive(false);bar.enabled=baseBar.enabled=shade.enabled=false;foe=null;}
        internal void Step(Necromancer n){
            float t=Time.time;bool moving=false;
            if(!Alive(foe)){pending=false;foe=null;}
            if(!pending&&t>=scan){scan=t+.23f;foe=n.Closest(pos);}
            if(foe){
                Vector2 d=Foot(foe)-pos;float reach=n.road.height*(bow?ArcherReach:.131f);
                if(!pending&&t-swing>.48f){
                    face=d.x>=0?1:-1;
                    if(d.sqrMagnitude>reach*reach){
                        var step=Vector2.ClampMagnitude(d,Mathf.Min(d.magnitude-reach*.94f,n.road.height*.85f*Time.deltaTime));
                        pos+=step;walk+=step.magnitude/(n.road.height*.31f);moving=true;
                    }else if(t>=ready){swing=t;ready=t+Interval;pending=true;}
                }
                if(pending&&t-swing>=.26f){
                    pending=false;
                    if(bow)n.Fire(this);
                    else if(d.sqrMagnitude<reach*reach*1.7f)n.Strike(foe,false);
                    if(active!=n)return;
                }
            }
            Draw(n,moving);
        }
        internal void Draw(Necromancer n,bool moving){
            float h=n.road.height*.217f,t=Time.time-swing;
            bool attacking=t<.49f;
            int frame=attacking?Mathf.Min(5,(int)(t*12)):moving?(int)(walk*6)%6:0;
            bool planted=bow&&!moving;
            bool skinned=bow&&rig!=null;
            body.sprite=skinned?GraveArt.Bone(true,true,0):GraveArt.Bone(bow,attacking||planted,frame);
            float stride=Mathf.Sin(walk*Mathf.PI*2);
            float step=moving&&!skinned?stride*stride:0;
            float thrust=attacking?Mathf.Sin(Mathf.PI*t/.49f):0;
            body.flipX=face<0;RoadDepth.Place(depth,pos,n.wave);
            body.transform.position=pos+new Vector2(face*thrust*(bow?0f:.15f),.023f*step)*h;
            float inhale=planted&&!skinned?.006f*Mathf.Sin(2.45f*Time.time+pos.x):0f;
            body.transform.localScale=new Vector3(h,h*(1+inhale),h);
            body.transform.rotation=Quaternion.Euler(0,0,bow?0:face*(-thrust*6+(moving?1.9f*stride:0)));
            Color color=Color.Lerp(new Color(1,.32f,.26f),Color.white,Mathf.Clamp01((Time.time-hurt)/.16f));
            color.a=Mathf.Clamp01((end-Time.time)*3);body.color=color;
            if(skinned)rig.Pose(body,walk,moving,t,face);
            shade.enabled=true;shade.color=new Color(1,1,1,color.a);
            shade.transform.position=pos-Vector2.up*(.021f*h)+Vector2.right*(face*(bow?0:.07f)*thrust*h);
            shade.transform.localScale=new Vector3(h*(bow?1.22f:1.34f),h*.62f,1);
            baseBar.enabled=bar.enabled=true;
            Vector2 p=pos+Vector2.up*h*1.07f;float f=hp/maximum;
            baseBar.transform.position=p;baseBar.transform.localScale=new Vector3(h*.8f,h*.087f,1);
            bar.transform.position=p+Vector2.left*h*.39f*(1-f);bar.transform.localScale=new Vector3(h*.78f*f,h*.058f,1);
        }
    }
    public void ResetWave(){
        if(active==this)active=null;
        if(!root){army.Clear();free.Clear();flying.Clear();arrows.Clear();ready=next=0;return;}
        foreach(var b in army){b.Hide();free.Push(b);}army.Clear();
        foreach(var a in flying){if(!a.r)continue;a.r.enabled=false;arrows.Push(a);}flying.Clear();
        if(root)root.SetActive(false);ready=next=0;
    }
    void OnDisable(){ResetWave();}
    void OnDestroy(){if(root)Destroy(root);}
}
