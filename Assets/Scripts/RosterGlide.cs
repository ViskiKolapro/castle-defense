using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(ScrollRect))]
public sealed class RosterGlide:MonoBehaviour,IScrollHandler,IBeginDragHandler,IPointerDownHandler {
    ScrollRect list;
    float goal,speed;
    bool wheel;
    void Awake(){list=GetComponent<ScrollRect>();}
    void OnDisable(){Stop();}
    public void Stop(){wheel=false;speed=0;}
    public void OnPointerDown(PointerEventData e)=>Stop();
    public void OnBeginDrag(PointerEventData e)=>Stop();
    float MaxY()=>Mathf.Max(0,list.content.rect.height-(list.viewport?list.viewport:(RectTransform)list.transform).rect.height);
    public void OnScroll(PointerEventData e){
        if(!list||!list.content||!list.vertical||!list.isActiveAndEnabled)return;
        float delta=e.scrollDelta.y;
        if(Mathf.Approximately(delta,0))return;
        if(!wheel)goal=list.content.anchoredPosition.y;
        list.StopMovement();wheel=true;
        goal=Mathf.Clamp(goal-45f*Mathf.Clamp(delta,-4,4),0,MaxY());
    }
    void Update(){
        if(!wheel||!list.content)return;
        var p=list.content.anchoredPosition;
        goal=Mathf.Clamp(goal,0,MaxY());
        p.y=Mathf.SmoothDamp(p.y,goal,ref speed,.104f,2300,Time.unscaledDeltaTime);
        if(Mathf.Abs(goal-p.y)<.12f){p.y=goal;Stop();}
        list.content.anchoredPosition=p;
    }
}
