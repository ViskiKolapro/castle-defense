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

    public int EffectiveCompletedWave => Mathf.Max(lastCompletedWave, Mathf.Max(0, currentWave - 1));
    public float timeBetweenWaves = 2f;

    public event System.Action<int> OnWaveCompleted;

    [Header("Wave Duration")]
    public float firstWaveDuration = 2f;
    public float wave99Duration = 55f;
    public float wave100PlusDuration = 60f;

    [Header("Boss Wave")]
    public readonly int bossEveryWaves = 5;
    public float bossScaleMultiplier = 2.5f;

    [Header("UI")]
    public RectTransform waveBarFill;
    public TMP_Text waveText;

    private int enemiesAlive;
    private Enemy activeBoss;
    private bool spawnPhaseDone,failedGoldSpawn;
    bool rosterComplete;
    public bool Finishing { get; private set; }
    internal static bool FinalScene {
        get {var game=GameStateManager.Instance;return game&&game.waveSpawner&&game.waveSpawner.Finishing;}
    }
    IEnumerator FinishShots(){
        float elapsed=0, speed=Time.timeScale;
        var arrows=FindObjectsByType<Projectile>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        var fire=FindObjectsByType<FireMageCombat>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        var skeletons=FindObjectsByType<Necromancer>(FindObjectsSortMode.None);
        var ice=FindObjectsByType<IceMageCombat>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        while(elapsed<5f){
            if(Time.timeScale<=0){yield return null;continue;}
            elapsed+=Time.unscaledDeltaTime;
            Time.timeScale=Mathf.SmoothStep(speed,1f,elapsed/.23f);
            if(elapsed>1.65f){
                bool moving=false;
                foreach(var p in arrows)if(p&&p.InFlight)moving=true;
                foreach(var f in fire)if(f&&f.InFlight)moving=true;
                foreach(var f in ice)if(f&&f.InFlight)moving=true;
                foreach(var n in skeletons)if(n&&n.ArrowsInFlight)moving=true;
                if(!moving)break;
            }
            yield return null;
        }
        Time.timeScale=1f;
    }
    private readonly System.Collections.Generic.List<Enemy> bosses=new System.Collections.Generic.List<Enemy>();

    private float fullWaveBarWidth;
    internal float FullBar37=>fullWaveBarWidth;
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
    }

    private bool battleStarted = false;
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
        Finishing=rosterComplete=false;
        IsWaveActive = false;
        if(chests)chests.End();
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
        Finishing=rosterComplete=false;
        IsWaveActive = false;
        if(chests)chests.End();
        StopAllCoroutines();
        ClearBattleObjects();
        enemiesAlive = 0;
        activeBoss = null; bosses.Clear();  spawnPhaseDone=false;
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
        nextBossAppearance=Mathf.Max(0,(currentWave-10)/bossEveryWaves);
        bosses.Clear();
        Finishing=rosterComplete=failedGoldSpawn=spawnPhaseDone=false;
        SummonSites.Reset();
        IsWaveActive = true;
        WaveBattleStats.Begin(currentWave);
        UpdateWaveText();

        Hero[] heroes = FindObjectsByType<Hero>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Hero hero in heroes)
            if (hero != null) hero.ResetUltimateForNewWave();
        foreach (Hero hero in heroes)
            if(hero && hero.isPurchased && hero.isInstalled)hero.RefreshCombatHud();

        float waveDuration = GetWaveDuration(currentWave);
        int enemiesToSpawn = GetEnemyCount(currentWave);
        if(!chests)chests=gameObject.AddComponent<WaveChest>();
        chests.Begin(this,waveDuration,ChestPayout(currentWave));
        int extra=SupportHero.ExtraEnemies;
        bool xpBoss=currentWave!=5&&SupportHero.RollBoss();
        int total=enemiesToSpawn+extra;

        float elapsed = 0f;
        int spawned = 0;
        float spawnStep = total > 0
            ? waveDuration / total
            : waveDuration;

        SetWaveBarColor(normalWaveColor);
        SetWaveBar(1f);

        while (elapsed < waveDuration)
        {
            while (spawned < total && elapsed >= spawnStep * spawned)
            {
                SpawnWithExtra(spawned,enemiesToSpawn,total);
                spawned++;
                if(spawned==total&&!xpBoss&&!IsBossWave(currentWave))rosterComplete=true;
            }

            if(Finishing)break;
            elapsed += Time.deltaTime;
            SetWaveBar(1f - (elapsed / waveDuration));
            yield return null;
        }

        while (spawned < total)
        {
            SpawnWithExtra(spawned,enemiesToSpawn,total);
            spawned++;
        }

        SetWaveBar(0f);

        if (IsBossWave(currentWave))
        {
            SpawnBoss(WaveBattleStats.BossSource.Wave);
            SpawnBossEscort(currentWave);
        }

        if(xpBoss)SpawnBoss(WaveBattleStats.BossSource.Lorekeeper);
        spawnPhaseDone=true;
        while(battleStarted)
        {
            if(Finishing)break;
            TrySpawnGoldBoss();
            if(enemiesAlive<=0&&(currentWave==5||!SupportHero.BossPending||failedGoldSpawn))break;
            yield return null;
        }

        if(chests)chests.End();
        if(!Finishing){Finishing=true;KeepAudio.Orc(true);}
        WaveBattleStats.EndClock();
        var game=GameStateManager.Instance;
        if(game)game.GetComponent<BattleResultsUI>()?.PreviewVictory(currentWave);
        foreach(var t in FindObjectsByType<ThunderCombat>(FindObjectsSortMode.None))t.ResetCombat();
        foreach(var v in FindObjectsByType<VoidSummoner>(FindObjectsSortMode.None))v.ResetWave();
        foreach(var s in FindObjectsByType<ShadowMage>(FindObjectsSortMode.None))s.ResetWave();
        yield return FinishShots();
        Finishing=rosterComplete=false;
        IsWaveActive=false;
        lastCompletedWave = currentWave;

        if (GameStateManager.Instance == null) ResetCombatStateAfterWave();

        OnWaveCompleted?.Invoke(lastCompletedWave);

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
        Castle castle = FindAnyObjectByType<Castle>();
        if (castle != null)
            castle.RestoreToFull();

        Hero[] heroes = FindObjectsByType<Hero>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Hero hero in heroes)
            if (hero != null) hero.ResetCombatStateAfterWave();

        CityArcherUnit[] archers = FindObjectsByType<CityArcherUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (CityArcherUnit archer in archers)
            if (archer != null) archer.ResetCombatStateAfterWave();

    }

    WaveChest chests;
    int ChestPayout(int wave)
    {
        GetSpawnChances(wave,out float normal,out float fast,out float tank);
        double mean=8d*normal+5d*fast+15d*tank;
        double total=GetEnemyCount(wave)*mean;
        if(IsBossWave(wave))total+=100d+(wave==10?60d:(wave==20?8:10)*mean);
        int tier=Mathf.Max(0,wave-10)/10;
        return (int)System.Math.Floor(total*(1+.05*tier)*.5+.50001);
    }

    float GetWaveDuration(int wave)
    {
        if (wave < 100)
        {
            float t = Mathf.InverseLerp(1f, 99f, wave);
            return Mathf.Lerp(firstWaveDuration, wave99Duration, t);
        }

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

        if (wave <= 30)
            return 30 + (wave - 11) * 5;

        if (wave <= 60)
            return 131 + (wave - 31) * 6;

        if (wave <= 80)
            return 312 + (wave - 61) * 7;

        if (wave <= 90)
            return 453 + (wave - 81) * 8;

        if (wave <= 100)
            return 534 + (wave - 91) * 9;

        return 615;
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

        normalChance = 0.50f;
        fastChance = 0.35f;
        tankChance = 0.15f;
    }

    bool IsBossWave(int wave)
    {
        return wave>=10 && wave%bossEveryWaves==0;
    }

    void SpawnWithExtra(int index,int normal,int total)
    {
        bool bonus=(long)(index+1)*(total-normal)/total>(long)index*(total-normal)/total;
        if(!bonus){SpawnEnemyForWave(currentWave);return;}
        var options=new System.Collections.Generic.List<GameObject>();
        if(GetNormalPrefab()!=null)options.Add(GetNormalPrefab());
        if(FastPrefab!=null)options.Add(FastPrefab);
        if(TankPrefab!=null)options.Add(TankPrefab);
        if(options.Count>0)SpawnEnemy(options[Random.Range(0,options.Count)]);
    }
    void TrySpawnGoldBoss(){
        if(currentWave==5||!spawnPhaseDone||failedGoldSpawn||!SupportHero.BossPending)return;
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
            enemy.ApplyBalance(currentWave, kind, false);
            enemiesAlive++;
        }
    }

    void SpawnBossEscort(int wave)
    {
        if (wave == 10)
        {
            for (int i = 0; i < 4; i++)
                SpawnEnemy(TankPrefab != null ? TankPrefab : GetNormalPrefab());

            return;
        }

        int escortCount = wave == 20 ? 8 : 10;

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
        int laneCount=RoadDepth.LaneCount(this);
        int mid=laneCount/2;
        float row=RoadDepth.LaneY(this,mid);
        for(int i=0;i<laneCount;i++){
            int pos=(mid+i*(laneCount/2))%laneCount;
            if(laneCount%2==0)pos=(mid+i)%laneCount;
            row=RoadDepth.LaneY(this,pos);
            bool taken=false;
            foreach(var other in bosses)
                if(other && RoadDepth.NearestLane(this,other.GroundFeetY)==pos){taken=true;break;}
            if(!taken)break;
        }
        spawnPosition.y=row;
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
            EnemyAppearance kind=(nextBossAppearance++&1)==0?EnemyAppearance.BossA:EnemyAppearance.BossB;
            boss.SetAppearance(kind,this);
            boss.PlaceInLane(spawnPosition.y);
            if(camera&&camera.orthographic){
                float edge=camera.transform.position.x+camera.orthographicSize*camera.aspect;
                float margin=.12f+bosses.Count*.45f;
                boss.transform.position+=Vector3.right*(edge+margin-boss.DisplayBounds.min.x);
                boss.EnterRoad(edge);
            }
            boss.ApplyBalance(currentWave, kind, true);
            activeBoss = boss;bosses.Add(boss); 
            enemiesAlive++;

            SetWaveBarColor(bossWaveColor);
            UpdateBossHealth(boss.currentHealth,boss.maxHealth);
            WaveBattleStats.BossSpawned(source);
            Debug.Log("Босс создан #"+boss.GetEntityId()+" · Волна "+currentWave+" · "+source,boss);
            return true;
        }
        Destroy(bossObject);
        return false;
    }

    public void EnemyDied(Enemy enemy)
    {
        enemiesAlive = Mathf.Max(0, enemiesAlive - 1);
        if(IsWaveActive&&enemiesAlive==0&&(spawnPhaseDone||rosterComplete)
            &&(currentWave==5||!SupportHero.BossPending||failedGoldSpawn))Finishing=true;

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
