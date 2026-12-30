using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public sealed class WaveChest : MonoBehaviour
{
    static WaveChest active;
    float opened=-1;
    CanvasGroup popup;
    Image prize;
    RectTransform meter,bar;
    RectTransform hp,mpBack,visibleWave,visibleMana,visibleHealth;
    readonly Vector3[] corners=new Vector3[4];
    readonly System.Random rng=new System.Random();
    struct Boost { public float end; public int percent; }
    readonly List<Boost> boosts=new List<Boost>();
    float cutoff, due, born, nextRoll, hideMessage;
    const float Never=float.PositiveInfinity;
    int payout;
    WaveSpawner road;
    BattleResultsUI ui;
    Camera view;
    RectTransform layer,hit;
    TMP_Text message,status;
    RoadMimic box;
    bool shown;
    int Percent {
        get{
            int sum=0;
            foreach(var b in boosts)if(b.end>Time.time)sum+=b.percent;
            return sum;
        }
    }
    public static double GoldBonus=>active?active.Percent*.01d:0d;
    bool Playing => GameStateManager.Instance && GameStateManager.Instance.currentState==GameStateManager.GameState.Battle
                    && Time.timeScale>0 && road && road.IsWaveActive;
    public void Begin(WaveSpawner source,float seconds,int gold)
    {
        End();
        if(seconds<=25f || !GameStateManager.Instance)return;
        ui=GameStateManager.Instance.GetComponent<BattleResultsUI>();
        view=Camera.main;
        if(!ui||!ui.ChestLayer||!view)return;
        road=source; payout=gold;
        cutoff=Time.time+seconds-25f;
        active=this;
        Roll(Time.time);
    }
    void Roll(float now)
    {
        nextRoll=due=Never;
        if(now<cutoff && rng.Next(2)==0)
            due=now+(cutoff-now)*(float)rng.NextDouble();
    }
    public void End()
    {
        if(active==this)active=null;
        boosts.Clear();
        shown=false;
        if(layer){layer.gameObject.SetActive(false);Destroy(layer.gameObject);}
        if(box!=null && box.root){box.root.gameObject.SetActive(false);Destroy(box.root.gameObject);}
        opened=-1;
        box=null;layer=null;hit=null;status=null;message=null;
        road=null;ui=null;
        nextRoll=due=Never;
    }
    void OnDisable()=>End();
    void Update()
    {
        if(active!=this||!Playing)return;
        if(!ui||!view){End();return;}
        float now=Time.time;
        if(now>=nextRoll)Roll(now);
        if(now>=due){
            due=Never;
            if(now<cutoff && ui && view)Show(now);
        }
        if(box!=null && box.root && box.root.gameObject.activeSelf)
            box.Pose(now-born,opened<0?-1:now-opened);
        if(shown){
            if(now>=born+10f)Hide();
            else{
                if(view){
                    Vector2 uv=view.WorldToViewportPoint(box.root.position+Vector3.up*box.root.localScale.y*.45f);
                    hit.anchorMin=hit.anchorMax=uv;
                }
                var keeper=SupportHero.Find(false);
                if(now>=born+1f && ui.AutoRunning && keeper && keeper.Active && keeper.stage==2)Open();
            }
        }
        if(message && popup.gameObject.activeSelf){
            float t=Mathf.Clamp01(1-(hideMessage-now)/1.65f);
            popup.alpha=Mathf.SmoothStep(0,1,t*6)*(1-Mathf.SmoothStep(0,1,(t-.57f)/.43f));
            ((RectTransform)popup.transform).anchoredPosition=Vector2.up*(28f+102f*t*(2-t));
            if(t>=1)popup.gameObject.SetActive(false);
        }
        if(boosts.Count>0){
            while(boosts.Count>0 && boosts[0].end<=now)boosts.RemoveAt(0);
            meter.gameObject.SetActive(boosts.Count>0);
            if(boosts.Count>0){
                PositionMeter();
                bar.anchorMax=new Vector2(Mathf.Clamp01((boosts[0].end-now)/20f),1);
                status.SetText("Бонус к золоту +{0}%",Percent);
            }
        }
    }
    Vector2 HudPoint(RectTransform rect,int corner)
    {
        rect.GetWorldCorners(corners);
        var c=rect.GetComponentInParent<Canvas>();
        var cam=c&&c.rootCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?c.rootCanvas.worldCamera:null;
        var screen=RectTransformUtility.WorldToScreenPoint(cam,corners[corner]);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(layer,screen,null,out var p);
        return p;
    }
    void LateUpdate(){
        if(road&&layer&&meter&&meter.gameObject.activeSelf)PositionMeter();
    }
    void PositionMeter(){
        if(!visibleWave && PlayerProgress.Instance && PlayerProgress.Instance.goldText){
            var owner=PlayerProgress.Instance.goldText.GetComponentInParent<Canvas>(true);
            var hud=owner?owner.rootCanvas.transform.Find("Castle HUD"):null;
            if(hud){
                visibleWave=hud.Find("Wave") as RectTransform;
                visibleMana=hud.Find("Mana") as RectTransform;
                visibleHealth=hud.Find("Health") as RectTransform;
            }
        }
        var w=visibleWave?visibleWave:road.waveBarFill;
        var health=visibleHealth?visibleHealth:hp;
        var mana=visibleMana?visibleMana:mpBack;
        if(!w||!health)return;
        var size=HudPoint(health,2)-HudPoint(health,0);
        if(size.x<=0||size.y<=0)return;
        float bottom=HudPoint(w,0).y;
        float right=visibleWave?HudPoint(w,2).x:mana?HudPoint(mana,2).x:HudPoint(health,0).x+2*size.x+10;
        float gap=mana?Mathf.Max(0,HudPoint(mana,0).y-HudPoint(w,2).y):size.y/16;
        float top=bottom-gap;
        float h=size.y*.5f;
        float width=size.x*.5f;
        meter.sizeDelta=new Vector2(width,h);
        meter.localPosition=new Vector3(right,top,0);
    }
    void RewardsUI(){
        var panel=CastleUITheme.Rect(layer,"Loot",Vector2.zero,Vector2.zero,new Vector2(-92,-19),new Vector2(92,19));
        popup=panel.gameObject.AddComponent<CanvasGroup>();popup.blocksRaycasts=false;
        var icon=CastleUITheme.Rect(panel,"Currency",new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(0,-15),new Vector2(30,15));
        prize=CastleUITheme.ImageAt(icon,Color.white);prize.preserveAspect=true;
        var text=CastleUITheme.Rect(panel,"Value",Vector2.zero,Vector2.one,new Vector2(35,0),Vector2.zero);
        message=CastleUITheme.Label(text,"Amount","",27,CastleUITheme.Gold,TextAlignmentOptions.Left);
        message.fontStyle=FontStyles.Bold;
        message.outlineWidth=.18f;message.outlineColor=new Color32(28,18,8,255);
        panel.gameObject.SetActive(false);
        var anchor=new Vector2(.5f,.5f);
        meter=CastleUITheme.Rect(layer,"Bonus",anchor,anchor,Vector2.zero,Vector2.zero);
        meter.pivot=Vector2.one;
        var frame=CastleUITheme.ImageAt(meter,Color.white,CastleUITheme.Frame());
        frame.type=Image.Type.Sliced;frame.pixelsPerUnitMultiplier=1.3f;
        var track=CastleUITheme.Rect(meter,"Track",Vector2.zero,Vector2.one,new Vector2(5,4),new Vector2(-5,-4));
        CastleUITheme.ImageAt(track,new Color(.17f,.105f,.04f));
        bar=CastleUITheme.Rect(track,"Remaining",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        CastleUITheme.ImageAt(bar,new Color(.94f,.60f,.055f));
        CastleUITheme.ImageAt(CastleUITheme.Rect(bar,"Shine",new Vector2(0,.63f),Vector2.one,Vector2.zero,Vector2.zero),new Color(1,.88f,.47f,.52f));
        var label=CastleUITheme.Rect(meter,"Percent",Vector2.zero,Vector2.one,new Vector2(6,1),new Vector2(-6,-1));
        status=CastleUITheme.Label(label,"Boost","",20,Color.white,TextAlignmentOptions.Center);
        status.margin=Vector4.zero;status.fontSizeMin=8;status.enableAutoSizing=true;
        status.fontStyle=FontStyles.Bold;status.outlineWidth=.29f;status.outlineColor=new Color32(47,24,3,255);
        var castle=Castle.BattleCastle;
        if(castle&&castle.healthBarFill){
            hp=castle.healthBarFill;
            mpBack=null;
            foreach(var rt in hp.root.GetComponentsInChildren<RectTransform>(true)){
                if(rt.name=="CastleHPBackground")hp=rt;
                else if(rt.name=="ManaBackground")mpBack=rt;
            }
        }
        meter.gameObject.SetActive(false);
    }
    void Setup()
    {
        layer=CastleUITheme.Rect(ui.ChestLayer,"WaveTreasure",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        hit=CastleUITheme.Rect(layer,"Open",Vector2.zero,Vector2.zero,-Vector2.one*46,Vector2.one*46);
        var area=CastleUITheme.ImageAt(hit,Color.clear,null,true);
        var b=hit.gameObject.AddComponent<Button>();
        b.targetGraphic=area;b.transition=Selectable.Transition.None;
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        b.onClick.AddListener(Open);
        RewardsUI();
        box=new RoadMimic();
    }
    void Show(float now)
    {
        if(!layer)Setup();
        born=now;shown=true;opened=-1;
        nextRoll=now+20f<cutoff?now+20f:Never;
        float z=view.transform.position.z;
        Vector3 World(float u,float v)=>view.ViewportToWorldPoint(new Vector3(u,v,-z));
        float wall=ForestKeep.SpellEdge(World(.34f,.5f).x);
        float middle=(1f+view.WorldToViewportPoint(new Vector3(wall,0,0)).x)*.5f;
        float left=Mathf.Clamp(middle+.034f,.535f,.948f);
        float x=Mathf.Lerp(left,.96f,(float)rng.NextDouble());
        bool top=rng.Next(2)==0||x>.79f;
        float edge=road.roadCenterY+(top?1:-1)*road.roadHeight*.5f;
        float rim=view.WorldToViewportPoint(new Vector3(0,edge,0)).y;
        float y=top?Mathf.Clamp(rim+.04f+.125f*(float)rng.NextDouble(),.39f,.61f):
                    Mathf.Clamp(rim-.04f-.06f*(float)rng.NextDouble(),.06f,.18f);
        int sortingLayer=0,order=-47;
        var keep=FindAnyObjectByType<ForestKeep>();
        if(keep){
            var terrain=keep.transform.Find("Terrain/Hills");
            if(terrain && terrain.TryGetComponent<SpriteRenderer>(out var bg)){
                sortingLayer=bg.sortingLayerID;order=bg.sortingOrder+3;
            }
            if(rng.Next(4)!=0){
                string[] names={"Trees/East oak","Trees/Pine right","Trees/Pine behind oak","Front/Cask","Stones/East stones","Stones/Small rocks","Front/Sign"};
                int first=rng.Next(names.Length);
                for(int i=0;i<names.Length;i++){
                    string path=names[(first+i)%names.Length];
                    var prop=keep.transform.Find(path);
                    if(!prop || !prop.TryGetComponent<SpriteRenderer>(out var r)||!r.isVisible)continue;
                    var p=view.WorldToViewportPoint(r.bounds.center);
                    float size=World(0,.077f).y-World(0,0).y;
                    if(!RoadMimic.Behind(r,path.StartsWith("Trees/"),p.x>.82f?-1:1,size,sortingLayer,order,out var spot))continue;
                    Vector3 uv=view.WorldToViewportPoint(spot);
                    float px=uv.x,py=uv.y;
                    if(px<left||px>.958f||py<.026f||py>.68f||(px>.79f&&py<.16f))continue;
                    x=px;y=py;break;
                }
            }
        }
        box.Place(World(x,y),World(0,.077f).y-World(0,0).y,sortingLayer,order);
        y+=.035f;
        hit.anchorMin=hit.anchorMax=new Vector2(x,y);
        hit.gameObject.SetActive(true);
    }
    void Hide()
    {
        shown=false;
        hit.gameObject.SetActive(false);
        box.root.gameObject.SetActive(false);
    }
    void Open()
    {
        var player=PlayerProgress.Instance;
        if(!shown||!Playing||Time.time>=born+10f||!player||SpellAim.Busy)return;
        shown=false;
        hit.gameObject.SetActive(false);
        opened=Time.time;
        box.Chomp();
        int roll=rng.Next(100),gold=0,gems=0,boost=0;
        if(roll<50){
            gold=payout;
            player.AddGold(gold);
            message.text="+"+gold.ToString("N0");
        }else if(roll<80){
            int r=rng.Next(100);
            boost=r<30?10:r<55?11:r<75?12:r<87?13:r<95?14:15;
            boosts.Add(new Boost{end=Time.time+20f,percent=boost});
            message.text="+"+boost+"%";
        }else{
            gems=1;
            player.AddEmeralds(1);
            message.text="+1";
        }
        WaveBattleStats.Chest(gold,gems,boost);
        prize.sprite=CastleUITheme.Icon(gems>0);
        message.color=gems>0?new Color(.41f,1,.78f):new Color(1,.86f,.34f);
        var panel=(RectTransform)popup.transform;
        panel.sizeDelta=new Vector2(46+message.GetPreferredValues(message.text).x,40);
        panel.anchorMin=panel.anchorMax=new Vector2(Mathf.Min(.94f,hit.anchorMin.x),hit.anchorMin.y);
        popup.alpha=0;
        panel.gameObject.SetActive(true);
        hideMessage=Time.time+1.65f;
        player.RefreshUI();
        if(boost==0)player.GetComponent<SaveSystem>()?.Save();
    }
}
