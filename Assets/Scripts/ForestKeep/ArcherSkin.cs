using UnityEngine;
using UnityEngine.Rendering;

internal sealed class ArcherSkin
{
    sealed class Bow
    {
        static Texture2D palette;
        static Material paint;
        readonly Mesh mesh;
        readonly MeshRenderer ink;
        readonly Transform root;
        readonly Vector3[] points=new Vector3[4*64];
        readonly Vector2[] uv=new Vector2[4*64];
        readonly Vector2[] coverage=new Vector2[4*64];
        readonly int[] triangles=new int[6*64];
        int count,previousCount;
        Vector2 forward,up;
        public Vector3 Origin {get;private set;}
        public static void Clear()
        {
            if(paint)Object.Destroy(paint);
            if(palette)Object.Destroy(palette);
            paint=null;palette=null;
        }
        public Bow(Transform parent,Shader shader,float height,int layer,int order)
        {
            if(!paint)
            {
                palette=new Texture2D(8,1,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                palette.SetPixels32(new Color32[]{
                    new Color32(34,19,14,255),new Color32(150,83,33,255),
                    new Color32(255,193,91,255),new Color32(54,36,23,255),
                    new Color32(188,131,79,255),new Color32(32,70,120,255),
                    new Color32(221,232,242,255),new Color32(95,116,146,255)});
                palette.Apply(false,true);
                paint=new Material(shader){name="Archer bow",mainTexture=palette};
            }
            if(!paint.IsKeywordEnabled("CD_BOW"))paint.EnableKeyword("CD_BOW");
            var go=new GameObject("Bow and drawstring");
            root=go.transform;root.SetParent(parent,false);
            root.localScale=new Vector3(height,height,1);
            go.layer=parent.gameObject.layer;
            mesh=new Mesh{name="Bent limbs and nock"};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            ink=go.AddComponent<MeshRenderer>();
            ink.sharedMaterial=paint; ink.sortingLayerID=layer;ink.sortingOrder=order+1;
            ink.shadowCastingMode=ShadowCastingMode.Off;ink.receiveShadows=false;
            ink.lightProbeUsage=LightProbeUsage.Off;ink.reflectionProbeUsage=ReflectionProbeUsage.Off;
            for(int j=0;j<64;j++)
            {
                int k=j*6,p=j*4;
                triangles[k]=p;triangles[k+1]=p+1;triangles[k+2]=p+2;
                triangles[k+3]=p;triangles[k+4]=p+2;triangles[k+5]=p+3;
            }
        }
        public void Dispose(){if(mesh)Object.Destroy(mesh);}
        void Stroke(Vector2 a,Vector2 b,float width,int color)
        {
            var dir=(b-a).normalized;
            float extent=.5f*width+.016f;
            var side=new Vector2(-dir.y,dir.x)*extent;
            var pad=dir*(.18f*width);
            int p=count*4;
            points[p]=a-side-pad;points[p+1]=a+side-pad;
            points[p+2]=b+side+pad;points[p+3]=b-side+pad;
            coverage[p]=coverage[p+3]=new Vector2(-extent,width*.5f);
            coverage[p+1]=coverage[p+2]=new Vector2(extent,width*.5f);
            uv[p]=uv[p+1]=uv[p+2]=uv[p+3]=new Vector2((color+.5f)/8,.5f);
            count++;
        }
        void Limb(Vector2 grip,Vector2 end,float sign,float tension)
        {
            var mid=grip+up*(sign*.212f)+forward*(.027f-.021f*tension);
            for(int coat=0;coat<2;coat++)
            {
                Vector2 last=grip;
                for(int j=1;j<=8;j++)
                {
                    float t=j/8f;
                    Vector2 pt=Vector2.Lerp(Vector2.Lerp(grip,mid,t),Vector2.Lerp(mid,end,t),t);
                    Stroke(last,pt,Mathf.Lerp(.059f,.034f,t)*(coat==0?1:.48f),coat==0?0:(j==7?2:1));
                    last=pt;
                }
            }
        }
        public void Pose(bool city,Vector3 shoulder,float aim,float tension,float hand,float recoil,float breath,
                         bool nocked,bool visible,int order,float inspect=0)
        {
            ink.enabled=visible;
            ink.sortingOrder=order+1;
            root.localPosition=shoulder;
            float angle=(-32f*(1-aim)+4*recoil+breath)*Mathf.Deg2Rad;
            forward=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            up=new Vector2(-forward.y,forward.x);
            Vector2 grip=forward*((city?.324f:.229f)+.039f*aim)+up*.013f;
            Vector2 tips=grip-forward*(.095f+.060f*tension);
            float pull=.249f*tension;
            float span=Mathf.Sqrt(.344f*.344f-pull*pull);
            Vector2 top=tips+span*up,low=tips-span*up;
            Vector2 nock=tips-forward*pull;
            Vector2 glove=grip-forward*(.095f+.309f*hand);
            if(inspect>0){
                glove=Vector2.Lerp(glove,new Vector2(.105f,.103f),inspect);
                nock=glove;
            }
            Vector2 elbow=glove-forward*.116f-up*(.122f-.075f*hand);
            count=0;
            Stroke(Vector2.zero,grip,.083f,0);
            Stroke(Vector2.zero,grip,.051f,5);
            Stroke(grip-.087f*forward,grip,.046f,4);
            Stroke(top,nock,.019f,3);Stroke(low,nock,.019f,3);
            Limb(grip,top,1,tension);Limb(grip,low,-1,tension);
            Stroke(grip-.045f*up,grip+.045f*up,.061f,0);
            Stroke(grip-.033f*up,grip+.033f*up,.041f,4);
            if(city)
            {
                Vector2 shoulder2=new Vector2(-.137f,-.021f);
                elbow=Vector2.Lerp(shoulder2,glove,.42f)+new Vector2(-.086f*hand,-.093f+.12f*hand);
                Stroke(shoulder2,elbow,.118f,0);Stroke(shoulder2,elbow,.084f,5);
                Stroke(shoulder2,shoulder2+new Vector2(.002f,-.044f),.118f,5);
                Stroke(elbow,glove,.102f,0);Stroke(elbow,glove,.073f,4);
                Stroke(grip-.035f*forward,grip+.02f*forward,.068f,4);
            }
            Stroke(elbow,glove,.077f,0);Stroke(elbow,glove,.049f,5);
            Stroke(glove-.048f*forward,glove,.047f,4);
            if(nocked)
            {
                Vector2 axis=Vector2.Lerp(forward,new Vector2(.96f,.28f),inspect).normalized;
                Vector2 tip=nock+axis*.505f;
                forward=axis;up=new Vector2(-axis.y,axis.x);
                Stroke(nock,tip,.033f,0);
                Stroke(nock,tip,.015f,2);
                Stroke(tip-.052f*forward+.023f*up,tip,.030f,0);
                Stroke(tip-.052f*forward-.023f*up,tip,.030f,0);
                Stroke(tip-.041f*forward,tip,.019f,6);
                Stroke(nock+.007f*forward,nock+.061f*forward,.029f,7);
            }
            Origin=root.TransformPoint(grip);
            mesh.vertices=points;
            if(previousCount!=count)
            {
                mesh.uv=uv;mesh.uv2=coverage;
                mesh.SetTriangles(triangles,0,count*6,0,false);
                previousCount=count;
            }
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(2,2,.1f));
        }
    }

