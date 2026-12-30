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
    TMP_Text heading;
    RectTransform shop;
    readonly RectTransform[] coins=new RectTransform[4];
    Func<int> level;
    Func<int,int> price;
    Action<int> apply;
    Func<bool> valid;
    int limit;
    string title;
    bool changed;
    Behaviour parentPanel;
    long lastGold;
    double shownLevel,previousLevel;
    float elapsed;
    int pressed=-1;
    readonly System.Collections.Generic.Dictionary<TMP_Text,string> oldValues=new System.Collections.Generic.Dictionary<TMP_Text,string>();
    void Paint(){
        float f=Mathf.SmoothStep(0,1,elapsed/.23f);
        shownLevel=previousLevel+(lastLevel-previousLevel)*f;
        heading.text=title+"   •   "+(lastLevel>=limit&&f>=1?"MAX":"Ур. "+Math.Round(shownLevel));
        if(pressed>=0)buttons[pressed].transform.localScale=Vector3.one*(1-.039f*Mathf.Sin(f*Mathf.PI));
        if(f>=1){if(pressed>=0)buttons[pressed].transform.localScale=Vector3.one;pressed=-1;}
    }
    int lastLevel;
    public static void ForHero(HeroPanelController p,Hero h){
        Show(p,Hero.EnglishName(h.heroName),()=>h.heroLevel,h.maxHeroLevel,h.PriceAt,()=>h&&h.isPurchased,n=>{
            h.heroLevel+=n;h.damage+=h.damagePerLevel*n;p.Refresh();
        });
    }
    public static void ForCastle(CastleUpgradePanelController p,Castle c){
        Show(p,"Замок",()=>c.castleLevel,Castle.LevelCap,Castle.GetUpgradeCost,()=>c&&c.CanOpenUpgradePanel,n=>{
            c.castleLevel+=n;c.ApplyLevelStats(true);c.ApplyHeroSlotUnlocks();p.Refresh();
        });
    }
    public static void ForArchers(CityArcherPanelController p,CityArcherManager m,CityArcherSquad squad,int index){
        Show(p,"Городские лучники  •  Отряд "+(index+1),()=>squad.level,CityArcherSquad.LevelCap,squad.PriceAt,()=>m&&m.IsUnlocked&&squad.purchased,n=>{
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
        var w=u.shop=Box(r,"Shop",.2f,.29f,.6f,.42f);
        CastleUITheme.Panel(w.gameObject);
        KeepFinish.Panel(w);
        u.heading=Text(w,"Title",.145f,.742f,.71f,.185f,"",23,CastleUITheme.Ivory);
        var close=Box(w,"Close",0,0,1,1);
        CastleUITheme.Place(close,Vector2.one,Vector2.one,new Vector2(-50,-51),new Vector2(-14,-15));
        CastleUITheme.NewButton(close,"×",u.Close);
        CastleUITheme.ImageAt(Box(w,"Rule",.075f,.712f,.85f,.005f),new Color(.89f,.69f,.32f,.60f));
        for(int i=0;i<4;i++){
            int id=i;
            var card=Box(w,"Pack"+i,0,0,1,1);
            CastleUITheme.ImageAt(card,Color.white,CastleUITheme.Frame(true),true);
            var btn=card.gameObject.AddComponent<Button>();btn.targetGraphic=card.GetComponent<Image>();u.buttons[i]=btn;
            var hold=card.gameObject.AddComponent<PackRepeat>();
            hold.purchase=()=>u.Buy(id);
            btn.onClick.AddListener(hold.Click);
            Text(card,"Count",.035f,.594f,.93f,.325f,"+"+sizes[i],30,CastleUITheme.Ivory);
            Text(card,"Discount",.025f,.371f,.95f,.21f,i==0?"Без скидки":"Скидка "+(i*2)+"%",16,i==0?CastleUITheme.Gold:CastleUITheme.Green);
            CastleUITheme.ImageAt(Box(card,"Line",.14f,.333f,.72f,.008f),new Color(.95f,.76f,.36f,.42f));
            var coin=u.coins[i]=Box(card,"Coin",0,0,1,1);
            CastleUITheme.ImageAt(coin,Color.white,CastleUITheme.Icon(false)).preserveAspect=true;
            u.prices[i]=Text(card,"Price",0,0,1,1,"",19,CastleUITheme.Gold);
        }
        u.Refresh();
    }
    static RectTransform Box(Transform p,string id,float x,float y,float w,float h)=>
        CastleUITheme.Rect(p,id,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
    static TMP_Text Text(Transform p,string id,float x,float y,float w,float h,string s,int size,Color c)=>
        CastleUITheme.Label(Box(p,id,x,y,w,h),id,s,size,c);
    static long Discount(long sum,int i)=>(sum*(100-2*i)+50)/100;
    void Refresh(){
        transform.SetAsLastSibling();lastLevel=level();lastGold=PlayerProgress.Instance.gold;
        if(pressed<0){elapsed=1;previousLevel=lastLevel;}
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
        int cols=Math.Max(1,count);
        var host=(RectTransform)transform;
        float available=host.rect.width>0?host.rect.width:960;
        float width=Mathf.Min(available*.92f,Mathf.Max(388,52+cols*187));
        float height=Mathf.Min(host.rect.height*.90f,234);
        if(height<1)height=234;
        shop.anchorMin=shop.anchorMax=Vector2.one*.5f;
        shop.anchoredPosition=Vector2.zero;
        shop.sizeDelta=new Vector2(width,height);
        float gap=12;
        float cardWidth=Mathf.Min(194,(width-48-gap*(cols-1))/cols);
        float x=-(cols*cardWidth+(cols-1)*gap)*.5f;
        for(int i=0;i<buttons.Length;i++){
            var b=buttons[i];
            if(!b.gameObject.activeSelf)continue;
            var anchor=new Vector2(.5f,0);
            CastleUITheme.Place((RectTransform)b.transform,anchor,anchor,
                new Vector2(x,height*.095f),new Vector2(x+cardWidth,height*.647f));
            float textWidth=Mathf.Min(cardWidth-40,Mathf.Ceil(prices[i].GetPreferredValues(prices[i].text).x)+7);
            var mid=new Vector2(.5f,.187f);
            float start=-(textWidth+24)*.5f;
            CastleUITheme.Place(coins[i],mid,mid,new Vector2(start,-10),new Vector2(start+20,10));
            CastleUITheme.Place(prices[i].rectTransform,mid,mid,new Vector2(start+24,-15),new Vector2(-start,15));
            x+=cardWidth+gap;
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
        pressed=i;elapsed=0;previousLevel=shownLevel;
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
        Flush();
        transform.SetParent(null,false);gameObject.SetActive(false);Destroy(gameObject);
    }
    void Flush(){
        if(!changed||!Application.isPlaying)return;
        var save=FindAnyObjectByType<SaveSystem>();
        if(save){save.Save();changed=false;}
    }
    void OnDisable(){Flush();if(active==this)active=null;}
}
