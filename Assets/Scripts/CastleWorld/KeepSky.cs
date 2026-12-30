using UnityEngine;

public sealed class KeepSky
{
    const string Key="CastleDefense.Sky.PlayedSeconds.v1";
    const int Cycle=600*31*15;
    static double start,offset,nextSave,previewStart,previewAt;
    static bool preview;
    static double previewRate=1,previewLength=35;
    public static bool Previewing=>preview;
    public static float Night,Light,Blood,Eclipse,ShadowSide,ShadowLength;
    readonly GameObject disc;
    readonly Material ink;
    readonly Mesh mesh;
    readonly MeshRenderer renderer;
    static double Played=>offset+Time.timeAsDouble-start;
    internal static void ResetClock()
    {
        start=Time.timeAsDouble;
        double value;
        if(!double.TryParse(PlayerPrefs.GetString(Key,"0"),System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,out value)||!(value>=0 && value<Cycle))value=0;
        offset=value;preview=false;nextSave=Time.unscaledTimeAsDouble+60;
        Night=Light=Eclipse=Blood=0;ShadowLength=ShadowSide=1;
    }
    internal static void Save(bool flush=true)
    {
        PlayerPrefs.SetString(Key,(System.Math.Max(0,Played)%Cycle).ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
        if(flush)PlayerPrefs.Save();
        nextSave=Time.unscaledTimeAsDouble+60;
    }
#if UNITY_EDITOR
    public static string TestName {get;private set;}
    static bool followWithMoon;
    public static double Calendar=>Played%Cycle;
    public static double Shown=>preview?previewAt+(Time.unscaledTimeAsDouble-previewStart)*previewRate:Calendar;
    public static double NextPeak(double seconds,int interval,double peak){
        double period=interval*600d;
        return ((interval-1)*600d+peak-seconds%period+period)%period;
    }
    internal static void Preview(double seconds)=>Begin(seconds,1,35,"Переход");
    static void Begin(double at,double speed,double duration,string label){
        if(!Application.isPlaying||!CastleWorld.SkyReady){
            Debug.LogWarning("Запусти BattleScene в Play и проверь камеру и шейдер неба.");return;
        }
        followWithMoon=false;preview=true;previewAt=at;previewRate=speed;previewLength=duration;
        previewStart=Time.unscaledTimeAsDouble;TestName=label;
        Debug.Log("Тест неба · "+label+" · выход через Tools → Castle Defense → Forest Keep → 29");
    }
    [UnityEditor.MenuItem("Tools/Castle Defense/Forest Keep/27 - Preview eclipse")]
    public static void TestSun()=>Begin(14*600+150,0,double.PositiveInfinity,"Пик затмения");
    [UnityEditor.MenuItem("Tools/Castle Defense/Forest Keep/28 - Preview blood moon")]
    public static void TestRed()=>Begin(30*600+450,0,double.PositiveInfinity,"Кровавая луна");
    [UnityEditor.MenuItem("Tools/Castle Defense/Forest Keep/29 - Resume saved sky")]
    public static void Resume()=>preview=false;
    [UnityEditor.MenuItem("Tools/Castle Defense/Forest Keep/30 - Preview full moon")]
    public static void TestMoon()=>Begin(14*600+450,0,double.PositiveInfinity,"Полнолуние");
    [UnityEditor.MenuItem("Tools/Castle Defense/Forest Keep/31 - Play eclipse")]
    public static void Transit()=>Begin(14*600,15,21,"Затмение ×15");
    public static void Moonrise()=>Begin(30*600+300,15,21,"Кровавая ночь ×15");
    public static void Sequence(){Begin(14*600,15,21,"Оба события");followWithMoon=preview;}
#endif
    internal bool Ready=>renderer&&ink;

    internal KeepSky(Transform parent)
    {
        var shader=Resources.Load<Shader>("CastleWorld/KeepCelestial");
        if(!shader||!shader.isSupported){Debug.LogWarning("KeepCelestial shader unavailable");return;}
        disc=new GameObject("Sun and moon");
        disc.transform.SetParent(parent,false);
        mesh=new Mesh{name="Sky disc"};
        mesh.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(-.5f,.5f),new Vector3(.5f,.5f),new Vector3(.5f,-.5f)};
        mesh.triangles=new[]{0,1,2,0,2,3};
        disc.AddComponent<MeshFilter>().sharedMesh=mesh;
        renderer=disc.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.sortingOrder=-46;
        ink=new Material(shader){hideFlags=HideFlags.DontSave};
        renderer.sharedMaterial=ink;
    }
    internal void Hide(){if(renderer)renderer.enabled=false;}
    internal void Dispose(){if(ink)Object.Destroy(ink);if(mesh)Object.Destroy(mesh);if(disc)Object.Destroy(disc);}
    internal void Tick(Camera camera,bool show)
    {
        double now=Time.unscaledTimeAsDouble;
        if(now>=nextSave)Save(false);
        if(preview && now-previewStart>=previewLength){
#if UNITY_EDITOR
            if(followWithMoon){preview=false;Moonrise();}
            else
#endif
            preview=false;
        }
        double seconds=preview?previewAt+(now-previewStart)*previewRate:Played%Cycle;
        int day=1+(int)(seconds/600);
        int lunar=1+(day-1)%31;
        float clock=(float)(seconds%600);
        bool moon=clock>=300;
        float time=moon?clock-300:clock;
        float blend=Mathf.SmoothStep(0,1,(time-280)/20);
        Night=moon?1-blend:blend;
        float phase=2*Mathf.PI*lunar/30f;
        Light=lunar==31?.73f:.5f-.5f*Mathf.Cos(phase);
        bool red=moon&&lunar==31, solar=!moon&&day%15==0;
        bool hold=red||solar;
        float fade=hold?1-Mathf.SmoothStep(0,1,(time-292)/8):1;
        float intensity=Mathf.SmoothStep(0,1,time/150);
        Blood=red?(.18f+.82f*intensity)*fade:0;
        float transit=solar?Mathf.SmoothStep(-1,0,(time-150)/10):2;
        Eclipse=solar?Mathf.SmoothStep(0,1,1+transit)*(1-blend):0;
        float u=hold?Mathf.Min(.5f,time/300):time/300;
        float a=2*u-1;
        float side=a*(.40f+.60f*a*a);
        float x=.455f+(a<0?.52f:.61f)*side+.007f*a*a*ForestKeep.SkyWind;
        float arc=Mathf.Sin(u*Mathf.PI);
        ShadowSide=Mathf.Clamp((.5f-x)*3.6f,-1.15f,1.15f);
        ShadowLength=1.27f-.54f*arc;
        if(!renderer)return;
        renderer.enabled=show;
        if(!show)return;
        float y=.954f-.14f*side*side;
        Vector3 p=camera.ViewportToWorldPoint(new Vector3(x,y,-camera.transform.position.z));
        disc.transform.position=p;
        disc.transform.localScale=Vector3.one*(camera.orthographicSize*.46f);
        if(red)fade*=.63f+.37f*intensity;
        ink.SetVector("_Sky",new Vector4(moon?1:0,phase,red?1:0,fade));
        ink.SetVector("_Transit",new Vector4(transit,Eclipse,arc,(float)(now%3600)));
    }
}