    static Sprite guard;
    public static Sprite Guard=>guard?guard:(guard=Resources.Load<Sprite>("ForestKeep/Watch/Guard"));
    readonly Bow weapon;
    public void Dispose(){weapon.Dispose();}
    const int N=32;
    static readonly string[] Names={"Feet","Chest","Helmet","Drawing elbow","Bow hand","Bow"};
    static readonly System.Collections.Generic.Dictionary<Sprite,Skin> cache=new System.Collections.Generic.Dictionary<Sprite,Skin>();
    sealed class Skin
    {
        public bool city;
        public Mesh mesh;
        public Material material;
        public Vector3[] rest;
        public float height;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        foreach(var entry in cache.Values)
        {
            if(entry.material)Object.Destroy(entry.material);
            if(entry.mesh)Object.Destroy(entry.mesh);
        }
        cache.Clear();Bow.Clear();guard=null;
    }
    static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    static BoneWeight Weight(float x,float y)
    {
        float upper=Ease(.265f,.49f,y);
        if(y<.49f)return new BoneWeight{boneIndex0=0,weight0=1-upper,boneIndex1=1,weight1=upper};
        float aim=Ease(.415f,.555f,x);
        float bow=Ease(.50f,.58f,x);
        float head=Ease(.635f,.775f,y);
        float arm=Ease(.49f,.60f,y)*(1-head);
        if(x>.415f)
            return new BoneWeight{boneIndex0=1,weight0=(1-aim)*(1-head),boneIndex1=2,weight1=(1-aim)*head,
                boneIndex2=4,weight2=aim*(1-bow),boneIndex3=5,weight3=aim*bow};
        float elbow=arm*Ease(.415f,.245f,x);
        return new BoneWeight{boneIndex0=1,weight0=Mathf.Max(0,1-head-elbow),boneIndex1=2,weight1=head,
            boneIndex2=3,weight2=elbow};
    }
    static Skin Bake(Sprite sprite,Shader shader)
    {
        var bounds=sprite.bounds;
        Vector3 At(float u,float v)=>bounds.min+new Vector3(u*bounds.size.x,v*bounds.size.y,0);
        var rest=new[]{At(.37f,.1f),At(.37f,.36f),At(.37f,.72f),At(.36f,.64f),At(.45f,.64f),At(.76f,.635f)};
        bool city=sprite==Guard;
        if(city)
        {
            rest[0]=At(.5f,.08f);rest[1]=At(.48f,.32f);rest[2]=At(.52f,.65f);
            rest[3]=At(.345f,.514f);rest[4]=At(.58f,.526f);
        }
        var bind=new Matrix4x4[rest.Length];
        for(int i=0;i<rest.Length;i++)bind[i]=Matrix4x4.Translate(-rest[i]);
        var points=new Vector3[(N+1)*(N+1)];
        var uv=new Vector2[points.Length];var weights=new BoneWeight[points.Length];
        var triangles=new int[N*N*6];
        Rect rect=sprite.rect;
        int k=0;
        for(int y=0;y<=N;y++)for(int x=0;x<=N;x++)
        {
            int i=y*(N+1)+x;
            float u=x/(float)N,v=y/(float)N;
            points[i]=At(u,v);
            uv[i]=new Vector2((rect.x+rect.width*u)/sprite.texture.width,(rect.y+rect.height*v)/sprite.texture.height);
            if(city)
            {
                float torso=Ease(.19f,.43f,v),helmet=Ease(.54f,.65f,v);
                weights[i]=new BoneWeight{boneIndex0=0,weight0=1-torso,boneIndex1=1,weight1=torso-helmet,
                    boneIndex2=2,weight2=helmet};
            }
            else weights[i]=Weight(u,v);
            if(x==N||y==N)continue;
            if(!city && u>=.5625f && v>=.28125f)continue;
            triangles[k++]=i;triangles[k++]=i+N+1;triangles[k++]=i+1;
            triangles[k++]=i+1;triangles[k++]=i+N+1;triangles[k++]=i+N+2;
        }
        System.Array.Resize(ref triangles,k);
        var mesh=new Mesh{name="City archer",vertices=points,uv=uv,triangles=triangles,bindposes=bind,boneWeights=weights};
        mesh.RecalculateBounds();
        var ink=new Material(shader){name="City archer",mainTexture=sprite.texture};
        ink.EnableKeyword("CD_MINI");
        return new Skin{city=city,mesh=mesh,rest=rest,height=bounds.size.y,material=ink};
    }
    public static ArcherSkin Create(SpriteRenderer source,Sprite pose)
    {
        if(!pose||pose.packed&&pose.packingRotation!=SpritePackingRotation.None)return null;
        if(!cache.TryGetValue(pose,out var skin)||!skin.mesh||!skin.material)
        {
            var shader=Resources.Load<Shader>("ForestKeep/OrcSkin");
            if(!shader||!shader.isSupported)return null;
            cache[pose]=skin=Bake(pose,shader);
        }
        return new ArcherSkin(source,skin);
    }

