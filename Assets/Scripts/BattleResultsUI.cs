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
    Button statsButton, speedButton;
    TMP_Text playText, speedText, bannerTitle, bannerDetail, statsTitle, autoManaHint;
    Button[] tabs;
    ScrollRect scroll, historyScroll;
    Coroutine animation;
    WaveBattleStats.Report selected;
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
        // Build all interactive controls before optional generated graphics.
        // If setup fails, log the original exception only once, not every frame.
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
        // Intersection against five-point star edges, vertices alternate radii.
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
        // Match the white cores and pale icy blue glow of ThunderStatusVisual.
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
                // Experience: purple enamel hexagonal badge, with a gold upward
                // arrow indicating level progression (not another coin or star).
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
                // Stylised drop of blood.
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
        speedButton.gameObject.SetActive(false);
        autoManaHint=T(toolbar,"AutoManaHint",.68f,.105f,.305f,.039f,"",22,CastleUITheme.Gold,TextAlignmentOptions.Right);
        autoManaHint.raycastTarget=false;autoManaHint.gameObject.SetActive(false);
        // Decorative textures are optional: usable buttons already exist even if
        // this Unity/backend does not support a generated sprite.
        try
        {
            roundSprite=MakeIcon(0);graphSprite=MakeIcon(1);xpSprite=MakeIcon(2);
            lightningSprite=MakeIcon(3);bleedSprite=MakeIcon(4);bonusSprite=MakeIcon(5);
            foreach(Button control in new[]{speedButton,statsButton})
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
    void BuildBanner()
    {
        banner=R(root,"ResultBanner",.30f,.73f,.40f,.18f);
        CastleUITheme.ImageAt(banner,Color.white,CastleUITheme.Frame(),false);
        bannerTitle=T(banner,"Title",.03f,.48f,.94f,.42f,"",51,CastleUITheme.Gold);
        bannerDetail=T(banner,"Detail",.03f,.10f,.94f,.35f,"",27,CastleUITheme.Ivory);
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
        statsTitle=T(frame,"Title",.035f,.86f,.80f,.11f,"Статистика",36,CastleUITheme.Gold,TextAlignmentOptions.Left);
        B(frame,"Close",.875f,.88f,.09f,.08f,"Закрыть",CloseStats);
        T(frame,"HistoryTitle",.025f,.76f,.20f,.075f,"История волн",24,CastleUITheme.Gold);
        historyScroll=MakeScroll(frame,"HistoryViewport",.025f,.055f,.205f,.70f,out historyList);
        tabs=new Button[5];
        string[] labels={"Урон юнитов","Призванные","Эффекты","Награды","Общий урон"};
        for(int i=0;i<5;i++){int index=i;tabs[i]=B(frame,"Tab"+i,.245f+i*.145f,.765f,.14f,.075f,labels[i],()=>SelectTab(index));}
        scroll=MakeScroll(frame,"StatsViewport",.245f,.055f,.725f,.70f,out list);
        stats.gameObject.SetActive(false);
    }
    void Update()
    {
        if(game==null)return;
        // Auto-cast is combat logic: it must not depend on optional HUD objects.
        bool autoActive=game.currentState==GameStateManager.GameState.Battle&&autoBattle;
        if(autoActive)AutoUltimates();
        else {autoRoster=null;SetManaHint("");}
        RefreshPlayLabel();
        if(!initialized||toolbar==null||speedButton==null||statsButton==null)return;
        bool menu=game.currentState==GameStateManager.GameState.Menu;
        bool battle=game.currentState==GameStateManager.GameState.Battle;
        if(menu && !IsStatsOpen && Time.unscaledTime>=nextMenuCheck)
        {
            nextMenuCheck=Time.unscaledTime+.15f;menuBlocked=WorldInputGuard.IsBlocked();
        }
        if(speedButton.gameObject.activeSelf!=battle)speedButton.gameObject.SetActive(battle);
        bool showStats=menu&&(IsStatsOpen||!menuBlocked);
        if(statsButton.gameObject.activeSelf!=showStats)statsButton.gameObject.SetActive(showStats);
        // Keep the icon clickable on top of the stats overlay; second click closes it.
        if(IsStatsOpen)toolbar.SetAsLastSibling();
    }
    void SetManaHint(string value)
    {
        if(autoManaHint==null)return;
        if(autoManaHint.text!=value)autoManaHint.text=value;
        bool visible=!string.IsNullOrEmpty(value);
        if(autoManaHint.gameObject.activeSelf!=visible)autoManaHint.gameObject.SetActive(visible);
    }
    void AutoUltimates()
    {
        if(Time.timeScale<=0f||game.currentState!=GameStateManager.GameState.Battle||
            (game.waveSpawner!=null&&!game.waveSpawner.IsWaveActive)){SetManaHint("");return;}
        // Unscaled scheduler always retries. A failed cast (cooldown, mana or
        // temporary lack of targets) never disables auto. At x3 poll faster.
        if(Time.unscaledTime<nextAutoUltimateCheck)return;
        nextAutoUltimateCheck=Time.unscaledTime+.08f/Mathf.Max(1f,Time.timeScale);
        if(autoRoster==null||autoRevision!=Hero.RosterRevision)
        {
            autoRoster=FindObjectsByType<Hero>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            Array.Sort(autoRoster,BySlot);
            autoRevision=Hero.RosterRevision;
        }
        var heroes=autoRoster;
        // Buff/summon ultimates can be activated even in gaps between spawns.
        // Targeted spells (Fire Mage) already check for a living target inside
        // TryUltimate; a failed target check consumes neither mana nor cooldown.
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
                // A broken hero cannot prevent the rest from casting.
                // Retry on later ticks, but avoid flooding the console.
                if(autoErrors.Add(hero))Debug.LogException(e,hero);
            }
        }
        if(game.currentState!=GameStateManager.GameState.Battle||!autoBattle){SetManaHint("");return;}
        var castle=global::Castle.BattleCastle;
        int paid=0,unaffordable=0;
        if(castle!=null)
        foreach(var hero in heroes){
            if(hero==null||!hero.isPurchased||!hero.isInstalled)continue;
            float cost=hero.IsShadeCaster?hero.ShadeCaster.Mana:hero.IsNecro?(hero.Necro.Stage==1?hero.Necro.Mana:0):hero.IsVoid?VoidSummoner.Mana:hero.IsStorm&&hero.Storm?hero.Storm.Mana:hero.IsIceMage&&hero.Ice!=null?hero.Ice.Stats.Mana:hero.IsSupport&&hero.Support!=null&&hero.Support.stage==2?hero.Support.ManaCost:hero.IsFireMage&&hero.FireMagic!=null?hero.FireMagic.ManaFor(hero.fireActiveEvolution):
                hero.IsThunder?(hero.crossbowActiveEvolution==3?250f:500f):0f;
            if(cost>0){paid++;if(castle.currentMana<cost)unaffordable++;}
        }
        SetManaHint(unaffordable==0?"":unaffordable==paid?"Недостаточно маны для ульт":"Не хватает маны для части ульт");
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
        SelectedSpeed=SelectedSpeed%3+1;
        Time.timeScale=SelectedSpeed;if(speedText!=null)speedText.text=SelectedSpeed+"×";
        PlayerPrefs.SetInt(SpeedKey,SelectedSpeed);PlayerPrefs.Save();
    }
    public void ToggleAuto()
    {
        if(game.currentState!=GameStateManager.GameState.Battle)return;
        autoBattle=!autoBattle;autoNextPending=false;nextAutoUltimateCheck=0f;
        if(!autoBattle)SetManaHint("");RefreshPlayLabel();
    }
    public bool TryCancelPendingAuto()
    {
        if(!PendingAutoWave)return false;
        StopAuto();
        // Leave the victory animation alone. Its continuation cannot start
        // another wave once both auto flags have been cleared.
        return true;
    }
    public void StopAuto(){autoBattle=false;autoNextPending=false;SetManaHint("");RefreshPlayLabel();}
    public void BeforeBattle()
    {
        autoNextPending=false;
        nextAutoUltimateCheck=0f;autoCursor=0;autoErrors.Clear();SetManaHint("");
        if(animation!=null)StopCoroutine(animation);animation=null;
        if(banner!=null)banner.gameObject.SetActive(false);
        CloseStats();
    }
    public void ShowResult(bool victory,int wave)
    {
        if(!initialized||banner==null||bannerTitle==null||bannerDetail==null){StopAuto();return;}
        if(animation!=null)StopCoroutine(animation);
        if(!victory)StopAuto();
        autoNextPending=victory&&autoBattle&&game.currentState==GameStateManager.GameState.Menu;
        RefreshPlayLabel();
        bannerTitle.text=victory?"ПОБЕДА":"ПОРАЖЕНИЕ";
        bannerTitle.color=victory?CastleUITheme.Gold:CastleUITheme.Red;
        bannerDetail.text=victory?"Волна "+wave+" завершена  →  "+(wave+1):"Волна "+wave+"   •   Посмотри статистику боя";
        banner.gameObject.SetActive(true);banner.SetAsLastSibling();
        animation=StartCoroutine(AnimateResult(victory));
    }
    IEnumerator AnimateResult(bool victory)
    {
        float t=0;
        while(t<.4f)
        {
            t+=Time.unscaledDeltaTime;
            float p=1-Mathf.Pow(1-Mathf.Clamp01(t/.4f),3);
            banner.anchoredPosition=new Vector2(0,Mathf.Lerp(banner.rect.height*1.65f,0,p));
            yield return null;
        }
        banner.anchoredPosition=Vector2.zero;
        yield return new WaitForSecondsRealtime(2.7f);
        t=0;
        while(t<.3f){t+=Time.unscaledDeltaTime;banner.anchoredPosition=new Vector2(0,Mathf.Lerp(0,banner.rect.height*1.65f,Mathf.Clamp01(t/.3f)));yield return null;}
        banner.gameObject.SetActive(false);animation=null;
        if(victory&&PendingAutoWave&&!WorldInputGuard.IsBlocked())
        {
            // Consume the inter-wave request BEFORE invoking the original
            // StartBattle method; otherwise its cancel-button branch would
            // mistake this automatic launch for a user click.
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
        BuildHistory();selected=WaveBattleStats.Last;tab=-1;SelectTab(0);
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
        // Destroy is deferred; detach immediately so Rect() never reuses a doomed row.
        for(int i=parent.childCount-1;i>=0;i--)
        {
            var old=parent.GetChild(i);old.gameObject.SetActive(false);old.SetParent(null,false);Destroy(old.gameObject);
        }
    }
    RectTransform Row(RectTransform parent,string name,int index,float height)
        => CastleUITheme.Rect(parent,name,new Vector2(0,1),new Vector2(1,1),new Vector2(7,-(index+1)*height-5),new Vector2(-7,-index*height-9));
    void BuildHistory()
    {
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
        Canvas.ForceUpdateCanvases();historyScroll.verticalNormalizedPosition=1;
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
            rows.Add(Tuple.Create("Золото",selected.Gold.ToString("N0"),-1d,CastleUITheme.Icon(false)));
            rows.Add(Tuple.Create("Из них: ульта Казначея",selected.HasActiveSupportRewards?
                "+"+selected.TreasurerActiveGold.ToString("N0"):"—",-1d,CastleUITheme.Icon(false)));
            rows.Add(Tuple.Create("Изумруды",selected.Emeralds.ToString("N0"),-1d,CastleUITheme.Icon(true)));
            rows.Add(Tuple.Create("Опыт",selected.Experience.ToString("N0"),-1d,xpSprite));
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
            foreach(var r in ordered)rows.Add(Tuple.Create(r.Name,Num(r.Amount),sum>0?r.Amount/sum:0d,tab==2?EffectIcon(r.Name):UnitIcon(r.Name)));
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
                var sprite=tab==3||tab==2?data.Item4:UIPortraitTrim.Visible(data.Item4);
                var image=CastleUITheme.ImageAt(icon,Color.white,sprite);image.preserveAspect=true;nameX=.125f;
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
        if(key=="Цепная молния")return lightningSprite;
        if(key=="Кровотечение")return bleedSprite;
        if(key.StartsWith("Горение",StringComparison.Ordinal)||key.StartsWith("Горящая земля",StringComparison.Ordinal)||key=="Дыхание дракона"){
            foreach(var h in FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(h!=null&&h.IsFireMage&&h.FireMagic!=null)return key=="Дыхание дракона"?h.FireMagic.dragonSprite:key.StartsWith("Горящая земля",StringComparison.Ordinal)?h.FireMagic.ScorchIcon:h.FireMagic.BurnIcon;
        }
        return bonusSprite;
    }
    Sprite UnitIcon(string key)
    {
        if(string.IsNullOrEmpty(key))return null;
        if(key.StartsWith("Городские лучники",StringComparison.Ordinal))
        {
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
            if(key.StartsWith("Дух грозы",StringComparison.Ordinal)&&h.IsCrossbowman)return h.crossbowCloneReady;
            if(h.IsBeast)for(int k=0;k<3;k++)if(key==BeastMaster.Names[k])return BeastArt.Form(3+k);
            if(h.IsShadeCaster&&(key==ShadowMage.Reborn))return UmbraArt.Form(1,true);
            if(h.IsNecro&&(key==Necromancer.Sword||key==Necromancer.Bow))return GraveArt.Bone(key==Necromancer.Bow,false,0);
            if(h.IsVoid&&key==VoidSummoner.CopyName)return RiftArt.Unit(h.VoidUnit.Stage,true);
            if(h.heroName!=key)continue;
            int form=0;
            if(selected!=null&&selected.Forms!=null)
            {
                var saved=selected.Forms.Find(f=>f!=null&&f.Name==key);
                if(saved!=null)form=saved.Evolution;
            }
            Sprite sprite=null;
            if(h.IsBeast)sprite=BeastArt.Portrait(form);else if(h.IsShadeCaster)sprite=UmbraArt.Form(form,true);else if(h.IsNecro)sprite=GraveArt.Form(form,true);else if(h.IsVoid)sprite=RiftArt.Unit(form,false);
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
    static string Num(double n)=>n.ToString("N0",CultureInfo.CurrentCulture);
}
