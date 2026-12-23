using System.Collections;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("Flight")]
    public float speed = 8f;
    [Tooltip("Общий множитель скорости полёта стрел. 1.4 = на 40% быстрее.")]
    public float flightSpeedMultiplier = 1.68f;
    public float arcHeight = 0.35f;
    public float hitDistance = 0.15f;

    [Header("Rendering")]
    [Tooltip("Стрела должна рисоваться поверх героев.")]
    public int sortingOrder = 30;

    [Header("Missed arrow")]
    public float stuckLifetime = 2f;
    public float fadeDuration = 1f;

    private Enemy target;
    private Component feedbackAttacker;
    private string statsSource, statsOwner;
    private bool thunder, thunderSpirit, thunderUpgraded;
    private float thunderOwnerDamage, thunderRadius;
    public void SetThunder(Enemy enemy,float prepared,float ownerDamage,float shotSpeed,CombatHitFlags flags,bool upgraded,bool spirit,float radius,Sprite bolt,Material material,float glow,Component attacker=null,string ownerName=null)
    {
        thunder=true; thunderSpirit=spirit; thunderUpgraded=upgraded;
        thunderOwnerDamage=ownerDamage; thunderRadius=radius;
        var sr=GetComponent<SpriteRenderer>();
        if(sr!=null && bolt!=null) {
            float width=sr.sprite!=null ? sr.sprite.bounds.size.x*Mathf.Abs(transform.localScale.x):0.35f;
            float scale=width/Mathf.Max(0.001f,bolt.bounds.size.x);
            transform.localScale=new Vector3(scale,scale,transform.localScale.z);
            sr.sprite=bolt;
            ThunderFx.AddGlow(sr,glow,spirit);
            ThunderFx.AddTrail(gameObject,sr,material,spirit);
        }
        SetTarget(enemy,prepared,shotSpeed,null,flags,attacker);
        statsOwner=ownerName;
    }
    private bool piercing;
    private bool empoweredPiercing;
    private Vector2 piercingDirection;
    private float piercingDistance;
    private int piercingHits;
    // The first PHYSICAL contact consumes evasion/miss eligibility even if that target dodges.
    private bool firstContactResolved;
    private bool piercingCritical;
    private CombatHitFlags preparedOutcome;
    
    private System.Collections.Generic.HashSet<Enemy> pierced;
    private System.Collections.Generic.List<PiercingCombat.Hit> piercingContacts;
    public void SetPiercing(Vector2 direction, float shotDamage, float flightSpeed, bool empowered, Sprite upgradedBolt, Material trailMaterial, bool critical = false, Component attacker = null)
    {
        feedbackAttacker=attacker;
        statsSource=WaveBattleStats.Source(attacker, false);
        piercing = launched = true;
        empoweredPiercing = empowered;
        firstContactResolved = false;
        piercingHits = 0;
        piercingCritical = critical;
        piercingDirection = direction.normalized;
        damage = shotDamage;
        speed = Mathf.Max(0.01f, flightSpeed);
        pierced = new System.Collections.Generic.HashSet<Enemy>();
        piercingContacts = new System.Collections.Generic.List<PiercingCombat.Hit>();
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        SpriteRenderer main = GetComponent<SpriteRenderer>();
        if (main != null)
        {
            if (empowered && upgradedBolt != null)
            {
                float width = main.sprite != null ? main.sprite.bounds.size.x * Mathf.Abs(transform.localScale.x) : 0.35f;
                float scale = width * 1.15f / Mathf.Max(0.001f, upgradedBolt.bounds.size.x);
                transform.localScale = new Vector3(scale, scale, transform.localScale.z);
                main.sprite = upgradedBolt;
            }
            GameObject glow = new GameObject("MetallicGlow");
            glow.transform.SetParent(transform, false);
            glow.transform.localScale = new Vector3(1.05f, 1.3f, 1f);
            var g = glow.AddComponent<SpriteRenderer>();
            g.sprite = main.sprite;
            g.sharedMaterial = main.sharedMaterial;
            g.color = new Color(0.9f, 0.96f, 1f, empowered ? 0.55f : 0.4f);
            g.sortingLayerID = main.sortingLayerID;
            g.sortingOrder = main.sortingOrder - 1;
            if (trailMaterial != null && trailMaterial.shader != null && trailMaterial.shader.isSupported)
            {
                var trail = gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = trailMaterial;
                trail.time = empowered ? 0.14f : 0.10f;
                trail.startWidth = empowered ? 0.065f : 0.045f;
                trail.endWidth = 0f;
                trail.startColor = new Color(0.9f, 0.95f, 1f, 0.8f);
                trail.endColor = new Color(0.55f, 0.65f, 0.76f, 0f);
                trail.minVertexDistance = 0.02f;
                trail.sortingLayerID = main.sortingLayerID;
                trail.sortingOrder = main.sortingOrder - 1;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
            }
        }
        arrowSprites = GetComponentsInChildren<SpriteRenderer>(true);
        arrowTrails = GetComponentsInChildren<TrailRenderer>(true);
        ApplyFlightSorting();
    }

    void LateUpdate()
    {
        if (!piercing || !launched || finished || Time.deltaTime <= 0f) return;
        Vector2 from = transform.position;
        Vector2 to = from + piercingDirection * speed * Time.deltaTime;
        PiercingCombat.GetHits(from, to, pierced, piercingContacts);
        foreach (var hit in piercingContacts)
        {
            Enemy enemy = hit.enemy;
            if (enemy == null || enemy.IsDead || !pierced.Add(enemy)) continue;
            bool firstContact = !firstContactResolved;
            firstContactResolved = true;
            // After the first physical contact both miss and dodge are impossible,
            // but damage reduction by block still works. Keep the old +20% / stun
            // rule based on previous successful damaging hits.
            bool secondary = piercingHits > 0;
            float prepared = enemy.PrepareIncomingDamage(
                damage * (empoweredPiercing && secondary ? 1.2f : 1f),
                !firstContact, firstContact, out CombatHitFlags outcome);
            if (piercingCritical && prepared > 0f) outcome |= CombatHitFlags.Critical;
            ShowImpactFeedback(enemy,outcome);
            float actual = enemy.TakePreparedDamage(prepared, statsSource);
            if (actual <= 0f) continue;
            piercingHits++;
            if (empoweredPiercing && secondary && !enemy.IsDead) enemy.ApplyStun(0.2f);
            PiercingSpark.Burst(Vector2.Lerp(from, to, hit.fraction), piercingDirection, enemy.GetComponent<SpriteRenderer>(), empoweredPiercing);
        }
        transform.position = new Vector3(to.x, to.y, transform.position.z);
        piercingDistance += Vector2.Distance(from, to);
        Camera cam = Camera.main;
        Vector3 viewport = cam != null ? cam.WorldToViewportPoint(transform.position) : Vector3.zero;
        if (piercingDistance > 60f || (cam != null && (viewport.x > 1.12f || viewport.y > 1.12f || viewport.y < -0.12f)))
        {
            finished = true;
            Destroy(gameObject);
        }
    }
    private float damage;
    private Hero sourceHero;
    private bool launched;
    private bool finished;
    private Vector3 lastKnownTargetPosition;
    private Vector3 previousPosition;
    private float travelled;
    private float initialDistance;
    private SpriteRenderer[] arrowSprites;
    private TrailRenderer[] arrowTrails;
    private int groundLayerId;
    private int groundEnemyOrder;
    private bool groundSortingKnown;

    public void SetTarget(Enemy newTarget, float newDamage, float newSpeed, Hero source = null, CombatHitFlags outcome = CombatHitFlags.None, Component attacker = null)
    {
        target = newTarget;
        sourceHero = source;
        feedbackAttacker=attacker!=null?attacker:source;
        statsSource=WaveBattleStats.Source(feedbackAttacker, thunderSpirit);
        preparedOutcome = outcome;
        // Normal and thunder shots roll before launch, so show a miss on the
        // actual shooter immediately, even if that enemy dies before arrival.
        if((preparedOutcome&CombatHitFlags.Miss)!=0&&feedbackAttacker!=null)
        {
            CombatFeedback.Show(feedbackAttacker,CombatHitFlags.Miss);
            preparedOutcome&=~CombatHitFlags.Miss;
        }
        damage = newDamage;
        speed = newSpeed * Mathf.Max(0.01f, flightSpeedMultiplier);
        launched = true;
        previousPosition = transform.position;
        arrowSprites = GetComponentsInChildren<SpriteRenderer>(true);
        arrowTrails = GetComponentsInChildren<TrailRenderer>(true);
        ApplyFlightSorting();

        if (target != null)
        {
            ConsiderEnemySorting(target.gameObject);
            lastKnownTargetPosition = target.transform.position;
            initialDistance = Mathf.Max(0.01f, Vector2.Distance(transform.position, lastKnownTargetPosition));
        }
    }

    void Update()
    {
        if (!launched || finished || piercing || Time.deltaTime <= 0f)
            return;

        bool targetAlive = target != null && !target.IsDead;
        if (targetAlive)
            lastKnownTargetPosition = target.transform.position;

        Vector3 before = transform.position;
        Vector3 flatNext = Vector3.MoveTowards(
            transform.position,
            lastKnownTargetPosition,
            speed * Time.deltaTime
        );

        travelled += Vector2.Distance(before, flatNext);
        float t = Mathf.Clamp01(travelled / initialDistance);
        float arc = Mathf.Sin(t * Mathf.PI) * arcHeight;

        transform.position = new Vector3(flatNext.x, flatNext.y + arc * Time.deltaTime * 4f, flatNext.z);
        RotateAlongFlight();

        if (Vector2.Distance(transform.position, lastKnownTargetPosition) <= hitDistance)
        {
            if (targetAlive)
            {
                target.ReleaseIncomingDamage(damage);
                ShowImpactFeedback(target,preparedOutcome);
                float actualDamage = target.TakePreparedDamage(damage, statsSource, thunderSpirit, null, statsOwner);
                if (sourceHero != null) sourceHero.OnProjectileHit(target, actualDamage);
                if (thunder && actualDamage > 0f) ThunderCombat.Impact(target,thunderOwnerDamage,thunderUpgraded,thunderSpirit,thunderRadius,statsSource,statsOwner);
                if (actualDamage <= 0f)
                    StickInGround();
                else
                {
                    finished = true;
                    Destroy(gameObject);
                }
            }
            else
            {
                StickInGround();
            }
        }
    }

    void ShowImpactFeedback(Enemy target,CombatHitFlags flags)
    {
        // Penetrating bolts resolve at the first physical contact instead
        // of at launch. The miss indicator still belongs to their shooter.
        if((flags&CombatHitFlags.Miss)!=0&&feedbackAttacker!=null) {
            CombatFeedback.Show(feedbackAttacker,CombatHitFlags.Miss);
            flags&=~CombatHitFlags.Miss;
        }
        CombatFeedback.Show(target,flags);
    }

    void RotateAlongFlight()
    {
        Vector3 direction = transform.position - previousPosition;
        previousPosition = transform.position;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void ApplyFlightSorting()
    {
        if (arrowSprites.Length == 0) return;
        SpriteRenderer main = GetComponent<SpriteRenderer>();
        if (main == null) main = arrowSprites[0];
        int originalOrder = main.sortingOrder;
        int layer = main.sortingLayerID;
        int offset = sortingOrder - originalOrder;
        // Move the whole arrow visual together: preserve relative glow/trail order.
        foreach (SpriteRenderer visual in arrowSprites)
            if (visual != null && visual.sortingLayerID == layer)
                visual.sortingOrder += offset;
        foreach (TrailRenderer trail in arrowTrails)
        {
            if (trail == null) continue;
            if (trail.sortingLayerID == layer) trail.sortingOrder += offset;
            // Projectile owns its lifetime, not the optional trail.
            trail.autodestruct = false;
        }
    }

    void ConsiderEnemySorting(GameObject enemyObject)
    {
        if (enemyObject == null) return;
        SpriteRenderer body = enemyObject.GetComponent<SpriteRenderer>();
        if (body == null) body = enemyObject.GetComponentInChildren<SpriteRenderer>(true);
        if (body == null) return;
        int layerValue = SortingLayer.GetLayerValueFromID(body.sortingLayerID);
        int previousLayerValue = SortingLayer.GetLayerValueFromID(groundLayerId);
        if (!groundSortingKnown || layerValue < previousLayerValue ||
            (layerValue == previousLayerValue && body.sortingOrder < groundEnemyOrder))
        {
            groundLayerId = body.sortingLayerID;
            groundEnemyOrder = body.sortingOrder;
            groundSortingKnown = true;
        }
    }

    void ApplyGroundSorting()
    {
        // Use all enemy types, including the next wave's enemies, rather than an
        // arbitrary negative order that could put an arrow behind the entire map.
        WaveSpawner waves = FindAnyObjectByType<WaveSpawner>();
        if (waves != null)
        {
            ConsiderEnemySorting(waves.enemyPrefab);
            ConsiderEnemySorting(waves.bossPrefab);
            if (waves.additionalEnemyPrefabs != null)
                foreach (GameObject prefab in waves.additionalEnemyPrefabs)
                    ConsiderEnemySorting(prefab);
        }

        int order = Mathf.Min(RoadDepth.GroundOrder, groundSortingKnown ? Mathf.Max(-32768, groundEnemyOrder - 1) : sortingOrder - 1);
        SpriteRenderer main = GetComponent<SpriteRenderer>();
        if (main == null && arrowSprites.Length > 0) main = arrowSprites[0];
        int mainOrder = main != null ? main.sortingOrder : sortingOrder;
        foreach (SpriteRenderer visual in arrowSprites)
        {
            if (visual == null) continue;
            int relativeOrder = Mathf.Min(0, visual.sortingOrder - mainOrder);
            if (groundSortingKnown) visual.sortingLayerID = groundLayerId;
            visual.sortingOrder = Mathf.Max(-32768, order + relativeOrder);
        }
        foreach (TrailRenderer trail in arrowTrails)
        {
            if (trail == null) continue;
            if (groundSortingKnown) trail.sortingLayerID = groundLayerId;
            trail.sortingOrder = order;
            trail.emitting = false;
        }
    }

    void StickInGround()
    {
        if (finished)
            return;

        finished = true;
        ApplyGroundSorting();
        StartCoroutine(FadeAndDestroy());
    }

    IEnumerator FadeAndDestroy()
    {
        float visibleTime = Mathf.Max(0f, stuckLifetime - fadeDuration);
        if (visibleTime > 0f)
            yield return new WaitForSeconds(visibleTime);

        if (arrowSprites.Length == 0 || fadeDuration <= 0f)
        {
            Destroy(gameObject);
            yield break;
        }

        Color[] startColors = new Color[arrowSprites.Length];
        for (int i = 0; i < arrowSprites.Length; i++)
            if (arrowSprites[i] != null) startColors[i] = arrowSprites[i].color;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float fraction = Mathf.Clamp01(elapsed / fadeDuration);
            for (int i = 0; i < arrowSprites.Length; i++)
            {
                if (arrowSprites[i] == null) continue;
                Color c = startColors[i];
                c.a *= 1f - fraction;
                arrowSprites[i].color = c;
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    void OnDestroy()
    {
        // A cancelled shot (e.g. on leaving battle) must not leave reserved damage.
        if (launched && !finished && target != null)
            target.ReleaseIncomingDamage(damage);
    }
}
