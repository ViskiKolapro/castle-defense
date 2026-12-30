using UnityEngine;
using UnityEngine.UI;

public class VictoriaEvolutionController : MonoBehaviour
{
    static VictoriaEvolutionController instance;
    HeroPanelController heroPanel;
    Hero victoria;

    GameObject tree, red1Info, red2Info, blue1Info, blue2Info, blocker;
    Button back, red1Node, red2Node, blue1Node, blue2Node;
    Button red1Close, red2Close, blue1Close, blue2Close, red1Buy, red2Buy, blue1Buy, blue2Buy;
    Image[] lines = new Image[6];
    readonly Color dark = new Color(0.23f,0.23f,0.23f,1f);
    readonly Color gold = new Color(1f,0.72f,0.08f,1f);

    public static VictoriaEvolutionController EnsureFor(HeroPanelController panel)
    {
        if (instance == null) instance = FindAnyObjectByType<VictoriaEvolutionController>(FindObjectsInactive.Include);
        if (instance == null)
        {
            var go = new GameObject("VictoriaEvolutionController");
            instance = go.AddComponent<VictoriaEvolutionController>();
        }
        instance.Setup(panel);
        return instance;
    }

    void Setup(HeroPanelController panel)
    {
        heroPanel = panel;
        victoria = panel != null ? panel.victoria : null;
        tree = Find("VictoriaEvolutionPanel");
        red1Info = Find("VictoriaRedElfEvolution1InfoPanel");
        red2Info = Find("VictoriaRedElfEvolution2InfoPanel");
        blue1Info = Find("VictoriaBlueElfEvolution1InfoPanel");
        blue2Info = Find("VictoriaBlueElfEvolution2InfoPanel");
        if (tree == null) return;

        DetachInfoPanel(red1Info);
        DetachInfoPanel(red2Info);
        DetachInfoPanel(blue1Info);
        DetachInfoPanel(blue2Info);

        back = FindButton(tree, "BackButton");
        BaseEvolutionCard.Attach(tree,victoria,"VictoriaBaseImage",Refresh);
        red1Node = EnsureButton(tree, "VictoriaRedElfEvolution1Image");
        red2Node = EnsureButton(tree, "VictoriaRedElfEvolution2Image");
        blue1Node = EnsureButton(tree, "VictoriaBlueElfEvolution1Image");
        blue2Node = EnsureButton(tree, "VictoriaBlueElfEvolution2Image");
        red1Close = FindButton(red1Info, "VictoriaRedElfEvolution1CloseButton");
        red2Close = FindButton(red2Info, "VictoriaRedElfEvolution2CloseButton");
        blue1Close = FindButton(blue1Info, "VictoriaBlueElfEvolution1CloseButton");
        blue2Close = FindButton(blue2Info, "VictoriaBlueElfEvolution2CloseButton");
        red1Buy = FindButton(red1Info, "VictoriaRedElfEvolution1BuyButton");
        red2Buy = FindButton(red2Info, "VictoriaRedElfEvolution2BuyButton");
        blue1Buy = FindButton(blue1Info, "VictoriaBlueElfEvolution1BuyButton");
        blue2Buy = FindButton(blue2Info, "VictoriaBlueElfEvolution2BuyButton");
        for (int i=0;i<6;i++) { lines[i]=FindImage(tree,"EvolutionLine"+(i+1)); if(lines[i]!=null) lines[i].raycastTarget=false; }

        ConnectLines();
        Hook(back, CloseTree); Hook(red1Node, ()=>OpenInfo(red1Info)); Hook(red2Node, OpenRed2); Hook(blue1Node, ()=>OpenInfo(blue1Info)); Hook(blue2Node, OpenBlue2);
        Hook(red1Close, ReturnToTree); Hook(red2Close, ReturnToTree); Hook(blue1Close, ReturnToTree); Hook(blue2Close, ReturnToTree);
        Hook(red1Buy, ToggleRed1); Hook(red2Buy, ToggleRed2); Hook(blue1Buy, ToggleBlue1); Hook(blue2Buy, ToggleBlue2);
        AddPressEffect(back); AddPressEffect(red1Node); AddPressEffect(red2Node); AddPressEffect(blue1Node); AddPressEffect(blue2Node);
        AddPressEffect(red1Close); AddPressEffect(red2Close); AddPressEffect(blue1Close); AddPressEffect(blue2Close);
        AddPressEffect(red1Buy); AddPressEffect(red2Buy); AddPressEffect(blue1Buy); AddPressEffect(blue2Buy);
        EnsureBlocker(); Refresh();
    }

