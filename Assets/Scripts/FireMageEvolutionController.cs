using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The tree uses exactly the same geometry, neutral gray panel and clickable
// sprite nodes as CrossbowEvolutionController. Cards are illustrated artwork
// with real UI on the empty right-hand panel.
public sealed class FireMageEvolutionController : MonoBehaviour
{
    HeroPanelController panel;
    Hero hero;
    bool Ice=>hero!=null&&hero.IsIceMage;
    int Current=>Ice?hero.Ice.Stage:hero.fireActiveEvolution;
    static readonly Color FrostBlue=new Color(.47f,.86f,1f,1f);
    GameObject modal,tree,card;
    Image common,junction,rightHorizontal,rightVertical,rightSecond,leftHorizontal,leftVertical,leftSecond;
    Sprite[] artworks=new Sprite[4];
    int selectedStage;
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
    void OnDestroy(){ReleaseButtonSprites();}
    static readonly Color Gold=new Color(1f,.72f,.08f,1),Dim=new Color(.23f,.23f,.23f,1);
    static readonly Color WarmGold=new Color(1f,.81f,.43f,1),Ember=new Color(1f,.48f,.19f,1);

    public static void Open(HeroPanelController panel,Hero hero)
    {
        if(panel==null||hero==null||!hero.isPurchased||(hero.IsIceMage?hero.Ice==null:(!hero.FireEvolutionConfigured&&!hero.FirePhysicalConfigured)))return;
        var canvas=panel.GetComponentInParent<Canvas>();
        if(canvas==null)return;
        var c=canvas.GetComponentInChildren<FireMageEvolutionController>(true);
        if(c==null){
            var go=new GameObject("FireMageEvolutionController");go.transform.SetParent(canvas.transform,false);
            c=go.AddComponent<FireMageEvolutionController>();
        }
        if(c.modal!=null&&c.hero!=hero)
        {
            c.ClearCard();
            c.modal.SetActive(false);c.modal.transform.SetParent(null,false);Destroy(c.modal);
            c.modal=null;c.tree=null;
            // Ice panoramas belong to the shared atlas. Fire cards come from Load().
            if(!c.Ice)foreach(var sprite in c.artworks)if(sprite!=null)Destroy(sprite);
        }
        c.panel=panel;c.hero=hero;
        if(c.modal==null)c.Build(canvas.transform);
        panel.ClosePanel();
        c.modal.SetActive(true);c.modal.transform.SetAsLastSibling();c.ShowTree();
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
        modal=Box(canvas,"FireMageEvolutionModal",0,0,1,1,Color.clear,null,true).gameObject;
        var reference=canvas.Find("VictoriaEvolutionPanel");
        if(reference==null)foreach(var t in canvas.GetComponentsInChildren<Transform>(true))
            if(t.name=="VictoriaEvolutionPanel"){reference=t;break;}
        var bg=Box(modal.transform,"FireMageEvolutionPanel",0,0,1,1,new Color(.33f,.33f,.33f,1),null,true);
        tree=bg.gameObject;
        bg.rectTransform.sizeDelta=new Vector2(-400,-100);bg.rectTransform.anchoredPosition=Vector2.zero;
        if(reference!=null){CopyRect((RectTransform)reference,bg.rectTransform);CopyImage(reference.GetComponent<Image>(),bg);}
        common=Segment("Common",new Vector2(0,155),new Vector2(0,97));
        // Continuous overlap through the intersection; use the same dark/gold colors.
        junction=Segment("Junction",new Vector2(-3,100),new Vector2(3,100));
        leftHorizontal=Segment("LeftHorizontal",new Vector2(0,100),new Vector2(-203,100));
        leftVertical=Segment("LeftToI",new Vector2(-200,103),new Vector2(-200,15));
        leftSecond=Segment("LeftToII",new Vector2(-200,-65),new Vector2(-200,-135));
        rightHorizontal=Segment("RightHorizontal",new Vector2(0,100),new Vector2(203,100));
        rightVertical=Segment("RightToI",new Vector2(200,103),new Vector2(200,15));
        rightSecond=Segment("RightToII",new Vector2(200,-65),new Vector2(200,-135));
        Node(reference,"VictoriaBaseImage","FireMageBaseImage",hero.BaseReady,new Vector2(0,190),()=>BaseEvolutionCard.Open(tree,hero,RefreshTree));
        Node(reference,"VictoriaBlueElfEvolution1Image","FireMageMagic1Image",Ready(1),new Vector2(200,-25),()=>ShowCard(1));
        Node(reference,"VictoriaBlueElfEvolution2Image","FireMageMagic2Image",Ready(2),new Vector2(200,-175),()=>ShowCard(2));
        if(Ice||hero.FirePhysicalConfigured){
            Node(reference,"VictoriaBlueElfEvolution1Image","FireMagePhysical1Image",Ready(3),new Vector2(-200,-25),()=>ShowCard(3));
            Node(reference,"VictoriaBlueElfEvolution2Image","FireMagePhysical2Image",Ready(4),new Vector2(-200,-175),()=>ShowCard(4));
        }
        var backRef=reference!=null?reference.Find("BackButton"):null;
        if(backRef!=null){
            var backObject=Instantiate(backRef.gameObject,tree.transform,false);
            backObject.name="BackButton";backObject.SetActive(true);
            var back=backObject.GetComponent<Button>();if(back==null)back=backObject.AddComponent<Button>();
            back.onClick=new Button.ButtonClickedEvent();back.onClick.AddListener(Back);back.transition=Selectable.Transition.None;back.interactable=true;
            if(back.GetComponent<SimplePressScale>()==null)back.gameObject.AddComponent<SimplePressScale>();
        }else{
            var b=CastleUITheme.NewButton(R(tree.transform,"BackButton",-.17f,.94f,.16f,.065f),"Назад",Back);
        }
        for(int i=0;i<artworks.Length;i++)artworks[i]=Ice?FrostArt.Card(i+1):FireMageSetup.LoadEvolutionCard(i+1);
        foreach(var s in artworks)if(s==null)Debug.LogWarning(hero.heroName+" — отсутствует иллюстрация эволюции.");
        modal.SetActive(false);
    }
    bool Owned(int stage)=>Ice?hero.Ice.Owns(stage):stage==1?hero.fireMagic1Purchased:stage==2?hero.fireMagic2Purchased:stage==3?hero.firePhysical1Purchased:hero.firePhysical2Purchased;
    bool Available(int stage)=>Ice?hero.Ice.CanBuy(stage):stage==1||stage==3||(stage==2&&hero.fireMagic1Purchased)||(stage==4&&hero.firePhysical1Purchased);
    int Cost(int stage)=>Ice?IceBalance.For(stage).Cost:stage==1?10:stage==4?40:20;
    Sprite Ready(int stage)=>Ice?FrostArt.Form(stage):stage==1?hero.fireMagicReady1:stage==2?hero.fireMagicReady2:stage==3?hero.firePhysicalReady1:hero.firePhysicalReady2;
    string FormName(int stage)=>Ice?IceBalance.For(stage).Name:stage==1?"Пиромант":stage==2?"Владыка пепла":stage==3?"Пламенный жнец":"Владыка драконьего пламени";
    void ClearCard()
    {
        if(card==null)return;
        card.SetActive(false);card.transform.SetParent(null,false);Destroy(card);card=null;ReleaseButtonSprites();
    }
    void ShowTree(){ClearCard();BaseEvolutionCard.Hide(tree);tree.SetActive(true);RefreshTree();}
    void RefreshTree()
    {
        int stage=Current;
        common.color=junction.color=stage>0?Gold:Dim;
        rightHorizontal.color=rightVertical.color=stage==1||stage==2?Gold:Dim;
        rightSecond.color=stage==2?Gold:Dim;
        leftHorizontal.color=leftVertical.color=stage>=3?Gold:Dim;
        leftSecond.color=stage==4?Gold:Dim;
    }
    void ShowCard(int stage)
    {
        selectedStage=stage;tree.SetActive(false);ClearCard();
        card=R(modal.transform,"FireMagicCardHolder",.14f,.06f,.72f,.88f).gameObject;
        var artwork=artworks[stage-1];
        var art=Box(card.transform,"Illustration",0,0,1,1,artwork!=null?Color.white:new Color(.09f,.035f,.018f,1),artwork,true);
        var fit=art.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=artwork!=null?artwork.rect.width/artwork.rect.height:1.5f;
        var p=art.transform;
        if(artwork==null)Portrait(p,"FallbackHero",.02f,.035f,.55f,.93f,Ready(stage));
        if(Ice)
        {
            var frame=EvolutionCardArt.SharedFrame();
            if(frame!=null)Box(p,"ReferenceFrame",.575f,0,.425f,1,Color.white,frame);
            else Box(p,"ReferenceFrame",.578f,.035f,.417f,.93f,Color.white,CastleUITheme.Frame());
        }
        var title=T(p,"Title",.617f,.875f,.325f,.074f,"Эволюция "+(stage==1||stage==3?"I":"II"),37,WarmGold);
        title.fontStyle=FontStyles.Bold;
        T(p,"Name",.614f,.830f,.344f,.048f,FormName(stage),23,Ice?FrostBlue:Ember);
        var reference=ReferenceCard(stage);
        ArtButton(p,"CloseButton",CloseCrop,reference,"×",ShowTree);
        // Both branches use the same frame, preview and real button art.
        float previewBottom=stage==4 && !Ice ? .708f:.657f;
        Framed(p,"Preview",.62f,previewBottom,.335f,.821f-previewBottom);
        Portrait(p,"PreviewHero",.655f,previewBottom+.005f,.265f,.811f-previewBottom,Ready(stage));
        if(Ice) IceStats(p,stage);
        else FireStats(p,stage);
        bool owned=Owned(stage),active=Current==stage;
        var buy=ArtButton(p,"BuyButton",ActionCrop,reference,"",Toggle);
        string caption=owned?(active?"СНЯТЬ":"НАДЕТЬ"):!Available(stage)?"Требуется I":"";
        EvolutionButtonFace.ApplyStandardAction(buy,reference,ActionCrop,caption,!owned&&Available(stage)?Cost(stage):(int?)null,panel);
        buy.interactable=owned||(Available(stage)&&PlayerProgress.Instance!=null&&PlayerProgress.Instance.emeralds>=Cost(stage));
        if(!buy.interactable&&buy.targetGraphic!=null)buy.targetGraphic.color=new Color(.7f,.7f,.7f,1);
    }
    static string N(float n)=>n.ToString("0.##").Replace('.',',');
    void IceStats(Transform p,int stage)
    {
        var b=IceBalance.For(stage);
        string cold="×"+N(1+b.ColdBonus);
        string freeze=N(b.Freeze)+" с";
        string damage=N(hero.Ice.DamageFor(stage));
        string slow="−"+N(IceBalance.Slow*100)+"%";
        Stat(p,"Cooldown",.494f,"КД / мана",N(b.Cooldown)+" с  /  "+b.Mana);
        if(b.Strip)
        {
            Stat(p,"Damage",.602f,"Урон ульты",damage);
            Stat(p,"Freeze",.548f,"Заморозка",freeze);
            Detail(p,"Strip",.338f,.144f,"Ледяная полоса",
                "Вся длина дороги. Затем на "+N(b.PostChill)+" с\n"+slow+" к скорости атак и движения",FrostArt.Fx(4));
            Detail(p,"Synergy",.191f,.144f,"Герои льда",
                "По замороженным и охлаждённым\nУрон "+cold+" · крит "+Pct(b.CritBonus),FrostArt.Fx(2));
        }
        else
        {
            // On both tiers show total stats (not an extra bonus over tier I).
            // The cold multiplier is stated only in the effect description.
            Stat(p,"AttackDamage",.602f,"Урон",Pct(b.AttackBonus));
            Stat(p,"AttackSpeed",.548f,"Скорость атаки",Pct(b.SpeedBonus));
            string area=b.Second?"\nСплэш: "+N(IceBalance.SplashFraction*100)+"% урона.":"";
            Detail(p,"Salvo",.338f,.144f,b.Second?"Сосульки ×"+b.Shots:"Ледяные шары ×"+b.Shots,
                "Скорость атак и движения "+slow+" · "+N(IceBalance.ChillSeconds)+" с.\n"+
                "Урон по целям с морозом: "+cold+area,FrostArt.Fx(b.Second?1:0));
            Detail(p,"Spell",.191f,.144f,IceMageCombat.SpellKey,
                damage+" маг. урона · радиус +"+N(IceBalance.ExtraRadius)+"\nЗаморозка на "+freeze,FrostArt.Fx(3));
        }
    }
    void FireStats(Transform p,int stage)
    {
        var magic=hero.FireMagic;
        float damage=magic!=null?magic.UltimateDamageFor(stage):200+10*(hero.heroLevel-1);
        float cd=magic!=null?magic.CooldownFor(stage):stage==1?13:stage==3?15:10;
        float mana=magic!=null?magic.ManaFor(stage):stage==3?200:stage==4?500:150;
        if(stage<=2){
            Stat(p,"Damage",.602f,"Урон ульты",Mathf.RoundToInt(damage)+" + "+(stage==1?"10%":"15%")+" HP");
            Stat(p,"Radius",.548f,"Радиус / стан","×2  /  1 с");
            Stat(p,"Cooldown",.494f,"КД / мана",cd.ToString("0.##")+" с  /  "+mana.ToString("0"));
            if(stage==1){
                Detail(p,"Burn",.337f,.145f,"Горение","1% макс. HP/с в течение 5 с.\nОдин источник обновляет длительность.",magic!=null?magic.BurnIcon:null);
                Detail(p,"Meteor",.191f,.143f,"Метеорит","Удвоенный собственный урон ульты\n+ 10% макс. HP. Обычная атака\nне изменяется.",magic!=null?magic.meteorSprite:null);
            }else{
                Detail(p,"Burn",.390f,.092f,"Горение","3% макс. HP/с · 10 с · −10% скорости.\nРазные источники независимы.",magic!=null?magic.BurnIcon:null);
                Detail(p,"Shards",.290f,.096f,"Четыре осколка","200 + 5% макс. HP · стан 0,25 с.\nРадиус 1/3 · отдельное горение.",magic!=null?magic.meteorSprite:null);
                Detail(p,"Ground",.191f,.095f,"Горящая земля","100 + 1% макс. HP/с · области суммируются.\nМетеорит 3 с · осколки 2 с.",magic!=null?magic.ScorchIcon:null);
            }
        }else if(stage==3){
            Stat(p,"Damage",.602f,"Урон",Pct(FireMageCombat.PhysicalDamageBonus));
            Stat(p,"Speed",.548f,"Скорость атаки",Pct(FireMageCombat.PhysicalAttackSpeedBonus));
            Stat(p,"Cooldown",.494f,"КД / мана",cd.ToString("0.##")+" с  /  "+mana.ToString("0"));
            Detail(p,"Burn",.338f,.144f,"Горение","300 + 10% текущего HP/с · 3 с.\nНепрерывный урон. Обновляется.",magic!=null?magic.BurnIcon:null);
            Detail(p,"Mark",.191f,.144f,"Огненное клеймо","Метеорит: "+Mathf.RoundToInt(damage)+" + 5% макс. HP, радиус ×1,5.\nМетка 5 с: атаки наносят ×6 урона.",magic!=null?magic.MarkIcon:null);
        }else{
            Stat(p,"DamageSpeed",.651f,"Урон / скорость",Pct(FireMageCombat.PhysicalDamageBonus)+" / "+Pct(FireMageCombat.PhysicalAttackSpeedBonus));
            Stat(p,"UltimateBuff",.596f,"Ульта ("+FireMageCombat.DragonBuffDuration.ToString("0.##")+" с)",Pct(FireMageCombat.DragonDamageBonus)+" / "+Pct(FireMageCombat.DragonAttackSpeedBonus));
            Stat(p,"Cooldown",.542f,"КД / мана",cd.ToString("0.##")+" с  /  "+mana.ToString("0"));
            Detail(p,"Burn",.428f,.105f,"Горение и сплэш","300 + 10% текущ. HP/с · 3 с.\nСплэш 50%, тоже поджигает.",magic!=null?magic.BurnIcon:null);
            Detail(p,"Dragon",.312f,.112f,"Дыхание дракона",damage.ToString("0.##")+" + 5% макс. HP · весь путь.\nГорение и метка 5 с: ×6 урон атак.\nУльта: "+Pct(FireMageCombat.DragonCritBonus)+" шанс крита.",magic!=null?magic.dragonSprite:null);
            Detail(p,"Road",.191f,.115f,"Выжженная дорога","Каждый участок горит 3 с.\n100 + 1% макс. HP/с + горение.\nВсе источники обновляются.",magic!=null?magic.DragonScorchIcon:null);
        }
    }
    static string Pct(float value)=>"+"+(value*100).ToString("0.##")+"%";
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
        if(Ice){
            hero.Ice.Toggle(stage);
            var data=FindAnyObjectByType<SaveSystem>();if(data!=null)data.Save();
            ShowCard(stage);
            return;
        }
        if(!Owned(stage)){
            if(!Available(stage)||PlayerProgress.Instance==null||!PlayerProgress.Instance.SpendEmeralds(Cost(stage)))return;
            if(stage==1)hero.fireMagic1Purchased=true;else if(stage==2)hero.fireMagic2Purchased=true;else if(stage==3)hero.firePhysical1Purchased=true;else hero.firePhysical2Purchased=true;
        }
        hero.SetFireActiveEvolution(hero.fireActiveEvolution==stage?0:stage);
        var save=FindAnyObjectByType<SaveSystem>();if(save!=null)save.Save();
        ShowCard(stage);
    }
    void Back(){if(modal!=null)modal.SetActive(false);if(panel!=null)panel.OpenForHero(hero);}
    void Update()
    {
        if(modal!=null&&modal.activeSelf&&GameStateManager.Instance!=null&&GameStateManager.Instance.currentState!=GameStateManager.GameState.Menu)modal.SetActive(false);
    }
}
