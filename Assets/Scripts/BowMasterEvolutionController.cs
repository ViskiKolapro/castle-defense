using UnityEngine;
using UnityEngine.UI;

public class BowMasterEvolutionController : MonoBehaviour
{
    private HeroPanelController heroPanel;
    private Hero bowMaster;
    private GameObject evolutionPanel, infoPanel1, infoPanel2, evolutionModalBlocker;
    private Button treeBackButton, evolution1NodeButton, evolution2NodeButton;
    private Button info1CloseButton, buy1Button, info2CloseButton, buy2Button;
    private Image evolutionLine1, evolutionLine2, evolutionLine3, evolutionLine4;

    private static BowMasterEvolutionController instance;
    public static bool IsEvolutionModalOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticState()
    {
        instance = null;
        IsEvolutionModalOpen = false;
    }

    void Awake()
    {
        instance = this;
        IsEvolutionModalOpen = false;
    }

    void OnDisable()
    {
        IsEvolutionModalOpen = false;
        if (evolutionModalBlocker != null) evolutionModalBlocker.SetActive(false);
    }

    public static BowMasterEvolutionController EnsureFor(HeroPanelController panel)
    {
        if (instance == null)
        {
            instance = FindAnyObjectByType<BowMasterEvolutionController>(FindObjectsInactive.Include);
            if (instance == null)
            {
                GameObject host = new GameObject("BowMasterEvolutionController");
                Canvas canvas = panel != null ? panel.GetComponentInParent<Canvas>() : null;
                if (canvas != null) host.transform.SetParent(canvas.transform, false);
                instance = host.AddComponent<BowMasterEvolutionController>();
            }
        }
        instance.Bind(panel);
        return instance;
    }

    void Bind(HeroPanelController panel)
    {
        heroPanel = panel;
        bowMaster = panel != null ? panel.bowMaster : null;
        evolutionPanel = FindSceneObject("EvolutionPanel");
        infoPanel1 = FindSceneObject("EvolutionInfoPanel");
        infoPanel2 = FindSceneObject("EvolutionInfoPanel2");
        DetachInfoPanel(infoPanel1);
        DetachInfoPanel(infoPanel2);

        EnsureEvolutionBlocker();
        treeBackButton = FindButton("BackButton", evolutionPanel);
        BaseEvolutionCard.Attach(evolutionPanel,bowMaster,"BowMasterBaseImage",RefreshVisualState);
        evolution1NodeButton = EnsureButton("BowMasterEvolution1Image", evolutionPanel);
        evolution2NodeButton = EnsureFirstButton(evolutionPanel, "BowMasterEvolution2Image", "BowMasterPhysicalEvolution2Image");

        info1CloseButton = EnsureFirstButton(infoPanel1, "Evolution1InfoCloseButton", "EvolutionInfo1CloseButton", "EvolutionInfoCloseButton");
        buy1Button = FindButton("Evolution1BuyButton", infoPanel1);
        info2CloseButton = EnsureFirstButton(infoPanel2, "EvolutionInfo2CloseButton", "Evolution2InfoCloseButton", "EvolutionInfoCloseButton");
        buy2Button = FindFirstButton(infoPanel2, "Evolution2BuyButton", "Evolution1BuyButton");

        evolutionLine1 = FindImage("EvolutionLine1", evolutionPanel);
        evolutionLine2 = FindImage("EvolutionLine2", evolutionPanel);
        evolutionLine3 = FindImage("EvolutionLine3", evolutionPanel);
        evolutionLine4 = FindImage("EvolutionLine4", evolutionPanel);
        // Extend the two corners to the outer edges of the vertical strokes.
        if(evolutionLine2 && evolutionLine3 && evolutionLine4)
        {
            var near=evolutionLine2.rectTransform;
            var bar=evolutionLine3.rectTransform;
            var far=evolutionLine4.rectTransform;
            if(near.parent==bar.parent && far.parent==bar.parent && bar.rect.width>bar.rect.height)
            {
                float left=far.anchoredPosition.x-far.rect.width*.5f;
                float right=near.anchoredPosition.x+near.rect.width*.5f;
                if(right>left)
                {
                    bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,right-left);
                    bar.anchoredPosition=new Vector2(Mathf.Lerp(left,right,bar.pivot.x),bar.anchoredPosition.y);
                }
            }
        }
        DisableLineRaycast(evolutionLine1); DisableLineRaycast(evolutionLine2);
        DisableLineRaycast(evolutionLine3); DisableLineRaycast(evolutionLine4);

