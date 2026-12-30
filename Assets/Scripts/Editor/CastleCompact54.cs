#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class CastleCompact54
{
    const string Title="Castle Defense · Очистка PNG";
    const string Battle="Assets/Scenes/BattleScene.unity";
    const string Recovery="Assets/_Recovery/0.unity";
    const string Painted="Assets/Resources/ForestKeep/Painted.paintkeep";
    const string Old=RetireOldCastle.Old;
    static readonly string[][] Pairs={
        new[]{"2a544d2bab1bc8f48b383763144b270f","73c581a8c9c44424aa02c75ef11e1ca1","Assets/Sprites/Heroes/Victoria/для эволюции2.png","Assets/Sprites/Heroes/Victoria/VictoriaBlueElfEvolution2Ready.png"},
        new[]{"e4fc59ff0e4fdc5438705be4bf7fea3a","e1fd9f89723b7dd45a0661edf7ae059a","Assets/Sprites/Heroes/Victoria/для эволюции 2.png","Assets/Sprites/Heroes/Victoria/VictoriaRedElfEvolution2Ready.png"},
        new[]{"82cb0ebfb090e9a4b9817f3264fd3d20","0ccd25174bd6d7f409d234aa427f89ec","Assets/Sprites/Heroes/Victoria/для эволюции 1.png","Assets/Sprites/Heroes/Victoria/VictoriaRedElfReady.png"},
        new[]{"b10fa75428403c84ca0475c9ccf69859","e3cb7bbbcbeb4f04eb5f79ab92b484c4","Assets/Sprites/Heroes/Victoria/для эволюции 1 1.png","Assets/Sprites/Heroes/Victoria/VictoriaBlueElfEvolution1Ready.png"},
        new[]{"e037b01eeedb70c48884772fcabb8868","d31053123b9e7df4dbf6fbb0f395b50c","Assets/Sprites/Heroes/Bow Master/для эволюции.png","Assets/Sprites/Heroes/Bow Master/BowMasterEvolution2Ready.png"},
        new[]{"a405147f84a26b04592a0f48a8abcf22","3c966c2f93f6c3747b681afec79763ef","Assets/Sprites/Heroes/Bow Master/для эволции.png","Assets/Sprites/Heroes/Bow Master/BowMasterEvolution1Ready.png"}
    };

    static void Check(bool ok,string reason)
    {
        if(!ok)throw new InvalidOperationException(reason);
    }

    static string Hash(string path)
    {
        using(var sha=SHA256.Create())
        using(var file=File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
    }

    static Sprite Single(string path)
    {
        var all=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        return all.Length==1?all[0]:null;
    }

    static bool Match(string a,string b,out Sprite src,out Sprite dest)
    {
        src=Single(a);
        dest=Single(b);
        var x=AssetImporter.GetAtPath(a) as TextureImporter;
        var y=AssetImporter.GetAtPath(b) as TextureImporter;
        return src && dest && x && y && x.textureType==y.textureType &&
            x.sRGBTexture==y.sRGBTexture && x.alphaIsTransparency==y.alphaIsTransparency &&
            x.filterMode==y.filterMode && x.mipmapEnabled==y.mipmapEnabled &&
            src.rect==dest.rect && src.pivot==dest.pivot && src.border==dest.border &&
            src.pixelsPerUnit==dest.pixelsPerUnit && src.texture.width==dest.texture.width &&
            src.texture.height==dest.texture.height && src.texture.format==dest.texture.format &&
            string.IsNullOrEmpty(x.assetBundleName) && Hash(a)==Hash(b);
    }

    static Dictionary<string,string> External(HashSet<string> paths,bool allowBattle,bool allowRecovery)
    {
        var ids=paths.ToDictionary(p=>p,p=>AssetDatabase.AssetPathToGUID(p));
        var result=new Dictionary<string,string>();
        foreach(var p in AssetDatabase.GetAllAssetPaths())
        {
            if(!p.StartsWith("Assets/",StringComparison.Ordinal)||!File.Exists(p)||
                (allowBattle&&p==Battle)||(allowRecovery&&p==Recovery))continue;
            foreach(var dep in AssetDatabase.GetDependencies(p,false))
                if(dep!=p&&paths.Contains(dep))result[dep]=p;
            if((p.EndsWith(".cs")||p.EndsWith(".json")||p.EndsWith(".uxml")||p.EndsWith(".uss"))&&!p.EndsWith("/RetireOldCastle.cs")&&!p.EndsWith("/CastleCompact54.cs"))
            {
                var code=File.ReadAllText(p);
                foreach(var pair in ids)
                    if(code.Contains(pair.Value)||code.Contains(pair.Key)||(pair.Key!=Recovery&&code.Contains(Path.GetFileNameWithoutExtension(pair.Key))))
                        result[pair.Key]=p;
            }
        }
        foreach(var p in Directory.GetFiles("ProjectSettings","*.asset"))
        {
            var data=File.ReadAllText(p);
            foreach(var pair in ids)
                if(data.Contains(pair.Value)||data.Contains(pair.Key))result[pair.Key]=p;
        }
        return result;
    }

    static T[] Components<T>(Scene scene) where T:Component
    {
        return scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<T>(true)).ToArray();
    }

    static SpriteRenderer Tower(Scene scene,out Sprite keep)
    {
        var castle=Components<Castle>(scene).SingleOrDefault(c=>c.gameObject.activeInHierarchy);
        var layout=Components<ForestKeep>(scene).SingleOrDefault(k=>k.painted&&k.isActiveAndEnabled);
        Check(castle&&layout&&layout.gate&&layout.roadMesh,"Не найден действующий замок ForestKeep.");
        var gate=layout.gate.GetComponent<SpriteRenderer>();
        var body=castle.GetComponent<SpriteRenderer>();
        Check(body&&gate&&body!=gate&&gate.enabled&&gate.gameObject.activeInHierarchy&&gate.sprite&&
            AssetDatabase.GetAssetPath(gate.sprite)==Painted,"Не удалось проверить новый замок Painted.");
        keep=gate.sprite;
        return body;
    }

    static void Copy(string from,string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        File.Copy(from,to,true);
        Check(Hash(from)==Hash(to),"Ошибка копирования "+from);
    }

    static void Editing(Action action)
    {
        AssetDatabase.StartAssetEditing();
        try{action();}
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }

    static void Validate(Scene scene,Dictionary<string,string> ids,Dictionary<string,int> expected)
    {
        var deps=AssetDatabase.GetDependencies(Battle,true);
        var text=File.ReadAllText(Battle);
        foreach(var pair in ids)
            Check(!deps.Contains(pair.Key)&&!text.Contains(pair.Value),"Осталась ссылка на "+pair.Key);
        var images=Components<Image>(scene);
        foreach(var pair in expected)
            Check(images.Count(i=>i.sprite&&AssetDatabase.GetAssetPath(i.sprite)==pair.Key)==pair.Value,
                "Не совпало число спрайтов "+pair.Key);
        if(ids.ContainsKey(Old))
        {
            var body=Tower(scene,out var keep);
            Check(body.sprite==keep&&body.color.a==0f&&deps.Contains(Painted),"Проверка Painted не пройдена.");
        }
    }

    [MenuItem("Tools/Castle Defense/Forest Keep/27 - Compact PNG")]
    internal static void Run()
    {
        string backup=null;
        var saved=new List<string>();
        bool changed=false,opened=false;
        SceneSetup[] setup=null;
        string message="";
        try
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&
                !EditorApplication.isUpdating&&!BuildPipeline.isBuildingPlayer&&PrefabStageUtility.GetCurrentPrefabStage()==null,
                "Останови Play и дождись окончания импорта вне режима Prefab.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            setup=EditorSceneManager.GetSceneManagerSetup();
            Check(setup.Length>0&&setup.All(s=>File.Exists(s.path)&&!SceneManager.GetSceneByPath(s.path).isDirty),
                "Сохрани открытые сцены перед очисткой.");
            var paths=new HashSet<string>();
            var skipped=new List<string>();
            var replacements=new Dictionary<Sprite,Sprite>();
            var scene=EditorSceneManager.OpenScene(Battle,OpenSceneMode.Single);
            opened=true;
            var images=Components<Image>(scene);
            foreach(var pair in Pairs)
            {
                var a=AssetDatabase.GUIDToAssetPath(pair[0]);
                var b=AssetDatabase.GUIDToAssetPath(pair[1]);
                if(string.IsNullOrEmpty(a))continue;
                if(a!=pair[2]||b!=pair[3]||!Match(a,b,out var src,out var dest)||!images.Any(i=>i.sprite==src))
                {
                    skipped.Add(a+" — проверь импорт, путь или назначение спрайта");
                    continue;
                }
                paths.Add(a);
                replacements.Add(src,dest);
            }
            if(File.Exists(Old))
            {
                Check(AssetDatabase.AssetPathToGUID(Old)==RetireOldCastle.Id&&
                    new FileInfo(Old).Length==1978857&&string.IsNullOrEmpty(AssetImporter.GetAtPath(Old).assetBundleName),
                    "Старый замок отличается от отчёта.");
                var body=Tower(scene,out var keep);
                Check(AssetDatabase.GetAssetPath(body.sprite)==Old||(body.sprite==keep&&body.color.a==0f),
                    "У Castle другой спрайт.");
                paths.Add(Old);
            }
            bool recovery=File.Exists(Recovery)&&AssetDatabase.AssetPathToGUID(Recovery)=="e360431d6a9924f40a2ee200623d26e8"&&
                !setup.Any(s=>s.path==Recovery)&&AssetDatabase.GetDependencies(Recovery,false).Any(paths.Contains);
            if(recovery)paths.Add(Recovery);
            var blocked=External(paths,true,recovery);
            if(recovery&&blocked.ContainsKey(Recovery))
            {
                paths.Remove(Recovery);
                recovery=false;
                blocked=External(paths,true,false);
            }
            foreach(var item in blocked)
            {
                paths.Remove(item.Key);
                skipped.Add(item.Key+" — ссылка в "+item.Value);
            }
            if(recovery&&!AssetDatabase.GetDependencies(Recovery,false).Any(paths.Contains))
            {
                paths.Remove(Recovery);
                recovery=false;
            }
            var ids=paths.ToDictionary(p=>p,p=>AssetDatabase.AssetPathToGUID(p));
            var notes=skipped.Count==0?"":"\nПропущено\n"+string.Join("\n",skipped);
            if(paths.Count==0)
            {
                EditorUtility.DisplayDialog(Title,"Нет подходящих PNG."+notes,"OK");
                return;
            }
            var png=paths.Where(p=>p!=Recovery).ToArray();
            var mb=png.Sum(p=>new FileInfo(p).Length)/1000000d;
            var folder=Directory.GetParent(Application.dataPath).FullName+"_PNGBackup";
            var target=Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
            Check(!Directory.Exists(target),"Папка архива уже существует.");
            if(!EditorUtility.DisplayDialog(Title,
                $"Дубликатов героев — {png.Count(p=>p!=Old)}. Старый замок — {(paths.Contains(Old)?"да":"нет")}. PNG — {mb:F2} МБ."+
                (recovery?"\nКопия _Recovery/0.unity также переедет в архив.":"")+
                "\nОригинал BattleScene и файлы с .meta сохранятся здесь\n"+target+notes,"Очистить","Отмена"))return;
            backup=target;
            foreach(var p in paths.Concat(new[]{Battle}))
                foreach(var f in new[]{p,p+".meta"})
                {
                    Check(File.Exists(f)&&!new FileInfo(f).IsReadOnly,"Нет доступа к "+f);
                    Copy(f,Path.Combine(backup,f));
                    saved.Add(f);
                }
            var expected=new Dictionary<string,int>();
            changed=true;
            foreach(var image in images)
            {
                if(!image.sprite||!replacements.TryGetValue(image.sprite,out var dest)||
                    !paths.Contains(AssetDatabase.GetAssetPath(image.sprite)))continue;
                image.sprite=dest;
                EditorUtility.SetDirty(image);
                if(PrefabUtility.IsPartOfPrefabInstance(image))PrefabUtility.RecordPrefabInstancePropertyModifications(image);
                expected[AssetDatabase.GetAssetPath(dest)]=0;
            }
            foreach(var key in expected.Keys.ToArray())
                expected[key]=images.Count(i=>i.sprite&&AssetDatabase.GetAssetPath(i.sprite)==key);
            if(paths.Contains(Old))
            {
                var body=Tower(scene,out var keep);
                body.sprite=keep;
                var tint=body.color;
                tint.a=0f;
                body.color=tint;
                if(PrefabUtility.IsPartOfPrefabInstance(body))PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Check(EditorSceneManager.SaveScene(scene),"Не удалось сохранить BattleScene.");
            AssetDatabase.ImportAsset(Battle,ImportAssetOptions.ForceSynchronousImport);
            scene=EditorSceneManager.OpenScene(Battle,OpenSceneMode.Single);
            Validate(scene,ids,expected);
            var late=External(paths,false,recovery);
            Check(late.Count==0,"Остались ссылки в "+string.Join(", ",late.Values));
            Editing(()=>{
                foreach(var p in paths)
                {
                    Check(Hash(p)==Hash(Path.Combine(backup,p))&&Hash(p+".meta")==Hash(Path.Combine(backup,p+".meta")),
                        "Файл изменился во время проверки "+p);
                    File.Delete(p);
                    File.Delete(p+".meta");
                }
            });
            Check(paths.All(p=>!File.Exists(p)&&!File.Exists(p+".meta")),"Проверь перенос PNG.");
            Validate(EditorSceneManager.OpenScene(Battle,OpenSceneMode.Single),ids,expected);
            changed=false;
            message=$"Из Assets вынесено {png.Length} PNG ({mb:F2} МБ)."+(recovery?"\nСохранена копия _Recovery/0.unity.":"")+notes;
        }
        catch(Exception e)
        {
            message=e.Message;
            if(changed)
            {
                try
                {
                    Editing(()=>{foreach(var f in saved)Copy(Path.Combine(backup,f),f);});
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    EditorSceneManager.OpenScene(Battle,OpenSceneMode.Single);
                    message+="\nИсходные файлы восстановлены.";
                }
                catch(Exception rollback){message+="\nПроверь восстановление вручную. "+rollback.Message;}
            }
        }
        finally
        {
            if(opened&&setup!=null&&setup.Length>0&&setup.All(s=>File.Exists(s.path))&&
                SceneManager.GetActiveScene().path==Battle&&!SceneManager.GetActiveScene().isDirty)
            {
                try{EditorSceneManager.RestoreSceneManagerSetup(setup);}
                catch(Exception ex){Debug.LogWarning(ex.Message);}
            }
            if(message!="")
            {
                if(backup!=null)message+="\nАрхив\n"+backup;
                Debug.Log(message);
                if(backup!=null&&Directory.Exists(backup))
                {
                    if(EditorUtility.DisplayDialog(Title,message,"Открыть архив","Закрыть"))EditorUtility.RevealInFinder(backup);
                }
                else EditorUtility.DisplayDialog(Title,message,"OK");
            }
        }
    }
}
#endif