    void ConnectLines()
    {
        var root=FindImage(tree,"VictoriaBaseImage");
        if(root==null||red1Node==null||red2Node==null||blue1Node==null||blue2Node==null)return;
        var a=root.rectTransform;
        var l1=(RectTransform)red1Node.transform; var l2=(RectTransform)red2Node.transform;
        var r1=(RectTransform)blue1Node.transform; var r2=(RectTransform)blue2Node.transform;
        if(a.parent!=tree.transform||l1.parent!=a.parent||r1.parent!=a.parent||l2.parent!=a.parent||r2.parent!=a.parent)return;
        float joint=Mathf.Lerp(a.anchoredPosition.y,r1.anchoredPosition.y,.52f);
        float x=a.anchoredPosition.x, left=l2.anchoredPosition.x;
        for(int i=0;i<6;i++)
        {
            if(lines[i]==null){
                var go=new GameObject("EvolutionLine"+(i+1),typeof(RectTransform),typeof(Image));
                go.transform.SetParent(tree.transform,false);
                lines[i]=go.GetComponent<Image>();
                go.transform.SetAsFirstSibling();
            }
            lines[i].gameObject.SetActive(true);lines[i].enabled=true;lines[i].raycastTarget=false;
        }
        PlaceLine(0,x,a.anchoredPosition.y-a.rect.height*.5f+2,x,joint);
        PlaceLine(1,left,joint,x,joint);
        PlaceLine(2,left,joint,left,l1.anchoredPosition.y+l1.rect.height*.5f-2);
        PlaceLine(3,left,l1.anchoredPosition.y-l1.rect.height*.5f+2,left,l2.anchoredPosition.y+l2.rect.height*.5f-2);
        PlaceLine(4,x,joint,x,r1.anchoredPosition.y+r1.rect.height*.5f-2);
        PlaceLine(5,x,r1.anchoredPosition.y-r1.rect.height*.5f+2,x,r2.anchoredPosition.y+r2.rect.height*.5f-2);
    }
    void PlaceLine(int index,float x0,float y0,float x1,float y1)
    {
        var r=lines[index].rectTransform;
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.localRotation=Quaternion.identity;
        r.anchoredPosition=new Vector2((x0+x1)*.5f,(y0+y1)*.5f);
        r.sizeDelta=new Vector2(Mathf.Abs(x1-x0)+6,Mathf.Abs(y1-y0)+6);
    }
    public void ResetPanelsForPlay()
    {
        if(tree!=null) tree.SetActive(false); if(red1Info!=null) red1Info.SetActive(false); if(red2Info!=null) red2Info.SetActive(false); if(blue1Info!=null) blue1Info.SetActive(false); if(blue2Info!=null) blue2Info.SetActive(false);
        SetBlock(false);
    }

    public void OpenEvolutionTree()
    {
        Setup(heroPanel); if(tree==null) return;
        BaseEvolutionCard.Hide(tree);
        HeroPanelController.CloseAnyOpenPanel();
        HideInfos(); tree.SetActive(true); SetBlock(true); tree.transform.SetAsLastSibling(); Refresh();
    }

