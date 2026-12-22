using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Same artwork, tree geometry, buttons and card layout as FireMageEvolutionController.
public sealed class SupportEvolutionUI : MonoBehaviour
{
    HeroPanelController panel;
    Hero hero;
    SupportHero support;
    GameObject modal,tree,card;
    Image firstLine,secondLine;
    int selectedStage;
    Sprite frameTemplate;
    // Normalized crops of the actual 1536x1024 Crossbowman card art.
    static readonly Rect ActionCrop=Rect.MinMaxRect(1014f/1536f,84f/1024f,1414f/1536f,184f/1024f);
    static readonly Rect CloseCrop=Rect.MinMaxRect(1448f/1536f,938f/1024f,1523f/1536f,1012f/1024f);
    readonly System.Collections.Generic.List<Sprite> croppedButtons=new System.Collections.Generic.List<Sprite>();
    Sprite ReferenceCard(int stage)
    {
        if(panel==null||panel.crossbowman==null)return null;
        var h=panel.crossbowman;
        return stage>=2?h.crossbowCard2:h.crossbowCard1;
    }
    Sprite CropButton(Sprite source,Rect uv)
    {
        if(source==null||source.texture==null)return null;
        try{
            var r=source.textureRect;
            var crop=new Rect(r.x+r.width*uv.x,r.y+r.height*uv.y,r.width*uv.width,r.height*uv.height);
            var sprite=Sprite.Create(source.texture,crop,new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
            croppedButtons.Add(sprite);return sprite;
        }catch(System.Exception){return null;}
    }
    Button ArtButton(Transform parent,string name,Rect uv,Sprite source,string fallback,System.Action click)
    {
        var sprite=CropButton(source,uv);
        if(sprite==null)return CastleUITheme.NewButton(R(parent,name,uv.x,uv.y,uv.width,uv.height),fallback,click);
        var image=Box(parent,name,uv.x,uv.y,uv.width,uv.height,Color.white,sprite,true);
        var b=image.gameObject.AddComponent<Button>();
        b.targetGraphic=image;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>click());
        b.gameObject.AddComponent<SimplePressScale>();return b;
    }
    void ReleaseButtonSprites()
    {
        foreach(var sprite in croppedButtons)if(sprite!=null)Destroy(sprite);
        croppedButtons.Clear();
    }
    void OnDestroy(){ReleaseButtonSprites();if(frameTemplate!=null)Destroy(frameTemplate);}
    static readonly Color Gold=new Color(1f,.72f,.08f,1),Dim=new Color(.23f,.23f,.23f,1);
    static readonly Color WarmGold=new Color(1f,.81f,.43f,1),Ember=new Color(1f,.48f,.19f,1);

