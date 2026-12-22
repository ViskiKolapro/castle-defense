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
    private readonly System.Collections.Generic.List<GameObject> healthBarVisualObjects = new System.Collections.Generic.List<GameObject>();

    [Header("Combat type")]
    public CombatUnitType combatType = CombatUnitType.Melee;

    [Header("Attack")]
    public float attackDamage = 10f;
    public float attackCooldown = 1f;
    [Range(0f, 1f)] public float critChance = 0.05f;
    [Min(1f)] public float critMultiplier = 2f;

    [Header("Defense")]
    [Tooltip("Uniform dodge probability for all enemy types.")] [Range(0f, 1f)] public float dodgeChance = 0.01f;
    const float UniversalDodgeChance = .01f;
    [Range(0f, 1f)] public float blockChance = 0.05f;
    [Range(0f, 1f)] public float blockDamageReduction = 0.50f;

    [Header("Reward")]
    public int goldReward = 10;
    public int experienceReward = 5;
    public bool goldMarked,xpMarked;

    private Castle castle;
    private float attackTimer;
    private bool dead;
    private bool isBoss;
    private WaveSpawner waveSpawner;
    private bool hasLaneTarget;
    private float laneTargetY;

    // Урон снарядов, которые уже летят в этого врага.
    private float reservedIncomingDamage;
    private float bleedRemaining;
    private float stunRemaining;
    private bool attackingCastle;
    float electroRemaining;
    struct Shock { public float move, attack, remaining; }
    readonly System.Collections.Generic.List<Shock> shocks = new System.Collections.Generic.List<Shock>();
    public float ElectroRemaining => electroRemaining;
    public float ShockMove { get; private set; }
    public float ShockAttack { get; private set; }
    public void ApplyElectro(float seconds) { if (!dead && seconds > 0f) { electroRemaining += seconds; ThunderStatusVisual.Ensure(this); } }
    public void ApplyShock(float move, float attack, float duration)
    {
        if (dead || duration <= 0f) return;
        move = Mathf.Clamp01(move); attack = Mathf.Clamp01(attack);
        for (int i=0;i<shocks.Count;i++)
            if (Mathf.Approximately(shocks[i].move,move) && Mathf.Approximately(shocks[i].attack,attack))
            { shocks[i] = new Shock { move=move, attack=attack, remaining=Mathf.Max(duration,shocks[i].remaining) }; RecomputeShock(); return; }
        shocks.Add(new Shock { move=move, attack=attack, remaining=duration });
        RecomputeShock(); ThunderStatusVisual.Ensure(this);
    }
    void RecomputeShock()
    {
        ShockMove=ShockAttack=0f;
        foreach(var s in shocks) if(s.move>ShockMove) { ShockMove=s.move; ShockAttack=s.attack; }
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
    float MovementMultiplier => (bleedRemaining > 0f ? 1f - bleedSlowFraction : 1f) * (1f-ShockMove) * (1f-Mathf.Clamp01(fireBurnSlow));

    private StunIndicator stunIndicator;
    public Vector2 PiercingVelocity => dead || stunRemaining > 0f || electroRemaining > 0f || attackingCastle ? Vector2.zero : Vector2.left * moveSpeed * MovementMultiplier;
    public void ApplyStun(float seconds)
    {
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
    void Awake() { ApplyCombatTypeBalance(); }
    void OnValidate() { ApplyCombatTypeBalance(); }
    void ApplyCombatTypeBalance()
    {
        dodgeChance=UniversalDodgeChance;
        if(!useCombatTypeBalance)return;
        switch(combatType)
        {
            case CombatUnitType.Ranged:
                critChance=.10f;blockChance=0f;break;
            case CombatUnitType.Siege:
                critChance=0f;blockChance=0f;break;
            default:
                critChance=.05f;blockChance=.05f;break;
        }
    }

    void Start()
    {
        currentHealth = maxHealth;
        castle = FindAnyObjectByType<Castle>();

        CacheHealthBarVisuals();
        UpdateHealthBar();

        if (isBoss && waveSpawner != null)
            waveSpawner.UpdateBossHealth(currentHealth, maxHealth);
    }

    void Update()
    {
        if (dead)
            return;

        UpdateBleeding();
        if (dead) return;
        bool stunned=stunRemaining>0f || electroRemaining>0f;
        stunRemaining=Mathf.Max(0f,stunRemaining-Time.deltaTime);
        TickElectric();
        if (stunned) return;

        if (castle == null)
            castle = FindAnyObjectByType<Castle>();

        if (castle == null)
            return;

        // Враг идёт по своей прямой линии внутри дороги.
        // Y фиксируется при спавне; позже взрывы/защитники смогут временно
        // смещать врага или менять его цель отдельной механикой.
        float targetY = hasLaneTarget ? laneTargetY : castle.transform.position.y;

        // Останавливаемся СНАРУЖИ у правой границы спрайта замка, а не у его центра.
        float castleRightX = castle.transform.position.x;
        SpriteRenderer castleRenderer = castle.GetComponent<SpriteRenderer>();
        if (castleRenderer != null && castleRenderer.sprite != null)
            castleRightX = castleRenderer.bounds.max.x;

        float enemyHalfWidth = 0f;
        SpriteRenderer enemyRenderer = GetComponent<SpriteRenderer>();
        if (enemyRenderer != null && enemyRenderer.sprite != null)
            enemyHalfWidth = enemyRenderer.bounds.extents.x;

        float stopX = castleRightX + enemyHalfWidth + Mathf.Max(0f, castleStopGap);

        attackingCastle = transform.position.x <= stopX;
        if (!attackingCastle)
        {
            // Движение только по X: каждый враг сохраняет свою линию по Y.
            float newX = Mathf.MoveTowards(transform.position.x, stopX, moveSpeed * MovementMultiplier * Time.deltaTime);
            transform.position = new Vector3(newX, targetY, transform.position.z);
        }
        else
        {
            // На случай большого шага кадра не даём врагу проскочить внутрь замка.
            transform.position = new Vector3(stopX, targetY, transform.position.z);
            AttackCastle();
        }
    }

    void AttackCastle()
    {
        attackTimer -= Time.deltaTime * (1f-ShockAttack);

        if (attackTimer <= 0f)
        {
            float outgoingDamage = attackDamage;
            bool critical = combatType != CombatUnitType.Siege && Random.value < Mathf.Clamp01(critChance);
            if (critical)
                outgoingDamage *= Mathf.Max(1f, critMultiplier);

            // Ranged and siege monsters also have the new independent 1% miss;
            // show their attacking feedback on the monster, never on the giant castle sprite.
            bool missed = combatType != CombatUnitType.Melee && Random.value < CombatFeedback.MissChance;
            if (missed)
                CombatFeedback.Show(this, CombatHitFlags.Miss);
            else
            {
                castle.TakeDamage(outgoingDamage);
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
    }

    public void ReleaseIncomingDamage(float amount)
    {
        reservedIncomingDamage = Mathf.Max(0f, reservedIncomingDamage - Mathf.Max(0f, amount));
    }

    public void TakeDamage(float damage)
    {
        float prepared = PrepareIncomingDamage(damage, false, false, out CombatHitFlags outcome);
        CombatFeedback.Show(this, outcome);
        TakePreparedDamage(prepared);
    }

    public float TakePreparedDamage(float damage, string statsSource = null, bool summoned = false, string statsEffect = null, string statsOwner = null)
    {
        if (dead || damage <= 0f) return 0f;

        if(goldMarked&&string.IsNullOrEmpty(statsEffect)&&statsSource!="Fire Mage")damage*=1f+SupportHero.MarkedPhysicalBonus;
        float before = currentHealth;
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        float actualDamage = Mathf.Max(0f, before - currentHealth);
        WaveBattleStats.Damage(statsSource, summoned, actualDamage, statsEffect, statsOwner);

        UpdateHealthBar();

        if (isBoss && waveSpawner != null)
            waveSpawner.UpdateBossHealth(currentHealth, maxHealth);

        if (currentHealth <= 0f)
            Die();
        return actualDamage;
    }

    // The legacy overload preserves the API and the old non-projectile behavior.
    public float PrepareIncomingDamage(float incomingDamage, bool ignoreDodge = false)
    {
        return PrepareIncomingDamage(incomingDamage, ignoreDodge, false, out _);
    }

    // Resolve once: no random reroll when a prepared ordinary projectile arrives.
    public float PrepareIncomingDamage(float incomingDamage, bool ignoreDodge, bool canMiss, out CombatHitFlags outcome)
    {
        outcome = CombatHitFlags.None;
        float result = Mathf.Max(0f, incomingDamage);
        if (result <= 0f) return 0f;

        // Miss belongs to the attacker, dodge belongs to the defender.
        if (canMiss && Random.value < CombatFeedback.MissChance)
        {
            outcome = CombatHitFlags.Miss;
            return 0f;
        }

        // Every creature type (including Siege) has the same 1% dodge.
        // Explicit guaranteed-hit attacks still bypass dodge.
        if (!ignoreDodge && Random.value < UniversalDodgeChance)
        {
            outcome = CombatHitFlags.Dodge;
            return 0f;
        }

        // Block reduces damage but does NOT interrupt a penetrating bolt.
        if (combatType == CombatUnitType.Melee && Random.value < Mathf.Clamp01(blockChance))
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
        // Extending effect: every proc adds its duration; it does not create a second independent status.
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

        // Используем центр полной HP-полосы, а не сдвигающийся Fill.
        Vector3 anchor;
        float width;
        if (healthBarFill != null && healthBarFill.parent != null)
        {
            Transform barParent = healthBarFill.parent;
            anchor = barParent.TransformPoint(new Vector3(0f, 0.85f, -0.1f));
            width = Mathf.Abs(barParent.lossyScale.x) * 1.1f;
        }
        else
        {
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            if (body != null && body.sprite != null)
            {
                Bounds bounds = body.bounds;
                anchor = new Vector3(bounds.center.x, bounds.max.y, transform.position.z);
                width = bounds.size.x;
            }
            else
            {
                anchor = transform.TransformPoint(new Vector3(0f, 0.85f, 0f));
                width = Mathf.Abs(transform.lossyScale.x) * 1.1f;
            }
        }

        width = Mathf.Max(0.01f, width);
        float size = width * bleedingIconWidth;
        Vector3 scale = transform.lossyScale;
        bleedingIcon.localScale = new Vector3(
            size / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
            size / Mathf.Max(0.0001f, Mathf.Abs(scale.y)), 1f);
        bleedingIcon.position = anchor + Vector3.up * (width * bleedingIconGap + size * 0.5f) + Vector3.left * (stunRemaining > 0f ? size * 0.55f : 0f);
        bleedingIcon.gameObject.SetActive(true);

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

                // Алый силуэт капли: округлое основание, заострённая верхушка.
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

        // Один общий атлас: 65 состояний, от серого до полностью красного.
        // Верхняя часть постепенно становится серой, нижняя сохраняет алый цвет.
        // У каждого врага только один SpriteRenderer; текстура не меняется во время боя.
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

        // Если Fill находится внутри отдельного контейнера HP-бара — скрываем контейнер целиком.
        Transform parent = healthBarFill.parent;
        if (parent != null && parent != transform)
        {
            healthBarRoot = parent.gameObject;
            Add(healthBarRoot);
            return;
        }

        // В текущих префабах Fill и серый Background могут быть соседями прямо у Enemy.
        // Тогда нельзя выключать родителя (это сам Enemy), поэтому находим все части HP-бара по имени.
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

        // Последний безопасный вариант: серый фон обычно является единственным соседним SpriteRenderer
        // маленького размера рядом с Fill. Берём только объекты с 'background'/'bg' в имени.
        foreach (Transform child in transform)
        {
            string n = child.name.ToLowerInvariant();
            if (n.Contains("background") || n == "bg" || n.Contains("hp bg") || n.Contains("health bg"))
                Add(child.gameObject);
        }
    }

    void SetHealthBarVisible(bool visible)
    {
        if (healthBarVisualObjects.Count == 0) CacheHealthBarVisuals();
        foreach (GameObject go in healthBarVisualObjects)
            if (go != null) go.SetActive(visible);
    }

    void UpdateHealthBar()
    {
        if (healthBarFill == null || maxHealth <= 0f) return;

        float healthPercent = Mathf.Clamp01(currentHealth / maxHealth);
        bool shouldShow = currentHealth > 0f && currentHealth < maxHealth - 0.0001f;

        SetHealthBarVisible(shouldShow);

        // Даже когда объект скрыт, сохраняем правильный размер на момент следующего показа.
        healthBarFill.localScale = new Vector3(1.1f * healthPercent, 0.1f, 1f);
        healthBarFill.localPosition = new Vector3(-0.55f * (1f - healthPercent), 0.8f, -0.1f);
    }

    public void ApplyWaveScaling(
        int wave,
        float healthGrowth,
        float damageGrowth,
        float goldGrowth,
        float experienceGrowth
    )
    {
        int waveIndex = Mathf.Max(0, wave - 10);

        maxHealth *= Mathf.Pow(Mathf.Max(1f, healthGrowth), waveIndex);
        attackDamage *= Mathf.Pow(Mathf.Max(1f, damageGrowth), waveIndex);

        goldReward = Mathf.Max(
            1,
            Mathf.RoundToInt(
                goldReward * Mathf.Pow(Mathf.Max(1f, goldGrowth), waveIndex)
            )
        );

        experienceReward = Mathf.Max(
            1,
            Mathf.RoundToInt(
                experienceReward * Mathf.Pow(Mathf.Max(1f, experienceGrowth), waveIndex)
            )
        );

        currentHealth = maxHealth;
        UpdateHealthBar();
    }

    public void SetLaneTarget(float targetY)
    {
        laneTargetY = targetY;
        hasLaneTarget = true;
    }

    public void SetWaveSpawner(WaveSpawner spawner)
    {
        waveSpawner = spawner;
    }

    public void SetAsBoss(float healthMultiplier, float damageMultiplier)
    {
        isBoss = true;
        maxHealth *= Mathf.Max(1f, healthMultiplier);
        attackDamage *= Mathf.Max(1f, damageMultiplier);
        // Награда босса задаётся WaveSpawner отдельно.
        currentHealth = maxHealth;
        UpdateHealthBar();

        if (waveSpawner != null)
            waveSpawner.UpdateBossHealth(currentHealth, maxHealth);
    }

    void Die()
    {
        if (dead)
            return;

        dead = true;
        WaveBattleStats.Kill();
        if (bleedingIcon != null) bleedingIcon.gameObject.SetActive(false);

        int actualGold=SupportHero.Reward(goldReward,true,goldMarked);
        int actualXp=SupportHero.Reward(experienceReward,false,xpMarked);
        if (PlayerProgress.Instance != null)
        {
            PlayerProgress.Instance.AddGold(actualGold);
            PlayerProgress.Instance.AddExperience(actualXp);
        }

        Debug.Log(
            (isBoss ? "Босс убит" : "Враг убит") +
            " | Золото: " + actualGold +
            " | Опыт: " + actualXp
        );

        if (waveSpawner != null)
            waveSpawner.EnemyDied(this);

        Destroy(gameObject);
    }
}
