using System;
using UnityEngine;
using UnityEngine.UI;

// Runtime registration: no scene or prefab overwrites, and runs before SaveSystem.Load.
public static class FireMageSetup
{
    public static void Ensure(HeroSlotManager slots)
    {
        if(slots==null)return;
        HeroPanelController panel=slots.heroPanel;
        if(panel==null)
            foreach(var p in UnityEngine.Object.FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(p.name=="HeroPanel"){panel=p;break;}
        if(panel==null||panel.heroListPanel==null){Debug.LogWarning("Fire Mage: HeroPanel not found.");return;}
        Hero hero=null;
        foreach(var h in UnityEngine.Object.FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(h.IsFireMage){hero=h;break;}
        if(hero==null)
        {
            // Alpha silhouette bounds measured from the delivered unmodified PNGs.
            // Both poses occupy exactly one world unit high, anchored at the same foot/body center.
            Sprite ready=Load("FireMageReady",1333,1180,300,139,1021,1140,635);
            Sprite aim=Load("FireMageAim",1122,1402,98,166,1094,1292,475);
            Sprite shot=Load("FireMageProjectile",1254,1254,145,75,1090,1100,617);
            Sprite meteor=Load("FireMageUltimateProjectile",1024,1536,0,0,1024,1536,512);
            if(ready==null||aim==null||shot==null||meteor==null)
            {
                var missing=new System.Collections.Generic.List<string>();
                if(ready==null)missing.Add("FireMageReady");
                if(aim==null)missing.Add("FireMageAim");
                if(shot==null)missing.Add("FireMageProjectile");
                if(meteor==null)missing.Add("FireMageUltimateProjectile");
                Debug.LogError("Fire Mage: не найдены изображения: "+string.Join(", ",missing)+
                    ". Проверь точные имена PNG и импорт в Assets.");
                return;
            }
            var go=new GameObject("Fire Mage");
            go.SetActive(false);
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=ready;
            var bow=slots.bowMaster;
            var bowBody=bow!=null?bow.GetComponent<SpriteRenderer>():null;
            if(bowBody!=null){sr.sortingLayerID=bowBody.sortingLayerID;sr.sortingOrder=bowBody.sortingOrder;sr.sharedMaterial=bowBody.sharedMaterial;}
            else sr.sortingOrder=21;
            hero=go.AddComponent<Hero>();
            hero.heroName="Fire Mage";hero.combatType=CombatUnitType.Ranged;
            hero.damage=75f;hero.damagePerLevel=20f;hero.attackCooldown=1.5f;
            hero.critChance=.01f;hero.critMultiplier=2f;
            hero.heroLevel=1;hero.maxHeroLevel=Hero.GlobalMaxHeroLevel;hero.firstUpgradeCost=20;hero.upgradeCostIncrease=10;
            hero.purchasePrice=20;hero.isPurchased=false;hero.isInstalled=false;hero.installedSlot=0;
            hero.ultimateUnlocked=true;hero.ultimateCooldown=15f;
            hero.readySprite=ready;hero.aimSprite=aim;hero.releaseSprite=aim;hero.drawTime=.20f;hero.releaseTime=.08f;
            Hero cross=panel.crossbowman;
            hero.projectileSpeed=(ActualSpeed(bow,13.44f)+ActualSpeed(cross,33.6f))*.5f;
            var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(.68f,1f);
            var fire=new GameObject("FirePoint");fire.transform.SetParent(go.transform,false);
            fire.transform.localPosition=new Vector3(.53f,.24f,0);hero.firePoint=fire.transform;
            var combat=go.AddComponent<FireMageCombat>();combat.projectileSprite=shot;combat.meteorSprite=meteor;
            var click=go.AddComponent<HeroClickOpenPanel>();click.heroPanel=panel;
            go.SetActive(true);
        }
        hero.fireMagicReady1=Load("FireMagePyromancerEvolution1Ready",1333,1180,305,135,1020,1139,635);
        hero.fireMagicAim1=Load("FireMagePyromancerEvolution1Aim",1196,1315,100,64,1158,1237,484);
        hero.fireMagicReady2=Load("FireMageAshLordEvolution2Ready",1333,1180,147,137,1056,1142,635);
        hero.fireMagicAim2=Load("FireMageAshLordEvolution2Aim",1247,1261,21,18,1220,1225,575);
        hero.firePhysicalReady1=Load("FireMageFlameReaperEvolution1Ready",1333,1180,230,124,1020,1140,625);
        hero.firePhysicalAim1=Load("FireMageFlameReaperEvolution1Aim",1333,1180,214,123,1230,1141,612);
        hero.firePhysicalReady2=Load("FireMageDragonLordEvolution2Ready",1333,1180,95,46,1128,1155,628);
        hero.firePhysicalAim2=Load("FireMageDragonLordEvolution2Aim",1333,1180,94,46,1270,1155,634);
        var fireCombat=hero.FireMagic;
        if(fireCombat!=null){
            fireCombat.physicalProjectileSprite=Load("FireMagePhysicalProjectile",1254,1254,185,113,1046,1064,615);
            fireCombat.dragonSprite=Load("FireMageDragon",1774,887,7,20,1764,777,886);
            fireCombat.markIconSprite=Load("FireMageMarkIcon",1287,1222,74,6,1149,1201,611);
            fireCombat.dragonFlameSprite=Load("FireMageDragonFlame",1199,1312,29,0,1146,1309,587);
            fireCombat.dragonScorchSprite=Load("FireMageDragonScorch",2172,724,28,21,2140,712,1084);
        }
        if(!hero.FirePhysicalConfigured||fireCombat==null||fireCombat.dragonSprite==null)
            Debug.LogWarning("Fire Mage: проверь PNG левой ветки в Assets/Resources/FireMage.");
        if(!hero.FireEvolutionConfigured)Debug.LogWarning("Fire Mage: не найдены все 4 спрайта магической ветки. Проверь имена PNG.");
        panel.fireMage=hero;
        var all=slots.additionalHeroes??Array.Empty<Hero>();
        if(Array.IndexOf(all,hero)<0){Array.Resize(ref all,all.Length+1);all[all.Length-1]=hero;slots.additionalHeroes=all;}
        var scroll=panel.heroListPanel.GetComponent<ScrollRect>();
        var content=scroll!=null?scroll.content:null;
        if(content==null){Debug.LogWarning("Fire Mage: hero list Content not found.");return;}
        if(content.Find("FireMageListButton")!=null)return;
        var rect=CastleUITheme.Rect(content,"FireMageListButton",new Vector2(0,1),new Vector2(0,1),Vector2.zero,Vector2.zero);
        rect.sizeDelta=new Vector2(400,55);
        var button=CastleUITheme.NewButton(rect,"Fire Mage",()=>panel.SelectHeroFromList(hero));
        var layout=button.gameObject.AddComponent<LayoutElement>();layout.preferredHeight=55;
        rect.SetAsLastSibling();
        LayoutRebuilder.MarkLayoutForRebuild(content);
    }

    static float ActualSpeed(Hero h,float fallback)
    {
        if(h==null)return fallback;
        var projectile=h.projectilePrefab!=null?h.projectilePrefab.GetComponent<Projectile>():null;
        return h.projectileSpeed*(projectile!=null?Mathf.Max(.01f,projectile.flightSpeedMultiplier):1f);
    }

    public static Sprite LoadEvolutionCard(int stage) => Load(stage==1?"FireMagePyromancerEvolution1Card":stage==2?"FireMageAshLordEvolution2Card":stage==3?"FireMageFlameReaperEvolution1Card":"FireMageDragonLordEvolution2Card",2,2,0,0,2,2,1);

    static Sprite Load(string name,int originalW,int originalH,int left,int top,int right,int bottom,int centerX)
    {
        string path="FireMage/"+name;
        var tex=Resources.Load<Texture2D>(path);
        if(tex==null){var source=Resources.Load<Sprite>(path);if(source!=null)tex=source.texture;}
#if UNITY_EDITOR
        // In Play Mode use existing imported assets even if the project stores
        // its art under Assets/Sprites/FireMage rather than Resources.
        if(tex==null)tex=FindEditorTexture(name);
#endif
        if(tex==null)return null;
        float sx=tex.width/(float)originalW,sy=tex.height/(float)originalH;
        var r=new Rect(left*sx,(originalH-bottom)*sy,(right-left)*sx,(bottom-top)*sy);
        var pivot=new Vector2((centerX-left)/(float)(right-left),.5f);
        var sprite=Sprite.Create(tex,r,pivot,r.height,0,SpriteMeshType.FullRect);
        sprite.name=name;return sprite;
    }

#if UNITY_EDITOR
    static string NormalizeName(string value)
    {
        // Accept harmless filename variants such as Fire Mage Ready or Fire_Mage_Ready.
        var result=new System.Text.StringBuilder();
        foreach(char c in value)if(char.IsLetterOrDigit(c))result.Append(char.ToLowerInvariant(c));
        return result.ToString();
    }

    static string FindEditorPath(string name)
    {
        string expected=NormalizeName(name);
        string best=null; int bestScore=-1;
        foreach(string path in UnityEditor.AssetDatabase.GetAllAssetPaths())
        {
            if(!path.StartsWith("Assets/",StringComparison.OrdinalIgnoreCase))continue;
            if(!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))continue;
            string stem=System.IO.Path.GetFileNameWithoutExtension(path);
            if(NormalizeName(stem)!=expected)continue;
            int score=string.Equals(stem,name,StringComparison.Ordinal)?10:0;
            if(path.StartsWith("Assets/Resources/FireMage/",StringComparison.OrdinalIgnoreCase))score+=100;
            else if(NormalizeName(System.IO.Path.GetDirectoryName(path).Replace('\\','/')).Contains("firemage"))score+=20;
            if(score>bestScore||(score==bestScore&&string.CompareOrdinal(path,best)<0))
            {best=path;bestScore=score;}
        }
        return best;
    }

    static Texture2D FindEditorTexture(string name)
    {
        string location=FindEditorPath(name);
        if(string.IsNullOrEmpty(location))return null;
        var texture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(location);
        if(texture==null)
        {
            foreach(var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(location))
            {
                if(asset is Texture2D t){texture=t;break;}
                if(asset is Sprite sprite&&sprite.texture!=null)texture=sprite.texture;
            }
        }
        if(texture!=null)Debug.Log("Fire Mage: "+name+" → "+location);
        else Debug.LogWarning("Fire Mage: найден файл, но Unity не импортировал его как текстуру: "+location);
        return texture;
    }

    // Optional for a standalone build: create canonical Resources copies without
    // touching the original sprite folder or overwriting any existing texture.
    [UnityEditor.MenuItem("Tools/Castle Defense/Prepare Fire Mage Resources")]
    public static void PrepareBuildResources()
    {
        if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
        {UnityEditor.EditorUtility.DisplayDialog("Fire Mage","Выйди из Play Mode.","OK");return;}
        string folder="Assets/Resources/FireMage";
        string[] names={"FireMageReady","FireMageAim","FireMageProjectile","FireMageUltimateProjectile","FireMagePyromancerEvolution1Ready","FireMagePyromancerEvolution1Aim","FireMageAshLordEvolution2Ready","FireMageAshLordEvolution2Aim","FireMagePyromancerEvolution1Card","FireMageAshLordEvolution2Card","FireMageFlameReaperEvolution1Ready","FireMageFlameReaperEvolution1Aim","FireMageDragonLordEvolution2Ready","FireMageDragonLordEvolution2Aim","FireMagePhysicalProjectile","FireMageDragon","FireMageFlameReaperEvolution1Card","FireMageDragonLordEvolution2Card","FireMageMarkIcon","FireMageDragonFlame","FireMageDragonScorch"};
        var paths=new string[names.Length];
        var missing=new System.Collections.Generic.List<string>();
        for(int i=0;i<names.Length;i++)
        {
            paths[i]=FindEditorPath(names[i]);
            if(string.IsNullOrEmpty(paths[i]))missing.Add(names[i]+".png");
        }
        if(missing.Count>0)
        {UnityEditor.EditorUtility.DisplayDialog("Fire Mage","Не найдены: "+string.Join(", ",missing),"OK");return;}
        if(!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources"))
            UnityEditor.AssetDatabase.CreateFolder("Assets","Resources");
        if(!UnityEditor.AssetDatabase.IsValidFolder(folder))
            UnityEditor.AssetDatabase.CreateFolder("Assets/Resources","FireMage");
        var failed=new System.Collections.Generic.List<string>();
        for(int i=0;i<names.Length;i++)
        {
            string destination=folder+"/"+names[i]+".png";
            if(UnityEditor.AssetDatabase.LoadMainAssetAtPath(destination)!=null)continue;
            // An existing nested Resources folder with the same load key is
            // already sufficient; never introduce duplicate resource keys.
            if(paths[i].EndsWith("/Resources/FireMage/"+names[i]+".png",StringComparison.Ordinal))continue;
            if(!UnityEditor.AssetDatabase.CopyAsset(paths[i],destination))failed.Add(names[i]);
        }
        UnityEditor.AssetDatabase.SaveAssets();
        UnityEditor.AssetDatabase.Refresh();
        UnityEditor.EditorUtility.DisplayDialog("Fire Mage",failed.Count==0?
            "Изображения готовы для Resources. Исходные спрайты не изменены.":
            "Не удалось скопировать: "+string.Join(", ",failed),"OK");
    }
#endif

}
