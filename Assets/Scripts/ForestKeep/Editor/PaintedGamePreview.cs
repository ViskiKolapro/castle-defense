#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Castle Defense Test03. Only affects the editor, before Play.
// No GameObject is disabled. No scene, sprite, sorting order or prefab is rewritten.
[InitializeOnLoad]
internal static class PaintedGamePreview
{
    const string MenuPath = "Tools/Castle Defense/Forest Keep/";
    const string PreviewMenu = MenuPath + "3 - Clean Game preview";
    const string HudMenu = MenuPath + "4 - Show HUD in preview";
    const string Key = "CastleDefense.Test03.GamePreview.";
    static bool enabled = SessionState.GetBool(Key + "stable", true);
    static bool showHud = SessionState.GetBool(Key + "hud", false);
    static bool suspended = EditorApplication.isPlayingOrWillChangePlaymode;
    static bool dirty = true;
    static Scene scene;
    static ForestKeep layout;
    static readonly List<GameObject> roots = new List<GameObject>(64);
    static readonly List<SpriteRenderer> oldArt = new List<SpriteRenderer>(64);
    static readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>(64);
    static readonly List<CanvasRenderer> hud = new List<CanvasRenderer>();
    static readonly HashSet<CanvasRenderer> culled = new HashSet<CanvasRenderer>();
    static Camera owner;

    // Only visual proxies. Do not move the real ExecuteAlways objects, create
    // colliders, run setup code or read the player's save in edit mode.
    const string SlotMenu = MenuPath + "5 - Show slot outlines";
    static bool outlines = SessionState.GetBool(Key + "stableSlots", true);
    const string RestoreMenu = MenuPath + "6 - Restore hero and slots";
    const HideFlags Temporary = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild | HideFlags.NotEditable;
    static GameObject overlay;
    static ForestKeep overlayLayout;
    static double nextCheck;
    static readonly List<SpriteRenderer> sourceHeroes = new List<SpriteRenderer>();
    static Texture2D borderTexture;
    static Sprite border;
    static readonly List<Hero> heroes = new List<Hero>();
    static readonly SpriteRenderer[] figures = new SpriteRenderer[12];
    static readonly SpriteRenderer[] cells = new SpriteRenderer[12 + 2 + 1];
    static readonly bool[] occupied = new bool[12];
    static HeroSlotManager slots;

    [MenuItem(SlotMenu)]
    static void ToggleSlots()
    {
        outlines = !outlines;
        SessionState.SetBool(Key + "stableSlots", outlines);
        nextCheck = 0;
        Repaint();
    }

