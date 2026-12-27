#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class CastleReleaseVersion : IPreprocessBuildWithReport
{
    // Increase this minimum with the next source release. Never infer the installed
    // build's version from a GitHub response or an old player's save.
    const string Minimum="0.1.6";
    const string Path="Tools/Castle Defense/";
    public int callbackOrder=>-100;
    [MenuItem(Path+"Set project version to 0.1.6")]
    static void SetVersion()
    {
        string old=PlayerSettings.bundleVersion;
        if(old==Minimum){Debug.Log("Castle Defense · 0.1.6");return;}
        if(UpdateChecker.TryReadVersion(old,out var v)&&v.CompareTo(new System.Version(0,1,6,0))>0)
        {Debug.LogWarning("Проект уже новее 0.1.6. Версия сохранена.");return;}
        if(!EditorUtility.DisplayDialog("Castle Defense",old+" → "+Minimum+"\nИзменить версию проекта для следующих сборок?","Изменить","Отмена"))return;
        PlayerSettings.bundleVersion=Minimum;
        AssetDatabase.SaveAssets();
        Debug.Log("Castle Defense · Player Settings → "+PlayerSettings.bundleVersion);
    }
    [MenuItem(Path+"Check updates")]
    static void Check(){
        if(!Application.isPlaying){
            bool valid=UpdateChecker.TryReadVersion(PlayerSettings.bundleVersion,out var v)&&v.CompareTo(new System.Version(0,1,6,0))>=0;
            EditorUtility.DisplayDialog("Castle Defense","Player Settings → "+PlayerSettings.bundleVersion+
                (valid?" · версия подходит для Test08":" · требуется 0.1.6 или новее")+
                "\nДля проверки GitHub запусти BattleScene и повтори команду.","OK");
            return;
        }
        var check=Object.FindAnyObjectByType<UpdateChecker>(FindObjectsInactive.Include);
        if(!check){Debug.LogWarning("В сцене нет UpdateChecker.");return;}
        if(check.updatePanel&&check.transform.IsChildOf(check.updatePanel.transform)){Debug.LogWarning("Перенеси UpdateChecker на активный объект вне окна обновления, иначе при закрытии панели отключится и проверка.",check);return;}
        check.CheckForUpdates();
        Debug.Log(check.Diagnostic(),check);
        double until=EditorApplication.timeSinceStartup+20;
        void Poll(){
            if(!check||!Application.isPlaying){EditorApplication.update-=Poll;return;}
            if(check.CheckInProgress&&EditorApplication.timeSinceStartup<until)return;
            EditorApplication.update-=Poll;
            Debug.Log(check.Diagnostic(),check);
        }
        EditorApplication.update+=Poll;
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        if(!UpdateChecker.TryReadVersion(PlayerSettings.bundleVersion,out var v) ||
            v.CompareTo(new System.Version(0,1,6,0))<0)
            throw new BuildFailedException("Castle Defense: версия проекта "+PlayerSettings.bundleVersion+
                ". Для этих исходников выбери Tools → Castle Defense → Set project version to 0.1.6 или укажи более новую версию в Player Settings.");
        Debug.Log("Castle Defense · Build "+PlayerSettings.bundleVersion+" · "+report.summary.outputPath);
    }
}
#endif