    void CloseTree(){ BaseEvolutionCard.Hide(tree); if(tree!=null) tree.SetActive(false); HideInfos(); SetBlock(false); }
    void ReturnToTree(){ HideInfos(); if(tree!=null){tree.SetActive(true); tree.transform.SetAsLastSibling();} SetBlock(true); Refresh(); }
    void OpenInfo(GameObject info)
    {
        if(!info)return;
        if(tree)tree.SetActive(false);
        HideInfos();info.SetActive(true);SetBlock(true);info.transform.SetAsLastSibling();
        Refresh();
        Canvas.ForceUpdateCanvases();
        UpdateCard(info,info==red1Info?1:info==red2Info?2:info==blue1Info?3:4);
    }

    internal static Sprite DrainArt(bool blue){
        GameObject card=instance?(blue?instance.blue1Info:instance.red1Info):null;
        if(!card)card=Find(blue?"VictoriaBlueElfEvolution1InfoPanel":"VictoriaRedElfEvolution1InfoPanel");
        var art=CardImage(card);
        return art?art.sprite:null;
    }
    static Image CardImage(GameObject info)
    {
        if(!info)return null;
        Image art=null;
        float largest=0;
        foreach(var im in info.GetComponentsInChildren<Image>(true)){
            if(!im.sprite || im.GetComponent<Button>())continue;
            Rect rect=im.sprite.rect;
            if(rect.width<300 || rect.height<220 || rect.width<rect.height*1.05f)continue;
            if(rect.width*rect.height>largest){largest=rect.width*rect.height;art=im;}
        }
        return art;
    }

