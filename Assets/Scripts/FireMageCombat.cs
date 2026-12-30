using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class FireMageCombat : MonoBehaviour
{
    [Header("Fire Magic")]
    public Sprite projectileSprite,meteorSprite,physicalProjectileSprite,dragonSprite,markIconSprite,dragonFlameSprite,dragonScorchSprite;
    [Min(.1f)] public float dragonFlightTime=1.6f,dragonWidth=5.2f;
    public const float PhysicalDamageBonus=.50f,PhysicalAttackSpeedBonus=.50f;
    public const float ShardHit=50f,DragonHit=175f,MarkDuration=5f;
    public static float BurnDps(int stage,bool shard)=>shard?5f:stage==2||stage==4?15f:10f;
    int SpellLevel {
        get {
            if(!owner)owner=GetComponent<Hero>();
            return owner?Mathf.Max(0,owner.heroLevel):0;
        }
    }
    public static int ManaAt(int stage,int level)=>
        (stage==2||stage==4?175:stage==1||stage==3?125:100)+Mathf.Max(0,level);
    public float ManaFor(int stage)=>ManaAt(stage,SpellLevel);
    public bool IsMagicStage(int stage)=>stage==1||stage==2;
    public float RadiusMultiplier(int stage)=>IsMagicStage(stage)?2f:stage==3?1.5f:1f;
    public Vector2 SplashRadius=>new Vector2(Mathf.Max(.01f,blastRadius),Mathf.Max(.01f,blastVerticalRadius))/3f;
    public const float MeteorBase=100f;
    [Min(.01f)] public float ultimateCooldown=15f,blastRadius=1.4f,fallTime=.55f;
    [Min(.01f)] public float blastVerticalRadius=.85f;
    [Min(.01f)] public float projectileDiameter=.23f,meteorWidth=4f;
    public float rotationSpeed=660f;
    public int Stage => owner!=null?owner.fireActiveEvolution:0;
    public float WhiteUltimateDamage => MeteorBase+SpellLevel;
    public float ultimateExternalFlatBonus=0f;
    public static float SpellHit(int stage,float meteor,float external=0f)
    {
        if(stage==4)return DragonHit+(meteor-MeteorBase);
        float extra=stage==1?50f:stage==2?75f:stage==3?25f:0f;
        return meteor+extra+external;
    }
    public float UltimateDamageFor(int stage)=>SpellHit(stage,WhiteUltimateDamage,ultimateExternalFlatBonus);
    public float UltimateDamage=>UltimateDamageFor(Stage);
    public float CooldownFor(int stage)=>stage==4?10f:Mathf.Max(.01f,ultimateCooldown-(stage==2?5f:stage==1?2f:0f));
    public float EffectiveUltimateCooldown=>CooldownFor(Stage);
    public Sprite ScorchIcon=>GetScorchSprite();
    public Sprite DragonScorchIcon=>dragonScorchSprite!=null?dragonScorchSprite:ScorchIcon;
    int nextImpactId;
    Hero owner;
    SpriteRenderer body;
    float cooldownRemaining;
    RectTransform bar;
    Canvas barCanvas;
    Image barFill;
    Vector2 barOffset;
    int epoch;
    Material trailMaterial;
    Sprite scorchSprite;
    Texture2D scorchTexture;
    GameObject effectsRoot;
    public Sprite BurnIcon=>projectileSprite;
    public Sprite MarkIcon=>markIconSprite!=null?markIconSprite:BurnIcon;
    const int AttackBurn=1,DragonBurn=2,DragonGroundBurn=3,MagicMainBurn=10,MagicShardBurn=11,MagicGroundBurn=1000;
    sealed class DragonSweep
    {
        public GameObject dragon;
        public FireMageDragonVfx visual;
        public Rect road;
        public float start,duration,width,originY,damage;
        public int layer,order;
        public readonly HashSet<Enemy> hit=new HashSet<Enemy>();
    }
    DragonSweep dragonSweep;

    sealed class DragonRoad
    {
        public Rect area;
        public float start,travel,lastTick;
        public float End=>start+travel+3f;
        public float IgnitionAt(float x)=>start+Mathf.Clamp01((x-area.xMin)/Mathf.Max(.001f,area.width))*travel;
    }
    readonly List<DragonRoad> dragonRoads=new List<DragonRoad>();

    sealed class Flight
    {
        public GameObject obj;
        public Enemy target;
        public Vector3 point,impactPoint;
        public int groundLayer,groundOrder;
        public Vector2 radius;
        public Vector3 start;
        public float time,duration,arc,heightFraction,groundDeadline,launchTime;
        public int stage,id,shardIndex;
        public bool shard;
        public float damage,speed,criticalRoll,reservedAmount;
        public CombatHitFlags flags;
        public bool meteor,reserved,missed;
    }
    sealed class Burst
    {
        public SpriteRenderer renderer;
        public float age,size,verticalScale=1f;
    }
    sealed class Scorch
    {
        public SpriteRenderer renderer;
        public float duration,endTime,lastTick;
        public GameObject group;
        public int id,shardIndex;
        public GameObject[] flames;
        public Vector3 point;
        public Vector2 radius;
    }
    sealed class BurnStack
    {
        public int id;
        public float expires,lastTick,flat;
        public string effect;
        public GameObject visual;
    }
    sealed class Burning
    {
        public Enemy enemy;
        public float markedUntil;
        public GameObject markVisual;
        public readonly List<BurnStack> stacks=new List<BurnStack>();
    }
    readonly Dictionary<Enemy,Burning> byEnemy=new Dictionary<Enemy,Burning>(128);
    readonly List<Vector3> centers=new List<Vector3>(128);
    readonly List<Enemy> live=new List<Enemy>(128);
    readonly List<Burning> burning=new List<Burning>();
    readonly List<Scorch> scorches=new List<Scorch>();
    readonly List<Flight> flights=new List<Flight>();
    readonly List<Burst> bursts=new List<Burst>();

    void Awake(){owner=GetComponent<Hero>();body=GetComponent<SpriteRenderer>();}
    bool BattleActive
    {
        get
        {
            var game=GameStateManager.Instance;
            return game!=null&&game.currentState==GameStateManager.GameState.Battle&&
                (game.waveSpawner==null||game.waveSpawner.IsWaveActive)&&owner!=null&&owner.isPurchased&&owner.isInstalled;
        }
    }
    static Vector3 GroundTarget(Enemy e){var p=e.transform.position;p.y=e.GroundFeetY;return p;}
    static Vector3 Center(Enemy e)
    {
        var sr=e.BodySprite;
        return sr!=null?sr.bounds.center:e.transform.position;
    }
    GameObject Visual(string label,Sprite sprite,Vector3 pos,float width,int order)
    {
        if(effectsRoot==null)
        {
            effectsRoot=new GameObject("FireMageOwnedBattleEffects");
        }
        var go=new GameObject(label);
        go.transform.SetParent(effectsRoot.transform,false);
        go.transform.position=pos;
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;
        if(body!=null)sr.sortingLayerID=body.sortingLayerID;
        if(body!=null)sr.sharedMaterial=body.sharedMaterial;
        sr.sortingOrder=order;
        float scale=width/Mathf.Max(.001f,sprite.bounds.size.x);
        go.transform.localScale=new Vector3(scale,scale,1);
        return go;
    }
    float AttackHit(Enemy victim,float raw,int stage,float roll,out bool critical)
    {
        bool marked=stage>=3 && IsMarked(victim);
        critical=roll<(marked?.20f:owner.EffectiveCritChance);
        return raw*(marked?2f:1f)*(critical?(marked?2f:owner.critMultiplier):1f);
    }
    public void Fire(Enemy target)
    {
        if(!BattleActive||target==null||target.IsDead||projectileSprite==null)return;
        float damage=owner.EffectiveDamage;
        CombatHitFlags flags=CombatHitFlags.None;
        float roll=Random.value;
        float estimate=AttackHit(target,damage,Stage,roll,out _);
        if(Random.value<CombatFeedback.MissChance)flags=CombatHitFlags.Miss;
        else if(Random.value<.01f)flags=CombatHitFlags.Dodge;

        if((flags&(CombatHitFlags.Miss|CombatHitFlags.Dodge))!=0){
            target.RecordAvoided(estimate,flags,true);
            damage=0;
        }
        if((flags&CombatHitFlags.Miss)!=0)CombatFeedback.Show(owner,CombatHitFlags.Miss);
        Vector3 origin=owner.firePoint!=null?owner.firePoint.position:owner.transform.position;
        if(Stage==0&&owner.firePoint&&ForestKeep.Active&&TowerMiniature.Get(owner))origin=owner.Palm(new Vector2(.85f,.65f));
        Vector3 targetPoint=Center(target);targetPoint.z=origin.z;
        if((flags&CombatHitFlags.Miss)!=0)targetPoint+=Vector3.up*.5f;
        var shot=Visual("FireMageOrb",Stage>=3&&physicalProjectileSprite!=null?physicalProjectileSprite:projectileSprite,origin,projectileDiameter,35);
        AddTrail(shot);
        if(damage>0)target.ReserveIncomingDamage(estimate);
        flights.Add(new Flight{obj=shot,target=target,point=targetPoint,damage=damage,speed=Mathf.Max(.01f,owner.projectileSpeed),
            criticalRoll=roll,reservedAmount=estimate,flags=flags,stage=Stage,reserved=damage>0,missed=(flags&CombatHitFlags.Miss)!=0});
    }
    void AddTrail(GameObject shot)
    {
        if(trailMaterial==null)
        {
            Shader shader=Shader.Find("Sprites/Default");
            if(shader==null||!shader.isSupported)return;
            trailMaterial=new Material(shader);
        }
        var trail=shot.AddComponent<TrailRenderer>();
        trail.sharedMaterial=trailMaterial;
        trail.time=.11f;trail.minVertexDistance=.025f;
        trail.startWidth=projectileDiameter*.52f;
        trail.endWidth=0f;
        trail.startColor=new Color(1f,.45f,.08f,.65f);
        trail.endColor=new Color(1f,.12f,0f,0f);
        if(body!=null)trail.sortingLayerID=body.sortingLayerID;
        trail.sortingOrder=34;
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows=false;
    }
    public bool Aim(out Vector2 radius,out Rect bounds,out bool box)
    {
        var c=global::Castle.BattleCastle;
        box=Stage==4;radius=new Vector2(blastRadius,blastVerticalRadius)*RadiusMultiplier(Stage);
        bounds=GetImpactBounds(Camera.main,radius);
        if(!BattleActive||cooldownRemaining>0||!meteorSprite||!c||c.currentMana<ManaFor(Stage))return false;
        if(box){
            var road=IceMageCombat.Road(c);radius=road.size*.5f;bounds=new Rect(road.center,Vector2.zero);
            if(!dragonSprite)return false;
        }
        return true;
    }
    public bool TryUltimate(Vector2? aim=null)
    {
        if(!BattleActive||cooldownRemaining>0f||meteorSprite==null)return false;
        int stage=Stage;
        float mana=ManaFor(stage);
        var castle=global::Castle.BattleCastle;
        if(castle==null||castle.currentMana<mana||(stage==4&&dragonSprite==null))return false;
        var enemies=EnemyRoster.All;
        centers.Clear();live.Clear();
        foreach(var e in enemies)if(e!=null&&!e.IsDead&&e.gameObject.activeInHierarchy){centers.Add(GroundTarget(e));live.Add(e);}
        if(centers.Count==0)return false;
        if(stage==4){
            if(!castle.SpendMana(mana))return false;
            cooldownRemaining=CooldownFor(stage);

            KeepAudio.Play("dragon"); BeginDragon(castle,live[0]);
            RefreshBar();return true;
        }
        Vector2 radius=new Vector2(Mathf.Max(.01f,blastRadius),Mathf.Max(.01f,blastVerticalRadius))*RadiusMultiplier(stage);
        Camera cam=Camera.main;
        var bounds=GetImpactBounds(cam,radius);
        var lane=IceMageCombat.Road(castle);
        Vector3 Impact(Vector3 p)=>IceMageCombat.WallLimit(ClampImpact(p,bounds),lane,radius.x);
        Vector3 point=Impact(centers[0]);
        int best=-1,bestIndex=0;float bestShift=float.PositiveInfinity;
        if(aim.HasValue)point=Impact(aim.Value);
        else for(int i=0;i<centers.Count;i++)
        {
            Vector3 candidate=Impact(centers[i]);
            int n=0;
            foreach(var p in centers)if(InEllipse(p,candidate,radius))n++;
            float shift=((Vector2)(candidate-centers[i])).sqrMagnitude;
            if(n>best||(n==best&&shift<bestShift)){best=n;bestShift=shift;point=candidate;bestIndex=i;}
        }
        if(!castle.SpendMana(mana))return false;
        KeepAudio.Meteor(fallTime); cooldownRemaining=EffectiveUltimateCooldown;
        point.z=owner.transform.position.z;
        var ground=live[bestIndex].GetComponent<SpriteRenderer>();
        int layer=ground!=null?ground.sortingLayerID:(body!=null?body.sortingLayerID:0);
        int order=RoadDepth.GroundOrder;
        float width=meteorWidth*(IsMagicStage(stage)?1.55f:1f);
        float top=Mathf.Max(point.y+5f,point.y+width);
        if(cam!=null&&cam.orthographic)top=Mathf.Max(top,cam.transform.position.y+cam.orthographicSize+width);
        Vector3 start=new Vector3(point.x-(top-point.y)*.21f,top,point.z);
        SpawnMeteor(start,point,radius,width,Mathf.Max(.01f,fallTime),0f,stage,false,layer,order);
        RefreshBar();
        return true;
    }
    static bool InEllipse(Vector3 p,Vector3 c,Vector2 r)
    {
        float x=(p.x-c.x)/Mathf.Max(.001f,r.x),y=(p.y-c.y)/Mathf.Max(.001f,r.y);
        return x*x+y*y<=1f;
    }
    Rect GetImpactBounds(Camera cam,Vector2 radius,bool shard=false)
    {
        var game=GameStateManager.Instance;
        WaveSpawner wave=game!=null?game.waveSpawner:null;
        if(wave==null)wave=FindAnyObjectByType<WaveSpawner>();
        float minY=-10000f,maxY=10000f,minX=-10000f,maxX=10000f;
        if(wave!=null){
            float half=Mathf.Max(0f,wave.roadHeight*.5f);
            float margin=shard?Mathf.Min(radius.y,half*.85f):0f;
            minY=wave.roadCenterY-half+margin;
            maxY=wave.roadCenterY+half-margin;
        }
        var castle=global::Castle.BattleCastle;
        if(castle!=null){
            var sr=castle.GetComponent<SpriteRenderer>();
            minX=ForestKeep.SpellEdge(sr!=null&&sr.sprite!=null?sr.bounds.max.x:castle.transform.position.x)
                +(shard?radius.x*.35f:0f);
        }
        if(cam!=null&&cam.orthographic){
            float halfX=cam.orthographicSize*cam.aspect,halfY=cam.orthographicSize;
            float marginX=Mathf.Min(radius.x*(shard ? .85f : .38f),halfX*.2f);
            minX=Mathf.Max(minX,cam.transform.position.x-halfX+marginX);
            maxX=Mathf.Min(maxX,cam.transform.position.x+halfX-marginX);
            float camLow=cam.transform.position.y-halfY+.05f;
            float camHigh=cam.transform.position.y+halfY-.05f;
            if(Mathf.Max(minY,camLow)<=Mathf.Min(maxY,camHigh)){
                minY=Mathf.Max(minY,camLow);maxY=Mathf.Min(maxY,camHigh);
            }
        }
        if(minX>maxX)minX=maxX;
        return Rect.MinMaxRect(minX,minY,maxX,maxY);
    }
    static Vector3 ClampImpact(Vector3 point,Rect bounds)
    {
        point.x=Mathf.Clamp(point.x,bounds.xMin,bounds.xMax);
        point.y=Mathf.Clamp(point.y,bounds.yMin,bounds.yMax);
        return point;
    }
    void SpawnMeteor(Vector3 start,Vector3 point,Vector2 radius,float width,float duration,float arc,int stage,bool shard,int layer,int order,float groundDeadline=0f,int shardIndex=-1)
    {
        var obj=Visual(shard?"FireMageMeteorShard":"FireMageMeteor",meteorSprite,start,width,36);
        var f=new Flight{obj=obj,start=start,point=point,impactPoint=point,radius=radius,stage=stage,shard=shard,id=++nextImpactId,shardIndex=shardIndex,
            duration=duration,arc=arc,groundDeadline=groundDeadline,launchTime=Time.time,heightFraction=width/Mathf.Max(.001f,meteorSprite.bounds.size.x)*meteorSprite.bounds.size.y*.39f,
            groundLayer=layer,groundOrder=order,damage=shard?ShardHit:UltimateDamageFor(stage),meteor=true};
        flights.Add(f);
        MoveMeteor(f,0f);
    }
    void MoveMeteor(Flight f,float dt)
    {
        f.time=Mathf.Clamp(Time.time-f.launchTime,0f,f.duration);
        float t=f.time/f.duration;
        Vector3 head=Vector3.Lerp(f.start,f.point,t)+Vector3.up*(4f*f.arc*t*(1f-t));
        Vector3 direction=(f.point-f.start)+Vector3.up*(4f*f.arc*(1f-2f*t));
        if(direction.sqrMagnitude<.00001f)direction=Vector3.down;
        direction.Normalize();
        f.obj.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg+90f);
        if(f.time>dt)MotionPass.Sweep(f.obj.transform.position,head-direction*f.heightFraction,4);
        f.obj.transform.position=head-direction*f.heightFraction;
        CastleWorld.Meteor(head,f.impactPoint,t,f.shard);
    }
    void Scatter(Flight main)
    {
        float turn=Random.Range(0f,360f);
        Vector2 radius=main.radius/3f;
        var bounds=GetImpactBounds(Camera.main,radius,true);
        for(int i=0;i<4;i++)
        {
            float a=(turn+i*90f+Random.Range(-35f,35f))*Mathf.Deg2Rad;
            float distance=Random.Range(.25f,1.55f);
            Vector3 p=main.impactPoint+new Vector3(Mathf.Cos(a)*main.radius.x*distance,Mathf.Sin(a)*main.radius.y*distance,0);
            p=ClampImpact(p,bounds);
            SpawnMeteor(main.impactPoint,p,radius,meteorWidth*1.55f/3f,1f,Random.Range(.9f,1.5f),2,true,main.groundLayer,main.groundOrder,main.groundDeadline,i);
        }
    }
    Burning StatusFor(Enemy enemy)
    {
        if(!byEnemy.TryGetValue(enemy,out var entry))
        {
            entry=new Burning{enemy=enemy};burning.Add(entry);byEnemy.Add(enemy,entry);
        }
        return entry;
    }
    void ApplyBurn(Enemy enemy,int source,int stage,int shardIndex=-1)
    { 
        if(enemy==null||enemy.IsDead||stage==0)return;
        bool shardHit=source>=MagicShardBurn&&source<MagicGroundBurn;
        var entry=StatusFor(enemy);
        BurnStack stack=null;
        for(int i=0;i<entry.stacks.Count;i++)
            if(entry.stacks[i].id==source){stack=entry.stacks[i];break;}
        if(stack==null){
            string effect=source==AttackBurn?"Горение: атаки":source==DragonBurn?"Горение: дракон":
                source==DragonGroundBurn?"Горение: земля дракона":
                source==MagicMainBurn?"Горение: метеорит":
                source>=MagicGroundBurn?(shardIndex<0?"Горение: земля метеорита":"Горение: земля осколка "+(shardIndex+1)):
                "Горение: осколок "+(shardIndex+1);
            stack=new BurnStack{id=source,flat=BurnDps(stage,shardHit),effect=effect,lastTick=Time.time};
            stack.visual=StatusIcon(enemy,BurnIcon,"FireBurnStatus");
            if(stack.visual!=null){
                var sr=stack.visual.GetComponent<SpriteRenderer>();
                sr.color=source==DragonBurn?new Color(1f,.55f,.36f):source==DragonGroundBurn||source>=MagicGroundBurn?
                    new Color(1f,.82f,.43f):Color.white;
            }
            entry.stacks.Add(stack);
            PositionStatusIcons(entry);
        }
        stack.expires=Time.time+3f;
    }
    GameObject StatusIcon(Enemy enemy,Sprite sprite,string name)
    {
        if(sprite==null)return null;
        var sr=enemy.GetComponent<SpriteRenderer>();
        var visual=Visual(name,sprite,Center(enemy),.2f,sr!=null?sr.sortingOrder+8:37);
        if(sr!=null)visual.GetComponent<SpriteRenderer>().sortingLayerID=sr.sortingLayerID;
        return visual;
    }
    void ApplyMark(Enemy enemy)
    { KeepAudio.Play("mark");
        if(enemy==null||enemy.IsDead)return;
        var entry=StatusFor(enemy);
        entry.markedUntil=Time.time+MarkDuration;
        if(entry.markVisual==null)entry.markVisual=StatusIcon(enemy,MarkIcon,"FireMageDamageMark");
        PositionStatusIcons(entry);
    }
    bool IsMarked(Enemy enemy)
    {
        return enemy && byEnemy.TryGetValue(enemy,out var b) && b.markedUntil>Time.time;
    }
    void PositionStatusIcons(Burning b)
    {
        if(b.enemy==null||b.enemy.IsDead)return;
        var hud=b.enemy.StatusHud;
        float size=hud.Small(Mathf.Clamp(hud.LegacyWidth*.21f,.12f,.43f));
        if(b.markVisual!=null)hud.Icon(b.markVisual.GetComponent<SpriteRenderer>(),size,49);
        foreach(var stack in b.stacks)
            if(stack.visual!=null)hud.Icon(stack.visual.GetComponent<SpriteRenderer>(),size,50);
    }
    void KillVisual(GameObject visual)
    {
        if(visual!=null){visual.SetActive(false);Destroy(visual);}
    }
    void RemoveBurn(Burning b)
    {
        if(!object.ReferenceEquals(b.enemy,null))byEnemy.Remove(b.enemy);
        if(b.enemy!=null)b.enemy.fireBurnSlow=0;
        KillVisual(b.markVisual);
        foreach(var stack in b.stacks)KillVisual(stack.visual);
    }
    bool TickBurns(float dt,int currentEpoch)
    {
        float now=Time.time;
        for(int i=burning.Count-1;i>=0;i--){
            var b=burning[i];
            if(b.enemy==null||b.enemy.IsDead){RemoveBurn(b);burning.RemoveAt(i);continue;}
            for(int j=b.stacks.Count-1;j>=0;j--){
                var stack=b.stacks[j];
                float step=Mathf.Max(0f,Mathf.Min(now,stack.expires)-stack.lastTick);
                stack.lastTick+=step;
                if(step>0f){
                    float damage=stack.flat*step;
                    b.enemy.TakeMagic(damage,owner.heroName,false,stack.effect,owner.heroName);
                    if(epoch!=currentEpoch||!BattleActive)return false;
                    if(b.enemy==null||b.enemy.IsDead)break;
                }
                if(now>=stack.expires){KillVisual(stack.visual);b.stacks.RemoveAt(j);}

            }
            if(b.enemy==null||b.enemy.IsDead){RemoveBurn(b);burning.RemoveAt(i);continue;}

            if(b.stacks.Count>0)CastleWorld.Ember(b.enemy.transform.position);
            if(now>=b.markedUntil){KillVisual(b.markVisual);b.markVisual=null;}
            if(b.stacks.Count==0&&b.markedUntil<=now){RemoveBurn(b);burning.RemoveAt(i);}
            else PositionStatusIcons(b);
        }
        return true;
    }
    bool TickGround(float dt,int currentEpoch)
    {
        Enemy[] enemies=null;
        foreach(var mark in scorches){
            float step=Mathf.Max(0f,Mathf.Min(Time.time,mark.endTime)-mark.lastTick);
            if(step<=0f)continue;
            mark.lastTick+=step;
            if(enemies==null)enemies=EnemyRoster.All;
            foreach(var e in enemies){
                if(e==null||e.IsDead)continue;
                if(!SpellContact.Ellipse(e,mark.point,mark.radius))continue;
                ApplyBurn(e,MagicGroundBurn+mark.id,2,mark.shardIndex);
                string effect=mark.shardIndex<0?"Горящая земля: метеорит":"Горящая земля: осколок "+(mark.shardIndex+1);
                if(!e.IsBoss)e.TakeMagic(.01f*e.maxHealth*step,owner.heroName,false,effect,owner.heroName);
                if(epoch!=currentEpoch||!BattleActive)return false;
            }
        }
        return true;
    }
    bool ResolveAttack(Flight f,int currentEpoch)
    {
        if(f.missed||f.target==null||f.target.IsDead)return true;
        if(f.damage<=0f){CombatFeedback.Show(f.target,f.flags);return true;}
        float hit=AttackHit(f.target,f.damage,f.stage,f.criticalRoll,out bool critical);
        CombatFeedback.Show(f.target,critical?CombatHitFlags.Critical:f.flags);
        bool physical=f.stage>=3;
        var target=f.target;
        Vector3 center=Center(target);
        if(physical)ApplyBurn(target,AttackBurn,f.stage);
        target.TakeMagic(hit,owner.heroName);
        if(epoch!=currentEpoch||!BattleActive)return false;
        if(f.stage!=4)return true;
        ImpactBurst(center,SplashRadius.x*2f,SplashRadius.y/SplashRadius.x);
        foreach(var e in EnemyRoster.All){
            if(e==null||e==target||e.IsDead||!InEllipse(Center(e),center,SplashRadius))continue;
            ApplyBurn(e,AttackBurn,4);
            float splash=AttackHit(e,f.damage*.5f,4,Random.value,out bool splashCrit);
            if(splashCrit)CombatFeedback.Show(e,CombatHitFlags.Critical);
            e.TakeMagic(splash,owner.heroName);
            if(epoch!=currentEpoch||!BattleActive)return false;
        }
        return true;
    }

    void BeginDragon(Castle castle,Enemy reference)
    {
        var game=GameStateManager.Instance;
        var wave=game!=null?game.waveSpawner:null;
        if(wave==null)wave=FindAnyObjectByType<WaveSpawner>();
        var castleBody=castle.GetComponent<SpriteRenderer>();
        float left=ForestKeep.SpellEdge(castleBody!=null&&castleBody.sprite!=null?castleBody.bounds.max.x:castle.transform.position.x);
        Camera cam=Camera.main;
        float right=wave!=null&&wave.spawnPoint!=null?wave.spawnPoint.position.x:left+12f;
        if(cam!=null&&cam.orthographic)right=cam.transform.position.x+cam.orthographicSize*cam.aspect+(wave!=null?Mathf.Max(0f,wave.spawnOutsideScreen):0f);
        float centerY=wave!=null?wave.roadCenterY:0f,half=Mathf.Max(.1f,wave!=null?wave.roadHeight*.5f:2f);
        right=Mathf.Max(left+.5f,right);
        var enemyBody=reference!=null?reference.GetComponent<SpriteRenderer>():null;
        int order=RoadDepth.GroundOrder;
        int layer=enemyBody!=null?enemyBody.sortingLayerID:body!=null?body.sortingLayerID:0;
        float z=owner.transform.position.z;
        float height=centerY+half+.52f;
        float width=Mathf.Max(.5f,dragonWidth);
        var obj=Visual("FireMageDragon",dragonSprite,new Vector3(left-width*.46f,height,z),width,39);
        obj.GetComponent<SpriteRenderer>().sortingLayerID=layer;
        CastleWorld.Bind(obj.GetComponent<SpriteRenderer>(),CastleWorld.Kind.Dragon);
        var road=Rect.MinMaxRect(left,centerY-half,right,centerY+half);
        float start=Time.time, travel=Mathf.Max(.1f,dragonFlightTime);
        var vfxRoot=new GameObject("FireMageDragonAnimatedFire");
        vfxRoot.transform.SetParent(effectsRoot.transform,false);
        var vfx=vfxRoot.AddComponent<FireMageDragonVfx>();
        vfx.Configure(road,start,travel,z,layer,order,body!=null?body.sharedMaterial:null,
            dragonFlameSprite!=null?dragonFlameSprite:meteorSprite,
            dragonScorchSprite!=null?dragonScorchSprite:GetScorchSprite());
        dragonSweep=new DragonSweep{damage=UltimateDamageFor(4),dragon=obj,road=road,start=start,duration=travel,width=width,originY=height,
            layer=layer,order=order,visual=vfx};
        dragonRoads.Add(new DragonRoad{area=road,start=start,travel=travel,lastTick=start});
    }
    bool TickDragon(int currentEpoch)
    {
        var d=dragonSweep;
        if(d==null)return true;
        float t=Mathf.Clamp01((Time.time-d.start)/d.duration);
        float front=Mathf.Lerp(d.road.xMin,d.road.xMax,t);
        float fade=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.76f,1f,t));
        float appear=Mathf.Clamp01(t*15f);
        float beat=t*Mathf.PI*4f;
        float bob=d.width*(.032f*Mathf.Cos(t*Mathf.PI*2f)+.012f*Mathf.Sin(beat));
        float pitch=-3f*Mathf.Sin(t*Mathf.PI*2f)+1.4f*Mathf.Cos(beat);
        var bank=Quaternion.Euler(0,0,pitch);
        Vector3 center=new Vector3(front-d.width*.46f,d.originY+bob,owner.transform.position.z);
        if(d.dragon!=null){
            d.dragon.transform.SetPositionAndRotation(center,bank);
            d.dragon.GetComponent<SpriteRenderer>().color=new Color(1,1,1,fade*appear);
        }
        Vector3 mouth=center+bank*new Vector3(d.width*.485f,-d.width*.075f,0f);
        if(d.visual!=null)d.visual.SetBreath(mouth,front,appear*fade);
        foreach(var e in EnemyRoster.All){
            if(e==null||e.IsDead||d.hit.Contains(e))continue;
            if(t<1f && e.DisplayBounds.min.x>front+.02f)continue;
            d.hit.Add(e);ApplyMark(e);ApplyBurn(e,DragonBurn,4);
            e.TakeMagic(d.damage,owner.heroName,false,"Дыхание дракона",owner.heroName);
            if(epoch!=currentEpoch||!BattleActive)return false;
        }
        if(t>=1f){
            KillVisual(d.dragon);
            if(d.visual!=null)d.visual.StopBreath();
            dragonSweep=null;
        }
        return true;
    }

    bool TickDragonGround(int currentEpoch)
    {
        if(dragonRoads.Count==0)return true;
        float now=Time.time;
        Enemy[] enemies=null;
        for(int i=dragonRoads.Count-1;i>=0;i--){
            var road=dragonRoads[i];
            float until=Mathf.Min(now,road.End);
            float from=road.lastTick;
            road.lastTick=until;
            if(until>from){
                if(enemies==null)enemies=EnemyRoster.All;
                foreach(var e in enemies){
                    if(e==null||e.IsDead)continue;
                    var pos=e.transform.position;
                    if(ForestKeep.Active)pos.y=e.GroundFeetY;
                    if(pos.x>road.area.xMax)continue;
                    float ignite=road.IgnitionAt(pos.x);
                    float step=Mathf.Max(0f,Mathf.Min(until,ignite+3f)-Mathf.Max(from,ignite));
                    if(step<=0f)continue;
                    ApplyBurn(e,DragonGroundBurn,4);
                    if(!e.IsBoss)e.TakeMagic(.01f*e.maxHealth*step,owner.heroName,false,"Горящая земля: дракон",owner.heroName);
                    if(epoch!=currentEpoch||!BattleActive)return false;
                }
            }
            if(now>=road.End)dragonRoads.RemoveAt(i);
        }
        return true;
    }

    internal bool InFlight=>flights.Count>0||dragonSweep!=null||bursts.Count>0;
    void Update()
    {
        RefreshBar();
        if(!BattleActive){
            var game=GameStateManager.Instance;
            bool paused=game!=null&&game.currentState==GameStateManager.GameState.Paused;
            if(!paused&&(effectsRoot!=null||flights.Count>0||bursts.Count>0||scorches.Count>0||burning.Count>0))ResetCombat();
            return;
        }
        if(Time.deltaTime<=0f)return;
        float dt=Time.deltaTime;
        cooldownRemaining=Mathf.Max(0,cooldownRemaining-dt);
        int currentEpoch=epoch;
        if(!TickBurns(dt,currentEpoch)||!TickGround(dt,currentEpoch)||!TickDragon(currentEpoch)||!TickDragonGround(currentEpoch))return;
        for(int i=flights.Count-1;i>=0;i--)
        {
            var f=flights[i];
            if(f.obj==null){Release(f);flights.RemoveAt(i);continue;}
            if(!f.meteor&&!f.missed&&f.target!=null&&!f.target.IsDead)
            {f.point=Center(f.target);f.point.z=f.obj.transform.position.z;}
            if(f.meteor){
                MoveMeteor(f,dt);
                if(f.time<f.duration)continue;
            }else{
                var before=f.obj.transform.position;
                f.obj.transform.position=Vector3.MoveTowards(before,f.point,f.speed*dt);
                MotionPass.Sweep(before,f.obj.transform.position,4);
                f.obj.transform.Rotate(0,0,rotationSpeed*MotionPass.Step);
                CastleWorld.Missile(f.obj.transform.position,CastleWorld.Shot.Fire);
                if((f.obj.transform.position-f.point).sqrMagnitude>.000001f)continue;
            }
            flights.RemoveAt(i);
            Release(f);
            if(f.meteor)
            {
                Vector3 impact=f.impactPoint;
                Destroy(f.obj);
                KeepAudio.Play(f.shard?"shard":"blast"); ImpactBurst(impact,f.radius.x*2f,f.radius.y/f.radius.x);
                if(f.stage==2)
                {
                    if(!f.shard)f.groundDeadline=Time.time+3f;
                    KeepAudio.Play("scorch"); LeaveScorch(f);
                    if(!f.shard)Scatter(f);
                }
                var enemies=EnemyRoster.All;
                foreach(var e in enemies)
                {
                    if(epoch!=currentEpoch||!BattleActive)break;
                    if(e!=null&&!e.IsDead&&SpellContact.Ellipse(e,impact,f.radius)){
                        if(IsMagicStage(f.stage)){
                            e.ApplyStun(f.shard ? .25f:1f);
                            ApplyBurn(e,f.shard?MagicShardBurn+f.shardIndex:MagicMainBurn,f.stage,f.shardIndex);
                        }else if(f.stage==3)ApplyMark(e);
                        e.TakeMagic(f.damage,owner.heroName);
                    }
                }
            }
            else
            {
                Destroy(f.obj);
                ImpactBurst(f.point,.32f);
                if(!ResolveAttack(f,currentEpoch))return;
            }
            if(epoch!=currentEpoch||!BattleActive)return;
        }
        for(int i=bursts.Count-1;i>=0;i--)
        {
            var b=bursts[i];
            if(b.renderer==null){bursts.RemoveAt(i);continue;}
            b.age+=dt;
            float t=Mathf.Clamp01(b.age/.23f);
            float scale=b.size*Mathf.Lerp(.3f,1f,t);
            b.renderer.transform.localScale=new Vector3(scale,scale*b.verticalScale,1);
            b.renderer.color=new Color(1f,.85f,.55f,1f-t);
            if(t>=1){Destroy(b.renderer.gameObject);bursts.RemoveAt(i);}
        }
        for(int i=scorches.Count-1;i>=0;i--)
        {
            var mark=scorches[i];
            if(Time.time>=mark.endTime||mark.group==null||mark.renderer==null){
                RemoveScorch(mark);scorches.RemoveAt(i);continue;
            }
            float remaining=mark.endTime-Time.time;
            float alpha=Mathf.Clamp01(remaining/.25f);
            float flicker=.88f+.12f*Mathf.Sin(MotionPass.Now*18f+mark.id);
            mark.renderer.color=new Color(1f,flicker,.72f,alpha);
            if(mark.flames!=null)foreach(var flame in mark.flames)
                if(flame!=null)flame.GetComponent<SpriteRenderer>().color=new Color(1f,.82f,.58f,.7f*alpha);
        }
    }
    static float SmoothRange(float low,float high,float value)
    {
        return Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(low,high,value));
    }
    Sprite GetScorchSprite()
    {
        if(scorchSprite!=null)return scorchSprite;
        const int n=192;
        scorchTexture=new Texture2D(n,n,TextureFormat.RGBA32,false);
        scorchTexture.name="FireMageScorchedGround";scorchTexture.wrapMode=TextureWrapMode.Clamp;
        scorchTexture.filterMode=FilterMode.Bilinear;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f-n*.5f)/(n*.5f),v=(y+.5f-n*.5f)/(n*.5f);
            float r=Mathf.Sqrt(u*u+v*v);
            if(r>=1f){pixels[y*n+x]=new Color32(0,0,0,0);continue;}
            float rough=Mathf.PerlinNoise(u*8f+13.7f,v*8f+29.1f);
            float grain=Mathf.PerlinNoise(u*27f+31.1f,v*27f+12.4f);
            float edge=.90f+(rough-.5f)*.14f;
            float charAlpha=(1f-SmoothRange(edge-.15f,edge,r))*(.40f+grain*.23f);
            Color color=Color.Lerp(new Color(.11f,.055f,.032f),new Color(.30f,.15f,.065f),rough*.8f);
            float vein=Mathf.Abs(Mathf.PerlinNoise(u*7.8f+71.2f,v*7.8f+11.3f)-.5f);
            float crack=(1f-SmoothRange(.012f,.05f,vein))*(1f-r)*(.30f+grain*.70f);
            float rim=(1f-SmoothRange(.010f,.034f,Mathf.Abs(r-.965f)))*(.20f+rough*.34f);
            float glow=Mathf.Clamp01(crack*.83f+rim*.70f);
            color=Color.Lerp(color,new Color(1f,.32f,.045f),glow);
            color.a=Mathf.Clamp01(Mathf.Max(charAlpha,Mathf.Max(crack*.62f,rim*.74f)));
            pixels[y*n+x]=color;
        }
        scorchTexture.SetPixels32(pixels);scorchTexture.Apply(false,true);
        scorchSprite=Sprite.Create(scorchTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect);
        return scorchSprite;
    }
    void LeaveScorch(Flight f)
    {
        if(f.stage!=2)return;
        var obj=Visual("FireMageScorchedGround",GetScorchSprite(),f.impactPoint,f.radius.x*2f,f.groundOrder);
        var renderer=obj.GetComponent<SpriteRenderer>();
        renderer.sortingLayerID=f.groundLayer;
        renderer.sortingOrder=f.groundOrder;
        var scale=obj.transform.localScale;scale.y*=f.radius.y/f.radius.x;obj.transform.localScale=scale;
        var group=new GameObject("FireMageGroundPatch");
        group.transform.SetParent(effectsRoot.transform,false);
        obj.transform.SetParent(group.transform,true);
        float duration=f.shard?2f:3f;
        float deadline=f.groundDeadline;
        var mark=new Scorch{group=group,renderer=renderer,point=f.impactPoint,radius=f.radius,
            id=f.id,shardIndex=f.shardIndex,duration=duration,endTime=deadline,lastTick=Time.time};
        Destroy(group,Mathf.Max(0f,deadline-Time.time));
        bool living=false;
        {
            var bounds=new Rect(f.impactPoint.x-f.radius.x,f.impactPoint.y-f.radius.y,f.radius.x*2f,f.radius.y*2f);
            living=FireMageGroundFireVfx.Attach(group.transform,bounds,true,Time.time,0f,
                Mathf.Max(.001f,deadline-Time.time),f.impactPoint.z,f.groundLayer,f.groundOrder,1f);
            if(living)renderer.enabled=false;
            else FireMageGroundFireVfx.ClipSprite(renderer);
        }
        if(f.stage==2&&!living){
            mark.flames=new GameObject[f.shard?2:5];
            for(int j=0;j<mark.flames.Length;j++){
                float angle=(j*360f/mark.flames.Length+Random.Range(-16f,16f))*Mathf.Deg2Rad;
                float spread=Random.Range(.32f,.68f);
                Vector3 pos=f.impactPoint+new Vector3(Mathf.Cos(angle)*f.radius.x*spread,Mathf.Sin(angle)*f.radius.y*spread+.12f,0f);
                var flame=Visual("FireMageGroundFlame",meteorSprite,pos,f.radius.x*.24f,f.groundOrder);
                var flameRenderer=flame.GetComponent<SpriteRenderer>();flameRenderer.sortingLayerID=f.groundLayer;flameRenderer.color=new Color(1f,.82f,.58f,.7f);
                var anchor=FireMageGroundFireVfx.DepthAnchor(group.transform,
                    pos-new Vector3(0f,.12f,0f),f.groundLayer,FireMageGroundFireVfx.FindRoad());
                FireMageGroundFireVfx.ClipSprite(flameRenderer);
                flameRenderer.sortingOrder=0;
                flame.transform.SetParent(anchor,true);
                mark.flames[j]=flame;
            }
        }
        scorches.Add(mark);
    }
    void RemoveScorch(Scorch mark)
    {
        if(mark.group!=null){mark.group.SetActive(false);Destroy(mark.group);return;}
        if(mark.renderer!=null){mark.renderer.gameObject.SetActive(false);Destroy(mark.renderer.gameObject);}
        if(mark.flames!=null)foreach(var flame in mark.flames)if(flame!=null){flame.SetActive(false);Destroy(flame);}
    }

    void ImpactBurst(Vector3 point,float width,float verticalScale=1f)
    {
        var go=Visual("FireMageImpact",projectileSprite,point,width,37);
        var sr=go.GetComponent<SpriteRenderer>();
        bursts.Add(new Burst{renderer=sr,age=0,size=go.transform.localScale.x,verticalScale=verticalScale});
        float scale=go.transform.localScale.x*.3f;
        go.transform.localScale=new Vector3(scale,scale*verticalScale,1);
    }
    void Release(Flight f)
    {
        if(f.reserved&&f.target!=null)f.target.ReleaseIncomingDamage(f.reservedAmount);
        f.reserved=false;
    }
    public void ResetCombat()
    {
        epoch++;
        cooldownRemaining=0f;dragonSweep=null;dragonRoads.Clear();
        foreach(var f in flights){Release(f);if(f.obj!=null){f.obj.SetActive(false);Destroy(f.obj);}}
        flights.Clear();
        foreach(var b in bursts)if(b.renderer!=null){b.renderer.gameObject.SetActive(false);Destroy(b.renderer.gameObject);}
        bursts.Clear();
        foreach(var mark in scorches)RemoveScorch(mark);
        scorches.Clear();
        foreach(var b in burning)RemoveBurn(b);
        burning.Clear();byEnemy.Clear();live.Clear();centers.Clear();
        if(effectsRoot!=null){effectsRoot.SetActive(false);Destroy(effectsRoot);effectsRoot=null;}
        if(bar!=null)bar.gameObject.SetActive(false);
    }
    void OnDisable(){ResetCombat();}
    void OnDestroy(){ResetCombat();if(bar!=null)Destroy(bar.gameObject);if(trailMaterial!=null)Destroy(trailMaterial);if(scorchSprite!=null)Destroy(scorchSprite);if(scorchTexture!=null)Destroy(scorchTexture);}

    bool EnsureBar()
    {
        if(bar!=null&&barFill!=null)return true;
        foreach(var h in FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(h==null||h==owner||!h.TryGetUltimateBarTemplate(out RectTransform template,out Vector2 offset))continue;
            var copy=Instantiate(template.gameObject,template.parent,false);
            copy.name="FireMageUltimateBarBG";
            bar=copy.GetComponent<RectTransform>();
            foreach(var image in copy.GetComponentsInChildren<Image>(true))
            {
                image.raycastTarget=false;
                if(image.name=="BowMasterUltimateBarFill"||image.name=="HeroUltimateBarFill")
                {barFill=image;image.gameObject.name="FireMageUltimateBarFill";}
            }
            if(barFill==null){Destroy(copy);bar=null;continue;}
            barFill.type=Image.Type.Filled;barFill.fillMethod=Image.FillMethod.Horizontal;
            barFill.fillOrigin=(int)Image.OriginHorizontal.Left;barFill.fillClockwise=true;
            barCanvas=copy.GetComponentInParent<Canvas>(true);barOffset=offset;
            return true;
        }
        return false;
    }
    public void RefreshBar()
    {
        if(!BattleActive){if(bar!=null)bar.gameObject.SetActive(false);return;}
        if(!EnsureBar())return;
        bar.gameObject.SetActive(true);
        barFill.fillAmount=1f-Mathf.Clamp01(cooldownRemaining/EffectiveUltimateCooldown);
        if(ForestKeep.PinBar(owner,bar,barFill,barCanvas))return;
        if(!(bar.parent is RectTransform parent)||Camera.main==null)return;
        var cam=Camera.main;
        Canvas canvas=barCanvas!=null?barCanvas.rootCanvas:null;
        Camera uiCam=canvas==null||canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:(canvas.worldCamera!=null?canvas.worldCamera:cam);
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,cam.WorldToScreenPoint(owner.transform.position),uiCam,out Vector2 local))
        {
            Vector2 p=local+barOffset;bar.localPosition=new Vector3(p.x,p.y,bar.localPosition.z);
        }
    }
}
