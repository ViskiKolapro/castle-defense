using TMPro;
using UnityEngine;

public class PlayerProgress : MonoBehaviour
{
    public static PlayerProgress Instance { get; private set; }

    [Header("Save System")]
    [Tooltip("OFF = developer/testing mode: save is neither loaded nor written. ON = normal player persistence.")]
    public bool enablePersistentSave = false;
    [Tooltip("Developer button-like switch: enable before Play to delete the current local save once, then it turns itself off.")]
    public bool resetSaveOnPlay = false;

    [Header("Currency")]
    public long gold = 0;
    public int emeralds = 0;

    [Header("Experience")]
    public int level = 1;
    public int currentExperience = 0;
    public int baseExperienceToLevel = 100;
    public int experienceIncreasePerLevel = 50;

    [Header("UI")]
    public TMP_Text goldText;
    public TMP_Text emeraldText;
    public TMP_Text levelText;
    public RectTransform xpFill;

    private float fullXpBarWidth;
    private Vector2 fullXpBarPosition;
    private long lastInspectorGold = long.MinValue;
    private int lastInspectorEmeralds = int.MinValue;
    private int lastInspectorLevel = int.MinValue;
    private int lastInspectorExperience = int.MinValue;

    public int ExperienceToNextLevel =>
        baseExperienceToLevel + (level - 1) * experienceIncreasePerLevel;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (GetComponent<SaveSystem>() == null)
            gameObject.AddComponent<SaveSystem>();
    }

    void Start()
    {
        if (xpFill != null)
        {
            fullXpBarWidth = xpFill.sizeDelta.x;
            fullXpBarPosition = xpFill.anchoredPosition;
        }

        UpdateUI();
        CacheInspectorValues();
        CastleUITheme.Hud(this);
    }

    void Update()
    {
        if(pendingRewards)return;
        if (gold != lastInspectorGold || emeralds != lastInspectorEmeralds ||
            level != lastInspectorLevel || currentExperience != lastInspectorExperience)
        {
            UpdateUI();
            CacheInspectorValues();
        }
    }

    void CacheInspectorValues()
    {
        lastInspectorGold = gold;
        lastInspectorEmeralds = emeralds;
        lastInspectorLevel = level;
        lastInspectorExperience = currentExperience;
    }

    bool pendingRewards;
    void LateUpdate(){if(pendingRewards)UpdateUI();}
    const long Precision = 2000000L;
    [System.NonSerialized] public long goldCarry, xpCarry, markedGoldCarry, markedXpCarry;
    static int Pay(double amount, ref long carry)
    {
        long total=carry+(long)System.Math.Round(amount*Precision);
        carry=total%Precision;
        return (int)System.Math.Min(int.MaxValue,total/Precision);
    }
    public int CollectReward(double amount,bool money,bool marked,out int ordinary)
    {
        double regular=SupportHero.ExactReward(amount,money,false);
        ordinary=money ? Pay(regular,ref goldCarry) : Pay(regular,ref xpCarry);
        if(!marked)return ordinary;
        double bonus=SupportHero.ExactReward(amount,money,true)-regular;
        return ordinary+(money ? Pay(bonus,ref markedGoldCarry) : Pay(bonus,ref markedXpCarry));
    }

    public void AddGold(int amount)
    {
        long added = System.Math.Min(System.Math.Max(0, amount), long.MaxValue - System.Math.Max(0L,gold));
        gold += added;
        WaveBattleStats.Reward(added, 0, 0);
        pendingRewards=true;
    }

    public void AddEmeralds(int amount)
    {
        emeralds += Mathf.Max(0, amount);
        WaveBattleStats.Reward(0, 0, Mathf.Max(0,amount));
        pendingRewards=true;
    }

    public void AddExperience(int amount)
    {
        currentExperience += Mathf.Max(0, amount);
        WaveBattleStats.Reward(0, Mathf.Max(0,amount), 0);

        while (currentExperience >= ExperienceToNextLevel)
        {
            int needed = ExperienceToNextLevel;
            currentExperience -= needed;
            level++; KeepAudio.Play("level");
        }

        pendingRewards=true;
    }

    public bool SpendGold(int amount)=>SpendBatch(amount);
    internal bool SpendBatch(long amount)
    {
        if (amount < 0 || gold < amount)
            return false;

        gold -= amount; KeepAudio.Play("coins");
        UpdateUI();
        return true;
    }

    public bool SpendEmeralds(int amount)
    {
        if (amount < 0 || emeralds < amount)
            return false;

        emeralds -= amount; KeepAudio.Play("gems");
        UpdateUI();
        return true;
    }

    public void RefreshUI() => UpdateUI();

    void UpdateUI()
    {
        pendingRewards=false;CacheInspectorValues();
        if (goldText != null)
            goldText.text = CastleUITheme.Compact(gold);

        if (emeraldText != null)
            emeraldText.text = CastleUITheme.Compact(emeralds);

        if (levelText != null)
            levelText.text = "LVL " + level;

        UpdateXpBar();
    }

    void UpdateXpBar()
    {
        if (xpFill == null)
            return;

        float normalized = ExperienceToNextLevel > 0
            ? (float)currentExperience / ExperienceToNextLevel
            : 0f;

        normalized = Mathf.Clamp01(normalized);

        float newWidth = fullXpBarWidth * normalized;

        Vector2 size = xpFill.sizeDelta;
        size.x = newWidth;
        xpFill.sizeDelta = size;

        Vector2 position = fullXpBarPosition;
        position.x -= xpFill.pivot.x * (fullXpBarWidth - newWidth);
        xpFill.anchoredPosition = position;
    }
}