    void UpdateCard(GameObject info,int stage)
    {
        var art=CardImage(info);
        if(!art||art.transform.Find("VictoriaBalance"))return;
        var root=CastleUITheme.Rect(art.transform,"VictoriaBalance",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        if(art.preserveAspect){
            var fit=root.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=art.sprite.rect.width/art.sprite.rect.height;
        }
        bool blue=stage>=3;
        var first=stage==2?CardImage(red1Info):stage==4?CardImage(blue1Info):art;
        if(!first)return;
        var src=first.sprite;
        if(stage==1){
            CardPrint.Slice(root,"Health",src,479,121,18,29,476,186,19,29);
        }else if(stage==3){
            for(int i=0;i<2;i++){
                int y=207+73*i;
                CardPrint.Slice(root,"Ink"+i,src,466,y-17,20,34,498,y-17,22,34);
                CardPrint.Type(root,"Drain"+i,"3",498,y-21,24,42,new Color(.065f,.716f,1f),true);
            }
        }else if(blue){
            CardPrint.Fill(root,"Backing",54,3,540,469,new Color(.005f,.016f,.042f));
            CardPrint.Slice(root,"Vampirism",src,40,169,552,149,56,27,536,157);
            CardPrint.Slice(root,"ExtraHit",art.sprite,56,243,536,104,56,192,536,122);
            CardPrint.Slice(root,"Accuracy",src,40,314,552,103,56,322,536,119);
        }else{
            CardPrint.Fill(root,"Backing",40,-2,548,460,new Color(.047f,.014f,.012f));
            CardPrint.Slice(root,"Vampirism",src,39,167,550,89,42,26,544,89);
            CardPrint.Slice(root,"Critical",src,39,44,550,66,42,125,544,66);
            CardPrint.Slice(root,"ClearCrit",src,257,55,160,44,146,134,420,46);
            CardPrint.Type(root,"CriticalName","Шанс критического удара",154,139,322,36,new Color(.79f,.77f,.74f),false,TextAnchor.MiddleLeft);
            CardPrint.Type(root,"CriticalValue","+5%",477,136,83,42,new Color(1f,.12f,.20f),true);
            CardPrint.Slice(root,"Bleeding",src,39,266,550,174,39,214,550,174);
            CardPrint.Slice(root,"Chance",src,479,121,18,29,518,235,11.8f,20);
        }
    }
    void OpenRed2(){ OpenInfo(red2Info); }
    void OpenBlue2(){ OpenInfo(blue2Info); }
    void HideInfos(){ if(red1Info!=null)red1Info.SetActive(false); if(red2Info!=null)red2Info.SetActive(false); if(blue1Info!=null)blue1Info.SetActive(false); if(blue2Info!=null)blue2Info.SetActive(false); }

    void ToggleRed1()
    {
        if(victoria==null)return;
        if(!victoria.victoriaRedEvolution1Purchased){ if(!Spend(10))return; victoria.victoriaRedEvolution1Purchased=true; victoria.SetVictoriaActiveEvolution(1); }
        else victoria.SetVictoriaActiveEvolution(victoria.victoriaActiveEvolution==1 ? 0 : 1);
        KeepAudio.Play("robe"); SaveEvolutionState(); Refresh();
    }
    void ToggleRed2()
    {
        if(victoria==null)return;
        if(!victoria.victoriaRedEvolution2Purchased)
        {
            if(!Spend(20))return;
            victoria.victoriaRedEvolution1Purchased=true;
            victoria.victoriaRedEvolution2Purchased=true;
        }
        victoria.SetVictoriaActiveEvolution(victoria.victoriaActiveEvolution == 2 ? 0 : 2);
        KeepAudio.Play("robe"); SaveEvolutionState(); Refresh();
    }
    void ToggleBlue1()
    {
        if(victoria==null)return;
        if(!victoria.victoriaBlueEvolution1Purchased){ if(!Spend(10))return; victoria.victoriaBlueEvolution1Purchased=true; victoria.SetVictoriaActiveEvolution(3); }
        else victoria.SetVictoriaActiveEvolution(victoria.victoriaActiveEvolution==3 ? 0 : 3);
        KeepAudio.Play("robe"); SaveEvolutionState(); Refresh();
    }
    void ToggleBlue2()
    {
        if(victoria==null)return;
        if(!victoria.victoriaBlueEvolution2Purchased)
        {
            if(!Spend(20))return;
            victoria.victoriaBlueEvolution1Purchased=true;
            victoria.victoriaBlueEvolution2Purchased=true;
        }
        victoria.SetVictoriaActiveEvolution(victoria.victoriaActiveEvolution == 4 ? 0 : 4);
        KeepAudio.Play("robe"); SaveEvolutionState(); Refresh();
    }
    void SaveEvolutionState(){ var s=FindAnyObjectByType<SaveSystem>(); if(s!=null) s.Save(); }
    bool Spend(int amount){ return EvolutionButtonFace.Allows(victoria,amount==10?1:2) && PlayerProgress.Instance!=null && PlayerProgress.Instance.SpendEmeralds(amount); }

    void Refresh()
    {
        if(victoria==null)return;
        for(int i=0;i<lines.Length;i++) if(lines[i]!=null) lines[i].color=dark;
        int a=victoria.victoriaActiveEvolution;
        if(a==1 || a==2)
        {
            Paint(0); Paint(1); Paint(2);
            if(a==2) Paint(3);
            BringLineToFront(1);
        }
        else if(a==3 || a==4)
        {
            Paint(0); Paint(4);
            if(a==4) Paint(5);
            BringLineToFront(4);
        }
        if(red1Buy!=null) red1Buy.interactable=victoria.victoriaRedEvolution1Purchased || CanAfford(10);
        if(red2Buy!=null) red2Buy.interactable=victoria.victoriaRedEvolution2Purchased || CanAfford(20);
        if(blue1Buy!=null) blue1Buy.interactable=victoria.victoriaBlueEvolution1Purchased || CanAfford(10);
        if(blue2Buy!=null) blue2Buy.interactable=victoria.victoriaBlueEvolution2Purchased || CanAfford(20);
        EvolutionButtonFace.Refresh(red1Buy, victoria.victoriaRedEvolution1Purchased, a == 1, heroPanel,0,victoria,1);
        EvolutionButtonFace.Refresh(red2Buy, victoria.victoriaRedEvolution2Purchased, a == 2, heroPanel,0,victoria,2);
        EvolutionButtonFace.Refresh(blue1Buy, victoria.victoriaBlueEvolution1Purchased, a == 3, heroPanel,0,victoria,3);
        EvolutionButtonFace.Refresh(blue2Buy, victoria.victoriaBlueEvolution2Purchased, a == 4, heroPanel,0,victoria,4);
    }
    void Paint(int i){ if(i>=0&&i<lines.Length&&lines[i]!=null) lines[i].color=gold; }
    void BringLineToFront(int i)
    {
        if(i<0 || i>=lines.Length || lines[i]==null) return;
        lines[i].transform.SetAsLastSibling();
        if(red1Node!=null) red1Node.transform.SetAsLastSibling();
        if(red2Node!=null) red2Node.transform.SetAsLastSibling();
        if(blue1Node!=null) blue1Node.transform.SetAsLastSibling();
        if(blue2Node!=null) blue2Node.transform.SetAsLastSibling();
        if(back!=null) back.transform.SetAsLastSibling();
    }
    bool CanAfford(int n){ return PlayerProgress.Instance!=null && PlayerProgress.Instance.emeralds>=n; }

    void DetachInfoPanel(GameObject info)
    {
        if (info == null || tree == null) return;
        Transform treeParent = tree.transform.parent;
        if (treeParent == null || info.transform.parent != tree.transform) return;
        info.transform.SetParent(treeParent, true);
    }

    void EnsureBlocker()
    {
        if(tree==null)return; Canvas c=tree.GetComponentInParent<Canvas>(); if(c==null)return;
        Transform e=c.transform.Find("VictoriaEvolutionModalBlocker");
        if(e!=null) blocker=e.gameObject; else { blocker=new GameObject("VictoriaEvolutionModalBlocker",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)); var r=blocker.GetComponent<RectTransform>(); r.SetParent(c.transform,false); r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero; var im=blocker.GetComponent<Image>();im.color=Color.clear;im.raycastTarget=true; }
        blocker.SetActive(false);
    }
    void SetBlock(bool on){ EnsureBlocker(); if(blocker==null)return; blocker.SetActive(on); if(on){blocker.transform.SetAsLastSibling(); if(tree!=null&&tree.activeSelf)tree.transform.SetAsLastSibling(); if(red1Info!=null&&red1Info.activeSelf)red1Info.transform.SetAsLastSibling(); if(red2Info!=null&&red2Info.activeSelf)red2Info.transform.SetAsLastSibling(); if(blue1Info!=null&&blue1Info.activeSelf)blue1Info.transform.SetAsLastSibling(); if(blue2Info!=null&&blue2Info.activeSelf)blue2Info.transform.SetAsLastSibling();} }

