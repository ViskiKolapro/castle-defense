using UnityEngine;

public static class IceMageSetup
{
    public const string Name = "Ледяной маг";
    public const float Damage = 50f, PerLevel = 1f, Interval = 1.2f;
    public const int Price = Hero.MageGold;

    public static void Ensure(HeroSlotManager slots)
    {
        if (slots == null) return;
        var panel = slots.heroPanel;
        if (panel == null)
            foreach (var p in Object.FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if (p.name == "HeroPanel") {panel=p; break;}
        if (panel == null) {Debug.LogError("Ледяной маг — не найдена HeroPanel."); return;}
        Hero h = panel.iceMage;
        if (h == null)
            foreach (var candidate in Object.FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(candidate.IsIceMage) {h=candidate; break;}
        if (h == null)
        {
            Sprite idle = FrostArt.Form(0);
            if (idle == null || FrostArt.Fx(0)==null)
            {
                Debug.LogError("Ледяной маг — не удалось загрузить атласы.\n"+
                    FrostArt.MissingIceAssets()+"\n"+
                    "Выйдите из Play Mode и запустите Tools > Castle Defense > Repair Ice Mage and Support Art. "+
                    "Убедитесь, что в проект скопирована папка Assets/Resources из исправления.");
                return;
            }
            for(int effect=1;effect<6;effect++)FrostArt.Fx(effect);
            var go = new GameObject(Name);
            go.SetActive(false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = idle;
            var bow = slots.bowMaster != null ? slots.bowMaster.GetComponent<SpriteRenderer>() : null;
            sr.sortingOrder = bow != null ? bow.sortingOrder : 21;
            if (bow!=null) {sr.sortingLayerID=bow.sortingLayerID; sr.sharedMaterial=bow.sharedMaterial;}
            h = go.AddComponent<Hero>();
            h.heroName=Name; h.combatType=CombatUnitType.Ranged; h.frostAligned=true;
            h.heroLevel=0; h.maxHeroLevel=Hero.GlobalMaxHeroLevel;
            h.damage=Damage; h.damagePerLevel=PerLevel; h.attackCooldown=Interval;
            h.critChance=.01f; h.critMultiplier=2f;
            h.purchasePrice=Price; h.firstUpgradeCost=20; h.upgradeCostIncrease=10;
            h.isPurchased=false; h.isInstalled=false; h.installedSlot=0;
            h.ultimateUnlocked=true; h.ultimateCooldown=IceBalance.For(0).Cooldown;
            h.readySprite=idle; h.aimSprite=h.releaseSprite=FrostArt.Form(0,true);
            h.drawTime=.16f; h.releaseTime=.065f; h.projectileSpeed=23.5f;
            h.firePoint=new GameObject("FirePoint").transform;
            h.firePoint.SetParent(go.transform,false);
            h.firePoint.localPosition=new Vector3(.50f,.27f,0);
            go.AddComponent<BoxCollider2D>().size = new Vector2(.66f,1f);
            go.AddComponent<HeroClickOpenPanel>().heroPanel=panel;
            go.AddComponent<IceMageCombat>();
            go.SetActive(true);
            h.SetInstalled(false);
        }
        h.damagePerLevel=PerLevel;
        h.damage=Damage+Mathf.Max(0,h.heroLevel)*PerLevel;
        h.frostAligned=true;
        h.critChance=.01f;h.critMultiplier=2f;
        panel.iceMage=h;
        SupportHeroSetup.EnsureInRoster(slots,h);
        SupportHeroSetup.EnsureButton(panel,h);
    }
}
