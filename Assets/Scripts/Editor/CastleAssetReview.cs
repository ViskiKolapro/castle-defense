#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

public sealed class CastleAssetReview : EditorWindow
{
    sealed class Row
    {
        public string path, guid, hash="", category="";
        public long bytes;
        public readonly List<string> refs=new List<string>();
        public List<Row> copies;
        public bool Png=>path.EndsWith(".png",StringComparison.OrdinalIgnoreCase);
        public bool Old=>path==RetireOldCastle.Old||path==RetireOldBackground.Old;
        public bool Candidate=>category=="" && refs.Count==0;
        public bool Duplicate=>copies!=null && copies.Count>1;
        public string Status=>category!=""?category:(refs.Count==0?"Нет явных ссылок":"Есть ссылки");
    }
    readonly List<Row> all=new List<Row>(), filtered=new List<Row>();
    static readonly string[] filters={"К проверке","Дубликаты","Крупные","Все","PNG без ссылок","Старые PNG","Старые WAV"};
    static readonly Dictionary<string,string> retired=new Dictionary<string,string>{
        {"hit","223BCCBD7A56FB3DE308CC0B7FB666D23EEA1E62E3F8FF804841EBD5580AF4B9"},
        {"block","2882D090256C7CD17423A93A763FC2D4C0E9E5A894615319FC4A3F6473786BE1"},
        {"evade","3877D0A9F957B43D0752B8562CC02A921A84164580C143044DB81F42E1F0BEC9"},
        {"mad","65820C1C08E673DB1E89E462827418514C9364919DAB6285B9F4BEC2BB8DBE80"},
        {"hands","A631F0237B7BCBDC87E638354E151FD2E7472DF644736CE77BA987219B07A176"},
        {"boss","8F6CC4A6549A0247EDC0B01DAFED8B41CEBA3071BC1F1FD7E183F4B65F958C4A"},
        {"bleed","0DCB5109308C25592F593D7E7DCDE7AD808D60AAFE1BB3B60003E6941EB73E3C"},
        {"blue","900CB27BDCEB8CBC651ECFAB92374E63A2A48F79135C3B2AF9D32F5C33A05462"},
        {"bow","4F5CEFD562B2ABFA1E3C6F85987D9557D0738990BD5E36771FB6E98F17274FEF"},
        {"victoria","0DC7CC93CC70C55F2BBF488D36BDB348DD772AD6F72AA6ED234F37047C179E1D"},
        {"ember","A1F743ACB961587686D91DB7C3EB3DF4B382E5222D2CAA6F3CA1F391339D98B6"},
        {"aim","700EB362DAC6E6771C5EB6A57204924FBC7CD8032A5F330AE01BAD7E601B6562"},
        {"bear","4BC9298A7A8087E4D7D8479F98A72C693739352A0C7577571F8883782D7B39E2"}
    };
    static bool OldSound(Row row){
        if(!row.path.StartsWith("Assets/Resources/KeepAudio/FX/",StringComparison.Ordinal)||!row.path.EndsWith(".wav",StringComparison.Ordinal))return false;
        string key=Path.GetFileNameWithoutExtension(row.path);
        if(!retired.ContainsKey(key)||row.path!="Assets/Resources/KeepAudio/FX/"+key+".wav")return false;
        foreach(var c in KeepAudio.Library)if(c.key==key)return false;
        return true;
    }
    void ArchiveSounds(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||BuildPipeline.isBuildingPlayer)return;
        for(int index=0;index<UnityEngine.SceneManagement.SceneManager.sceneCount;index++)
            if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(index).isDirty){
                EditorUtility.DisplayDialog("Проверка","Сохрани все сцены.","OK");return;
            }
        done=false;Scan();if(!done)return;
        var move=new List<Row>();long bytes=0;
        foreach(var row in filtered){
            if(!OldSound(row)||row.refs.Count!=0||!File.Exists(row.path+".meta"))continue;
            var importer=AssetImporter.GetAtPath(row.path);
            if(!importer||!string.IsNullOrEmpty(importer.assetBundleName))continue;
            using(var sha=SHA256.Create())using(var f=File.OpenRead(row.path))
                if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")!=retired[Path.GetFileNameWithoutExtension(row.path)])continue;
            move.Add(row);bytes+=row.bytes;
        }
        if(move.Count==0){EditorUtility.DisplayDialog("Архив","Совпадений без ссылок нет.","OK");return;}
        string folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName+"_AudioBackup",DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
        if(!EditorUtility.DisplayDialog("Архив старых эффектов","Перенести "+move.Count+" WAV и их .meta ("+Size(bytes)+") в "+folder+"? Проверь дополнительные загрузчики по имени.","Перенести","Отмена"))return;
        AssetDatabase.StartAssetEditing();
        try{
            foreach(var row in move){
                string dest=Path.Combine(folder,row.path);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Move(row.path,dest);
                try{File.Move(row.path+".meta",dest+".meta");}
                catch{File.Move(dest,row.path);throw;}
            }
        }catch(Exception ex){Debug.LogException(ex);}
        finally{AssetDatabase.StopAssetEditing();AssetDatabase.Refresh();}
        Debug.Log("Архив звуков "+folder);Scan();
    }
    const int PageSize=50;
    int tab,page;
    string query="",summary="Нажми «Проверить проект».";
    Row selected;
    Vector2 scroll,detail;
    bool done;
    [MenuItem("Tools/Castle Defense/Forest Keep/22 - Asset review")]
    static void Open()
    {
        var window=GetWindow<CastleAssetReview>("Ресурсы игры");
        window.minSize=new Vector2(750,480);
        window.Show();
    }
    static string Size(long bytes)=>bytes>=1048576?(bytes/1048576d).ToString("0.##")+" МБ":
        (bytes>=1024?(bytes/1024d).ToString("0.#")+" КБ":bytes+" Б");
    static string Category(string path)
    {
        string s=path.ToLowerInvariant();
        if(s.Contains("/editor/")||s.Contains("/editor default resources/"))return "Редактор";
        if(s.Contains("/resources/"))return "Resources";
        if(s.Contains("/streamingassets/"))return "StreamingAssets";
        if(s.Contains("/plugins/")||s.Contains("/gizmos/"))return "Системные";
        if(s.Contains("addressable")||s.Contains("/localization/"))return "Динамическая загрузка";
        switch(Path.GetExtension(s))
        {
            case ".unity":return "Сцена";
            case ".cs": case ".asmdef":case ".asmref":case ".dll":case ".shader":
            case ".shadergraph":case ".compute":case ".cginc":case ".hlsl":case ".asset":
            case ".inputactions":case ".uxml":case ".uss":case ".paintkeep":return "Код или настройки";
            case ".png":case ".jpg":case ".jpeg":case ".webp":case ".tga":case ".tif":case ".psd":
            case ".prefab":case ".mat":case ".anim":case ".controller":case ".fbx":case ".obj":
            case ".wav":case ".mp3":case ".ogg":case ".zip":case ".rar":case ".7z":case ".bak":
            case ".mp4":case ".mov":case ".gif":return "";
            default:return "Прочее";
        }
    }
    static void Progress(int i,int n,string path,float start,float range)
    {
        if(i%32==0 && EditorUtility.DisplayCancelableProgressBar("Castle Defense",path,start+range*i/Mathf.Max(1,n)))
            throw new OperationCanceledException();
    }
    void Scan()
    {
        var rows=new Dictionary<string,Row>(StringComparer.OrdinalIgnoreCase);
        var bySize=new Dictionary<long,int>();
        var byHash=new Dictionary<string,List<Row>>();
        var assets=AssetDatabase.GetAllAssetPaths();
        try
        {
            for(int i=0;i<assets.Length;i++)
            {
                string path=assets[i];
                Progress(i,assets.Length,path,0,.1f);
                if(!path.StartsWith("Assets/",StringComparison.Ordinal)||!File.Exists(path))continue;
                var row=new Row{path=path,guid=AssetDatabase.AssetPathToGUID(path),bytes=new FileInfo(path).Length,category=Category(path)};
                rows.Add(path,row);
                bySize.TryGetValue(row.bytes,out int count);bySize[row.bytes]=count+1;
            }
            int index=0;
            foreach(var row in rows.Values)
            {
                Progress(index++,rows.Count,row.path,.1f,.6f);
                foreach(string dependency in AssetDatabase.GetDependencies(row.path,false))
                    if(rows.TryGetValue(dependency,out var target)&&target!=row)
                        target.refs.Add(row.path);
                if(row.category=="")
                {
                    var importer=AssetImporter.GetAtPath(row.path);
                    if(importer&&!string.IsNullOrEmpty(importer.assetBundleName))row.category="AssetBundle";
                }
            }
            var paths=new Regex(@"Assets/[^""\\\\\r\n]+?\.(?:png|wav)\b",RegexOptions.IgnoreCase);
            var ids=new Regex(@"\b[a-fA-F0-9]{32}\b");
            foreach(var source in rows.Values){
                var ext=Path.GetExtension(source.path).ToLowerInvariant();
                if(ext!=".cs"&&ext!=".json"&&ext!=".uxml"&&ext!=".uss")continue;
                if(source.path.EndsWith("/CastleCompact54.cs")||source.path.EndsWith("/RetireOldCastle.cs")||source.path.EndsWith("/RetireOldBackground.cs"))continue;
                string code=File.ReadAllText(source.path);
                foreach(Match m in paths.Matches(code))
                    if(rows.TryGetValue(m.Value,out var fileRow)&&!fileRow.refs.Contains(source.path))fileRow.refs.Add(source.path);
                foreach(Match m in ids.Matches(code)){
                    string idPath=AssetDatabase.GUIDToAssetPath(m.Value);
                    if(!string.IsNullOrEmpty(idPath)&&rows.TryGetValue(idPath,out var matchRow)&&!matchRow.refs.Contains(source.path))matchRow.refs.Add(source.path);
                }
            }
            var guidPattern=new Regex(@"guid:\s*([a-fA-F0-9]{32})");
            if(Directory.Exists("ProjectSettings"))
                foreach(var settings in Directory.EnumerateFiles("ProjectSettings","*.asset"))
                {
                    foreach(Match match in guidPattern.Matches(File.ReadAllText(settings)))
                    {
                        string path=AssetDatabase.GUIDToAssetPath(match.Groups[1].Value);
                        if(!string.IsNullOrEmpty(path)&&rows.TryGetValue(path,out var referenced)&&!referenced.refs.Contains(settings))
                            referenced.refs.Add(settings);
                    }
                }
            index=0;
            using(var sha=SHA256.Create())
            {
                foreach(var row in rows.Values)
                {
                    Progress(index++,rows.Count,row.path,.7f,.30f);
                    if(row.bytes==0||bySize[row.bytes]<2)continue;
                    using(var file=File.OpenRead(row.path))
                        row.hash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
                    if(!byHash.TryGetValue(row.hash,out var group))byHash[row.hash]=group=new List<Row>();
                    row.copies=group;
                    group.Add(row);
                }
            }
            all.Clear();all.AddRange(rows.Values);
            all.Sort((a,b)=>b.bytes!=a.bytes?b.bytes.CompareTo(a.bytes):string.CompareOrdinal(a.path,b.path));
            long total=0,candidateBytes=0;int candidates=0,groups=0;
            foreach(var r in all){total+=r.bytes;if(r.Candidate){candidates++;candidateBytes+=r.bytes;}}
            foreach(var g in byHash.Values)if(g.Count>1)groups++;
            summary=$"Исходники в Assets  {all.Count}  ·  {Size(total)}      К проверке  {candidates}  ·  {Size(candidateBytes)}      Групп копий  {groups}";
            done=true;Filter();
        }
        catch(OperationCanceledException){Debug.Log("Проверка отменена. Файлы проекта сохранены без изменений.");}
        catch(Exception ex){Debug.LogException(ex);}
        finally{EditorUtility.ClearProgressBar();}
    }
    void Filter()
    {
        filtered.Clear();selected=null;page=0;scroll=detail=Vector2.zero;
        foreach(var r in all)
        {
            if(tab==0&&!r.Candidate||tab==1&&!r.Duplicate||tab==2&&r.bytes<1048576)continue;
            if(tab==4&&(!r.Png||!r.Candidate)||tab==5&&!r.Old||tab==6&&!OldSound(r))continue;
            if(query.Length>0&&r.path.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
            filtered.Add(r);
        }
    }
    static string Q(string value)=>"\""+value.Replace("\"","\"\"")+"\"";
    void Export()
    {
        string file=EditorUtility.SaveFilePanel("Отчёт по всему проекту",Directory.GetParent(Application.dataPath).FullName,
            "CastleReview_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"),"csv");
        if(string.IsNullOrEmpty(file))return;
        if(file.Replace('\\','/').StartsWith(Application.dataPath+"/",StringComparison.OrdinalIgnoreCase)||File.Exists(file))
        {EditorUtility.DisplayDialog("Отчёт","Выбери новое имя за пределами Assets.","ОК");return;}
        try
        {
            using(var writer=new StreamWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write),new UTF8Encoding(true)))
            {
                writer.WriteLine("Байты;Путь;Статус;Входящих ссылок;Откуда;Копий всего;SHA256 дубликатов;GUID");
                foreach(var r in all)
                    writer.WriteLine(r.bytes+";"+Q(r.path)+";"+r.Status+";"+r.refs.Count+";"+Q(string.Join(" | ",r.refs))+";"+
                        (r.Duplicate?r.copies.Count:1)+";"+(r.Duplicate?r.hash:"")+";"+r.guid);
            }
            EditorUtility.RevealInFinder(file);
        }
        catch(Exception ex){Debug.LogException(ex);}
    }
    static void ShowAsset(string path)
    {
        var asset=AssetDatabase.LoadMainAssetAtPath(path);
        if(asset)EditorGUIUtility.PingObject(asset);
        else if(File.Exists(path))EditorUtility.RevealInFinder(Path.GetFullPath(path));
    }
    void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling))
            if(GUILayout.Button(done?"Обновить":"Проверить проект",GUILayout.Width(155)))Scan();
        using(new EditorGUI.DisabledScope(!done))
            if(GUILayout.Button("Весь отчёт в CSV",GUILayout.Width(154)))Export();
        GUILayout.FlexibleSpace();
        GUILayout.Label("Поиск");
        var term=EditorGUILayout.TextField(query,GUILayout.Width(235));
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox("Размеры исходников до сборки. Код с составными путями и внешние пакеты могут быть не видны. Сначала проверь ссылки. Resources исключены из кандидатов PNG.",MessageType.Info);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling))
            if(GUILayout.Button("Объединить дубликаты и убрать старый замок",GUILayout.Height(29))){
                CastleCompact54.Run();
                Scan();
                GUIUtility.ExitGUI();
            }
        GUILayout.Label(summary,EditorStyles.boldLabel);
        int which=GUILayout.Toolbar(tab,filters);
        if(term!=query||which!=tab){query=term;tab=which;Filter();}
        if(done&&(tab==0||tab==4))
            EditorGUILayout.HelpBox("Это кандидаты для ручной проверки. Нажми на путь, чтобы увидеть файл. Начни со вкладок «Старые PNG» и «Старые WAV», где доступен перенос в резервную папку.",MessageType.Info);
        if(done&&tab==1)
            EditorGUILayout.HelpBox("Содержимое совпадает, но игра может использовать обе копии по разным GUID. Проверь связи каждой копии.",MessageType.Info);
        if(tab==5){
            EditorGUILayout.HelpBox("Открой и сохрани только BattleScene. Команды проверяют Painted, меняют ссылки и архивируют старые PNG вместе с .meta и копией сцены.",MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(!done||EditorApplication.isPlayingOrWillChangePlaymode)){
                if(GUILayout.Button("25 · Старый замок")){RetireOldCastle.Run();Scan();}
                if(GUILayout.Button("26 · Старый фон")){RetireOldBackground.Run();Scan();}
            }
            EditorGUILayout.EndHorizontal();
        }
        if(tab==6){
            EditorGUILayout.HelpBox("Только отключённые эффекты Test49. Для переноса дополнительно проверяются отсутствие ссылок и точное совпадение файла.",MessageType.Info);
            using(new EditorGUI.DisabledScope(!done||filtered.Count==0||EditorApplication.isPlayingOrWillChangePlaymode))
                if(GUILayout.Button("Проверить и архивировать старые WAV из списка"))ArchiveSounds();
        }
        int pages=Mathf.Max(1,(filtered.Count+PageSize-1)/PageSize);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Файлов  "+filtered.Count+"     ·     Размер по убыванию"+(tab==2?" от 1 МБ":""));
        GUILayout.FlexibleSpace();
        if(GUILayout.Button("‹",GUILayout.Width(35))&&page>0){page--;scroll=Vector2.zero;}
        GUILayout.Label((page+1)+" / "+pages);
        if(GUILayout.Button("›",GUILayout.Width(35))&&page+1<pages){page++;scroll=Vector2.zero;}
        EditorGUILayout.EndHorizontal();
        scroll=EditorGUILayout.BeginScrollView(scroll);
        for(int i=page*PageSize;i<Mathf.Min(filtered.Count,(page+1)*PageSize);i++)
        {
            var r=filtered[i];
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(Size(r.bytes),GUILayout.Width(85));
            GUILayout.Label(r.Status,GUILayout.Width(144));
            if(GUILayout.Button(new GUIContent(r.path,r.path),EditorStyles.miniButton))
            {selected=r;detail=Vector2.zero;ShowAsset(r.path);}
            GUILayout.Label(r.Duplicate?"×"+r.copies.Count:"",GUILayout.Width(38));
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
        if(selected==null){GUILayout.Label("Нажми на путь для просмотра связей и выделения в Project.");return;}
        EditorGUILayout.LabelField(selected.path,EditorStyles.boldLabel);
        string hint=selected.Old?"Используй команду на вкладке «Старые PNG». Не удаляй вручную.":
            selected.refs.Count>0?"Оставить. Ниже показаны ссылки на файл.":
            OldSound(selected)?"Проверь файл на вкладке «Старые WAV».":
            !selected.Candidate?"Оставить. Файл может загружаться автоматически или по имени.":
            "Нужна ручная проверка. Отсутствие явных ссылок не гарантирует, что файл лишний.";
        EditorGUILayout.HelpBox(hint,MessageType.Info);
        detail=EditorGUILayout.BeginScrollView(detail,GUILayout.Height(126));
        if(selected.Duplicate)
        {
            GUILayout.Label("Идентичное содержимое",EditorStyles.boldLabel);
            foreach(var r in selected.copies)if(r!=selected&&GUILayout.Button(r.path+"   ·   "+r.Status,EditorStyles.miniButton))ShowAsset(r.path);
        }
        GUILayout.Label("Прямые ссылки на этот файл  "+selected.refs.Count,EditorStyles.boldLabel);
        foreach(string path in selected.refs)if(GUILayout.Button(path,EditorStyles.miniButton))ShowAsset(path);
        EditorGUILayout.EndScrollView();
    }
}
#endif
