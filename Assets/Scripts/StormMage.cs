using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public sealed class StormMage:MonoBehaviour
{
    public const string Name="Электрический маг";
    public static Vector2 Radius=>IceBalance.For(0).Radius*.9f;
    [field: SerializeField] public int Stage{get;private set;}
    [field: SerializeField] public int Mask{get;private set;}
    public static int ManaAt(int stage,int level)=>stage==2?0:(stage==3?250:stage==1?75:50)+Mathf.Max(0,level);
    public int Mana=>ManaAt(Stage,hero.heroLevel);
    public const int FieldTicks=10;
    public static int FieldTicksDue(float elapsed)=>Mathf.Clamp(Mathf.FloorToInt(elapsed+.0001f),0,FieldTicks);
    public static int Jumps(int stage)=>stage==1?3:stage==2?5:0;
    public float SpeedBonus=>Stage==1?.5f:Stage==2?1:0;
    public float Cooldown=>Stage==3?15:Stage==2?3:Stage==1?7:10;
    public static int SpellAt(int stage,int level,int tick=1)=>
        Mathf.Max(0,level)+(stage==3?10+Mathf.Clamp(tick,1,FieldTicks)-1:stage==2?150:stage==1?100:75);
    public float Damage(int n)=>SpellAt(n,hero.heroLevel);
    Hero hero;
    float readyAt,started;
    int ticks;
    bool fighting;
    Rect area;
    static StormMage field;
    SpriteRenderer fieldView;
    Material fieldInk;
    static Sprite[] forms=new Sprite[4];
    readonly List<Vector2> points=new List<Vector2>();
    readonly List<Enemy> victims=new List<Enemy>();
    readonly List<Link> links=new List<Link>();
    readonly Stack<Link> spare=new Stack<Link>();
    sealed class Link{
        public Vector3 point;
        public Enemy last;
        public int left;
        public float next,value;
        public HashSet<Enemy> seen=new HashSet<Enemy>();
    }
    bool Battle{
        get{
            var g=GameStateManager.Instance;
            return hero&&hero.isPurchased&&hero.isInstalled&&g&&g.currentState==GameStateManager.GameState.Battle&&(!g.waveSpawner||g.waveSpawner.IsWaveActive);
        }
    }
    public bool CanCast=>Battle&&Time.time>=readyAt&&Castle.BattleCastle&&Castle.BattleCastle.currentMana>=Mana;
    public static Sprite Art(int n){
        n=Mathf.Clamp(n,0,3);
        if(!forms[n]){
            var file=Resources.Load<TextAsset>("StormMage/Forms");
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
            if(!file||!tex.LoadImage(file.bytes))return null;
            tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;
            var pixels=tex.GetPixels32();
            int w=tex.width/2,split=tex.height-600; 
            for(int i=0;i<4;i++){
                int h=i<2?tex.height-split:split;
                int ox=i%2*w,oy=i<2?split:0,minX=w,minY=h,maxX=0,maxY=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    if(pixels[(oy+y)*tex.width+ox+x].a<55)continue;
                    if(x<minX)minX=x;if(y<minY)minY=y;if(x>maxX)maxX=x;if(y>maxY)maxY=y;
                }
                if(maxX<=minX||maxY<=minY)return null;
                var rect=new Rect(ox+minX,oy+minY,maxX-minX+1,maxY-minY+1);
                forms[i]=Sprite.Create(tex,rect,Vector2.one*.5f,rect.height,0,SpriteMeshType.FullRect);
                forms[i].name="Storm"+i;
            }
        }
        return forms[n];
    }
    public static void Ensure(HeroSlotManager slots){
        var p=slots.heroPanel;
        if(!p)foreach(var panel in Object.FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(panel.name=="HeroPanel"){p=panel;break;}
        if(!p||!p.heroListPanel||p.stormMage)return;
        var art=Art(0);
        if(!art){Debug.LogError("StormMage/Forms missing");return;}
        var go=new GameObject(Name);go.SetActive(false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=art;sr.sortingOrder=21;
        if(slots.bowMaster&&slots.bowMaster.TryGetComponent<SpriteRenderer>(out var bow)){
            sr.sharedMaterial=bow.sharedMaterial;sr.sortingLayerID=bow.sortingLayerID;sr.sortingOrder=bow.sortingOrder;
        }
        var h=go.AddComponent<Hero>();h.heroName=Name;h.combatType=CombatUnitType.Ranged;
        h.heroLevel=0;h.maxHeroLevel=Hero.GlobalMaxHeroLevel;
        h.damage=50;h.damagePerLevel=1;h.attackCooldown=1.25f;
        h.purchasePrice=Hero.MageGold;h.firstUpgradeCost=20;h.upgradeCostIncrease=10;
        h.isPurchased=h.isInstalled=false;h.installedSlot=0;
        h.ultimateUnlocked=true;h.ultimateCooldown=10;
        h.readySprite=h.aimSprite=h.releaseSprite=art;h.drawTime=.16f;h.releaseTime=.075f;
        h.firePoint=new GameObject("FirePoint").transform;h.firePoint.SetParent(go.transform,false);
        h.firePoint.localPosition=new Vector3(.38f,.15f,0);
        go.AddComponent<BoxCollider2D>().size=new Vector2(.7f,1);
        go.AddComponent<HeroClickOpenPanel>().heroPanel=p;
        go.AddComponent<StormMage>().hero=h;
        go.SetActive(true);h.SetInstalled(false);
        p.stormMage=h;SupportHeroSetup.EnsureInRoster(slots,h);
        SupportHeroSetup.EnsureButton(p,h);SupportHeroSetup.Reflow(p);
    }
    public void Restore(int mask,int stage){
        ResetCombat();Mask=mask&14;if((Mask&4)!=0)Mask|=2;
        Stage=stage>0&&stage<=3&&(Mask&(1<<stage))!=0?stage:0;
        hero.readySprite=hero.aimSprite=hero.releaseSprite=Art(Stage);
        GetComponent<SpriteRenderer>().sprite=hero.readySprite;
        hero.ultimateCooldown=Cooldown;
    }
    static bool Live(Enemy e)=>e&&!e.IsDead&&e.isActiveAndEnabled;
    static Vector2 Feet(Enemy e)=>new Vector2(e.transform.position.x,e.GroundFeetY);
    static bool Inside(Rect r,Vector2 p)=>p.x>=r.xMin-.0001f&&p.x<=r.xMax+.0001f&&p.y>=r.yMin-.0001f&&p.y<=r.yMax+.0001f;
    public static bool InField(Enemy e)=>field&&Time.time<field.started+10f&&SpellContact.Box(e,field.area);
    public void Fire(Enemy e){
        if(!Battle||!Live(e))return;
        var point=ThunderFx.EnemyCenter(e);
        float value=hero.EffectiveDamage*(UnityEngine.Random.value<hero.EffectiveCritChance?hero.critMultiplier:1);
        ThunderArcVisual.Bolt(Hand,point,this,e,0);
        
        if(Stage==1||Stage==2){
            var link=spare.Count>0?spare.Pop():new Link();
            link.last=e;link.point=point;link.seen.Add(e);link.value=value;
            link.left=Jumps(Stage);link.next=Time.time+.1f;links.Add(link);
        }
        e.TakeMagic(value,Name,false,null,Name,true);
    }
    void Chain(){
        for(int j=links.Count-1;j>=0;j--){
            var b=links[j];
            while(b.left>0&&Time.time>=b.next){
                Enemy pick=null,old=null;float near=float.MaxValue,back=float.MaxValue;
                foreach(var e in EnemyRoster.All){
                    if(!Live(e)||e==b.last)continue;
                    float d=(e.transform.position-b.point).sqrMagnitude;
                    if(!b.seen.Contains(e)){if(d<near){near=d;pick=e;}}
                    else if(d<back){back=d;old=e;}
                }
                if(!pick)pick=old;
                if(!pick){b.left=0;break;}
                var end=ThunderFx.EnemyCenter(pick);
                if(Live(b.last))ThunderFx.ChainArc(b.last,pick,1,false);
                else ThunderArcVisual.Bolt(b.point,end,null,pick,0);
                b.point=end;b.last=pick;b.seen.Add(pick);b.left--;b.next+=.1f;
                b.value*=ThunderCombat.JumpFactor;
                KeepAudio.Play("chain"); pick.TakeMagic(b.value,Name,false,"Цепная молния",Name,true);
                if(!Battle||links.Count<=j)return;
            }
            if(b.left==0){b.seen.Clear();b.last=null;links.RemoveAt(j);spare.Push(b);}
        }
    }
    public bool TryUltimate(Vector2? aim){
        if((Stage==2&&!fighting)||!CanCast||SpellAim.Busy&&Time.timeScale==0||Stage==2&&aim.HasValue)return false;
        var castle=Castle.BattleCastle;
        Rect road=IceMageCombat.Road(castle);
        points.Clear();victims.Clear();
        foreach(var e in EnemyRoster.All){
            if(!Live(e))continue;
            var p=Feet(e);if(!SpellContact.Box(e,road))continue;
            victims.Add(e);points.Add(p);
        }
        if(points.Count==0)return false;
        bool box=Stage==3;float width=.25f*road.width;
        Vector2 center=aim??road.center;
        if(!aim.HasValue){
            int best=-1;
            foreach(var p in points){
                var q=box?new Vector2(Mathf.Clamp(p.x,road.xMin+width*.5f,road.xMax-width*.5f),road.center.y):IceMageCombat.WallLimit(p,road,Radius.x);
                int n=0;
                foreach(var other in points)if(box?Mathf.Abs(other.x-q.x)<=width*.5f:IceMageCombat.Inside(other,q,Radius))n++;
                if(n>best){center=q;best=n;}
            }
        }
        if(!box)center=IceMageCombat.WallLimit(center,road,Radius.x);
        if(Mana>0&&!castle.SpendMana(Mana))return false;
        KeepAudio.Play(Stage==3?"field":"storm"); readyAt=Time.time+Cooldown;hero.PlayCastPose();
        if(box){
            area=new Rect(center.x-width*.5f,road.yMin,width,road.height);
            field=this;started=Time.time;ticks=0;ShowField();
        }else{
            float high=Camera.main?Camera.main.transform.position.y+Camera.main.orthographicSize+1:center.y+12;
            Vector3 top=new Vector3(center.x,high,0);
            for(int k=-1;k<=1;k++)ThunderArcVisual.Bolt(top+Vector3.right*(k*3.6f),center,null,null,k+2);
            CastleWorld.Flash(center+Vector2.up,center,2);
            float amount=Damage(Stage);
            for(int i=victims.Count-1;i>=0;i--){
                var e=victims[i];if(!Live(e)||!SpellContact.Ellipse(e,center,Radius))continue;
                e.TakeMagic(amount,Name,false,"Грозовой разряд",Name,true);
                if(!Battle)break;
            }
        }
        return true;
    }
    void ShowField(){
        if(!fieldView){
            var obj=new GameObject("Грозовое поле");fieldView=obj.AddComponent<SpriteRenderer>();
            fieldView.sprite=ThunderFx.Pixel;fieldView.sortingLayerID=GetComponent<SpriteRenderer>().sortingLayerID;
            fieldView.sortingOrder=19;
            var shader=Resources.Load<Shader>("StormMage/Field");
            if(shader&&shader.isSupported){fieldInk=new Material(shader);fieldView.sharedMaterial=fieldInk;}
            else fieldView.color=new Color(.25f,.4f,1,.38f);
        }
        fieldView.transform.position=area.center;fieldView.transform.localScale=new Vector3(area.width,area.height,1);
        fieldView.enabled=true;
    }
    void Update(){
        var g=GameStateManager.Instance;
        if(SpellAim.Busy||g&&g.currentState==GameStateManager.GameState.Paused)return;
        if(!Battle){if(fighting)ResetCombat();return;}
        if(!fighting){fighting=true;if(Stage==2)readyAt=Time.time+3;}
        if(Time.deltaTime<=0)return;
        Chain();
        if(Stage==2&&Time.time>=readyAt)TryUltimate(null);
        if(field!=this)return;
        if(fieldInk)fieldInk.SetFloat("_Clock",MotionPass.Now);
        int due=FieldTicksDue(Time.time-started);
        while(ticks<due&&field==this){
            ticks++;
            foreach(var e in EnemyRoster.All){
                if(Live(e)&&SpellContact.Box(e,area))e.TakeMagic(SpellAt(3,hero.heroLevel,ticks),Name,false,"Электрическое поле",Name);
                if(!Battle||field!=this)return;
            }
        }
        if(ticks>=FieldTicks){field=null;if(fieldView)fieldView.enabled=false;}
    }
    public void ResetCombat(){
        fighting=false;links.Clear();readyAt=0;
        if(field==this)field=null;
        if(fieldView)fieldView.enabled=false;
        if(bar)bar.gameObject.SetActive(false);
    }
    void OnDisable(){ResetCombat();}
    void OnDestroy(){if(fieldView)Destroy(fieldView.gameObject);if(fieldInk)Destroy(fieldInk);if(bar)Destroy(bar.gameObject);}
    RectTransform bar;
    Canvas barCanvas;
    Image barFill;
    Vector2 barOffset;
    float retryBar;
    void LateUpdate(){RefreshBar();}
    public void RefreshBar(){
        if(!Battle){if(bar!=null)bar.gameObject.SetActive(false);return;}
        if(bar==null||barFill==null){
            if(Time.unscaledTime<retryBar)return;retryBar=Time.unscaledTime+1;
            foreach(var h in FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                if(h==null||!h.TryGetUltimateBarTemplate(out RectTransform template,out Vector2 offset))continue;
                var copy=Instantiate(template.gameObject,template.parent,false);copy.name=hero.heroName+"UltimateBar";
                bar=copy.GetComponent<RectTransform>();barOffset=offset;barCanvas=copy.GetComponentInParent<Canvas>(true);
                foreach(var im in copy.GetComponentsInChildren<Image>(true)){
                    im.raycastTarget=false;
                    if(im.name=="BowMasterUltimateBarFill"||im.name=="HeroUltimateBarFill")barFill=im;
                }
                if(barFill==null){Destroy(copy);bar=null;continue;}
                barFill.type=Image.Type.Filled;barFill.fillMethod=Image.FillMethod.Horizontal;barFill.fillOrigin=0;break;
            }
        }
        if(bar==null||barFill==null)return;
        bar.gameObject.SetActive(true);barFill.fillAmount=1-Mathf.Clamp01((readyAt-Time.time)/Cooldown);
        if(ForestKeep.PinBar(hero,bar,barFill,barCanvas))return;
        if(!(bar.parent is RectTransform parent)||Camera.main==null)return;
        var cam=Camera.main;var c=barCanvas!=null?barCanvas.rootCanvas:null;
        var ui=c==null||c.renderMode==RenderMode.ScreenSpaceOverlay?null:c.worldCamera;
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,cam.WorldToScreenPoint(transform.position),ui,out Vector2 local))
            bar.localPosition=new Vector3(local.x+barOffset.x,local.y+barOffset.y,bar.localPosition.z);
    }
    static readonly Vector2[] hands={new Vector2(.76f,.55f),new Vector2(.73f,.53f),new Vector2(.75f,.52f),new Vector2(.74f,.52f)};
    public Vector3 Hand=>hero.Palm(hands[Stage]);
}
