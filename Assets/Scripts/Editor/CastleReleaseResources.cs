#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Runtime Resources.Load must resolve all new heroes in a standalone build.
// Editor-only AssetDatabase fallbacks do not exist in the player.
public sealed class CastleReleaseResources : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;
    static readonly string[] FireNames = {
        "FireMageReady","FireMageAim","FireMageProjectile","FireMageUltimateProjectile",
        "FireMagePyromancerEvolution1Ready","FireMagePyromancerEvolution1Aim",
        "FireMageAshLordEvolution2Ready","FireMageAshLordEvolution2Aim",
        "FireMagePyromancerEvolution1Card","FireMageAshLordEvolution2Card",
        "FireMageFlameReaperEvolution1Ready","FireMageFlameReaperEvolution1Aim",
        "FireMageDragonLordEvolution2Ready","FireMageDragonLordEvolution2Aim",
        "FireMagePhysicalProjectile","FireMageDragon","FireMageFlameReaperEvolution1Card",
        "FireMageDragonLordEvolution2Card","FireMageMarkIcon","FireMageDragonFlame","FireMageDragonScorch"
    };
    sealed class Entry
    {
        public string folder, name, ext, alternate;
        public Entry(string folder, string name, string ext=".png", string alternate=null)
        { this.folder=folder; this.name=name; this.ext=ext; this.alternate=alternate; }
        public string Key => folder+"/"+name;
        public string Destination => "Assets/Resources/"+Key+ext;
    }
    static IEnumerable<Entry> Entries()
    {
        foreach(var e in ArtEntries())yield return e;
        foreach (string name in FireNames) yield return new Entry("FireMage",name);
        yield return new Entry("FireMage","FireMageGroundFire",".shader");
        foreach (string folder in new[]{"Treasurer","Lorekeeper"})
            foreach (string suffix in new[]{"Sprites","Cards"})
                yield return new Entry(folder,folder+suffix,".png","SupportHeroes/"+folder+suffix);
    }
    static IEnumerable<Entry> ArtEntries()
    {
        foreach(string key in FrostArt.ResourceKeys)
        {
            int slash=key.LastIndexOf('/');
            yield return new Entry(key.Substring(0,slash),key.Substring(slash+1));
        }
    }
    static string Normalize(string name) =>
        new string(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    static string ResourceKey(string path)
    {
        const string marker="/Resources/";
        int i=path.LastIndexOf(marker,StringComparison.Ordinal);
        if (i<0) return null;
        return Path.ChangeExtension(path.Substring(i+marker.Length),null);
    }
    static bool CanLoad(Entry e, string path)
    {
        if(e.ext==".shader") return AssetDatabase.LoadAssetAtPath<Shader>(path)!=null;
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path)!=null ||
               AssetDatabase.LoadAllAssetsAtPath(path).Any(a=>a is Sprite);
    }
    static bool MatchKey(Entry e, string p)
    {
        string key=ResourceKey(p);
        return string.Equals(key,e.Key,StringComparison.OrdinalIgnoreCase) ||
            (e.alternate!=null && string.Equals(key,e.alternate,StringComparison.OrdinalIgnoreCase));
    }
    static List<string> Validate(IEnumerable<Entry> entries)
    {
        var errors=new List<string>();
        var paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/",StringComparison.Ordinal)).ToArray();
        foreach (Entry e in entries)
        {
            var matches=paths.Where(p=>MatchKey(e,p)).ToArray();
            if(matches.GroupBy(ResourceKey,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))
                errors.Add("Два одинаковых Resources-ключа: "+e.Key+"\n"+string.Join("\n",matches));
            else if(!matches.Any(p=>CanLoad(e,p)))
                errors.Add("Не найден/не импортирован: "+e.Destination);
            else if(FrostTextureImport.IsManagedPath(e.Destination))
            {
                var texture=FrostArt.LoadResourceTexture(e.Key);
                int w=e.name=="MageForms"?1774:e.name.EndsWith("Background")?768:1536;
                int h=e.name=="MageForms"?887:e.name.EndsWith("Background")?512:1024;
                if(texture==null)errors.Add("Resources.Load не видит: "+e.Destination);
                else if(texture.width!=w||texture.height!=h)
                    errors.Add("Неверный размер: "+e.Destination+" — "+texture.width+"x"+texture.height+
                        " (ожидается "+w+"x"+h+").");
            }
        }
        return errors;
    }
    static void EnsureFolder(string folder)
    {
        if(AssetDatabase.IsValidFolder(folder))return;
        string parent=Path.GetDirectoryName(folder).Replace('\\','/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent,Path.GetFileName(folder));
    }
    static void PrepareEntries(Entry[] entries)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string[] paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/",StringComparison.Ordinal)).ToArray();
        foreach(Entry e in entries)
        {
            // Reuse any valid nested Resources folder. Never silently duplicate
            // a key or overwrite a different asset/GUID.
            if(paths.Any(p=>MatchKey(e,p)))continue;
            string source=paths
                .Where(p=>p.EndsWith(e.ext,StringComparison.OrdinalIgnoreCase)
                     && Normalize(Path.GetFileNameWithoutExtension(p))==Normalize(e.name))
                .OrderByDescending(p=>Path.GetFileNameWithoutExtension(p)==e.name)
                .ThenByDescending(p=>Normalize(Path.GetDirectoryName(p)).Contains(Normalize(e.folder)))
                .ThenBy(p=>p,StringComparer.Ordinal).FirstOrDefault();
            if(source==null)continue;
            EnsureFolder("Assets/Resources/"+e.folder);
            if(!AssetDatabase.CopyAsset(source,e.Destination))
                Debug.LogError("Не удалось скопировать "+source+" -> "+e.Destination);
            else Debug.Log("Castle Defense: "+source+" -> "+e.Destination);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        // Force the correct postprocessor even when Unity imported the PNGs
        // before compiling the new scripts. Cover non-canonical Resources too.
        paths=AssetDatabase.GetAllAssetPaths();
        foreach(var e in entries)
        {
            if(!FrostTextureImport.IsManagedPath(e.Destination))continue;
            foreach(string path in paths.Where(p=>MatchKey(e,p)))
            {
                if(AssetImporter.GetAtPath(path) is TextureImporter)
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    [MenuItem("Tools/Castle Defense/Repair Ice Mage and Support Art")]
    public static void RepairArt() => PrepareAndCheck(ArtEntries().ToArray(),false);

    [MenuItem("Tools/Castle Defense/Prepare ALL Release Resources")]
    public static void Prepare() => PrepareAndCheck(Entries().ToArray(),true);

    static void PrepareAndCheck(Entry[] entries,bool all)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {EditorUtility.DisplayDialog("Castle Defense","Выйдите из Play Mode.","OK");return;}
        PrepareEntries(entries);
        FrostArt.RefreshEditorCache();
        var errors=Validate(entries);
        if(errors.Count==0)
        {
            try { IceMageChecks.Verify(); }
            catch(Exception ex){errors.Add(ex.Message); Debug.LogException(ex);}
        }
        string message=errors.Count==0
            ?(all?"OK: все ресурсы для сборки готовы.\n":"OK: 7 новых файлов найдены и загружены через Resources.\n")+
                "Ледяной маг: 5 форм, 6 эффектов, 4 карточки. Саппорты: 4 цельных фона."
            :string.Join("\n",errors)+"\n\nСкопируйте Assets/Resources из ZIP в папку Assets проекта.";
        if(errors.Count>0)Debug.LogError(message);else Debug.Log(message);
        EditorUtility.DisplayDialog("Castle Defense – Resources",message,"OK");
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        var errors=Validate(Entries());
        if(errors.Count>0)
            throw new BuildFailedException("Castle Defense: hero resources are not ready. Run Tools > Castle Defense > Prepare ALL Release Resources.\n"+string.Join("\n",errors));
    }
}
#endif
