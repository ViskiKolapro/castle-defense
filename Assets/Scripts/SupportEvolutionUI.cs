using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SupportEvolutionUI : MonoBehaviour
{
    HeroPanelController panel;
    Hero hero;
    SupportHero support;
    GameObject modal,tree,card;
    Image firstLine,secondLine;
    int selectedStage;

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
    void OnDestroy(){ReleaseButtonSprites();}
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
        =>EvolutionLettering.Make(R(parent,name,x,y,w,h),name,text,size,color,align);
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
    bool Available(int stage)=>EvolutionButtonFace.Allows(hero,stage)&&(stage==1||support.owned1);
    int Cost(int stage)=>stage==1?10:20;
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
        var scene=FrostArt.SupportCard(support.IsGold,stage);
        var art=Box(card.transform,"Illustration",0,0,1,1,scene!=null?Color.white:new Color(.055f,.027f,.014f,1),scene,true);
        art.type=Image.Type.Simple;art.preserveAspect=false;art.useSpriteMesh=false;
        var fit=art.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=scene!=null?scene.rect.width/scene.rect.height:1.5f;
        var p=art.transform;
        if(scene==null)
        {
            string key=FrostArt.SupportKey(support.IsGold,stage);
            Debug.LogError("Support art missing: Assets/Resources/"+key+
                ".png. Run Tools > Castle Defense > Repair Ice Mage and Support Art.");
            T(p,"MissingBackground",.03f,.32f,.51f,.36f,
                "Фон не загружен.\n"+key+".png",20,CastleUITheme.Ivory);
        }
        var frame=support.IsGold?EvolutionCardArt.SharedFrame():EvolutionCardArt.KnowledgeFrame();
        if(frame!=null)Box(p,"ReferenceFrame",.575f,0,.425f,1,Color.white,frame);
        else Box(p,"ReferenceFrame",.578f,.035f,.417f,.93f,Color.white,CastleUITheme.Frame());
        var title=T(p,"Title",.617f,.875f,.325f,.074f,"Эволюция "+(stage==1?"I":"II"),37,Accent);
        title.fontStyle=FontStyles.Normal;
        T(p,"Name",.614f,.830f,.344f,.048f,FormName(stage),23,Accent);
        var reference=ReferenceCard(stage);
        ArtButton(p,"CloseButton",CloseCrop,reference,"×",ShowTree);
        float previewBottom=stage==1 ? .338f:.657f;
        Framed(p,"Preview",.62f,previewBottom,.335f,.821f-previewBottom);
        Portrait(p,"PreviewHero",.655f,previewBottom+.005f,.265f,.811f-previewBottom,support.forms[stage]);
        float bonus=support.BonusForStage(stage);
        var icon=Symbol(2);
        Stat(p,"Bonus",stage==1 ? .276f:.602f,support.IsGold?"Бонус золота":"Бонус опыта","+"+(bonus*100).ToString("0.##")+"%");
        if(support.IsGold){
            Stat(p,"Discount",stage==1 ? .218f:.548f,"Улучшение героев","−"+(SupportHero.UpgradeDiscount(stage)*100).ToString("0.##")+"%");
            if(stage==2){
                Detail(p,"Mark",.337f,.197f,"Золотое проклятие","+"+(SupportHero.MarkedGoldBonus*100).ToString("0.##")+"% золота за убийство.\n−5 физической брони.",icon);
                Detail(p,"Boss",.191f,.143f,"Дополнительный босс","За каждые "+SupportHero.CastsPerBoss+" активаций +1 босс.",Symbol(3));
            }
        }else{
            Stat(p,"ExtraEnemies",stage==1 ? .218f:.548f,"Врагов за волну","+"+SupportHero.ExtraEnemiesForStage(stage));
            if(stage==2){
                Detail(p,"Mark",.337f,.197f,"Печать знаний","+"+(SupportHero.MarkedXpBonus*100).ToString("0.##")+"% опыта за убийство помеченных.",icon);
                Detail(p,"Boss",.191f,.143f,"Дополнительный босс",(SupportHero.ExtraBossChance*100).ToString("0.##")+"% на появление босса.",Symbol(3));
            }
        }
        bool owned=Owned(stage),available=Available(stage);
        var buy=ArtButton(p,"BuyButton",ActionCrop,reference,"",Toggle);
        string caption=owned?(support.stage==stage?"СНЯТЬ":"НАДЕТЬ"):!EvolutionButtonFace.Allows(hero,stage)?EvolutionButtonFace.Required(hero,stage):!available?"Требуется I":Cost(stage).ToString();
        EvolutionButtonFace.ApplyStandardAction(buy,reference,ActionCrop,caption,!owned&&available?Cost(stage):(int?)null,panel);
        buy.interactable=owned||(available&&PlayerProgress.Instance!=null&&PlayerProgress.Instance.emeralds>=Cost(stage));
        if(!buy.interactable&&buy.targetGraphic!=null)buy.targetGraphic.color=new Color(.7f,.7f,.7f,1);
    }
    Color Accent=>support.IsGold?WarmGold:new Color(.83f,.68f,1f);
    Color Paper=>support.IsGold?CastleUITheme.Ivory:new Color(.96f,.93f,1f);
    static readonly Sprite[] symbols=new Sprite[8];
    static Texture2D glyphs;
    Sprite Symbol(int index){
        int id=index+(support.IsGold?4:0);
        if(symbols[id])return symbols[id];
        if(!glyphs){
            var src=Resources.Load<TextAsset>("CardType/SupportGlyphs52");
            if(!src){Debug.LogError("SupportGlyphs52 missing");return null;}
            glyphs=new Texture2D(2,2,TextureFormat.RGBA32,true);
            glyphs.LoadImage(src.bytes,true);Resources.UnloadAsset(src);
            glyphs.wrapMode=TextureWrapMode.Clamp;glyphs.filterMode=FilterMode.Trilinear;
        }
        int w=glyphs.width/4,h=glyphs.height/2;
        var rect=new Rect(index*w,support.IsGold?0:h,w,h);
        symbols[id]=Sprite.Create(glyphs,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        return symbols[id];
    }
    RectTransform Framed(Transform p,string n,float x,float y,float w,float h)
    {
        var outer=Box(p,n,x,y,w,h,support.IsGold?new Color(.52f,.30f,.12f,.9f):new Color(.52f,.35f,.69f,.98f)).rectTransform;
        Box(outer,"Interior",.003f,.016f,.994f,.968f,support.IsGold?new Color(.055f,.027f,.014f,.96f):new Color(.054f,.026f,.095f,.99f));return outer;
    }
    void Stat(Transform p,string n,float y,string label,string value)
    {
        var r=Framed(p,n,.62f,y,.335f,.051f);
        var glyph=Symbol(n=="Bonus"?0:1);
        if(glyph)Box(r,"Icon",.009f,.025f,.105f,.95f,Color.white,glyph).preserveAspect=true;
        T(r,"Label",.132f,0,.55f,1,label,17,Paper,TextAlignmentOptions.Left);
        T(r,"Value",.69f,0,.285f,1,value,18,Accent,TextAlignmentOptions.Right);
    }
    void Detail(Transform p,string n,float y,float h,string title,string description,Sprite sprite)
    {
        var r=Framed(p,n,.62f,y,.335f,h);
        if(sprite!=null){var icon=Box(r,"Icon",.012f,.18f,.17f,.64f,Color.white,sprite);icon.preserveAspect=true;}
        T(r,"Title",.195f,.64f,.79f,.34f,title,19,Accent,TextAlignmentOptions.Left);
        T(r,"Description",.195f,.035f,.79f,.60f,description,15,Paper,TextAlignmentOptions.Left);
    }
    void Toggle()
    {
        int stage=selectedStage;
        if(!Owned(stage)){
            if(!Available(stage)||PlayerProgress.Instance==null||!PlayerProgress.Instance.SpendEmeralds(Cost(stage)))return;
            if(stage==1)support.owned1=true;else support.owned2=true;
        }
        KeepAudio.Play("robe"); support.SetStage(support.stage==stage?0:stage);
        var save=FindAnyObjectByType<SaveSystem>();if(save!=null)save.Save();
        ShowCard(stage);
    }
    void Back(){modal.SetActive(false);if(panel!=null)panel.OpenForHero(hero);Destroy(modal);}
    void Update()
    {
        if(modal!=null&&GameStateManager.Instance!=null&&GameStateManager.Instance.currentState!=GameStateManager.GameState.Menu)Destroy(modal);
    }
}
