using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(-50)]
public sealed class VoidSummoner:MonoBehaviour
{
    public const string Title="Void Spirit",CopyName="Копии Пустоты";
    public int Mana=>200+Mathf.Max(0,hero.heroLevel);
    public const float Lifetime=10f;
    public const float Cooldown=20f,EchoInterval=30f;
    public static readonly Vector2 Radius=new Vector2(1.9f,1.04f);
    [field: SerializeField] public int Mask{get;private set;}
    [field: SerializeField] public int Stage{get;private set;}
    public float BaseHP=>100+hero.heroLevel;
    public float BasePower=>25+hero.heroLevel;
    public float HealthAt(int n)=>BaseHP+(n==1?50:0);
    public float AttackAt(int n)=>BasePower+(n==1?10:0);
    public float Protection=>Stage==1?2f:1f;
    public float SwingTime=>Stage==1?.8f:1f;
    public float Armor=>Stage==1?5f:1f;
    public float Resistance=>Stage==1?.15f:.10f;
    public float Regeneration=>Stage==1?5f:1f;
    public static float Conversion(int form,float absorbed)=>form==1?Mathf.Max(0f,absorbed)*.005f:0f;
    public float HP=>HealthAt(Stage)+bonus;
    public float Power=>AttackAt(Stage)+bonus;
    public bool Ready=>InBattle&&Time.time>=ready&&Castle.BattleCastle&&Castle.BattleCastle.currentMana>=Mana;
    bool InBattle=>hero&&hero.isInstalled&&hero.isPurchased&&GameStateManager.Instance&&GameStateManager.Instance.currentState==GameStateManager.GameState.Battle&&GameStateManager.Instance.waveSpawner&&GameStateManager.Instance.waveSpawner.IsWaveActive;
    Hero hero;
    Rect road;
    WaveSpawner wave;
    static VoidSummoner active;
    float leftEdge;
    float bonus,ready,nextSpawn,nextEcho,echoEnd,pullEnd,total;
    int serial;
    Vector2 centre;
    readonly HashSet<Enemy> caught=new HashSet<Enemy>();
    readonly List<Shade> army=new List<Shade>();
    readonly Stack<Shade> pool=new Stack<Shade>();
    readonly List<Vector2> targets=new List<Vector2>(128);
    readonly List<Enemy> berserk=new List<Enemy>();
    RiftView view;
    internal float HoleAge=>pullEnd>0?Mathf.Max(0,Time.time+3-pullEnd):-1;
    internal float FractureAge=>echoEnd>0?Mathf.Max(0,Time.time+5-echoEnd):-1;
    public static float Slow=>active&&active.echoEnd>Time.time?.90f:1f;
    public static void Ensure(HeroSlotManager slots){
        var p=slots.heroPanel;
        if(!p)foreach(var candidate in FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(candidate.name=="HeroPanel"){p=candidate;break;}
        if(!p||p.voidHero||!p.heroListPanel)return;
        var go=new GameObject(Title);go.SetActive(false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=RiftArt.Unit(0,false);sr.sortingOrder=21;
        if(slots.bowMaster&&slots.bowMaster.TryGetComponent<SpriteRenderer>(out var b)){
            sr.sortingLayerID=b.sortingLayerID;sr.sharedMaterial=b.sharedMaterial;sr.sortingOrder=b.sortingOrder;
        }
        var h=go.AddComponent<Hero>();h.heroName=Title;h.heroLevel=0;h.maxHeroLevel=100;
        h.damage=h.damagePerLevel=0;h.attackCooldown=1;h.purchasePrice=Hero.RiftGold;h.firstUpgradeCost=20;h.upgradeCostIncrease=10;
        h.isInstalled=h.isPurchased=false;h.installedSlot=0;h.ultimateUnlocked=true;h.ultimateCooldown=Cooldown;
        h.readySprite=h.releaseSprite=h.aimSprite=sr.sprite;
        go.AddComponent<BoxCollider2D>().size=Vector2.one;
        go.AddComponent<HeroClickOpenPanel>().heroPanel=p;
        go.AddComponent<VoidSummoner>().hero=h;
        go.SetActive(true);h.SetInstalled(false);p.voidHero=h;
        SupportHeroSetup.EnsureInRoster(slots,h);SupportHeroSetup.EnsureButton(p,h);SupportHeroSetup.Reflow(p);
    }
    public void Restore(int mask,int stage){
        ResetWave();Mask=mask&6;
        Stage=stage>0&&stage<=2&&(Mask&(1<<stage))!=0?stage:0;
        GetComponent<SpriteRenderer>().sprite=hero.readySprite=hero.aimSprite=hero.releaseSprite=RiftArt.Unit(Stage,false);
    }
    static bool Alive(Enemy e)=>e&&!e.IsDead&&e.isActiveAndEnabled;
    static Vector2 Feet(Enemy e)=>new Vector2(e.transform.position.x,e.GroundFeetY);
    public float Interval=>Stage==1?2.5f:3;
    internal void RefreshStartHud(){
        if(WaveSpawner.FinalScene||!InBattle)return;
        StartWave();
        view.Tick(Time.time,1-Mathf.Clamp01((ready-Time.time)/Cooldown),Stage==2,1-Mathf.Clamp01((nextEcho-Time.time)/EchoInterval));
    }
    void StartWave(){
        if(active==this)return;
        active=this;wave=GameStateManager.Instance.waveSpawner;
        road=IceMageCombat.Road(Castle.BattleCastle);nextSpawn=Time.time+Interval;nextEcho=Time.time+EchoInterval;
        if(view==null)view=new RiftView(GetComponent<SpriteRenderer>());
    }
    public bool Cast(Vector2? aim){
        if(!Ready||SpellAim.Busy&&Time.timeScale==0)return false;
        StartWave();
        targets.Clear();
        foreach(var e in EnemyRoster.All){
            if(!Alive(e)||e.IsBoss||!SpellContact.Box(e,road))continue;
            targets.Add(Feet(e));if(aim.HasValue)break;
        }
        if(targets.Count==0||!Castle.BattleCastle.SpendMana(Mana))return false;
        centre=IceMageCombat.WallLimit(aim??IceMageCombat.BestEllipse(targets,road,Radius),road,Radius.x);ready=Time.time+Cooldown;pullEnd=Time.time+3;total=0;foreach(var held in caught)if(held&&!held.IsDead)held.Sink(0);caught.Clear();
        hero.PlayCastPose(1);KeepAudio.Play("hole"); view.Open(centre,Radius);Pull(0);return true;
    }
    void Pull(float dt){
        foreach(var e in EnemyRoster.All){
            if(!Alive(e)||e.IsBoss)continue;
            var p=Feet(e);if(!SpellContact.Ellipse(e,centre,Radius))continue;
            caught.Add(e);
            var d=centre-p;
            float radius=Mathf.Clamp01(new Vector2(d.x/Radius.x,d.y/Radius.y).magnitude);
            float age=Time.time+3-pullEnd;
            e.Sink(.78f*Mathf.Clamp01(1-radius*3)*Mathf.SmoothStep(0,1,age/.48f)*Mathf.SmoothStep(0,1,(3-age)/.38f));
            float rate=(.55f+.55f*Mathf.Clamp(e.moveSpeed,.15f,3f))*Mathf.Lerp(2.15f,.52f,radius)/e.RiftMass;
            var travel=Vector2.ClampMagnitude(d,rate*dt);
            e.transform.position+=(Vector3)travel;
            if((d-travel).sqrMagnitude<=.000001f){
                e.swallowed=true;
                float absorbed=e.TakePreparedDamage(e.currentHealth,Title,false,null,Title,true);
                if(active!=this)return;
                if(absorbed>0 && e.IsDead && Stage==1)total+=absorbed;
            }
        }
    }
    internal static bool Pulled(Enemy e)=>active&&active.pullEnd>0&&active.caught.Contains(e);
    void Update(){
        if(WaveSpawner.FinalScene)return;
        var g=GameStateManager.Instance;
        if(g&&g.currentState==GameStateManager.GameState.Paused)return;
        if(!InBattle){if(active==this)ResetWave();return;}
        float dt=Time.deltaTime;if(dt<=0||SpellAim.Busy)return;
        StartWave();float now=Time.time;
        view.Tick(now,1-Mathf.Clamp01((ready-now)/Cooldown),Stage==2,1-Mathf.Clamp01((nextEcho-now)/EchoInterval));
        if(!WaveSpawner.FinalScene&&now>=nextSpawn){ KeepAudio.Play("portal");hero.PlayCastPose();
            Spawn(nextSpawn);if(Stage==1)Spawn(nextSpawn);
            nextSpawn+=Interval;
        }
        if(pullEnd>0){
            Pull(dt);if(active!=this)return;
            if(now>=pullEnd){
                float add=Conversion(Stage,total);
                bonus+=add;foreach(var s in army)if(s.hp>0)s.hp+=add;
                foreach(var held in caught)if(held&&!held.IsDead)held.Sink(0);caught.Clear();pullEnd=0;view.Close();
            }
        }
        if(Stage==2){
            if(!WaveSpawner.FinalScene&&now>=nextEcho){hero.PlayCastPose(2);echoEnd=nextEcho+5;nextEcho+=EchoInterval;KeepAudio.Play("echo"); view.Echo(true);}
            if(echoEnd>0){
                view.Fracture(1-(echoEnd-now)/5);
                if(now>=echoEnd){
                    echoEnd=0;view.Echo(false);berserk.Clear();
                    foreach(var e in EnemyRoster.All)if(Alive(e)&&!e.IsBoss){
                        berserk.Add(e);
                        e.SetMadness(true);
                    }
                }
            }
            for(int i=berserk.Count-1;i>=0;i--)
                if(!Alive(berserk[i])||!berserk[i].Maddened)berserk.RemoveAt(i);
        }
        leftEdge=road.xMin;
        for(int i=army.Count-1;i>=0;i--){
            var s=army[i];
            float age=now-s.born;
            if(age>=Lifetime){Recycle(s);army.RemoveAt(i);continue;}
            if(s.hp<=0){
                if(now-s.hurt<.32f){s.Fade(now-s.hurt,wave);continue;}
                Recycle(s);army.RemoveAt(i);continue;
            }
            Vector2 pos=s.pos;
            s.hp=Mathf.Min(HP,s.hp+Regeneration*dt);
            if(age<Protection){s.Show(age,1,wave);continue;}
            if(!s.pending&&(now>=s.scan||s.foe&&s.foe.IsDead)){
                s.scan=now+.32f;s.foe=Nearest(pos,null);
            }
            float facing=1;
            if(Alive(s.foe)){
                var delta=Feet(s.foe)-pos;facing=delta.x<0?-1:1;
                float reach=road.height*.133f;
                if(!s.pending&&delta.sqrMagnitude>reach*reach)
                    s.pos+=Vector2.ClampMagnitude(delta,Mathf.Min(dt*road.height*.94f,delta.magnitude-reach*.85f));
                else if(!s.pending&&now>=s.swing){
                    s.swing=now+SwingTime;s.struck=now;s.pending=true;s.direction=facing;
                }
                if(s.pending&&now>=s.struck+.22f){
                    s.pending=false;
                    if(delta.sqrMagnitude<=reach*reach*1.65f){
                    var target=s.foe;
                    float amount=target.PrepareIncomingDamage(Power*(UnityEngine.Random.value<.01f?2:1),false,true,out CombatHitFlags flags);
                    CombatFeedback.Show(flags==CombatHitFlags.Miss?(Component)s.body:target,flags);
                    KeepAudio.Play("shade"); target.TakePreparedDamage(amount,CopyName,true,null,Title,hit:flags);
                    if(active!=this)return;
                    }
                }
            }else{s.pending=false;}
            leftEdge=Mathf.Max(leftEdge,s.pos.x);
            s.Show(age,facing,wave);
        }
    }
    Enemy Nearest(Vector2 p,Enemy self){
        Enemy pick=null;float best=float.PositiveInfinity;
        foreach(var e in EnemyRoster.All){
            if(!Alive(e)||e==self||(self&&e.IsBoss))continue;
            var q=Feet(e);if(!self&&q.x>road.xMax+.1f)continue;
            float d=(q-p).sqrMagnitude;
            if(d<best){pick=e;best=d;}
        }
        return pick;
    }
    internal static Enemy FindRival(Enemy self)
    {
        if(!active || active.Stage!=2 || self.IsBoss)return null;
        var origin=Feet(self);
        if(self.Maddened)return active.Nearest(origin,self);
        Enemy best=null;
        float distance=float.PositiveInfinity;
        foreach(var other in active.berserk){
            if(!Alive(other)||!other.Maddened||other==self)continue;
            float d=(Feet(other)-origin).sqrMagnitude;
            if(d<distance){best=other;distance=d;}
        }
        return best;
    }
    internal static Shade Defender(Enemy enemy){
        if(!active)return null;
        float dist=active.road.height*(enemy.combatType==CombatUnitType.Melee?.20f:.52f);
        if(enemy.transform.position.x>active.leftEdge+dist)return null;
        Shade best=null;dist*=dist;
        Vector2 p=Feet(enemy);
        foreach(var s in active.army){
            if(s.hp<=0||Time.time<s.born+active.Protection||Time.time>=s.born+Lifetime)continue;
            float d=(s.pos-p).sqrMagnitude;
            if(d<dist){best=s;dist=d;}
        }
        return best;
    }
    void Spawn(float born){
        serial++;
        var s=pool.Count>0?pool.Pop():new Shade(view,wave);
        if(serial==1)RiftArt.Swing(0);
        s.pos=SummonSites.Next(road,wave);
        s.hp=HP;s.born=born;s.scan=s.swing=0;s.struck=s.hurt=-100;s.foe=null;s.pending=false;s.direction=1;
        s.body.sprite=RiftArt.Unit(0,true);s.body.gameObject.SetActive(true);
        s.portal.gameObject.SetActive(true);army.Add(s);
    }
    internal sealed class Shade:AlliedSummon{
        internal float born,hp,scan,swing,struck,hurt,direction;
        internal bool pending;
        float push;
        internal SpriteRenderer trail,back,flash;
        internal override void Hit(float damage,float fromX,bool ranged,float fromY)
            =>Receive(damage,fromX,ranged,fromY,false);
        internal void Receive(float damage,float fromX,bool ranged,float fromY,bool magic){
            if(!active||hp<=0||damage<=0||Time.time-born<active.Protection||Time.time-born>=Lifetime)return;
            damage*=magic?1f-active.Resistance:Enemy.ArmorFactor(active.Armor);
            damage=Defend(damage,!magic,body);if(damage<=0)return;
            hp=Mathf.Max(0,hp-damage);hurt=Time.time;push=fromX<pos.x?1:-1;
            float h=active.wave.roadHeight*.22f;
            Vector2 hit=pos+Vector2.up*h*.52f;
            flash.transform.position=hit;
            flash.transform.localScale=Vector3.one*h*.95f;
            flash.enabled=true;
            if(ranged){
                Vector2 start=new Vector2(fromX,fromY+h*.68f);
                Vector2 ray=hit-start;
                trail.transform.position=(start+hit)*.5f;
                trail.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(ray.y,ray.x)*Mathf.Rad2Deg);
                trail.transform.localScale=new Vector3(ray.magnitude,h*.028f,1);
                trail.enabled=true;
            }else trail.enabled=false;
        }
        void Impact(float elapsed){
            float a=1-Mathf.Clamp01(elapsed/.24f);
            trail.enabled=trail.enabled&&a>0;flash.enabled=a>0;
            trail.color=new Color(1,.69f,.31f,a);
            flash.color=new Color(1,.34f,.12f,a);
        }
        internal void Fade(float elapsed,WaveSpawner w){
            Impact(elapsed);
            float t=Mathf.Clamp01(elapsed/.32f);
            back.enabled=life.enabled=false;shadow.color=new Color(1,1,1,.69f*(1-t));
            body.color=new Color(1,.48f,.48f,1-t);
            body.transform.position=pos+new Vector2(push*t*.28f,.52f-.19f*t)*(w.roadHeight*.22f);
            body.transform.rotation=Quaternion.Euler(0,0,-push*t*38);
        }
        
        internal Enemy foe;
        internal SpriteRenderer body,portal,life,shadow;
        readonly UnityEngine.Rendering.SortingGroup depth;
        internal Shade(RiftView v,WaveSpawner road){
            body=v.Sprite("Копия",null,25);depth=RoadDepth.Pack(body,road);portal=v.Gate();
            trail=v.Sprite("Выстрел",ThunderFx.Pixel,31);flash=v.Sprite("Удар",ThunderFx.Orb,32);
            back=v.Sprite("Запас ХП",ThunderFx.Pixel,34);back.color=new Color(.09f,.02f,.08f,.91f);
            back.enabled=flash.enabled=trail.enabled=false;
            life=v.Sprite("Жизнь",ThunderFx.Pixel,35);life.color=EnemyStatusLayout.Friendly;
            shadow=v.Sprite("След",EnemyVisual.MakeShadow(),RoadDepth.BackOrder-1);
        }
        internal void Show(float age,float face,WaveSpawner w){
            float h=w.roadHeight*.22f;
            float rise=Mathf.SmoothStep(0,1,age/active.Protection);
            if(age<active.Protection){
                portal.transform.position=pos;portal.transform.localScale=new Vector3(h*1.5f,h*.61f,1)*Mathf.Sin(age*Mathf.PI/active.Protection);
            }else if(portal.gameObject.activeSelf)portal.gameObject.SetActive(false);
            float elapsed=Time.time-struck,impact=Time.time-hurt;
            Impact(impact);
            float recoil=1-Mathf.Clamp01(impact/.21f);
            float prep=Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/.22f));
            float drive=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.24f,elapsed))*
                        (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.57f,elapsed)));
            bool slash=elapsed>=0&&elapsed<.58f;
            if(slash)face=direction;
            int pose=elapsed<.08f?0:elapsed<.16f?1:elapsed<.22f?2:elapsed<.32f?3:elapsed<.44f?4:5;
            var art=slash?RiftArt.Swing(pose):RiftArt.Unit(0,true);
            if(body.sprite!=art)body.sprite=art;
            RoadDepth.Place(depth,pos,w);body.flipX=face<0;
            float bob=.015f*Mathf.Sin(age*6);
            body.transform.position=pos+new Vector2(face*(drive*.21f-prep*.065f)+push*recoil*.09f,.5f*rise+bob+.04f*prep)*h;
            body.transform.localScale=new Vector3(h,h*rise,1);
            body.transform.rotation=Quaternion.Euler(0,0,face*(prep*6-drive*5)-push*recoil*9);
            body.color=Color.Lerp(Color.Lerp(new Color(.2f,.7f,1,.1f),Color.white,rise),new Color(1,.31f,.31f),recoil);
            float fade=Mathf.Clamp01((Lifetime-age)/.42f);
            if(fade<1)body.color=new Color(.56f,.75f,1,fade);
            shadow.color=new Color(1,1,1,(.69f-2*bob)*fade*rise);
            shadow.enabled=true;
            shadow.transform.position=pos+Vector2.right*(face*(drive*.12f-prep*.04f)*h);
            shadow.transform.localScale=new Vector3(h*(1.02f+bob),h*.43f,1);
            back.enabled=life.enabled=age>=2&&fade>.25f;
            if(life.enabled){
                float fill=Mathf.Clamp01(hp/Mathf.Max(.01f,active.HP)),width=h*.82f;
                Vector2 anchor=pos+Vector2.up*(h*1.12f);
                back.transform.position=anchor;
                back.transform.localScale=new Vector3(width+.02f,h*.094f,1);
                life.transform.position=anchor+Vector2.left*(width*(1-fill)*.5f);
                life.transform.localScale=new Vector3(width*fill,h*.058f,1);
            }
        }
    }
    void Recycle(Shade s){
        if(!s.body)return;
        s.body.gameObject.SetActive(false);s.flash.enabled=s.trail.enabled=s.back.enabled=s.life.enabled=s.shadow.enabled=false;
        s.portal.gameObject.SetActive(false);s.foe=null;pool.Push(s);
    }
    public void ResetWave(){
        if(active==this)active=null;
        ready=bonus=echoEnd=pullEnd=total=0;serial=0;
        foreach(var s in army)Recycle(s);
        army.Clear();foreach(var held in caught)if(held&&!held.IsDead)held.Sink(0);caught.Clear();berserk.Clear();
        foreach(var e in EnemyRoster.All)if(e)e.SetMadness(false);
        view?.Hide();
    }
    void OnDisable(){ResetWave();}
    void OnDestroy(){view?.Dispose();}
}
