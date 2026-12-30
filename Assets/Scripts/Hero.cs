using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class Hero : MonoBehaviour
{
    [Header("Hero")]
    public string heroName = "Bow Master";
    [Tooltip("Только значки обычной карточки. Auto определяет их по текущей форме.")]
    public HeroClassTag cardClasses;

    [Header("Combat - balance in Inspector")]
    public CombatUnitType combatType = CombatUnitType.Ranged;
    public float damage = 25f;
    [Tooltip("Полный интервал между атаками в секундах.")]
    public float attackCooldown = 1.5f;
    [Tooltip("Скорость снаряда именно этого героя.")]
    public float projectileSpeed = 8f;

    [Header("Critical hit")]
    [Range(0f, 1f)] public float critChance = 0.01f;
    [Min(1f)] public float critMultiplier = 2f;

    [HideInInspector] public bool evolution1Purchased = false;
    [HideInInspector] public bool evolution2Purchased = false;
    [HideInInspector] public int activeEvolution = 0; 
    [HideInInspector] public float bossDamageMultiplier = 1f;
    [HideInInspector] public bool ultimateUnlocked = false;
    [HideInInspector] public float ultimateAttackSpeedBonus = 1.5f;
    [HideInInspector] public float ultimateDamageBonus = 1.5f;
    [Header("Evolution I Visuals (Bow Master)")]
    [Tooltip("Ready sprite used after Evolution I is purchased.")]
    public Sprite evolution1ReadySprite;
    [Tooltip("Aim/draw sprite used after Evolution I is purchased.")]
    public Sprite evolution1AimSprite;
    [Tooltip("Release sprite used after Evolution I is purchased.")]
    public Sprite evolution1ReleaseSprite;

    [Header("Evolution II Physical Visuals (Bow Master)")]
    public Sprite evolution2ReadySprite;
    public Sprite evolution2AimSprite;
    [Tooltip("Golden Physical Evolution II arrow prefab. Assign after creating its glow/trail version.")]
    public GameObject evolution2ProjectilePrefab;

    [Header("Victoria Evolution Visuals")]
    public Sprite victoriaRedEvolution1ReadySprite;
    public Sprite victoriaRedEvolution1AimSprite;
    public Sprite victoriaRedEvolution2ReadySprite;
    public Sprite victoriaRedEvolution2AimSprite;
    public Sprite victoriaBlueEvolution1ReadySprite;
    public Sprite victoriaBlueEvolution1AimSprite;
    public Sprite victoriaBlueEvolution2ReadySprite;
    public Sprite victoriaBlueEvolution2AimSprite;
    public GameObject victoriaRedEvolution1ProjectilePrefab;
    public GameObject victoriaRedEvolution2ProjectilePrefab;
    public GameObject victoriaBlueEvolution1ProjectilePrefab;
    public GameObject victoriaBlueEvolution2ProjectilePrefab;
    [HideInInspector] public bool victoriaRedEvolution1Purchased;
    [HideInInspector] public bool victoriaRedEvolution2Purchased;
    [HideInInspector] public bool victoriaBlueEvolution1Purchased;
    [HideInInspector] public bool victoriaBlueEvolution2Purchased;
    [HideInInspector] public int victoriaActiveEvolution; 
    [Header("Crossbowman Evolutions")]
    public Sprite crossbowReady1, crossbowAim1, crossbowCard1;
    public Sprite crossbowReady2, crossbowAim2, crossbowCard2, crossbowBolt2;
    public Material crossbowTrailMaterial;
    [Range(2f, 25f)] public float crossbowSpreadAngle = 8f;
    [HideInInspector] public bool crossbowEvolution1Purchased, crossbowEvolution2Purchased;
    [HideInInspector] public int crossbowActiveEvolution;
    [HideInInspector] public bool fireMagic1Purchased, fireMagic2Purchased, firePhysical1Purchased, firePhysical2Purchased;
    [HideInInspector] public int fireActiveEvolution;
    public Sprite fireMagicReady1, fireMagicAim1, fireMagicReady2, fireMagicAim2;
    public Sprite firePhysicalReady1, firePhysicalAim1, firePhysicalReady2, firePhysicalAim2;
    public bool FirePhysicalConfigured => firePhysicalReady1!=null&&firePhysicalAim1!=null&&firePhysicalReady2!=null&&firePhysicalAim2!=null;
    public bool IsFirePhysical => IsFireMage&&fireActiveEvolution>=3;

    public bool FireEvolutionConfigured => fireMagicReady1!=null && fireMagicAim1!=null && fireMagicReady2!=null && fireMagicAim2!=null;
    public void SetFireActiveEvolution(int stage)
    {
        if (!IsFireMage) return;
        if(stage<0||stage>4||(stage==1&&!fireMagic1Purchased)||(stage==2&&!fireMagic2Purchased)||
            (stage==3&&(!firePhysical1Purchased||firePhysicalReady1==null||firePhysicalAim1==null))||
            (stage==4&&(!firePhysical2Purchased||firePhysicalReady2==null||firePhysicalAim2==null)))stage=0;
        if (baseReadySprite==null) baseReadySprite=readySprite;
        if (baseAimSprite==null) baseAimSprite=aimSprite;
        if (baseReleaseSprite==null) baseReleaseSprite=releaseSprite;
        if(fireActiveEvolution!=stage) FireMagic?.ResetCombat();
        fireActiveEvolution=stage;
        readySprite=stage==4?firePhysicalReady2:stage==3?firePhysicalReady1:stage==2&&fireMagicReady2!=null?fireMagicReady2:stage==1&&fireMagicReady1!=null?fireMagicReady1:baseReadySprite;
        aimSprite=stage==4?firePhysicalAim2:stage==3?firePhysicalAim1:stage==2&&fireMagicAim2!=null?fireMagicAim2:stage==1&&fireMagicAim1!=null?fireMagicAim1:baseAimSprite;
        releaseSprite=stage>0?aimSprite:baseReleaseSprite;
        RefreshCurrentSprite();
    }
    public static string EnglishName(string id){
        switch(id){
            case IceMageSetup.Name: return "Ice Mage";
            case StormMage.Name: return "Electric Mage";
            case ShadowMage.Title: return "Shadow";
            case Necromancer.Title: return "Necromancer";
            case BeastMaster.Title: return "Beast Master";
            default: return id;
        }
    }
    public bool IsFireMage => heroName == "Fire Mage";
    public bool IsSupport => heroName=="Treasurer"||heroName=="Lorekeeper";
    SupportHero cachedSupport;
    public SupportHero Support => cachedSupport?cachedSupport:(cachedSupport=GetComponent<SupportHero>());
    public bool IsBeast=>heroName==BeastMaster.Title;
    public BeastMaster Pack=>GetComponent<BeastMaster>();
    public bool IsShadeCaster=>heroName==ShadowMage.Title;
    public bool IsNecro=>heroName==Necromancer.Title;
    ShadowMage shadeCaster;
    Necromancer necro;
    public ShadowMage ShadeCaster=>shadeCaster?shadeCaster:(shadeCaster=GetComponent<ShadowMage>());
    public Necromancer Necro=>necro?necro:(necro=GetComponent<Necromancer>());
    public bool IsVoid=>heroName==VoidSummoner.Title;
    VoidSummoner summoner;
    public VoidSummoner VoidUnit=>summoner?summoner:(summoner=GetComponent<VoidSummoner>());
    internal Vector3 Palm(Vector2 uv)=>motion!=null&&!motionUnavailable?motion.Palm(uv):firePoint.position;
    public bool IsStorm=>heroName==StormMage.Name;
    public bool lightningAligned;
    public bool IsLightning=>IsStorm||IsThunder||lightningAligned;
    StormMage storm;
    public StormMage Storm=>storm?storm:(storm=GetComponent<StormMage>());
    public bool IsIceMage => heroName == IceMageSetup.Name;
    IceMageCombat cachedIce;
    public IceMageCombat Ice => cachedIce?cachedIce:(cachedIce=GetComponent<IceMageCombat>());
    [Tooltip("Урон по замороженным и охлаждённым целям усиливает установленный Криомант.")]
    public bool frostAligned;
    public bool UsesEmeraldPurchase => false;
    FireMageCombat cachedFireMagic;
    public FireMageCombat FireMagic => cachedFireMagic?cachedFireMagic:(cachedFireMagic=GetComponent<FireMageCombat>());
    public bool IsCrossbowman => heroName == "Crossbowman";
    public bool IsPiercing => IsCrossbowman && (crossbowActiveEvolution == 1 || crossbowActiveEvolution == 2);
    public bool IsThunder => IsCrossbowman && crossbowActiveEvolution >= 3;
    public Sprite crossbowThunderReady1, crossbowThunderAim1, crossbowThunderCard1;
    public Sprite crossbowThunderReady2, crossbowThunderAim2, crossbowThunderCard2, crossbowThunderBolt;
    public Sprite crossbowCloneReady, crossbowCloneAim, crossbowCloneBolt;
    [HideInInspector] public bool crossbowThunder1Purchased, crossbowThunder2Purchased;
    public bool ThunderConfigured => crossbowThunderReady1 && crossbowThunderAim1 && crossbowThunderCard1 && crossbowThunderReady2 && crossbowThunderAim2 && crossbowThunderCard2 && crossbowThunderBolt && crossbowCloneReady && crossbowCloneAim && crossbowCloneBolt;
    [Tooltip("0 = без ограничения, выбираются две ближайшие живые цели.")] public float thunderChainRadius = 0f;
    public float thunderCloneGap = 0.35f;
    public float thunderCloneGlow = 0.75f;
    public float thunderBoltGlow = 0.32f;
    public float thunderCloneBoltGlow = 0.75f;
    ThunderCombat thunderCombat;
    ThunderCombat ThunderRuntime => thunderCombat != null ? thunderCombat : (thunderCombat = gameObject.GetComponent<ThunderCombat>() ?? gameObject.AddComponent<ThunderCombat>());
    public bool ThunderOverloaded => thunderCombat != null && thunderCombat.Overloaded;
    public bool CrossbowConfigured => crossbowReady1 != null && crossbowAim1 != null && crossbowCard1 != null && crossbowReady2 != null && crossbowAim2 != null && crossbowCard2 != null && crossbowBolt2 != null;
    private GameObject baseProjectilePrefab;
    private Sprite baseReadySprite, baseAimSprite, baseReleaseSprite;
    public Sprite BaseReady => baseReadySprite != null ? baseReadySprite : readySprite;

    [HideInInspector] public float ultimateDuration = 3f;
    [HideInInspector] public float ultimateCooldown = 10f;
    private bool ultimateActive;
    private Coroutine ultimateRoutine;
    private float ultimateCooldownRemaining;
    private Coroutine ultimateVisualRoutine;
    private Color ultimateOriginalColor = Color.white;
    private Vector3 ultimateOriginalScale;
    private bool ultimateVisualCaptured;
    private float ultimateBaseDamage;
    private float ultimateBaseAttackCooldown;
    private GameObject ultimateBarRoot;
    private RectTransform ultimateBarRect;
    private Image ultimateBarFill;
    private Canvas ultimateBarCanvas;
    private Vector2 ultimateBarLocalOffset;
    private bool ultimateBarOffsetCaptured;
    private bool missingProjectileReported;

    public GameObject projectilePrefab;
    public Transform firePoint;

    [Header("Attack animation (optional)")]
    [Tooltip("Обычное состояние героя.")]
    public Sprite readySprite;
    [Tooltip("Натянутый лук со стрелой.")]
    public Sprite aimSprite;
    [Tooltip("Состояние сразу после выстрела, уже без стрелы.")]
    public Sprite releaseSprite;
    [Tooltip("Сколько длится подготовка/натяжение перед появлением Projectile.")]
    public float drawTime = 0.30f;
    [Tooltip("Сколько показывать состояние после выстрела.")]
    public float releaseTime = 0.10f;

    public const int GlobalMaxHeroLevel = 300;
    [Header("Upgrade 1-300")]
    public int heroLevel = 0;
    [System.NonSerialized] internal bool levelLoaded37;
    public int maxHeroLevel = GlobalMaxHeroLevel;
    public float damagePerLevel = 1f;
    public int firstUpgradeCost = 20;
    public int upgradeCostIncrease = 10;

    [Header("State")]
    public int purchasePrice = 100;
    public const int MageGold=1500, SupportGold=1000, SummonerGold=3000, RiftGold=5000;
    public int BuyPrice => IsFireMage||IsIceMage||IsStorm ? MageGold :
                           IsShadeCaster ? ShadowMage.Gold : IsVoid ? RiftGold :
                           IsNecro||IsBeast ? SummonerGold :
                           IsSupport ? SupportGold : purchasePrice;
    public bool isPurchased = true;
    public bool isInstalled = true;
    [Tooltip("0 = не установлен, 1-12 = номер слота на замке")]
    public int installedSlot = 1;

    private float attackTimer;
    private Enemy currentTarget;
    private bool hasShotAtCurrentTarget;
    private bool isAttacking;
    HeroMotion motion;
    bool motionUnavailable,shadowBound;
    bool SustainedAim => aimSprite && (IsVictoria || IsCrossbowman || IsBowMaster());
    void PoseHero()
    {
        if(!Application.isPlaying)return;
        if(!ForestKeep.Active||!isPurchased||!isInstalled||!spriteRenderer||!spriteRenderer.enabled||!spriteRenderer.sprite)
        {motion?.Hide();return;}
        var game=GameStateManager.Instance;
        bool holding=game && game.currentState==GameStateManager.GameState.Battle && SustainedAim;
        if(holding && spriteRenderer.sprite!=aimSprite)spriteRenderer.sprite=aimSprite;
        else if(game && game.currentState==GameStateManager.GameState.Menu && SustainedAim &&
                readySprite && spriteRenderer.sprite!=readySprite)spriteRenderer.sprite=readySprite;
        if(motionUnavailable)return;
        try
        {
            if(motion==null)motion=new HeroMotion(this,spriteRenderer);
            if(!shadowBound){CastleWorld.Bind(spriteRenderer,CastleWorld.Kind.Hero);shadowBound=true;}
            motion.Tick(isAttacking);
        }
        catch(System.Exception ex)
        {
            motionUnavailable=true;
            motion?.Dispose();motion=null;
            spriteRenderer.forceRenderingOff=false;
            Debug.LogWarning("Test08 · "+heroName+" — сохранена исходная поза. "+ex.Message,this);
        }
    }
    internal void PlayCastPose(int style=0){motion?.Cast(style);}
    public void PreviewIdleGesture(){motion?.Preview();}
    internal static int RosterRevision {get;private set;}
    void OnDisable(){RosterRevision++;motion?.Hide();}
    void OnDestroy(){motion?.Dispose();motion=null;}

    private SpriteRenderer spriteRenderer;

    public int CurrentUpgradeCost=>PriceAt(heroLevel);
    static readonly int[] steps37={
        10,100,200,400,500,1000,1150,1200,1250,1300,
        1550,1800,2050,2300,2550,2800,3050,3300,3550,3800,
        4300,4800,5300,5800,6300,6800,7300,7800,8300,8800
    };
    internal static int Price37(int target,int cap)
    {
        if(target<1||target>cap)return 0;
        if(cap==SupportHero.Cap)return SupportHero.PriceToReach(target);
        if(cap==100){
            if(target<=10)return 50*target;
            if(target<=20)return 500+500*(target-10);
            if(target<=50)return 5500+2000*(target-20);
            return 65500+5000*(target-50);
        }
        int price=0;
        for(int i=0;target>0 && i<steps37.Length;i++,target-=10)
            price+=Mathf.Min(10,target)*steps37[i];
        return price;
    }
    public int PriceAt(int current)
    {
        if(current<0||current>=maxHeroLevel)return 0;
        return SupportHero.Discount(Price37(current+1,maxHeroLevel));
    }
    public bool IsMaxLevel => heroLevel >= maxHeroLevel;

    private bool IsVictoria => heroName == "Victoria";
    private float VictoriaAttackSpeedMultiplier => IsVictoria && victoriaActiveEvolution != 0 ? 2.5f : 1f; 
    public float AdditiveDamageBonusPercent => IsIceMage && Ice!=null ? Ice.Stats.AttackBonus : IsFirePhysical ? FireMageCombat.PhysicalDamageBonus : IsVictoria && victoriaActiveEvolution != 0 ? 1f : 0f;

    public float EffectiveAttackCooldown
    {
        get
        {
            float value = attackCooldown / VictoriaAttackSpeedMultiplier / (IsPiercing ? 2f : IsThunder ? (1f + 0.5f + (ThunderOverloaded ? 1f : 0f)) : 1f);
            if(IsStorm && Storm)value/=1f+Storm.SpeedBonus;
            if(IsIceMage && Ice!=null)value/=1f+Ice.Stats.SpeedBonus;
            if(IsFirePhysical)value/=1f+FireMageCombat.PhysicalAttackSpeedBonus;

            if (ultimateActive) value /= (1f + Mathf.Max(0f, ultimateAttackSpeedBonus));
            return Mathf.Max(0.01f, value);
        }
    }

    public float DisplayDamage => EffectiveDamage+(IsThunder&&crossbowActiveEvolution==4?ThunderCombat.ArcBonus(heroLevel):0f);
    public float EffectiveDamage
    {
        get
        {
            float value = damage * (1f + Mathf.Max(0f, AdditiveDamageBonusPercent));

            if (ultimateActive) value *= 1f + Mathf.Max(0f, ultimateDamageBonus);
            return value;
        }
    }

    public float EffectiveCritChance => Mathf.Clamp01(critChance + (IsVictoria && victoriaActiveEvolution == 2 ? 0.05f : 0f));
    public bool VictoriaNeverMisses => IsVictoria && (victoriaActiveEvolution == 3 || victoriaActiveEvolution == 4);

    public void ApplyArcherBalance()
    {
        if (!IsBowMaster() && !IsVictoria && !IsCrossbowman) return;
        damagePerLevel = 1f;
        damage = (IsVictoria ? 15f : IsCrossbowman ? 10f : 50f) + Mathf.Max(0,heroLevel)*damagePerLevel;
    }

    void Awake()
    {
        if(Application.isPlaying && !levelLoaded37)heroLevel=0; 
        ApplyArcherBalance();
        maxHeroLevel = IsSupport?SupportHero.Cap:IsShadeCaster?ShadowMage.Cap:IsVoid?100:GlobalMaxHeroLevel;
        if (baseProjectilePrefab == null) baseProjectilePrefab = projectilePrefab;
        if (baseReadySprite == null) baseReadySprite = readySprite;
        if (baseAimSprite == null) baseAimSprite = aimSprite;
        if (baseReleaseSprite == null) baseReleaseSprite = releaseSprite;
        ApplyReadySpriteInEditor();
    }

    void OnEnable()
    {
        RosterRevision++;
        ApplyReadySpriteInEditor();
    }

    void OnValidate()
    {
        maxHeroLevel = IsSupport?SupportHero.Cap:IsShadeCaster?ShadowMage.Cap:IsVoid?100:GlobalMaxHeroLevel;
        ApplyReadySpriteInEditor();
    }

    void ApplyReadySpriteInEditor()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        bool shouldBeVisible = isPurchased && isInstalled;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = shouldBeVisible;
            if (readySprite != null && (!Application.isPlaying || !isAttacking))
                spriteRenderer.sprite = readySprite;
        }

        Collider2D[] colliders = GetComponents<Collider2D>();
        foreach (Collider2D col in colliders)
            if (col != null) col.enabled = Application.isPlaying && shouldBeVisible;
    }

    void Update()
    {
        if(SpellAim.Busy)return;
        if (!Application.isPlaying)
        {
            ApplyReadySpriteInEditor();
            return;
        }

        if(IsSupport||IsVoid||IsNecro||IsShadeCaster||IsBeast)return;
        attackTimer -= Time.deltaTime;
        UpdateUltimateRuntime();
        if (GameStateManager.Instance != null && GameStateManager.Instance.currentState != GameStateManager.GameState.Battle) return;

        if (!isPurchased || !isInstalled || isAttacking)
            return;
        if (attackTimer > 0f)
            return;

        if (DefendsGate) currentTarget=EnemyRoster.Defend();
        else if (currentTarget == null || currentTarget.IsDead)
            SelectRandomTarget(false);

        if (!IsPiercing && currentTarget != null && hasShotAtCurrentTarget && currentTarget.IsExpectedDead)
            SelectRandomTarget(true);

        if (currentTarget == null)
            return;

        StartCoroutine(AttackRoutine(currentTarget));
        attackTimer = Mathf.Max(0.01f, EffectiveAttackCooldown);
    }

    IEnumerator AttackRoutine(Enemy target)
    {
        isAttacking = true;

        bool hold=ForestKeep.Active && GameStateManager.Instance && SustainedAim;
        if (spriteRenderer != null && aimSprite != null && spriteRenderer.sprite!=aimSprite)
            spriteRenderer.sprite = aimSprite;

        float totalCadence = Mathf.Max(0.01f, EffectiveAttackCooldown);
        float effectiveDrawTime = Mathf.Min(Mathf.Max(0f, drawTime), totalCadence * 0.60f);
        float remainingForRelease = Mathf.Max(0f, totalCadence - effectiveDrawTime);
        float effectiveReleaseTime = Mathf.Min(Mathf.Max(0f, releaseTime), remainingForRelease);

        if (effectiveDrawTime > 0f)
            yield return new WaitForSeconds(effectiveDrawTime);

        if(DefendsGate)
        {
            target=currentTarget=EnemyRoster.Defend();
            if(!target)attackTimer=0;
        }
        else if (target == null || target.IsDead || (!IsPiercing && hasShotAtCurrentTarget && target.IsExpectedDead))
        {
            SelectRandomTarget(!IsPiercing);
            target = currentTarget;
        }

        if (target != null && !target.IsDead)
        {
            motion?.Shoot();
            Shoot(target);
            currentTarget = target;
            hasShotAtCurrentTarget = true;
        }

        if (!hold && spriteRenderer != null && releaseSprite != null)
            spriteRenderer.sprite = releaseSprite;

        if (effectiveReleaseTime > 0f)
            yield return new WaitForSeconds(effectiveReleaseTime);

        if (!hold && spriteRenderer != null && readySprite != null)
            spriteRenderer.sprite = readySprite;

        isAttacking = false;
    }

    bool DefendsGate => !IsPiercing && !IsThunder && !(IsFireMage && fireActiveEvolution==4)
        && !(IsIceMage && TryGetComponent<IceMageCombat>(out var mage) && mage.Stage==4);
    void SelectRandomTarget(bool avoidExpectedDead)
    {
        currentTarget=EnemyRoster.Pick(avoidExpectedDead);
        hasShotAtCurrentTarget=false;
    }

    void Shoot(Enemy target)
    {
        if (target == null) return;
        if(!IsThunder&&(IsStorm||IsIceMage||IsFireMage||IsPiercing||IsCrossbowman))KeepAudio.Play(IsStorm?"zap":IsIceMage?"ice":IsFireMage?"fire":IsPiercing?"pierce":"bolt");
        if(IsStorm){Storm?.Fire(target);return;}
        if (IsIceMage) { Ice?.Fire(target); return; }
        if (IsFireMage) { FireMagic?.Fire(target); return; }
        GameObject shotPrefab = projectilePrefab;
        if (shotPrefab == null || firePoint == null)
        {
            if (!missingProjectileReported)
            {
                Debug.LogWarning(heroName + ": assign Projectile Prefab and Fire Point in the Hero Inspector.", this);
                missingProjectileReported = true;
            }
            return;
        }

        if (IsThunder) { ThunderRuntime.Fire(firePoint.position, target, false); return; }
        if (IsPiercing)
        {
            bool upgraded = crossbowActiveEvolution == 2;
            Projectile baseline = shotPrefab.GetComponent<Projectile>();
            float actualSpeed = projectileSpeed * (baseline != null ? Mathf.Max(0.01f, baseline.flightSpeedMultiplier) : 1f);
            Vector2 origin = firePoint.position;
            float aim = PiercingCombat.ChooseAngle(origin, actualSpeed, upgraded ? crossbowSpreadAngle : 0f);
            int count = upgraded ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                float angle = aim + (upgraded ? (i - 1) * crossbowSpreadAngle : 0f);
                Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                GameObject bolt = Projectile.Rent(shotPrefab,firePoint.position,Quaternion.identity,upgraded?2:1);
                if (!bolt.activeSelf) bolt.SetActive(true);
                Projectile flight = bolt.GetComponent<Projectile>();
                if (flight == null) flight = bolt.AddComponent<Projectile>();
                float boltDamage = RollAttackDamage(out bool boltCritical);
                flight.SetPiercing(direction, boltDamage, actualSpeed, upgraded, crossbowBolt2, crossbowTrailMaterial, boltCritical, this);
            }
            return;
        }
        float shotDamage = RollAttackDamage(out bool critical, target);
        if (target.IsBoss)
            shotDamage *= Mathf.Max(1f, bossDamageMultiplier);
        shotDamage = target.PrepareIncomingDamage(shotDamage, VictoriaNeverMisses, !VictoriaNeverMisses, out CombatHitFlags outcome,lightningAligned);
        if (critical && shotDamage > 0f) outcome |= CombatHitFlags.Critical;
        target.ReserveIncomingDamage(shotDamage);

        Vector3 launchPoint = firePoint.position;
        if ((IsVictoria && victoriaActiveEvolution == 0) || (IsBowMaster() && activeEvolution == 0))
        {
            if (motion != null && !motionUnavailable && motion.HasTowerArt)
                launchPoint = motion.Palm(new Vector2(.84f,.55f));
            else if (spriteRenderer && spriteRenderer.sprite)
            {
                var bounds = spriteRenderer.bounds;
                launchPoint = bounds.center + new Vector3((spriteRenderer.flipX ? -.34f : .34f)*bounds.size.x,
                                                          .05f*bounds.size.y,0);
            }
        }
        GameObject arrow = Projectile.Rent(shotPrefab,launchPoint,Quaternion.identity,0);
        if (!arrow.activeSelf) arrow.SetActive(true);
        Projectile projectile = arrow.GetComponent<Projectile>();

        if (projectile == null)
        {
            projectile = arrow.AddComponent<Projectile>();
            Projectile baseline = baseProjectilePrefab != null
                ? baseProjectilePrefab.GetComponent<Projectile>() : null;
            if (baseline != null)
            {
                projectile.flightSpeedMultiplier = baseline.flightSpeedMultiplier;
                projectile.arcHeight = baseline.arcHeight;
                projectile.hitDistance = baseline.hitDistance;
                projectile.sortingOrder = baseline.sortingOrder;
                projectile.stuckLifetime = baseline.stuckLifetime;
                projectile.fadeDuration = baseline.fadeDuration;
            }
        }
        projectile.SetTarget(target, shotDamage, projectileSpeed, this, outcome);
        if(!IsCrossbowman&&!IsPiercing)KeepAudio.Play("arrow");
    }

    float RollAttackDamage(out bool critical, Enemy frostTarget = null)
    {
        critical = false;
        if (combatType == CombatUnitType.Siege)
            return EffectiveDamage;

        float baseDamage = EffectiveDamage;
        float chance = EffectiveCritChance;
        if(frostAligned) IceMageCombat.ApplyFrostBonus(this,frostTarget,ref baseDamage,ref chance);
        critical = Random.value < chance;
        return critical ? baseDamage * Mathf.Max(1f, critMultiplier) : baseDamage;
    }

    public void OnProjectileHit(Enemy target, float actualDamage)
    {
        if (!IsVictoria || victoriaActiveEvolution == 0 || target == null || actualDamage <= 0f) return;

        float hpVamp = VictoriaDrainPercent(victoriaActiveEvolution)*.01f;
        float manaVamp = victoriaActiveEvolution >= 3 ? hpVamp : 0f;
        Castle castle = global::Castle.BattleCastle;
        if (castle != null)
        {
            float healthBefore=castle.currentHealth, manaBefore=castle.currentMana;
            if (hpVamp > 0f) castle.AddHealth(actualDamage * hpVamp);
            if (manaVamp > 0f) castle.AddMana(actualDamage * manaVamp);
            WaveBattleStats.Vampirism(castle.currentHealth-healthBefore,castle.currentMana-manaBefore);
        }

        if (victoriaActiveEvolution == 1 || victoriaActiveEvolution == 2)
        {
            float chance = victoriaActiveEvolution == 2 ? 0.50f : 0.10f;
            if (Random.value < chance) target.ApplyBleeding(3f, 0.25f, 0.04f, heroName);
        }

        if (victoriaActiveEvolution == 4)
        {
            if (!target.IsDead){ target.TakePreparedDamage(target.maxHealth * 0.01f, heroName, false, "Доп. урон Виктории", heroName); }

        }
    }

    internal static int VictoriaDrainPercent(int stage)
        => stage==1 ? 5 : stage==2 ? 8 : stage==3 ? 3 : stage==4 ? 5 : 0;

    public bool TryUpgrade()
    {
        if (!isPurchased || IsMaxLevel || PlayerProgress.Instance == null)
            return false;

        int cost = CurrentUpgradeCost;
        if (!PlayerProgress.Instance.SpendGold(cost))
            return false;

        heroLevel++;
        damage += damagePerLevel;
        return true;
    }

    public void SetInstalled(bool installed)
    {
        RosterRevision++;
        isInstalled = installed;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        bool shouldBeVisible = isPurchased && installed;
        if (spriteRenderer != null)
            spriteRenderer.enabled = shouldBeVisible;

        Collider2D[] colliders = GetComponents<Collider2D>();
        foreach (Collider2D col in colliders)
            if (col != null) col.enabled = Application.isPlaying && shouldBeVisible;

        if (!installed)
        {
            motion?.Reset();motion?.Hide();
            if (thunderCombat != null) thunderCombat.ResetCombat();
            if(IsBeast)Pack?.ResetWave();
        if(IsShadeCaster)ShadeCaster?.ResetWave();
        if(IsNecro)Necro?.ResetWave();
        if(IsVoid)VoidUnit?.ResetWave();
        if(IsStorm)Storm?.ResetCombat();
        if (IsIceMage) Ice?.ResetCombat();
            if (IsFireMage) FireMagic?.ResetCombat();
            if (IsSupport) Support?.ResetCombat();
            StopAllCoroutines();
            ultimateRoutine = null;
            ultimateVisualRoutine = null;
            ultimateActive = false;
            RestoreUltimateVisual();
            isAttacking = false;
            if (spriteRenderer != null && readySprite != null)
                spriteRenderer.sprite = readySprite;
        }
    }
    public void ApplyEvolution1Visuals()
    {
        if (evolution1ReadySprite != null) readySprite = evolution1ReadySprite;
        if (evolution1AimSprite != null) aimSprite = evolution1AimSprite;
        if (evolution1ReleaseSprite != null) releaseSprite = evolution1ReleaseSprite;
        if (baseProjectilePrefab != null) projectilePrefab = baseProjectilePrefab;
        RefreshCurrentSprite();
    }

    public void ApplyEvolution2Visuals()
    {
        if (evolution2ReadySprite != null) readySprite = evolution2ReadySprite;
        if (evolution2AimSprite != null) aimSprite = evolution2AimSprite;
        if (evolution2AimSprite != null) releaseSprite = evolution2AimSprite;
        if (evolution2ProjectilePrefab != null) projectilePrefab = evolution2ProjectilePrefab;
        else if (baseProjectilePrefab != null) projectilePrefab = baseProjectilePrefab;
        RefreshCurrentSprite();
    }

    void RefreshCurrentSprite()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && readySprite != null && !isAttacking) spriteRenderer.sprite = readySprite;
    }

    public void ApplyEvolution1()
    {
        evolution1Purchased = true;
        SetActiveEvolution(1);
    }

    public void ApplyEvolution2()
    {
        if (!evolution1Purchased) evolution1Purchased = true;
        evolution2Purchased = true;
        SetActiveEvolution(2);
    }

    public void SetActiveEvolution(int evolution)
    {
        if (!string.Equals(heroName, "Bow Master", System.StringComparison.OrdinalIgnoreCase))
        {
            activeEvolution = 0;
            return;
        }

        if (evolution == 2 && !evolution2Purchased) evolution = evolution1Purchased ? 1 : 0;
        if (evolution == 1 && !evolution1Purchased) evolution = 0;
        activeEvolution = Mathf.Clamp(evolution, 0, 2);

        if (activeEvolution == 2)
        {
            attackCooldown = 0.25f;
            bossDamageMultiplier = 6f;
            ultimateUnlocked = true;
            ultimateAttackSpeedBonus = 3f;
            ultimateDamageBonus = 3f;
            ApplyEvolution2Visuals();
        }
        else if (activeEvolution == 1)
        {
            attackCooldown = 0.5f;
            bossDamageMultiplier = 3f;
            ultimateUnlocked = true;
            ultimateAttackSpeedBonus = 1.5f;
            ultimateDamageBonus = 1.5f;
            ApplyEvolution1Visuals();
        }
        else
        {
            attackCooldown = 1f;
            bossDamageMultiplier = 1f;
            ultimateUnlocked = false;
            ultimateAttackSpeedBonus = 1.5f;
            ultimateDamageBonus = 1.5f;
            if (baseReadySprite != null) readySprite = baseReadySprite;
            if (baseAimSprite != null) aimSprite = baseAimSprite;
            if (baseReleaseSprite != null) releaseSprite = baseReleaseSprite;
            if (baseProjectilePrefab != null) projectilePrefab = baseProjectilePrefab;
            RefreshCurrentSprite();
        }
        EnsureUltimateBar();
        UpdateUltimateBar();
    }

    public void SetCrossbowActiveEvolution(int evolution)
    {
        if (!IsCrossbowman) return;
        if (evolution == 2 && !crossbowEvolution2Purchased) evolution = 0;
        if (evolution == 1 && !crossbowEvolution1Purchased) evolution = 0;
        if (evolution == 3 && !crossbowThunder1Purchased) evolution = 0;
        if (evolution == 4 && !crossbowThunder2Purchased) evolution = 0;
        if (evolution >= 3 && !ThunderConfigured) evolution = 0;
        if (thunderCombat != null && crossbowActiveEvolution != evolution) thunderCombat.ResetCombat();
        crossbowActiveEvolution = Mathf.Clamp(evolution, 0, 4);
        ApplyArcherBalance();
        if (baseReadySprite == null) baseReadySprite = readySprite;
        if (baseAimSprite == null) baseAimSprite = aimSprite;
        if (baseReleaseSprite == null) baseReleaseSprite = releaseSprite;
        Sprite r = crossbowActiveEvolution == 1 ? crossbowReady1 : crossbowActiveEvolution == 2 ? crossbowReady2 : crossbowActiveEvolution == 3 ? crossbowThunderReady1 : crossbowActiveEvolution == 4 ? crossbowThunderReady2 : baseReadySprite;
        Sprite a = crossbowActiveEvolution == 1 ? crossbowAim1 : crossbowActiveEvolution == 2 ? crossbowAim2 : crossbowActiveEvolution == 3 ? crossbowThunderAim1 : crossbowActiveEvolution == 4 ? crossbowThunderAim2 : baseAimSprite;
        readySprite = r != null ? r : baseReadySprite;
        aimSprite = a != null ? a : baseAimSprite;
        releaseSprite = crossbowActiveEvolution > 0 ? aimSprite : baseReleaseSprite;
        if (baseProjectilePrefab != null) projectilePrefab = baseProjectilePrefab;
        RefreshCurrentSprite();
    }

    public void SetVictoriaActiveEvolution(int evolution)
    {
        if (!IsVictoria)
        {
            victoriaActiveEvolution = 0;
            return;
        }

        if (evolution == 2 && !victoriaRedEvolution2Purchased) evolution = victoriaRedEvolution1Purchased ? 1 : 0;
        if (evolution == 1 && !victoriaRedEvolution1Purchased) evolution = 0;
        if (evolution == 3 && !victoriaBlueEvolution1Purchased) evolution = 0;
        if (evolution == 4 && !victoriaBlueEvolution2Purchased) evolution = victoriaBlueEvolution1Purchased ? 3 : 0;
        victoriaActiveEvolution = Mathf.Clamp(evolution, 0, 4);

        Sprite r = baseReadySprite, a = baseAimSprite, rel = baseReleaseSprite;
        if (victoriaActiveEvolution == 1) { r = victoriaRedEvolution1ReadySprite; a = victoriaRedEvolution1AimSprite; rel = a; }
        else if (victoriaActiveEvolution == 2) { r = victoriaRedEvolution2ReadySprite; a = victoriaRedEvolution2AimSprite; rel = a; }
        else if (victoriaActiveEvolution == 3) { r = victoriaBlueEvolution1ReadySprite; a = victoriaBlueEvolution1AimSprite; rel = a; }
        else if (victoriaActiveEvolution == 4) { r = victoriaBlueEvolution2ReadySprite; a = victoriaBlueEvolution2AimSprite; rel = a; }

        if (r != null) readySprite = r;
        if (a != null) aimSprite = a;
        if (rel != null) releaseSprite = rel;
        GameObject evolutionProjectile = null;
        if (victoriaActiveEvolution == 1) evolutionProjectile = victoriaRedEvolution1ProjectilePrefab;
        else if (victoriaActiveEvolution == 2) evolutionProjectile = victoriaRedEvolution2ProjectilePrefab;
        else if (victoriaActiveEvolution == 3) evolutionProjectile = victoriaBlueEvolution1ProjectilePrefab;
        else if (victoriaActiveEvolution == 4) evolutionProjectile = victoriaBlueEvolution2ProjectilePrefab;

        if (Application.isPlaying && victoriaActiveEvolution != 0 && evolutionProjectile == null)
            Debug.LogWarning("Victoria: evolution " + victoriaActiveEvolution +
                " projectile is not assigned. Using a fallback arrow. Assign it in the Hero Inspector.", this);
        if (evolutionProjectile == null && victoriaActiveEvolution == 2)
            evolutionProjectile = victoriaRedEvolution1ProjectilePrefab;
        if (evolutionProjectile == null && victoriaActiveEvolution == 4)
            evolutionProjectile = victoriaBlueEvolution1ProjectilePrefab;
        projectilePrefab = evolutionProjectile != null ? evolutionProjectile : baseProjectilePrefab;
        missingProjectileReported = false;
        RefreshCurrentSprite();
    }

    public bool TryActivateUltimate()
    {
        if(SpellAim.Busy)return false;
        if(IsFireMage&&fireActiveEvolution==4)return AutoUltimate();
        if(IsVoid||IsStorm||IsIceMage||IsFireMage)return SpellAim.Begin(this);
        return AutoUltimate();
    }
    public void CastAimed(Vector2 point)
    {
        if(IsVoid){VoidUnit.Cast(point);return;}
        if(IsStorm){if(Storm)Storm.TryUltimate(point);return;}
        bool cast=IsIceMage?Ice&&Ice.TryUltimate(point):IsFireMage&&FireMagic&&FireMagic.TryUltimate(point);
        if(cast)PlayCastPose();
    }
    public bool AutoUltimate()
    {
        if(IsBeast)return false;
        if(IsShadeCaster)return ShadeCaster&&ShadeCaster.Cast();
        if(IsNecro)return Necro&&Necro.Cast();
        if(IsVoid)return VoidUnit&&VoidUnit.Cast(null);
        if(IsStorm)return Storm&&Storm.TryUltimate(null);

        if(IsSupport)return Support!=null&&Support.TryUltimate(false);
        if(IsIceMage||IsFireMage||(Application.isPlaying&&IsThunder))
        {
            bool success=IsIceMage ? Ice!=null && Ice.TryUltimate() :
                IsFireMage ? FireMagic!=null && FireMagic.TryUltimate() : ThunderRuntime.TryUltimate();
            if(success)PlayCastPose();
            return success;
        }
        if (!Application.isPlaying || !isPurchased || !isInstalled ||
            !evolution1Purchased || !ultimateUnlocked || ultimateActive || ultimateCooldownRemaining > 0f)
            return false;

        GameStateManager game = GameStateManager.Instance;
        if (game != null)
        {
            if (game.currentState != GameStateManager.GameState.Battle) return false;
            if (game.waveSpawner != null && (!game.waveSpawner.IsWaveActive||game.waveSpawner.Finishing)) return false;
        }

        PlayCastPose();
        ultimateRoutine = StartCoroutine(UltimateRoutine());
        return true;
    }

    IEnumerator UltimateRoutine()
    {
        ultimateActive = true;
        ultimateCooldownRemaining = Mathf.Max(0.01f, ultimateCooldown);
        StartUltimateVisual();
        UpdateUltimateBar();

        yield return new WaitForSeconds(Mathf.Max(0.01f, ultimateDuration));

        ultimateActive = false;
        ultimateRoutine = null;
        StopUltimateVisual();
        UpdateUltimateBar();
    }

    void StartUltimateVisual()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) return;

        if (!ultimateVisualCaptured)
        {
            ultimateOriginalColor = spriteRenderer.color;
            ultimateOriginalScale = transform.localScale;
            ultimateVisualCaptured = true;
        }

        if (ultimateVisualRoutine != null) StopCoroutine(ultimateVisualRoutine);
        ultimateVisualRoutine = StartCoroutine(UltimateVisualRoutine());
    }

    IEnumerator UltimateVisualRoutine()
    {
        while (ultimateActive)
        {
            float pulse = (Mathf.Sin(Time.time * 14f) + 1f) * 0.5f;
            spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.82f, 0.35f, 1f), 0.35f + pulse * 0.45f);
            transform.localScale = ultimateOriginalScale * Mathf.Lerp(1.02f, 1.07f, pulse);
            yield return null;
        }
        RestoreUltimateVisual();
        ultimateVisualRoutine = null;
    }

    void StopUltimateVisual()
    {
        if (ultimateVisualRoutine != null)
        {
            StopCoroutine(ultimateVisualRoutine);
            ultimateVisualRoutine = null;
        }
        RestoreUltimateVisual();
    }

    void RestoreUltimateVisual()
    {
        if (!ultimateVisualCaptured) return;
        if (spriteRenderer != null) spriteRenderer.color = ultimateOriginalColor;
        transform.localScale = ultimateOriginalScale;
        ultimateVisualCaptured = false;
    }

    public void ResetCombatStateAfterWave()
    {
        if (!Application.isPlaying) return;

        motion?.Reset();
        if (thunderCombat != null) thunderCombat.ResetCombat();
        if(IsBeast)Pack?.ResetWave();
        if(IsShadeCaster)ShadeCaster?.ResetWave();
        if(IsNecro)Necro?.ResetWave();
        if(IsVoid)VoidUnit?.ResetWave();
        if(IsStorm)Storm?.ResetCombat();
        if (IsIceMage) Ice?.ResetCombat();
        if (IsFireMage) FireMagic?.ResetCombat();
        if(IsSupport)Support?.ResetCombat();
        StopAllCoroutines();
        ultimateRoutine = null;
        ultimateVisualRoutine = null;
        ultimateActive = false;
        ultimateCooldownRemaining = 0f;

        currentTarget = null;
        hasShotAtCurrentTarget = false;
        isAttacking = false;
        attackTimer = 0f;

        RestoreUltimateVisual();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && readySprite != null)
            spriteRenderer.sprite = readySprite;

        UpdateUltimateBar();
    }

    public void ResetUltimateForNewWave()
    {
        if (!Application.isPlaying) return;
        if (IsCrossbowman && thunderCombat != null) thunderCombat.ResetCombat();
        if(IsBeast){Pack.ResetWave();Pack.Begin();return;}
        if(IsShadeCaster){ShadeCaster?.ResetWave();ShadeCaster?.Begin();return;}
        if(IsNecro){Necro?.ResetWave();Necro?.Begin();return;}
        if(IsStorm){Storm?.ResetCombat();return;}
        if (IsIceMage) { Ice?.ResetCombat(); return; }
        if (IsFireMage) { FireMagic?.ResetCombat(); return; }
        if(IsSupport){Support?.ResetCombat();return;}
        if (!IsBowMaster()) return;
        if (ultimateRoutine != null)
        {
            StopCoroutine(ultimateRoutine);
            ultimateRoutine = null;
        }
        ultimateActive = false;
        StopUltimateVisual();
        ultimateCooldownRemaining = 0f;
        UpdateUltimateBar();
    }

    public void RefreshCombatHud()
    {
        if (IsVoid) VoidUnit?.RefreshStartHud();
        if (IsStorm) Storm?.RefreshBar();
        if (IsIceMage) Ice?.RefreshBar();
        if (IsFireMage) FireMagic?.RefreshBar();
        if(IsSupport)Support?.RefreshBar();
        if (IsThunder) ThunderRuntime.RefreshBar();
        if (IsBowMaster()) UpdateUltimateBar();
    }

    void UpdateUltimateRuntime()
    {
        if (IsThunder) ThunderRuntime.RefreshBar();
        if (!IsBowMaster()) return;

        if (GameStateManager.Instance != null &&
            GameStateManager.Instance.currentState == GameStateManager.GameState.Battle &&
            ultimateCooldownRemaining > 0f)
            ultimateCooldownRemaining = Mathf.Max(0f, ultimateCooldownRemaining - Time.deltaTime);

        EnsureUltimateBar();
        UpdateUltimateBar();
    }

    bool IsBowMaster()
    {
        return string.Equals(heroName?.Trim(), "Bow Master", System.StringComparison.OrdinalIgnoreCase);
    }

    void EnsureUltimateBar()
    {
        if (!IsBowMaster()) return;
        if (ultimateBarRoot != null && ultimateBarFill != null) return;

        Transform background = FindSceneTransform("BowMasterUltimateBarBG");
        if (background == null)
            background = FindSceneTransform("HeroUltimateBarBackground");
        if (background == null) return;

        Transform fill = null;
        foreach (Transform child in background.GetComponentsInChildren<Transform>(true))
        {
            if (child == null) continue;
            if (child.name == "BowMasterUltimateBarFill" || child.name == "HeroUltimateBarFill")
            {
                fill = child;
                break;
            }
        }
        if (fill == null) return;

        Image fillImage = fill.GetComponent<Image>();
        if (fillImage == null) return;

        ultimateBarRoot = background.gameObject;
        ultimateBarRect = background as RectTransform;
        ultimateBarFill = fillImage;
        ultimateBarCanvas = background.GetComponentInParent<Canvas>(true);

        ultimateBarOffsetCaptured = false;

        ultimateBarFill.type = Image.Type.Filled;
        ultimateBarFill.fillMethod = Image.FillMethod.Horizontal;
        ultimateBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        ultimateBarFill.fillClockwise = true;
        ultimateBarFill.raycastTarget = false;

        Image bgImage = background.GetComponent<Image>();
        if (bgImage != null) bgImage.raycastTarget = false;
    }

    Transform FindSceneTransform(string objectName)
    {
        foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t != null && t.name == objectName && t.gameObject.scene.IsValid())
                return t;
        }
        return null;
    }

    bool TryProjectToBarParent(Vector3 worldPosition, out Vector2 localPosition)
    {
        localPosition = Vector2.zero;
        if (ultimateBarRect == null || !(ultimateBarRect.parent is RectTransform parent))
            return false;
        Camera worldCamera = Camera.main;
        if (worldCamera == null) return false;
        Vector2 screenPoint = worldCamera.WorldToScreenPoint(worldPosition);
        Canvas rootCanvas = ultimateBarCanvas != null ? ultimateBarCanvas.rootCanvas : null;
        Camera uiCamera = rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : (rootCanvas.worldCamera != null ? rootCanvas.worldCamera : worldCamera);
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, uiCamera, out localPosition);
    }

    public bool TryGetUltimateBarTemplate(out RectTransform template,out Vector2 slotOffset)
    {
        template=null;slotOffset=Vector2.zero;
        if(!IsBowMaster())return false;
        EnsureUltimateBar();
        if(ultimateBarRect==null||ultimateBarFill==null)return false;
        if(ForestKeep.Active){template=ultimateBarRect;return true;}
        if(!ultimateBarOffsetCaptured)FollowUltimateBar();
        if(!ultimateBarOffsetCaptured)return false;
        template=ultimateBarRect;slotOffset=ultimateBarLocalOffset;
        return true;
    }

    void FollowUltimateBar()
    {
        if (ultimateBarRect == null) return;
        if(ForestKeep.PinBar(this,ultimateBarRect,ultimateBarFill,ultimateBarCanvas))return;
        if (!ultimateBarOffsetCaptured)
        {
            HeroSlotManager slots = FindAnyObjectByType<HeroSlotManager>();
            Transform reference = slots != null ? slots.slot1 : transform;
            if (reference == null || ultimateBarRect.IsChildOf(transform))
                reference = transform;

            if (!TryProjectToBarParent(reference.position, out Vector2 referencePosition))
                return;
            ultimateBarLocalOffset = (Vector2)ultimateBarRect.localPosition - referencePosition;
            ultimateBarOffsetCaptured = true;
        }

        if (TryProjectToBarParent(transform.position, out Vector2 heroPosition))
        {
            Vector2 nextPosition = heroPosition + ultimateBarLocalOffset;
            Vector3 current = ultimateBarRect.localPosition;
            ultimateBarRect.localPosition = new Vector3(nextPosition.x, nextPosition.y, current.z);
        }
    }

    void LateUpdate()
    {
        PoseHero();
        if (Application.isPlaying && IsBowMaster() &&
            ultimateBarRoot != null && ultimateBarRoot.activeInHierarchy)
            FollowUltimateBar();
    }

    void UpdateUltimateBar()
    {
        if (!IsBowMaster()) return;
        EnsureUltimateBar();
        if (ultimateBarRoot == null || ultimateBarFill == null) return;

        bool inBattle = GameStateManager.Instance != null &&
            GameStateManager.Instance.currentState == GameStateManager.GameState.Battle;

        bool show = inBattle && (!GameStateManager.Instance.waveSpawner || GameStateManager.Instance.waveSpawner.IsWaveActive)
            && evolution1Purchased && ultimateUnlocked && isPurchased && isInstalled;
        if (ultimateBarRoot.activeSelf != show)
            ultimateBarRoot.SetActive(show);
        if (!show) return;

        float progress = ultimateCooldown <= 0f
            ? 1f
            : 1f - Mathf.Clamp01(ultimateCooldownRemaining / ultimateCooldown);
        ultimateBarFill.fillAmount = progress;
    }

}
