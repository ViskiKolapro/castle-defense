#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class IceMageChecks
{
    static void Check(bool ok,string details)
    {
        if(!ok)throw new InvalidOperationException("Castle Defense / Ice Mage — "+details);
    }
    static void CheckSprite(Sprite s,string label)
    {
        Check(s!=null&&s.texture!=null&&s.rect.width>0&&s.rect.height>0&&s.vertices.Length>=4,label);
    }
    [MenuItem("Tools/Castle Defense/Check Ice Mage and Bosses")]
    public static void Run()
    {
        try {
            Verify();
            const string message="OK · 5 форм, 4 эволюции, 6 эффектов, 4 фона поддержки, баланс, сохранение и счётчик Казначея.";
            Debug.Log(message);
            EditorUtility.DisplayDialog("Castle Defense",message,"OK");
        } catch(Exception ex) {
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("Castle Defense",ex.Message,"OK");
        }
    }
    [MenuItem("Tools/Castle Defense/Check Test47")]
    static void CheckRelease47()
    {
        Check(ShadowMage.Cap==100 && ShadowMage.Gold==7500,"Тень");
        for(int form=0;form<=2;form++){
            Check(ShadowMage.CapturePeriod(form)==(form==0?10:15),"Поглощение");
            Check(ShadowMage.ManaAt(form,0)==100+50*form,"Мана крика");
            Check(ShadowMage.CryPercent(form)*20==10+5*form,"Крик души");
            if(form>0){
                Check(Mathf.Approximately(ShadowMage.Strength(form,form*10),form==1?.5f:1.1f),"Сила теней");
                Check(Mathf.Approximately(ShadowMage.Strength(form,100),1.5f),"Предел теней");
            }
        }
        Check(Mathf.Approximately(Necromancer.UndeadHit(100f,true),120f),"Уязвимость нежити");
        Check(Necromancer.PassiveCount==3 && Necromancer.Cooldown==25f,"Мёртвая армия");
        Check(BeastMaster.HawkBounces==2 && Mathf.Approximately(BeastMaster.HawkRetention,.3f),"Ястреб");
        for(int rank=0;rank<=300;rank++){
            Check(Necromancer.HealthAt(true,rank)==40f+.5f*rank && Necromancer.HealthAt(false,rank)==50+rank,"ХП скелетов");
            Check(Necromancer.DamageAt(true,rank)==80+rank && Necromancer.DamageAt(false,rank)==25+rank,"Урон скелетов");
            Check(BeastMaster.PowerAt(0,rank)==75+rank && BeastMaster.PowerAt(1,rank)==25+rank && BeastMaster.PowerAt(2,rank)==75+rank,"Звери");
        }
        var shockShader=Resources.Load<Shader>("ForestKeep/OrcShockSkin");
        Check(shockShader && shockShader.isSupported,"Шейдер шока");
        CheckSprite(StormMage.Art(0),"Базовый электрический маг");
        for(int level=0;level<=300;level++){
            int damage=0;
            for(int hit=1;hit<=StormMage.FieldTicks;hit++){
                int amount=StormMage.SpellAt(3,level,hit);
                Check(amount==9+level+hit,"Поле, удар "+hit);
                damage+=amount;
            }
            Check(damage==145+10*level,"Сумма поля "+level);
        }
        for(int speed=1;speed<=3;speed++){
            int hits=0;
            for(int frame=0;frame<=660;frame++){
                float elapsed=frame*speed/60f;
                int due=StormMage.FieldTicksDue(elapsed);
                Check(due==Mathf.Min(10,frame*speed/60),"Время поля");
                while(hits<due)hits++;
            }
            Check(hits==10,"Число ударов");
        }
        Debug.Log("Test47 · Параметры призывов, крик, поле и шок проверены.");
    }

    public static void Verify()
    {
        for(int rank=0;rank<=300;rank++){
            int sum=0;
            for(int tick=1;tick<=10;tick++)sum+=StormMage.SpellAt(3,rank,tick);
            Check(sum==145+10*rank,"Поле, уровень "+rank);
            Check(StormMage.ManaAt(2,rank)==0 && StormMage.ManaAt(3,rank)==250+rank &&
                  StormMage.ManaAt(0,rank)==50+rank && StormMage.ManaAt(1,rank)==75+rank,"Мана молний");
            Check(StormMage.SpellAt(0,rank)==75+rank && StormMage.SpellAt(1,rank)==100+rank &&
                  StormMage.SpellAt(2,rank)==150+rank,"Грозовой разряд");
        }
        for(int bossWave=10;bossWave<=320;bossWave+=5){
            float previousHit=15f*(1f+.11f*((bossWave-10)/10));
            Check(Mathf.Approximately(Enemy.BossAttackAt(bossWave),2*previousHit),"Атака босса "+bossWave);
        }
        Check(ThunderCombat.ManaFor(3)==25 && ThunderCombat.ManaFor(4)==150,"Мана арбалетчика");
        for(int fireLevel=0;fireLevel<=300;fireLevel++){
            float meteor=FireMageCombat.MeteorBase+fireLevel;
            for(int branch=0;branch<=4;branch++){
                int cost=branch==0?100:branch%2==1?125:175;
                Check(FireMageCombat.ManaAt(branch,fireLevel)==cost+fireLevel,"Мана огня");
            }
            Check(FireMageCombat.SpellHit(0,meteor)==meteor &&
                FireMageCombat.SpellHit(3,meteor)==125+fireLevel &&
                FireMageCombat.SpellHit(4,meteor)==175+fireLevel &&
                FireMageCombat.SpellHit(1,meteor)==150+fireLevel &&
                FireMageCombat.SpellHit(2,meteor)==175+fireLevel,"Огонь "+fireLevel);
        }
        Check(VoidSummoner.Cooldown==20f,"Перезарядка разлома");
        for(int lv=1;lv<=300;lv++){
            Check(HeroSlotManager.SlotsFor(1,lv)==1 && HeroSlotManager.SlotsFor(2,lv)==2,"Ранние слоты");
            int expectedSlots=3;
            for(int threshold=4;threshold<=20;threshold+=2)if(lv>=threshold)expectedSlots++;
            Check(HeroSlotManager.SlotsFor(3,lv)==expectedSlots,"Слоты замка "+lv);
        }
        Check(StormMage.Jumps(1)==3 && StormMage.Jumps(2)==5,"Отскоки");
        Check(VoidSummoner.Conversion(1,10000)==50 && VoidSummoner.Conversion(0,10000)==0 &&
              VoidSummoner.Conversion(2,10000)==0,"Разлом");
        Check(SupportHero.UpgradeDiscount(2)==.02 && SupportHero.UpgradeDiscount(1)==.01 &&
              Mathf.Approximately(SupportHero.BonusPerLevel*31,.05f),"Саппорты");
        for(int i=0;i<5;i++)
        {
            CheckSprite(FrostArt.Form(i),"Портрет "+i);
            CheckSprite(FrostArt.Form(i,true),"Атака "+i);
            if(i>0)CheckSprite(FrostArt.Card(i),"Эволюция "+i);
            if(i==1||i==2){
                foreach(bool gold in new[]{true,false})
                {
                    string key=FrostArt.SupportKey(gold,i);
                    var card=FrostArt.SupportCard(gold,i);
                    CheckSprite(card,key);
                    var tex=FrostArt.LoadResourceTexture(key);
                    Check(tex!=null&&card.texture==tex&&card.rect.width==tex.width&&card.rect.height==tex.height,
                        "Фон должен занимать всю карточку: "+key);
                }
            }
            var b=IceBalance.For(i);
            Check(b.Cooldown>0&&b.Mana>0&&b.Shots>=1&&b.Freeze>0,"Баланс "+i);
            Check(Mathf.Approximately(b.SpellDamage(300,100)-b.SpellDamage(300),100),"Бонусы артефактов "+i);
            Check(b.WhiteDamage(300)>=b.WhiteDamage(1),"Рост урона "+i);
        }
        var archers=new CityArcherSquad();
        long squadTotal=0,castleTotal=0;
        for(int level=0;level<300;level++){
            squadTotal+=archers.PriceAt(level);
            if(level>0)castleTotal+=Castle.GetUpgradeCost(level);
        }
        Check(castleTotal==2*squadTotal,"Стоимость замка");
        Check(IceMageSetup.Damage==50f&&IceMageSetup.PerLevel==1f&&IceBalance.For(0).Mana==50,"Базовая форма");
        for(int form=0;form<=4;form++){
            var stats=IceBalance.For(form);
            int basis=form==1?100:form==2?150:form==3?100:form==4?125:75;
            float step=1f;
            for(int rank=0;rank<=300;rank++){
                Check(stats.SpellDamage(rank)==basis+rank*step,"Урон ульты");
                int expected=(form==0?50:form==1||form==3?100:150)+rank;
                Check(stats.ManaAt(rank)==expected,"Стоимость маны");
            }
            if(form>=3)Check(stats.AttackBonus==1.5f&&stats.SpeedBonus==1.5f&&
                Mathf.Approximately(stats.Radius.x,IceBalance.For(0).Radius.x*1.5f),"Левая ветка");
        }
        Check(IceBalance.For(3).Freeze==2,"Ледяной охотник");
        Check(IceBalance.For(4).Freeze==3&&IceBalance.For(4).Cooldown==6,"Владыка мерзлоты");
        for(int i=0;i<6;i++)CheckSprite(FrostArt.Fx(i),"Эффект "+i);
        Check(!IceBalance.CanBuy(0,2)&&!IceBalance.CanBuy(0,4),"Порядок покупки");
        Check(IceBalance.CanBuy(1,2)&&IceBalance.CanBuy(4,4)&&!IceBalance.CanBuy(1,4),"Ветки эволюций");
        for(int n=0;n<16;n++)
        {
            int mask=IceBalance.ValidMask(n);
            Check(IceBalance.ValidMask(mask)==mask,"Маска покупок");
            Check((mask&n)==n&&IceBalance.Owns(mask,0),"Покупки и сброс до базы");
        }
        var p=new List<Vector2>{new Vector2(2,-2.7f),new Vector2(8,-.1f),new Vector2(6,.9f)};
        float at=IceMageCombat.BestLane(p,new Rect(1,-3,9,4),.85f);
        Check(Mathf.Abs(at-p[0].y)>.85f&&Mathf.Abs(at-p[1].y)<=.85f&&Mathf.Abs(at-p[2].y)<=.85f,"Выбор полосы");
        Check(IceMageCombat.Inside(Vector2.zero,Vector2.zero,IceBalance.SplashRadius),"Центр сплэша");
        Check(!IceMageCombat.Inside(Vector2.one,Vector2.zero,IceBalance.SplashRadius),"Граница сплэша");
        var old=JsonUtility.FromJson<SaveSystem.HeroSave>("{\"heroName\":\"Fire Mage\",\"heroLevel\":85,\"fireActiveEvolution\":4}");
        Check(old.heroLevel==85&&old.fireActiveEvolution==4&&old.iceOwnedMask==0,"Чтение сохранения Alpha 0.1.3");
        var save=new SaveSystem.HeroSave{heroName=IceMageSetup.Name,iceStage=4,iceOwnedMask=15,installedSlot=5,heroLevel=117,isInstalled=true,isPurchased=true};
        var copy=JsonUtility.FromJson<SaveSystem.HeroSave>(JsonUtility.ToJson(save));
        Check(copy.iceOwnedMask==15&&copy.iceStage==4&&copy.installedSlot==5&&copy.heroLevel==117&&copy.isPurchased&&copy.isInstalled,"Сохранение мага");
        var money=new SaveSystem.HeroSave{heroName="Treasurer"};
        for(int i=1;i<=SupportHero.CastsPerBoss*2;i++)
        {
            SupportHero.CountGoldCast(ref money.supportCasts,ref money.supportPendingBoss);
            money=JsonUtility.FromJson<SaveSystem.HeroSave>(JsonUtility.ToJson(money));
            Check(money.supportCasts==i%SupportHero.CastsPerBoss&&money.supportPendingBoss==i/SupportHero.CastsPerBoss,"Счётчик Казначея");
        }
    }
}
#endif
