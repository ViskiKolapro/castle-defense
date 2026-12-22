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
        foreach (string name in FireNames) yield return new Entry("FireMage",name);
        yield return new Entry("FireMage","FireMageGroundFire",".shader");
        foreach (string folder in new[]{"Treasurer","Lorekeeper"})
            foreach (string suffix in new[]{"Sprites","Cards"})
                yield return new Entry(folder,folder+suffix,".png","SupportHeroes/"+folder+suffix);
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
        return key==e.Key || (e.alternate!=null && key==e.alternate);
    }
    static List<string> Validate()
    {
        var errors=new List<string>();
        var paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/",StringComparison.Ordinal)).ToArray();
        foreach (Entry e in Entries())
        {
            var matches=paths.Where(p=>MatchKey(e,p)).ToArray();
            if(matches.GroupBy(ResourceKey).Any(g=>g.Count()>1))
                errors.Add("Duplicate Resources key: "+e.Key);
            else if(!matches.Any(p=>CanLoad(e,p)))
                errors.Add("Missing/unimported: "+e.Destination);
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
    [MenuItem("Tools/Castle Defense/Prepare ALL Release Resources")]
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {EditorUtility.DisplayDialog("Castle Defense","Exit Play Mode first.","OK");return;}
        AssetDatabase.Refresh();
        string[] paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/",StringComparison.Ordinal)).ToArray();
        foreach(Entry e in Entries())
        {
            // Do not overwrite any existing canonical images or duplicate valid keys.
            if(paths.Any(p=>MatchKey(e,p)))continue;
            string source=paths
                .Where(p=>p.EndsWith(e.ext,StringComparison.OrdinalIgnoreCase)
                     && Normalize(Path.GetFileNameWithoutExtension(p))==Normalize(e.name))
                .Where(p=>CanLoad(e,p))
                .OrderByDescending(p=>Path.GetFileNameWithoutExtension(p)==e.name)
                .ThenByDescending(p=>Normalize(Path.GetDirectoryName(p)).Contains(Normalize(e.folder)))
                .ThenBy(p=>p,StringComparer.Ordinal).FirstOrDefault();
            if(source==null)continue;
            EnsureFolder("Assets/Resources/"+e.folder);
            if(!AssetDatabase.CopyAsset(source,e.Destination))
                Debug.LogError("Could not copy "+source+" -> "+e.Destination);
            else Debug.Log("Release resource: "+source+" -> "+e.Destination);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        var errors=Validate();
        string message=errors.Count==0
            ?"OK: all 25 hero textures and fire shader are ready. Build in a new folder."
            :string.Join("\n",errors);
        if(errors.Count>0)Debug.LogError(message);else Debug.Log(message);
        EditorUtility.DisplayDialog("Castle Defense – Resources",message,"OK");
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        var errors=Validate();
        if(errors.Count>0)
            throw new BuildFailedException("Castle Defense: hero resources are not ready. Run Tools > Castle Defense > Prepare ALL Release Resources.\n"+string.Join("\n",errors));
    }
}
#endif