    static GameObject Find(string n){ foreach(var t in Resources.FindObjectsOfTypeAll<Transform>()) if(t!=null&&t.name==n&&t.gameObject.scene.IsValid()) return t.gameObject; return null; }
    static Button FindButton(GameObject root,string n){ if(root==null)return null; foreach(var t in root.GetComponentsInChildren<Transform>(true)) if(t.name==n)return t.GetComponent<Button>(); return null; }
    static Button EnsureButton(GameObject root,string n){ var b=FindButton(root,n); if(b!=null)return b; if(root==null)return null; foreach(var t in root.GetComponentsInChildren<Transform>(true)) if(t.name==n)return t.gameObject.AddComponent<Button>(); return null; }
    static Image FindImage(GameObject root,string n){ if(root==null)return null; foreach(var t in root.GetComponentsInChildren<Transform>(true)) if(t.name==n)return t.GetComponent<Image>(); return null; }
    static void Hook(Button b,UnityEngine.Events.UnityAction a){ if(b==null)return; b.onClick.RemoveAllListeners(); b.onClick.AddListener(a); }
    static void AddPressEffect(Button b){ if(b!=null && b.GetComponent<SimplePressScale>()==null) b.gameObject.AddComponent<SimplePressScale>(); }
}

internal static class CardPrint
{
    internal static void Attack(Transform row,bool speed,bool blue,string bonus)
    {
        var src=VictoriaEvolutionController.DrainArt(blue);
        string label=speed?"Скорость атаки":"Урон";
        void TextPart(string key,string text,float x,float width,Color color,bool heavy){
            var rt=CastleUITheme.Rect(row,key,new Vector2(x,.10f),new Vector2(x+width,.90f),Vector2.zero,Vector2.zero);
            var t=rt.gameObject.AddComponent<Text>();
            t.raycastTarget=false;t.text=text;t.color=color;t.alignByGeometry=true;
            t.font=Resources.Load<Font>("CardType/LiberationSerif-"+(heavy?"Bold":"Regular"));
            t.alignment=heavy?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=4;t.resizeTextMaxSize=48;
        }
        Color accent=blue?new Color(.1f,.77f,1):new Color(1,.22f,.28f);
        if(!src){
            var icon=CastleUITheme.ImageAt(CastleUITheme.Rect(row,"Symbol",new Vector2(.02f,.06f),new Vector2(.15f,.94f),Vector2.zero,Vector2.zero),Color.white,RiftArt.Icon(speed?1:0));
            icon.preserveAspect=true;
            TextPart("Label",label,.18f,.48f,Color.white,false);
            TextPart("Value",bonus,.68f,.28f,accent,true);return;
        }
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(src);
        void Part(string key,float x,float y,float w,float h,float dest,float top){
            var rect=CastleUITheme.Rect(row,key,new Vector2(dest/550f,1-(top+h)/62f),
                new Vector2((dest+w)/550f,1-top/62f),Vector2.zero,Vector2.zero);
            var img=rect.gameObject.AddComponent<RawImage>();img.raycastTarget=false;
            img.texture=src.texture;
            float dx=(uv.z-uv.x)/1536f,dy=(uv.w-uv.y)/1024f;
            img.uvRect=new Rect(uv.x+(896+x)*dx,uv.y+(640-y-h)*dy,w*dx,h*dy);
        }
        float sy=speed?107:46;
        Part(label,41,sy,397,62,0,0);
        Part("Blank1",362,sy,62,62,397,0);
        Part("Blank2",362,sy,61,62,459,0);
        Part("Border",561,sy,30,62,520,0);
        if(bonus=="+50%"){
            Part("Plus",448,116,20,42,435,10);
            Part("Amount",479,116,71,42,457,10);
        }else if(bonus=="+100%"||bonus=="+150%")
            Part("Amount",444,bonus=="+100%"?55:116,109,42,403,10);
        else TextPart("Value",bonus,.68f,.26f,accent,true);
    }
    internal static RectTransform Area(Transform parent,string name,float x,float y,float w,float h)
        => CastleUITheme.Rect(parent,name,new Vector2((896+x)/1536,(640-y-h)/1024),
            new Vector2((896+x+w)/1536,(640-y)/1024),Vector2.zero,Vector2.zero);

