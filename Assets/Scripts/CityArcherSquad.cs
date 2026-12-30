using UnityEngine;

[System.Serializable]
public class CityArcherSquad
{
    public string squadName = "Городские лучники";

    [Header("Progress")]
    public bool purchased = false;
    [Tooltip("Отряд снят с поля; покупка и уровень сохраняются.")] public bool removed = false;
    [Min(0)] public int level = 0;
    [Range(0, 10)] public int archerCount = 0;

    [Header("Base stats of ONE archer")]
    public const int LevelCap = 300;
    public float baseDamage = 10f;
    [Tooltip("Полный интервал между выстрелами одного городского лучника.")]
    public float attackInterval = 0.8f;
    public float projectileSpeed = 8f;

    [Header("Critical hit of EACH archer")]
    [Range(0f, 1f)] public float critChance = 0.01f;
    [Min(1f)] public float critMultiplier = 2f;

    [Header("Upgrade - balance in Inspector")]
    public float damagePerLevelAfterTenArchers = 1f;
    [System.NonSerialized] public bool IsActiveInBattle;

    public float DamagePerArcher
    {
        get
        {
            int damageLevels = Mathf.Max(0, Mathf.Min(level, LevelCap) - 10);
            return baseDamage + damageLevels * damagePerLevelAfterTenArchers;
        }
    }

    public float AttackCooldown => Mathf.Max(0.01f, attackInterval);
    public float ProjectileSpeed => projectileSpeed;

    public int CurrentCost=>PriceAt(level);
    public int PriceAt(int level)
    {

        return ArcherPricing.Next(level);
    }

    public bool TryBuyOrUpgrade()
    {
        if (level >= LevelCap || PlayerProgress.Instance == null || !PlayerProgress.Instance.SpendGold(CurrentCost))
            return false;

        if (!purchased)
        {
            purchased = true;
            level = 1;
            archerCount = 1;
            return true;
        }

        level++;
        if (archerCount < 10)
            archerCount++;

        return true;
    }
}

internal static class ArcherPricing
{
    internal static int Next(int level)
    {
        if(level<0||level>=300)return 0;
        int n=level+1;
        if(n<=10)return 10*n;
        if(n<=20)return 100*(n-9);
        if(n<=100)return 1000*(n-19);
        if(n<=200)return 81000+2000*(n-100);
        return 281000+4000*(n-200);
    }
}
