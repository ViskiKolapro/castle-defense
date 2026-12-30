using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(-9000)]
public class SpellAim:MonoBehaviour
{
    static SpellAim current;
    static int consumed=-1;
    public static bool Busy=>current || consumed==Time.frameCount;
    Hero hero;
    Camera cam;
    Material dim;
    Rect limits,iceRoad;
    Vector2 size,at;
    float speed;
    int opened;
    bool rectangle;
    public static bool Begin(Hero h)
    {
        var c=Castle.BattleCastle;
        var g=GameStateManager.Instance;
        if(WaveSpawner.FinalScene||Busy||!c||!h||!h.isInstalled||!h.isPurchased||!Camera.main||Time.timeScale<=0||!g||g.currentState!=GameStateManager.GameState.Battle)return false;
        if(EnemyRoster.All.Length==0||(g.waveSpawner&&!g.waveSpawner.IsWaveActive))return false;
        var road=IceMageCombat.Road(c);
        Rect bounds=road;Vector2 radius;bool box=false;
        if(h.IsVoid){if(!h.VoidUnit||!h.VoidUnit.Ready)return false;radius=VoidSummoner.Radius;}else if(h.IsStorm){
            var z=h.Storm;
            if(!z||!z.CanCast||z.Stage==2)return false;
            box=z.Stage==3;radius=box?road.size*new Vector2(.125f,.5f):StormMage.Radius;
            if(box)bounds=Rect.MinMaxRect(road.xMin+radius.x,road.center.y,road.xMax-radius.x,road.center.y);
        }else if(h.IsIceMage){
            var ice=h.Ice;
            if(!ice||!ice.CanAim)return false;
            var form=ice.Stats;box=form.Strip;radius=form.Radius;
            if(box){
                radius=new Vector2(road.width*.5f,Mathf.Min(radius.y,road.height*.5f));
                bounds=Rect.MinMaxRect(road.center.x,road.yMin+radius.y,road.center.x,road.yMax-radius.y);
            }
        }else{
            if(!h.FireMagic||!h.FireMagic.Aim(out radius,out bounds,out box))return false;
        }
        var shader=Resources.Load<Shader>("StormMage/Aim");
        if(!shader||!shader.isSupported){Debug.LogError("StormMage/Aim shader missing");return false;}
        var root=new GameObject("SpellAim",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
        var a=root.AddComponent<SpellAim>();
        a.iceRoad=road;a.hero=h;a.size=radius;a.limits=bounds;a.cam=Camera.main;a.rectangle=box;
        var r=CastleUITheme.Rect(root.transform,"Mask",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var img=r.gameObject.AddComponent<RawImage>();
        img.material=a.dim=new Material(shader);
        img.raycastTarget=true;
        var hint=CastleUITheme.Rect(root.transform,"Hint",new Vector2(.2f,.04f),new Vector2(.8f,.1f),Vector2.zero,Vector2.zero);
        CastleUITheme.Label(hint,"Keys","ЛКМ — применить     •     ПКМ / Esc — отменить",22,Color.white);
        a.opened=Time.frameCount;a.speed=Time.timeScale;
        current=a;Time.timeScale=0;a.Update();
        return true;
    }
    void Update(){
        var game=GameStateManager.Instance;
        if(!hero||!cam||!game||game.currentState!=GameStateManager.GameState.Battle||!hero.isInstalled||
           (game.waveSpawner&&!game.waveSpawner.IsWaveActive)){Finish(false);return;}
#if ENABLE_INPUT_SYSTEM
        var mouse=Mouse.current;
        if(mouse==null){Finish(false);return;}
        Vector2 pos=mouse.position.ReadValue();
        bool confirm=mouse.leftButton.wasPressedThisFrame;
        bool cancel=mouse.rightButton.wasPressedThisFrame||(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame);
#else
        Vector2 pos=Input.mousePosition;
        bool confirm=Input.GetMouseButtonDown(0),cancel=Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.Escape);
#endif
        var p=cam.ScreenToWorldPoint(new Vector3(pos.x,pos.y,-cam.transform.position.z));
        at=new Vector2(Mathf.Clamp(p.x,limits.xMin,limits.xMax),Mathf.Clamp(p.y,limits.yMin,limits.yMax));
        if(!rectangle&&!hero.IsIceMage)at=IceMageCombat.WallLimit(at,iceRoad,size.x);
        Vector2 preview=at,extent=size;
        if(hero.IsIceMage)preview=IceMageCombat.FitIce(iceRoad,at,ref extent,rectangle);
        Vector2 center=cam.WorldToScreenPoint(preview);
        Vector2 reach=(Vector2)cam.WorldToScreenPoint(preview+extent)-center;
        dim.SetVector("_Area",new Vector4(center.x/Screen.width,center.y/Screen.height,reach.x/Screen.width,reach.y/Screen.height));
        dim.SetFloat("_Box",rectangle?1:0);
        if(Time.frameCount!=opened&&(cancel||confirm))Finish(confirm&&!cancel);
    }
    void Finish(bool cast){
        if(current!=this)return;
        consumed=Time.frameCount;
        gameObject.SetActive(false);
        Destroy(gameObject);
        if(cast&&hero)hero.CastAimed(at);
    }
    void OnApplicationFocus(bool focus){if(!focus)Finish(false);}
    void OnDisable(){
        if(current!=this)return;
        current=null;
        var g=GameStateManager.Instance;
        if(Time.timeScale==0 && (!g||g.currentState==GameStateManager.GameState.Battle))Time.timeScale=speed;
        if(dim)Destroy(dim);
    }
}
