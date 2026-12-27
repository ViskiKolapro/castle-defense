using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Optional measurement in Editor and player. Display only after the sample.
public sealed class FrameSample:MonoBehaviour
{
    readonly float[] times=new float[8192];
    int count,gc;
    double begin;
    bool running;
    string speed;
    GameObject output;
    void Update(){
        bool key=false;
#if ENABLE_INPUT_SYSTEM
        key=Keyboard.current!=null&&Keyboard.current.f9Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        key=Input.GetKeyDown(KeyCode.F9);
#endif
        double now=Time.realtimeSinceStartupAsDouble;
        if(key){
            if(output)Destroy(output);
            count=0;begin=now;running=true;gc=System.GC.CollectionCount(0);
            speed=Time.timeScale.ToString("0.#");return;
        }
        if(!running)return;
        times[count++]=1000*Time.unscaledDeltaTime;
        if(now-begin<5&&count<times.Length)return;
        running=false;
        System.Array.Sort(times,0,count);
        string text=$"×{speed}   {count/(now-begin):F1} FPS   p95 {times[(count-1)*95/100]:F1} ms   max {times[count-1]:F1} ms   GC {System.GC.CollectionCount(0)-gc}   VSync {QualitySettings.vSyncCount}   limit {Application.targetFrameRate}";
        Debug.Log("Test04 "+text);
        output=new GameObject("Frame times",typeof(RectTransform),typeof(Canvas));
        var c=output.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=30000;
        var r=CastleUITheme.Rect(c.transform,"Result",new Vector2(.14f,.14f),new Vector2(.86f,.21f),Vector2.zero,Vector2.zero);
        CastleUITheme.ImageAt(r,new Color(0,0,0,.84f));
        var label=CastleUITheme.Rect(r,"Text",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        CastleUITheme.Label(label,"Data",text,20,Color.white).raycastTarget=false;
        Destroy(output,9f);
    }
    void OnDestroy(){if(output)Destroy(output);}
}