    public static void Open(HeroPanelController panel,SupportHero support)
    {
        if(panel==null||support==null||support.hero==null||!support.hero.isPurchased)return;
        var canvas=panel.GetComponentInParent<Canvas>();
        if(canvas==null)return;
        var old=canvas.transform.Find("SupportEvolutionModal");
        if(old!=null){old.gameObject.SetActive(false);old.SetParent(null,false);Destroy(old.gameObject);}
        var root=Box(canvas.transform,"SupportEvolutionModal",0,0,1,1,Color.clear,null,true);
        var c=root.gameObject.AddComponent<SupportEvolutionUI>();
        c.panel=panel;c.hero=support.hero;c.support=support;c.modal=root.gameObject;
        panel.ClosePanel();c.modal.transform.SetAsLastSibling();c.Build(canvas.transform);c.ShowTree();
    }
    static RectTransform R(Transform parent,string name,float x,float y,float w,float h)
        =>CastleUITheme.Rect(parent,name,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
    static TMP_Text T(Transform parent,string name,float x,float y,float w,float h,string text,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
        =>CastleUITheme.Label(R(parent,name,x,y,w,h),name,text,size,color,align);
    static Image Box(Transform parent,string name,float x,float y,float w,float h,Color c,Sprite s=null,bool raycast=false)
        =>CastleUITheme.ImageAt(R(parent,name,x,y,w,h),c,s,raycast);
    static Image Portrait(Transform parent,string name,float x,float y,float w,float h,Sprite s)
    {
        var img=Box(parent,name,x,y,w,h,Color.white,UIPortraitTrim.Visible(s));img.preserveAspect=true;return img;
    }
    static void CopyRect(RectTransform src,RectTransform dst)
    {
        dst.anchorMin=src.anchorMin;dst.anchorMax=src.anchorMax;dst.pivot=src.pivot;
        dst.sizeDelta=src.sizeDelta;dst.anchoredPosition=src.anchoredPosition;
        dst.localScale=src.localScale;dst.localRotation=src.localRotation;
    }
    static void CopyImage(Image src,Image dst)
    {
        if(src==null)return;
        dst.sprite=src.sprite;dst.type=src.type;dst.color=src.color;dst.material=src.material;
        dst.preserveAspect=src.preserveAspect;dst.pixelsPerUnitMultiplier=src.pixelsPerUnitMultiplier;
    }
    Image Segment(string name,Vector2 from,Vector2 to)
    {
        var image=Box(tree.transform,name,0,0,1,1,Dim);
        var r=image.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
        r.sizeDelta=new Vector2(Vector2.Distance(from,to),6f);r.anchoredPosition=(from+to)*.5f;
        var d=to-from;r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);return image;
    }
    void Node(Transform reference,string referenceName,string name,Sprite sprite,Vector2 pos,UnityEngine.Events.UnityAction action)
    {
        var image=Box(tree.transform,name,0,0,1,1,Color.white,UIPortraitTrim.Visible(sprite),true);
        var r=image.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
        var src=reference!=null?reference.Find(referenceName) as RectTransform:null;
        if(src!=null)CopyRect(src,r);
        r.anchoredPosition=pos;r.sizeDelta=new Vector2(120,80);image.preserveAspect=true;
        var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;b.transition=Selectable.Transition.None;
        b.onClick.AddListener(action);r.gameObject.AddComponent<SimplePressScale>();
    }
    void Build(Transform canvas)
    {
        var reference=canvas.Find("VictoriaEvolutionPanel");
        if(reference==null)foreach(var t in canvas.GetComponentsInChildren<Transform>(true))
            if(t.name=="VictoriaEvolutionPanel"){reference=t;break;}
        var bg=Box(modal.transform,"SupportEvolutionPanel",0,0,1,1,new Color(.33f,.33f,.33f,1),null,true);
        tree=bg.gameObject;
        bg.rectTransform.sizeDelta=new Vector2(-400,-100);bg.rectTransform.anchoredPosition=Vector2.zero;
        if(reference!=null){CopyRect((RectTransform)reference,bg.rectTransform);CopyImage(reference.GetComponent<Image>(),bg);}
        // One vertical branch: original sprite geometry, no separate cards or labels.
        firstLine=Segment("ToEvolutionI",new Vector2(0,150),new Vector2(0,35));
        secondLine=Segment("ToEvolutionII",new Vector2(0,-45),new Vector2(0,-135));
        Node(reference,"VictoriaBaseImage","SupportBaseImage",support.forms[0],new Vector2(0,190),()=>BaseEvolutionCard.Open(tree,hero,RefreshTree));
        Node(reference,"VictoriaBlueElfEvolution1Image","SupportEvolution1Image",support.forms[1],new Vector2(0,-5),()=>ShowCard(1));
        Node(reference,"VictoriaBlueElfEvolution2Image","SupportEvolution2Image",support.forms[2],new Vector2(0,-175),()=>ShowCard(2));
        var backRef=reference!=null?reference.Find("BackButton"):null;
        if(backRef!=null){
            var backObject=Instantiate(backRef.gameObject,tree.transform,false);
            backObject.name="BackButton";backObject.SetActive(true);
            var back=backObject.GetComponent<Button>();if(back==null)back=backObject.AddComponent<Button>();
            back.onClick=new Button.ButtonClickedEvent();back.onClick.AddListener(Back);back.transition=Selectable.Transition.None;back.interactable=true;
            if(back.GetComponent<SimplePressScale>()==null)back.gameObject.AddComponent<SimplePressScale>();
        }else CastleUITheme.NewButton(R(tree.transform,"BackButton",-.17f,.94f,.16f,.065f),"Назад",Back);
    }
    bool Owned(int stage)=>stage==1?support.owned1:support.owned2;
    bool Available(int stage)=>stage==1||support.owned1;
    int Cost(int stage)=>stage==1?20:40;
    string FormName(int stage)=>support.IsGold?(stage==1?"Королевский казначей":"Владыка сокровищ"):(stage==1?"Архивариус":"Верховный хранитель");
    void ClearCard()
    {
        if(card==null)return;
        card.SetActive(false);card.transform.SetParent(null,false);Destroy(card);card=null;ReleaseButtonSprites();
    }
    void ShowTree(){ClearCard();BaseEvolutionCard.Hide(tree);tree.SetActive(true);RefreshTree();}
    void RefreshTree()
    {
        firstLine.color=support.stage>=1?Gold:Dim;
        secondLine.color=support.stage>=2?Gold:Dim;
    }
    void ShowCard(int stage)
    {
        selectedStage=stage;tree.SetActive(false);ClearCard();
        card=R(modal.transform,"SupportCardHolder",.14f,.06f,.72f,.88f).gameObject;
        // Use the actual blank right-hand frame from the existing Fire Mage card.
        if(frameTemplate==null)frameTemplate=FireMageSetup.LoadEvolutionCard(1);
        var template=frameTemplate;
        var art=Box(card.transform,"Illustration",0,0,1,1,new Color(.055f,.027f,.014f,1),null,true);
        var fit=art.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1.5f;
        var p=art.transform;
        var artwork=support.art[stage];
        // Preserve the portrait proportions, removing only some lower background
        // to fill the left side of the same landscape card.
        var portrait=artwork;
        if(artwork!=null&&artwork!=support.forms[stage]){
            float wanted=.575f*1.5f,aspect=artwork.rect.width/artwork.rect.height;
            Rect crop=aspect<wanted?new Rect(0,1-aspect/wanted,1,aspect/wanted):new Rect((1-wanted/aspect)*.5f,0,wanted/aspect,1);
            portrait=CropButton(artwork,crop)??artwork;
        }
        var left=Box(p,"HeroArtwork",0,0,.575f,1,Color.white,portrait);
        left.preserveAspect=portrait==support.forms[stage];
        DrawEnvironment(p,artwork,stage);
        var frame=EvolutionCardArt.Frame(template);
        if(frame!=null)Box(p,"ReferenceFrame",.575f,0,.425f,1,Color.white,frame);
        else Box(p,"ReferenceFrame",.578f,.035f,.417f,.93f,Color.white,CastleUITheme.Frame());
        var title=T(p,"Title",.617f,.875f,.325f,.074f,"Эволюция "+(stage==1?"I":"II"),37,WarmGold);
        title.fontStyle=FontStyles.Bold;
        T(p,"Name",.614f,.830f,.344f,.048f,FormName(stage),23,support.IsGold?WarmGold:new Color(.76f,.62f,1f));
        var reference=ReferenceCard(stage);
        ArtButton(p,"CloseButton",CloseCrop,reference,"×",ShowTree);
        Framed(p,"Preview",.62f,.657f,.335f,.164f);
        Portrait(p,"PreviewHero",.655f,.662f,.265f,.149f,support.forms[stage]);
        float bonus=support.BonusForStage(stage);
        var icon=support.IsGold?CastleUITheme.Icon(false):SupportMarkVisual.Book();
        Stat(p,"Bonus",.602f,support.IsGold?"Бонус золота":"Бонус опыта","+"+(bonus*100).ToString("0.##")+"%");
        if(support.IsGold){
            Stat(p,"Discount",.548f,"Улучшение героев","−"+(SupportHero.UpgradeDiscount*100).ToString("0.##")+"%");
            if(stage==2){
                Stat(p,"Cooldown",.494f,"КД / мана",SupportHero.Cooldown.ToString("0.##")+" с  /  "+support.ManaCost);
                Detail(p,"Mark",.337f,.145f,"Золотое проклятие","+"+(SupportHero.MarkedGoldBonus*100).ToString("0.##")+"% золота за убийство.\n+"+(SupportHero.MarkedPhysicalBonus*100).ToString("0.##")+"% получаемого физического урона.",icon);
                Detail(p,"Boss",.191f,.143f,"Дополнительный босс","Каждая "+SupportHero.CastsPerBoss+"-я активация: +1 босс.",icon);
            }
        }else{
            Stat(p,"ExtraEnemies",.548f,"Врагов за волну","+"+SupportHero.ExtraEnemiesForStage(stage));
            if(stage==2){
                Stat(p,"Cooldown",.494f,"КД / мана",SupportHero.Cooldown.ToString("0.##")+" с  /  "+support.ManaCost);
                Detail(p,"Mark",.337f,.145f,"Печать знаний","+"+(SupportHero.MarkedXpBonus*100).ToString("0.##")+"% опыта за убийство помеченных.",icon);
                Detail(p,"Boss",.191f,.143f,"Дополнительный босс",(SupportHero.ExtraBossChance*100).ToString("0.##")+"% шанс дополнительного босса.",icon);
            }
        }
        bool owned=Owned(stage),available=Available(stage);
        var buy=ArtButton(p,"BuyButton",ActionCrop,reference,"",Toggle);
        string caption=owned?(support.stage==stage?"СНЯТЬ":"НАДЕТЬ"):!available?"Требуется I":Cost(stage).ToString();
        EvolutionButtonFace.ApplyStandardAction(buy,reference,ActionCrop,caption,!owned&&available?Cost(stage):(int?)null,panel);
        buy.interactable=owned||(available&&PlayerProgress.Instance!=null&&PlayerProgress.Instance.emeralds>=Cost(stage));
        if(!buy.interactable&&buy.targetGraphic!=null)buy.targetGraphic.color=new Color(.7f,.7f,.7f,1);
    }
    // Only background pixels from the original artwork. There is no mirrored
    // portrait, and the upper / lower edge of the ornamental frame uses
    // matching architecture and floor from this exact evolution illustration.
    void DrawEnvironment(Transform p,Sprite artwork,int stage)
    {
        Color fallback=support.IsGold?new Color(.18f,.11f,.05f):new Color(.12f,.09f,.19f);
        Box(p,"BackgroundOnly",.575f,0,.425f,1,fallback);
        if(artwork==null||artwork==support.forms[stage])return;
        // Coordinates within each 768x1024 half of the original illustration.
        // All four selections deliberately avoid the hero, cloak and staff.
        Rect upper,lower,middle;
        if(support.IsGold&&stage==1){
            upper=new Rect(555,0,210,190);middle=new Rect(660,22,105,235);lower=new Rect(685,750,80,270);
        }else if(support.IsGold){
            upper=new Rect(5,0,205,175);middle=new Rect(5,0,110,255);lower=new Rect(730,820,35,200);
        }else if(stage==1){
            upper=new Rect(530,0,235,150);middle=new Rect(675,0,90,180);lower=new Rect(705,790,60,225);
        }else{
            upper=new Rect(570,0,195,125);middle=new Rect(715,12,50,160);lower=new Rect(735,940,30,80);
        }
        EnvironmentPatch(p,artwork,"EnvironmentMiddle",middle,0,1);
        EnvironmentPatch(p,artwork,"EnvironmentTop",upper,.84f,.16f);
        EnvironmentPatch(p,artwork,"EnvironmentFloor",lower,0,.16f);
    }
    void EnvironmentPatch(Transform p,Sprite src,string name,Rect pixels,float y,float h)
    {
        var uv=new Rect(pixels.x/768f,1f-pixels.yMax/1024f,pixels.width/768f,pixels.height/1024f);
        var patch=CropButton(src,uv);
        if(patch!=null)Box(p,name,.575f,y,.425f,h,Color.white,patch);
    }
    static RectTransform Framed(Transform p,string n,float x,float y,float w,float h)
    {
        var outer=Box(p,n,x,y,w,h,new Color(.52f,.30f,.12f,.9f)).rectTransform;
        Box(outer,"Interior",.003f,.016f,.994f,.968f,new Color(.055f,.027f,.014f,.96f));return outer;
    }
    static void Stat(Transform p,string n,float y,string label,string value)
    {
        var r=Framed(p,n,.62f,y,.335f,.051f);
        T(r,"Label",.025f,0,.44f,1,label,17,CastleUITheme.Ivory,TextAlignmentOptions.Left);
        T(r,"Value",.45f,0,.525f,1,value,18,WarmGold,TextAlignmentOptions.Right);
    }
    static void Detail(Transform p,string n,float y,float h,string title,string description,Sprite sprite)
    {
        var r=Framed(p,n,.62f,y,.335f,h);
        if(sprite!=null){var icon=Box(r,"Icon",.012f,.18f,.17f,.64f,Color.white,sprite);icon.preserveAspect=true;}
        T(r,"Title",.195f,.64f,.79f,.34f,title,19,WarmGold,TextAlignmentOptions.Left);
        T(r,"Description",.195f,.035f,.79f,.60f,description,15,CastleUITheme.Ivory,TextAlignmentOptions.Left);
    }
    void Toggle()
    {
        int stage=selectedStage;
        if(!Owned(stage)){
            if(!Available(stage)||PlayerProgress.Instance==null||!PlayerProgress.Instance.SpendEmeralds(Cost(stage)))return;
            if(stage==1)support.owned1=true;else support.owned2=true;
        }
        support.SetStage(support.stage==stage?0:stage);
        var save=FindAnyObjectByType<SaveSystem>();if(save!=null)save.Save();
        ShowCard(stage);
    }
    void Back(){modal.SetActive(false);if(panel!=null)panel.OpenForHero(hero);Destroy(modal);}
    void Update()
    {
        if(modal!=null&&GameStateManager.Instance!=null&&GameStateManager.Instance.currentState!=GameStateManager.GameState.Menu)Destroy(modal);
    }
}
