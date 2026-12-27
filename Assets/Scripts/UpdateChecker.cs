using System;
using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class UpdateChecker : MonoBehaviour
{
    // Read-only: the build's Player Settings are the sole source of truth.
    // An old serialized "currentVersion: 0.1.0" in a scene is intentionally ignored.
    public string currentVersion => Application.version;

    [Header("GitHub")]
    public string repositoryOwner = "ViskiKolapro";
    public string repositoryName = "castle-defense";
    [Tooltip("Check on launch and periodically in the background.")]
    public bool checkOnStart = true;
    [Min(60f)] public float checkIntervalSeconds = 300f;
    [Min(30f)] public float retryIntervalSeconds = 60f;

    [Header("UI")]
    public GameObject updatePanel;
    public TMP_Text titleText;
    public TMP_Text currentVersionText;
    public TMP_Text newVersionText;
    public Button updateButton;
    public Button laterButton;

    [Header("Text")]
    public string updateTitle = "Доступно обновление";
    public string currentVersionLabel = "Текущая версия";
    public string newVersionLabel = "Новая версия";

    private string lastResult="Запрос ещё не выполнялся";
#if UNITY_EDITOR
    public bool CheckInProgress=>requestRunning;
    public string Diagnostic(){
        string detail="Запущена "+Application.version+" · автопроверка "+(checkOnStart?"включена":"выключена")+"\n";
        if(!isActiveAndEnabled)return detail+"Компонент UpdateChecker выключен";
        if(installedVersion==null)return detail+"Неверная версия в Player Settings";
        if(!updatePanel||!currentVersionText||!newVersionText)return detail+"Проверь привязки окна и полей версий в Inspector";
        if(requestRunning)return detail+"Запрос к GitHub…";
        if(updatePanel.activeInHierarchy)return detail+lastResult+" · окно открыто";
        if(pendingVersion!=null)return detail+lastResult+" · ожидается свободное меню";
        if(dismissedVersion!=null)return detail+lastResult+" · отложено "+FormatVersion(dismissedVersion);
        return detail+lastResult;
    }
#endif
    private bool firstMenu=true;
    private Version installedVersion, pendingVersion, dismissedVersion;
    private string downloadPageUrl;
    private bool requestRunning;
    private float nextCheckAt, nextPanelCheckAt, lastRequestAt = -1000f;
    private float menuSince = -1f;
    private const float QuietMenuSeconds = 5f;
    private NetworkReachability lastReachability;
    private Coroutine requestRoutine;

    [Serializable]
    private class GitHubRelease
    {
        public string tag_name;
        public string html_url;
        public bool draft;
        public bool prerelease;
    }

    [Serializable]
    private class GitHubReleaseList
    {
        public GitHubRelease[] items;
    }

    private void Awake()
    {
        if (updatePanel != null) updatePanel.SetActive(false);
        if (updateButton != null) updateButton.onClick.AddListener(OpenUpdatePage);
        if (laterButton != null) laterButton.onClick.AddListener(CloseUpdatePanel);

        if (!TryReadVersion(Application.version, out installedVersion))
            Debug.LogWarning("Castle Defense: invalid Player Settings > Version: " + Application.version + ". Update check disabled.");

        if (currentVersionText != null)
            currentVersionText.text = currentVersionLabel + ": Alpha " +
                (installedVersion != null ? FormatVersion(installedVersion) : Application.version);
        lastReachability = Application.internetReachability;
    }

    private void Start()
    {
        Debug.Log($"Castle Defense · {(Application.isEditor?"Editor":"Player")} · {Application.version} · auto-check {checkOnStart}");
        if (checkOnStart) CheckForUpdates();
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        // Track the actual game state without depending on any version of BattleResultsUI.
        var game = GameStateManager.Instance;
        if (game != null && game.currentState != GameStateManager.GameState.Menu)
            {menuSince = -1f;firstMenu=false;}
        else if (menuSince < 0f)
            menuSince = now;

        var reachability = Application.internetReachability;

        // Reconnection can accelerate the next retry; reachability alone does
        // not prove that the GitHub server can actually be contacted.
        if (checkOnStart && lastReachability == NetworkReachability.NotReachable &&
            reachability != NetworkReachability.NotReachable && !requestRunning)
            nextCheckAt = Mathf.Min(nextCheckAt, Mathf.Max(now, lastRequestAt + 15f));
        lastReachability = reachability;

        if (checkOnStart && installedVersion != null && !requestRunning && now >= nextCheckAt)
            CheckForUpdates();

        // A discovered release waits for a quiet menu, never interrupts a fight,
        // an active auto-wave loop, or an open hero/statistics panel.
        if (pendingVersion != null && now >= nextPanelCheckAt)
        {
            nextPanelCheckAt = now + .75f;
            TryShowPending();
        }
    }

    public void CheckForUpdates()
    {
        if (requestRunning || installedVersion == null || !isActiveAndEnabled) return;
        requestRunning = true;
        lastRequestAt = Time.unscaledTime;
        requestRoutine = StartCoroutine(CheckRoutine());
    }

    private void Receive(Version newest,string url,string channel)
    {
        lastResult=channel+" · опубликована "+FormatVersion(newest)+(newest.CompareTo(installedVersion)>0?" · есть обновление":" · обновление не требуется");
        Debug.Log($"Castle Defense · {channel} · local {FormatVersion(installedVersion)} · remote {FormatVersion(newest)}");
        if(newest.CompareTo(installedVersion)<=0 ||
           (dismissedVersion!=null && newest.CompareTo(dismissedVersion)<=0))
        {
            pendingVersion=null;
            if(updatePanel)updatePanel.SetActive(false);
            return;
        }
        if(pendingVersion!=null&&newest.CompareTo(pendingVersion)!=0&&updatePanel)updatePanel.SetActive(false);
        pendingVersion=newest;
        downloadPageUrl=string.IsNullOrWhiteSpace(url)?ReleasesPage:url;
    }
    private IEnumerator CheckRoutine()
    {
        float delay = Mathf.Max(30f, retryIntervalSeconds);
        bool received=false;
        // Alpha versions are pre-releases: /releases/latest would exclude them.
        string apiUrl = $"https://api.github.com/repos/{repositoryOwner}/{repositoryName}/releases?per_page=20";
        using (UnityWebRequest request = UnityWebRequest.Get(apiUrl))
        {
            request.timeout = 8;
            request.SetRequestHeader("Cache-Control","no-cache");
            request.SetRequestHeader("Accept", "application/vnd.github+json");
            request.SetRequestHeader("X-GitHub-Api-Version", "2022-11-28");
            request.SetRequestHeader("User-Agent", "CastleDefense-UpdateChecker");
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string wrapped = "{\"items\":" + request.downloadHandler.text + "}";
                    var list = JsonUtility.FromJson<GitHubReleaseList>(wrapped);
                    GitHubRelease newest = null;
                    Version newestVersion = null;
                    if (list != null && list.items != null)
                    {
                        foreach (var release in list.items)
                        {
                            if (release == null || release.draft ||
                                !TryReadVersion(release.tag_name, out Version parsed)) continue;
                            if (newestVersion == null || parsed.CompareTo(newestVersion) > 0)
                            {
                                newest = release;
                                newestVersion = parsed;
                            }
                        }
                    }
                    if (newestVersion != null)
                    {
                        Receive(newestVersion,newest.html_url,"GitHub API");
                        received=true;
                        delay=Mathf.Max(60f,checkIntervalSeconds);
                    }
                }
                catch (Exception ex)
                {
                    Debug.Log("Update check: invalid GitHub response. " + ex.Message);
                }
            }
            else
            {
                // Offline, timeout, GitHub outage: no error popup, no locked game.
                if (request.responseCode == 403 || request.responseCode == 429)
                    delay = Mathf.Max(delay, 600f);
                Debug.Log($"Update check skipped: {request.responseCode} {request.error}");
            }
        }

        if(!received)
        {
            // The public Atom feed also contains prereleases. Use only this repo's tag links.
            using(var feed=UnityWebRequest.Get(ReleasesPage+".atom"))
            {
                feed.timeout=8;
                feed.SetRequestHeader("Cache-Control","no-cache");
                feed.SetRequestHeader("User-Agent","CastleDefense-UpdateChecker");
                yield return feed.SendWebRequest();
                if(feed.result==UnityWebRequest.Result.Success)
                {
                    try
                    {
                        string prefix=ReleasesPage+"/tag/";
                        Version best=null;
                        string page=null;
                        var links=Regex.Matches(feed.downloadHandler.text,Regex.Escape(prefix)+@"([^""'<>\s?#/]+)",RegexOptions.IgnoreCase);
                        foreach(Match link in links)
                        {
                            string tag=Uri.UnescapeDataString(link.Groups[1].Value);
                            if(TryReadVersion(tag,out var v) && (best==null||v.CompareTo(best)>0))
                            {best=v;page=prefix+Uri.EscapeDataString(tag);}
                        }
                        if(best!=null)
                        {
                            received=true;
                            Receive(best,page,"GitHub Atom");
                            delay=Mathf.Max(delay,checkIntervalSeconds);
                        }
                        else Debug.Log("Update check: no valid release tags in Atom");
                    }
                    catch(Exception error){Debug.Log("Update feed: "+error.Message);}
                }
                else Debug.Log($"Update feed unavailable: {feed.responseCode} {feed.error}");
            }
        }
        if(!received)lastResult="Нет ответа с корректным тегом версии. Подробности в Console.";
        nextCheckAt = Time.unscaledTime + delay;
        requestRunning = false;
        requestRoutine = null;
        TryShowPending();
    }

    private void TryShowPending()
    {
        if (pendingVersion == null || updatePanel == null ||
            (dismissedVersion != null && pendingVersion.CompareTo(dismissedVersion) <= 0))
            return;

        var game = GameStateManager.Instance;
        if (game != null)
        {
            if (game.currentState != GameStateManager.GameState.Menu)
            {
                // An already-open popup must not obstruct a battle started elsewhere.
                if (updatePanel.activeSelf) updatePanel.SetActive(false);
                return;
            }
            // Normal automatic inter-wave transitions take roughly 3.4 seconds.
            // Wait beyond that window instead of reading version-specific auto fields.
            if (menuSince < 0f || Time.unscaledTime - menuSince < (firstMenu ? .5f : QuietMenuSeconds))
                return;
        }
        if (updatePanel.activeSelf || WorldInputGuard.IsBlocked()) return;

        if (titleText != null) titleText.text = updateTitle;
        if (currentVersionText != null)
            currentVersionText.text = $"{currentVersionLabel}: Alpha {FormatVersion(installedVersion)}";
        if (newVersionText != null)
            newVersionText.text = $"{newVersionLabel}: Alpha {FormatVersion(pendingVersion)}";
        if (!updatePanel.activeSelf) updatePanel.SetActive(true);
    }

    private string ReleasesPage => $"https://github.com/{repositoryOwner}/{repositoryName}/releases";

    public void OpenUpdatePage()
    {
        Application.OpenURL(string.IsNullOrWhiteSpace(downloadPageUrl) ? ReleasesPage : downloadPageUrl);
        CloseUpdatePanel();
    }

    public void CloseUpdatePanel()
    {
        // "Later" suppresses this exact release during this play session, not
        // future releases and not subsequent launches.
        if (pendingVersion != null) dismissedVersion = pendingVersion;
        pendingVersion = null;
        if (updatePanel != null) updatePanel.SetActive(false);
    }

    private void OnDisable()
    {
        if (requestRoutine != null)
        {
            StopCoroutine(requestRoutine);
            requestRoutine = null;
        }
        requestRunning = false;
        menuSince = -1f;
        nextCheckAt = Time.unscaledTime + Mathf.Max(30f, retryIntervalSeconds);
    }

    private void OnDestroy()
    {
        if (updateButton != null) updateButton.onClick.RemoveListener(OpenUpdatePage);
        if (laterButton != null) laterButton.onClick.RemoveListener(CloseUpdatePanel);
    }

    // Examples: 0.1.4, v0.1.4, Alpha 0.1.4, Alpha-0.1.4, v0.1.4-alpha.
    // Invalid release tags are ignored rather than being read as 0.0.0.
    public static bool TryReadVersion(string input, out Version version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(input)) return false;
        var match = Regex.Match(input.Trim(),
            @"^(?:alpha[\s_\-]*)?v?\s*(\d+\.\d+(?:\.\d+){0,2})(?:[\-+\s].*)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success || !Version.TryParse(match.Groups[1].Value, out Version parsed)) return false;
        version = new Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build), Math.Max(0, parsed.Revision));
        return true;
    }

    private static string FormatVersion(Version version)
    {
        return version.ToString(version.Revision == 0 ? 3 : 4);
    }
}
