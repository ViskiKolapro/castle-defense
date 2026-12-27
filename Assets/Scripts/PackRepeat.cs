using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class PackRepeat:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
{
    public System.Action purchase;
    bool holding,repeated;
    float next;
    int steps;
    Button button;
    void Awake(){button=GetComponent<Button>();}
    public void OnPointerDown(PointerEventData e){
        if(e.button!=PointerEventData.InputButton.Left||!button.IsInteractable())return;
        holding=true;repeated=false;steps=0;next=Time.unscaledTime+.35f;
    }
    public void OnPointerUp(PointerEventData e){holding=false;}
    public void OnPointerExit(PointerEventData e){holding=false;}
    void OnApplicationFocus(bool focus){if(!focus)holding=false;}
    void OnDisable(){holding=false;}
    public void Click(){if(!repeated)purchase?.Invoke();repeated=false;}
    void Update(){
        if(!holding||Time.unscaledTime<next)return;
        if(!button.IsInteractable()){holding=false;return;}
        repeated=true;steps++;
        float rate=steps<=6?3+steps:Mathf.Min(20,9*Mathf.Pow(1.24f,Mathf.Min(steps-6,5)));
        next=Time.unscaledTime+1/rate;
        purchase?.Invoke();
    }
}