        Hook(treeBackButton, BackToHero);
        Hook(evolution1NodeButton, OpenInfo1);
        Hook(evolution2NodeButton, OpenInfo2);
        Hook(info1CloseButton, CloseInfo);
        Hook(info2CloseButton, CloseInfo);
        Hook(buy1Button, BuyEvolution1);
        Hook(buy2Button, BuyEvolution2);

        AddPressEffect(treeBackButton); AddPressEffect(evolution1NodeButton); AddPressEffect(evolution2NodeButton);
        AddPressEffect(info1CloseButton); AddPressEffect(info2CloseButton); AddPressEffect(buy1Button); AddPressEffect(buy2Button);
        RefreshVisualState();
    }

    void DetachInfoPanel(GameObject panel)
    {
        if (panel == null || evolutionPanel == null || !panel.transform.IsChildOf(evolutionPanel.transform)) return;
        Canvas canvas = evolutionPanel.GetComponentInParent<Canvas>();
        if (canvas != null) panel.transform.SetParent(canvas.transform, true);
    }

    public void ResetPanelsForPlay()
    {
        // Scene objects may have been left active in Edit Mode. Never let that block world input on Play.
        if (infoPanel1 != null) infoPanel1.SetActive(false);
        if (infoPanel2 != null) infoPanel2.SetActive(false);
        if (evolutionPanel != null) evolutionPanel.SetActive(false);
        if (treeBackButton != null) treeBackButton.gameObject.SetActive(true);
        SetEvolutionModal(false);
    }

    public void OpenEvolutionTree()
    {
        Bind(heroPanel);
        BaseEvolutionCard.Hide(evolutionPanel);
        if (heroPanel != null) heroPanel.ClosePanel();
        if (infoPanel1 != null) infoPanel1.SetActive(false);
        if (infoPanel2 != null) infoPanel2.SetActive(false);
        if (evolutionPanel != null) evolutionPanel.SetActive(true);
        if (treeBackButton != null) treeBackButton.gameObject.SetActive(true);
        SetEvolutionModal(true); BringCurrentPanelToFront(); RefreshVisualState();
    }

    void BackToHero()
    {
        BaseEvolutionCard.Hide(evolutionPanel);
        if (infoPanel1 != null) infoPanel1.SetActive(false);
        if (infoPanel2 != null) infoPanel2.SetActive(false);
        if (evolutionPanel != null) evolutionPanel.SetActive(false);
        SetEvolutionModal(false);
        if (heroPanel != null && bowMaster != null) heroPanel.OpenForHero(bowMaster);
    }

    void OpenInfo1() { OpenInfo(infoPanel1); }
    void OpenInfo2()
    {
        // Physical Evolution II is a continuation of Evolution I.
        if (bowMaster == null || !bowMaster.evolution1Purchased) return;
        OpenInfo(infoPanel2);
    }
    void OpenInfo(GameObject panel)
    {
        if (treeBackButton != null) treeBackButton.gameObject.SetActive(false);
        if (evolutionPanel != null) evolutionPanel.SetActive(false);
        if (infoPanel1 != null) infoPanel1.SetActive(panel == infoPanel1);
        if (infoPanel2 != null) infoPanel2.SetActive(panel == infoPanel2);
        SetEvolutionModal(true); BringCurrentPanelToFront(); RefreshVisualState();
    }
    void CloseInfo()
    {
        if (infoPanel1 != null) infoPanel1.SetActive(false);
        if (infoPanel2 != null) infoPanel2.SetActive(false);
        if (evolutionPanel != null) evolutionPanel.SetActive(true);
        if (treeBackButton != null) treeBackButton.gameObject.SetActive(true);
        SetEvolutionModal(true); BringCurrentPanelToFront(); RefreshVisualState();
    }

    void BuyEvolution1()
    {
        if (bowMaster == null) return;
        if (!bowMaster.evolution1Purchased)
        {
            if (PlayerProgress.Instance == null || !PlayerProgress.Instance.SpendEmeralds(10)) return;
            bowMaster.ApplyEvolution1();
        }
        else
        {
            // Purchased forever: click installs it; clicking the active form removes it back to base.
            bowMaster.SetActiveEvolution(bowMaster.activeEvolution == 1 ? 0 : 1);
        }
        SaveEvolutionState();
        RefreshVisualState(); if (heroPanel != null) heroPanel.Refresh();
    }

    void BuyEvolution2()
    {
        if (bowMaster == null || !bowMaster.evolution1Purchased) return;
        if (!bowMaster.evolution2Purchased)
        {
            if (PlayerProgress.Instance == null || !PlayerProgress.Instance.SpendEmeralds(20)) return;
            bowMaster.ApplyEvolution2();
        }
        else
        {
            // Removing an evolution returns the hero to its base form.
            bowMaster.SetActiveEvolution(bowMaster.activeEvolution == 2 ? 0 : 2);
        }
        SaveEvolutionState();
        RefreshVisualState(); if (heroPanel != null) heroPanel.Refresh();
    }

    void RefreshVisualState()
    {
        if (bowMaster == null) return;
        Color gold = new Color(1f, 0.78f, 0.12f, 1f), dark = new Color(0.25f, 0.25f, 0.25f, 1f);
        // Gold means ACTIVE evolution path, not merely purchased ownership.
        if (evolutionLine1 != null) evolutionLine1.color = bowMaster.activeEvolution >= 1 ? gold : dark;
        Color physical = bowMaster.activeEvolution == 2 ? gold : dark;
        if (evolutionLine2 != null) evolutionLine2.color = physical;
        if (evolutionLine3 != null) evolutionLine3.color = physical;
        if (evolutionLine4 != null) evolutionLine4.color = physical;
        if (buy1Button != null) buy1Button.interactable = bowMaster.evolution1Purchased || (PlayerProgress.Instance != null && PlayerProgress.Instance.emeralds >= 10);
        if (buy2Button != null) buy2Button.interactable = bowMaster.evolution1Purchased && (bowMaster.evolution2Purchased || (PlayerProgress.Instance != null && PlayerProgress.Instance.emeralds >= 20));
        EvolutionButtonFace.Refresh(buy1Button, bowMaster.evolution1Purchased, bowMaster.activeEvolution == 1, heroPanel);
        EvolutionButtonFace.Refresh(buy2Button, bowMaster.evolution2Purchased, bowMaster.activeEvolution == 2, heroPanel);
    }

    void SaveEvolutionState()
    {
        SaveSystem save = FindAnyObjectByType<SaveSystem>();
        if (save != null) save.Save();
    }

    void EnsureEvolutionBlocker()
    {
        Canvas canvas = evolutionPanel != null ? evolutionPanel.GetComponentInParent<Canvas>() : null;
        if (canvas == null && heroPanel != null) canvas = heroPanel.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        Transform existing = canvas.transform.Find("EvolutionModalBlocker");
        if (existing != null) evolutionModalBlocker = existing.gameObject;
        else
        {
            evolutionModalBlocker = new GameObject("EvolutionModalBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform r = evolutionModalBlocker.GetComponent<RectTransform>(); r.SetParent(canvas.transform, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            Image img = evolutionModalBlocker.GetComponent<Image>(); img.color = new Color(0f,0f,0f,0f); img.raycastTarget = true;
        }
        evolutionModalBlocker.SetActive(false);
    }
    void SetEvolutionModal(bool open)
    {
        IsEvolutionModalOpen = open; EnsureEvolutionBlocker(); if (evolutionModalBlocker == null) return;
        evolutionModalBlocker.SetActive(open);
        if (open) { evolutionModalBlocker.transform.SetAsLastSibling(); BringCurrentPanelToFront(); }
    }
    void BringCurrentPanelToFront()
    {
        if (evolutionPanel != null && evolutionPanel.activeSelf) evolutionPanel.transform.SetAsLastSibling();
        if (infoPanel1 != null && infoPanel1.activeSelf) infoPanel1.transform.SetAsLastSibling();
        if (infoPanel2 != null && infoPanel2.activeSelf) infoPanel2.transform.SetAsLastSibling();
    }

    static void DisableLineRaycast(Image i) { if (i != null) i.raycastTarget = false; }
    static Image FindImage(string name, GameObject root) { GameObject g=FindChildOrScene(name,root); return g!=null?g.GetComponent<Image>():null; }
    static void Hook(Button b, UnityEngine.Events.UnityAction a) { if(b==null)return; b.onClick.RemoveListener(a); b.onClick.AddListener(a); }
    static void AddPressEffect(Button b) { if(b!=null && b.GetComponent<SimplePressScale>()==null)b.gameObject.AddComponent<SimplePressScale>(); }
    static Button EnsureFirstButton(GameObject root, params string[] names) { foreach(var n in names){var b=EnsureButton(n,root);if(b!=null)return b;}return null; }
    static Button FindFirstButton(GameObject root, params string[] names) { foreach(var n in names){var b=FindButton(n,root);if(b!=null)return b;}return null; }
    static Button EnsureButton(string name, GameObject root)
    {
        GameObject go=FindChildOrScene(name,root); if(go==null)return null; Button b=go.GetComponent<Button>(); if(b==null)b=go.AddComponent<Button>();
        Image img=go.GetComponent<Image>(); if(img!=null)img.raycastTarget=true; b.targetGraphic=img; return b;
    }
    static Button FindButton(string name, GameObject root) { GameObject go=FindChildOrScene(name,root); return go!=null?go.GetComponent<Button>():null; }
    static GameObject FindChildOrScene(string name, GameObject root)
    {
        if(root!=null)foreach(Transform t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t.gameObject;
        return FindSceneObject(name);
    }
    static GameObject FindSceneObject(string name)
    {
        foreach(Transform t in Resources.FindObjectsOfTypeAll<Transform>())if(t.name==name&&t.gameObject.scene.IsValid())return t.gameObject; return null;
    }
}

public class SimplePressScale : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler, ICanvasRaycastFilter
{
    private Vector3 normalScale;
    private Image image, face, feedback;
    private Color normalColor, faceColor;
    private bool pressed, opaque;
    private static Sprite insetSprite;
    public static Sprite InsetSprite
    {
        get
        {
            if (insetSprite != null) return insetSprite;
            const int w=80,h=32;
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels = new Color32[w*h];
            for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    int dx=Mathf.Min(x,w-1-x),dy=Mathf.Min(y,h-1-y);
                    byte alpha=(byte)Mathf.Clamp((dx+dy-6)*127,0,255);
                    pixels[y*w+x]=new Color32(255,255,255,alpha);
                }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            tex.wrapMode=TextureWrapMode.Clamp;
            insetSprite=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
            return insetSprite;
        }
    }
    void Awake()
    {
        image=GetComponent<Image>();
        var button=GetComponent<Button>();
        // Prevent Unity's ColorTint from repainting transparent click areas.
        if(button!=null) button.transition=Selectable.Transition.None;
    }
    bool IsCloseControl => gameObject.name.IndexOf("CloseButton", System.StringComparison.OrdinalIgnoreCase)>=0;
    // Printed close buttons are beveled octagons, not large rectangular areas.
    // Preserve existing card-specific RectTransforms and trim their corners only.
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (!IsCloseControl) return true;
        var rt=transform as RectTransform;
        if(rt==null) return true;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,screenPoint,eventCamera,out Vector2 local))return false;
        Rect r=rt.rect;
        if(r.width<=0||r.height<=0)return false;
        float x=(local.x-r.xMin)/r.width, y=(local.y-r.yMin)/r.height;
        if(x<0f||x>1f||y<0f||y>1f)return false;
        return Mathf.Min(x,1f-x)+Mathf.Min(y,1f-y)>=.16f;
    }
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
    {
        var button=GetComponent<Button>();
        if(pressed || e.button!=UnityEngine.EventSystems.PointerEventData.InputButton.Left || (button!=null&&!button.interactable)) return;
        pressed=true; normalScale=transform.localScale;
        if(image!=null) normalColor=image.color;
        opaque=image!=null&&normalColor.a>.025f;
        if(IsCloseControl){
            opaque=false;
            if(!feedback){
                var shine=new GameObject("CloseLight",typeof(RectTransform),typeof(Image));
                var rect=(RectTransform)shine.transform;
                rect.SetParent(transform,false);
                rect.anchorMin=Vector2.one*.1f;rect.anchorMax=Vector2.one*.9f;
                rect.offsetMin=rect.offsetMax=Vector2.zero;
                feedback=shine.GetComponent<Image>();
                feedback.sprite=ThunderFx.Orb;feedback.preserveAspect=true;
                feedback.color=new Color(1,.93f,.8f,.55f);feedback.raycastTarget=false;
            }
            feedback.gameObject.SetActive(true);
            return;
        }
        if(opaque)
        {
            // Actual visible buttons/sprites compress only inward, retaining their alpha and silhouette.
            transform.localScale=normalScale*.94f;
            image.color=new Color(normalColor.r*.83f,normalColor.g*.83f,normalColor.b*.83f,normalColor.a);
            return;
        }
        // The transparent hitbox must NEVER become a white rectangle.
        // Equipped cards can darken the exact masked button art.
        Transform f=transform.Find("EvolutionActionFace");
        face=f!=null&&f.gameObject.activeInHierarchy ? f.GetComponent<Image>() : null;
        if(face!=null)
        {
            faceColor=face.color;
            face.color=new Color(faceColor.r*.78f,faceColor.g*.78f,faceColor.b*.78f,faceColor.a);
            return;
        }
        // Printed buy/close controls: feedback is clipped and inset inside the hitbox.
        if(feedback==null)
        {
            var go=new GameObject("PressFeedback",typeof(RectTransform),typeof(Image));
            var r=(RectTransform)go.transform; r.SetParent(transform,false);
            r.anchorMin=new Vector2(.22f,.22f);r.anchorMax=new Vector2(.78f,.78f);
            r.offsetMin=r.offsetMax=Vector2.zero;
            feedback=go.GetComponent<Image>();
            feedback.sprite=InsetSprite; feedback.type=Image.Type.Simple;
            feedback.raycastTarget=false;
            feedback.color=new Color(0,0,0,.22f);
        }
        feedback.gameObject.SetActive(true);
        feedback.transform.SetAsLastSibling();
    }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { Restore(); }
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { Restore(); }
    void OnDisable() { Restore(); }
    void Restore()
    {
        if(!pressed) return;
        pressed=false;
        if(opaque)
        {
            transform.localScale=normalScale;
            if(image!=null) image.color=normalColor;
        }
        if(face!=null) face.color=faceColor;
        face=null;
        if(feedback!=null) feedback.gameObject.SetActive(false);
    }
}
