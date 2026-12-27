using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Independent spell/attack simulation: activating the ultimate never changes
// the Hero's attack coroutine, cooldown, pose, target or scale.
public sealed class FireMageCombat : MonoBehaviour
{
    [Header("Fire Magic")]
    public Sprite projectileSprite,meteorSprite,physicalProjectileSprite,dragonSprite,markIconSprite,dragonFlameSprite,dragonScorchSprite;
    [Min(.1f)] public float dragonFlightTime=1.6f,dragonWidth=5.2f;
    public const float PhysicalDamageBonus=1.5f,PhysicalAttackSpeedBonus=1.5f;
    public const float DragonDamageBonus=1.5f,DragonAttackSpeedBonus=1.5f,DragonCritBonus=.05f,DragonBuffDuration=5f;
    float dragonBuffUntil;
    public bool DragonBuffActive=>Stage==4&&Time.time<dragonBuffUntil;
    public float ManaFor(int stage)=>stage==3?200f:stage==4?500f:ultimateMana;
    public bool IsMagicStage(int stage)=>stage==1||stage==2;
    public float RadiusMultiplier(int stage)=>IsMagicStage(stage)?2f:stage==3?1.5f:1f;
    public Vector2 SplashRadius=>new Vector2(Mathf.Max(.01f,blastRadius),Mathf.Max(.01f,blastVerticalRadius))/3f;
    [Min(0)] public float ultimateBaseDamage=200f,ultimateDamagePerLevel=10f,ultimateMana=150f;
    [Min(.01f)] public float ultimateCooldown=15f,blastRadius=1.4f,fallTime=.55f;
    [Min(.01f)] public float blastVerticalRadius=.85f;
    [Min(.01f)] public float projectileDiameter=.23f,meteorWidth=4f;
    public float rotationSpeed=660f;
    [Min(.1f)] public float scorchDuration=3.5f;
    public int Stage => owner!=null?owner.fireActiveEvolution:0;
    public float WhiteUltimateDamage => ultimateBaseDamage+ultimateDamagePerLevel*Mathf.Max(0,owner!=null?owner.heroLevel-1:0);
    // External flat additions are deliberately outside the evolution multiplier.
    public float ultimateExternalFlatBonus=0f;
    public float UltimateDamageFor(int stage)=>stage==4?1000f:WhiteUltimateDamage*(IsMagicStage(stage)?2f:1f)+(stage==2?300f:0f)+ultimateExternalFlatBonus;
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
    // The imported transparent emblem is shared by UI and world status icons.
    // The original fireball is a safe fallback rather than the old yellow square.
    public Sprite MarkIcon=>markIconSprite!=null?markIconSprite:BurnIcon;
    const int AttackBurn=1,DragonBurn=2,DragonGroundBurn=3,MagicMainBurn=10,MagicShardBurn=11,MagicGroundBurn=1000;
    sealed class DragonSweep
    {
        public GameObject dragon;
        public FireMageDragonVfx visual;
        public Rect road;
        public float start,duration,width,originY;
        public int layer,order;
        public readonly HashSet<Enemy> hit=new HashSet<Enemy>();
    }
    DragonSweep dragonSweep;

