#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DefenseSaveTools
{
    const string Menu = "Tools/Castle Defense/Save Management/";
    static readonly string[] Files = { "save.json", "wave_history.json", "wave_history_dev.json" };
    static string Root => Application.persistentDataPath;
    static string Backups => Path.Combine(Root, "DefenseBackups");
    static string Local(string name) => Path.Combine(Root,name);

    [MenuItem(Menu+"Backup Save",true)]
    static bool CanBackup()=>Available();
    [MenuItem(Menu+"Restore Save",true)]
    static bool CanRestore()=>Available();
    [MenuItem(Menu+"Reset Progress",true)]
    static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    static string Snapshot()
    {
        string dir=Path.Combine(Backups,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
        Directory.CreateDirectory(dir);
        foreach(string name in Files)
            if(File.Exists(Local(name)))File.Copy(Local(name),Path.Combine(dir,name));
        return dir;
    }
    [MenuItem(Menu+"Backup Save")]
    static void Backup()
    {
        if(!Available())return;
        try {
            if(!File.Exists(Local("save.json")))throw new IOException("Нет сохранённой игры. Запусти Play с включённым Enable Persistent Save и останови игру.");
            EditorUtility.DisplayDialog("Копия сохранена",Snapshot(),"OK");
        }catch(Exception ex){EditorUtility.DisplayDialog("Не удалось создать копию",ex.Message,"OK");}
    }
    static void CopySlot(string dir)
    {
        foreach(string name in Files)
        {
            string src=dir==null?null:Path.Combine(dir,name);
            if(src!=null && File.Exists(src))File.Copy(src,Local(name),true);
            else if(File.Exists(Local(name)))File.Delete(Local(name));
        }
    }
    static void Change(string dir)
    {
        string backup=Snapshot();
        try {CopySlot(dir);}
        catch(Exception e){
            try {CopySlot(backup);}
            catch(Exception rollback){throw new IOException("Восстанови вручную из "+backup+"\n"+rollback.Message);}
            throw new IOException("Предыдущие файлы возвращены. "+e.Message);
        }
        EditorUtility.DisplayDialog("Castle Defense", (dir==null?
            "Прогресс и история сброшены. Следующий Play начнётся с настроек сцены.":
            "Прогресс восстановлен. Запусти Play с включённым Enable Persistent Save.")+
            "\nПредыдущие файлы сохранены в "+backup,"OK");
    }
    [MenuItem(Menu+"Reset Progress")]
    static void ResetProgress()
    {
        if(!Available())return;
        if(!EditorUtility.DisplayDialog("Сбросить локальный прогресс?",
            "Уровни, ресурсы, покупки и история волн будут сброшены после резервного копирования. Закрой отдельную сборку игры.\n"+Root,
            "Создать копию и сбросить","Отмена"))return;
        try {Change(null);}catch(Exception e){EditorUtility.DisplayDialog("Ошибка сброса",e.Message,"OK");}
    }
    [MenuItem(Menu+"Restore Save")]
    static void Restore()
    {
        if(!Available())return;
        try {
            Directory.CreateDirectory(Backups);
            string dir=EditorUtility.OpenFolderPanel("Выбери папку с копией save.json",Backups,"");
            if(string.IsNullOrEmpty(dir))return;
            string path=Path.Combine(dir,"save.json");
            if(!File.Exists(path)||string.Equals(Path.GetFullPath(path),Path.GetFullPath(Local("save.json")),StringComparison.OrdinalIgnoreCase))
                throw new IOException("Выбери папку резервной копии, содержащую save.json.");
            var data=JsonUtility.FromJson<SaveSystem.SaveData>(File.ReadAllText(path));
            if(data==null||data.heroes==null||data.currentWave<1||data.playerLevel<1)
                throw new IOException("Некорректное сохранение.");
            if(EditorUtility.DisplayDialog("Восстановить прогресс?",
                "Волна "+data.currentWave+", уровень "+data.playerLevel+". Текущие файлы будут скопированы. Закрой отдельную сборку игры.",
                "Восстановить","Отмена"))Change(dir);
        }catch(Exception e){EditorUtility.DisplayDialog("Ошибка восстановления",e.Message,"OK");}
    }
    [MenuItem(Menu+"Open Save Folder")]
    static void OpenFolder()
    {
        Directory.CreateDirectory(Root);
        EditorUtility.RevealInFinder(File.Exists(Local("save.json"))?Local("save.json"):Root);
    }

    [MenuItem(Menu+"Recover Evolutions",true)]
    static bool CanRecover()=>Available();

    [MenuItem(Menu+"Recover Evolutions")]
    static void Recover()
    {
        if(!Available())return;
        try {
            string path=Local("save.json");
            if(!File.Exists(path))throw new IOException("В папке проекта нет save.json. Проверь путь через Open Save Folder.");
            string selected=EditorUtility.OpenFilePanel("Выбери save.json.*.bak или save.json из копии того же профиля",Root,"");
            if(string.IsNullOrEmpty(selected))return;
            string original=File.ReadAllText(path);
            var now=JsonUtility.FromJson<SaveSystem.SaveData>(original);
            var old=JsonUtility.FromJson<SaveSystem.SaveData>(File.ReadAllText(selected));
            if(now==null||old==null||now.heroes==null||old.heroes==null||now.playerLevel<1||now.currentWave<1||
                now.saveVersion>new SaveSystem.SaveData().saveVersion||old.saveVersion>new SaveSystem.SaveData().saveVersion)
                throw new IOException("Не удалось проверить формат сохранения.");
            string changes="";
            foreach(var hero in now.heroes){
                if(hero==null||!hero.isPurchased)continue;
                var prior=old.heroes.Find(h=>h!=null&&h.isPurchased&&h.heroName==hero.heroName);
                if(prior==null)continue;
                string before=JsonUtility.ToJson(hero);
                hero.PreservePurchases(prior);
                if(before!=JsonUtility.ToJson(hero))changes+="\n• "+hero.heroName;
            }
            if(changes==""){
                EditorUtility.DisplayDialog("Восстановление","В выбранном файле дополнительных покупок не найдено. Файлы не изменены. Проверь более раннюю копию.","OK");
                return;
            }
            if(!EditorUtility.DisplayDialog("Вернуть недостающие эволюции?",
                "Текущая волна "+now.currentWave+", копия с волны "+old.currentWave+". Проверь, что это тот же профиль. Закрой игру.\n"+selected+
                "\nИзменятся только эволюции этих героев:"+changes+"\nРесурсы, уровни и слоты сохранятся.", "Создать копию и восстановить","Отмена"))return;
            string snapshot=Snapshot();
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(temp,JsonUtility.ToJson(now,true));
                if(original!=File.ReadAllText(path))throw new IOException("Игра изменила файл. Повтори после закрытия игры.");
                File.Replace(temp,path,null);
            }finally{if(File.Exists(temp))File.Delete(temp);}
            EditorUtility.DisplayDialog("Готово","Восстановлены покупки:"+changes+"\nКопия до восстановления в "+snapshot,"OK");
        }catch(Exception e){EditorUtility.DisplayDialog("Ошибка проверки",e.Message,"OK");}
    }
}
#endif
