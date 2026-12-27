using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Scene-local readout. Gameplay still owns all counters, progress and wave state.
public sealed class KeepHud : MonoBehaviour
{
    Castle tower;
    WaveSpawner waves;
    RectTransform root,canvas;
    KeepDigits coins,gems,level,hp,mp,wave;
    TMP_Text notice;
    RectTransform life,mana,xp,clock;
    Image progress,emeraldImage;
    float gemRetryUntil;
    long lastGold=-1;
    int lastGems=-1,lastLevel=-1,lastWave=-1,lastHp=-1,lastMp=-1;
    string lastNotice;
    readonly Color normal=new Color(.16f,.36f,.45f),boss=new Color(.76f,.065f,.095f);
    public void Init(Castle keep,WaveSpawner spawner){tower=keep;waves=spawner;}

    static RectTransform Box(Transform parent,string id,float x,float y,float w,float h)
    {
        var t=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent,false);
        t.anchorMin=t.anchorMax=t.pivot=Vector2.up;
        t.sizeDelta=new Vector2(w,h);
        t.anchoredPosition=new Vector2(x,-y);
        return t;
    }
    static Image Paint(RectTransform t,Color c,Sprite s=null)
    {
        var im=t.gameObject.AddComponent<Image>();
        im.raycastTarget=false;im.color=c;im.sprite=s;
        return im;
    }
    RectTransform Frame(string id,float x,float y,float width,float height)
    {
        var t=Box(root,id,x,y,width,height);
        var im=Paint(t,Color.white,CastleUITheme.Frame());
        im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=.84f;
        return t;
    }
    static RectTransform Fill(RectTransform pane,Color color)
    {
        var track=Box(pane,"Track",7,7,pane.sizeDelta.x-14,pane.sizeDelta.y-14);
        var meter=Box(track,"Value",0,0,0,0);
        meter.anchorMin=Vector2.zero;meter.anchorMax=Vector2.one;
        Paint(meter,color);
        var shine=Box(meter,"Highlight",0,0,0,0);
        shine.anchorMin=new Vector2(0,.65f);shine.anchorMax=Vector2.one;
        Paint(shine,new Color(1,1,1,.105f));
        return meter;
    }
    static TMP_Text Text(RectTransform parent,float x,float right,Color color,bool left=false,float size=34)
    {
        var box=Box(parent,left?"Caption":"Amount",x,0,parent.sizeDelta.x-right-x,parent.sizeDelta.y);
        var t=CastleUITheme.Label(box,box.name,"",size,color,left?TextAlignmentOptions.Left:TextAlignmentOptions.Right);
        t.fontStyle=FontStyles.Bold;
        t.margin=Vector4.zero;
        t.characterSpacing=1.1f;
        t.fontSizeMin=19;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        return t;
    }
    static KeepDigits Number(RectTransform pane,float left,float right,Color c,bool alignLeft=false)
    {
        var area=Box(pane,"Digits",left,0,pane.sizeDelta.x-left-right,pane.sizeDelta.y);
        var digits=area.gameObject.AddComponent<KeepDigits>();
        digits.Init(c,alignLeft);
        return digits;
    }
    KeepDigits Money(bool gem,float x,float width)
    {
        var panel=Frame(gem?"Emeralds":"Gold",x,5,width,48);
        var im=Paint(Box(panel,"Icon",10,7,34,34),Color.white,CastleUITheme.Icon(gem));
        im.preserveAspect=true;
        if(gem)
        {
            emeraldImage=im;
            gemRetryUntil=EvolutionCardArt.Gem()?0f:Time.realtimeSinceStartup+8f;
        }
        return Number(panel,48,13,gem?CastleUITheme.Green:CastleUITheme.Gold);
    }
    static void Hide(Transform t)
    {
        if(!t)return;
        var g=t.GetComponent<CanvasGroup>();
        if(!g)g=t.gameObject.AddComponent<CanvasGroup>();
        g.alpha=0;g.blocksRaycasts=false;g.interactable=false;
    }
    void Build(PlayerProgress p)
    {
        var anchor=p.goldText.GetComponentInParent<Canvas>(true);
        if(!anchor)return;
        var owner=anchor.rootCanvas;
        canvas=(RectTransform)owner.transform;
        var wallet=canvas.Find("CurrencyHUD");var combat=canvas.Find("CombatHUD");
        if(!wallet||!combat){enabled=false;Debug.LogWarning("Test04 — проверь CurrencyHUD и CombatHUD.");return;}
        root=Box(canvas,"Castle HUD",0,0,1672,95);
        root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,1);
        root.SetAsFirstSibling();
        coins=Money(false,6,246);gems=Money(true,260,162);
        var rank=Frame("Level",430,5,226,48);
        xp=Fill(rank,new Color(.46f,.29f,.065f));
        Text(rank,14,126,CastleUITheme.Ivory,true,28).text="Level";
        level=Number(rank,101,12,Color.white);
        var health=Frame("Health",866,5,396,48);
        var magic=Frame("Mana",1270,5,396,48);
        life=Fill(health,new Color(.045f,.405f,.17f));
        mana=Fill(magic,new Color(.205f,.22f,.61f));
        Text(health,15,305,Color.white,true,28).text="HP";
        Text(magic,15,305,Color.white,true,28).text="MP";
        hp=Number(health,85,15,Color.white);mp=Number(magic,85,15,Color.white);
        var time=Frame("Wave",866,56,800,39);
        clock=Fill(time,normal);progress=clock.GetComponent<Image>();
        Text(time,15,685,Color.white,true,27).text="Волна";
        wave=Number(time,121,400,Color.white,true);
        notice=Text(time,410,15,CastleUITheme.Ivory,false,25);
        lastGold=long.MinValue;
        lastGems=lastLevel=lastWave=lastHp=lastMp=int.MinValue;
        lastNotice=null;
        Hide(wallet);Hide(combat);
    }
    static void Set(RectTransform t,float amount)
    {
        var ratio=Mathf.Clamp01(amount);
        if(!Mathf.Approximately(t.anchorMax.x,ratio))t.anchorMax=new Vector2(ratio,1);
    }
    void LateUpdate()
    {
        var p=PlayerProgress.Instance;
        if(!p||!p.goldText||!tower||!waves)return;
        if(!root)Build(p);
        if(!root)return;
        if(emeraldImage&&gemRetryUntil>Time.realtimeSinceStartup)
        {
            var art=EvolutionCardArt.Gem();
            if(art){emeraldImage.sprite=art;gemRetryUntil=0;}
        }
        float k=Mathf.Min(canvas.rect.width/1672f,canvas.rect.height/941f);
        root.localScale=new Vector3(k,k,1);
        if(lastGold!=p.gold)coins.Value=CastleUITheme.Compact(lastGold=p.gold);
        if(lastGems!=p.emeralds)gems.Value=CastleUITheme.Compact(lastGems=p.emeralds);
        if(lastLevel!=p.level)level.Value=(lastLevel=p.level).ToString();
        if(lastWave!=waves.currentWave)wave.Value=(lastWave=waves.currentWave).ToString();
        int h=Mathf.CeilToInt(tower.currentHealth),m=Mathf.CeilToInt(tower.currentMana);
        if(lastHp!=h)hp.Value=(lastHp=h).ToString();
        if(lastMp!=m)mp.Value=(lastMp=m).ToString();
        Set(xp,p.currentExperience/(float)Mathf.Max(1,p.ExperienceToNextLevel));
        Set(life,tower.currentHealth/Mathf.Max(1,tower.maxHealth));
        Set(mana,tower.currentMana/Mathf.Max(1,tower.maxMana));
        Set(clock,waves.ProgressShown);
        bool alive=waves.LivingBossCount>0;

        string tag=alive?"БОСС":waves.BossJustDefeated?"БОСС ПОВЕРЖЕН":"";
        if(lastNotice!=tag){
            progress.color=alive?boss:normal;
            notice.text=lastNotice=tag;
        }
    }
    void OnDestroy(){if(root)Destroy(root.gameObject);}
}