    readonly Skin skinData;
    readonly Transform[] joints=new Transform[6];
    readonly float phase;
    readonly SkinnedMeshRenderer body;
    readonly SpriteRenderer original;
    float breathClock;
    static readonly System.Random idleRoll=new System.Random();
    static float nextInspect;
    float inspectAt=-1,allowAt;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetIdle(){nextInspect=0;}
    float Inspect(){
        var g=GameStateManager.Instance;
        if(!skinData.city||!original.enabled||state!=0||!g||g.currentState!=GameStateManager.GameState.Menu){
            inspectAt=-1;return 0;
        }
        float now=Time.unscaledTime;
        if(allowAt==0)allowAt=now+3f*(2+20*(float)idleRoll.NextDouble());
        if(now>=allowAt&&inspectAt<0){
            allowAt=now+3f*(1+7*(float)idleRoll.NextDouble());
            if(now>=nextInspect){
                inspectAt=now;nextInspect=now+3f*(4+4*(float)idleRoll.NextDouble());
                allowAt=now+3f*(24+35*(float)idleRoll.NextDouble());
                KeepAudio.Play("inspect");
            }
        }
        if(inspectAt<0)return 0;
        float t=(now-inspectAt)/1.84f;
        if(t>=1){inspectAt=-1;return 0;}
        return Mathf.SmoothStep(0,1,Mathf.Min(t*3,(1-t)*3))*(.946f+.054f*Mathf.Cos(t*14));
    }
    int tickFrame=-1,revision=-1;
    float drawAt,drawTime,releaseAt,recoverTime,from,charge;
    int state;
    readonly SortingGroup feetGroup;
    WaveSpawner road;
    ArcherSkin(SpriteRenderer source,Skin skin)
    {
        skinData=skin;original=source;
        var feet=new GameObject("Guard feet").transform;
        feet.SetParent(source.transform,false);
        feet.localPosition=Vector3.up*(skin.mesh.bounds.min.y+.012f*skin.height);
        feetGroup=feet.gameObject.AddComponent<SortingGroup>();
        road=GameStateManager.Instance?GameStateManager.Instance.waveSpawner:null;
        feetGroup.sortingLayerID=RoadDepth.Layer(road);
        var root=new GameObject("Guard pose").transform;
        root.SetParent(feet,false);root.localPosition=-feet.localPosition;
        phase=17*root.position.x+13*root.position.y;
        for(int i=0;i<joints.Length;i++)
        {
            var t=new GameObject(Names[i]).transform;
            t.SetParent(root,false);t.localPosition=skin.rest[i];joints[i]=t;
        }
        var go=new GameObject("Archer rig");go.transform.SetParent(root,false);
        body=go.AddComponent<SkinnedMeshRenderer>();body.rootBone=root;
        body.bones=joints;body.sharedMesh=skin.mesh;body.sharedMaterial=skin.material;
        body.quality=SkinQuality.Bone4;body.shadowCastingMode=ShadowCastingMode.Off;
        body.receiveShadows=false;body.lightProbeUsage=LightProbeUsage.Off;
        body.reflectionProbeUsage=ReflectionProbeUsage.Off;
        body.sortingLayerID=source.sortingLayerID;body.sortingOrder=source.sortingOrder;
        var bounds=skin.mesh.bounds;bounds.Expand(skin.height*.35f);body.localBounds=bounds;
        weapon=new Bow(root,skin.material.shader,skin.height,source.sortingLayerID,source.sortingOrder);
        source.forceRenderingOff=true;
        Tick();
    }
    public void Draw(float duration,float recovery)
    {
        from=charge;state=1;drawAt=Time.time;
        drawTime=Mathf.Max(.001f,duration);recoverTime=Mathf.Max(.035f,recovery);
    }
    public void Release(){state=2;releaseAt=Time.time;Tick();}
    public void Rest(){state=0;charge=0;Tick();}
    public Vector3 ArrowOrigin=>weapon.Origin;
    void Joint(int i,float x,float y,float angle)
    {
        var pos=skinData.rest[i]+skinData.height*new Vector3(x,y,0);
        joints[i].SetLocalPositionAndRotation(pos,Quaternion.AngleAxis(angle,Vector3.forward));
    }
    public void Tick()
    {
        if(!road && GameStateManager.Instance)road=GameStateManager.Instance.waveSpawner;
        int order=RoadDepth.Order(feetGroup.transform.position.y,road);
        if(feetGroup.sortingOrder!=order)feetGroup.sortingOrder=order;
        if(revision!=TowerMiniature.Revision)
        {
            revision=TowerMiniature.Revision;
            if(skinData.city)original.sprite=Guard;
            if(original.sprite)skinData.material.mainTexture=original.sprite.texture;
            body.sharedMesh=null;
            body.sharedMesh=skinData.mesh;
            body.sharedMaterial=skinData.material;
            var bounds=skinData.mesh.bounds;bounds.Expand(skinData.height*.35f);body.localBounds=bounds;
            body.forceRenderingOff=false;
            body.enabled=original.enabled;original.forceRenderingOff=true;
        }
        if(Time.timeScale<=0 && tickFrame>=0)return;
        if(tickFrame!=Time.frameCount){breathClock+=Time.unscaledDeltaTime;tickFrame=Time.frameCount;}
        float t=Time.time;
        float kick=0;
        float draw=0,hand=0;
        if(state==1)
        {
            float elapsed=(t-drawAt)/drawTime;
            charge=Mathf.Lerp(from,1,Ease(0,.66f,elapsed));
            draw=hand=Ease(.13f,.94f,elapsed);
        }
        if(state==2)
        {
            float f=Mathf.Clamp01((t-releaseAt)/recoverTime);
            charge=1-Ease(.18f,1,f);
            draw=1-Ease(0,.046f,t-releaseAt);
            hand=1-Ease(.16f,.93f,f);
            kick=Mathf.Sin(f*Mathf.PI)*Mathf.Exp(-2.7f*f)*2;
            if(f>=1)state=0;
        }
        float breath=Mathf.Sin(breathClock*2.23f+phase)*(1-.8f*charge);
        float lift=breath*.011f+.009f*charge;
        float lean=.014f*charge-.021f*kick+.008f*Mathf.Sin(1.71f*breathClock+phase)*(1-charge);
        float rest=1-charge;float inspection=Inspect();
        Joint(1,lean,lift,-1.65f*charge+2.5f*kick+.6f*breath);
        Joint(2,lean*1.1f,lift,-2*charge+.85f*breath+2*kick-7*inspection);
        Joint(3,-.066f*hand-.018f*kick,lift-.022f*rest,7*hand-4*kick);
        Joint(4,lean,lift,-29*rest+3*kick);
        Joint(5,lean-.016f*rest,lift-.094f*rest,-27*rest+4*kick+breath);
        weapon.Pose(skinData.city,joints[4].localPosition,charge,draw,hand,kick,breath,state==1||inspection>.09f,original.enabled,original.sortingOrder,inspection);
        body.enabled=original.enabled;
        body.sortingOrder=original.sortingOrder;
    }
}
