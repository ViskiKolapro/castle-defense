using UnityEngine;

public class GameStateManager : MonoBehaviour
{
    public enum GameState
    {
        Menu,
        Battle,
        Paused
    }

    public static GameStateManager Instance { get; private set; }

    [Header("Core")]
    public GameState currentState = GameState.Menu;
    public WaveSpawner waveSpawner;
    public HeroSlotManager heroSlotManager;
    public GameObject heroPanel;

    [Header("UI Groups")]
    [Tooltip("Объект-родитель для интерфейса меню. Можно оставить пустым до создания меню.")]
    public GameObject menuUI;

    [Tooltip("Объект-родитель для боевого HUD. Можно оставить пустым до группировки HUD.")]
    public GameObject battleUI;

    [Tooltip("Панель паузы. Пока можно оставить пустой.")]
    public GameObject pauseUI;

    [Tooltip("Кнопка паузы, видна только во время боя.")]
    public GameObject pauseButton;

    [Tooltip("Кнопка начала боя с мечами. Видна только в меню.")]
    public GameObject playButton;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void Start()
    {
        EnterMenu();
        CastleUITheme.Pause(pauseUI);
        if(playButton!=null)CastleUITheme.StyleButton(playButton.GetComponent<UnityEngine.UI.Button>());
        if(pauseButton!=null)CastleUITheme.StyleButton(pauseButton.GetComponent<UnityEngine.UI.Button>());
        gameObject.AddComponent<BattleResultsUI>().Setup(this);
    }

    public void EnterMenu()
    {
        currentState = GameState.Menu;
        Time.timeScale = 1f;
        WaveBattleStats.Cancel();

        if (waveSpawner != null)
            waveSpawner.StopBattle();

        RestoreCastle();

        if (heroPanel != null)
        {
            HeroPanelController controller = heroPanel.GetComponent<HeroPanelController>();
            if (controller != null)
                controller.ClosePanel();
            else
                heroPanel.SetActive(false);
        }

        if (heroSlotManager != null)
            heroSlotManager.SetMenuSlotVisibility(true);

        if (menuUI != null)
            menuUI.SetActive(true);

        if (battleUI != null)
            battleUI.SetActive(false);

        if (pauseUI != null)
            pauseUI.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(false);

        if (playButton != null)
            playButton.SetActive(true);
    }

    // Привяжем к кнопке с двумя мечами.
    public void StartBattle()
    {
        var results = GetComponent<BattleResultsUI>();
        if (currentState == GameState.Battle) { results?.ToggleAuto(); return; }
        if (currentState != GameState.Menu) return;
        // The same existing scene button cancels a scheduled auto-wave while
        // the victory banner is visible; it does not start a manual battle.
        if (results != null && results.TryCancelPendingAuto()) return;
        results?.BeforeBattle();
        HeroPanelController.CloseAnyOpenPanel();
        CityArcherPanelController.CloseAnyOpenPanel();
        CastleUpgradePanelController.CloseAnyOpenPanel();
        currentState = GameState.Battle;
        Time.timeScale = BattleResultsUI.SelectedSpeed;

        RestoreCastle();

        if (heroSlotManager != null)
            heroSlotManager.SetMenuSlotVisibility(false);

        if (menuUI != null)
            menuUI.SetActive(false);

        if (battleUI != null)
            battleUI.SetActive(true);

        if (pauseUI != null)
            pauseUI.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(true);

        if (playButton != null)
            playButton.SetActive(true);

        if (heroPanel != null)
        {
            HeroPanelController controller = heroPanel.GetComponent<HeroPanelController>();
            if (controller != null)
                controller.ClosePanel();
            else
                heroPanel.SetActive(false);
        }

        if (waveSpawner != null)
            waveSpawner.BeginBattle();
    }

    public void PauseBattle()
    {
        if (currentState != GameState.Battle)
            return;

        currentState = GameState.Paused;
        Time.timeScale = 0f;
        RefreshUltimateHud();
        if(playButton!=null)playButton.SetActive(false);

        if (pauseUI != null)
            pauseUI.SetActive(true);

        if (pauseButton != null)
            pauseButton.SetActive(false);
    }

    public void ResumeBattle()
    {
        if (currentState != GameState.Paused)
            return;

        currentState = GameState.Battle;
        Time.timeScale = BattleResultsUI.SelectedSpeed;
        RefreshUltimateHud();
        if(playButton!=null)playButton.SetActive(true);

        if (pauseUI != null)
            pauseUI.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(true);
    }

    public void RestartBattle()
    {
        if (currentState != GameState.Paused)
            return;

        WaveBattleStats.Cancel();
        Time.timeScale = BattleResultsUI.SelectedSpeed;
        currentState = GameState.Battle;
        if(playButton!=null)playButton.SetActive(true);

        if (pauseUI != null)
            pauseUI.SetActive(false);

        if (pauseButton != null)
            pauseButton.SetActive(true);

        RestoreCastle();

        if (waveSpawner != null)
            waveSpawner.RestartCurrentWave();
    }

    public void FinishWave(bool victory, int completedWave = 0)
    {
        if (currentState != GameState.Battle) return;
        WaveBattleStats.Finish(victory, completedWave > 0 ? completedWave : (waveSpawner != null ? waveSpawner.currentWave : 1));
        EnterMenu();
        GetComponent<BattleResultsUI>()?.ShowResult(victory, completedWave > 0 ? completedWave : (waveSpawner != null ? waveSpawner.currentWave : 1));
    }

    void RefreshUltimateHud()
    {
        foreach(var hero in FindObjectsByType<Hero>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(hero!=null)hero.RefreshCombatHud();
    }

    void RestoreCastle()
    {
        Castle castle = FindAnyObjectByType<Castle>();
        if (castle != null)
            castle.RestoreToFull();
    }

    public void ReturnToMenu()
    {
        GetComponent<BattleResultsUI>()?.StopAuto();
        GetComponent<BattleResultsUI>()?.BeforeBattle();
        Time.timeScale = 1f;
        EnterMenu();
    }
}