    internal static void Fill(Transform parent,string name,float x,float y,float w,float h,Color ink)
        => CastleUITheme.ImageAt(Area(parent,name,x,y,w,h),ink);

    internal static void Slice(Transform parent,string name,Sprite source,float sx,float sy,float sw,float sh,
        float x,float y,float w,float h)
    {
        var view=Area(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
        view.raycastTarget=false;
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(source);
        float ax=(uv.z-uv.x)/1536f,ay=(uv.w-uv.y)/1024f;
        view.texture=source.texture;
        view.uvRect=new Rect(uv.x+(896+sx)*ax,uv.y+(640-sy-sh)*ay,sw*ax,sh*ay);
    }

    internal static void Type(Transform parent,string name,string value,float x,float y,float w,float h,
        Color color,bool heavy,TextAnchor alignment=TextAnchor.MiddleCenter)
    {
        var label=Area(parent,name,x,y,w,h).gameObject.AddComponent<UnityEngine.UI.Text>();
        label.raycastTarget=false;
        label.font=Resources.Load<Font>("CardType/LiberationSerif-"+(heavy?"Bold":"Regular"));
        label.color=color;
        label.alignment=alignment;
        label.alignByGeometry=true;
        label.horizontalOverflow=HorizontalWrapMode.Wrap;
        label.resizeTextForBestFit=true;
        label.resizeTextMinSize=4;
        label.resizeTextMaxSize=96;
        label.text=value;
    }
}
