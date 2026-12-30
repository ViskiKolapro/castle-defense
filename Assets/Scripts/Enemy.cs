using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 2f;
    [Tooltip("Дополнительный зазор между врагом и правой стеной замка.")]
    public float castleStopGap = 0.05f;

    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth;
    public Transform healthBarFill;
    [HideInInspector] public GameObject healthBarRoot;
    private EnemyStatusLayout statusHud;
    private bool oldHealthBarHidden;
    public EnemyStatusLayout StatusHud
    {
        get
        {
            if(statusHud==null)statusHud=GetComponent<EnemyStatusLayout>()??gameObject.AddComponent<EnemyStatusLayout>();
            return statusHud;
        }
    }
    public Bounds DisplayBounds
    {
        get
        {
            if(appearance!=null&&appearance.Ready)return appearance.DisplayBounds;
            var sr=GetComponent<SpriteRenderer>();
            return sr!=null&&sr.sprite!=null?sr.bounds:new Bounds(transform.position,Vector3.one);
        }
    }
    public float StatusHeadY => appearance!=null&&appearance.Ready?appearance.HeadY:DisplayBounds.max.y;
    private readonly System.Collections.Generic.List<GameObject> healthBarVisualObjects = new System.Collections.Generic.List<GameObject>();

    [Header("Combat type")]
    public CombatUnitType combatType = CombatUnitType.Melee;

    [Header("Attack")]
    public float attackDamage = 10f;
    [Tooltip("Магический урон по призванным союзникам")] public bool magicVsVoidCopies;
    public float attackCooldown = 1f;
    [Range(0f, 1f)] public float critChance = 0.01f;
    [Min(1f)] public float critMultiplier = 2f;

    [Header("Defense")]
    [Tooltip("Uniform dodge probability for all enemy types.")] [Range(0f, 1f)] public float dodgeChance = 0.01f;
    public const float UniversalDodgeChance = .01f;
    [Range(0f, 1f)] public float blockChance = 0.25f;
    [Range(0f, 1f)] public float blockDamageReduction = 0.50f;

    [Header("Reward")]
    public int goldReward = 10;
    public float experienceReward = 1f;
    public bool goldMarked,xpMarked;

    private Castle castle;
    private float attackTimer;
    private bool dead;
    private bool isBoss;
    private WaveSpawner waveSpawner;
    private bool hasLaneTarget;
    private float laneTargetY;
    private float nextLaneCheck;
    private EnemyVisual appearance;
    private Vector2 actualVelocity;
    public EnemyAppearance AppearanceKind { get; private set; }
    internal float SpellHalfDepth => appearance!=null&&appearance.Ready?appearance.FootprintDepth*.5f:.10f;
    public float GroundFeetY => appearance!=null&&appearance.Ready?appearance.FootY:transform.position.y;

    public void SetAppearance(EnemyAppearance kind,WaveSpawner road)
    {
        AppearanceKind=kind;
        if(appearance==null)appearance=gameObject.AddComponent<EnemyVisual>();
        appearance.Setup(kind,road);
    }

    float LaneBodyY(float lane) => lane+(appearance!=null?appearance.FootOffset:0f);
    public void PlaceInLane(float targetY)
    {
        laneTargetY=RoadDepth.Snap(waveSpawner,targetY);
        hasLaneTarget=true;
        transform.position=new Vector3(transform.position.x,LaneBodyY(laneTargetY),transform.position.z);
    }

    private float reservedIncomingDamage;
    private float bleedRemaining;
    private float stunRemaining;
    private bool attackingCastle;
    internal float WallGap {get;private set;}=float.PositiveInfinity;
    internal int ThreatBand=>attackingCastle && !IsFrozen && stunRemaining<=0 && electroRemaining<=0
        ?0:WallGap<=.015f?1:2;
    float electroRemaining;
    struct Shock { public float move, attack, remaining; }
    readonly System.Collections.Generic.List<Shock> shocks = new System.Collections.Generic.List<Shock>();
    public float ElectroRemaining => electroRemaining;
    public float ShockMove { get; private set; }
    public float ShockAttack { get; private set; }
    public void ApplyElectro(float seconds) {
        if(isBoss)return; if (!dead && seconds > 0f) { electroRemaining += seconds; ThunderStatusVisual.Ensure(this); } }
    public void ApplyShock(float move, float attack, float duration)
    {
        if(isBoss)return;
        if (dead || duration <= 0f) return;
        move = Mathf.Clamp01(move); attack = Mathf.Clamp01(attack);
        for (int i=0;i<shocks.Count;i++)
            if (Mathf.Approximately(shocks[i].move,move) && Mathf.Approximately(shocks[i].attack,attack))
            { shocks[i] = new Shock { move=move, attack=attack, remaining=Mathf.Max(duration,shocks[i].remaining) }; RecomputeShock(); return; }
        KeepAudio.Play("shock"); shocks.Add(new Shock { move=move, attack=attack, remaining=duration });
        RecomputeShock(); ThunderStatusVisual.Ensure(this);
    }
    void RecomputeShock()
    {
        ShockMove=ShockAttack=0f;
        foreach(var s in shocks) { ShockMove+=(1-ShockMove)*s.move; ShockAttack+=(1-ShockAttack)*s.attack; }
    }
    void TickElectric()
    {
        electroRemaining=Mathf.Max(0f,electroRemaining-Time.deltaTime);
        for(int i=shocks.Count-1;i>=0;i--) {
            var s=shocks[i]; s.remaining-=Time.deltaTime;
            if(s.remaining<=0) shocks.RemoveAt(i); else shocks[i]=s;
        }
        RecomputeShock();
    }
    [HideInInspector] public float fireBurnSlow;
    private float frozenUntil, chilledUntil;
    private FrostStatusVisual frostVisual;
    public bool IsFrozen => !dead && Time.time<frozenUntil;
    public bool IsChilled => !dead && !IsFrozen && Time.time<chilledUntil;
    public bool HasFrost => IsFrozen || IsChilled;
    public void ApplyFreeze(float seconds,float postChill)
    {
        if(isBoss)return;
        if(dead||seconds<=0f)return;
        bool firstFreeze=!IsFrozen;
        float end=Time.time+seconds;
        frozenUntil=Mathf.Max(frozenUntil,end);
        if(postChill>0f)chilledUntil=Mathf.Max(chilledUntil,end+postChill);
        ShowCold(firstFreeze);
    }
    public void ApplyChill(float duration)
    {
        if(isBoss)return;
        if(dead||duration<=0f)return;
        chilledUntil=Mathf.Max(chilledUntil,Time.time+duration);
        ShowCold();
    }
    void ShowCold(bool firstFreeze=false){
        if(frostVisual==null)frostVisual=gameObject.AddComponent<FrostStatusVisual>();
        frostVisual.Refresh(firstFreeze);
    }
    float FrostSpeed => IsChilled?1f-IceBalance.Slow:1f;
    internal Enemy rival;
    internal bool Maddened { get; private set; }
    internal void SetMadness(bool value)
    {
        Maddened=value;
        rival=null;
        if(appearance)appearance.Mad=value;
    }
    internal float RiftMass=>isBoss?9f:appearance&&appearance.Heavy?4.5f:combatType==CombatUnitType.Siege?3f:1f;
    bool strikingGuard;
    float quillUntil;
    internal bool QuillActive=>Time.time<quillUntil;
    internal void QuillSlow(){if(!isBoss&&!dead)quillUntil=Time.time+3f;}
    float AttackMultiplier=>isBoss?1f:Mathf.Max(.2f,(1-ShockAttack)*FrostSpeed*(QuillActive?.95f:1f));
    float MovementMultiplier => isBoss?1f:Mathf.Max(.2f,(QuillActive?.9f:1f)*VoidSummoner.Slow* (StormMage.InField(this)?.8f:1f)*FrostSpeed * (bleedRemaining > 0f ? 1f - bleedSlowFraction : 1f) * (1f-ShockMove) * (1f-Mathf.Clamp01(fireBurnSlow)));

    private StunIndicator stunIndicator;
    public Vector2 PiercingVelocity => dead || IsFrozen || stunRemaining > 0f || electroRemaining > 0f || attackingCastle ? Vector2.zero : actualVelocity;
    public void ApplyStun(float seconds)
    {
        if(isBoss)return;
        if (dead || seconds <= 0f) return;
        stunRemaining = Mathf.Max(stunRemaining, seconds);
        if (stunIndicator == null) stunIndicator = gameObject.AddComponent<StunIndicator>();
        stunIndicator.Show(stunRemaining, bleedRemaining > 0f);
    }
    private float bleedDamagePerSecond;
    private float bleedSlowFraction;
    private float bleedDisplayDuration;
    private Transform bleedingIcon;
    private SpriteRenderer bleedingIconRenderer;
    private const int BleedingFillSteps = 64;
    private static Sprite[] bleedingIconFrames;
    private int lastBleedingFrame = -1;

    [Header("Bleeding indicator")]
    [Tooltip("Ширина значка относительно полной ширины полоски HP.")]
    [Range(0.15f, 0.60f)] public float bleedingIconWidth = 0.30f;
    [Tooltip("Отступ от полоски HP (в долях ширины полоски HP).")]
    [Range(0f, 0.20f)] public float bleedingIconGap = 0.035f;

    [Header("Combat type balance")]
    [Tooltip("Apply the agreed odds for the selected CombatUnitType. Disable for individual prefab overrides.")]
    public bool useCombatTypeBalance = true;
    SpriteRenderer cachedSprite,castleArt;
    internal SpriteRenderer BodySprite=>cachedSprite?cachedSprite:(cachedSprite=GetComponent<SpriteRenderer>());
    void OnEnable(){quillUntil=0;strikingGuard=false;SetMadness(false);WallGap=float.PositiveInfinity;EnemyRoster.Add(this);}
    void OnDisable(){EnemyRoster.Remove(this);}
    void Awake() { ApplyCombatTypeBalance(); currentHealth=maxHealth; }
    void OnValidate() { ApplyCombatTypeBalance(); }
    void ApplyCombatTypeBalance()
    {
        dodgeChance=UniversalDodgeChance;
        if(!useCombatTypeBalance)return;
        switch(combatType)
        {
            case CombatUnitType.Ranged:
                critChance=.01f;blockChance=0f;break;
            case CombatUnitType.Siege:
                critChance=0f;blockChance=0f;break;
            default:
                critChance=.01f;blockChance=.25f;break;
        }
    }

    void Start()
    {
        castle = global::Castle.BattleCastle;

        CacheHealthBarVisuals();
        UpdateHealthBar();

        if (isBoss && waveSpawner != null)
            waveSpawner.UpdateBossHealth(currentHealth, maxHealth);
    }

    float entryEdge;
    bool entering;
    internal void EnterRoad(float edge){
        entering=true;entryEdge=edge;EnemyRoster.Remove(this);
    }
    internal float frailUntil;
    internal bool swallowed;
    internal void Sink(float depth){if(appearance)appearance.Depth=depth;}
    void Update()
    {
        if (dead)
            return;

        if(entering&&transform.position.x<=entryEdge){entering=false;EnemyRoster.Add(this);
#if UNITY_EDITOR
            if(isBoss) Debug.Log("Босс вошёл на дорогу #"+GetEntityId()+" HP "+currentHealth,this);
#endif
        }
        if(hpRegenPerSecond > 0f && currentHealth > 0f && currentHealth < maxHealth && Time.deltaTime > 0f){
            currentHealth=Mathf.Min(maxHealth,currentHealth+hpRegenPerSecond*Time.deltaTime);
            UpdateHealthBar();
        }
        UpdateBleeding();
        if (dead) return;
        bool stunned=IsFrozen || stunRemaining>0f || electroRemaining>0f;
        stunRemaining=Mathf.Max(0f,stunRemaining-Time.deltaTime);
        TickElectric();
        if (stunned)
        {
            actualVelocity=Vector2.zero;
            appearance?.Movement(false,0f,true);
            return;
        }

        if (castle == null)
            castle = global::Castle.BattleCastle;

        if (castle == null)
            return;

        if(Time.deltaTime<=0)return;
        if(VoidSummoner.Pulled(this)){
            actualVelocity=Vector2.zero;appearance?.Movement(false,0,true);return;
        }
        if(!entering && !isBoss && (!rival || rival.IsDead || !rival.isActiveAndEnabled || (!Maddened&&!rival.Maddened)))
            rival=VoidSummoner.FindRival(this);
        var guard=rival?null:ShadowMage.Defender(this);
        if(appearance){appearance.Mad=Maddened;appearance.LookRight=false;}
        if(guard==null)strikingGuard=false;
        if(rival||guard!=null){
            if(attackingCastle){attackingCastle=false;EnemyRoster.Changed();}
            var other=rival?new Vector2(rival.transform.position.x,rival.GroundFeetY):guard.pos;
            var separation=other-new Vector2(transform.position.x,GroundFeetY);
            if(appearance)appearance.LookRight=separation.x>0;
            float reach=(waveSpawner?waveSpawner.roadHeight:4)*(combatType==CombatUnitType.Melee?.145f:.52f);
            if(separation.sqrMagnitude>reach*reach){
                Vector2 chase=Vector2.ClampMagnitude(separation,Mathf.Min(Mathf.Max(.1f,moveSpeed)*MovementMultiplier*Time.deltaTime,separation.magnitude-reach*.87f));
                transform.position+=(Vector3)chase;actualVelocity=chase/Time.deltaTime;
                appearance?.Movement(true,chase.magnitude,false);
            }else{
                actualVelocity=Vector2.zero;appearance?.Movement(false,0,false);
                if(guard!=null&&!strikingGuard){
                    strikingGuard=true;
                    attackTimer=Mathf.Max(attackTimer,Mathf.Min(.29f,attackCooldown*.34f));
                }
                AttackCastle(rival,guard);
            }
            return;
        }
        if(!hasLaneTarget){laneTargetY=waveSpawner!=null?RoadDepth.Snap(waveSpawner,GroundFeetY):GroundFeetY;hasLaneTarget=true;}
        float targetY=LaneBodyY(laneTargetY);
        if(!attackingCastle&&waveSpawner!=null&&Time.time>=nextLaneCheck)
        {
            nextLaneCheck=Time.time+.22f;
            float depth=appearance!=null&&appearance.Ready?appearance.FootprintDepth:.20f;
            laneTargetY=RoadBlocker.Avoid(waveSpawner,transform.position.x,laneTargetY,depth,Mathf.Max(.8f,moveSpeed*.65f));
            targetY=LaneBodyY(laneTargetY);
        }

        float castleRightX = castle.transform.position.x;
        if(!castleArt)castleArt=castle.GetComponent<SpriteRenderer>();
        SpriteRenderer castleRenderer=castleArt;
        if (castleRenderer != null && castleRenderer.sprite != null)
            castleRightX = ForestKeep.Active?ForestKeep.ContactX(GroundFeetY,castleRightX):castleRenderer.bounds.max.x;

        float enemyHalfWidth = 0f;
        SpriteRenderer enemyRenderer = BodySprite;
        if (enemyRenderer != null && enemyRenderer.sprite != null)
            enemyHalfWidth = enemyRenderer.bounds.extents.x;

        if(appearance!=null && appearance.Ready && appearance.Heavy)
            enemyHalfWidth=appearance.WallReach;
        float stopX = castleRightX + enemyHalfWidth + Mathf.Max(0f, castleStopGap);
        bool wasAttacking=attackingCastle;
        attackingCastle = transform.position.x <= stopX;
        float dt=Time.deltaTime;
        Vector3 previous=transform.position;
        float speed=Mathf.Max(0f,moveSpeed*MovementMultiplier);
        float nextY=Mathf.MoveTowards(previous.y,targetY,speed*.75f*dt);
        if (attackingCastle!=wasAttacking) EnemyRoster.Changed();
        WallGap=0;
        if (!attackingCastle)
        {
            float nextX=Mathf.MoveTowards(previous.x,stopX,speed*dt);
            Vector2 step=Vector2.ClampMagnitude(new Vector2(nextX-previous.x,nextY-previous.y),speed*dt);
            transform.position=previous+(Vector3)step;
            WallGap=Mathf.Max(0f,previous.x+step.x-stopX);
            actualVelocity=dt>0f?step/dt:Vector2.zero;
            appearance?.Movement(step.sqrMagnitude>1e-8f,step.magnitude,false);
        }
        else
        {
            if(appearance!=null&&appearance.Ready&&!wasAttacking&&attackTimer<=0f)attackTimer=Mathf.Min(.16f,Mathf.Max(.02f,attackCooldown*.25f));
            transform.position=new Vector3(stopX,nextY,previous.z);
            actualVelocity=Vector2.zero;
            appearance?.Movement(false,0f,false);
            AttackCastle();
        }
    }

    void AttackCastle(Enemy opponent=null,AlliedSummon guard=null)
    {
        attackTimer -= Time.deltaTime * AttackMultiplier;
        float windupWindow=Mathf.Min(.34f,Mathf.Max(.02f,attackCooldown*.39f));
        appearance?.Windup(attackTimer>0f&&attackTimer<=windupWindow,1f-Mathf.Clamp01(attackTimer/windupWindow));

        if (attackTimer <= 0f)
        {
            appearance?.Strike(attackCooldown);
            float outgoingDamage = attackDamage;
            bool critical = combatType != CombatUnitType.Siege && Random.value < Mathf.Clamp01(critChance);
            if (critical)
                outgoingDamage *= Mathf.Max(1f, critMultiplier);

            bool missed = (combatType != CombatUnitType.Melee || guard is VoidSummoner.Shade) && Random.value < CombatFeedback.MissChance;
            if (missed)
                CombatFeedback.Show(this, CombatHitFlags.Miss);
            else
            {
                if(opponent){
                    float dealt=opponent.PrepareIncomingDamage(outgoingDamage,false,false,out CombatHitFlags outcome);
                    opponent.TakePreparedDamage(dealt,"Безумие",false,"Безумие",VoidSummoner.Title,hit:outcome);
                }else if(guard is VoidSummoner.Shade copy)
                    copy.Receive(outgoingDamage,transform.position.x,combatType!=CombatUnitType.Melee,GroundFeetY,magicVsVoidCopies);
                else if(guard!=null)guard.Hit(guard.Mitigate(outgoingDamage,magicVsVoidCopies),transform.position.x,combatType!=CombatUnitType.Melee,GroundFeetY);
                else castle.TakeDamage(outgoingDamage);
                if (critical && outgoingDamage > 0f && gameObject.activeInHierarchy)
                    CombatFeedback.Show(this, CombatHitFlags.Critical);
            }
            attackTimer = attackCooldown;
        }
    }


    public bool IsDead => dead;
    public bool IsBoss => isBoss;

    public float ExpectedHealth => Mathf.Max(0f, currentHealth - reservedIncomingDamage);

    public bool IsExpectedDead => dead || ExpectedHealth <= 0f;

    public void ReserveIncomingDamage(float amount)
    {
        if (dead)
            return;

        reservedIncomingDamage += Mathf.Max(0f, amount);
        if(amount>0f)EnemyRoster.Reserved(this);
    }

    public void ReleaseIncomingDamage(float amount)
    {
        reservedIncomingDamage = Mathf.Max(0f, reservedIncomingDamage - Mathf.Max(0f, amount));
        EnemyRoster.Changed();
    }

    public void TakeDamage(float damage)
    {
        float prepared = PrepareIncomingDamage(damage, false, false, out CombatHitFlags outcome);
        CombatFeedback.Show(this, outcome);
        TakePreparedDamage(prepared,hit:outcome);
    }

    [Range(0f,1f)] public float magicResistance;
    public float physicalArmor, magicArmor;
    internal static float ArmorFactor(float rating)=>rating>=0?100f/(100f+rating):1f-rating/(100f-rating);
    bool countedDefense;
    float PhysicalMultiplier => ArmorFactor(physicalArmor-(Time.time<frailUntil?ShadowMage.ArmorLoss:0f)-(goldMarked?5f:0f));
    float MagicMultiplier => (1f-Mathf.Clamp01(magicResistance))*ArmorFactor(magicArmor);

    internal void RecordAvoided(float raw,CombatHitFlags cause,bool magic,bool lightning=false)
    {
        if(dead||entering||raw<=0f)return;
        if(lightning&&StormMage.InField(this))raw*=3f;
        TrackDefense(raw*(magic?MagicMultiplier:PhysicalMultiplier),0f,magic,cause);
    }
    void TrackDefense(float raw,float reduced,bool magic,CombatHitFlags cause=CombatHitFlags.None)
    {
        float saved=Mathf.Min(currentHealth,raw)-Mathf.Min(currentHealth,reduced);
        if(saved>0f && WaveBattleStats.Defense(saved,magic,isBoss,!countedDefense,cause))
            countedDefense=true;
    }
    public float TakeMagic(float amount,string source=null,bool summoned=false,string effect=null,string owner=null,bool lightning=false)
    {
        if(entering||dead||amount<=0)return 0;
        if(lightning&&StormMage.InField(this)){amount*=3;ApplyStun(.1f);}
        float reduced=amount*MagicMultiplier;
        TrackDefense(amount,reduced,true);
        return TakePreparedDamage(reduced,source,summoned,effect,owner,true);
    }
    public float TakePreparedDamage(float damage, string statsSource = null, bool summoned = false, string statsEffect = null, string statsOwner = null,bool magical=false,CombatHitFlags hit=CombatHitFlags.None,bool ignoreArmor=false)
    {
        if (entering || dead || damage <= 0f) return 0f;

        if(!magical){
            float keep=(hit&CombatHitFlags.Block)!=0 ? 1f-Mathf.Clamp01(blockDamageReduction) : 1f;
            float raw=keep>0f ? damage/keep : damage;
            float factor=ignoreArmor ? 1f : PhysicalMultiplier;
            float full=raw*factor;
            damage*=factor;
            if(factor<1f)TrackDefense(raw,full,false);
            if(keep<1f)TrackDefense(full,damage,false,CombatHitFlags.Block);
        }
        float before = currentHealth;
        EnemyRoster.Changed();
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        float actualDamage = Mathf.Max(0f, before - currentHealth);
        WaveBattleStats.Damage(statsSource, summoned, actualDamage, statsEffect, statsOwner);
        if(actualDamage>0f&&(string.IsNullOrEmpty(statsEffect)||actualDamage>=maxHealth*.015f))
            appearance?.Hit();

        UpdateHealthBar();

        if (isBoss && waveSpawner != null)
            waveSpawner.UpdateBossHealth(currentHealth, maxHealth);

        if (currentHealth <= 0f)
            Die();
        return actualDamage;
    }

    public float PrepareIncomingDamage(float incomingDamage, bool ignoreDodge = false)
    {
        return PrepareIncomingDamage(incomingDamage, ignoreDodge, false, out _);
    }

    public float PrepareIncomingDamage(float incomingDamage, bool ignoreDodge, bool canMiss, out CombatHitFlags outcome,bool magic=false)
    {
        outcome = CombatHitFlags.None;
        float result = Mathf.Max(0f, incomingDamage);
        if (result <= 0f) return 0f;

        if (canMiss && Random.value < CombatFeedback.MissChance)
        {
            outcome = CombatHitFlags.Miss;
            RecordAvoided(result,outcome,magic,magic);
            return 0f;
        }

        if (!ignoreDodge && Random.value < UniversalDodgeChance)
        {
            outcome = CombatHitFlags.Dodge;
            RecordAvoided(result,outcome,magic,magic);
            return 0f;
        }

        if (!magic && combatType == CombatUnitType.Melee && Random.value < Mathf.Clamp01(blockChance))
        {
            result *= 1f - Mathf.Clamp01(blockDamageReduction);
            outcome = CombatHitFlags.Block;
        }
        return result;
    }

    private string bleedStatsSource;
    public void ApplyBleeding(float duration, float slowFraction, float maxHealthFractionPerProc, string statsSource = null)
    {
        if (dead || duration <= 0f) return;
        bleedRemaining += duration;
        bleedDisplayDuration = bleedRemaining;
        bleedSlowFraction = Mathf.Max(bleedSlowFraction, Mathf.Clamp01(slowFraction));
        float newDps = maxHealth * Mathf.Max(0f, maxHealthFractionPerProc) / duration;
        if (newDps >= bleedDamagePerSecond) bleedStatsSource = statsSource;
        bleedDamagePerSecond = Mathf.Max(bleedDamagePerSecond, newDps);
        UpdateBleedingIndicator();
    }

    void UpdateBleeding()
    {
        if (bleedRemaining <= 0f || dead) return;
        float dt = Mathf.Min(Time.deltaTime, bleedRemaining);
        bleedRemaining -= dt;
        if (bleedDamagePerSecond > 0f) TakePreparedDamage(bleedDamagePerSecond * dt, bleedStatsSource, false, "Кровотечение", bleedStatsSource);
        if (bleedRemaining <= 0f)
        {
            bleedRemaining = 0f;
            bleedDamagePerSecond = 0f;
            bleedSlowFraction = 0f;
            bleedDisplayDuration = 0f;
            if (bleedingIcon != null) bleedingIcon.gameObject.SetActive(false);
        }
    }


    void LateUpdate()
    {
        if (bleedRemaining > 0f && !dead)
            UpdateBleedingIndicator();
        if (stunIndicator != null) stunIndicator.Show(dead ? 0f : stunRemaining, bleedRemaining > 0f);
    }

    void UpdateBleedingIndicator()
    {
        if (dead || bleedRemaining <= 0f) return;
        if (bleedingIcon == null)
            CreateBleedingIndicator();

        float size=StatusHud.Small(StatusHud.LegacyWidth*bleedingIconWidth);
        bleedingIcon.gameObject.SetActive(true);
        StatusHud.Icon(bleedingIconRenderer,size,10);

        float remaining = Mathf.Clamp01(bleedRemaining / Mathf.Max(0.001f, bleedDisplayDuration));
        int frame = Mathf.Clamp(Mathf.CeilToInt(remaining * BleedingFillSteps), 0, BleedingFillSteps);
        if (lastBleedingFrame != frame)
        {
            bleedingIconRenderer.sprite = bleedingIconFrames[frame];
            lastBleedingFrame = frame;
        }
    }

    void CreateBleedingIndicator()
    {
        EnsureBleedingSprites();
        bleedingIcon = new GameObject("BleedingStatus").transform;
        bleedingIcon.SetParent(transform, false);
        bleedingIconRenderer = bleedingIcon.gameObject.AddComponent<SpriteRenderer>();
        bleedingIconRenderer.sprite = bleedingIconFrames[BleedingFillSteps];
        lastBleedingFrame = BleedingFillSteps;

        SpriteRenderer hp = healthBarFill != null ? healthBarFill.GetComponent<SpriteRenderer>() : null;
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        SpriteRenderer reference = hp != null ? hp : body;
        int order = Mathf.Max(40, reference != null ? reference.sortingOrder + 2 : 40);
        if (body != null) order = Mathf.Max(order, body.sortingOrder + 2);
        ConfigureBleedingRenderer(bleedingIconRenderer, reference, order);

    }

    static void ConfigureBleedingRenderer(SpriteRenderer renderer, SpriteRenderer reference, int order)
    {
        if (reference != null)
        {
            renderer.sortingLayerID = reference.sortingLayerID;
            Material material = reference.sharedMaterial;
            if (material != null && material.shader != null && material.shader.isSupported)
                renderer.sharedMaterial = material;
        }
        renderer.sortingOrder = order;
    }

    static void EnsureBleedingSprites()
    {
        if (bleedingIconFrames != null && bleedingIconFrames[BleedingFillSteps] != null)
            return;

        const int n = BleedingFillSteps;
        Color32[] pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n;
                float v = (y + 0.5f) / n;
                float dx = Mathf.Max(0f, Mathf.Abs(u - 0.5f) - 0.37f);
                float dy = Mathf.Max(0f, Mathf.Abs(v - 0.5f) - 0.37f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float coverage = Mathf.Clamp01((0.115f - distance) * n + 0.5f);
                if (coverage <= 0f) continue;
                bool rim = Mathf.Abs(u - 0.5f) > 0.441f ||
                           Mathf.Abs(v - 0.5f) > 0.441f || distance > 0.074f;
                Color32 color = rim ? new Color32(142, 24, 16, 255) : new Color32(35, 9, 8, 255);

                float ox = Mathf.Abs(u - 0.5f);
                float oy = v - 0.49f;
                float circle = Mathf.Sqrt(ox * ox + oy * oy) - 0.218f;
                float taper = Mathf.Min(0.22f, Mathf.Max(0f, (0.89f - v) * 0.73f));
                float tip = Mathf.Max(ox - taper, Mathf.Max(0.49f - v, v - 0.89f));
                float drop = Mathf.Min(circle, tip);
                float dropAlpha = Mathf.Clamp01(0.5f - drop * n);
                Color32 red = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Lerp(170f, 250f, Mathf.Clamp01(v))),
                    (byte)Mathf.RoundToInt(Mathf.Lerp(4f, 36f, Mathf.Clamp01(v))),
                    12, 255);
                Color c = Color.Lerp((Color)color, (Color)red, dropAlpha);
                c.a = coverage;
                pixels[y * n + x] = c;
            }
        }

        const int columns = 9;
        const int stride = n + 2;
        int rows = (BleedingFillSteps + 1 + columns - 1) / columns;
        int atlasWidth = columns * stride;
        int atlasHeight = rows * stride;
        Color32[] atlasPixels = new Color32[atlasWidth * atlasHeight];
        for (int frame = 0; frame <= BleedingFillSteps; frame++)
        {
            int startX = (frame % columns) * stride + 1;
            int startY = (frame / columns) * stride + 1;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    Color32 color = pixels[y * n + x];
                    if (y >= frame)
                    {
                        byte gray = (byte)Mathf.RoundToInt(color.r * 0.40f +
                            color.g * 0.45f + color.b * 0.15f);
                        color = new Color32(gray, gray, gray, color.a);
                    }
                    atlasPixels[(startY + y) * atlasWidth + startX + x] = color;
                }
            }
        }

        Texture2D atlas = new Texture2D(atlasWidth, atlasHeight, TextureFormat.RGBA32, false);
        atlas.name = "BleedingRedToGray";
        atlas.wrapMode = TextureWrapMode.Clamp;
        atlas.filterMode = FilterMode.Bilinear;
        atlas.SetPixels32(atlasPixels);
        atlas.Apply(false, true);

        bleedingIconFrames = new Sprite[BleedingFillSteps + 1];
        for (int frame = 0; frame <= BleedingFillSteps; frame++)
        {
            int startX = (frame % columns) * stride + 1;
            int startY = (frame / columns) * stride + 1;
            bleedingIconFrames[frame] = Sprite.Create(atlas, new Rect(startX, startY, n, n),
                new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            bleedingIconFrames[frame].name = "BleedingFill_" + frame;
        }
    }

    void CacheHealthBarVisuals()
    {
        healthBarVisualObjects.Clear();
        if (healthBarFill == null) return;

        void Add(GameObject go)
        {
            if (go != null && go != gameObject && !healthBarVisualObjects.Contains(go))
                healthBarVisualObjects.Add(go);
        }

        Transform parent = healthBarFill.parent;
        if (parent != null && parent != transform)
        {
            healthBarRoot = parent.gameObject;
            Add(healthBarRoot);
            return;
        }

        Add(healthBarFill.gameObject);
        foreach (Transform child in transform)
        {
            if (child == healthBarFill) continue;
            string n = child.name.ToLowerInvariant();
            if (n.Contains("health") || n.Contains("hpbar") || n.Contains("hp_bar") ||
                n.Contains("healthbar") || n.Contains("health_bar") || n.Contains("barbackground") ||
                n.Contains("bar_background"))
                Add(child.gameObject);
        }

        foreach (Transform child in transform)
        {
            string n = child.name.ToLowerInvariant();
            if (n.Contains("background") || n == "bg" || n.Contains("hp bg") || n.Contains("health bg"))
                Add(child.gameObject);
        }
    }

    void HideOriginalHealthBar()
    {
        if(oldHealthBarHidden)return;
        if(healthBarVisualObjects.Count==0)CacheHealthBarVisuals();
        foreach(var go in healthBarVisualObjects)if(go!=null)go.SetActive(false);
        oldHealthBarHidden=true;
    }
    void SetHealthBarVisible(bool visible)
    {
        HideOriginalHealthBar();
        if(!visible&&statusHud!=null)statusHud.Hide();
    }

    void UpdateHealthBar()
    {
        if(maxHealth<=0f)return;
        HideOriginalHealthBar();
        float fraction=Mathf.Clamp01(currentHealth/maxHealth);
        bool show=currentHealth>0f&&currentHealth<maxHealth-.0001f;
        if(show||statusHud!=null)StatusHud.SetHealth(fraction,show);
    }

    static readonly int[] bossHp = {500,1100,1800,2600,3500,4500,5600,6800,8100};
    double exactGold, exactXp;
    float hpRegenPerSecond;
    internal float BaseRegen=>hpRegenPerSecond;
    public static float BossAttackAt(int wave)
    {
        int tier=Mathf.Max(0,wave-10)/10;
        return 30f*(1f+.11f*tier);
    }

    public void ApplyBalance(int wave, EnemyAppearance kind, bool boss)
    {
        int n = Mathf.Max(0,wave-10);
        int tier = n/10;
        bool fast = kind == EnemyAppearance.Fast;
        bool tank = kind == EnemyAppearance.Tank;
        float tankHp = 300f + 1.6f*n;
        maxHealth = boss ? (tier < bossHp.Length ? bossHp[tier] : 30f*tankHp)
                         : tank ? tankHp : fast ? 60f + .6f*n : 100f+n;
        attackDamage = boss ? BossAttackAt(wave) : (tank ? 10f : fast ? 2f : 5f)*(1f+.10f*tier);
        goldReward = boss ? 100 : tank ? 15 : fast ? 5 : 8;
        experienceReward = boss ? 20f : tank ? 3f : fast ? .5f : 1f;
        exactGold = goldReward*(1d+.05d*tier);
        exactXp = experienceReward*(1d+.001d*tier);
        int completedBlocks = Mathf.Max(0,wave-1)/50;
        countedDefense=false;
        magicResistance = wave <= 10 ? 0f : Mathf.Min(100,2+completedBlocks)/100f;
        physicalArmor = wave <= 10 ? 0f : 1f + completedBlocks;
        hpRegenPerSecond = boss ? 0f : .25f*(1+completedBlocks);
        isBoss = boss;
        currentHealth = maxHealth;
        UpdateHealthBar();
    }

    public void SetLaneTarget(float targetY)
    {
        laneTargetY = RoadDepth.Snap(waveSpawner,targetY);
        hasLaneTarget = true;
    }

    public void SetWaveSpawner(WaveSpawner spawner)
    {
        waveSpawner = spawner;
    }

    void Die()
    {
        if (dead)
            return;

        dead = true;
        if(TryGetComponent<CombatFeedback>(out var feedback))feedback.ReleaseIndicators();
        if(frostVisual!=null)frostVisual.ClearOnDeath();
        WaveBattleStats.Kill();
        if (bleedingIcon != null) bleedingIcon.gameObject.SetActive(false);

        int actualGold=0,actualXp=0;
        var progress=PlayerProgress.Instance;
        if (progress != null)
        {
            actualGold=progress.CollectReward(exactGold>0 ? exactGold : goldReward,true,goldMarked,out int goldWithoutMark);
            actualXp=progress.CollectReward(exactXp>0 ? exactXp : experienceReward,false,xpMarked,out int xpWithoutMark);
            long goldBefore=progress.gold;
            progress.AddGold(actualGold);
            progress.AddExperience(actualXp);
            long goldAdded=progress.gold-goldBefore;
            WaveBattleStats.SupportActiveReward(
                System.Math.Max(0L,goldAdded-goldWithoutMark),
                System.Math.Max(0,actualXp-xpWithoutMark));
        }

        if(isBoss) Debug.Log(
            (isBoss ? "Босс убит #"+GetEntityId() : "Враг убит") +
            " | Золото: " + actualGold +
            " | Опыт: " + actualXp
        );

        if (waveSpawner != null)
            waveSpawner.EnemyDied(this);

        bool last=waveSpawner&&waveSpawner.Finishing;
        if(last||!swallowed)KeepAudio.Orc(last);
        if(appearance!=null&&appearance.Ready)
        {
            SetHealthBarVisible(false);
            foreach(var collider in GetComponentsInChildren<Collider2D>())collider.enabled=false;
            if(last){appearance.Depth=0;appearance.Death(true);}else if(swallowed)appearance.Depth=1;else appearance.Death();
            Destroy(gameObject,last?3.2f:.30f);
        }
        else if(last)StartCoroutine(FallbackFall());
        else Destroy(gameObject);
    }
    System.Collections.IEnumerator FallbackFall(){
        SetHealthBarVisible(false);
        foreach(var c in GetComponentsInChildren<Collider2D>())c.enabled=false;
        var sr=GetComponent<SpriteRenderer>();
        if(sr){
            var pivot=sr.bounds.center-Vector3.up*sr.bounds.extents.y;
            float angle=0;
            for(float t=0;t<1.45f;t+=Time.deltaTime){
                float next=Mathf.SmoothStep(0,-85,t/.52f);
                transform.RotateAround(pivot,Vector3.forward,next-angle);angle=next;
                sr.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,(t-.96f)/.48f));
                yield return null;
            }
        }
        Destroy(gameObject);
    }
}

internal static class SpellContact
{
    static Vector2 Gap(Enemy e,Vector2 center)
    {
        var b=e.DisplayBounds;
        float dx=Mathf.Max(0f,Mathf.Max(b.min.x-center.x,center.x-b.max.x));
        float dy=Mathf.Max(0f,Mathf.Abs(e.GroundFeetY-center.y)-e.SpellHalfDepth);
        return new Vector2(dx,dy);
    }
    internal static bool Ellipse(Enemy e,Vector2 center,Vector2 radius)
        => IceMageCombat.Inside(Gap(e,center),Vector2.zero,radius);
    internal static bool Box(Enemy e,Rect box)
    {
        var d=Gap(e,box.center);
        return d.x<=box.width*.5f+.00001f && d.y<=box.height*.5f+.00001f;
    }
}
