#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Safe to run outside Play Mode. Uses in-memory data and Resources only.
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
    public static void Verify()
    {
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