    // One continuous road zone per dragon cast. Each coordinate starts burning
    // as the breath arrives and lasts exactly 3 scaled game seconds.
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
        public float time,duration,arc,heightFraction,healthFraction,groundDeadline,launchTime;
        public int stage,id,shardIndex;
        public bool shard;
        public float damage,speed;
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
        public bool damaging;
        public GameObject group;
        public int id,shardIndex;
        public GameObject[] flames;
        public Vector3 point;
        public Vector2 radius;
    }
    sealed class BurnStack
    {
        public int id;
        public float expires,lastTick,flat,currentRate,maxRate;
        public bool slow;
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
            // Independent root, not attached to the moving hero or an enemy.
        }
        var go=new GameObject(label);
        go.transform.SetParent(effectsRoot.transform,false);
        go.transform.position=pos;
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;
        if(body!=null)sr.sortingLayerID=body.sortingLayerID;
        // Sprite default is unlit in the built-in pipeline; reuse the game's
        // sprite material to remain compatible with its 2D URP renderer.
        if(body!=null)sr.sharedMaterial=body.sharedMaterial;
        sr.sortingOrder=order;
        float scale=width/Mathf.Max(.001f,sprite.bounds.size.x);
        go.transform.localScale=new Vector3(scale,scale,1);
        return go;
    }
    public void Fire(Enemy target)
    {
        if(!BattleActive||target==null||target.IsDead||projectileSprite==null)return;
        float damage=owner.EffectiveDamage;
        CombatHitFlags flags=CombatHitFlags.None;
        // Magic bypasses physical shield block, but ordinary cast still has
        // the independent 1% miss and 1% universal enemy dodge.
        bool crit=Random.value<owner.EffectiveCritChance;
        if(Random.value<CombatFeedback.MissChance)flags=CombatHitFlags.Miss;
        else if(Random.value<.01f)flags=CombatHitFlags.Dodge;
        else if(crit){damage*=owner.critMultiplier;flags=CombatHitFlags.Critical;}
        if((flags&(CombatHitFlags.Miss|CombatHitFlags.Dodge))!=0)damage=0;
        if((flags&CombatHitFlags.Miss)!=0)CombatFeedback.Show(owner,CombatHitFlags.Miss);
        Vector3 origin=owner.firePoint!=null?owner.firePoint.position:owner.transform.position;
        Vector3 targetPoint=Center(target);targetPoint.z=origin.z;
        if((flags&CombatHitFlags.Miss)!=0)targetPoint+=Vector3.up*.5f;
        var shot=Visual("FireMageOrb",Stage>=3&&physicalProjectileSprite!=null?physicalProjectileSprite:projectileSprite,origin,projectileDiameter,35);
        AddTrail(shot);
        target.ReserveIncomingDamage(damage);
        flights.Add(new Flight{obj=shot,target=target,point=targetPoint,damage=damage,speed=Mathf.Max(.01f,owner.projectileSpeed),
            flags=flags,stage=Stage,reserved=damage>0,missed=(flags&CombatHitFlags.Miss)!=0});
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
            dragonBuffUntil=Time.time+DragonBuffDuration;
            BeginDragon(castle,live[0]);
            RefreshBar();return true;
        }
        Vector2 radius=new Vector2(Mathf.Max(.01f,blastRadius),Mathf.Max(.01f,blastVerticalRadius))*RadiusMultiplier(stage);
        Camera cam=Camera.main;
        var bounds=GetImpactBounds(cam,radius);
        Vector3 point=ClampImpact(centers[0],bounds);
        int best=-1,bestIndex=0;float bestShift=float.PositiveInfinity;
        if(aim.HasValue)point=ClampImpact(aim.Value,bounds);
        else for(int i=0;i<centers.Count;i++)
        {
            Vector3 candidate=ClampImpact(centers[i],bounds);
            int n=0;
            foreach(var p in centers)if(InEllipse(p,candidate,radius))n++;
            float shift=((Vector2)(candidate-centers[i])).sqrMagnitude;
            if(n>best||(n==best&&shift<bestShift)){best=n;bestShift=shift;point=candidate;bestIndex=i;}
        }
        if(!castle.SpendMana(mana))return false;
        cooldownRemaining=EffectiveUltimateCooldown;
        point.z=owner.transform.position.z;
        var ground=live[bestIndex].GetComponent<SpriteRenderer>();
        int layer=ground!=null?ground.sortingLayerID:(body!=null?body.sortingLayerID:0);
        int order=RoadDepth.GroundOrder;
        float width=meteorWidth*(IsMagicStage(stage)?1.55f:1f);
        float top=Mathf.Max(point.y+5f,point.y+width);
        if(cam!=null&&cam.orthographic)top=Mathf.Max(top,cam.transform.position.y+cam.orthographicSize+width);
        // Slightly oblique fall; aim the hot head rather than the sprite center.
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
        // Actual spawn lanes from WaveSpawner, not an estimate of the background.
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
            // Keep the lane guarantee even if the camera does not show the whole road.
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
            groundLayer=layer,groundOrder=order,damage=shard?200f:UltimateDamageFor(stage),
            healthFraction=shard ? .05f:stage==2 ? .15f:stage==1 ? .10f:stage==3 ? .05f:0f,meteor=true};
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
        bool physical=stage>=3;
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
            stack=new BurnStack{id=source,flat=physical?300f:0f,currentRate=physical ? .10f:0f,
                maxRate=physical?0f:stage==2 ? .03f:.01f,slow=stage==2,effect=effect,lastTick=Time.time};
            stack.visual=StatusIcon(enemy,BurnIcon,"FireBurnStatus");
            if(stack.visual!=null){
                var sr=stack.visual.GetComponent<SpriteRenderer>();
                // Same flame silhouette; distinct source tint and one icon per active source.
                sr.color=source==DragonBurn?new Color(1f,.55f,.36f):source==DragonGroundBurn||source>=MagicGroundBurn?
                    new Color(1f,.82f,.43f):Color.white;
            }
            entry.stacks.Add(stack);
            PositionStatusIcons(entry);
        }
        stack.expires=Time.time+(physical?3f:stage==2?10f:5f);
        if(stack.slow)enemy.fireBurnSlow=.10f;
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
    {
        if(enemy==null||enemy.IsDead)return;
        var entry=StatusFor(enemy);
        entry.markedUntil=Time.time+5f;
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
            // Same HP snapshot for all sources, continuous time-based damage.
            // No stack gets an advantage just because another source ticked first.
            float health=b.enemy.currentHealth;
            bool slow=false;
            for(int j=b.stacks.Count-1;j>=0;j--){
                var stack=b.stacks[j];
                float step=Mathf.Max(0f,Mathf.Min(now,stack.expires)-stack.lastTick);
                stack.lastTick+=step;
                if(step>0f){
                    float damage=(stack.flat+health*stack.currentRate+b.enemy.maxHealth*stack.maxRate)*step;
                    b.enemy.TakeMagic(damage,owner.heroName,false,stack.effect,owner.heroName);
                    if(epoch!=currentEpoch||!BattleActive)return false;
                    if(b.enemy==null||b.enemy.IsDead)break;
                }
                if(now>=stack.expires){KillVisual(stack.visual);b.stacks.RemoveAt(j);}
                else slow|=stack.slow;
            }
            if(b.enemy==null||b.enemy.IsDead){RemoveBurn(b);burning.RemoveAt(i);continue;}
            b.enemy.fireBurnSlow=slow ? .10f:0f;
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
            if(!mark.damaging)continue;
            float step=Mathf.Max(0f,Mathf.Min(Time.time,mark.endTime)-mark.lastTick);
            if(step<=0f)continue;
            mark.lastTick+=step;
            if(enemies==null)enemies=EnemyRoster.All;
            foreach(var e in enemies){
                if(e==null||e.IsDead)continue;
                if(!InEllipse(GroundTarget(e),mark.point,mark.radius))continue;
                ApplyBurn(e,MagicGroundBurn+mark.id,2,mark.shardIndex);
                string effect=mark.shardIndex<0?"Горящая земля: метеорит":"Горящая земля: осколок "+(mark.shardIndex+1);
                e.TakeMagic((100f+.01f*e.maxHealth)*step,owner.heroName,false,effect,owner.heroName);
                if(epoch!=currentEpoch||!BattleActive)return false;
            }
        }
        return true;
    }
    bool ResolveAttack(Flight f,int currentEpoch)
    {
        if(f.missed||f.target==null||f.target.IsDead)return true;
        CombatFeedback.Show(f.target,f.flags);
        if(f.damage<=0f)return true;
        bool physical=f.stage>=3;
        var target=f.target;
        Vector3 center=Center(target);
        if(physical)ApplyBurn(target,AttackBurn,f.stage);
        target.TakeMagic(f.damage*(physical&&IsMarked(target)?6f:1f),owner.heroName);
        if(epoch!=currentEpoch||!BattleActive)return false;
        if(f.stage!=4)return true;
        // Half the unmarked shot damage; each splash victim gets its own mark multiplier.
        ImpactBurst(center,SplashRadius.x*2f,SplashRadius.y/SplashRadius.x);
        foreach(var e in EnemyRoster.All){
            if(e==null||e==target||e.IsDead||!InEllipse(Center(e),center,SplashRadius))continue;
            ApplyBurn(e,AttackBurn,4);
            e.TakeMagic(f.damage*.5f*(IsMarked(e)?6f:1f),owner.heroName);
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
        dragonSweep=new DragonSweep{dragon=obj,road=road,start=start,duration=travel,width=width,originY=height,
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
        float bob=Mathf.Sin(t*10f)*.13f;
        Vector3 center=new Vector3(front-d.width*.46f,d.originY+bob,owner.transform.position.z);
        if(d.dragon!=null){
            d.dragon.transform.position=center;
            d.dragon.GetComponent<SpriteRenderer>().color=new Color(1,1,1,fade*appear);
        }
        // The mouth is just behind the right edge of the sprite.
        Vector3 mouth=center+new Vector3(d.width*.485f,-d.width*.075f,0f);
        if(d.visual!=null)d.visual.SetBreath(mouth,front,appear*fade);
        // Sweep the whole road: one direct breath hit per enemy per cast.
        foreach(var e in EnemyRoster.All){
            if(e==null||e.IsDead||d.hit.Contains(e))continue;
            Vector3 position=e.transform.position;
            if(ForestKeep.Active)position.y=e.GroundFeetY;
            if(position.x<d.road.xMin-.1f||position.x>front+.02f||position.y<d.road.yMin||position.y>d.road.yMax)continue;
            d.hit.Add(e);ApplyMark(e);ApplyBurn(e,DragonBurn,4);
            e.TakeMagic(UltimateDamageFor(4)+.05f*e.maxHealth,owner.heroName,false,"Дыхание дракона",owner.heroName);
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
                    if(pos.x<road.area.xMin||pos.x>road.area.xMax||pos.y<road.area.yMin||pos.y>road.area.yMax)continue;
                    float ignite=road.IgnitionAt(pos.x);
                    // Clip the damage interval to the actual local ignition window.
                    // Moving through neighboring patches doesn't multiply ground DPS.
                    float step=Mathf.Max(0f,Mathf.Min(until,ignite+3f)-Mathf.Max(from,ignite));
                    if(step<=0f)continue;
                    ApplyBurn(e,DragonGroundBurn,4);
                    e.TakeMagic((100f+.01f*e.maxHealth)*step,owner.heroName,false,"Горящая земля: дракон",owner.heroName);
                    if(epoch!=currentEpoch||!BattleActive)return false;
                }
            }
            if(now>=road.End)dragonRoads.RemoveAt(i);
        }
        return true;
    }

    void Update()
    {
        RefreshBar();
        if(!BattleActive){
            // A paused wave must retain its state. Menu transitions, defeated
            // waves or inactive heroes must never retain any world visuals.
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
            // Remove from list BEFORE damage. A kill may synchronously finish the
            // wave and call ResetCombat (which clears the other active flights).
            flights.RemoveAt(i);
            Release(f);
            if(f.meteor)
            {
                Vector3 impact=f.impactPoint;
                Destroy(f.obj);
                ImpactBurst(impact,f.radius.x*2f,f.radius.y/f.radius.x);
                if(f.stage==2&&!f.shard)f.groundDeadline=Time.time+3f;
                LeaveScorch(f);
                if(f.stage==2&&!f.shard)Scatter(f);
                var enemies=EnemyRoster.All;
                foreach(var e in enemies)
                {
                    if(epoch!=currentEpoch||!BattleActive)break;
                    if(e!=null&&!e.IsDead&&InEllipse(GroundTarget(e),impact,f.radius)){
                        if(IsMagicStage(f.stage)){
                            e.ApplyStun(f.shard ? .25f:1f);
                            ApplyBurn(e,f.shard?MagicShardBurn+f.shardIndex:MagicMainBurn,f.stage,f.shardIndex);
                        }else if(f.stage==3)ApplyMark(e);
                        e.TakeMagic(f.damage+f.healthFraction*e.maxHealth,owner.heroName);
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
            float t=Mathf.Clamp01(1f-remaining/Mathf.Max(.1f,mark.duration));
            float alpha=mark.damaging?Mathf.Clamp01(remaining/.25f):
                1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.30f,1f,t));
            float flicker=mark.damaging?.88f+.12f*Mathf.Sin(MotionPass.Now*18f+mark.id):1f;
            mark.renderer.color=new Color(1f,flicker,mark.damaging ? .72f:1f,alpha);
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
            // A dark irregular burn extends almost to the true blast radius.
            float edge=.90f+(rough-.5f)*.14f;
            float charAlpha=(1f-SmoothRange(edge-.15f,edge,r))*(.40f+grain*.23f);
            Color color=Color.Lerp(new Color(.11f,.055f,.032f),new Color(.30f,.15f,.065f),rough*.8f);
            // Fine glowing fissures and a faint, broken amber perimeter.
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
        var obj=Visual("FireMageScorchedGround",GetScorchSprite(),f.impactPoint,f.radius.x*2f,f.groundOrder);
        var renderer=obj.GetComponent<SpriteRenderer>();
        renderer.sortingLayerID=f.groundLayer;
        renderer.sortingOrder=f.groundOrder;
        var scale=obj.transform.localScale;scale.y*=f.radius.y/f.radius.x;obj.transform.localScale=scale;
        // Each patch owns every visual. All five fire patches from a cast
        // share one deadline, independent of frame rate or game speed.
        var group=new GameObject("FireMageGroundPatch");
        group.transform.SetParent(effectsRoot.transform,false);
        obj.transform.SetParent(group.transform,true);
        float duration=f.stage==2?(f.shard?2f:3f):scorchDuration;
        float deadline=f.stage==2?f.groundDeadline:Time.time+duration;
        var mark=new Scorch{group=group,renderer=renderer,point=f.impactPoint,radius=f.radius,
            id=f.id,shardIndex=f.shardIndex,duration=duration,endTime=deadline,lastTick=deadline-duration,damaging=f.stage==2};
        // Safety net: even if this component stops ticking, no flame can remain.
        Destroy(group,Mathf.Max(0f,deadline-Time.time));
        // All meteor impacts use the same ground visuals. Only stage 2
        // remains a damaging zone; other forms still have cosmetic scorch.
        bool living=false;
        {
            var bounds=new Rect(f.impactPoint.x-f.radius.x,f.impactPoint.y-f.radius.y,f.radius.x*2f,f.radius.y*2f);
            living=FireMageGroundFireVfx.Attach(group.transform,bounds,true,Time.time,0f,
                Mathf.Max(.001f,deadline-Time.time),f.impactPoint.z,f.groundLayer,f.groundOrder,f.stage==2?1f:.44f);
            // The existing renderer still belongs to the gameplay patch and
            // remains available to its lifecycle logic, but is not drawn.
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
                // Same ground-depth sorting even if the shader is unavailable.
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
        if(f.reserved&&f.target!=null)f.target.ReleaseIncomingDamage(f.damage);
        f.reserved=false;
    }
    public void ResetCombat()
    {
        epoch++;
        cooldownRemaining=0f;dragonBuffUntil=0f;dragonSweep=null;dragonRoads.Clear();
        foreach(var f in flights){Release(f);if(f.obj!=null){f.obj.SetActive(false);Destroy(f.obj);}}
        flights.Clear();
        foreach(var b in bursts)if(b.renderer!=null){b.renderer.gameObject.SetActive(false);Destroy(b.renderer.gameObject);}
        bursts.Clear();
        foreach(var mark in scorches)RemoveScorch(mark);
        scorches.Clear();
        foreach(var b in burning)RemoveBurn(b);
        burning.Clear();byEnemy.Clear();live.Clear();centers.Clear();
        // One owner for every temporary sprite, even if an exception happened
        // before it was inserted into a flight/scorch list.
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
