using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HeroPanelController : MonoBehaviour
{
    public static bool IsModalOpen { get; private set; }
    private static HeroPanelController activePanel;
    [Header("Hero")]
    public Hero bowMaster;
    public Hero victoria;
    public Hero crossbowman;
    [HideInInspector] public Hero fireMage;
    [HideInInspector] public Hero iceMage,stormMage,voidHero,necroHero,beastHero,shadeCasterHero;
    public HeroSlotManager heroSlotManager;

    [Header("Hero List")]
    [Tooltip("Правая панель со списком героев. Можно подключить позже.")]
    public GameObject heroListPanel;

    [Header("Texts")]
    public TMP_Text heroNameText;
    public TMP_Text heroLevelText;
    public TMP_Text heroDamageText;
    public TMP_Text upgradeCostText;

    [Header("Buttons")]
    public Button installButton;
    public TMP_Text installButtonText;
    public Button upgradeButton;
    public TMP_Text upgradeButtonText;
    [Tooltip("Показывается для героев, у которых уже есть дерево эволюций.")]
    public Button evolutionButton;

    private Hero selectedHero;
    private int selectedEmptySlot = 0;
    private Image panelBackground;
    private GameObject modalBlocker;
    private RectTransform panelRect;
    private Coroutine panelAnimation;

    void Awake()
    {
        if (gameObject.name != "HeroPanel")
        {
            enabled = false;
            return;
        }

        activePanel = this;
        panelRect = transform as RectTransform;
        panelBackground = GetComponent<Image>();
        EnsureModalBlocker();
        FindAndHookEvolutionButton();
    }

    void Start()
    {
        panelBackground = GetComponent<Image>();
        FindAndHookEvolutionButton();

        if (installButton != null)
            installButton.onClick.AddListener(InstallOrRemoveSelectedHero);

        if (upgradeButton != null)
        {
            upgradeButton.onClick.AddListener(UpgradeSelectedHero);
            
        }

        if(selectedEmptySlot==0 && !selectedHero)
        {
            selectedHero=bowMaster;
            Refresh();
            ClosePanel();
        }
        BowMasterEvolutionController evo = BowMasterEvolutionController.EnsureFor(this);
        if (evo != null) evo.ResetPanelsForPlay();
        VictoriaEvolutionController victoriaEvo = VictoriaEvolutionController.EnsureFor(this);
        if (victoriaEvo != null) victoriaEvo.ResetPanelsForPlay();
        CrossbowEvolutionController.EnsureFor(this);
    }

    public void OpenForHero(Hero hero)
    { KeepAudio.Play("hero");
        bool switching = gameObject.activeSelf;
        CityArcherPanelController.CloseAnyOpenPanel();
        CastleUpgradePanelController.CloseAnyOpenPanel();
        selectedHero = hero != null ? hero : bowMaster;
        selectedEmptySlot = 0;

        gameObject.SetActive(true);
        SetPanelBackgroundVisible(true);
        SetHeroListVisible(true);
        SetStatsVisible(true);
        SetModalState(true);
        Refresh();
        PlayPanelPulse(switching);
    }

    public void OpenPanel()
    {
        OpenForHero(bowMaster);
    }

    public void OpenForEmptySlot(int slotIndex)
    { KeepAudio.Play("slot");
        bool switching = gameObject.activeSelf;
        CityArcherPanelController.CloseAnyOpenPanel();
        CastleUpgradePanelController.CloseAnyOpenPanel();
        selectedEmptySlot = slotIndex;
        selectedHero = null;

        gameObject.SetActive(true);
        SetPanelBackgroundVisible(true);
        SetHeroListVisible(true);
        SetStatsVisible(false);
        CastleUITheme.HeroCard(this, null, true);
        SetModalState(true);
        PlayPanelPulse(switching);
    }

    public void SelectBowMasterFromList()
    {
        SelectHeroFromList(bowMaster);
    }

    public void SelectVictoriaFromList()
    {
        SelectHeroFromList(victoria);
    }

    public void SelectCrossbowmanFromList()
    {
        SelectHeroFromList(crossbowman);
    }

    public void SelectTestHeroFromList()
    {
        SelectHeroFromList(victoria);
    }

    public void SelectHeroFromList(Hero hero)
    { KeepAudio.Play("hero");
        if (hero == null)
            return;

        selectedHero = hero;
        SetPanelBackgroundVisible(true);
        SetStatsVisible(true);
        Refresh();
    }

    public void ClosePanel()
    {
        selectedHero = null;
        selectedEmptySlot = 0;

        SetHeroListVisible(false);
        SetModalState(false);
        gameObject.SetActive(false);
    }

    public void Refresh()
    {
        if (selectedHero == null)
            return;

        CastleUITheme.HeroCard(this, selectedHero, false);
        if (evolutionButton != null)
            evolutionButton.gameObject.SetActive(selectedHero == bowMaster || selectedHero == victoria || (selectedHero == crossbowman && crossbowman != null && crossbowman.CrossbowConfigured) || (selectedHero != null && selectedHero.IsFireMage && selectedHero.isPurchased && selectedHero.FireEvolutionConfigured) || (selectedHero!=null&&(selectedHero.IsBeast||selectedHero.IsShadeCaster||selectedHero.IsNecro||selectedHero.IsVoid||selectedHero.IsStorm||selectedHero.IsSupport||selectedHero.IsIceMage)&&selectedHero.isPurchased));

        if (heroNameText != null)
        {
            heroNameText.text = Hero.EnglishName(selectedHero.heroName);
            HeroClassBadges.Show(heroNameText,selectedHero);
        }

        if (heroLevelText != null)
            heroLevelText.text = "Уровень: " + selectedHero.heroLevel;

        if (heroDamageText != null)
        {
            string speed = selectedHero.EffectiveAttackCooldown.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            heroDamageText.text = "Урон: " + selectedHero.DisplayDamage.ToString("0.##") +
                "\nИнтервал атаки: " + speed + " с";
        }

        if (upgradeCostText != null)
            upgradeCostText.text = selectedHero.IsMaxLevel
                ? "MAX"
                : selectedHero.CurrentUpgradeCost.ToString();

        if (!selectedHero.isPurchased)
        {
            bool room=FreeSlotForPurchase()!=0;
            CastleUITheme.PriceButton(installButton,installButtonText,room?"Купить":"Нет места",selectedHero.BuyPrice,false,true);
            if (installButton != null)
                installButton.interactable = room && PlayerProgress.Instance != null &&
                    PlayerProgress.Instance.gold >= selectedHero.BuyPrice;

            if (upgradeButton != null)
                upgradeButton.gameObject.SetActive(false);

            if (upgradeCostText != null)
                upgradeCostText.gameObject.SetActive(false);

            return;
        }

        if (upgradeButton != null)
            upgradeButton.gameObject.SetActive(true);

        if (upgradeCostText != null)
        {
            upgradeCostText.gameObject.SetActive(false);
            upgradeCostText.text = selectedHero.IsMaxLevel
                ? "MAX"
                : selectedHero.CurrentUpgradeCost.ToString();
        }

        CastleUITheme.PriceButton(installButton,installButtonText,"",null);
        if (installButtonText != null)
        {
            if (selectedEmptySlot > 0)
                installButtonText.text = "Установить";
            else if (selectedHero.isInstalled)
                installButtonText.text = "Снять";
            else
                installButtonText.text = "Выбери слот";
        }

        if (installButton != null)
        {
            installButton.interactable =
                (selectedEmptySlot > 0 && heroSlotManager != null &&
                 heroSlotManager.IsSlotUnlocked(selectedEmptySlot) &&
                 (!heroSlotManager.IsSlotOccupied(selectedEmptySlot) ||
                  selectedHero.installedSlot == selectedEmptySlot)) ||
                (selectedEmptySlot == 0 && selectedHero.isInstalled);
        }

        CastleUITheme.PriceButton(upgradeButton,upgradeButtonText,selectedHero.IsMaxLevel?"MAX":"Улучшить",null);

        if (upgradeButton != null)
            upgradeButton.interactable = !selectedHero.IsMaxLevel;
    }

    void UpgradeSelectedHero()
    {
        if (selectedHero == null)
            return;

        if(selectedHero.isPurchased&&!selectedHero.IsMaxLevel)UpgradePacks.ForHero(this,selectedHero);
    }

    void InstallOrRemoveSelectedHero()
    {
        if (selectedHero == null)
            return;

        if (!selectedHero.isPurchased)
        {
            var progress=PlayerProgress.Instance;
            int slot=FreeSlotForPurchase();
            if(slot==0||!progress||!progress.SpendGold(selectedHero.BuyPrice)){
                Refresh();
                return;
            }
            selectedHero.isPurchased=true;
            if(!heroSlotManager.InstallHero(selectedHero,slot)){
                selectedHero.isPurchased=false;
                progress.gold+=selectedHero.BuyPrice;
                progress.RefreshUI();
                Refresh();
                return;
            }
            selectedEmptySlot=0;
            PersistRoster();
            Refresh();
            return;
        }

        if (heroSlotManager == null)
            return;

        if (selectedEmptySlot > 0)
        {
            if (heroSlotManager.InstallHero(selectedHero, selectedEmptySlot))
            {
                selectedEmptySlot = 0;
                PersistRoster();
                Refresh();
            }
            return;
        }

        if (selectedHero.isInstalled)
        {
            int previousSlot = selectedHero.installedSlot;
            heroSlotManager.RemoveHero(selectedHero);
            selectedEmptySlot = previousSlot;
            PersistRoster();
            Refresh();
        }
    }

    int FreeSlotForPurchase()
    {
        if(!heroSlotManager)heroSlotManager=FindAnyObjectByType<HeroSlotManager>();
        if(!heroSlotManager)return 0;
        if(selectedEmptySlot>0 && heroSlotManager.CanInstallToSlot(selectedEmptySlot))return selectedEmptySlot;
        for(int i=1;i<=HeroSlotManager.TotalSlots;i++)
            if(heroSlotManager.CanInstallToSlot(i))return i;
        return 0;
    }

    static void PersistRoster()
    {
        if(PlayerProgress.Instance!=null)PlayerProgress.Instance.GetComponent<SaveSystem>()?.Save();
    }

    void SetStatsVisible(bool visible)
    {
        if (heroNameText != null) heroNameText.gameObject.SetActive(visible);
        if (heroLevelText != null) heroLevelText.gameObject.SetActive(visible);
        if (heroDamageText != null) heroDamageText.gameObject.SetActive(visible);
        if (upgradeCostText != null) upgradeCostText.gameObject.SetActive(false);
        if (installButton != null) installButton.gameObject.SetActive(visible);
        if (upgradeButton != null) upgradeButton.gameObject.SetActive(visible);
        if (evolutionButton != null)
            evolutionButton.gameObject.SetActive(visible && (selectedHero == bowMaster || selectedHero == victoria || (selectedHero == crossbowman && crossbowman != null && crossbowman.CrossbowConfigured) || (selectedHero != null && selectedHero.IsFireMage && selectedHero.isPurchased && selectedHero.FireEvolutionConfigured) || (selectedHero!=null&&(selectedHero.IsBeast||selectedHero.IsShadeCaster||selectedHero.IsNecro||selectedHero.IsVoid||selectedHero.IsStorm||selectedHero.IsSupport||selectedHero.IsIceMage)&&selectedHero.isPurchased)));
    }

    void FindAndHookEvolutionButton()
    {
        if (evolutionButton == null)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "EvolutionButton")
                {
                    evolutionButton = t.GetComponent<Button>();
                    break;
                }
            }
        }

        if (evolutionButton == null) return;

        evolutionButton.onClick.RemoveListener(OpenEvolutionForSelectedHero);
        evolutionButton.onClick.AddListener(OpenEvolutionForSelectedHero);
    }

    void OpenEvolutionForSelectedHero()
    {
        if(selectedHero!=null&&selectedHero.IsSupport){SupportEvolutionUI.Open(this,selectedHero.Support);return;}
        if(selectedHero&&(selectedHero.IsStorm||selectedHero.IsBeast||selectedHero.IsShadeCaster||selectedHero.IsNecro||selectedHero.IsVoid)){FireMageEvolutionController.Open(this,selectedHero);return;}
        if(selectedHero!=null && (selectedHero.IsFireMage||selectedHero.IsIceMage)){FireMageEvolutionController.Open(this,selectedHero);return;}
        if (selectedHero == bowMaster)
        {
            BowMasterEvolutionController controller = BowMasterEvolutionController.EnsureFor(this);
            if (controller != null) controller.OpenEvolutionTree();
            return;
        }

        if (selectedHero == crossbowman)
        {
            CrossbowEvolutionController.EnsureFor(this)?.OpenTree();
            return;
        }

        if (selectedHero == victoria)
        {
            VictoriaEvolutionController controller = VictoriaEvolutionController.EnsureFor(this);
            if (controller != null) controller.OpenEvolutionTree();
        }
    }

    void SetPanelBackgroundVisible(bool visible)
    {
        if (panelBackground == null)
            panelBackground = GetComponent<Image>();

        if (panelBackground != null)
            panelBackground.enabled = visible;
    }

    void SetHeroListVisible(bool visible)
    {
        if (heroListPanel != null)
        {
            heroListPanel.SetActive(visible);
            if(visible&&Application.isPlaying){
                var slots=heroSlotManager!=null?heroSlotManager:FindAnyObjectByType<HeroSlotManager>();
                if(slots!=null){
                    if(beastHero)SupportHeroSetup.EnsureButton(this,beastHero);
                    if(shadeCasterHero)SupportHeroSetup.EnsureButton(this,shadeCasterHero);
                    if(necroHero)SupportHeroSetup.EnsureButton(this,necroHero);
                    if(voidHero)SupportHeroSetup.EnsureButton(this,voidHero);
                    if(stormMage)SupportHeroSetup.EnsureButton(this,stormMage);
                    if(iceMage!=null)SupportHeroSetup.EnsureButton(this,iceMage);
                    SupportHeroSetup.Ensure(slots);
                }else SupportHeroSetup.Reflow(this);
            }
        }
    }
    public static void CloseAnyOpenPanel()
    {
        if (activePanel != null && activePanel.gameObject.activeSelf)
            activePanel.ClosePanel();
    }

    void OnDisable()
    {
        if (activePanel == this && gameObject != null)
            IsModalOpen = false;
        if (modalBlocker != null)
            modalBlocker.SetActive(false);
    }

    void EnsureModalBlocker()
    {
        if (modalBlocker != null) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        Transform existing = canvas.transform.Find("HeroModalBlocker");
        if (existing != null)
        {
            modalBlocker = existing.gameObject;
        }
        else
        {
            modalBlocker = new GameObject("HeroModalBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = modalBlocker.GetComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = modalBlocker.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.08f);
            image.raycastTarget = true;
        }

        modalBlocker.transform.SetAsLastSibling();
        transform.SetAsLastSibling();
        if (heroListPanel != null)
            heroListPanel.transform.SetAsLastSibling();
        modalBlocker.SetActive(false);
    }

    void SetModalState(bool open)
    {
        IsModalOpen = open;
        EnsureModalBlocker();
        if (modalBlocker != null)
            modalBlocker.SetActive(open);
    }

    void PlayPanelPulse(bool switching)
    {
        if (!isActiveAndEnabled || panelRect == null) return;
        if (panelAnimation != null) StopCoroutine(panelAnimation);
        panelAnimation = StartCoroutine(PanelPulse(switching));
    }

    IEnumerator PanelPulse(bool switching)
    {
        Vector3 normal = Vector3.one;
        Vector3 start = switching ? new Vector3(0.97f, 0.97f, 1f) : new Vector3(0.93f, 0.93f, 1f);
        panelRect.localScale = start;
        float elapsed = 0f;
        float duration = switching ? 0.10f : 0.15f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            panelRect.localScale = Vector3.Lerp(start, normal, t);
            yield return null;
        }
        panelRect.localScale = normal;
        panelAnimation = null;
    }

}
