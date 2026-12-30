using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BattleResultsUI : MonoBehaviour
{
    const string SpeedKey="CastleDefense.BattleSpeed";
    public static int SelectedSpeed { get; private set; }=1;
    public static bool IsStatsOpen { get; private set; }
    GameStateManager game;
    Canvas canvas;
    RectTransform root, toolbar, banner, stats, list, historyList;
    Button statsButton, speedButton, gear;
    RectTransform settings;
    TMP_Text playText, speedText, bannerTitle, bannerDetail, statsTitle;
    Button[] tabs;
    ScrollRect scroll, historyScroll;
    Scrollbar waveBar;
    Coroutine animation;
    WaveBattleStats.Report selected;
    internal bool AutoRunning=>autoBattle;
    internal RectTransform ChestLayer=>root;
    bool autoBattle, menuBlocked, initialized;
    bool autoNextPending;
    bool PendingAutoWave => autoNextPending&&autoBattle&&game!=null&&
        game.currentState==GameStateManager.GameState.Menu;
    int tab=-1;
    float nextMenuCheck,nextAutoUltimateCheck;
    int autoCursor;
    Hero[] autoRoster;
    int autoRevision;
    static readonly Comparison<Hero> BySlot=(a,b)=>
        (a!=null?a.installedSlot:int.MaxValue).CompareTo(b!=null?b.installedSlot:int.MaxValue);
    readonly HashSet<Hero> autoErrors=new HashSet<Hero>();
    Sprite roundSprite, graphSprite, xpSprite, lightningSprite, bleedSprite, bonusSprite;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic(){IsStatsOpen=false;SelectedSpeed=1;}
    public void Setup(GameStateManager manager)
    {
        game=manager;
        SelectedSpeed=Mathf.Clamp(PlayerPrefs.GetInt(SpeedKey,1),1,3);
        WaveBattleStats.LoadHistory();
        if(game.playButton!=null)playText=game.playButton.GetComponentInChildren<TMP_Text>(true);
        var go=new GameObject("BattleResultsCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        root=(RectTransform)go.transform;
        try
        {
            BuildToolbar();BuildBanner();BuildStats();
            initialized=speedButton!=null&&statsButton!=null&&banner!=null&&stats!=null;
            if(!initialized)throw new InvalidOperationException("Required battle UI controls were not created.");
            RefreshPlayLabel();
        }
        catch(Exception e)
        {
            initialized=false;
            Debug.LogError("BattleResultsUI initialization: "+e);
            if(canvas!=null)canvas.gameObject.SetActive(false);
        }
    }
    RectTransform R(Transform parent,string name,float x,float y,float w,float h)
        => CastleUITheme.Rect(parent,name,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
    TMP_Text T(Transform parent,string name,float x,float y,float w,float h,string text,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
        => CastleUITheme.Label(R(parent,name,x,y,w,h),name,text,size,color,align);
    Button B(Transform parent,string name,float x,float y,float w,float h,string text,Action action)
        => CastleUITheme.NewButton(R(parent,name,x,y,w,h),text,action);
    static bool InsideStar(float x,float y,float outer,float inner)
    {
        bool inside=false;
        for(int i=0,j=9;i<10;j=i++)
        {
            float ai=Mathf.PI*.5f+i*Mathf.PI/5,aj=Mathf.PI*.5f+j*Mathf.PI/5;
            float ri=i%2==0?outer:inner,rj=j%2==0?outer:inner;
            float ix=Mathf.Cos(ai)*ri,iy=Mathf.Sin(ai)*ri,jx=Mathf.Cos(aj)*rj,jy=Mathf.Sin(aj)*rj;
            if((iy>y)!=(jy>y)&&x<(jx-ix)*(y-iy)/(jy-iy)+ix)inside=!inside;
        }
        return inside;
    }
    static Vector2[][] ElectricOrbPaths()
    {
        const float t=.43f,seed=3.17f,radius=.64f;
        int[] counts={14,14,11};
        var paths=new Vector2[3][];
        for(int k=0;k<3;k++)
        {
            paths[k]=new Vector2[counts[k]];
            for(int i=0;i<counts[k];i++)
            {
                float u=i/(float)(counts[k]-1);
                float angle=u*Mathf.PI*2f+t*(k==1?-6f:5f)+k*1.7f;
                float noise=Mathf.PerlinNoise(seed+(i+k*20)*1.171f,t*24f+seed*.1f)*2f-1f;
                float jag=1f+noise*.23f;
                float x=Mathf.Cos(angle)*radius*jag;
                float y=Mathf.Sin(angle)*radius*jag*(k==0?1f:k==1?.45f:.65f);
                float rot=k*Mathf.PI*.33f+t*.8f;
                paths[k][i]=new Vector2(x*Mathf.Cos(rot)-y*Mathf.Sin(rot),x*Mathf.Sin(rot)+y*Mathf.Cos(rot));
            }
        }
        return paths;
    }
    static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
    {
        var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.00001f,d.sqrMagnitude));
        return (p-a-d*t).magnitude;
    }
    static Color ElectricOrbPixel(Vector2 p,Vector2[][] paths)
    {
        float distance=10f;
        foreach(var path in paths)
            for(int i=1;i<path.Length;i++)
                distance=Mathf.Min(distance,SegmentDistance(p,path[i-1],path[i]));
        float core=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.037f,.080f,distance));
        float halo=(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.035f,.155f,distance)))*.55f;
        float soft=Mathf.Pow(Mathf.Clamp01(1f-p.magnitude/.95f),2.1f)*.70f;
        Color c=Color.Lerp(new Color(.73f,.92f,1f),Color.white,core);
        c.a=Mathf.Clamp01(core+halo*(1-core)+soft*(1-core));return c;
    }
    Sprite MakeIcon(int type)
    {
        const int n=96;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
        var pixels=new Color32[n*n];
        var orbPaths=type==3?ElectricOrbPaths():null;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float a=(x-47.5f)/46,b=(y-47.5f)/46,r=Mathf.Sqrt(a*a+b*b);
            Color c=Color.clear;
            if(type==0 && r<=1)
            {
                c=r>.96f?new Color(.14f,.08f,.04f):r>.89f?CastleUITheme.Gold:r>.85f?new Color(.42f,.27f,.12f):Color.Lerp(new Color(.075f,.10f,.13f),new Color(.23f,.20f,.13f),(b+1)*.5f);
                c.a=Mathf.Clamp01((1-r)*40);
            }
            if(type==1)
            {
                bool bars=(a>-.65f&&a<-.35f&&b>-.55f&&b<.02f)||(a>-.15f&&a<.15f&&b>-.55f&&b<.30f)||(a>.35f&&a<.65f&&b>-.55f&&b<.65f);
                if(bars||Mathf.Abs(b+.65f)<.045f&&Mathf.Abs(a)<.78f)c=CastleUITheme.Gold;
            }
            if(type==2)
            {
                float hex=Mathf.Max(Mathf.Abs(a),Mathf.Abs(b)*.86f+Mathf.Abs(a)*.5f);
                if(hex<.79f)
                    c=hex>.73f?CastleUITheme.Gold:hex>.66f?new Color(.31f,.19f,.12f):Color.Lerp(new Color(.19f,.07f,.35f),new Color(.47f,.24f,.70f),Mathf.Clamp01((b+1)*.5f));
                bool arrow=(b>=.05f&&b<.60f&&Mathf.Abs(a)<(.60f-b)*.86f)||
                           (b>-.52f&&b<=.10f&&Mathf.Abs(a)<.18f);
                if(arrow)c=Color.Lerp(new Color(.86f,.47f,.09f),new Color(1,.93f,.56f),Mathf.Clamp01((b+1)*.5f));
            }
            if(type==3)c=ElectricOrbPixel(new Vector2(a,b),orbPaths);
            if(type==4)
            {
                float d=Mathf.Sqrt(a*a+(b+.21f)*(b+.21f));
                bool inside=d<.49f || b>=-.12f&&b<.82f&&Mathf.Abs(a)<(.82f-b)*.50f;
                if(inside)
                {
                    c=Color.Lerp(new Color(.38f,.015f,.035f),new Color(.94f,.13f,.18f),Mathf.Clamp01((a+b+1)*.55f));
                    if(a<-.15f&&a>-.30f&&b>-.30f&&b<.05f)c=new Color(1,.53f,.53f);
                }
            }
            if(type==5&&InsideStar(a,b,.83f,.38f))
                c=r>.5f?new Color(.34f,.62f,1):new Color(.80f,.91f,1);
            pixels[y*n+x]=c;
        }
        tex.SetPixels32(pixels);tex.Apply(false,false);return Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
    }
    Button Circle(string name,float x,string caption,Action action)
    {
        var r=CastleUITheme.Rect(toolbar,name,Vector2.zero,Vector2.zero,new Vector2(x,16),new Vector2(x+76,92));
        return CastleUITheme.NewButton(r,caption,action);
    }
    void BuildToolbar()
    {
        toolbar=R(root,"BottomLeftControls",0,0,1,1);
        speedButton=Circle("SpeedButton",16,SelectedSpeed+"×",ToggleSpeed);
        speedText=speedButton.GetComponentInChildren<TMP_Text>(true);
        CastleUITheme.StyleText(speedText,35,CastleUITheme.Gold,TextAlignmentOptions.Center);
        statsButton=Circle("StatsButton",104,"СТАТ",ToggleStats);
        gear=Circle("AudioButton",192,"",OpenAudio);
        CastleUITheme.ImageAt(R(gear.transform,"Gear",.19f,.19f,.62f,.62f),Color.white,KeepAudio.Icon(12)).preserveAspect=true;
        speedButton.gameObject.SetActive(false);

        try
        {
            roundSprite=MakeIcon(0);graphSprite=MakeIcon(1);xpSprite=MakeIcon(2);
            lightningSprite=MakeIcon(3);bleedSprite=MakeIcon(4);bonusSprite=MakeIcon(5);
            foreach(Button control in new[]{speedButton,statsButton,gear})
            {
                if(roundSprite==null)break;
                var im=control.GetComponent<Image>();
                if(im!=null){im.sprite=roundSprite;im.type=Image.Type.Simple;}
            }
            if(graphSprite!=null)
            {
                CastleUITheme.ImageAt(R(statsButton.transform,"GraphIcon",.21f,.21f,.58f,.58f),Color.white,graphSprite);
                var text=statsButton.GetComponentInChildren<TMP_Text>(true);
                if(text!=null)text.gameObject.SetActive(false);
            }
        }
        catch(Exception e){Debug.LogWarning("BattleResultsUI icon fallback: "+e.Message);}
    }
    static TMP_FontAsset resultSerif;
    void BannerType(TMP_Text line,bool large)
    {
        if(!resultSerif){
            var source=Resources.Load<Font>("LiberationSerif-Bold");
            if(source)resultSerif=TMP_FontAsset.CreateFontAsset(source);
        }
        if(resultSerif)line.font=resultSerif;
        line.characterSpacing=large?5f:1.4f;
        line.outlineColor=new Color32(39,17,9,255);
        line.outlineWidth=large?.19f:.12f;
        line.enableVertexGradient=true;
    }
    static void Metal(TMP_Text line,bool gold,float sweep){
        var info=line.textInfo;
        if(info==null||info.characterCount==0)return;
        Color top=gold?new Color(1,.96f,.77f):new Color(1,.71f,.50f);
        Color bottom=gold?new Color(.80f,.46f,.13f):new Color(.64f,.12f,.09f);
        for(int i=0;i<info.characterCount;i++){
            var ch=info.characterInfo[i];
            if(!ch.isVisible)continue;
            var colors=info.meshInfo[ch.materialReferenceIndex].colors32;
            float d=(i+.5f)/info.characterCount-sweep;
            float shine=Mathf.Exp(-d*d*155)*.72f;
            for(int j=0;j<4;j++){
                Color ink=j==1||j==2?top:bottom;
                float grain=.95f+.05f*Mathf.Sin(31*i+12.7f*j);
                ink*=grain;ink.a=1;
                colors[ch.vertexIndex+j]=Color.Lerp(ink,Color.white,shine);
            }
        }
        line.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }
    void BuildBanner()
    {
        banner=R(root,"ResultBanner",.30f,.73f,.40f,.18f);
        CastleUITheme.ImageAt(banner,Color.white,CastleUITheme.Frame(),false);
        KeepFinish.Hang(banner);
        bannerTitle=T(banner,"Title",.03f,.48f,.94f,.42f,"",51,CastleUITheme.Gold);
        bannerDetail=T(banner,"Detail",.03f,.10f,.94f,.35f,"",27,CastleUITheme.Ivory);
        BannerType(bannerTitle,true);
        BannerType(bannerDetail,false);
        banner.gameObject.SetActive(false);
    }
    ScrollRect MakeScroll(RectTransform frame,string name,float x,float y,float w,float h,out RectTransform content)
    {
        var viewport=R(frame,name,x,y,w,h);
        CastleUITheme.ImageAt(viewport,new Color(.015f,.025f,.036f,.82f),null,true);
        viewport.gameObject.AddComponent<RectMask2D>();
        content=CastleUITheme.Rect(viewport,"Content",new Vector2(0,1),new Vector2(1,1),Vector2.zero,Vector2.zero);
        content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
        var sc=viewport.gameObject.AddComponent<ScrollRect>();sc.viewport=viewport;sc.content=content;sc.horizontal=false;sc.vertical=true;sc.movementType=ScrollRect.MovementType.Clamped;sc.scrollSensitivity=52;
        return sc;
    }
    void BuildStats()
    {
        stats=R(root,"BattleStatsDialog",0,0,1,1);
        CastleUITheme.ImageAt(stats,new Color(0,0,0,.67f),null,true);
        var frame=R(stats,"Frame",.095f,.10f,.81f,.80f);
        CastleUITheme.ImageAt(frame,Color.white,CastleUITheme.Frame(),true);
        KeepFinish.Panel(frame);
        statsTitle=T(frame,"Title",.035f,.86f,.80f,.11f,"Статистика",36,CastleUITheme.Gold,TextAlignmentOptions.Left);
        B(frame,"Close",.875f,.88f,.09f,.08f,"Закрыть",CloseStats);
        T(frame,"HistoryTitle",.025f,.76f,.20f,.075f,"История волн",24,CastleUITheme.Gold);
        historyScroll=MakeScroll(frame,"HistoryViewport",.025f,.055f,.190f,.70f,out historyList);
        historyScroll.inertia=true;
        historyScroll.decelerationRate=.074f;
        historyScroll.scrollSensitivity=0;
        var glide=historyScroll.gameObject.AddComponent<RosterGlide>();
        waveBar=KeepFinish.Scroll(frame);
        waveBar.onValueChanged.AddListener(v=>{
            glide.Stop();
            historyScroll.StopMovement();
            historyScroll.verticalNormalizedPosition=v;
        });
        historyScroll.onValueChanged.AddListener(p=>waveBar.SetValueWithoutNotify(p.y));
        string[] labels={"Урон юнитов","Призванные","Эффекты","Снижение урона","Вампиризм","Награды","Общий урон"};
        float[] widths={.108f,.106f,.082f,.128f,.099f,.081f,.097f};
        tabs=new Button[labels.Length];
        float tabX=.245f;
        for(int i=0;i<tabs.Length;i++){
            int index=i;
            tabs[i]=B(frame,"Tab"+i,tabX,.765f,widths[i],.075f,labels[i],()=>SelectTab(index));
            tabX+=widths[i]+.004f;
        }
        scroll=MakeScroll(frame,"StatsViewport",.245f,.055f,.725f,.70f,out list);
        stats.gameObject.SetActive(false);
    }
    void Update()
    {
        if(game==null)return;
        bool autoActive=game.currentState==GameStateManager.GameState.Battle&&autoBattle;
        if(autoActive&&!WaveSpawner.FinalScene)AutoUltimates();
        else {autoRoster=null;}
        RefreshPlayLabel();
        if(!initialized||toolbar==null||speedButton==null||statsButton==null)return;
        bool menu=game.currentState==GameStateManager.GameState.Menu;
        bool battle=game.currentState==GameStateManager.GameState.Battle;
        if(menu && !IsStatsOpen && Time.unscaledTime>=nextMenuCheck)
        {
            nextMenuCheck=Time.unscaledTime+.15f;menuBlocked=WorldInputGuard.IsBlocked();
        }
        speedButton.interactable=!WaveSpawner.FinalScene;
        if(speedText)speedText.text=WaveSpawner.FinalScene?"1×":SelectedSpeed+"×";
        if(speedButton.gameObject.activeSelf!=battle)speedButton.gameObject.SetActive(battle);
        bool opened=settings&&settings.gameObject.activeSelf;
        if(opened&&!menu)CloseAudio();
        bool showStats=menu&&!opened&&(IsStatsOpen||!menuBlocked);
        bool showGear=showStats&&!IsStatsOpen&&!autoNextPending&&!banner.gameObject.activeSelf;
        if(gear.gameObject.activeSelf!=showGear)gear.gameObject.SetActive(showGear);
        if(statsButton.gameObject.activeSelf!=showStats)statsButton.gameObject.SetActive(showStats);
        if(IsStatsOpen)toolbar.SetAsLastSibling();
    }
    void CloseAudio(){
        if(settings)settings.gameObject.SetActive(false);
        PlayerPrefs.Save();nextMenuCheck=0;
    }
    void OpenAudio(){
        if(!KeepAudio.Live||IsStatsOpen||autoNextPending)return;
        if(!settings){
            settings=R(root,"KeepSoundSettings",0,0,1,1);
            CastleUITheme.ImageAt(settings,new Color(0,0,0,.56f),null,true);
            var panel=CastleUITheme.Rect(settings,"SoundFrame",Vector2.one*.5f,Vector2.one*.5f,new Vector2(-338,-195),new Vector2(338,195));
            CastleUITheme.Panel(panel.gameObject);KeepFinish.Panel(panel);
            T(panel,"Heading",.1f,.79f,.8f,.16f,"Настройки звука",36,CastleUITheme.Gold);
            B(panel,"CloseSound",.873f,.81f,.093f,.14f,"×",CloseAudio);
            AddVolume(panel,true,.625f);
            AddVolume(panel,false,.286f);
        }
        settings.SetAsLastSibling();settings.gameObject.SetActive(true);
    }
    void AddVolume(RectTransform panel,bool music,float y){
        var bus=KeepAudio.Live;
        CastleUITheme.ImageAt(R(panel,music?"MusicIcon":"EffectsIcon",.074f,y,.075f,.121f),Color.white,KeepAudio.Icon(music?13:14)).preserveAspect=true;
        T(panel,music?"MusicName":"FXName",.17f,y,.54f,.12f,music?"Музыка":"Звуки игры",29,CastleUITheme.Ivory,TextAlignmentOptions.Left);
        var box=R(panel,music?"MusicPercent":"FXPercent",.715f,y,.143f,.12f);
        var plate=CastleUITheme.ImageAt(box,Color.white,CastleUITheme.Frame(true),true);
        var viewport=R(box,"Viewport",.05f,.04f,.9f,.92f);
        var digits=T(viewport,"Digits",0,0,1,1,"",27,CastleUITheme.Gold);
        digits.enableAutoSizing=false;digits.fontSize=27;
        var input=box.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic=plate;input.textViewport=viewport;input.textComponent=digits;
        input.contentType=TMP_InputField.ContentType.IntegerNumber;
        input.characterLimit=3;input.lineType=TMP_InputField.LineType.SingleLine;
        input.onFocusSelectAll=true;
        T(panel,music?"MusicUnit":"FXUnit",.861f,y,.065f,.12f,"%",26,CastleUITheme.Gold);
        var track=R(panel,music?"Music":"Effects",.085f,y-.135f,.83f,.136f);
        CastleUITheme.ImageAt(track,Color.clear,null,true);
        CastleUITheme.ImageAt(R(track,"Rim",0,.36f,1,.28f),CastleUITheme.Gold);
        CastleUITheme.ImageAt(R(track,"Bed",.004f,.4f,.992f,.2f),new Color(.076f,.08f,.12f));
        var span=R(track,"FillArea",.012f,.41f,.976f,.18f);
        var fill=R(span,"Fill",0,0,1,1);
        CastleUITheme.ImageAt(fill,music?new Color(.99f,.65f,.19f):new Color(.22f,.78f,.83f));
        var path=R(track,"Path",.012f,0,.976f,1);
        var thumb=CastleUITheme.Rect(path,"Thumb",Vector2.zero,Vector2.up,new Vector2(-13,5),new Vector2(13,-5));
        var image=CastleUITheme.ImageAt(thumb,Color.white,CastleUITheme.Frame(true),true);image.type=Image.Type.Sliced;
        var slider=track.gameObject.AddComponent<Slider>();
        slider.minValue=0;slider.maxValue=200;slider.wholeNumbers=true;
        slider.fillRect=fill;slider.handleRect=thumb;slider.targetGraphic=image;
        slider.value=music?bus.Music:bus.Effects;input.SetTextWithoutNotify(((int)slider.value).ToString());
        input.onEndEdit.AddListener(raw=>{
            if(int.TryParse(raw,out int n))slider.value=Mathf.Clamp(n,0,200);
            input.SetTextWithoutNotify(((int)slider.value).ToString());
        });
        slider.onValueChanged.AddListener(v=>{
            bus.Levels(music?(int)v:bus.Music,music?bus.Effects:(int)v,true);
            input.SetTextWithoutNotify(((int)v).ToString());
        });
    }

    void AutoUltimates()
    {
        if(Time.timeScale<=0f||game.currentState!=GameStateManager.GameState.Battle||
            (game.waveSpawner!=null&&!game.waveSpawner.IsWaveActive)){return;}
        if(Time.unscaledTime<nextAutoUltimateCheck)return;
        nextAutoUltimateCheck=Time.unscaledTime+.08f/Mathf.Max(1f,Time.timeScale);
        if(autoRoster==null||autoRevision!=Hero.RosterRevision)
        {
            autoRoster=FindObjectsByType<Hero>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            Array.Sort(autoRoster,BySlot);
            autoRevision=Hero.RosterRevision;
        }
        var heroes=autoRoster;
        int count=heroes.Length;
        int first=count>0?autoCursor%count:0;
        for(int j=0;j<count;j++){
            int i=(first+j)%count;
            if(!autoBattle||game.currentState!=GameStateManager.GameState.Battle||
                (game.waveSpawner!=null&&!game.waveSpawner.IsWaveActive))break;
            var hero=heroes[i];
            if(hero==null||!hero.isPurchased||!hero.isInstalled)continue;
            try{
                if(hero.IsSupport ? (hero.Support!=null&&hero.Support.TryUltimate(true)) : hero.AutoUltimate())autoCursor=(i+1)%count;
            }catch(Exception e){
                if(autoErrors.Add(hero))Debug.LogException(e,hero);
            }
        }
    }
    void RefreshPlayLabel()
    {
        if(playText==null||game==null)return;
        bool battle=game.currentState==GameStateManager.GameState.Battle;
        bool cancel=PendingAutoWave;
        string label=cancel?"ОТМЕНА":battle?(autoBattle?"ВЫКЛ":"АВТО"):"В БОЙ";
        if(playText.text!=label)playText.text=label;
        playText.color=cancel||(battle&&autoBattle)?CastleUITheme.Red:CastleUITheme.Ivory;
    }
    void ToggleSpeed()
    {
        if(!initialized||game==null||game.currentState!=GameStateManager.GameState.Battle)return;
        if(WaveSpawner.FinalScene)return;
        SelectedSpeed=SelectedSpeed%3+1;
        Time.timeScale=SelectedSpeed;if(speedText!=null)speedText.text=SelectedSpeed+"×";
        PlayerPrefs.SetInt(SpeedKey,SelectedSpeed);PlayerPrefs.Save();
    }
    public void ToggleAuto()
    {
        if(game.currentState!=GameStateManager.GameState.Battle)return;
        autoBattle=!autoBattle;autoNextPending=false;nextAutoUltimateCheck=0f;
        RefreshPlayLabel();
    }
    public bool TryCancelPendingAuto()
    {
        if(!PendingAutoWave)return false;
        StopAuto();
        return true;
    }
    public void StopAuto(){autoBattle=false;autoNextPending=false;RefreshPlayLabel();}
    int previewWave=-1;
    internal void PreviewVictory(int wave){
        if(!initialized||!banner)return;
        previewWave=wave;
        ShowResult(true,wave);
    }
    public void BeforeBattle()
    {
        previewWave=-1;
        autoNextPending=false;
        nextAutoUltimateCheck=0f;autoCursor=0;autoErrors.Clear();
        if(animation!=null)StopCoroutine(animation);animation=null;
        if(banner!=null)banner.gameObject.SetActive(false);
        CloseStats();
    }
    public void ShowResult(bool victory,int wave)
    {
        if(victory&&previewWave==wave&&game.currentState==GameStateManager.GameState.Menu&&animation!=null){
            previewWave=-1;autoNextPending=autoBattle;RefreshPlayLabel();return;
        }
        if(!victory)previewWave=-1;
        KeepAudio.Play(victory?"victory":"defeat");
        if(!initialized||banner==null||bannerTitle==null||bannerDetail==null){StopAuto();return;}
        if(animation!=null)StopCoroutine(animation);
        if(!victory)StopAuto();
        autoNextPending=victory&&autoBattle&&game.currentState==GameStateManager.GameState.Menu;
        RefreshPlayLabel();
        bannerTitle.text=victory?"ПОБЕДА":"ПОРАЖЕНИЕ";
        bannerTitle.color=bannerDetail.color=Color.white;
        bannerTitle.colorGradient=new TMPro.VertexGradient(new Color(1,.94f,.76f),new Color(1,.94f,.76f),
            victory?CastleUITheme.Gold:CastleUITheme.Red,victory?CastleUITheme.Gold:CastleUITheme.Red);
        bannerDetail.text=victory?"ВОЛНА "+wave+"  →  "+(wave+1):"ВОЛНА "+wave+"  ·  Посмотри статистику боя";
        banner.gameObject.SetActive(true);banner.SetAsLastSibling();
        animation=StartCoroutine(AnimateResult(victory));
    }
    IEnumerator AnimateResult(bool victory)
    {
        float t=0;
        while(t<.4f)
        {
            t+=Time.unscaledDeltaTime;
            float u=Mathf.Clamp01(t/.4f);
            float p=1-Mathf.Pow(1-u,3)+.042f*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(2*Mathf.PI*u-Mathf.PI);
            banner.anchoredPosition=new Vector2(0,Mathf.Lerp(banner.rect.height*1.65f,0,p));
            yield return null;
        }
        banner.anchoredPosition=Vector2.zero;
        bannerTitle.ForceMeshUpdate();bannerDetail.ForceMeshUpdate();
        float hold=0;
        while(hold<2.7f||WaveSpawner.FinalScene){
            hold+=Time.unscaledDeltaTime;
            if(hold<1.6f){
                Metal(bannerTitle,victory,hold*1.24f-.34f);
                Metal(bannerDetail,true,hold*1.24f-.65f);
            }
            yield return null;
        }
        t=0;
        while(t<.3f){t+=Time.unscaledDeltaTime;banner.anchoredPosition=new Vector2(0,Mathf.Lerp(0,banner.rect.height*1.65f,Mathf.Clamp01(t/.3f)));yield return null;}
        banner.gameObject.SetActive(false);animation=null;
        if(victory&&PendingAutoWave&&!WorldInputGuard.IsBlocked())
        {
            autoNextPending=false;
            game.StartBattle();
        }
        else if(game.currentState==GameStateManager.GameState.Menu)StopAuto();
    }
    void ToggleStats()
    {
        if(!initialized||stats==null)return;
        if(IsStatsOpen){CloseStats();return;}
        if(game.currentState!=GameStateManager.GameState.Menu || WorldInputGuard.IsBlocked())return;
        StopAuto();
        IsStatsOpen=true;stats.gameObject.SetActive(true);stats.SetAsLastSibling();toolbar.SetAsLastSibling();
        BuildHistory();selected=WaveBattleStats.Last;tab=-1;SelectTab(6);
    }
    void CloseStats()
    {
        bool redraw=IsStatsOpen;
        IsStatsOpen=false;menuBlocked=false;nextMenuCheck=0;
        if(stats!=null)stats.gameObject.SetActive(false);
        if(redraw)TowerMiniature.Refresh();
    }
    void OnDestroy(){IsStatsOpen=false;if(canvas!=null)Destroy(canvas.gameObject);}
    static void ClearChildren(RectTransform parent)
    {
        for(int i=parent.childCount-1;i>=0;i--)
        {
            var old=parent.GetChild(i);old.gameObject.SetActive(false);old.SetParent(null,false);Destroy(old.gameObject);
        }
    }
    RectTransform Row(RectTransform parent,string name,int index,float height)
        => CastleUITheme.Rect(parent,name,new Vector2(0,1),new Vector2(1,1),new Vector2(7,-(index+1)*height-5),new Vector2(-7,-index*height-9));
    void BuildHistory()
    {
        historyScroll.StopMovement();
        ClearChildren(historyList);
        var reports=WaveBattleStats.History;const float h=58;
        historyList.sizeDelta=new Vector2(0,Mathf.Max(h,reports.Count*h+12));
        historyList.anchoredPosition=Vector2.zero;
        for(int i=0;i<reports.Count;i++)
        {
            var report=reports[i];var row=Row(historyList,"Wave"+i,i,h);
            var b=CastleUITheme.NewButton(row,"Волна "+report.Wave,()=>{selected=report;int oldTab=tab;tab=-1;SelectTab(Mathf.Max(0,oldTab));});
            var text=b.GetComponentInChildren<TMP_Text>();
            if(text!=null)text.color=report.Victory?CastleUITheme.Green:CastleUITheme.Red;
        }
        if(reports.Count==0)T(historyList,"Empty",0,0,1,1,"Нет завершённых волн",19,CastleUITheme.Ivory);
        Canvas.ForceUpdateCanvases();
        float ratio=historyScroll.viewport.rect.height/Mathf.Max(1,historyList.rect.height);
        waveBar.gameObject.SetActive(ratio<.999f);
        waveBar.size=Mathf.Clamp(ratio,.085f,1);
        historyScroll.verticalNormalizedPosition=1;
        waveBar.SetValueWithoutNotify(1);
    }
    void SelectTab(int index)
    {
        if(tab==index)return;tab=index;
        statsTitle.text=selected==null?"Статистика боя":"Волна "+selected.Wave+"  •  "+(selected.Victory?"Победа":"Поражение");
        for(int i=0;i<tabs.Length;i++)
        {
            var im=tabs[i].targetGraphic as Image;if(im!=null)im.color=i==tab?new Color(1,.84f,.51f):Color.white;
            var txt=tabs[i].GetComponentInChildren<TMP_Text>();if(txt!=null)txt.color=i==tab?CastleUITheme.Gold:CastleUITheme.Ivory;
        }
        ClearChildren(list);
        var rows=new List<Tuple<string,string,double,Sprite>>();
        if(selected==null)
            rows.Add(Tuple.Create("Сыграй первую волну","—",-1d,(Sprite)null));
        else if(tab==3)
        {
            CombatFeedbackArt.Ensure();
            if(!selected.HasDefense)
                rows.Add(Tuple.Create("Нет данных для этой волны","—",-1d,(Sprite)null));
            else
            {
                double sumSaved=selected.ArmorSaved+selected.MagicSaved+selected.MissSaved+selected.DodgeSaved+selected.BlockSaved;
                rows.Add(Tuple.Create("Всего урона предотвращено",SavedValue(sumSaved),-1d,CombatFeedbackArt.TotalBadge));
                rows.Add(Tuple.Create("Броня",SavedValue(selected.ArmorSaved),sumSaved>0?selected.ArmorSaved/sumSaved:0d,CombatFeedbackArt.Shield));
                rows.Add(Tuple.Create("Сопротивление магии",SavedValue(selected.MagicSaved),sumSaved>0?selected.MagicSaved/sumSaved:0d,ReportArt.Get(2)));
                if(selected.HasAvoidance){
                    rows.Add(Tuple.Create("Уклонения",SavedValue(selected.DodgeSaved),sumSaved>0?selected.DodgeSaved/sumSaved:0d,CombatFeedbackArt.Dodge));
                    rows.Add(Tuple.Create("Промахи",SavedValue(selected.MissSaved),sumSaved>0?selected.MissSaved/sumSaved:0d,CombatFeedbackArt.Miss));
                    rows.Add(Tuple.Create("Блоки",SavedValue(selected.BlockSaved),sumSaved>0?selected.BlockSaved/sumSaved:0d,CombatFeedbackArt.BlockBadge));
                }else rows.Add(Tuple.Create("Блоки, промахи и уклонения","Нет данных",-1d,(Sprite)null));
                rows.Add(Tuple.Create("Орков, избежавших урона",Num(selected.ProtectedOrcs),-1d,(Sprite)null));
                rows.Add(Tuple.Create("Боссов, избежавших урона",Num(selected.ProtectedBosses),-1d,(Sprite)null));
            }
        }
        else if(tab==4)
        {
            if(!selected.HasVampirismData)
                rows.Add(Tuple.Create("Нет данных для этой волны","—",-1d,(Sprite)null));
            else
            {
                var victoria=selected.Forms?.Find(f=>f!=null&&f.Name=="Victoria");
                int form=victoria==null?0:victoria.Evolution;
                rows.Add(Tuple.Create("Восстановлено HP замка",SavedValue(selected.HealthDrained),-1d,ReportPortraits.Drain(form,false)));
                rows.Add(Tuple.Create("Восстановлено маны",SavedValue(selected.ManaDrained),-1d,ReportPortraits.Drain(form,true)));
            }
        }
        else if(tab==5)
        {
            rows.Add(Tuple.Create("Золото",selected.Gold.ToString("N0"),-1d,CastleUITheme.Icon(false)));
            if(selected.ChestGold>0)rows.Add(Tuple.Create("Из них из сундуков","+"+selected.ChestGold.ToString("N0"),-1d,CastleUITheme.Icon(false)));
            if(selected.Forms!=null&&selected.Forms.Exists(f=>f!=null&&f.Name=="Treasurer"))
                rows.Add(Tuple.Create("Из них: ульта Казначея",selected.HasActiveSupportRewards?
                "+"+selected.TreasurerActiveGold.ToString("N0"):"—",-1d,CastleUITheme.Icon(false)));
            rows.Add(Tuple.Create("Изумруды",selected.Emeralds.ToString("N0"),-1d,CastleUITheme.Icon(true)));
            if(selected.ChestEmeralds>0)rows.Add(Tuple.Create("Из них из сундуков","+"+selected.ChestEmeralds.ToString("N0"),-1d,CastleUITheme.Icon(true)));
            if(selected.ChestBoosts>0)rows.Add(Tuple.Create("Бонусы к золоту из сундуков",selected.ChestBoosts.ToString(),-1d,CastleUITheme.Icon(false)));
            rows.Add(Tuple.Create("Опыт",selected.Experience.ToString("N0"),-1d,xpSprite));
            if(selected.Forms!=null&&selected.Forms.Exists(f=>f!=null&&f.Name=="Lorekeeper"))
                rows.Add(Tuple.Create("Из них: ульта Хранителя",selected.HasActiveSupportRewards?
                "+"+selected.LorekeeperActiveExperience.ToString("N0"):"—",-1d,xpSprite));
            rows.Add(Tuple.Create("Убито врагов",selected.Kills.ToString(),-1d,(Sprite)null));
            if(selected.BossesFromWave>0)rows.Add(Tuple.Create("Босс волны",selected.BossesFromWave.ToString(),-1d,(Sprite)null));
            if(selected.BossesFromGold>0)rows.Add(Tuple.Create("Босс Казначея",selected.BossesFromGold.ToString(),-1d,CastleUITheme.Icon(false)));
            if(selected.BossesFromXp>0)rows.Add(Tuple.Create("Босс Хранителя",selected.BossesFromXp.ToString(),-1d,xpSprite));
            rows.Add(Tuple.Create("Урон по замку",Num(selected.CastleDamage),-1d,(Sprite)null));
            rows.Add(Tuple.Create("Время боя",TimeSpan.FromSeconds(selected.Duration).ToString(@"mm\:ss"),-1d,(Sprite)null));
        }
        else
        {
            var source=tab==0?selected.Units:tab==1?selected.Summons:tab==2?selected.Effects:selected.Totals;
            var ordered=new List<WaveBattleStats.DamageRow>(source);
            ordered.RemoveAll(x=>x==null||x.Amount<=0);
            if(tab==0&&selected.Forms!=null&&selected.Forms.Exists(f=>f!=null&&f.Name==VoidSummoner.Title)&&
                !ordered.Exists(row=>row.Name==VoidSummoner.Title))
                ordered.Add(new WaveBattleStats.DamageRow{Name=VoidSummoner.Title,Amount=0});
            ordered.Sort((a,b)=>{int d=b.Amount.CompareTo(a.Amount);return d!=0?d:string.CompareOrdinal(a.Name,b.Name);});
            double sum=0;foreach(var r in ordered)sum+=r.Amount;
            rows.Add(Tuple.Create("Всего урона",Num(sum),-1d,(Sprite)null));
            foreach(var r in ordered)rows.Add(Tuple.Create(Hero.EnglishName(r.Name),Num(r.Amount),sum>0?r.Amount/sum:0d,tab==2?EffectIcon(r.Name):UnitIcon(r.Name)));
            if(ordered.Count==0)rows.Add(Tuple.Create("Нет нанесённого урона","—",-1d,(Sprite)null));
        }
        const float height=76;
        list.sizeDelta=new Vector2(0,rows.Count*height+16);list.anchoredPosition=Vector2.zero;
        for(int i=0;i<rows.Count;i++)
        {
            var data=rows[i];var row=Row(list,"Row"+i,i,height);
            CastleUITheme.ImageAt(row,i%2==0?new Color(.12f,.16f,.20f):new Color(.085f,.115f,.15f));
            float nameX=.025f;
            if(data.Item4!=null)
            {
                var icon=R(row,"RowIcon",.018f,.075f,.09f,.85f);
                bool guard=data.Item4==ArcherSkin.Guard;
                var sprite=guard||(tab>=2&&tab<=5)?data.Item4:UIPortraitTrim.Visible(data.Item4);
                var image=CastleUITheme.ImageAt(icon,Color.white,sprite);image.preserveAspect=true;nameX=.125f;
                if(guard)ReportPortraits.DrawBow(icon);
                if(tab==1 && data.Item1==ShadowMage.Reborn){
                    image.color=new Color(1f,.22f,.26f);
                    icon.localScale=new Vector3(-1,1,1);
                }
            }
            T(row,"Name",nameX,.12f,.60f-nameX,.77f,data.Item1,26,CastleUITheme.Ivory,TextAlignmentOptions.Left);
            T(row,"Value",.635f,.12f,.34f,.77f,data.Item2,26,CastleUITheme.Gold,TextAlignmentOptions.Right);
            if(data.Item3>=0)
            {
                CastleUITheme.ImageAt(R(row,"DamageTrack",.025f,.02f,.95f,.055f),new Color(.17f,.22f,.25f));
                CastleUITheme.ImageAt(R(row,"DamageShare",.025f,.02f,.95f*(float)data.Item3,.055f),CastleUITheme.Gold);
            }
        }
        Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=1;
    }
    Sprite EffectIcon(string key)
    {
        if(string.IsNullOrEmpty(key))return bonusSprite;
        if(key==IceMageCombat.SpellKey)return FrostArt.Fx(2);
        if(key==IceMageCombat.SplashKey)return FrostArt.Fx(5);
        if(key=="Безумие")return RiftArt.Icon(13);
        if(key=="Электрическое поле")return RiftArt.Icon(6);
        if(key=="Грозовой разряд")return RiftArt.Icon(5);
        if(key=="Цепная молния")return lightningSprite;
        if(key=="Кровотечение")return bleedSprite;
        if(key.StartsWith("Горение",StringComparison.Ordinal)||key.StartsWith("Горящая земля",StringComparison.Ordinal)||key=="Дыхание дракона"){
            foreach(var h in FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(h!=null&&h.IsFireMage&&h.FireMagic!=null)return key=="Дыхание дракона"?h.FireMagic.dragonSprite:key.StartsWith("Горящая земля",StringComparison.Ordinal)?h.FireMagic.ScorchIcon:h.FireMagic.BurnIcon;
        }
        return bonusSprite;
    }
    static Sprite returnedOrc;
    static Sprite RebornIcon()
    {
        if(returnedOrc)return returnedOrc;
        returnedOrc=Resources.Load<Sprite>("Enemies/Normal");
        if(!returnedOrc){
            var tex=Resources.Load<Texture2D>("Enemies/Normal");
            if(tex)returnedOrc=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,100f,0,SpriteMeshType.FullRect);
        }
        return returnedOrc;
    }

    Sprite UnitIcon(string key)
    {
        if(string.IsNullOrEmpty(key))return null;
        if(key.StartsWith("Городские лучники",StringComparison.Ordinal))
        {
            if(ArcherSkin.Guard)return ArcherSkin.Guard;
            var manager=FindAnyObjectByType<CityArcherManager>();
            if(manager!=null&&manager.cityArcherPrefab!=null)
            {
                var unit=manager.cityArcherPrefab.GetComponent<CityArcherUnit>();
                if(unit!=null&&unit.readySprite!=null)return unit.readySprite;
            }
            var fallback=FindAnyObjectByType<CityArcherUnit>(FindObjectsInactive.Include);
            return fallback!=null?fallback.readySprite:null;
        }
        foreach(var h in FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(h==null)continue;
            if(key.StartsWith("Дух грозы",StringComparison.Ordinal)&&h.IsCrossbowman){
                var twin=Resources.Load<Sprite>("ForestKeep/Watch/Cross4");
                return twin?twin:h.crossbowCloneReady;
            }
            if(h.IsBeast)for(int k=0;k<3;k++)if(key==BeastMaster.Names[k])return BeastArt.Form(3+k);
            if(h.IsShadeCaster&&(key==ShadowMage.Reborn))return RebornIcon();
            if(h.IsNecro&&(key==Necromancer.Sword||key==Necromancer.Bow))return GraveArt.Bone(key==Necromancer.Bow,key==Necromancer.Bow,0);
            if(h.IsVoid&&key==VoidSummoner.CopyName)return RiftArt.Unit(0,true);
            if(h.heroName!=key)continue;
            int form=0;
            if(selected!=null&&selected.Forms!=null)
            {
                var saved=selected.Forms.Find(f=>f!=null&&f.Name==key);
                if(saved!=null)form=saved.Evolution;
            }
            Sprite sprite=null;
            string prefix=h.heroName=="Bow Master"?"Bow":h.heroName=="Victoria"?"Vic":
                h.IsCrossbowman?"Cross":h.IsFireMage?"Fire":h.IsIceMage?"Ice":
                h.heroName=="Treasurer"?"Gold":h.heroName=="Lorekeeper"?"Lore":null;
            if(prefix!=null){
                sprite=Resources.Load<Sprite>("ForestKeep/Watch/"+prefix+form);
                if(sprite)return sprite;
            }
            if(h.IsBeast)sprite=BeastArt.Form(form);else if(h.IsShadeCaster)sprite=UmbraArt.Form(form,true);else if(h.IsNecro)sprite=GraveArt.Form(form,true);else if(h.IsVoid)sprite=RiftArt.Unit(form,false);
            else if(h.IsStorm)sprite=StormMage.Art(form);
            else if(h.IsIceMage)sprite=FrostArt.Form(Mathf.Clamp(form,0,4));
            else if(h.IsSupport&&h.Support!=null)sprite=h.Support.forms[Mathf.Clamp(form,0,2)];
            else if(h.IsFireMage)sprite=form==1?h.fireMagicReady1:form==2?h.fireMagicReady2:form==3?h.firePhysicalReady1:form==4?h.firePhysicalReady2:null;
            else if(h.IsCrossbowman)sprite=form==1?h.crossbowReady1:form==2?h.crossbowReady2:form==3?h.crossbowThunderReady1:form==4?h.crossbowThunderReady2:null;
            else if(h.heroName=="Victoria")sprite=form==1?h.victoriaRedEvolution1ReadySprite:form==2?h.victoriaRedEvolution2ReadySprite:form==3?h.victoriaBlueEvolution1ReadySprite:form==4?h.victoriaBlueEvolution2ReadySprite:null;
            else if(h.heroName=="Bow Master")sprite=form==1?h.evolution1ReadySprite:form==2?h.evolution2ReadySprite:null;
            return sprite!=null?sprite:h.BaseReady;
        }
        return null;
    }
    static string SavedValue(double n)=>n>0 && n<.01?"< 0,01":n.ToString("#,0.##",CultureInfo.CurrentCulture);
    static string Num(double n)=>n.ToString("N0",CultureInfo.CurrentCulture);
}
