using UnityEngine;
using UnityEngine.Rendering;

// Rigid cutouts in compact, back-to-front quads. No bone weights or collider changes.
public sealed class BattleParts:MonoBehaviour {
    static readonly int[,] cells={
        {53,32,323,205},{489,51,232,175},{862,26,210,214},{1234,31,181,209},
        {36,289,347,196},{489,296,238,178},{891,301,136,182},{1265,300,139,183},
        {49,575,319,160},{443,517,293,239},{812,517,286,241},{1216,586,234,150},
        {79,800,228,198},{506,830,146,133},{800,844,315,109},{1277,832,131,143},
        {76,53,236,265},{387,56,259,228},{680,74,279,222},{1088,61,154,236},{1353,79,197,205},
        {61,356,251,271},{390,371,233,201},{674,379,266,214},{1042,352,200,283},{1366,402,173,196},
        {158,667,79,272},{376,752,244,90},{702,745,195,137},{1069,718,136,187}
    };
    static Texture2D atlas;
    static Material paint;
    static Rect[] uvBox;
    static bool failed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetArt(){
        if(atlas)Destroy(atlas);
        if(paint)Destroy(paint);
        failed=false;uvBox=null;
    }
    internal static bool Ready(){
        if(paint&&atlas)return true;
        if(failed)return false;
        failed=true;
        var shader=Resources.Load<Shader>("ForestKeep/OrcSkin");
        if(!shader||!shader.isSupported)return false;
        var a=new Texture2D[2];
        try{
            for(int i=0;i<2;i++){
                var file=Resources.Load<TextAsset>("RoadParts/"+(i==0?"Wild":"Guard"));
                if(!file)return false;
                a[i]=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!a[i].LoadImage(file.bytes,false))return false;
                if(a[i].width!=(i==0?1536:1619)||a[i].height!=(i==0?1024:971))return false;
            }
            atlas=new Texture2D(2,2,TextureFormat.RGBA32,true);
            Rect[] packed=atlas.PackTextures(a,12,2048,true);
            if(packed==null||packed.Length!=2)return false;
            atlas.filterMode=FilterMode.Trilinear;atlas.wrapMode=TextureWrapMode.Clamp;
            atlas.mipMapBias=-.55f;
            uvBox=new Rect[cells.GetLength(0)];
            for(int id=0;id<uvBox.Length;id++){
                int i=id<16?0:1;var r=packed[i];
                float x=r.width/a[i].width,y=r.height/a[i].height;
                uvBox[id]=new Rect(r.x+(cells[id,0]-3)*x,r.yMax-(cells[id,1]+cells[id,3]+3)*y,
                    (cells[id,2]+6)*x,(cells[id,3]+6)*y);
            }
            paint=new Material(shader){mainTexture=atlas};
            failed=false;return true;
        }finally{foreach(var t in a)if(t)Destroy(t);}
    }
    Mesh mesh;
    MeshRenderer ink;
    SpriteRenderer arrow;
    MaterialPropertyBlock block;
    readonly int[] ids=new int[8];
    readonly Vector3[] points=new Vector3[32];
    readonly Vector2[] uv=new Vector2[32];
    int used;
    float gait,clock;
    Color last=Color.white;
    bool updateUV;
    internal static BattleParts Attach(SpriteRenderer host,float size,int order=0){
        if(!Ready())return null;
        var go=new GameObject("Moving parts");go.layer=host.gameObject.layer;
        go.transform.SetParent(host.transform,false);
        go.transform.localScale=Vector3.one*size;
        var b=go.AddComponent<BattleParts>();
        b.mesh=new Mesh{name="Character cutouts"};b.mesh.MarkDynamic();
        b.mesh.vertices=b.points;
        var triangles=new int[48];
        for(int i=0;i<8;i++){
            b.ids[i]=-1;int j=6*i,p=4*i;
            triangles[j]=p;triangles[j+1]=p+2;triangles[j+2]=p+1;
            triangles[j+3]=p;triangles[j+4]=p+3;triangles[j+5]=p+2;
        }
        b.mesh.triangles=triangles;b.mesh.bounds=new Bounds(Vector3.zero,Vector3.one*5);
        go.AddComponent<MeshFilter>().sharedMesh=b.mesh;
        var r=b.ink=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=paint;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.sortingLayerID=host.sortingLayerID;r.sortingOrder=order;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        host.forceRenderingOff=true;
        return b;
    }
    void OnDestroy(){if(mesh)Destroy(mesh);}
    internal void Tint(Color c){
        if(last==c)return;
        if(block==null)block=new MaterialPropertyBlock();
        block.SetColor("_OrcTint",c);ink.SetPropertyBlock(block);last=c;
    }
    void Piece(int id,float x,float y,float h,float angle=0,float px=.5f,float py=.5f,bool flip=false){
        int j=used*4;
        int key=flip?id+100:id;
        if(ids[used]!=key){
            ids[used]=key;updateUV=true;
            Rect r=uvBox[id];float l=flip?r.xMax:r.xMin,u=flip?r.xMin:r.xMax;
            uv[j]=new Vector2(l,r.yMin);uv[j+1]=new Vector2(u,r.yMin);
            uv[j+2]=new Vector2(u,r.yMax);uv[j+3]=new Vector2(l,r.yMax);
        }
        float rad=angle*Mathf.Deg2Rad,c=Mathf.Cos(rad),s=Mathf.Sin(rad);
        float w=h*(cells[id,2]+6)/(cells[id,3]+6);
        var right=new Vector3(c*w,s*w,0);var up=new Vector3(-s*h,c*h,0);
        points[j]=new Vector3(x,y,0)-right*px-up*py;
        points[j+1]=points[j]+right;points[j+2]=points[j+1]+up;points[j+3]=points[j]+up;
        used++;
    }
    void Commit(){
        for(int j=used*4;j<points.Length;j++)points[j]=Vector3.zero;
        mesh.SetVertices(points,0,points.Length,MeshUpdateFlags.DontRecalculateBounds);
        if(updateUV){mesh.uv=uv;updateUV=false;}
        used=0;
    }
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    void Walk(bool moving,float dt){
        clock+=dt;
        gait=Mathf.MoveTowards(gait,moving?1:0,dt*12);
    }
    // Move the support foot against travel. Only lift the returning foot.
    void Foot(int id,float phase,float x,float height,float travel,float lift,float dir,float extra=0){
        float p=Mathf.Repeat(phase,1),f=p<.5f?1-4*p:2*Ease(.5f,1,p)-1;
        float air=p<.5f?0:Mathf.Sin((p-.5f)*6.283185f);
        float a=dir*f*gait;
        float tilt=a*17+extra;
        float px=id==15?.43f:id==20||id==25?.59f:.48f;
        Piece(id,x+travel*a,.006f+air*lift*gait+Mathf.Abs(tilt)*.00155f,height,tilt,px,.025f);
    }
    internal void Orc(bool tank,float dt,float phase,bool moving,float wind,float hit,float hurt,float struggle,bool kick){
        Walk(moving,dt);
        int i=tank?21:16;
        float sway=Mathf.Sin(phase*6.283185f)*gait;
        float x=.035f*wind-.07f*hit+.04f*hurt;
        float y=.502f+.023f*sway*sway+.008f*Mathf.Sin(clock*3.6f+phase*6.28f)-.025f*hit;
        float lean=2*sway-5*wind+8*hit-4*hurt;
        float swing=kick?0:hit,load=kick?0:wind;
        Foot(i+4,phase+.5f,.067f+.77f*x,.377f,.094f,.066f,-1);
        if(!tank)Piece(19,x+.121f,y+.112f,.357f,15+15*sway-62*struggle,.68f,.86f);
        Foot(i+4,phase,-.126f-(kick?.053f*hit:0),.384f,.094f,.066f,-1,kick?-51*hit-21*wind:0);
        Piece(i,x,y,.465f,lean);
        Piece(i+1,x-.106f,y+.241f,tank?.414f:.425f,lean*.63f-3*hurt+2*sway);
        Piece(i+2,x-.118f-.05f*swing,y+.129f,.383f,lean+8*sway-65*load+9*swing-82*struggle,.83f,.86f);
        if(tank)Piece(24,x+.226f-.094f*hurt,y-.043f,.685f,-5+5*sway+9*wind-8*hit+14*hurt);
        Commit();
    }
    internal void Animal(int kind,float phase,bool moving,float age,float wing,float dt){
        Walk(moving,dt);
        float wind=Ease(0,.15f,age)*(1-Ease(.15f,.225f,age));
        float hit=Ease(.15f,.218f,age)*(1-Ease(.26f,.49f,age));
        if(kind==2){
            float beat=Mathf.Sin(wing*6.283185f);
            float sweep=46-53*beat;
            Piece(10,.02f,.044f,.81f,sweep-34,.84f,.155f,true);
            Piece(11,-.32f,.025f,.273f,-8+6*beat+8*hit,.94f,.68f);
            Piece(8,0,0,.48f);
            Piece(9,.08f,.065f,.87f,sweep+13,.88f,.15f);
            Commit();return;
        }
        bool bear=kind==0;
        int i=bear?0:4;
        // Pace: both legs on one side share a clock. The other pair is half a cycle away.
        float swing=Mathf.Sin(phase)*gait;
        float air=Mathf.Cos(phase)*gait;
        float nearLift=Mathf.Max(0,air),farLift=Mathf.Max(0,-air);
        float load=Ease(0,.14f,age)*(1-Ease(.14f,.225f,age));
        float drive=Ease(.14f,.218f,age)*(1-Ease(.24f,.43f,age));
        float lean=bear?.062f*drive-.034f*load:.019f*load-.032f*drive;
        float tilt=(bear?4f*load-4f*drive:-2f*load+2.7f*drive)+.85f*swing;
        float roll=.011f*air*air+.005f*Mathf.Sin(clock*3);
        float y=(bear?.616f:.621f)+roll+(bear?.012f*load-.013f*drive:-.012f*load);
        float rear=-.344f,front=.235f;
        float far=.063f,near=-.032f;
        float rearH=bear?.577f:.501f,frontH=bear?.585f:.497f;
        float top=y-.62f;
        float rearShift=lean-.006f*tilt,frontShift=lean+.005f*tilt;
        float raise=bear?Ease(0,.15f,age)*(1-Ease(.23f,.46f,age)):0;
        Paw(i+3,rear+far,rearH,-swing,farLift,rearShift,top,0);
        Paw(i+2,front+far,frontH,-swing,farLift,frontShift,top,0);
        Paw(i+3,rear+near,rearH,swing,nearLift,rearShift,top,0);
        Paw(i+2,front+near+.093f*drive,frontH,swing,nearLift,frontShift,top,65*raise-29*drive);
        // The coat covers all four attachment points, including the striking shoulder.
        Piece(i,lean-.073f,y,bear?.713f:.774f,tilt);
        Piece(i+1,lean+.485f,y-.061f+.009f*tilt,bear?.465f:.487f,
            -4+tilt+.9f*swing+(bear?4*load-6*drive:5*drive));
        Commit();
    }
    void Paw(int id,float anchor,float h,float swing,float lift,float shift,float top,float strike){
        // Pivot near the shoulder. As the body leans, turn back over the supporting paw.
        float angle=13f*swing-112f*shift+strike;
        float pivot=id==2?.392f:id==3?.449f:id==6?.413f:.505f;
        float foot=id==2?.596f:id==3?.553f:id==6?.774f:.698f;
        float rad=angle*Mathf.Deg2Rad;
        float width=h*(cells[id,2]+6)/(cells[id,3]+6);
        float sole=.79f*h*Mathf.Cos(rad)-(foot-pivot)*width*Mathf.Sin(rad);
        float ground=sole+.009f+.054f*lift+.0018f*Mathf.Abs(angle);
        float liftArm=Ease(0,14,strike);
        float shoulder=Mathf.Lerp(ground,.79f*h+.009f+top+.039f*lift,liftArm);
        Piece(id,anchor+shift,shoulder,h,angle,pivot,.815f);
    }
    internal void Soldier(bool ranged,float walk,bool moving,float age,float face,Color color){
        Walk(moving,MotionPass.Step);
        transform.localScale=new Vector3(face,1,1);
        float draw=Ease(0,.23f,age)*(1-Ease(.26f,.38f,age));
        float strike=Ease(.165f,.26f,age)*(1-Ease(.3f,.51f,age));
        float sway=gait*Mathf.Sin(walk*6.283185f);
        float x=ranged?-.026f*draw:.072f*strike;
        float y=.417f+.02f*sway*sway+.008f*Mathf.Sin(clock*3.6f);
        if(ranged)Piece(29,x-.184f,y+.053f,.38f,46);
        Foot(15,walk+.5f,-.116f,.312f,.142f,.075f,1);
        Foot(15,walk,.117f,.323f,.142f,.075f,1);
        Piece(12,x-.092f,y,.436f,2*sway+3*draw-5*strike);
        Piece(13,x+.033f,y+.36f,.421f,-5+2*sway-6*strike+2*draw);
        if(ranged){
            float hand=.35f+.037f*draw,level=y+.033f+.032f*draw;
            Piece(27,hand-.039f,level,.171f,4*draw,.87f,.5f);
            Piece(26,hand,level,.657f,-4+4*draw,.75f,.5f);
            Piece(28,x+.047f-.068f*draw,y+.01f,.185f,7+15*draw);
            if(!arrow){
                var o=new GameObject("Nocked arrow");o.transform.SetParent(transform,false);
                arrow=o.AddComponent<SpriteRenderer>();arrow.sprite=GraveArt.Arrow;
                arrow.sortingLayerID=ink.sortingLayerID;arrow.sortingOrder=1;
                arrow.transform.localScale=Vector3.one*.55f;
            }
            arrow.enabled=age>=.025f&&age<.26f;
            arrow.transform.localPosition=new Vector3(.395f-.061f*draw,level,0);
            arrow.color=color;
        }else{
            if(arrow)arrow.enabled=false;
            Piece(14,x-.063f,y+.045f,.233f,-14+9*sway+50*draw-57*strike,.18f,.55f);
        }
        Commit();Tint(color);
    }
    internal void Fall(Color color){Tint(color);if(arrow)arrow.enabled=false;}
}
