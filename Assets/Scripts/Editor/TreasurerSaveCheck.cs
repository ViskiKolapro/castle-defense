using System.IO;
using UnityEngine;
using UnityEditor;

public static class TreasurerSaveCheck
{
    [MenuItem("Tools/Castle Defense/Check Treasurer Save")]
    static void Check()
    {
        var player=Object.FindFirstObjectByType<PlayerProgress>();
        if(player&&!player.enablePersistentSave)Debug.LogWarning("PlayerProgress: сохранение и загрузка отключены.");
        if(player&&player.resetSaveOnPlay)Debug.LogWarning("PlayerProgress: включён сброс при старте.");
        string path=Path.Combine(Application.persistentDataPath,"save.json");
        if(!File.Exists(path)){Debug.LogWarning("Не найден "+path);return;}
        try{
            var data=JsonUtility.FromJson<SaveSystem.SaveData>(File.ReadAllText(path));
            int count=0;
            foreach(var h in data.heroes){
                if(h==null||h.heroName!="Treasurer")continue;
                count++;
                Debug.Log($"Treasurer · куплен {h.isPurchased} · уровень {h.heroLevel} · на башне {h.isInstalled} · слот {h.installedSlot} · эволюции {h.support1}/{h.support2} · активна {h.supportStage}");
            }
            if(count!=1)Debug.LogWarning("Количество записей Treasurer в save.json: "+count);
            var mock=new SaveSystem.HeroSave{heroName="Treasurer",isPurchased=true,supportStage=0};
            mock.PreservePurchases(new SaveSystem.HeroSave{heroName="Treasurer",isPurchased=true,heroLevel=17,support2=true,supportStage=2});
            if(!mock.support1||!mock.support2||mock.heroLevel!=17||mock.supportStage!=0)Debug.LogError("Ошибка проверки сохранения эволюций");
        }catch(System.Exception ex){Debug.LogError("Не удалось проверить save.json: "+ex.Message);}
    }
}
