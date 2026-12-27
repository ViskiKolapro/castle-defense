using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class WaveSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    [Tooltip("Обычный враг (Normal)")]
    public GameObject enemyPrefab;

    [Tooltip("Element 0 = Fast, Element 1 = Tank")]
    public GameObject[] additionalEnemyPrefabs;

    public GameObject bossPrefab;
    public Transform spawnPoint;

    [Header("Road / Spawn Corridor")]
    [Tooltip("Высота центра дороги. Обычно совпадает с центром замка по Y.")]
    public float roadCenterY = 0f;

    [Tooltip("Полная высота дороги. Поставь примерно равной высоте замка.")]
    public float roadHeight = 4f;
    [Tooltip("Невидимые параллельные полосы. Враг может плавно сменить полосу.")]
    [Range(3,15)] public int roadLaneCount = 7;
    private int nextBossAppearance;

    [Tooltip("Насколько далеко за правым краем камеры рождаются враги.")]
    public float spawnOutsideScreen = 1f;

    [Header("Wave")]
    public int currentWave = 1;
    public int lastCompletedWave = 0;

    // Если для теста вручную поставить currentWave = 10, логично считать,
    // что волны 1-9 уже пройдены. Это делает быстрый тест через Inspector стабильным.
    public int EffectiveCompletedWave => Mathf.Max(lastCompletedWave, Mathf.Max(0, currentWave - 1));
    public float timeBetweenWaves = 2f;

    public event System.Action<int> OnWaveCompleted;

    [Header("Wave Duration")]
    public float firstWaveDuration = 2f;
    public float wave99Duration = 55f;
    public float wave100PlusDuration = 60f;

    [Header("Enemy Scaling Per Wave")]
    public float enemyHealthGrowth = 1.035f;
    public float enemyDamageGrowth = 1.025f;
    public float enemyGoldGrowth = 1.025f;
    public float enemyExperienceGrowth = 1.020f;

    [Header("Boss Rewards & Scaling")]
    public int firstBossGoldReward = 300;
    public int firstBossExperienceReward = 100;
    public float bossScalingPower = 5f;

    [Header("Boss Wave")]
    public int bossEveryWaves = 10;
    public float bossHealthMultiplier = 10f;
    public float bossDamageMultiplier = 2f;
    public float bossScaleMultiplier = 2.5f;

    [Header("UI")]
    public RectTransform waveBarFill;
    public TMP_Text waveText;

    private int enemiesAlive;
    private Enemy activeBoss;
    private bool spawnPhaseDone,failedGoldSpawn;
    private readonly System.Collections.Generic.List<Enemy> bosses=new System.Collections.Generic.List<Enemy>();

    private float fullWaveBarWidth;
    private float fullWaveBarSizeDeltaX;
    private bool waveBarGeometryCaptured;
    private Vector2 fullWaveBarPosition;
    private Image waveBarImage;

    private readonly Color normalWaveColor = Color.white;
    private readonly Color bossWaveColor = Color.red;

    private GameObject FastPrefab
    {
        get
        {
            if (additionalEnemyPrefabs != null && additionalEnemyPrefabs.Length > 0)
                return additionalEnemyPrefabs[0];

            return null;
        }
    }

    private GameObject TankPrefab
    {
        get
        {
            if (additionalEnemyPrefabs != null && additionalEnemyPrefabs.Length > 1)
                return additionalEnemyPrefabs[1];

            return null;
        }
    }

    void Start()
    {
        RoadDepth.ConfigureCamera();
        EnemyVisual.Warmup();
        currentWave = Mathf.Max(1, currentWave);
        if (lastCompletedWave < currentWave - 1)
            lastCompletedWave = currentWave - 1;

        EnsureWaveBarGeometry();
        SetWaveBarColor(normalWaveColor);
        SetWaveBar(1f);

        UpdateWaveText();
        // Волны больше НЕ стартуют автоматически.
        // Их запускает GameStateManager только после нажатия кнопки боя.
    }

    private bool battleStarted = false;
    // False during the pause between waves and while returning/restarting.
    public bool IsWaveActive { get; private set; }

    public void BeginBattle()
    {
        if (battleStarted)
            return;

        battleStarted = true;
        if (battleStarted)
            StartCoroutine(RunWave());
    }

    public void StopBattle()
    {
        battleStarted = false;
        IsWaveActive = false;
        StopAllCoroutines();
        ClearBattleObjects();
        enemiesAlive = 0;
        activeBoss = null; bosses.Clear();  spawnPhaseDone=false;
        ResetCombatStateAfterWave();
        UpdateWaveText();
        SetWaveBarColor(normalWaveColor);
        SetWaveBar(1f);
    }

    public void RestartCurrentWave()
    {
        IsWaveActive = false;
        StopAllCoroutines();
        ClearBattleObjects();
        enemiesAlive = 0;
        activeBoss = null; bosses.Clear();  spawnPhaseDone=false;
        // Retry the SAME wave. Do not change level, gold, upgrades or save progress.
        // Reset hero cooldowns/animations and refill castle HP/mana immediately.
        ResetCombatStateAfterWave();
        battleStarted = true;
        UpdateWaveText();
        SetWaveBarColor(normalWaveColor);
        SetWaveBar(1f);
        StartCoroutine(RunWave());
    }

    void ClearBattleObjects()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Enemy enemy in enemies)
        {
            if (enemy == null) continue;
            // Destroy is deferred until end of frame. Deactivate immediately so
            // the new round cannot target or receive damage from these enemies.
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }

        Projectile[] projectiles = FindObjectsByType<Projectile>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Projectile projectile in projectiles)
        {
            if (projectile == null) continue;
            projectile.Recycle();
        }
    }

    IEnumerator RunWave()
    {
        if (currentWave > 1)
            yield return new WaitForSeconds(timeBetweenWaves);

        if (!battleStarted) yield break;
        activeBoss=null;
        nextBossAppearance=Mathf.Max(0,currentWave/Mathf.Max(1,bossEveryWaves)-1);
        bosses.Clear();
        failedGoldSpawn=spawnPhaseDone=false;
        SummonSites.Reset();
        IsWaveActive = true;
        WaveBattleStats.Begin(currentWave);
        UpdateWaveText();

        // This second reset is a safeguard: victory already resets immediately,
        // and retry resets immediately, but each wave must start with a ready ult.
        Hero[] heroes = FindObjectsByType<Hero>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Hero hero in heroes)
            if (hero != null) hero.ResetUltimateForNewWave();

        float waveDuration = GetWaveDuration(currentWave);
        int enemiesToSpawn = GetEnemyCount(currentWave);
        int extra=SupportHero.ExtraEnemies;
        bool xpBoss=SupportHero.RollBoss();
        int total=enemiesToSpawn+extra;

        float elapsed = 0f;
        int spawned = 0;
        float spawnStep = total > 0
            ? waveDuration / total
            : waveDuration;

        SetWaveBarColor(normalWaveColor);
        SetWaveBar(1f);

        // Обычная часть волны: враги появляются в течение заданного времени.
        while (elapsed < waveDuration)
        {
            while (spawned < total && elapsed >= spawnStep * spawned)
            {
                SpawnWithExtra(spawned,enemiesToSpawn,total);
                spawned++;
            }

            elapsed += Time.deltaTime;
            SetWaveBar(1f - (elapsed / waveDuration));
            yield return null;
        }

        // На случай пропуска кадра гарантированно создаём весь состав волны.
        while (spawned < total)
        {
            SpawnWithExtra(spawned,enemiesToSpawn,total);
            spawned++;
        }

        SetWaveBar(0f);

        // На каждой 10-й волне босс появляется сразу после окончания времени спавна,
        // даже если обычные враги ещё живы.
        if (IsBossWave(currentWave))
        {
            SpawnBoss(WaveBattleStats.BossSource.Wave);
            SpawnBossEscort(currentWave);
        }

        if(xpBoss)SpawnBoss(WaveBattleStats.BossSource.Lorekeeper);
        spawnPhaseDone=true;
        // Check even when the last enemy died during the same frame as cast five.
        while(battleStarted)
        {
            TrySpawnGoldBoss();
            if(enemiesAlive<=0&&(!SupportHero.BossPending||failedGoldSpawn))break;
            yield return null;
        }

        IsWaveActive = false;
        lastCompletedWave = currentWave;

        // Последний враг умер: сразу возвращаем бой в исходное состояние.
        // Пауза timeBetweenWaves происходит уже ПОСЛЕ этого сброса, перед следующей волной.
        if (GameStateManager.Instance == null) ResetCombatStateAfterWave();

        OnWaveCompleted?.Invoke(lastCompletedWave);

        // За завершение ЛЮБОЙ волны, включая боссовую, даём 1 изумруд.
        if (PlayerProgress.Instance != null)
            PlayerProgress.Instance.AddEmeralds(1);

        activeBoss = null;
        currentWave++;
        UpdateWaveText();

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.FinishWave(true, lastCompletedWave);
        else if (battleStarted)
            StartCoroutine(RunWave());
    }

    void ResetCombatStateAfterWave()
    {
        // Замок и глобальная мана сразу полностью восстанавливаются.
        Castle castle = FindAnyObjectByType<Castle>();
        if (castle != null)
            castle.RestoreToFull();

        // Все герои: снять временную ульту/визуал, очистить цель и сделать ульту готовой.
        Hero[] heroes = FindObjectsByType<Hero>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Hero hero in heroes)
            if (hero != null) hero.ResetCombatStateAfterWave();

        // Городские лучники тоже возвращаются в Ready и сбрасывают текущую атаку.
        CityArcherUnit[] archers = FindObjectsByType<CityArcherUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (CityArcherUnit archer in archers)
            if (archer != null) archer.ResetCombatStateAfterWave();

        // Existing arrows finish their flight to the last target position, then fade.
        // ClearBattleObjects still removes them when exiting/restarting battle.
    }

    float GetWaveDuration(int wave)
    {
        // До 100-й волны длительность плавно растёт от 2 до 55 секунд.
        if (wave < 100)
        {
            float t = Mathf.InverseLerp(1f, 99f, wave);
            return Mathf.Lerp(firstWaveDuration, wave99Duration, t);
        }

        // С 100-й волны — минутные волны.
        return wave100PlusDuration;
    }

    int GetEnemyCount(int wave)
    {
        if (wave <= 1) return 5;
        if (wave == 2) return 7;
        if (wave == 3) return 9;
        if (wave == 4) return 11;
        if (wave == 5) return 14;

        if (wave == 6) return 16;
        if (wave == 7) return 18;
        if (wave == 8) return 20;
        if (wave == 9) return 24;
        if (wave == 10) return 27;

        // 11-30: +5 врагов за волну.
        if (wave <= 30)
            return 30 + (wave - 11) * 5;

        // 31-60: +6 врагов за волну.
        // 30-я = 125, поэтому 31-я = 131.
        if (wave <= 60)
            return 131 + (wave - 31) * 6;

        // 61-80: +7 врагов за волну.
        // 60-я = 305, поэтому 61-я = 312.
        if (wave <= 80)
            return 312 + (wave - 61) * 7;

        // 81-90: +8 врагов за волну.
        // 80-я = 445, поэтому 81-я = 453.
        if (wave <= 90)
            return 453 + (wave - 81) * 8;

        // 91-100: +9 врагов за волну.
        // 90-я = 525, поэтому 91-я = 534.
        if (wave <= 100)
            return 534 + (wave - 91) * 9;

        // После 100-й пока продолжаем +9. Позже заменим отдельным алгоритмом.
        return 615 + (wave - 100) * 9;
    }

    void GetSpawnChances(int wave, out float normalChance, out float fastChance, out float tankChance)
    {
        if (wave <= 5)
        {
            normalChance = 1f;
            fastChance = 0f;
            tankChance = 0f;
            return;
        }

        if (wave <= 10)
        {
            normalChance = 0.80f;
            fastChance = 0.20f;
            tankChance = 0f;
            return;
        }

        if (wave <= 20)
        {
            normalChance = 0.70f;
            fastChance = 0.25f;
            tankChance = 0.05f;
            return;
        }

        if (wave <= 30)
        {
            normalChance = 0.60f;
            fastChance = 0.30f;
            tankChance = 0.10f;
            return;
        }

        // 31-100 и пока после 100 — стабильный состав.
        normalChance = 0.50f;
        fastChance = 0.35f;
        tankChance = 0.15f;
    }

    bool IsBossWave(int wave)
    {
        return bossEveryWaves > 0 && wave % bossEveryWaves == 0;
    }

    void SpawnWithExtra(int index,int normal,int total)
    {
        // Spread the bonus roster across the same wave duration.
        bool bonus=(long)(index+1)*(total-normal)/total>(long)index*(total-normal)/total;
        if(!bonus){SpawnEnemyForWave(currentWave);return;}
        var options=new System.Collections.Generic.List<GameObject>();
        if(GetNormalPrefab()!=null)options.Add(GetNormalPrefab());
        if(FastPrefab!=null)options.Add(FastPrefab);
        if(TankPrefab!=null)options.Add(TankPrefab);
        if(options.Count>0)SpawnEnemy(options[Random.Range(0,options.Count)]);
    }
    void TrySpawnGoldBoss(){
        if(!spawnPhaseDone||failedGoldSpawn||!SupportHero.BossPending)return;
        if(!SpawnBoss(WaveBattleStats.BossSource.Treasurer)){failedGoldSpawn=true;return;}
        
        SupportHero.ConfirmBossSpawn();
    }
    void SpawnEnemyForWave(int wave)
    {
        GameObject prefab = GetWeightedEnemyPrefab(wave);
        SpawnEnemy(prefab);
    }

    GameObject GetWeightedEnemyPrefab(int wave)
    {
        GetSpawnChances(wave, out float normalChance, out float fastChance, out float tankChance);

        float roll = Random.value;

        if (roll < normalChance)
            return GetNormalPrefab();

        roll -= normalChance;

        if (roll < fastChance)
            return FastPrefab != null ? FastPrefab : GetNormalPrefab();

        return TankPrefab != null ? TankPrefab : GetNormalPrefab();
    }

    GameObject GetNormalPrefab()
    {
        if (enemyPrefab != null)
            return enemyPrefab;

        if (FastPrefab != null)
            return FastPrefab;

        return TankPrefab;
    }

    Vector3 GetEnemySpawnPosition()
    {
        float spawnX = spawnPoint != null ? spawnPoint.position.x : 8f;

        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float rightEdge = cam.transform.position.x +
                              cam.orthographicSize * cam.aspect;
            spawnX = rightEdge + spawnOutsideScreen;
        }

        float spawnY=RoadDepth.LaneY(this,Random.Range(0,RoadDepth.LaneCount(this)));

        float spawnZ = spawnPoint != null ? spawnPoint.position.z : 0f;
        return new Vector3(spawnX, spawnY, spawnZ);
    }

    void SpawnEnemy(GameObject prefab)
    {
        if (prefab == null)
            return;

        Vector3 spawnPosition = GetEnemySpawnPosition();

        GameObject enemyObject = Instantiate(
            prefab,
            spawnPosition,
            Quaternion.identity
        );

        Enemy enemy = enemyObject.GetComponent<Enemy>();

        if (enemy != null)
        {
            enemy.SetWaveSpawner(this);
            EnemyAppearance kind=prefab==TankPrefab?EnemyAppearance.Tank:
                prefab==FastPrefab?EnemyAppearance.Fast:EnemyAppearance.Normal;
            enemy.SetAppearance(kind,this);
            enemy.PlaceInLane(spawnPosition.y);
            enemy.ApplyWaveScaling(
                currentWave,
                enemyHealthGrowth,
                enemyDamageGrowth,
                enemyGoldGrowth,
                enemyExperienceGrowth
            );
            enemiesAlive++;
        }
    }

    void SpawnBossEscort(int wave)
    {
        // 10-я: строго 4 Tank.
        if (wave == 10)
        {
            for (int i = 0; i < 4; i++)
                SpawnEnemy(TankPrefab != null ? TankPrefab : GetNormalPrefab());

            return;
        }

        // 20-я: 8 случайных врагов по шансам текущей волны.
        int escortCount = wave == 20 ? 8 : 10;

        // 30, 40, 50 ... 100: по 10 случайных врагов.
        for (int i = 0; i < escortCount; i++)
            SpawnEnemyForWave(wave);
    }

    bool SpawnBoss(WaveBattleStats.BossSource source)
    {
        GameObject prefab=bossPrefab;
        if(prefab==null||prefab.GetComponent<Enemy>()==null)prefab=GetNormalPrefab();
        if(prefab==null||prefab.GetComponent<Enemy>()==null)
        {
            Debug.LogError("Не найден префаб босса с Enemy. Источник — "+source);
            return false;
        }
        Vector3 spawnPosition=GetEnemySpawnPosition();
        float lane=bosses.Count==0?0f:bosses.Count%2==1 ? .26f:-.26f;
        spawnPosition.y=RoadDepth.Snap(this,roadCenterY+lane*Mathf.Max(0f,roadHeight));
        var camera=Camera.main;
        if(camera!=null&&camera.orthographic)
        {
            var sr=prefab.GetComponent<SpriteRenderer>();
            float half=sr!=null&&sr.sprite!=null?sr.sprite.bounds.extents.x*Mathf.Abs(prefab.transform.localScale.x*bossScaleMultiplier):.55f;
            if(ForestKeep.Active)half=Mathf.Max(half,EnemyVisual.OldTank(roadHeight)*4f*.49f);
            float width=camera.orthographicSize*camera.aspect;
            spawnPosition.x=camera.transform.position.x+width+Mathf.Max(.1f,half)+.1f+bosses.Count*.38f;
        }

        GameObject bossObject = Instantiate(
            prefab,
            spawnPosition,
            Quaternion.identity
        );

        bossObject.transform.localScale *= bossScaleMultiplier;
        if(!bossObject.activeSelf)bossObject.SetActive(true);

        Enemy boss = bossObject.GetComponent<Enemy>();

        if (boss != null)
        {
            boss.SetWaveSpawner(this);
            // Both forms use the very same prefab, attributes, rewards and scaling.
            // Alternate across waves and simultaneous extra bosses without consuming combat RNG.
            EnemyAppearance kind=(nextBossAppearance++&1)==0?EnemyAppearance.BossA:EnemyAppearance.BossB;
            boss.SetAppearance(kind,this);
            boss.PlaceInLane(spawnPosition.y);
            if(camera&&camera.orthographic){
                float edge=camera.transform.position.x+camera.orthographicSize*camera.aspect;
                float margin=.12f+bosses.Count*.45f;
                boss.transform.position+=Vector3.right*(edge+margin-boss.DisplayBounds.min.x);
                boss.EnterRoad(edge);
            }
            // Боссовые коэффициенты растут в 5 раз сильнее обычных.
            // Например 1.035 -> 1.175 (+17.5% вместо +3.5%).
            float bossHealthGrowth = 1f + (enemyHealthGrowth - 1f) * bossScalingPower;
            float bossDamageGrowth = 1f + (enemyDamageGrowth - 1f) * bossScalingPower;
            float bossGoldGrowth = 1f + (enemyGoldGrowth - 1f) * bossScalingPower;
            float bossExperienceGrowth = 1f + (enemyExperienceGrowth - 1f) * bossScalingPower;

            int bossIndex = Mathf.Max(0, (currentWave / Mathf.Max(1,bossEveryWaves)) - 1);

            // Первый босс (10-я волна) имеет индекс 0 и не получает
            // дополнительного роста. Каждый следующий босс получает один
            // дополнительный шаг усиленных коэффициентов.
            boss.ApplyWaveScaling(
                10 + bossIndex,
                bossHealthGrowth,
                bossDamageGrowth,
                bossGoldGrowth,
                bossExperienceGrowth
            );

            boss.goldReward = Mathf.Max(
                1,
                Mathf.RoundToInt(
                    firstBossGoldReward *
                    Mathf.Pow(bossGoldGrowth, bossIndex)
                )
            );

            boss.experienceReward = Mathf.Max(
                1,
                Mathf.RoundToInt(
                    firstBossExperienceReward *
                    Mathf.Pow(bossExperienceGrowth, bossIndex)
                )
            );

            boss.SetAsBoss(bossHealthMultiplier, bossDamageMultiplier);
            activeBoss = boss;bosses.Add(boss);
            enemiesAlive++;

            // После окончания таймера та же полоса становится HP босса.
            SetWaveBarColor(bossWaveColor);
            UpdateBossHealth(boss.currentHealth,boss.maxHealth);
            WaveBattleStats.BossSpawned(source);
            Debug.Log("Босс появился. Волна "+currentWave+" · "+source,boss);
            return true;
        }
        Destroy(bossObject);
        return false;
    }

    public void EnemyDied(Enemy enemy)
    {
        enemiesAlive = Mathf.Max(0, enemiesAlive - 1);

        if(enemy.IsBoss){if(bosses.Remove(enemy)&&bosses.Count==0)bossNoticeEnd=Time.unscaledTime+2.8f;activeBoss=bosses.Count>0?bosses[0]:null;UpdateBossHealth(0,1);}
    }

    public void UpdateBossHealth(float currentHealth, float maxHealth)
    {
        if(bosses.Count==0){if(spawnPhaseDone)SetWaveBar(0);return;}
        float hp=0,max=0;
        foreach(var b in bosses)if(b!=null&&!b.IsDead){hp+=b.currentHealth;max+=b.maxHealth;}
        SetWaveBar(max>0?hp/max:0);
    }

    public void UpdateWaveText()
    {
        if (waveText != null)
            waveText.text = currentWave.ToString();
    }

    void EnsureWaveBarGeometry()
    {
        if (waveBarGeometryCaptured || waveBarFill == null) return;
        // StopBattle can be called by GameStateManager.Start before our own
        // Start. Capture the original width BEFORE any SetWaveBar modifies it.
        float actualWidth = waveBarFill.rect.width;
        if (actualWidth <= 0.01f) actualWidth = waveBarFill.sizeDelta.x;
        if (actualWidth <= 0.01f) return;

        fullWaveBarWidth = actualWidth;
        fullWaveBarSizeDeltaX = waveBarFill.sizeDelta.x;
        fullWaveBarPosition = waveBarFill.anchoredPosition;
        waveBarImage = waveBarFill.GetComponent<Image>();
        waveBarGeometryCaptured = true;
    }

    void SetWaveBarColor(Color color)
    {
        EnsureWaveBarGeometry();
        if (waveBarImage != null)
            waveBarImage.color = color;
    }

    public float ProgressShown {get;private set;}=1f;
    public int LivingBossCount=>bosses.Count;
    float bossNoticeEnd;
    public bool BossJustDefeated=>Time.unscaledTime<bossNoticeEnd;
    void SetWaveBar(float normalized)
    {
        ProgressShown=Mathf.Clamp01(normalized);
        EnsureWaveBarGeometry();
        if (waveBarFill == null || !waveBarGeometryCaptured)
            return;

        normalized = Mathf.Clamp01(normalized);

        float newWidth = fullWaveBarWidth * normalized;
        Vector2 size = waveBarFill.sizeDelta;
        size.x = fullWaveBarSizeDeltaX + (newWidth - fullWaveBarWidth);
        waveBarFill.sizeDelta = size;

        Vector2 position = fullWaveBarPosition;
        position.x -= waveBarFill.pivot.x * (fullWaveBarWidth - newWidth);
        waveBarFill.anchoredPosition = position;
    }
}
