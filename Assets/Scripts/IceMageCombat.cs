using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

[RequireComponent(typeof(Hero))]
public sealed class IceMageCombat : MonoBehaviour
{
    public const string SpellKey="Ледяная тюрьма", SplashKey="Осколки льда";
    [Tooltip("Плоская прибавка после собственного множителя эволюции")]
    public float ultimateExternalFlatBonus;
    [Tooltip("Сумма процентных прибавок к магии. 0.1 означает +10%")]
    public float ultimateExternalDamageBonus;
    public float DamageFor(int stage) => IceBalance.For(stage).SpellDamage(hero.heroLevel,ultimateExternalFlatBonus,ultimateExternalDamageBonus);
    public int Stage {get;private set;}
    public int OwnedMask {get;private set;}
    public IceBalance Stats=>IceBalance.For(Stage);
    public int ManaCost=>Stats.ManaAt(hero?hero.heroLevel:GetComponent<Hero>().heroLevel);
    public bool Owns(int n)=>IceBalance.Owns(OwnedMask,n);
    public bool CanBuy(int n)=>EvolutionButtonFace.Allows(hero,n)&&IceBalance.CanBuy(OwnedMask,n);
    public bool Active=>isActiveAndEnabled&&hero!=null&&hero.isPurchased&&hero.isInstalled;
    public bool Battle {
        get {
            var g=GameStateManager.Instance;
            return Active&&g!=null&&g.currentState==GameStateManager.GameState.Battle&&
                (g.waveSpawner==null||g.waveSpawner.IsWaveActive);
        }
    }
    Hero hero;
    FrostEffects fx;
    float readyAt;
    RectTransform bar;
    Canvas barCanvas;
    Image barFill;
    Vector2 barOffset;
    static readonly List<IceMageCombat> casters=new List<IceMageCombat>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()=>casters.Clear();
    void Awake(){hero=GetComponent<Hero>(); fx=new FrostEffects(GetComponent<SpriteRenderer>());}
    void OnEnable(){if(!casters.Contains(this))casters.Add(this);}
    void OnDisable(){casters.Remove(this);ResetCombat();}
    public void Restore(int mask,int stage)
    {
        OwnedMask=IceBalance.ValidMask(mask);
        Equip(Owns(stage)?stage:0);
    }
    public void Toggle(int stage)
    {
        if(hero==null||!hero.isPurchased||stage<1||stage>4)return;
        if(!Owns(stage))
        {
            if(!CanBuy(stage)||PlayerProgress.Instance==null||!PlayerProgress.Instance.SpendEmeralds(IceBalance.For(stage).Cost))return;
            OwnedMask|=1<<(stage-1);
        }
        KeepAudio.Play("robe"); Equip(Stage==stage?0:stage);
    }
    public void Equip(int stage)
    {
        if(!Owns(stage))return;
        Stage=stage;
        hero.readySprite=FrostArt.Form(stage);
        hero.aimSprite=hero.releaseSprite=FrostArt.Form(stage,true);
        hero.ultimateCooldown=Stats.Cooldown;
        GetComponent<SpriteRenderer>().sprite=hero.readySprite;
        ResetCombat();
    }

    public static void ApplyFrostBonus(Hero attacker,Enemy target,ref float damage,ref float chance)
    {
        if(attacker==null||!attacker.frostAligned||target==null||!target.HasFrost)return;
        float amount=0,crit=0;
        foreach(var mage in casters)
        {
            if(mage==null||!mage.Active)continue;
            var b=mage.Stats;
            if(!b.Strip&&mage.hero!=attacker)continue;
            amount=Mathf.Max(amount,b.ColdBonus);
            crit=Mathf.Max(crit,b.CritBonus);
        }
        damage*=1f+amount;
        chance=Mathf.Clamp01(chance+crit);
    }

