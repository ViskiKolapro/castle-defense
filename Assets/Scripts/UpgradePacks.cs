using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public sealed class UpgradePacks:MonoBehaviour
{
    static UpgradePacks active;
    static readonly int[] sizes={1,10,100,1000};
    readonly Button[] buttons=new Button[4];
    readonly TMP_Text[] prices=new TMP_Text[4];
    readonly long[] cost=new long[4];
    TMP_Text heading,balance;
    Func<int> level;
    Func<int,int> price;
    Action<int> apply;
    Func<bool> valid;
    int limit;
    string title;
    bool changed;
    Behaviour parentPanel;
    long lastGold;
    double shownGold,shownLevel,previousGold,previousLevel;
    float elapsed;
    int pressed=-1;
    readonly System.Collections.Generic.Dictionary<TMP_Text,string> oldValues=new System.Collections.Generic.Dictionary<TMP_Text,string>();
    void Paint(){
        float f=Mathf.SmoothStep(0,1,elapsed/.23f);
        shownGold=previousGold+(lastGold-previousGold)*f;
        shownLevel=previousLevel+(lastLevel-previousLevel)*f;
        heading.text=title+"   •   "+(lastLevel>=limit&&f>=1?"MAX":"Ур. "+Math.Round(shownLevel));
        balance.text="Золото   "+(f>=1?lastGold.ToString("N0"):shownGold.ToString("N0"));
        if(pressed>=0)buttons[pressed].transform.localScale=Vector3.one*(1-.039f*Mathf.Sin(f*Mathf.PI));
        if(f>=1){if(pressed>=0)buttons[pressed].transform.localScale=Vector3.one;pressed=-1;}
    }
    int lastLevel;
    public static void ForHero(HeroPanelController p,Hero h){
        Show(p,h.heroName,()=>h.heroLevel,h.maxHeroLevel,h.PriceAt,()=>h&&h.isPurchased,n=>{
            h.heroLevel+=n;h.damage+=h.damagePerLevel*n;p.Refresh();
        });
    }
    public static void ForCastle(CastleUpgradePanelController p,Castle c){
        Show(p,"Замок",()=>c.castleLevel,int.MaxValue,Castle.GetUpgradeCost,()=>c&&c.CanOpenUpgradePanel,n=>{
            c.castleLevel+=n;c.ApplyLevelStats(true);c.ApplyHeroSlotUnlocks();p.Refresh();
        });
    }
    public static void ForArchers(CityArcherPanelController p,CityArcherManager m,CityArcherSquad squad,int index){
        Show(p,"Городские лучники  •  Отряд "+(index+1),()=>squad.level,int.MaxValue,squad.PriceAt,()=>m&&m.IsUnlocked&&squad.purchased,n=>{
            squad.level+=n;squad.archerCount=Mathf.Min(10,squad.archerCount+n);m.RefreshUnits();p.Refresh();
        });
    }
    static void Show(Behaviour panel,string name,Func<int> current,int max,Func<int,int> quote,Func<bool> check,Action<int> buy){
        if(active||!PlayerProgress.Instance||!check())return;
        var canvas=panel.GetComponentInParent<Canvas>().rootCanvas;
        var r=Box(canvas.transform,"UpgradePacks",0,0,1,1);r.SetAsLastSibling();
        CastleUITheme.ImageAt(r,new Color(.01f,.02f,.04f,.7f),null,true);
        var u=r.gameObject.AddComponent<UpgradePacks>();active=u;
        u.parentPanel=panel;u.title=name;u.level=current;u.limit=max;u.price=quote;u.valid=check;u.apply=buy;
        var w=Box(r,"Shop",.115f,.285f,.77f,.43f);CastleUITheme.Panel(w.gameObject);
        u.heading=Text(w,"Title",.04f,.76f,.77f,.18f,"",26,CastleUITheme.Ivory);
        CastleUITheme.NewButton(Box(w,"Close",.825f,.78f,.148f,.16f),"Назад",u.Close);
        u.balance=Text(w,"Gold",.03f,.60f,.94f,.15f,"",21,CastleUITheme.Gold);
        for(int i=0;i<4;i++){
            int id=i;
            var card=Box(w,"Pack"+i,0,0,1,1);
            CastleUITheme.ImageAt(card,Color.white,CastleUITheme.Frame(true),true);
            var btn=card.gameObject.AddComponent<Button>();btn.targetGraphic=card.GetComponent<Image>();u.buttons[i]=btn;
            var hold=card.gameObject.AddComponent<PackRepeat>();
            hold.purchase=()=>u.Buy(id);
            btn.onClick.AddListener(hold.Click);
            Text(card,"Count",.02f,.58f,.96f,.36f,"+"+sizes[i],29,CastleUITheme.Ivory);
            Text(card,"Discount",.01f,.34f,.98f,.24f,i==0?"Без скидки":"Скидка "+(i*2)+"%",17,i==0?CastleUITheme.Gold:CastleUITheme.Green);
            CastleUITheme.ImageAt(Box(card,"Coin",.07f,.088f,.145f,.19f),Color.white,CastleUITheme.Icon(false)).preserveAspect=true;
            u.prices[i]=Text(card,"Price",.215f,.048f,.745f,.26f,"",19,CastleUITheme.Gold);
        }
        Text(w,"Help",.01f,.025f,.98f,.115f,"Удерживай кнопку для быстрой прокачки",16,CastleUITheme.Ivory);
        u.Refresh();
    }
    static RectTransform Box(Transform p,string id,float x,float y,float w,float h)=>
        CastleUITheme.Rect(p,id,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
    static TMP_Text Text(Transform p,string id,float x,float y,float w,float h,string s,int size,Color c)=>
        CastleUITheme.Label(Box(p,id,x,y,w,h),id,s,size,c);
    static long Discount(long sum,int i)=>(sum*(100-2*i)+50)/100;
    void Refresh(){
        transform.SetAsLastSibling();lastLevel=level();lastGold=PlayerProgress.Instance.gold;
        if(pressed<0){elapsed=1;previousGold=lastGold;previousLevel=lastLevel;}
        Paint();
        int count=0,steps=0;long sum=0;
        for(int i=0;i<4;i++){
            bool fits=sizes[i]<=limit-lastLevel;
            if(fits)while(steps<sizes[i]){sum+=Math.Max(0,price(lastLevel+steps));steps++;}
            cost[i]=fits?Discount(sum,i):long.MaxValue;
            bool afford=fits&&lastGold>=cost[i];
            var b=buttons[i];
            bool visible=fits&&(i<2||afford);
            b.gameObject.SetActive(visible);b.interactable=afford;
            if(!visible)continue;
            prices[i].text=cost[i].ToString("N0");
            prices[i].color=afford?CastleUITheme.Gold:CastleUITheme.Red;count++;
        }
        float left=.5f-count*.12f;
        foreach(var b in buttons)if(b.gameObject.activeSelf){
            CastleUITheme.Zone((RectTransform)b.transform,left+.007f,.16f,.226f,.421f);
            left+=.24f;
        }
    }
    public bool Allowed=>parentPanel&&parentPanel.isActiveAndEnabled&&PlayerProgress.Instance&&
        (!GameStateManager.Instance||GameStateManager.Instance.currentState==GameStateManager.GameState.Menu)&&valid();
    void Buy(int i){
        if(!Allowed){Close();return;}
        int at=level(),n=sizes[i];if(n>limit-at)return;
        long sum=0;for(int j=0;j<n;j++)sum+=Math.Max(0,price(at+j));
        long total=Discount(sum,i);
        if(total!=cost[i]||at!=lastLevel||!PlayerProgress.Instance.SpendBatch(total)){Refresh();return;}
        if(pressed>=0)buttons[pressed].transform.localScale=Vector3.one;
        pressed=i;elapsed=0;previousGold=shownGold;previousLevel=shownLevel;
        UpgradeReadout.Snapshot(parentPanel,oldValues);
        changed=true;apply(n);Refresh();
        UpgradeReadout.Animate(oldValues);
        UpgradeReadout.Gold(PlayerProgress.Instance.goldText,lastGold+total,lastGold);
    }
    void Update(){
        if(!Allowed){Close();return;}
        if(pressed>=0){elapsed+=Time.unscaledDeltaTime;Paint();}
        if(lastGold!=PlayerProgress.Instance.gold||lastLevel!=level())Refresh();
    }
    void Close(){
        if(changed){var save=FindAnyObjectByType<SaveSystem>();if(save)save.Save();}
        transform.SetParent(null,false);gameObject.SetActive(false);Destroy(gameObject);
    }
    void OnDisable(){if(active==this)active=null;}
}
