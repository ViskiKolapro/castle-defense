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

    // Technical evolution state. Hidden from the normal Hero Inspector;
    // BowMasterEvolutionController owns these values.
    [HideInInspector] public bool evolution1Purchased = false;
    [HideInInspector] public bool evolution2Purchased = false;
    [HideInInspector] public int activeEvolution = 0; // 0=base, 1=Evolution I, 2=Physical Evolution II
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
    [HideInInspector] public int victoriaActiveEvolution; // 0=base, 1=red I, 2=red II, 3=blue I, 4=blue II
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
    public bool FireDragonBuff => IsFirePhysical&&fireActiveEvolution==4&&FireMagic!=null&&FireMagic.DragonBuffActive;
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
    public bool UsesEmeraldPurchase => IsBeast||IsShadeCaster||IsNecro||IsVoid||IsStorm||IsFireMage||IsSupport||IsIceMage;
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

    // Bow Master Evolution I ultimate runtime state.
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
    public int heroLevel = 1;
    public int maxHeroLevel = GlobalMaxHeroLevel;
    public float damagePerLevel = 5f;
    public int firstUpgradeCost = 20;
    public int upgradeCostIncrease = 10;

    [Header("State")]
    public int purchasePrice = 100;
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
    // Hold the actual equipped Aim art even between targets. No changes to FirePoint.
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
    public int PriceAt(int heroLevel)
    {
        {
            if (heroLevel >= maxHeroLevel) return 0;

            // Levels 1-100 keep the original progression.
            // From level 100 onward, every next upgrade costs +100 gold
            // compared with the previous upgrade price.
            if (heroLevel < 100)
                return SupportHero.Discount(firstUpgradeCost + (heroLevel - 1) * upgradeCostIncrease);

            int costToReachLevel100 = firstUpgradeCost + 98 * upgradeCostIncrease;
            return SupportHero.Discount(costToReachLevel100 + (heroLevel - 99) * 100);
        }
    }

    public bool IsMaxLevel => heroLevel >= maxHeroLevel;

    // Ultimate modifiers are runtime-only. They never overwrite the permanent
    // damage/attackCooldown values shown in the hero card.
    private bool IsVictoria => heroName == "Victoria";
    private float VictoriaAttackSpeedMultiplier => IsVictoria && victoriaActiveEvolution != 0 ? 2.5f : 1f; // +150% attack speed
    // Additive damage-buff layer. Percent bonuses in this layer are summed first,
    // then applied to the hero's normal level-scaled base damage.
    // Victoria Evolution I/II/Blue I currently each provide +100% base damage.
    public float AdditiveDamageBonusPercent => IsIceMage && Ice!=null ? Ice.Stats.AttackBonus : IsFirePhysical ? FireMageCombat.PhysicalDamageBonus : IsPiercing ? 1.5f : IsThunder ? 1f : IsVictoria && victoriaActiveEvolution != 0 ? 1f : 0f;

    public float EffectiveAttackCooldown
    {
        get
        {
            float value = attackCooldown / VictoriaAttackSpeedMultiplier / (IsPiercing ? 2.5f : IsThunder ? (1f + (crossbowActiveEvolution == 4 ? 1f : 0.5f) + (ThunderOverloaded ? 1f : 0f)) : 1f);
            if(IsStorm && Storm)value/=1f+Storm.SpeedBonus;
            if(IsIceMage && Ice!=null)value/=1f+Ice.Stats.SpeedBonus;
            if(IsFirePhysical)value/=1f+FireMageCombat.PhysicalAttackSpeedBonus;
            if(FireDragonBuff)value/=1f+FireMageCombat.DragonAttackSpeedBonus;
            if (ultimateActive) value /= (1f + Mathf.Max(0f, ultimateAttackSpeedBonus));
            return Mathf.Max(0.01f, value);
        }
    }

    public float EffectiveDamage
    {
        get
        {
            float value = damage * (1f + Mathf.Max(0f, AdditiveDamageBonusPercent));
            // Runtime/upper-layer multipliers are applied after the additive buff layer.
            if(FireDragonBuff)value*=1f+FireMageCombat.DragonDamageBonus;
            if (ultimateActive) value *= 1f + Mathf.Max(0f, ultimateDamageBonus);
            return value;
        }
    }

    public float EffectiveCritChance => Mathf.Clamp01(critChance + (FireDragonBuff ? FireMageCombat.DragonCritBonus:0f) + (IsVictoria && victoriaActiveEvolution == 2 ? 0.05f : 0f));
    public bool VictoriaNeverMisses => IsVictoria && (victoriaActiveEvolution == 3 || victoriaActiveEvolution == 4);

    void Awake()
    {
        maxHeroLevel = IsVoid||IsSupport?99:GlobalMaxHeroLevel;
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
        maxHeroLevel = IsVoid||IsSupport?99:GlobalMaxHeroLevel;
        ApplyReadySpriteInEditor();
    }

    void ApplyReadySpriteInEditor()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        // Герой существует в сцене как данные, но визуально показывается только когда
        // он куплен И установлен в слот. Это действует и в редакторе, и в Play Mode.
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

        // Таймер идёт даже во время Draw/Release. Иначе время анимации ошибочно
        // прибавлялось к cooldown и герой стрелял медленнее заданного значения.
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
        // attackCooldown — это ПОЛНЫЙ интервал между выстрелами.
        // Например 0.1 = примерно 10 выстрелов в секунду.
        attackTimer = Mathf.Max(0.01f, EffectiveAttackCooldown);
    }

    IEnumerator AttackRoutine(Enemy target)
    {
        isAttacking = true;

        // Если спрайты не назначены, герой продолжит работать как раньше — без анимации.
        bool hold=ForestKeep.Active && GameStateManager.Instance && SustainedAim;
        if (spriteRenderer != null && aimSprite != null && spriteRenderer.sprite!=aimSprite)
            spriteRenderer.sprite = aimSprite;

        // Визуальная анимация не должна замедлять реальную скорострельность.
        // Если cooldown меньше заданных Draw/Release, автоматически ужимаем кадры в его пределы.
        float totalCadence = Mathf.Max(0.01f, EffectiveAttackCooldown);
        float effectiveDrawTime = Mathf.Min(Mathf.Max(0f, drawTime), totalCadence * 0.60f);
        float remainingForRelease = Mathf.Max(0f, totalCadence - effectiveDrawTime);
        float effectiveReleaseTime = Mathf.Min(Mathf.Max(0f, releaseTime), remainingForRelease);

        if (effectiveDrawTime > 0f)
            yield return new WaitForSeconds(effectiveDrawTime);

        // За время натяжения цель могла умереть. Тогда ищем новую живую цель.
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

    // Keep the original line, chain and splash targeting rules.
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
        // Dodge/block are rolled NOW, before the arrow is launched. The exact
        // final damage is what gets reserved, so targeting knows whether this
        // projectile will really finish the enemy. It is not rolled again on hit.
        // Both blue evolutions retain their guaranteed hit: no own miss and no enemy dodge.
        shotDamage = target.PrepareIncomingDamage(shotDamage, VictoriaNeverMisses, !VictoriaNeverMisses, out CombatHitFlags outcome,lightningAligned);
        if (critical && shotDamage > 0f) outcome |= CombatHitFlags.Critical;
        target.ReserveIncomingDamage(shotDamage);

        GameObject arrow = Projectile.Rent(shotPrefab,firePoint.position,Quaternion.identity,0);
        if (!arrow.activeSelf) arrow.SetActive(true);
        Projectile projectile = arrow.GetComponent<Projectile>();

        // An evolution arrow prefab made by duplicating a sprite may be missing the
        // flight script. Add it to the spawned instance (never change the prefab asset).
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

        float hpVamp = victoriaActiveEvolution == 1 ? 0.08f : victoriaActiveEvolution == 2 ? 0.20f : victoriaActiveEvolution == 3 ? 0.05f : victoriaActiveEvolution == 4 ? 0.08f : 0f;
        float manaVamp = victoriaActiveEvolution == 3 ? 0.05f : victoriaActiveEvolution == 4 ? 0.08f : 0f;
        Castle castle = global::Castle.BattleCastle;
        if (castle != null)
        {
            if (hpVamp > 0f) castle.AddHealth(actualDamage * hpVamp);
            if (manaVamp > 0f) castle.AddMana(actualDamage * manaVamp);
        }

        if (victoriaActiveEvolution == 1 || victoriaActiveEvolution == 2)
        {
            float chance = victoriaActiveEvolution == 2 ? 0.50f : 0.10f;
            if (Random.value < chance) target.ApplyBleeding(3f, 0.25f, 0.04f, heroName);
        }

        if (victoriaActiveEvolution == 4)
        {
            // Blue II: after the normal hit, deal an immediate extra 1% of target Max HP.
            // The bonus ignores dodge/block because the projectile already connected.
            if (!target.IsDead) target.TakePreparedDamage(target.maxHealth * 0.01f, heroName, false, "Доп. урон Виктории", heroName);

            // If Victoria's hit (normal or the extra 1%) killed the target, convert its FULL Max HP
            // into castle resources: 50% HP + 50% mana, capped by Castle.AddHealth/AddMana.
            if (target.IsDead && castle != null)
            {
                float halfMaxHp = target.maxHealth * 0.50f;
                castle.AddHealth(halfMaxHp);
                castle.AddMana(halfMaxHp);
            }
        }
    }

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
        // Physical Evolution II intentionally uses only two poses: Ready and Aim.
        // The Aim pose is also used for the tiny post-shot phase.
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
        // The legacy evolution1/evolution2 fields belong to Bow Master only.
        // Other heroes keep their own base combat values and use their own evolution state.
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
        // Victoria state must never overwrite Bow Master's already-loaded evolution visuals.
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
        // Select the projectile that belongs to the currently installed Victoria evolution.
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
        // Dragon sweep already covers the road. Resolve it on the first click.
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

        // The inter-wave pause is not a combat wave. A press here must not
        // consume the ultimate that should be ready for the next wave.
        GameStateManager game = GameStateManager.Instance;
        if (game != null)
        {
            if (game.currentState != GameStateManager.GameState.Battle) return false;
            if (game.waveSpawner != null && !game.waveSpawner.IsWaveActive) return false;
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
        // Visible gold pulse for the whole ultimate. It works with Evolution I and II
        // because it is applied to the current SpriteRenderer rather than a specific sprite.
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

    // Called immediately when the LAST enemy of the wave dies.
    // This is the single end-of-wave reset point; the next wave starts only after the inter-wave pause.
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

    // Called by WaveSpawner when a NEW wave actually starts. Every wave begins
    // with the ultimate fully ready, regardless of when it was used last wave.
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
        if (IsIceMage) Ice?.RefreshBar();
        if (IsFireMage) FireMagic?.RefreshBar();
        if(IsSupport)Support?.RefreshBar();
        if (IsThunder) ThunderRuntime.RefreshBar();
        if (IsBowMaster()) UpdateUltimateBar();
    }

    void UpdateUltimateRuntime()
    {
        if (IsThunder) ThunderRuntime.RefreshBar();
        // The shared Bow Master ultimate bar must be controlled ONLY by Bow Master.
        // Victoria/Crossbowman also run Hero.Update(), and previously they could find
        // the same UI object and immediately hide it again, causing a one-frame flash.
        if (!IsBowMaster()) return;

        // Cooldown only matters during Battle. It will be reset by WaveSpawner
        // at the beginning of every new wave.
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

        // Use the manually-created UI. Support both the old and new names so
        // renaming the objects can never break the ultimate bar again.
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

        // The geometry and style of the manually created bar are kept.
        // Its position follows the hero, rather than remaining attached to slot 1.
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

    // Share the scene-authored Bow Master bar geometry with Crossbowman
    // without sharing its active state, progress or instance.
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
            // The existing UI was configured over slot 1. Use that slot as the
            // reference even when a save has already placed Bow Master elsewhere.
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
        // Slots and loaded progress can reposition the hero in the same frame.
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

        bool show = inBattle && evolution1Purchased && ultimateUnlocked && isPurchased && isInstalled;
        if (ultimateBarRoot.activeSelf != show)
            ultimateBarRoot.SetActive(show);
        if (!show) return;

        // Ready = 100%. On activation cooldownRemaining becomes 10 sec, so the
        // bar immediately drops to 0 and then fills back to 1 during cooldown.
        float progress = ultimateCooldown <= 0f
            ? 1f
            : 1f - Mathf.Clamp01(ultimateCooldownRemaining / ultimateCooldown);
        ultimateBarFill.fillAmount = progress;
    }

}
