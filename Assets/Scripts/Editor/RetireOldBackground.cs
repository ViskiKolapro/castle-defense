#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class RetireOldBackground
{
    const string ScenePath = "Assets/Scenes/BattleScene.unity";
    const string Old = "Assets/Sprites/Background.png";
    const string Id = "b89d95a5758cf164d847a66d02884024";
    const string Painted = "Assets/Resources/ForestKeep/Painted.paintkeep";
    const string Title = "Castle Defense · Замена старого фона";
    static void Require(bool ok,string error)
    {
        if (!ok) throw new InvalidOperationException(error);
    }
    static void CheckReferences(bool allowScene)
    {
        foreach (var p in AssetDatabase.GetAllAssetPaths())
        {
            if (!p.StartsWith("Assets/",StringComparison.Ordinal) || p==Old ||
                (allowScene && p==ScenePath) || !File.Exists(p)) continue;
            foreach (var dep in AssetDatabase.GetDependencies(p,false))
                Require(!string.Equals(dep,Old,StringComparison.OrdinalIgnoreCase),"Ссылка осталась в "+p);
            if (p.EndsWith(".cs",StringComparison.OrdinalIgnoreCase) && !p.EndsWith("/RetireOldBackground.cs"))
            {
                var code=File.ReadAllText(p);
                Require(!code.Contains(Id) && !code.Contains("Sprites/Background.png"),"Проверь ссылку в "+p);
            }
        }
        foreach (var p in Directory.GetFiles("ProjectSettings","*.asset"))
            Require(!File.ReadAllText(p).Contains(Id),"Ссылка в "+p);
    }
    [MenuItem("Tools/Castle Defense/Forest Keep/26 - Retire old background")]
    static void Run()
    {
        string backup=null;
        try
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !BuildPipeline.isBuildingPlayer && PrefabStageUtility.GetCurrentPrefabStage()==null,
                "Останови Play и открой сцену вне режима Prefab.");
            var scene=SceneManager.GetActiveScene();
            Require(scene.path==ScenePath && scene.isLoaded && SceneManager.sceneCount==1 && !scene.isDirty,
                "Открой только BattleScene и сохрани её (Ctrl+S).");
            Castle tower=null;
            ForestKeep layout=null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Castle>())
                {
                    Require(tower==null,"Найдено несколько Castle.");
                    tower=t;
                }
                foreach (var keep in root.GetComponentsInChildren<ForestKeep>())
                    if (keep.painted && keep.isActiveAndEnabled)
                    {
                        Require(layout==null,"Найдено несколько Painted.");
                        layout=keep;
                    }
            }
            Require(tower && layout && layout.gate && layout.roadMesh,"Проверь Castle и Painted в сцене.");
            var bg=GameObject.Find("Background");
            Require(bg && bg.scene==scene,"Не найден объект Background.");
            var body=bg.GetComponent<SpriteRenderer>();
            var hills=layout.transform.Find("Terrain/Hills");
            Require(hills,"Не найден Terrain/Hills.");
            var gate=hills.GetComponent<SpriteRenderer>();
            Require(body && gate && body!=gate && gate.enabled && gate.gameObject.activeInHierarchy &&
                gate.sprite && AssetDatabase.GetAssetPath(gate.sprite)==Painted,"Не найден рабочий спрайт Hills из Painted.");
            bool migrated=body.sprite==gate.sprite && body.color.a==0f;
            if (migrated && !File.Exists(Old))
            {
                EditorUtility.DisplayDialog(Title,"Сцена уже обновлена. Старого PNG в Assets нет.","OK");
                return;
            }
            Require(migrated || (body.sprite && AssetDatabase.GetAssetPath(body.sprite)==Old),
                "У Background другой спрайт. Изменений нет.");
            Require(AssetDatabase.AssetPathToGUID(Old)==Id && File.Exists(Old+".meta") &&
                new FileInfo(Old).Length==917106,"Старый PNG или GUID отличается от отчёта.");
            CheckReferences(true);
            var folder=Directory.GetParent(Application.dataPath).FullName+"_BackgroundBackup";
            if (!EditorUtility.DisplayDialog(Title,
                "Сохранить в BattleScene спрайт из Painted и скрыть вспомогательный рисунок Background? После проверки ссылок старый PNG и .meta будут вынесены из проекта.\n\nРезервная папка\n"+folder,
                "Обновить сцену","Отмена")) return;
            backup=Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
            var archived=Path.Combine(backup,Old);
            Directory.CreateDirectory(Path.GetDirectoryName(archived));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(backup,ScenePath)));
            File.Copy(ScenePath,Path.Combine(backup,ScenePath));
            File.Copy(ScenePath+".meta",Path.Combine(backup,ScenePath+".meta"));
            if (!migrated)
            {
                // Mount needs a valid sprite. Keep the renderer enabled for bounds queries.
                body.sprite=gate.sprite;
                var tint=body.color;
                tint.a=0f;
                body.color=tint;
                if (PrefabUtility.IsPartOfPrefabInstance(body))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(body);
                EditorSceneManager.MarkSceneDirty(scene);
                Require(EditorSceneManager.SaveScene(scene),"Сцена не сохранилась. PNG оставлен на месте.");
            }
            AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceSynchronousImport);
            Require(!scene.isDirty && !File.ReadAllText(ScenePath).Contains(Id) &&
                Array.IndexOf(AssetDatabase.GetDependencies(ScenePath,true),Painted)>=0,
                "Сцена не прошла проверку ссылок. PNG оставлен на месте.");
            CheckReferences(false);
            AssetDatabase.StartAssetEditing();
            try
            {
                File.Move(Old,archived);
                try { File.Move(Old+".meta",archived+".meta"); }
                catch { File.Move(archived,Old); throw; }
            }
            finally
            {
                try { AssetDatabase.StopAssetEditing(); }
                finally { AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); }
            }
            EditorUtility.DisplayDialog(Title,"Готово. Старый PNG вынесен. Проверь Play.\n"+backup,"OK");
        }
        catch (Exception error)
        {
            EditorUtility.DisplayDialog(Title,error.Message+(backup==null?"":"\nПроверь резервную папку\n"+backup),"OK");
        }
    }
}
#endif
