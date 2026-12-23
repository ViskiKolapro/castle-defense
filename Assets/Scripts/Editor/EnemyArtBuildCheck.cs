#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class EnemyArtBuildCheck : IPreprocessBuildWithReport
{
    public int callbackOrder=>10;
    static List<string> Missing()
    {
        var missing=new List<string>();
        foreach(string kind in new[]{"Normal","Fast","Tank","BossA","BossB"})
        {
            Check(kind,missing);
            foreach(string frame in new[]{"Walk0","Walk1","Walk2","Windup","Strike","Hit","Recover"})Check(kind+"/"+frame,missing);
            for(int i=0;i<8;i++)Check(kind+"/SmoothWalk"+i,missing);
        }
        return missing;
    }
    static void Check(string key,List<string> missing)
    {
        string path="Assets/Resources/Enemies/"+key+".png";
        if(AssetDatabase.LoadAssetAtPath<Texture2D>(path)==null &&
           AssetDatabase.LoadAssetAtPath<Sprite>(path)==null)missing.Add(path);
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        var missing=Missing();
        if(missing.Count>0)throw new BuildFailedException("Missing enemy sprites:\n"+string.Join("\n",missing));
    }
    [MenuItem("Tools/Castle Defense/Check enemy sprites")]
    static void Validate()
    {
        var missing=Missing();
        if(missing.Count==0)Debug.Log("Castle Defense: all 80 enemy textures found.");
        else Debug.LogError("Missing enemy sprites:\n"+string.Join("\n",missing));
    }
}
#endif
