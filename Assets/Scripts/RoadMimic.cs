using UnityEngine;
using System.Collections.Generic;

internal sealed class RoadMimic
{
    readonly Transform body,lid,shadow,throat;
    readonly SpriteRenderer image;
    readonly MimicSurface surface;
    static Mesh lower,upper,shade,mouth;
    public readonly Transform root;
    class Shape
    {
        readonly List<Vector3> v=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> idx=new List<int>();
        static Color32 Tint(int rgb,float k=1f,byte a=255)
        {
            byte C(int n)=>(byte)Mathf.Min(255,(n&255)*k);
            return new Color32(C(rgb>>16),C(rgb>>8),C(rgb),a);
        }
        void V(Vector3 point,Color32 c){v.Add(point);colors.Add(c);}
        public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int rgb,float k=1)
        {
            int i=v.Count;
            V(a,Tint(rgb,k*.82f));V(b,Tint(rgb,k*.82f));V(c,Tint(rgb,k));V(d,Tint(rgb,k));
            idx.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
        }
        public void Patch()
        {
            for(int i=0;i<40;i++){
                Vector3 Rim(int j)=>new Vector3(.87f*Mathf.Cos(j*Mathf.PI/20),0,.64f*Mathf.Sin(j*Mathf.PI/20));
                int n=v.Count;
                V(Vector3.zero,Tint(0x180d1b,1,170));V(Rim(i),Tint(0x180d1b,1,0));V(Rim(i+1),Tint(0x180d1b,1,0));
                idx.AddRange(new[]{n,n+1,n+2});
            }
        }
        public void Block(float x,float y,float z,float w,float h,float depth,int color)
        {
            float l=x-w/2,r=x+w/2,b=y-h/2,t=y+h/2,f=z-depth/2,a=z+depth/2;
            Vector3 P(float u,float v,float s)=>new Vector3(u,v,s);
            Face(P(l,b,a),P(l,b,f),P(l,t,f),P(l,t,a),color,.69f);
            Face(P(l,b,f),P(r,b,f),P(r,t,f),P(l,t,f),color);
            Face(P(l,t,f),P(r,t,f),P(r,t,a),P(l,t,a),color,1.24f);
        }
        public void Fang(float x,float y,float sign,float len)
        {
            Vector3 l=new Vector3(x-.046f,y,-.393f),r=new Vector3(x+.046f,y,-.393f);
            Vector3 tip=new Vector3(x+.012f,y+sign*len,-.432f);
            var root=(l+r)*.5f;
            var bend=Vector3.Lerp(root,tip,.55f)+new Vector3(.009f,0,-.014f);
            Face(l,r,bend+Vector3.right*.022f,bend-Vector3.right*.022f,0xc29c70);
            Face(bend-Vector3.right*.022f,bend+Vector3.right*.022f,tip,tip,0xffedb4);
            Face(l,(l+r)*.5f,tip,tip,0xa58361);
        }
        public Mesh Finish(string name,Vector3 offset)
        {
            for(int i=0;i<v.Count;i++)v[i]+=offset;
            var mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
            mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(idx,0);
            mesh.RecalculateBounds();return mesh;
        }
    }
    static void Build()
    {
        const int iron=0x29202a,bronze=0x96704c,gold=0xe7b979;
        var s=new Shape();s.Patch();shade=s.Finish("Mimic contact",Vector3.zero);
        s=new Shape();
        s.Block(0,.216f,0,1.16f,.41f,.79f,iron);
        for(int j=0;j<3;j++)s.Block(0,.105f+j*.107f,0,1.17f,.097f,.805f,0x754028+j*0x0e0a06);
        for(int i=0;i<3;i++){
            float y=.104f+i*.107f;
            for(int j=0;j<4;j++){
                float x=-.31f+.205f*j+.03f*Mathf.Sin(7*i+j);
                float dy=.021f*Mathf.Cos(j*5+i*4);
                s.Block(x,y+dy,-.404f,.12f+.05f*Mathf.Sin(j+i),.007f,.003f,j%2==0?0x492a23:0xbd8050);
            }
        }
        foreach(float z in new[]{-.29f,.29f}){
            s.Block(-.59f,.224f,z,.038f,.352f,.081f,iron);
            s.Block(-.615f,.224f,z,.015f,.35f,.054f,bronze);
            foreach(float y in new[]{.11f,.33f})s.Block(-.634f,y,z,.028f,.036f,.036f,gold);
        }
        s.Block(0,.05f,0,1.22f,.075f,.85f,bronze);
        s.Block(0,.407f,0,1.22f,.075f,.85f,bronze);
        s.Block(0,.442f,0,1.08f,.025f,.74f,0x2d0818);
        s.Block(0,.455f,-.15f,.68f,.036f,.41f,0xa72144);
        s.Block(0,.47f,-.28f,.37f,.035f,.22f,0xed535b);
        for(int i=-4;i<=4;i++)s.Fang(.11f*i,.436f,1,.08f+.018f*(i&1));
        foreach(float x in new[]{-.48f,.48f}){
            s.Block(x,.225f,-.424f,.125f,.40f,.037f,iron);
            s.Block(x,.23f,-.45f,.091f,.39f,.02f,bronze);
            for(int j=0;j<3;j++)s.Block(x,.083f+.141f*j,-.47f,.04f,.04f,.02f,gold);
        }
        s.Block(0,.28f,-.44f,.18f,.17f,.045f,bronze);
        s.Block(0,.285f,-.47f,.048f,.09f,.012f,iron);
        lower=s.Finish("Mimic lower jaw",Vector3.zero);
        s=new Shape();
        s.Block(0,.50f,0,1.09f,1,.46f,0x240b1a);
        s.Block(0,.39f,-.24f,.80f,.78f,.02f,0x681731);
        s.Block(0,.26f,-.26f,.48f,.52f,.03f,0x2b0819);
        mouth=s.Finish("Mimic throat",Vector3.zero);
        s=new Shape();
        s.Block(0,.03f,0,1.15f,.045f,.76f,0x36091b);
        for(int j=0;j<6;j++){
            float d=.82f*Mathf.Sqrt(1-(j/6f)*(j/6f));
            s.Block(0,.11f+j*.05f,0,1.16f,.051f,d,0x723d2a+j*0x0c0a06);
            float edge=-d*.5f;
            s.Block(0,.091f+j*.05f,edge, .87f,.009f,.006f,0x502e27);
            s.Block(.11f*Mathf.Cos(j*7),.123f+j*.05f,edge,.43f,.008f,.007f,0xc38a59);
            foreach(float x in new[]{-.49f,.49f})s.Block(x,.11f+j*.05f,0,.101f,.056f,d+.041f,bronze);
        }
        s.Block(0,.065f,0,1.23f,.093f,.876f,iron);
        s.Block(0,.098f,-.445f,1.21f,.035f,.015f,gold);
        for(int i=-4;i<4;i++)s.Fang((i+.5f)*.11f,.035f,-1,i==-4||i==3?.19f:.095f);
        foreach(float x in new[]{-.25f,.25f}){
            s.Block(x,.184f,-.415f,.22f,.098f,.04f,0x210e1c);
            s.Block(x,.181f,-.44f,.134f,.056f,.018f,0xff7613);
            s.Block(x,.18f,-.454f,.037f,.058f,.012f,0xfff29a);
        }
        s.Block(0,.08f,-.47f,.16f,.215f,.063f,bronze);
        s.Block(0,.115f,-.506f,.08f,.054f,.013f,gold);
        upper=s.Finish("Mimic hinged crown",new Vector3(0,0,-.39f));
    }
    Transform Part(int slot,string name,Transform parent,Mesh mesh)
    {
        var node=new GameObject(name).transform;
        node.SetParent(parent,false);
        surface.Bind(slot,node,mesh);
        return node;
    }
    public RoadMimic()
    {
        if(!lower||!upper||!shade)Build();
        root=new GameObject("Roadside mimic").transform;
        image=root.gameObject.AddComponent<SpriteRenderer>();
        surface=root.gameObject.AddComponent<MimicSurface>();
        surface.Init(image);
        var turn=new GameObject("Perspective").transform;
        turn.SetParent(root,false);
        turn.localRotation=Quaternion.Euler(-17,26,0);
        turn.localScale=new Vector3(-1,1,1);
        shadow=Part(0,"Contact",turn,shade);
        body=Part(2,"Jaw",turn,lower);
        throat=Part(1,"Mouth",body,mouth);
        throat.localPosition=new Vector3(0,.40f,.02f);
        lid=Part(3,"Crown",body,upper);
        lid.localPosition=new Vector3(0,.49f,.39f);
    }
    internal static bool Behind(SpriteRenderer prop,bool tree,float side,float size,int layer,int order,out Vector3 at)
    {
        at=default;
        if(!prop||!prop.enabled||!prop.sprite||prop.sortingLayerID!=layer||prop.sortingOrder<=order)return false;
        Bounds b=prop.bounds;
        float dx=tree ? .49f*size+Mathf.Min(.09f*b.size.x,.12f*size) : .72f*b.extents.x+.29f*size;
        at=new Vector3(b.center.x+side*dx,b.min.y+size*(tree?.30f:.26f),0);
        return true;
    }
    public void Place(Vector3 point,float size,int layer,int order)
    {
        root.position=point;root.localScale=Vector3.one*size;
        var keep=UnityEngine.Object.FindAnyObjectByType<ForestKeep>();
        var grove=keep?keep.transform.Find("Trees"):null;
        if(grove){
            foreach(var tree in grove.GetComponentsInChildren<SpriteRenderer>()){
                if(!tree.enabled||!tree.sprite||tree.sortingLayerID!=layer)continue;
                var b=tree.bounds;
                if(point.x<b.min.x-size||point.x>b.max.x+size)continue;
                if(point.y < b.min.y+size*.08f && point.y+size*1.9f>=b.min.y)
                    order=Mathf.Max(order,tree.sortingOrder+1);
            }
        }
        image.sortingLayerID=layer;image.sortingOrder=order;
        root.gameObject.SetActive(true);
        Pose(0,-1);
    }
    public void Pose(float age,float opened)
    {
        float night=Mathf.Clamp01(KeepSky.Night+.82f*KeepSky.Eclipse);
        Color tint=Color.Lerp(new Color(1,.98f,.92f),new Color(.48f,.57f,.79f),night);
        tint=Color.Lerp(tint,new Color(.89f,.42f,.38f),Mathf.Clamp01(KeepSky.Blood)*.7f);
        image.color=tint;
        float phase=Mathf.Repeat(age,2.7f);
        float u=Mathf.Clamp01((phase-.49f)/.43f);
        float hop=4*u*(1-u);
        float twitch=Mathf.Sin(phase*27)*Mathf.Exp(-6*Mathf.Abs(phase-1.51f));
        float angle=5+2*Mathf.Sin(5*age)+8*hop+5*twitch;
        float size=1;
        if(opened>=0){
            float open=Mathf.SmoothStep(0,1,opened/.24f);
            angle=5+open*56-48*Mathf.SmoothStep(0,1,(opened-.49f)/.19f);
            hop=Mathf.Sin(Mathf.PI*Mathf.Clamp01(opened/.47f));
            size=1-Mathf.SmoothStep(0,1,(opened-.64f)/.24f);
        }
        body.localRotation=Quaternion.Euler(0,0,3*twitch+4*hop);
        body.localPosition=new Vector3(.045f*hop,.155f*hop,0);
        float weight=opened>=0?0:.045f*Mathf.Exp(-Mathf.Abs(phase-.46f)*20)+.077f*Mathf.Exp(-Mathf.Abs(phase-.94f)*23);
        body.localScale=new Vector3(1+weight*.52f-.023f*hop,1-weight+.027f*hop+.008f*Mathf.Sin(5*age),1)*size;
        shadow.localPosition=new Vector3(-.13f*KeepSky.ShadowSide,.004f,.07f);
        shadow.localScale=new Vector3(1+.14f*Mathf.Clamp01(KeepSky.ShadowLength),1,1.15f)*((1-.16f*hop)*size);
        lid.localRotation=Quaternion.Euler(angle,0,0);
        throat.localScale=new Vector3(1,.14f+.71f*Mathf.Sin(angle*Mathf.Deg2Rad),1);
        if(opened>.89f)root.gameObject.SetActive(false);
        else surface.Draw(age,opened);
    }
    public void Chomp(){KeepAudio.Play("chest");}
}

