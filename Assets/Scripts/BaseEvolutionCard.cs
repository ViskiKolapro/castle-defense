using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class BaseEvolutionCard
{
    const string CardName="BaseEvolutionCard";
    static RectTransform R(Transform parent,string name,float x,float y,float w,float h)
        => CastleUITheme.Rect(parent,name,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
    static TMP_Text T(Transform parent,string name,float x,float y,float w,float h,string text,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
        => CastleUITheme.Label(R(parent,name,x,y,w,h),name,text,size,color,align);
    public static void Attach(GameObject tree,Hero hero,string nodeName,Action refresh)
    {
        if(tree==null||hero==null)return;
        foreach(var t in tree.GetComponentsInChildren<Transform>(true))
        {
            if(t.name!=nodeName)continue;
            var img=t.GetComponent<Image>();
            if(img==null)return;
            img.raycastTarget=true;
            var btn=t.GetComponent<Button>();if(btn==null)btn=t.gameObject.AddComponent<Button>();
            if(btn==null)return;
            btn.targetGraphic=img;btn.transition=Selectable.Transition.None;btn.interactable=true;
            btn.onClick=new Button.ButtonClickedEvent();
            btn.onClick.AddListener(()=>Open(tree,hero,refresh));
            if(t.GetComponent<SimplePressScale>()==null)t.gameObject.AddComponent<SimplePressScale>();
            return;
        }
    }
    public static void Hide(GameObject tree)
    {
        if(tree==null)return;
        KeepFinish.Tree(tree);
        var card=tree.transform.Find(CardName);if(card!=null)card.gameObject.SetActive(false);
    }
    static int Active(Hero h)
        => h.IsBeast?h.Pack.Stage:h.IsShadeCaster?h.ShadeCaster.Stage:h.IsNecro?h.Necro.Stage:h.IsVoid?h.VoidUnit.Stage:h.IsStorm?h.Storm.Stage:h.IsIceMage&&h.Ice!=null?h.Ice.Stage:h.IsSupport&&h.Support!=null?h.Support.stage:h.IsFireMage?h.fireActiveEvolution:h.IsCrossbowman?h.crossbowActiveEvolution:h.heroName=="Victoria"?h.victoriaActiveEvolution:h.activeEvolution;
    static void EquipBase(Hero h)
    {
        KeepAudio.Play("robe");
        if(h.IsBeast)h.Pack.Restore(h.Pack.Mask,0);else if(h.IsShadeCaster)h.ShadeCaster.Restore(h.ShadeCaster.Mask,0);else if(h.IsNecro)h.Necro.Restore(h.Necro.Mask,0);else if(h.IsVoid)h.VoidUnit.Restore(h.VoidUnit.Mask,0);
        else if(h.IsStorm)h.Storm.Restore(h.Storm.Mask,0);
        else if(h.IsIceMage&&h.Ice!=null)h.Ice.Equip(0);
        else if(h.IsSupport&&h.Support!=null)h.Support.SetStage(0);
        else if(h.IsFireMage)h.SetFireActiveEvolution(0);
        else if(h.IsCrossbowman)h.SetCrossbowActiveEvolution(0);
        else if(h.heroName=="Victoria")h.SetVictoriaActiveEvolution(0);
        else h.SetActiveEvolution(0);
        var save=UnityEngine.Object.FindAnyObjectByType<SaveSystem>();if(save!=null)save.Save();
    }
    public static void Open(GameObject tree,Hero hero,Action refresh)
    {
        if(tree==null||hero==null)return;
        if(GameStateManager.Instance!=null&&GameStateManager.Instance.currentState!=GameStateManager.GameState.Menu)return;
        var old=tree.transform.Find(CardName);
        if(old!=null)
        {
            old.gameObject.SetActive(false);
            old.SetParent(null,false);
            UnityEngine.Object.Destroy(old.gameObject);
        }
        var overlay=R(tree.transform,CardName,0,0,1,1);
        CastleUITheme.ImageAt(overlay,new Color(.015f,.025f,.035f,.96f),null,true);
        overlay.SetAsLastSibling();
        var frame=R(overlay,"Frame",.08f,.05f,.84f,.90f);
        CastleUITheme.ImageAt(frame,Color.white,CastleUITheme.Frame(),true);
        KeepFinish.Panel(frame);
        T(frame,"FormName",.055f,.83f,.43f,.09f,"Базовая форма",22,CastleUITheme.Ivory);
        T(frame,"Name",.055f,.70f,.43f,.13f,Hero.EnglishName(hero.heroName),32,CastleUITheme.Gold);
        CastleUITheme.NewButton(R(frame,"CloseButton",.86f,.85f,.10f,.10f),"×",()=>Hide(tree)).gameObject.AddComponent<SimplePressScale>();
        var portrait=CastleUITheme.ImageAt(R(frame,"Portrait",.055f,.13f,.43f,.56f),Color.white,hero.IsBeast?BeastArt.Portrait(0):hero.IsShadeCaster?UmbraArt.Form(0,false):hero.IsNecro?GraveArt.Form(0,false):hero.IsVoid||hero.IsStorm?RiftArt.Portrait(hero.IsVoid,0):UIPortraitTrim.Visible(hero.BaseReady));
        portrait.preserveAspect=true;portrait.type=Image.Type.Simple;
        float levelOneDamage=Mathf.Max(0,hero.damage-(hero.heroLevel)*hero.damagePerLevel);
        float interval=hero.heroName=="Bow Master"?1f:hero.attackCooldown;
        string[] names={"Урон на 0 ур.","Текущий урон","Интервал атаки","Урон за уровень"};
        string[] values={levelOneDamage.ToString("0.##"),hero.damage.ToString("0.##"),interval.ToString("0.##")+" с","+"+hero.damagePerLevel.ToString("0.##")};
        if(hero.IsCrossbowman){
            values[0]="10";
            values[1]=(10+Mathf.Max(0,hero.heroLevel)).ToString();
        }
        if(hero.IsSupport&&hero.Support!=null){
            bool gold=hero.Support.IsGold;float baseBonus=(gold?SupportHero.GoldBaseBonus:SupportHero.XpBaseBonus)*100f;
            names=new[]{gold?"Бонус золота (0 ур.)":"Бонус опыта (0 ур.)","Текущий базовый бонус","Прирост за уровень"};
            values=new[]{"+"+baseBonus.ToString("0.##")+"%","+"+(hero.Support.BonusForStage(0)*100f).ToString("0.##")+"%","+"+(SupportHero.BonusPerLevel*100f).ToString("0.##")+" п.п."};
        }
        if(hero.IsBeast){
            names=new[]{"Спутник","Урон лапой","Интервал","Время жизни"};
            values=new[]{"Медведь",hero.Pack.Power(0).ToString(),"1 с","Вся волна"};
        }else if(hero.IsShadeCaster){
            names=new[]{"Крик за 0,25 с","Длительность","Дальность крика","Поглощение","Интервал"};
            values=new[]{ShadowMage.CryPercent(0).ToString("0.##").Replace('.',',')+"% ХП","5 с","80%","1 цель",ShadowMage.CapturePeriod(0)+" с"};
        }else if(hero.IsNecro){
            names=new[]{"ХП мечника","Урон мечника","Интервал атаки","Мечников за раз","Жизнь скелета"};
            values=new[]{hero.Necro.Health(false).ToString(),hero.Necro.Damage(false).ToString(),Necromancer.Interval.ToString("0.##").Replace('.',',')+" с",Necromancer.PassiveCount.ToString(),"7 с"};
        }else if(hero.IsVoid){
            names=new[]{"ХП копии","Урон копии","Жизнь копии","Притяжение"};
            values=new[]{hero.VoidUnit.BaseHP.ToString("0"),hero.VoidUnit.BasePower.ToString("0"),VoidSummoner.Lifetime+" с","3 с"};
        }
        if(hero.IsFireMage){
            float meteor=hero.FireMagic?hero.FireMagic.UltimateDamageFor(0):FireMageCombat.MeteorBase+hero.heroLevel;
            names=new[]{names[0],names[1],names[2],names[3],"Метеорит"};
            values=new[]{values[0],values[1],values[2],values[3],meteor.ToString("0.##")};
        }
        if(hero.IsStorm){names[3]="Разряд";values[3]=hero.Storm.Damage(0).ToString("0");}
        if(hero.IsIceMage){
            names=new[]{"Базовый урон","Текущий урон","Интервал атаки","Урон за уровень","Урон ульты"};
            values=new[]{IceMageSetup.Damage.ToString("0.##"),hero.damage.ToString("0.##"),interval.ToString("0.##")+" с",
                "+"+hero.damagePerLevel.ToString("0.##"),hero.Ice.DamageFor(0).ToString("0.##")};
        }
        for(int i=0;i<names.Length;i++)
        {
            var row=R(frame,"Stat"+i,.51f,names.Length==5 ? .725f-i*.092f:.69f-i*.125f,.45f,names.Length==5 ? .084f:.105f);
            CastleUITheme.ImageAt(row,i%2==0?new Color(.12f,.16f,.20f):new Color(.085f,.12f,.16f));
            T(row,"Label",.025f,.05f,.63f,.90f,names[i],19,CastleUITheme.Ivory,TextAlignmentOptions.Left);
            T(row,"Value",.65f,.05f,.32f,.90f,values[i],22,CastleUITheme.Gold,TextAlignmentOptions.Right);
        }
        bool equipped=Active(hero)==0;
        var status=T(frame,"Status",.51f,.14f,.46f,.10f,equipped?"Установлена":"Снимет активную эволюцию",17,equipped?CastleUITheme.Green:CastleUITheme.Gold);
        Button equip=null;
        equip=CastleUITheme.NewButton(R(frame,"EquipButton",.52f,.035f,.44f,.105f),equipped?"НАДЕТО":"НАДЕТЬ",()=>
        {
            EquipBase(hero);refresh?.Invoke();
            status.text="Установлена";status.color=CastleUITheme.Green;
            var text=equip.GetComponentInChildren<TMP_Text>(true);if(text!=null)text.text="НАДЕТО";
            equip.interactable=false;
            overlay.SetAsLastSibling();
        });
        equip.interactable=!equipped;
    }
}
