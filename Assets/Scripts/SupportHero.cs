using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class SupportHero : MonoBehaviour
{
    public Hero hero;
    public Sprite[] forms,art;
    public bool owned1,owned2;
    public int stage,casts,pendingBoss;
    public bool IsGold=>hero!=null&&hero.heroName=="Treasurer";
    public bool Active=>hero!=null&&hero.isPurchased&&hero.isInstalled;
    public const int Cap=31;
    public static int PriceToReach(int target){
        if(target<1||target>Cap)return 0;
        if(target<=10)return target*100;
        if(target<=20)return 1000+(target-10)*1000;
        if(target<=30)return 11000+(target-20)*5000;
        return 100000;
    }
    public const float GoldBaseBonus=.10f, XpBaseBonus=.05f, BonusPerLevel=.05f/Cap;
    public const float GoldEvolution1Bonus=.10f,GoldEvolution2Bonus=.15f,XpEvolution1Bonus=.05f,XpEvolution2Bonus=.10f;
    public static double UpgradeDiscount(int form)=>form>=2?.02:form==1?.01:0d;
    public const double MarkedGoldBonus=.20,MarkedXpBonus=.05;
    public const float ExtraBossChance=.05f;
    public const int EnemiesPerEvolution=10,CastsPerBoss=5;
    public float BonusForStage(int n)=>(IsGold?GoldBaseBonus:XpBaseBonus)+BonusPerLevel*Mathf.Clamp(hero.heroLevel,0,Cap)+(n>=1?(IsGold?GoldEvolution1Bonus:XpEvolution1Bonus):0)+(n>=2?(IsGold?GoldEvolution2Bonus:XpEvolution2Bonus):0);
    public float Bonus=>BonusForStage(stage);
    public static int ExtraEnemiesForStage(int n)=>Mathf.Clamp(n,0,2)*EnemiesPerEvolution;
    public int ManaCost=>200+5*Mathf.Clamp(hero.heroLevel,0,Cap);
    public const float Cooldown=20f;
    float readyAt;
    RectTransform bar;
    Canvas barCanvas;
    Image barFill;
    Vector2 barOffset;
    static SupportHero gold,xp;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics(){gold=xp=null;}
    public void Register(){if(IsGold)gold=this;else xp=this;}
    public static SupportHero Find(bool money)=>money?gold:xp;
    public static int Discount(int price)=>gold!=null&&gold.Active&&gold.stage>=1?Mathf.Max(1,(int)Math.Round(price*(1d-UpgradeDiscount(gold.stage)),MidpointRounding.AwayFromZero)):price;
    public static int ExtraEnemies=>xp!=null&&xp.Active?ExtraEnemiesForStage(xp.stage):0;
    public static bool RollBoss()=>xp!=null&&xp.Active&&xp.stage==2&&UnityEngine.Random.value<ExtraBossChance;
    public static bool BossPending => gold!=null && gold.pendingBoss>0;
    public static void ConfirmBossSpawn(){
        if(!BossPending)return;
        gold.pendingBoss--;
        gold.SaveProgress();
    }
    void SaveProgress(){
        if(PlayerProgress.Instance!=null)PlayerProgress.Instance.GetComponent<SaveSystem>()?.Save();
    }
    public static void CountGoldCast(ref int casts,ref int queued){
        if(++casts>=CastsPerBoss){casts=0;queued++;}
    }
    public static double ExactReward(double amount,bool money,bool marked){
        var s=Find(money);
        double rate=1d+(money?WaveChest.GoldBonus:0d)+(s!=null&&s.Active?s.Bonus:0)+(marked?(money?MarkedGoldBonus:MarkedXpBonus):0);
        return Math.Max(0d,amount*Math.Round(rate,6));
    }
    public void SetStage(int n){
        stage=n==2&&owned2?2:n==1&&owned1?1:0;
        if(forms!=null&&forms.Length>stage&&forms[stage]!=null){
            hero.readySprite=hero.aimSprite=hero.releaseSprite=forms[stage];
            var sr=GetComponent<SpriteRenderer>();if(sr!=null)sr.sprite=forms[stage];
        }
        ResetCombat();
    }
    bool Battle {
        get {
            var g=GameStateManager.Instance;
            return g!=null&&g.currentState==GameStateManager.GameState.Battle&&(g.waveSpawner==null||g.waveSpawner.IsWaveActive);
        }
    }
    public bool TryUltimate(bool auto){
        if(!Active||stage!=2||!Battle||Time.time<readyAt)return false;
        var castle=global::Castle.BattleCastle;if(castle==null||castle.currentMana<ManaCost)return false;
        var enemies=EnemyRoster.All;
        var cam=Camera.main;int count=0;
        foreach(var e in enemies)if(OnMap(e,cam))count++;
        if(count<(auto?10:1)||!castle.SpendMana(ManaCost))return false;
        KeepAudio.Play(IsGold?"gold":"xp");hero.PlayCastPose();
        readyAt=Time.time+Cooldown;
        if(IsGold)CountGoldCast(ref casts,ref pendingBoss);
        SaveProgress();
        foreach(var e in enemies)if(OnMap(e,cam)){
            if(IsGold)e.goldMarked=true;else e.xpMarked=true;
        }
        foreach(var e in enemies)if(OnMap(e,cam))SupportMarkVisual.Show(e,IsGold);
        return true;
    }
    static bool OnMap(Enemy e,Camera cam){
        if(e==null||e.IsDead)return false;
        if(cam==null)return true;
        var sr=e.GetComponent<SpriteRenderer>();
        var p=cam.WorldToViewportPoint(sr!=null?sr.bounds.center:e.transform.position);
        return p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1&&p.z>=0;
    }
    public void ResetCombat(){readyAt=0;if(bar!=null)bar.gameObject.SetActive(false);}
    void LateUpdate(){RefreshBar();}
    void OnDestroy(){if(bar!=null)Destroy(bar.gameObject);}
    public void RefreshBar(){
        if(!Battle||!Active||stage!=2){if(bar!=null)bar.gameObject.SetActive(false);return;}
        if(bar==null||barFill==null){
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
}