    [MenuItem(SlotMenu, true)]
    static bool ValidateSlots()
    {
        Menu.SetChecked(SlotMenu, outlines);
        return enabled && !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    static SpriteRenderer Proxy(string name, int order)
    {
        var part = new GameObject(name);
        part.hideFlags = Temporary;
        part.transform.SetParent(overlay.transform, false);
        var r = part.AddComponent<SpriteRenderer>();
        var gate = layout.gate.GetComponent<SpriteRenderer>();
        part.layer = gate.gameObject.layer;
        r.sortingLayerID = gate.sortingLayerID;
        r.sortingOrder = gate.sortingOrder + order;
        if (gate.sharedMaterial) r.sharedMaterial = gate.sharedMaterial;
        return r;
    }

    static Sprite MakeFrame(int width,int height,out Texture2D texture)
    {
        texture = new Texture2D(width,height,TextureFormat.RGBA32,false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[width*height];
        for (int y=0;y<height;y++)
        for (int x=0;x<width;x++)
        {
            int d=Mathf.Min(Mathf.Min(x,width-1-x),Mathf.Min(y,height-1-y));
            pixels[y*width+x]=new Color32(0,0,0,d<4?(byte)255:(byte)26);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        var frame = Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),height,0,SpriteMeshType.FullRect);
        frame.hideFlags = HideFlags.HideAndDontSave;
        return frame;
    }

    static WorldShadows previewShadows;
    static readonly List<SpriteRenderer> decor=new List<SpriteRenderer>();
    static void ShowShadows()
    {
        if(previewShadows==null)return;
        layout.GetComponentsInChildren<SpriteRenderer>(false,decor);
        previewShadows.Begin(1);
        foreach(var r in decor)
            if(r && r.sprite)previewShadows.Decor(r,WorldShadows.Identify(r.sprite),true);
        decor.Clear();
        previewShadows.End();
    }
    static void BuildOverlay()
    {
        overlayLayout = layout;
        overlay = new GameObject("TEST03 - Editor preview");
        overlay.hideFlags = Temporary;
        var shade=Resources.Load<Shader>("CastleWorld/WorldShade");
        if(shade && shade.isSupported)previewShadows=new WorldShadows(overlay.transform,shade);
        border = MakeFrame(64,64,out borderTexture);
        for (int i=0;i<cells.Length;i++)
        {
            cells[i] = Proxy(i < 12 ? "Hero slot "+(i+1) : i==14 ? "Castle upgrade" : "Archer squad "+(i-11), 19);
            cells[i].sprite = border;
            cells[i].color = Color.white;
        }
        for (int i=0;i<figures.Length;i++) figures[i] = Proxy("Hero "+(i+1), 20);
    }

    static void DropOverlay()
    {
        if(previewShadows!=null){previewShadows.Dispose();previewShadows=null;}
        decor.Clear();
        if (overlay) Object.DestroyImmediate(overlay);
        if (border) Object.DestroyImmediate(border);
        if (borderTexture) Object.DestroyImmediate(borderTexture);
        overlay = null;
        overlayLayout = null;
        border = null;
        borderTexture = null;
        System.Array.Clear(figures,0,figures.Length);
        System.Array.Clear(cells,0,cells.Length);
    }

    static Vector3 GatePoint(float x, float y)
    {
        return layout.gate.TransformPoint(new Vector3((x-520f)/94.1f,(1449f-y)/94.1f,0));
    }

    // Mirror ForestKeep.Apply and HeroSlotManager.PositionSlotsOnCastle.
    static void ShowOverlay()
    {
        if (!overlay || !border) return;
        float sx = Mathf.Abs(layout.transform.lossyScale.x)/94.1f;
        float sy = Mathf.Abs(layout.transform.lossyScale.y)/94.1f;
        Vector3 foot = GatePoint(501,1035);
        float step = GatePoint(501,840).y-foot.y;
        float span = GatePoint(716,840).x-foot.x;
        float h = Mathf.Abs(step)*.91f, w = 91f*sx;
        float side = ForestKeep.SlotPixels*Mathf.Min(sx,sy);
        ShowShadows();
        for (int i=0;i<12;i++)
        {
            occupied[i] = false;
            var t = cells[i].transform;
            t.position = foot + new Vector3((i%3-1)*span,(i/3)*step+h*ForestKeep.HeroHeight*.5f,0);
            t.localScale = new Vector3(side,side,1);
            cells[i].enabled = outlines;
        }
        cells[14].transform.position=layout.UpgradePoint;
        cells[14].transform.localScale=new Vector3(side,side,1);
        cells[14].enabled=outlines;
        // One square at the center of each squad.
        for (int i=0;i<2;i++)
        {
            var r = cells[12+i];
            r.transform.position = layout.SquadMarker(i,sy);
            r.transform.localScale = new Vector3(side,side,1);
            r.enabled = outlines;
        }
        foreach (var hero in heroes)
        {
            if (!hero || !hero.isActiveAndEnabled || !hero.isPurchased || !hero.isInstalled) continue;
            int i = hero.installedSlot-1;
            if (i<0 || i>=12 || occupied[i]) continue;
            if (!hero.TryGetComponent<SpriteRenderer>(out var source)) continue;
            Sprite unit=TowerMiniature.Get(hero);
            Sprite art = unit?unit:(hero.readySprite ? hero.readySprite : source.sprite);
            if (!art) continue;
            var r = figures[i];
            var b = art.bounds;
            float scale = Mathf.Min(ForestKeep.HeroWidth*w/Mathf.Max(.001f,b.size.x),ForestKeep.HeroHeight*h/Mathf.Max(.001f,b.size.y));
            if(unit)scale=TowerMiniature.Scale(unit,side);
            r.sprite = art;
            r.color = source.color;
            r.flipX = source.flipX;
            r.flipY = source.flipY;
            r.transform.localScale = new Vector3(scale,scale,1);
            r.transform.position = cells[i].transform.position - new Vector3(
                (r.flipX ? -b.center.x : b.center.x)*scale,
                ForestKeep.HeroHeight*.5f*h+(r.flipY ? -b.max.y : b.min.y)*scale,0);
            r.enabled = true;
            occupied[i] = true;
        }
        for (int i=0;i<figures.Length;i++)
            if (!occupied[i]) figures[i].enabled = false;
    }

    internal static void EnableForTest08()
    {
        Reset();
        suspended = false;
        enabled = outlines = true;
        SessionState.SetBool(Key + "stable", true);
        SessionState.SetBool(Key + "stableSlots", true);
        nextCheck = 0;
        Watch();
        Repaint();
    }

    [MenuItem(RestoreMenu)]
    static void RestorePreview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Выйди из Play и повтори команду.");
            return;
        }
        EnableForTest08();
        if (!overlay)
        {
            Debug.LogWarning("Test03 — проверь BattleScene, активный Painted, Gate и Road Mesh. Дождись окончания импорта.");
            return;
        }
        int count=0,drawn=0;
        foreach (var r in figures) if (r && r.enabled && r.sprite) count++;
        foreach (var r in cells) if (r && r.enabled && r.sprite) drawn++;
        var cam=Camera.main;
        string result="Test08 — рамок "+drawn+" из 15, героев "+count+
            ". Проверь Game при 16:9. Объект предпросмотра выделен в Hierarchy.";
        if (count==0) result+=" У Bow Master проверь Is Purchased, Is Installed, Installed Slot и Ready Sprite.";
        if (!cam || (cam.cullingMask & (1 << cells[0].gameObject.layer))==0)
            result+=" Проверь Main Camera и Culling Mask.";
        Selection.activeGameObject=overlay;
        Debug.Log(result,overlay);
        EditorUtility.DisplayDialog("Test08",result,"OK");
    }

    static PaintedGamePreview()
    {
        Camera.onPreCull += Begin;
        Camera.onPostRender += End;
        RenderPipelineManager.beginCameraRendering += BeginSRP;
        RenderPipelineManager.endCameraRendering += EndSRP;
        Canvas.willRenderCanvases += Hud;
        EditorApplication.hierarchyChanged += Invalidate;
        EditorApplication.playModeStateChanged += ChangeMode;
        EditorApplication.update += Watch;
        AssemblyReloadEvents.beforeAssemblyReload += Reset;
        EditorApplication.quitting += Reset;
        EditorApplication.delayCall += Repaint;
    }

    [MenuItem(PreviewMenu)]
    static void Toggle()
    {
        enabled = !enabled;
        SessionState.SetBool(Key + "stable", enabled);
        Reset();
        Repaint();
    }

    [MenuItem(HudMenu)]
    static void ToggleHud()
    {
        showHud = !showHud;
        SessionState.SetBool(Key + "hud", showHud);
        RestoreHud();
        Repaint();
    }

    [MenuItem(PreviewMenu, true)]
    static bool ValidatePreview()
    {
        Menu.SetChecked(PreviewMenu, enabled);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem(HudMenu, true)]
    static bool ValidateHud()
    {
        Menu.SetChecked(HudMenu, showHud);
        return enabled && !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    static void Repaint()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }

    static void ChangeMode(PlayModeStateChange state)
    {
        suspended = state != PlayModeStateChange.EnteredEditMode;
        Reset();
        if (!suspended) EditorApplication.delayCall += Repaint;
    }

    static void Invalidate() { dirty = true; nextCheck = 0; }

    static void Reset()
    {
        RestoreSprites();
        RestoreHud();
        DropOverlay();
        layout = null;
        slots = null;
        heroes.Clear();
        sourceHeroes.Clear();
        roots.Clear();
        oldArt.Clear();
        hud.Clear();
        dirty = true;
    }

    static bool CanPreview()
    {
        return enabled && !suspended && !Application.isPlaying &&
               !EditorApplication.isPlayingOrWillChangePlaymode &&
               !BuildPipeline.isBuildingPlayer && !EditorApplication.isCompiling;
    }

    // Keep preview sprites visible for the entire edit session. Never set
    // transforms, assign art or toggle preview renderers in a camera callback.
    static void Watch()
    {
        if (hidden.Count != 0 || owner) RestoreSprites();
        if (!Ready())
        {
            RestoreHud();
            if (overlay || borderTexture) DropOverlay();
            return;
        }
        double now = EditorApplication.timeSinceStartup;
        if (overlay && overlayLayout == layout && now < nextCheck) return;
        nextCheck = now + .10;
        bool rebuild = !overlay || overlayLayout != layout || !border;
        if (!rebuild)
        {
            foreach (var r in cells) if (!r) rebuild = true;
            foreach (var r in figures) if (!r) rebuild = true;
        }
        if (rebuild)
        {
            DropOverlay();
            BuildOverlay();
        }
        ShowOverlay();
        if (rebuild) Repaint();
    }

    static bool Ready()
    {
        if (!CanPreview()) return false;
        var current = SceneManager.GetActiveScene();
        if (!current.IsValid() || !current.isLoaded || current.name != "BattleScene") return false;
        if (dirty || current != scene || (layout && !layout.isActiveAndEnabled))
        {
            RestoreHud();
            scene = current;
            oldArt.Clear();
            hud.Clear();
            layout = null;
            slots = null;
            heroes.Clear();
            sourceHeroes.Clear();
            scene.GetRootGameObjects(roots);
            foreach (var root in roots)
            {
                // Unity can rename the imported root to "Painted". Use the component.
                if (root == overlay) continue;
                if (root.TryGetComponent<HeroSlotManager>(out var manager)) slots = manager;
                if (root.TryGetComponent<Hero>(out var actor))
                {
                    heroes.Add(actor);
                    sourceHeroes.AddRange(root.GetComponentsInChildren<SpriteRenderer>(true));
                }
                var candidate = root.GetComponent<ForestKeep>();
                if (candidate && candidate.isActiveAndEnabled && candidate.painted)
                    layout = candidate;
                if (root.name == "Background" || root.name == "CastleArea" ||
                    root.name == "CityArcherManager")
                    oldArt.AddRange(root.GetComponentsInChildren<SpriteRenderer>(true));
                if (root.name == "Canvas" && root.TryGetComponent<Canvas>(out var canvas)
                    && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    hud.AddRange(root.GetComponentsInChildren<CanvasRenderer>(true));
            }
            roots.Clear();
            dirty = false;
        }
        return layout && layout.isActiveAndEnabled && layout.painted && layout.gate && layout.roadMesh &&
            layout.gate.gameObject.activeInHierarchy && layout.roadMesh.gameObject.activeInHierarchy &&
            layout.gate.TryGetComponent<SpriteRenderer>(out var tower) && tower.enabled && tower.sprite &&
            layout.roadMesh.TryGetComponent<SpriteRenderer>(out var road) && road.enabled && road.sprite;
    }

    static void BeginSRP(ScriptableRenderContext context, Camera camera) { Begin(camera); }
    static void EndSRP(ScriptableRenderContext context, Camera camera) { End(camera); }

    static void Begin(Camera camera)
    {
        if (!camera || owner || !CanPreview()) return;
        bool game = camera.cameraType == CameraType.Game;
        if (!game && camera.cameraType != CameraType.SceneView) return;
        if (game && (!camera.CompareTag("MainCamera") || camera.gameObject.scene != SceneManager.GetActiveScene())) return;
        if (!Ready()) return;
        owner = camera;
        if (game) Suppress(oldArt);
        if (overlay && overlayLayout == layout) Suppress(sourceHeroes);
    }

    static void Suppress(List<SpriteRenderer> original)
    {
        foreach (var r in original)
        {
            if (!r || r.forceRenderingOff || r.transform.IsChildOf(layout.transform)) continue;
            hidden.Add(r);
            r.forceRenderingOff = true;
        }
    }

    static void End(Camera camera)
    {
        if (camera == owner) RestoreSprites();
    }

    static void RestoreSprites()
    {
        foreach (var r in hidden) if (r) r.forceRenderingOff = false;
        hidden.Clear();
        owner = null;
    }

    // Overlay UI is drawn separately from the camera. Only track changes we made.
    static void Hud()
    {
        if (showHud || !Ready()) { RestoreHud(); return; }
        foreach (var r in hud)
        {
            if (!r || r.cull || !r.gameObject.activeInHierarchy) continue;
            culled.Add(r);
            r.cull = true;
        }
    }

    static void RestoreHud()
    {
        if (culled.Count == 0) return;
        foreach (var r in culled) if (r) r.cull = false;
        culled.Clear();
    }
}
#endif
