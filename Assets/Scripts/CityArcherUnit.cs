using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class CityArcherUnit : MonoBehaviour
{
    [Header("Runtime")]
    public CityArcherSquad squad;
    public GameObject projectilePrefab;
    public Transform firePoint;

    [Header("Attack animation")]
    [Tooltip("Обычное спокойное состояние лучника.")]
    public Sprite readySprite;
    [Tooltip("Лучник с натянутым луком и заряженной стрелой.")]
    public Sprite aimSprite;
    [Tooltip("Сколько держать натянутый лук перед появлением отдельной стрелы.")]
    public float drawTime = 0.25f;
    [Tooltip("Небольшая пауза после выстрела перед возвратом в Ready.")]
    public float releaseTime = 0.08f;

    private float attackTimer;
    private bool isAttacking;
    private SpriteRenderer spriteRenderer;

    ArcherSkin rig;
    public bool Rigged=>rig!=null;
    public void PrepareRig(SpriteRenderer source)
    {
        if(!Application.isPlaying || rig!=null)return;
        var pose=ArcherSkin.Guard;
        if(!pose)pose=UIPortraitTrim.Visible(aimSprite?aimSprite:readySprite);
        if(!pose)return;
        rig=ArcherSkin.Create(source,pose);
        if(rig!=null)source.sprite=pose;
    }
    void LateUpdate(){if(Application.isPlaying)rig?.Tick();}

    void OnDestroy(){rig?.Dispose();}
    void Awake() => ApplyReadySprite();
    void OnEnable() => ApplyReadySprite();
    void OnValidate() => ApplyReadySprite();

    void ApplyReadySprite()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if(rig!=null)return;
        if (spriteRenderer != null && readySprite != null && (!Application.isPlaying || !isAttacking))
            spriteRenderer.sprite = readySprite;
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
            ApplyReadySprite();
            return;
        }

        // Таймер должен идти и во время анимации. Иначе draw/release
        // прибавлялись сверху к AttackCooldown и фактическая стрельба была медленнее.
        attackTimer -= Time.deltaTime;

        if (squad == null || !squad.IsActiveInBattle || isAttacking)
            return;
        if (attackTimer > 0f)
            return;

        Enemy target = EnemyRoster.Defend();
        if (target == null)
            return;

        StartCoroutine(AttackRoutine(target));
        // AttackCooldown — полный интервал между выстрелами одного лучника.
        attackTimer = Mathf.Max(0.01f, squad.AttackCooldown);
    }

    IEnumerator AttackRoutine(Enemy target)
    {
        isAttacking = true;

        if (rig==null && spriteRenderer != null && aimSprite != null)
            spriteRenderer.sprite = aimSprite;

        // Анимация укладывается внутрь cooldown и не снижает фактическую скорострельность.
        float totalCadence = Mathf.Max(0.01f, squad != null ? squad.AttackCooldown : 1f);
        float effectiveDrawTime = Mathf.Min(Mathf.Max(0f, drawTime), totalCadence * 0.60f);
        float remainingForRelease = Mathf.Max(0f, totalCadence - effectiveDrawTime);
        float effectiveReleaseTime = Mathf.Min(Mathf.Max(0f, releaseTime), remainingForRelease);

        rig?.Draw(effectiveDrawTime,Mathf.Min(.29f,remainingForRelease));
        if (effectiveDrawTime > 0f)
            yield return new WaitForSeconds(effectiveDrawTime);

        target=EnemyRoster.Defend();

        if (target != null && !target.IsDead)
        {
            rig?.Release();
            Shoot(target);
        }
        else {attackTimer=0;rig?.Rest();}

        if (effectiveReleaseTime > 0f)
            yield return new WaitForSeconds(effectiveReleaseTime);

        if (rig==null && spriteRenderer != null && readySprite != null)
            spriteRenderer.sprite = readySprite;

        isAttacking = false;
    }

    public void ResetCombatStateAfterWave()
    {
        if (!Application.isPlaying) return;

        rig?.Rest();
        StopAllCoroutines();
        isAttacking = false;
        attackTimer = 0f;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (rig==null && spriteRenderer != null && readySprite != null)
            spriteRenderer.sprite = readySprite;
    }

    void Shoot(Enemy target)
    {
        if (target == null || projectilePrefab == null)
            return;

        Vector3 spawnPosition = rig!=null ? rig.ArrowOrigin : (firePoint != null ? firePoint.position : transform.position);
        float damage = squad.DamagePerArcher;
        bool critical = Random.value < Mathf.Clamp01(squad.critChance);
        if (critical)
            damage *= Mathf.Max(1f, squad.critMultiplier);

        damage = target.PrepareIncomingDamage(damage, false, true, out CombatHitFlags outcome);
        if (critical && damage > 0f) outcome |= CombatHitFlags.Critical;
        target.ReserveIncomingDamage(damage);

        GameObject arrow = Projectile.Rent(projectilePrefab,spawnPosition,Quaternion.identity,0);
        Projectile projectile = arrow.GetComponent<Projectile>();
        if (projectile != null)
            projectile.SetTarget(target, damage, squad.ProjectileSpeed, null, outcome, this);
        else {target.ReleaseIncomingDamage(damage);Destroy(arrow);}
    }
}
