using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CrossbowEvolutionController : MonoBehaviour
{
    HeroPanelController panel;
    Hero hero;
    GameObject modal, tree;
    readonly GameObject[] cards = new GameObject[4];
    readonly Button[] buys = new Button[4];
    Image common, junction;
    readonly Image[] redPath=new Image[3], bluePath=new Image[3];

    public static CrossbowEvolutionController EnsureFor(HeroPanelController source)
    {
        if (source == null || source.crossbowman == null || !source.crossbowman.CrossbowConfigured) return null;
        Canvas canvas = source.GetComponentInParent<Canvas>();
        if (canvas == null) return null;
        var controller = canvas.GetComponentInChildren<CrossbowEvolutionController>(true);
        if (controller == null)
        {
            var host = new GameObject("CrossbowEvolutionController");
            host.transform.SetParent(source.GetComponentInParent<Canvas>().transform, false);
            controller = host.AddComponent<CrossbowEvolutionController>();
        }
        controller.panel = source; controller.hero = source.crossbowman;
        if (controller.modal == null) controller.Build();
        return controller;
    }
    void Build()
    {
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        // Exact visual reference: Victoria's existing tree (center branch).
        modal = MakeImage("CrossbowEvolutionModal", canvas.transform, Color.clear).gameObject;
        Stretch((RectTransform)modal.transform);
        Transform reference = canvas.transform.Find("VictoriaEvolutionPanel");
        if (reference == null)
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                if (t.name == "VictoriaEvolutionPanel") { reference = t; break; }

        var bg = MakeImage("CrossbowEvolutionPanel", modal.transform, new Color(.33f,.33f,.33f,1));
        tree = bg.gameObject;
        RectTransform tr = bg.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.sizeDelta = new Vector2(-400,-100); tr.anchoredPosition = Vector2.zero;
        if (reference != null)
        {
            CopyRect((RectTransform)reference, tr);
            CopyImage(reference.GetComponent<Image>(), bg);
        }

        // Two symmetric branches with continuous lines behind nodes.
        float x=200f;
        common=Segment("Common", new Vector2(0,155),new Vector2(0,103));
        junction=Segment("Junction",new Vector2(-3,100),new Vector2(3,100));
        redPath[0]=Segment("RedHorizontal",new Vector2(-3,100),new Vector2(-x-3,100));
        redPath[1]=Segment("RedToI",new Vector2(-x,97),new Vector2(-x,15));
        redPath[2]=Segment("RedToII",new Vector2(-x,-65),new Vector2(-x,-135));
        if(hero.ThunderConfigured) {
            bluePath[0]=Segment("BlueHorizontal",new Vector2(3,100),new Vector2(x+3,100));
            bluePath[1]=Segment("BlueToI",new Vector2(x,97),new Vector2(x,15));
            bluePath[2]=Segment("BlueToII",new Vector2(x,-65),new Vector2(x,-135));
        }
        Node(reference,"VictoriaBaseImage","CrossbowBaseImage",hero.BaseReady,new Vector2(0,190),()=>BaseEvolutionCard.Open(tree,hero,Refresh));
        Node(reference,"VictoriaRedElfEvolution1Image","CrossbowRedEvolution1Image",hero.crossbowReady1,new Vector2(-x,-25),()=>OpenCard(1));
        Node(reference,"VictoriaRedElfEvolution2Image","CrossbowRedEvolution2Image",hero.crossbowReady2,new Vector2(-x,-175),()=>OpenCard(2));
        if(hero.ThunderConfigured) {
            Node(reference,"VictoriaBlueElfEvolution1Image","CrossbowBlueEvolution1Image",hero.crossbowThunderReady1,new Vector2(x,-25),()=>OpenCard(3));
            Node(reference,"VictoriaBlueElfEvolution2Image","CrossbowBlueEvolution2Image",hero.crossbowThunderReady2,new Vector2(x,-175),()=>OpenCard(4));
        }
        Transform backReference = reference != null ? reference.Find("BackButton") : null;
        if(backReference != null)
        {
            GameObject backObject = Instantiate(backReference.gameObject,tree.transform,false);
            backObject.name = "BackButton";
            backObject.SetActive(true);
            Button back = backObject.GetComponent<Button>();
            if (back == null) back = backObject.AddComponent<Button>();
            back.onClick = new Button.ButtonClickedEvent();
            back.onClick.AddListener(Back);
            back.transition = Selectable.Transition.None;
            back.interactable = true;
            if (back.GetComponent<SimplePressScale>() == null) back.gameObject.AddComponent<SimplePressScale>();
        }
        else
        {
            var back = MakeImage("BackButton",tree.transform,new Color(.22f,.22f,.22f,1));
            back.rectTransform.anchorMin = back.rectTransform.anchorMax = new Vector2(.5f,.5f);
            back.rectTransform.anchoredPosition = new Vector2(-350,215);
            back.rectTransform.sizeDelta = new Vector2(100,30);
            Hook(back.gameObject,Back);
            Text(back.transform,"Назад",Vector2.zero,new Vector2(100,30),18,true);
        }
        cards[0]=Card("CrossbowRedEvolution1InfoPanel",hero.crossbowCard1,1,out buys[0]);
        cards[1]=Card("CrossbowRedEvolution2InfoPanel",hero.crossbowCard2,2,out buys[1]);
        if(hero.ThunderConfigured) {
            cards[2]=Card("CrossbowBlueEvolution1InfoPanel",hero.crossbowThunderCard1,3,out buys[2]);
            cards[3]=Card("CrossbowBlueEvolution2InfoPanel",hero.crossbowThunderCard2,4,out buys[3]);
        }
        modal.SetActive(false);
    }
    static void CopyRect(RectTransform src, RectTransform dst)
    {
        dst.anchorMin = src.anchorMin; dst.anchorMax = src.anchorMax;
        dst.pivot = src.pivot; dst.sizeDelta = src.sizeDelta;
        dst.anchoredPosition = src.anchoredPosition;
        dst.localScale = src.localScale; dst.localRotation = src.localRotation;
    }
    static void CopyImage(Image src, Image dst)
    {
        if (src == null) return;
        dst.sprite = src.sprite; dst.type = src.type; dst.color = src.color;
        dst.material = src.material; dst.preserveAspect = src.preserveAspect;
        dst.pixelsPerUnitMultiplier = src.pixelsPerUnitMultiplier;
    }
    Image Segment(string name,Vector2 from,Vector2 to)
    {
        var i=MakeImage(name,tree.transform,new Color(.23f,.23f,.23f));
        var r=i.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
        r.anchoredPosition=(from+to)*.5f;r.sizeDelta=new Vector2(Vector2.Distance(from,to),6f);
        Vector2 d=to-from;r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        i.raycastTarget=false;return i;
    }
    void Node(Transform reference,string referenceName,string name,Sprite sprite,Vector2 pos,UnityEngine.Events.UnityAction action)
    {
        var art = MakeImage(name,tree.transform,Color.white);
        var r = art.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f,.5f);
        r.anchoredPosition = pos; r.sizeDelta = new Vector2(100,80);
        Transform src = reference != null ? reference.Find(referenceName) : null;
        if(src != null) CopyRect((RectTransform)src,r);
        // Use same height as template; keep original proportions of the crossbow sprite.
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(120,80);
        art.sprite = sprite; art.preserveAspect = true;
        art.raycastTarget = action != null;
        if(action != null) Hook(art.gameObject,action);
    }
    GameObject Card(string name, Sprite sprite,int stage,out Button buy)
    {
        var i = MakeImage(name,modal.transform,Color.white);
        i.sprite = sprite;
        var r = i.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f,.5f);
        r.sizeDelta = new Vector2(640,640f*sprite.rect.height/sprite.rect.width);
        var fit = i.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = sprite.rect.width / sprite.rect.height;
        // A surrounding rect limits the art to the same area as other evolution panels.
        var holder = new GameObject(name+"Holder",typeof(RectTransform));
        var h = (RectTransform)holder.transform; h.SetParent(modal.transform,false);
        h.anchorMin = new Vector2(.14f,.06f); h.anchorMax = new Vector2(.86f,.94f); h.offsetMin = h.offsetMax = Vector2.zero;
        r.SetParent(h,false);
        // The legacy thunder cards have the cost baked into the illustration.
        if(stage==3||stage==4){
            var info=CastleUITheme.Rect(i.transform,"ThunderEffect",new Vector2(.697f,.215f),new Vector2(.956f,stage==4?.305f:.283f),Vector2.zero,Vector2.zero);
            CastleUITheme.ImageAt(info,new Color(.048f,.028f,.019f));
            info=CastleUITheme.Rect(info,"Caption",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            CastleUITheme.Label(info,"Effect",stage==3?"+100% к скорости атаки на 7 с.":"Две неуязвимые копии на 15 с. Урон каждой — 50%.",15,CastleUITheme.Ivory,TMPro.TextAlignmentOptions.Left);
        }
        ClickArea(i.transform,"CloseButton",new Vector2(1448f/1536f,1f-86f/1024f),new Vector2(1523f/1536f,1f-12f/1024f),OpenTreeInternal);
        buy = ClickArea(i.transform,"BuyButton",new Vector2(.662f,.085f),new Vector2(.923f,.181f),()=>Toggle(stage));
        return holder;
    }
    bool Owned(int s) => s==1?hero.crossbowEvolution1Purchased:s==2?hero.crossbowEvolution2Purchased:s==3?hero.crossbowThunder1Purchased:hero.crossbowThunder2Purchased;
    bool Available(int s) => (s!=2||Owned(1)) && (s!=4||Owned(3));
    void Toggle(int stage)
    {
        if(!Owned(stage)) {
            if(!Available(stage) || PlayerProgress.Instance==null || !PlayerProgress.Instance.SpendEmeralds(stage%2==1?10:20))return;
            if(stage==1)hero.crossbowEvolution1Purchased=true;
            else if(stage==2)hero.crossbowEvolution2Purchased=true;
            else if(stage==3)hero.crossbowThunder1Purchased=true;
            else hero.crossbowThunder2Purchased=true;
        }
        hero.SetCrossbowActiveEvolution(hero.crossbowActiveEvolution==stage?0:stage);
        var save=FindAnyObjectByType<SaveSystem>();if(save!=null)save.Save();
        panel.Refresh();Refresh();
    }
    public void OpenTree()
    {
        if(modal==null)return;
        panel.ClosePanel();modal.SetActive(true);modal.transform.SetAsLastSibling();OpenTreeInternal();
    }
    void HideCards(){foreach(var c in cards)if(c!=null)c.SetActive(false);}
    void OpenTreeInternal(){HideCards();BaseEvolutionCard.Hide(tree);tree.SetActive(true);Refresh();}
    void OpenCard(int stage){if(cards[stage-1]==null)return;HideCards();tree.SetActive(false);cards[stage-1].SetActive(true);Refresh();}
    void Back(){modal.SetActive(false);panel.OpenForHero(hero);}
    void Refresh()
    {
        int a=hero.crossbowActiveEvolution;
        Color gold=new Color(1,.72f,.08f,1),dark=new Color(.23f,.23f,.23f,1);
        common.color=junction.color=a>0?gold:dark;
        for(int i=0;i<3;i++){
            if(redPath[i]!=null)redPath[i].color=(a==1||a==2)&&(i<2||a==2)?gold:dark;
            if(bluePath[i]!=null)bluePath[i].color=(a==3||a==4)&&(i<2||a==4)?gold:dark;
        }
        int gems=PlayerProgress.Instance!=null?PlayerProgress.Instance.emeralds:0;
        for(int i=0;i<4;i++)if(buys[i]!=null){
            int stage=i+1;
            buys[i].interactable=Owned(stage)||(Available(stage)&&gems>=(stage%2==1?10:20));
            EvolutionButtonFace.Refresh(buys[i],Owned(stage),a==stage,panel);
        }
    }
    static Image MakeImage(string name,Transform parent,Color color)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Image));
        var img = go.GetComponent<Image>(); img.rectTransform.SetParent(parent,false); img.color=color; return img;
    }
    static void Stretch(RectTransform r,float margin=0)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(margin,margin);r.offsetMax=new Vector2(-margin,-margin);
    }
    static Button Hook(GameObject go,UnityEngine.Events.UnityAction action)
    {
        var b = go.AddComponent<Button>(); b.targetGraphic=go.GetComponent<Image>();
        b.transition=Selectable.Transition.None; b.onClick.AddListener(action);
        go.AddComponent<SimplePressScale>();
        return b;
    }
    static Button ClickArea(Transform parent,string name,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action)
    {
        var i=MakeImage(name,parent,Color.clear); var r=i.rectTransform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;
        return Hook(i.gameObject,action);
    }
    void Text(Transform parent,string value,Vector2 anchorOffset,Vector2 size,int fontSize,bool stretch=false)
    {
        var g=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));
        var r=(RectTransform)g.transform;r.SetParent(parent,false);
        if(stretch) Stretch(r); else { r.anchorMin=r.anchorMax=new Vector2(.5f,.5f)+anchorOffset;r.sizeDelta=size;r.anchoredPosition=Vector2.zero; }
        var t=g.GetComponent<TextMeshProUGUI>(); if(panel.heroNameText!=null)t.font=panel.heroNameText.font;
        t.text=value;t.alignment=TextAlignmentOptions.Center;t.fontSize=fontSize;t.raycastTarget=false;t.color=new Color(1,.88f,.63f,1);
    }
}