    sealed class Bolt { public float playRate;
        public Enemy target;
        public Vector3 origin,lastPoint;
        public float start,duration,arc;
        public SpriteRenderer view;
        public IceBalance form;
        public float damage,crit,reserved;
        public void ClearReservation()
        {
            if(target&&reserved>0)target.ReleaseIncomingDamage(reserved);
            reserved=0;
        }
    }
    readonly List<Bolt> flight=new List<Bolt>();
    readonly Stack<Bolt> spare=new Stack<Bolt>();
    readonly List<Enemy> targets=new List<Enemy>();
    readonly List<Vector2> centers=new List<Vector2>();
    static Vector3 Center(Enemy e)
    {
        var sr=e.GetComponent<SpriteRenderer>();
        return sr!=null&&sr.sprite!=null?sr.bounds.center:e.transform.position;
    }
    static bool Live(Enemy e)=>e!=null&&!e.IsDead&&e.isActiveAndEnabled;
    static Enemy[] Enemies()=>EnemyRoster.All;
    public void Fire(Enemy primary)
    {
        if(!Battle||!Live(primary))return;
        var form=Stats;
        targets.Clear();
        if(form.Shots>1)
            foreach(var e in Enemies())if(Live(e)&&e!=primary)targets.Add(e);
        Vector3 origin=hero.firePoint!=null?hero.firePoint.position:hero.transform.position;
        for(int i=0;i<form.Shots;i++)
        {
            var target=primary;
            if(i>0&&targets.Count>0){
                int pick;
                if(form.Stage==4)pick=Random.Range(0,targets.Count);
                else
                {
                    pick=-1;
                    for(int j=0;j<targets.Count;j++)
                        if(!targets[j].IsExpectedDead && (pick<0||EnemyRoster.Ahead(targets[j],targets[pick])))pick=j;
                    if(pick<0)pick=0;
                }
                target=targets[pick];targets.RemoveAt(pick);
            }
            bool shard=form.Stage==4;
            float spread=(i-(form.Shots-1)*.5f)*.44f;
            float t=Vector2.Distance(origin,Center(target))/Mathf.Max(1f,hero.projectileSpeed);
            var sr=fx.Acquire(shard?1:0,origin,shard ? .59f:.265f,shard ? .26f:.265f,38);
            var shot=spare.Count>0?spare.Pop():new Bolt();
            shot.target=target;shot.origin=origin;shot.lastPoint=Center(target);shot.start=Time.time;shot.playRate=Time.timeScale;shot.duration=Mathf.Max(.075f,t);
            shot.arc=spread;shot.view=sr;shot.form=form;shot.damage=hero.EffectiveDamage;shot.crit=hero.EffectiveCritChance;
            shot.reserved=form.Stage==4?0:Mathf.Max(0,shot.damage);
            if(shot.reserved>0)target.ReserveIncomingDamage(shot.reserved);
            flight.Add(shot);
        }
    }
    internal bool InFlight=>flight.Count>0;
    void Update()
    {
        if(!Battle||Time.deltaTime<=0f)return;
        fx.Tick();
        for(int i=flight.Count-1;i>=0;i--)
        {
            var b=flight[i];
            bool valid=Live(b.target);
            if(!valid&&!WaveSpawner.FinalScene)
            {
                b.ClearReservation();fx.Release(b.view); flight.RemoveAt(i); b.target=null; spare.Push(b); continue;
            }
            float t=Mathf.Clamp01((Time.time-b.start)/b.duration);
            if(valid)b.lastPoint=Center(b.target);
            Vector3 end=b.lastPoint;
            end.z=b.origin.z;
            Vector3 point=Vector3.Lerp(b.origin,end,t)+Vector3.up*(4*t*(1-t)*b.arc);
            var tangent=end-b.origin+Vector3.up*(4*(1-2*t)*b.arc);
            float angle=b.form.Stage==4?Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg:540*t/Mathf.Max(1f,Mathf.Sqrt(b.playRate));
            MotionPass.Sweep(b.view.transform.position,point,3);
            b.view.transform.SetPositionAndRotation(point,Quaternion.Euler(0,0,angle));
            CastleWorld.Missile(point,CastleWorld.Shot.Frost,.34f+Mathf.Max(0,4*t*(1-t)*b.arc),b.view.sortingLayerID);
            if(t<1f){fx.Wake(point,angle,b.form.Stage==4);continue;}
            fx.Release(b.view);flight.RemoveAt(i);
            b.ClearReservation();if(valid)Impact(b,end); b.target=null; spare.Push(b);
        }
    }
    void Impact(Bolt bolt,Vector3 point)
    {
        var target=bolt.target;
        float damage=bolt.damage, chance=bolt.crit;
        ApplyFrostBonus(hero,target,ref damage,ref chance);
        if(Random.value<CombatFeedback.MissChance){
            target.RecordAvoided(damage,CombatHitFlags.Miss,true);
            CombatFeedback.Show(hero,CombatHitFlags.Miss);return;
        }
        if(Random.value<Enemy.UniversalDodgeChance){
            target.RecordAvoided(damage,CombatHitFlags.Dodge,true);
            CombatFeedback.Show(target,CombatHitFlags.Dodge);return;
        }
        if(Random.value<chance)
        {
            damage*=Mathf.Max(1f,hero.critMultiplier);
            CombatFeedback.Show(target,CombatHitFlags.Critical);
        }
        target.TakeMagic(damage,hero.heroName);
        if(bolt.form.Barrage&&!target.IsDead)target.ApplyChill(IceBalance.ChillSeconds);
        bool shard=bolt.form.Stage==4;
        fx.Burst(point,shard ? .78f:.43f);
        if(!shard)return;
        foreach(var e in Enemies())
        {
            if(e==target||!Live(e)||!Inside(Center(e),point,IceBalance.SplashRadius))continue;
            e.TakeMagic(damage*IceBalance.SplashFraction,hero.heroName,false,SplashKey,hero.heroName);
            if(!e.IsDead)e.ApplyChill(IceBalance.ChillSeconds);
        }
    }
    public static bool Inside(Vector2 p,Vector2 center,Vector2 radius)
    {
        float x=(p.x-center.x)/radius.x, y=(p.y-center.y)/radius.y;
        return x*x+y*y<=1.000001f;
    }
    public static float BestLane(List<Vector2> points,Rect road,float half)
    {
        var sorted=new List<float>(points.Count);
        foreach(var p in points)sorted.Add(p.y);
        sorted.Sort();
        if(road.height<=2*half)return road.center.y;
        int best=0,first=0;
        float at=road.center.y;
        for(int last=0;last<sorted.Count;last++)
        {
            while(sorted[last]-sorted[first]>2*half)first++;
            int count=last-first+1;
            if(count>best)
            {
                best=count;
                at=Mathf.Clamp((sorted[last]+sorted[first])*.5f,road.yMin+half,road.yMax-half);
            }
        }
        return at;
    }
    public static Rect Road(Castle castle)
    {
        var w=GameStateManager.Instance.waveSpawner;
        if(w==null)w=Object.FindAnyObjectByType<WaveSpawner>();
        var body=castle.GetComponent<SpriteRenderer>();
        float left=ForestKeep.SpellEdge(body!=null&&body.sprite!=null?body.bounds.max.x:castle.transform.position.x);
        var cam=Camera.main;
        float right=cam!=null&&cam.orthographic?cam.transform.position.x+cam.orthographicSize*cam.aspect:
            w!=null&&w.spawnPoint!=null?w.spawnPoint.position.x:left+12f;
        float mid=w!=null?w.roadCenterY:0, half=w!=null?Mathf.Max(.05f,w.roadHeight*.5f):2;
        return Rect.MinMaxRect(left,mid-half,Mathf.Max(left+.5f,right),mid+half);
    }
    internal static Vector2 WallLimit(Vector2 point, Rect road, float rx)
    {
        float wall=ForestKeep.ContactX(point.y,road.xMin);
        point.x=Mathf.Min(road.xMax,Mathf.Max(point.x,wall+rx*.5f));
        return point;
    }
    internal static Vector2 FitIce(Rect road,Vector2 requested,ref Vector2 radius,bool strip)
    {
        float rx=strip ? road.width*.5f : Mathf.Min(radius.x,road.width*.5f);
        float ry=Mathf.Min(radius.y,road.height*.5f);
        float y=Mathf.Clamp(requested.y,road.yMin,road.yMax);
        if(!strip){
            float clearance=Mathf.Min(y-road.yMin,road.yMax-y);
            ry=.5f*(ry+Mathf.Clamp(clearance,0f,ry));
        }
        radius=new Vector2(rx,ry);
        var pos=new Vector2(strip ? road.center.x : Mathf.Clamp(requested.x,road.xMin,road.xMax-rx),
            Mathf.Clamp(y,road.yMin+ry,road.yMax-ry));
        return strip?pos:WallLimit(pos,road,rx);
    }
    static Vector2 BestIce(List<Vector2> points,Rect road,Vector2 radius)
    {
        int best=0;
        Vector2 choice=road.center;
        foreach(var point in points)
        {
            int passes=point.y-road.yMin<radius.y||road.yMax-point.y<radius.y?2:1;
            for(int pass=0;pass<passes;pass++)
            {
                var at=point;
                if(pass==1)at.y=Mathf.Clamp(point.y,road.yMin+radius.y,road.yMax-radius.y);
                var r=radius;
                var center=FitIce(road,at,ref r,false);
                int hits=0;
                foreach(var candidate in points)if(Inside(candidate,center,r))hits++;
                if(hits>best){best=hits;choice=at;}
                if(best==points.Count)return choice;
            }
        }
        return choice;
    }
    internal static Vector2 BestEllipse(List<Vector2> points,Rect road,Vector2 radius)
    {
        int best=0;
        Vector2 result=road.center;
        float inset=Mathf.Min(radius.x*.38f,road.width*.2f);
        foreach(var p in points)
        {
            Vector2 aim=new Vector2(Mathf.Clamp(p.x,road.xMin+inset,road.xMax-inset),Mathf.Clamp(p.y,road.yMin,road.yMax));
            aim=WallLimit(aim,road,radius.x);
            int count=0;
            foreach(var candidate in points)if(Inside(candidate,aim,radius))count++;
            if(count<=best)continue;
            result=aim; best=count;
        }
        return result;
    }
    public bool CanAim=>Battle&&Time.time>=readyAt&&Castle.BattleCastle&&Castle.BattleCastle.currentMana>=ManaCost;
    public bool TryUltimate(Vector2? aim=null)
    {
        if(!Battle||Time.time<readyAt)return false;
        var castle=global::Castle.BattleCastle;
        var form=Stats;
        int mana=ManaCost;
        if(castle==null||castle.currentMana<mana)return false;
        var road=Road(castle);
        centers.Clear();targets.Clear();
        foreach(var e in Enemies())
        {
            if(!Live(e))continue;
            var p=e.transform.position;
            p.y=e.GroundFeetY;
            if(!SpellContact.Box(e,road))continue;
            targets.Add(e);centers.Add(p);
        }
        if(targets.Count==0)return false;
        Vector2 r=form.Radius;
        var center=aim??(form.Strip?new Vector2(road.center.x,BestLane(centers,road,r.y)):BestIce(centers,road,r));
        center=FitIce(road,center,ref r,form.Strip);
        if(!castle.SpendMana(mana))return false;
        KeepAudio.Play(form.Strip?"strip":"frost");
        readyAt=Time.time+form.Cooldown;
        float damage=DamageFor(form.Stage);
        var reference=targets[0].GetComponent<SpriteRenderer>();
        int groundOrder=RoadDepth.BackOrder-3;
        int groundLayer=reference!=null?reference.sortingLayerID:0;
        Rect strip=new Rect(center-r,2f*r);
        foreach(var e in Enemies())
        {
            if(!Live(e))continue;
            if(!(form.Strip?SpellContact.Box(e,strip):SpellContact.Ellipse(e,center,r)))continue;
            e.TakeMagic(damage,hero.heroName,false,SpellKey,hero.heroName);
            if(!e.IsDead)e.ApplyFreeze(form.Freeze,form.PostChill);
        }
        fx.Field(center,2*r,form.Strip,form.Freeze,groundLayer,groundOrder);
        return true;
    }
    public void ResetCombat()
    {
        readyAt=0;
        foreach(var shot in flight){shot.ClearReservation();shot.target=null;spare.Push(shot);}
        flight.Clear();targets.Clear();centers.Clear();
        fx?.Clear();
        if(bar!=null)bar.gameObject.SetActive(false);
    }
    void LateUpdate(){RefreshBar();}
    void OnDestroy(){fx?.Dispose();if(bar!=null)Destroy(bar.gameObject);}
    public void RefreshBar(){
        if(!Battle){if(bar!=null)bar.gameObject.SetActive(false);return;}
        if(bar==null||barFill==null){
            foreach(var h in FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                if(h==null||!h.TryGetUltimateBarTemplate(out RectTransform template,out Vector2 offset))continue;
                var copy=Instantiate(template.gameObject,template.parent,false);copy.name=hero.heroName+"UltimateBar";
                bar=copy.GetComponent<RectTransform>();barOffset=offset;barCanvas=copy.GetComponentInParent<Canvas>(true);
                foreach(var im in copy.GetComponentsInChildren<Image>(true)){
                    im.raycastTarget=false;
                    if(im.name=="BowMasterUltimateBarFill"||im.name=="HeroUltimateBarFill")barFill=im;
                }
                if(barFill==null){Destroy(copy);bar=null;continue;}
                barFill.type=Image.Type.Filled;barFill.fillMethod=Image.FillMethod.Horizontal;barFill.fillOrigin=0;break;
            }
        }
        if(bar==null||barFill==null)return;
        bar.gameObject.SetActive(true);barFill.fillAmount=1-Mathf.Clamp01((readyAt-Time.time)/Stats.Cooldown);
        if(ForestKeep.PinBar(hero,bar,barFill,barCanvas))return;
        if(!(bar.parent is RectTransform parent)||Camera.main==null)return;
        var cam=Camera.main;var c=barCanvas!=null?barCanvas.rootCanvas:null;
        var ui=c==null||c.renderMode==RenderMode.ScreenSpaceOverlay?null:c.worldCamera;
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,cam.WorldToScreenPoint(transform.position),ui,out Vector2 local))
            bar.localPosition=new Vector3(local.x+barOffset.x,local.y+barOffset.y,bar.localPosition.z);
    }
}
