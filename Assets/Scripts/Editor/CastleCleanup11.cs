#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// This list belongs to CastleReview_20261225_023835. Files outside it are never moved.
public static class CastleCleanup11
{
    const string Menu="Tools/Castle Defense/Forest Keep/";
    const string Mage="Assets/Sprites/Heroes/FireMage/";
    const string Keep="Assets/Resources/FireMage/";
    static string Project=>Directory.GetParent(Application.dataPath).FullName;
    static string Backup=>Project+"_Test11_Archive";
    sealed class Item
    {
        internal string path,guid,hash;
        internal long size;
        internal Item(string path,string guid,string hash,long size)
        {this.path=path;this.guid=guid;this.hash=hash;this.size=size;}
    }
    static readonly Item[] list={
        new Item("Assets/Sprites/Heroes/FireMage/FireMageDragonScorch.png","0823b00bc87b5df468a093d88c8cd9db","181FCCE0A4BB10CF20509FD0D1842B046A126E754E502CD4234973664E101BCC",2798021L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageAshLordEvolution2Card.png","e10e77aafb9cb1e458103ca11da26cee","2BFD5ECAF78A64057515ADF3D1D3B4CA55D0FA9BAEE42D4517278B73CAF6840D",2253239L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageDragonLordEvolution2Card.png","92237ca14ce24a64387558b0753bf0e8","CEA4776E35B9AE2C19C0722D1EEB01F6AA5DB3BABFBDBE95604B0790EE2333BA",2187017L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageFlameReaperEvolution1Card.png","6c5a9a58b42ace149b10b1296ea9a47a","64BC362FFF2A8F33183881ADB37F99F5F066FECFE80B3139956C0E074D8BD7C3",2157167L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMagePyromancerEvolution1Card.png","c25dcae4b9f6fac4382ab085c6da105e","AF9ADDBA88093CA275EFC19C4CEBDA451CE082380DF76AB0FC91AFB0B0D73764",2112859L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageAshLordEvolution2Aim.png","1a22aae254f93ad44bfc076071b2e293","38A373255A4DB3FE53348D0108D00306FE81616A30C61BFA049CF88F60EAFC98",1652027L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageDragonLordEvolution2Aim.png","0ea5dca222796a046b8aa1b0a36a1ea9","ABE6ACEF12EAC0CADFC087BE130793AC7B8AE9A763585A1C59BA53C02C0B487F",1620628L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageDragonFlame.png","7acf6ac8545b46e4db25609061b3aaa0","4344D6188FA5B1A7FED3DCD7EE288E674DD0BCCBFDD8264C1DC5BDC85DF6B7FB",1612400L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageUltimateProjectile.png","9a0c0b87900b4853b48271f4d805a625","7C9C9D3DE0788A38295E2EF4E90FCB4E04F2BFEE2D9EC56679A3223355234CCC",1590681L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageDragonLordEvolution2Ready.png","92fa3035bb635e64795e28ee4194e13c","F799949D2EBCE7E30EE06BE9A548DE4253BB2395392A4CA1EF101781AEA87672",1545750L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageDragon.png","6c83dc56cab1e73458cb10362fcb46af","D8A713099314A3796AB6705B50895D1E108CDBDB155036A15179B73E7A2625A2",1540905L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMagePyromancerEvolution1Aim.png","33a9d9d44e5222b458bd6d62d3c0ad0b","0F0D318D81B9A58C0B3587313055CB266FC709B5915F21A73211E9C633968E22",1314815L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageAshLordEvolution2Ready.png","f7502fc66e163be4387046f9096ba7dc","6F7C078D0DD09E8096A2A5BE740704C0EFA04E31D310A6FDB22D0A8B4CC09C43",1240302L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageMarkIcon.png","7e3dcb3710ddd6044b7bd8e91d45cd82","A40A242877AB0554F46783E7F3E75890BA5ABE0856E1CA512D9F3CFC2928F878",1161827L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageFlameReaperEvolution1Aim.png","1ba4ccc602696be4ba3722338ad56687","E9BD6FE6804AA2D6E062812AAFEF80E662AB12769419F2B6A1F2034A04E7E3A1",1110092L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageFlameReaperEvolution1Ready.png","f751c424c8185e442836d6bd7dd89f0e","BDC9FE2EA9742E08D586BE9B6AD492AA9EFB926A8EFA3E93F0E0D8DECC5FA9B2",1077104L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMagePhysicalProjectile.png","85b7d8fee904d144689f69da1ba5ac3b","07D4B219D0B86D5A375A246135DBC24D7709C220CEB233DE203D36456CAC1341",1056638L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageAim.png","284a176745ec4af6bf25b2ef3760d8fe","EDC6DEB3C2A88DA324467B639A57767CFB3F712E92B37BB120626BAFA3939C50",1029475L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMagePyromancerEvolution1Ready.png","839802d62218fb4459fa1faf2e8a9da2","5DA48DF24D7F2E689CFF7D0B645243A6AA82A85E938389E3AEC39C525CCAEBEF",968399L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageProjectile.png","36d4a01a26a845a1966ffef29f27eb73","A80760F98AE0BD1C434C8310C7E403050B61A71AB94BBCAF4EF2F181C0E20374",892060L),
        new Item("Assets/Sprites/Heroes/FireMage/FireMageReady.png","a41f047b3bec4be3a790bc4308553cb0","70F2DE804A32410D35348FDD20B0725FAAE0011D23365C3698BF0317930664D7",815076L),
        new Item("Assets/Scenes/BattleScene.zip","75cd73a6009e6c2498ca2e5b1c010773","218D5BC369A2C817FB880425776941112CE34C30D1E4F916DBB1A6B6D6D0D8B5",126424L),
        new Item("Assets/Prefabs/Arrow.zip","110f1370091d00b4283802f597e509dc","BD4D96F74F56F2BD089469B53F342E260FA1E9EDA59025CEBDED625332CA4773",21672L),
    };
    [MenuItem(Menu+"23 - Archive verified copies")]
    static void Archive()=>Run(false);
    [MenuItem(Menu+"24 - Restore archived copies")]
    static void Restore()=>Run(true);
    static string Digest(string file)
    {
        using(var sha=SHA256.Create())
        using(var stream=File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    static bool Identical(string path,Item entry)
    {
        return File.Exists(path)&&new FileInfo(path).Length==entry.size&&Digest(path)==entry.hash;
    }
    static string Check(Item entry,bool restore)
    {
        var path=entry.path;
        var original=Path.Combine(Project,path);
        var saved=Path.Combine(Backup,path);
        var from=restore?saved:original;
        var to=restore?original:saved;
        if(!File.Exists(from)&&!File.Exists(from+".meta"))return "отсутствует";
        if(File.Exists(to)||File.Exists(to+".meta"))return "место назначения занято";
        if(!Identical(from,entry))return "содержимое изменилось";
        if(!File.Exists(from+".meta")||!File.ReadAllText(from+".meta").Contains("guid: "+entry.guid))
            return "другой GUID или отсутствует .meta";
        if(restore)
        {
            string current=AssetDatabase.GUIDToAssetPath(entry.guid);
            if(!String.IsNullOrEmpty(current)&&current!=path)return "GUID уже используется";
            return null;
        }
        if(AssetDatabase.AssetPathToGUID(path)!=entry.guid)return "изменился GUID";
        var importer=AssetImporter.GetAtPath(path);
        if(importer&&!String.IsNullOrEmpty(importer.assetBundleName))return "AssetBundle";
        if(path.StartsWith(Mage,StringComparison.Ordinal))
        {
            var stem=Path.GetFileNameWithoutExtension(path);
            var keep=Keep+stem+".png";
            if(!Identical(Path.Combine(Project,keep),entry))return "нет идентичного PNG в Resources";
            var tex=Resources.Load<Texture2D>("FireMage/"+stem);
            if(!tex||AssetDatabase.GetAssetPath(tex)!=keep)return "не загрузился ожидаемый ресурс";
        }
        return null;
    }
    static void Run(bool restore)
    {
        try
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Останови Play и дождись окончания компиляции и сборки.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Сначала сохрани изменения сцен.");
            if(!restore&&(!File.Exists("Assets/Scenes/BattleScene.unity")||!File.Exists("Assets/Prefabs/Arrow.prefab")))
                throw new InvalidOperationException("В проекте нет рабочей сцены или префаба Arrow.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var blocked=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var targets=new Dictionary<string,Item>(StringComparer.OrdinalIgnoreCase);
            foreach(var entry in list)
            {
                string reason=Check(entry,restore);
                if(reason!=null)blocked[entry.path]=reason;
                else targets.Add(entry.path,entry);
            }
            if(!restore&&targets.Count>0)
            {
                foreach(var path in AssetDatabase.GetAllAssetPaths())
                {
                    if(!path.StartsWith("Assets/",StringComparison.Ordinal)||!File.Exists(path))continue;
                    foreach(var dep in AssetDatabase.GetDependencies(path,false))
                        if(dep!=path&&targets.ContainsKey(dep))blocked[dep]="есть ссылка из "+path;
                    if(path.EndsWith(".cs",StringComparison.OrdinalIgnoreCase)&&!path.EndsWith("/CastleCleanup11.cs",StringComparison.Ordinal))
                    {
                        string code=File.ReadAllText(path).Replace('\\','/');
                        foreach(var entry in targets.Values)
                            if(code.Contains(entry.path.Substring(7))||(entry.path.StartsWith(Mage,StringComparison.Ordinal)&&code.Contains(Mage.Substring(7))))
                                blocked[entry.path]="в коде указан путь, проверь "+path;
                    }
                }
                foreach(string file in Directory.EnumerateFiles("ProjectSettings","*.asset"))
                {
                    string text=File.ReadAllText(file);
                    foreach(var entry in targets.Values)
                        if(text.Contains(entry.guid))blocked[entry.path]="есть ссылка из "+file;
                }
            }
            var ready=new List<Item>();
            long bytes=0;int png=0;
            foreach(var entry in list)
            {
                if(blocked.TryGetValue(entry.path,out string reason))
                {Debug.Log("Пропуск · "+entry.path+" · "+reason);continue;}
                ready.Add(entry);bytes+=entry.size;
                if(entry.path.EndsWith(".png",StringComparison.Ordinal))png++;
            }
            if(ready.Count==0)
            {EditorUtility.DisplayDialog("Castle Defense","Нет подходящих файлов. Подробности в Console.","OK");return;}
            string action=restore?"Вернуть в Assets":"Вынести из Assets";
            string message=$"{action} вместе с .meta\n\nPNG мага огня   {png} из 21\nZIP   {ready.Count-png} из 2\nВсего   {bytes/1048576d:F2} МБ\n\nПапка архива\n{Backup}\n\nФайлы в Resources, префабы и сцены останутся на месте.";
            if(!EditorUtility.DisplayDialog("Castle Defense",message,action,"Отмена"))return;
            foreach(var entry in ready)
                if(Check(entry,restore)!=null)throw new IOException("Файл изменился. Операция отменена. "+entry.path);
            MovePairs(ready,restore);
            string done=$"Обработано {ready.Count} из 23. Пропущено {blocked.Count}.\n{Backup}";
            Debug.Log(done);
            EditorUtility.DisplayDialog("Castle Defense",done,"OK");
        }
        catch(Exception e)
        {
            Debug.LogException(e);
            EditorUtility.DisplayDialog("Castle Defense",e.Message+"\nСверь Assets и архив.\n"+Backup,"OK");
        }
    }
    static void MovePairs(List<Item> ready,bool restore)
    {
        string source=restore?Backup:Project,target=restore?Project:Backup;
        var moved=new List<string>(ready.Count*2);
        var suffixes=new[]{"",".meta"};
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach(var entry in ready)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(target,entry.path)));
                foreach(string suffix in suffixes)
                {
                    string rel=entry.path+suffix;
                    File.Move(Path.Combine(source,rel),Path.Combine(target,rel));
                    moved.Add(rel);
                }
                if(!Identical(Path.Combine(target,entry.path),entry))throw new IOException("Ошибка проверки "+entry.path);
            }
        }
        catch
        {
            for(int i=moved.Count-1;i>=0;i--)
            {
                string rel=moved[i];
                try{File.Move(Path.Combine(target,rel),Path.Combine(source,rel));}
                catch(Exception e){Debug.LogError("Нужен ручной откат "+rel+" · "+e.Message);}
            }
            throw;
        }
        finally
        {
            try{AssetDatabase.StopAssetEditing();}
            finally{AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);}
        }
    }
}
#endif
