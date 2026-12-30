using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class KeepSoundDesk:EditorWindow {
    const string MixPath="Assets/Resources/KeepAudio/Mix.json";
    KeepMix draft;
    Vector2 scroll;
    string filter="";
    bool solo=true,onlyChanged;
    static readonly System.Collections.Generic.HashSet<string> Changed=new System.Collections.Generic.HashSet<string>{
        "wind"
    };
    static void Outline(Rect r){
        Color gold=new Color(.90f,.66f,.26f);
        EditorGUI.DrawRect(new Rect(r.x,r.y,r.width,1),gold);
        EditorGUI.DrawRect(new Rect(r.x,r.yMax-1,r.width,1),gold);
        EditorGUI.DrawRect(new Rect(r.x,r.y,1,r.height),gold);
        EditorGUI.DrawRect(new Rect(r.xMax-1,r.y,1,r.height),gold);
    }
    KeepAudio audition;
    int oldMusic,oldEffects;
    KeepMix previous;
    [MenuItem("Tools/Castle Defense/Audio Studio")]
    static void Open(){GetWindow<KeepSoundDesk>("Звук замка").minSize=new Vector2(520,490);}
    void OnEnable(){draft=KeepMix.Read();}
    void OnDisable(){Release();}
    void Release(){
        if(audition){
            audition.StopPreview();audition.mix=previous;
            audition.Levels(oldMusic,oldEffects);
        }
        audition=null;
    }
    void Apply(KeepAudio bus){
        if(!bus)return;
        if(audition!=bus){
            audition=bus;oldMusic=bus.Music;oldEffects=bus.Effects;previous=bus.mix;
        }
        bus.mix=draft;bus.Levels(draft.music,draft.effects);
    }
    void OnGUI(){
        var bus=KeepAudio.Live;
        EditorGUILayout.LabelField("Первый запуск · проценты",EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        draft.music=EditorGUILayout.IntSlider("Музыка",draft.music,0,200);
        draft.effects=EditorGUILayout.IntSlider("Звуки игры",draft.effects,0,200);
        draft.menuGain=EditorGUILayout.IntSlider("Уровень меню",draft.menuGain,0,200);
        draft.battleGain=EditorGUILayout.IntSlider("Уровень боя",draft.battleGain,0,200);
        if(EditorGUI.EndChangeCheck())Apply(bus);
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("Сохранить для сборки")){
            File.WriteAllText(MixPath,JsonUtility.ToJson(draft,true));
            AssetDatabase.ImportAsset(MixPath);
            if(audition)previous=KeepMix.Read();
        }
        if(GUILayout.Button("Вернуть из файла")){draft=KeepMix.Read();Apply(bus);}
        GUILayout.EndHorizontal();
        EditorGUILayout.HelpBox("Персональная громкость игрока имеет приоритет. Для прослушивания запусти BattleScene в Play Mode. Звуки не запускают атаки.",MessageType.Info);
        using(new EditorGUI.DisabledScope(!bus)){
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Меню")){Apply(bus);bus.StopPreview();bus.ForceTrack=0;}
            if(GUILayout.Button("Бой")){Apply(bus);bus.StopPreview();bus.ForceTrack=1;}
            if(GUILayout.Button("Вернуться к игре"))Release();
            GUILayout.EndHorizontal();
            if(GUILayout.Button(bus&&bus.WindOnly?"Вернуть все звуки":"Слушать только ветер в игре")){
                if(bus.WindOnly)Release();
                else{Apply(bus);bus.MonitorWind(true);}
            }
            solo=EditorGUILayout.ToggleLeft("При прослушивании эффекта отключать фон",solo);
        }
        onlyChanged=EditorGUILayout.ToggleLeft("Только изменённые в Test53 · золотая рамка",onlyChanged);
        {
            filter=EditorGUILayout.TextField("Поиск звука",filter);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            for(int i=0;i<KeepAudio.Library.Length;i++){
                var c=KeepAudio.Library[i];
                if(c.title.IndexOf(filter,System.StringComparison.OrdinalIgnoreCase)<0&&c.key.IndexOf(filter,System.StringComparison.OrdinalIgnoreCase)<0)continue;
                bool changed=Changed.Contains(c.key);
                if(onlyChanged&&!changed)continue;
                Rect row=EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(c.title,GUILayout.MinWidth(135));
                int old=draft.Gain(c.key);
                int trim=Mathf.RoundToInt(GUILayout.HorizontalSlider(old,0,200,GUILayout.Width(92)));
                trim=Mathf.Clamp(EditorGUILayout.IntField(trim,GUILayout.Width(48)),0,200);
                GUILayout.Label("%",GUILayout.Width(18));
                if(old!=trim){draft.Set(c.key,trim);Apply(bus);}
                using(new EditorGUI.DisabledScope(!bus))if(GUILayout.Button("Слушать",GUILayout.Width(95))){
                    Apply(bus);bus.Solo=solo;bus.Listen(i);
                }
                EditorGUILayout.EndHorizontal();
                if(changed&&Event.current.type==EventType.Repaint)Outline(row);
                GUILayout.Space(2);
            }
            EditorGUILayout.EndScrollView();
        }
    }
    [MenuItem("Tools/Castle Defense/Check Test53")]
    static void Check(){
        int errors=0;
        foreach(var c in KeepAudio.Library){
            var clip=Resources.Load<AudioClip>("KeepAudio/FX/"+c.key);
            if(!clip||clip.length<=0){Debug.LogError("Звук не найден: "+c.key);errors++;}
        }
        foreach(string name in new[]{"Menu","Battle"})
            if(Resources.LoadAll<AudioClip>("KeepAudio/"+name).Length==0){Debug.LogError("Пустой плейлист: "+name);errors++;}
        if(!Resources.Load<TextAsset>("KeepAudio/Mix")||!KeepAudio.Icon(15)){Debug.LogError("Нет настроек или значков");errors++;}
        Debug.Log("Test53 · Звуков: "+KeepAudio.Library.Length+" · Ошибок: "+errors);
    }
}

internal sealed class KeepTrackImporter:AssetPostprocessor {
    void OnPreprocessAudio(){
        if(!assetPath.StartsWith("Assets/Resources/KeepAudio/Menu/")&&!assetPath.StartsWith("Assets/Resources/KeepAudio/Battle/"))return;
        var importer=(AudioImporter)assetImporter;
        var options=importer.defaultSampleSettings;
        options.loadType=AudioClipLoadType.Streaming;
        importer.defaultSampleSettings=options;
    }
}