#if UNITY_EDITOR
internal static class MimicPreview38
{
    static Transform current;
    static RectTransform target;
    static void Clear()
    {
        if(target){target.SetParent(null,false);target.gameObject.SetActive(false);UnityEngine.Object.Destroy(target.gameObject);}
        if(current){current.gameObject.SetActive(false);UnityEngine.Object.Destroy(current.gameObject);}
        target=null;current=null;
    }

    [UnityEditor.MenuItem("Tools/Castle Defense/Preview Mimic")]
    static void Preview()=>Show(false);
    [UnityEditor.MenuItem("Tools/Castle Defense/Preview Mimic Behind Pine")]
    static void Pine()=>Show(true);
    static void Show(bool pine)
    {
        var game=GameStateManager.Instance;
        var cam=Camera.main;
        var ui=game?game.GetComponent<BattleResultsUI>():null;
        if(!Application.isPlaying || !game || !cam || !ui || !ui.ChestLayer){
            UnityEditor.EditorUtility.DisplayDialog("Сундук-мимик","Нажми Play в BattleScene и повтори команду.","OK");
            return;
        }
        if(game.currentState!=GameStateManager.GameState.Menu || BattleResultsUI.IsStatsOpen || HeroPanelController.IsModalOpen || CityArcherPanelController.IsModalOpen || CastleUpgradePanelController.IsModalOpen){
            UnityEditor.EditorUtility.DisplayDialog("Сундук-мимик","Вернись к замку между волнами и закрой открытые панели.","OK");
            return;
        }
        Clear();
        var mimic=new RoadMimic();
        current=mimic.root;
        var point=cam.ViewportToWorldPoint(new Vector3(.734f,.34f,-cam.transform.position.z));
        if(game.waveSpawner)point.y=game.waveSpawner.roadCenterY;
        float size=Vector3.Distance(cam.ViewportToWorldPoint(new Vector3(0,.077f,-cam.transform.position.z)),
                                   cam.ViewportToWorldPoint(new Vector3(0,0,-cam.transform.position.z)));
        int layer=0,order=-47;
        var keep=UnityEngine.Object.FindAnyObjectByType<ForestKeep>();
        if(keep){
            var hills=keep.transform.Find("Terrain/Hills");
            if(hills && hills.TryGetComponent<SpriteRenderer>(out var terrain)){
                layer=terrain.sortingLayerID;order=terrain.sortingOrder+3;
            }
        }
        if(pine){
            bool found=false;
            if(keep)foreach(string path in new[]{"Trees/Pine behind oak","Trees/Pine right","Trees/East oak"}){
                var node=keep.transform.Find(path);
                if(!node||!node.TryGetComponent<SpriteRenderer>(out var tree))continue;
                float side=cam.WorldToViewportPoint(tree.bounds.center).x>.82f?-1:1;
                if(!RoadMimic.Behind(tree,true,side,size,layer,order,out var spot))continue;
                var pos=cam.WorldToViewportPoint(spot);
                if(pos.x<.05f||pos.x>.95f||pos.y<.04f||pos.y>.8f)continue;
                point=spot;found=true;break;
            }
            if(!found){Clear();Debug.LogWarning("Нет подходящего дерева для предпросмотра.");return;}
        }
        mimic.Place(point,size,layer,order);
        Vector2 uv=cam.WorldToViewportPoint(point+Vector3.up*(size*.45f));
        target=CastleUITheme.Rect(ui.ChestLayer,"PreviewMimic38",uv,uv,-Vector2.one*49,Vector2.one*49);
        var area=CastleUITheme.ImageAt(target,Color.clear,null,true);
        var button=target.GetComponent<UnityEngine.UI.Button>();
        if(!button)button=target.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic=area;
        button.transition=UnityEngine.UI.Selectable.Transition.None;
        button.navigation=new UnityEngine.UI.Navigation{mode=UnityEngine.UI.Navigation.Mode.None};
        game.StartCoroutine(Animate(game,mimic,button));
    }

    static System.Collections.IEnumerator Animate(GameStateManager game,RoadMimic mimic,UnityEngine.UI.Button button)
    {
        float start=Time.unscaledTime;
        float opened=-1;
        button.onClick.AddListener(()=>{
            if(opened>=0 || current!=mimic.root)return;
            opened=Time.unscaledTime;
            button.interactable=false;
            mimic.Chomp();
        });
        while(current && current==mimic.root && button && game && game.currentState==GameStateManager.GameState.Menu
              && !BattleResultsUI.IsStatsOpen && !HeroPanelController.IsModalOpen && !CityArcherPanelController.IsModalOpen && !CastleUpgradePanelController.IsModalOpen)
        {
            float now=Time.unscaledTime;
            if(opened>=0 && now-opened>=.91f)break;
            mimic.Pose(now-start,opened<0?-1:now-opened);
            yield return null;
        }
        if(current==mimic.root)Clear();
    }
}
#endif
