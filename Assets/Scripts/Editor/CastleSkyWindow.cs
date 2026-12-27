#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public sealed class CastleSkyWindow:EditorWindow
{
    [MenuItem("Tools/Castle Defense/Sky events")]
    static void Open(){
        var window=GetWindow<CastleSkyWindow>("События неба");
        window.minSize=new Vector2(375,485);
        window.Show();
    }
    void OnInspectorUpdate(){Repaint();}
    static string TimeText(double seconds){
        int n=Mathf.Max(0,(int)System.Math.Ceiling(seconds));
        return $"{n/3600:00}:{n/60%60:00}:{n%60:00}";
    }
    void OnGUI(){
        EditorGUILayout.Space();
        GUILayout.Label("Календарь игры",EditorStyles.boldLabel);
        if(!EditorApplication.isPlaying||!CastleWorld.SkyReady){
            EditorGUILayout.HelpBox("Открой BattleScene и нажми Play. Для показа нужна активная ортографическая камера и шейдер KeepCelestial.",MessageType.Info);
            return;
        }
        double t=KeepSky.Calendar;
        int day=1+(int)(t/600);
        double s=t%600;
        EditorGUILayout.LabelField("День цикла",day+" / 465");
        EditorGUILayout.LabelField(s<300?"День":"Ночь",TimeText(s%300)+" / 00:05:00");
        EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false,18),(float)(s/600),"Сутки");
        EditorGUILayout.LabelField("До пика затмения",TimeText(KeepSky.NextPeak(t,15,150)));
        EditorGUILayout.LabelField("До кровавой ночи",TimeText(KeepSky.NextPeak(t,31,300)));
        if(day%15==0&&s>=150&&s<300)GUILayout.Label("Сейчас затмение",EditorStyles.boldLabel);
        if(day%31==0&&s>=300)GUILayout.Label("Сейчас кровавая ночь",EditorStyles.boldLabel);
        EditorGUILayout.Space();
        GUILayout.Label("Тест в Game",EditorStyles.boldLabel);
        if(EditorApplication.isPaused)EditorGUILayout.HelpBox("Сними паузу редактора для обновления кадра.",MessageType.Warning);
        if(GUILayout.Button("Показать оба события подряд",GUILayout.Height(32)))KeepSky.Sequence();
        if(GUILayout.Button("Затмение за 21 с"))KeepSky.Transit();
        if(GUILayout.Button("Кровавая ночь за 21 с"))KeepSky.Moonrise();
        if(GUILayout.Button("Удерживать пик затмения"))KeepSky.TestSun();
        if(GUILayout.Button("Удерживать кровавую луну"))KeepSky.TestRed();
        if(GUILayout.Button("Удерживать обычное полнолуние"))KeepSky.TestMoon();
        if(GUILayout.Button("Вернуть обычное небо",GUILayout.Height(27)))KeepSky.Resume();
        EditorGUILayout.HelpBox(KeepSky.Previewing?KeepSky.TestName+" · День "+(1+(int)(KeepSky.Shown/600))+
            "\nЗатмение "+KeepSky.Eclipse.ToString("P0")+" · Кровавая луна "+(KeepSky.Blood.ToString("P0")):
            "Обычный календарь. Тест меняет только изображение. Время игры продолжает идти.",MessageType.Info);
    }
}
#endif
