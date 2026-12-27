using UnityEngine;
using UnityEngine.Rendering;

// Shared rest mesh per original Enemies texture. Bone coordinates were placed on
// each of the five original drawings on a normalized 300 x 300 authoring grid.
internal sealed class OrcRig
{
    const int Hips=0, Chest=1, Head=2, Shoulder=3, Hand=4, Guard=5, Near=6, Far=9;
    static readonly string[] Labels={"Hips","Spine","Neck","Shoulder","Weapon grip","Guard",
        "Near hip","Near knee","Near ankle","Far hip","Far knee","Far ankle"};
    // hips, spine, neck, shoulder, weapon elbow, shield, hips/knees/ankles
    static readonly int[][] Landmarks={
        new[]{181,180,177,158,133,119,141,121,110,167,224,113,154,190,140,222,126,262,206,190,226,229,248,267},
        new[]{174,164,163,141,113,121,130,119,109,161,188,108,160,171,132,202,112,260,190,174,211,224,261,246},
        new[]{147,179,141,151,120,111,116,126,92,167,197,100,131,193,112,225,102,267,170,189,201,225,211,266},
        new[]{177,184,165,154,140,116,126,131,114,164,213,125,143,195,125,221,109,267,204,193,224,225,228,265},
        new[]{188,178,176,147,136,118,128,128,103,161,222,122,159,189,139,219,126,265,205,188,232,228,250,267}
    };
    static readonly Skin[] skins=new Skin[5];
    sealed class Skin
    {
        public Mesh mesh;
        public Material material;
        public readonly Vector3[] joint=new Vector3[12];
        public float unit;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        for(int i=0;i<skins.Length;i++)
        {
            if(skins[i]!=null)
            {
                if(skins[i].material)Object.Destroy(skins[i].material);
                if(skins[i].mesh)Object.Destroy(skins[i].mesh);
            }
            skins[i]=null;
        }
    }
    static float Gate(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    static BoneWeight Pair(int a,int b,float t)
    {
        t=Mathf.Clamp01(t);
        return t<=.5f ? new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-t,weight1=t}
            : new BoneWeight{boneIndex0=b,boneIndex1=a,weight0=t,weight1=1-t};
    }
    static BoneWeight Weights(int id,float x,float y)
    {
        var p=Landmarks[id];
        // Weapons and shields are rigid. Do not split their silhouettes at the knees.
        if(id==2 && x>184+Mathf.Max(0,y-155)*.25f && y>50)
            return Pair(Chest,Guard,Gate(180,209,x));
        if(id==3 && x>248 && y>155)return Pair(Hips,Guard,.37f);
        float line=id==0?118:id==1?101:id==2?99:id==3?111:107;
        float limit=line+Mathf.Clamp((181-y)*.39f,-17,23);
        bool handle=id==3&&x<74&&y<207 || id==4&&x<83&&y<232;
        bool blade=y<224 && x<(id==2?70:79)&&y>(id>=3?25:116);
        if(handle||blade || (x<limit && y>113 && y<(id==1?200:219)))
        {
            if(handle||blade||x<line-10)return Pair(Hand,Shoulder,0);
            return Pair(Shoulder,Hand,Gate(p[9]-23,p[9]+7,y));
        }
        if(y<p[5]+23 && x<p[4]+47)
            return Pair(Head,Chest,Mathf.Max(Gate(p[5]-18,p[5]+20,y),Gate(p[4]+12,p[4]+51,x)));
        if(x>p[10]-10 && y<=(id==1?205:215))
            return Pair(Chest,Guard,Gate(p[10]-10,p[10]+30,x)*Gate(64,125,y));
        if(y<p[1]+3)return Pair(Chest,Hips,Gate(p[1]-47,p[1]+3,y));
        float divide=(p[12]+p[18])*.5f;
        int leg=x<divide?Near:Far;
        int j=leg*2;
        // Finish each transition before starting the next. Knees and boots turn
        // around their joints, without a hip-weight discontinuity at the knee.
        float knee=p[j+3],ankle=p[j+5];
        if(y<knee-9)return Pair(Hips,leg,Gate(p[j+1]-8,knee-9,y));
        if(y<ankle-7)return Pair(leg,leg+1,Gate(knee-9,knee+9,y));
        return Pair(leg+1,leg+2,Gate(ankle-7,ankle+4,y));
    }
    static Skin Prepare(EnemyAppearance kind,Sprite sprite)
    {
        int id=(int)kind;
        if(skins[id]!=null&&skins[id].mesh&&skins[id].material)return skins[id];
        var shader=Resources.Load<Shader>("ForestKeep/OrcSkin");
        if(!shader||!shader.isSupported)return null;
        var skin=new Skin();
        skin.material=new Material(shader){mainTexture=sprite.texture,name="Orc skin "+kind};
        var rest=Landmarks[id];
        var bind=new Matrix4x4[Labels.Length];
        var size=sprite.bounds.size;
        var min=sprite.bounds.min;
        skin.unit=size.y/300;
        for(int i=0;i<bind.Length;i++)
        {
            var v=new Vector3(min.x+size.x*rest[2*i]/300,min.y+size.y*(1-rest[2*i+1]/300f),0);
            skin.joint[i]=v;
            bind[i]=Matrix4x4.Translate(-v);
        }
        const int N=32;
        int count=(N+1)*(N+1);
        var vertices=new Vector3[count];var uv=new Vector2[count];var weights=new BoneWeight[count];
        var tris=new int[6*N*N];int k=0;
        for(int y=0;y<=N;y++)for(int x=0;x<=N;x++)
        {
            int i=(N+1)*y+x;float a=(float)x/N,b=(float)y/N;
            vertices[i]=new Vector3(min.x+size.x*a,min.y+size.y*b,0);
            uv[i]=new Vector2(a,b);
            weights[i]=Weights(id,a*300,(1-b)*300);
            if(y==N||x==N)continue;
            tris[k++]=i;tris[k++]=i+N+1;tris[k++]=i+1;
            tris[k++]=i+1;tris[k++]=i+N+1;tris[k++]=i+N+2;
        }
        skin.mesh=new Mesh{name="Orc rig "+kind};
        skin.mesh.vertices=vertices;skin.mesh.uv=uv;skin.mesh.triangles=tris;
        skin.mesh.bindposes=bind;skin.mesh.boneWeights=weights;
        skin.mesh.RecalculateBounds();
        skins[id]=skin;
        return skin;
    }
    readonly Skin skin;
    readonly Transform[] bones=new Transform[12];
    readonly SkinnedMeshRenderer body;
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    static readonly int Tint=Shader.PropertyToID("_OrcTint");
    Color last=Color.white;
    readonly bool fast,heavy,club;
    readonly float reach;
    float gait,wind,blow,clock,kneeLift,extension;
    public static OrcRig Create(Transform root,SpriteRenderer source,EnemyAppearance kind)
    {
        var s=Prepare(kind,source.sprite);
        return s==null?null:new OrcRig(root,source,kind,s);
    }
    OrcRig(Transform root,SpriteRenderer source,EnemyAppearance kind,Skin s)
    {
        skin=s;club=kind==EnemyAppearance.Tank;fast=kind==EnemyAppearance.Fast;heavy=(int)kind>=2;
        reach=kind==EnemyAppearance.Tank?.66f:kind==EnemyAppearance.BossA?.73f:1f;
        // Sibling transforms hold the solved positions in mesh-local space.
        for(int i=0;i<bones.Length;i++)
        {
            var t=new GameObject(Labels[i]).transform;t.SetParent(root,false);
            t.localPosition=skin.joint[i];bones[i]=t;
        }
        var go=new GameObject("Skeletal orc");go.transform.SetParent(root,false);
        body=go.AddComponent<SkinnedMeshRenderer>();body.rootBone=root;
        body.bones=bones;body.sharedMesh=s.mesh;body.sharedMaterial=s.material;
        body.quality=SkinQuality.Bone2;body.shadowCastingMode=ShadowCastingMode.Off;
        body.receiveShadows=false;body.lightProbeUsage=LightProbeUsage.Off;
        body.reflectionProbeUsage=ReflectionProbeUsage.Off;
        body.sortingLayerID=source.sortingLayerID;body.sortingOrder=source.sortingOrder;
        var bounds=s.mesh.bounds;bounds.Expand(s.unit*135);body.localBounds=bounds;
        source.forceRenderingOff=true; // stable bounds and shadow source only
    }
    public void Colorize(Color c)
    {
        if(last==c)return;
        last=c;block.SetColor(Tint,c);body.SetPropertyBlock(block);
    }
    void Pose(int i,Vector3 p,Quaternion q)=>bones[i].SetLocalPositionAndRotation(p,q);
    static Quaternion Spin(float deg)=>Quaternion.AngleAxis(deg,Vector3.forward);
    void Leg(int index,float progress,Vector3 shift,float stride)
    {
        // Stance advances opposite to movement, swing lifts and brings the foot forward.
        float f=Mathf.Repeat(progress,1);
        float swing=Mathf.Clamp01((f-.5f)*2);
        float travel=-Mathf.Cos(f*6.283185f);
        float lift=Mathf.Sin(Mathf.PI*swing);
        var j=skin.joint;float u=skin.unit;
        float step=Mathf.Min(stride*.205f,fast?17:heavy?11:14);
        Vector3 hip=j[index]+shift;
        Vector3 ankle=j[index+2]+new Vector3(travel*step,(fast?12:heavy?7:10)*lift*lift,0)*(u*gait);
        // Raise the front knee, then extend the heel toward the target.
        // Solve the other leg normally so its ankle stays planted.
        if(index==Near)ankle+=new Vector3(5*kneeLift-37*extension,25*kneeLift+36*extension,0)*u;
        Vector3 upper=j[index+1]-j[index],lower=j[index+2]-j[index+1];
        float a=upper.magnitude,b=lower.magnitude;
        Vector3 span=ankle-hip;float d=span.magnitude;
        Vector3 axis=d>.00001f?span/d:Vector3.down;
        // Ease out near full extension instead of snapping the shin straight.
        float limit=a+b,zone=.045f*limit;
        float excess=Mathf.Max(0,d-limit+zone);
        float distance=Mathf.Max(Mathf.Abs(a-b)+.0001f,d-excess+zone*excess/(zone+excess));
        ankle=hip+distance*axis;
        float mid=(distance*distance+a*a-b*b)/(2*distance);
        float bend=Mathf.Sqrt(Mathf.Max(0,a*a-mid*mid));
        float side=Mathf.Sign(Vector3.Cross(upper+lower,upper).z);
        Vector3 knee=hip+axis*mid+new Vector3(-axis.y,axis.x,0)*side*bend;

        Pose(index,hip,Spin(Vector2.SignedAngle(upper,knee-hip)));
        Pose(index+1,knee,Spin(Vector2.SignedAngle(lower,ankle-knee)));
        Pose(index+2,ankle,Spin(-gait*lift*7+(index==Near?8*kneeLift-12*extension:0)));
    }
    public void Animate(float dt,float phase,bool moving,float strideInHeights,float prepare,float impact,float hurt,float struggle=0,bool kick=false)
    {
        clock+=dt;
        gait=Mathf.Lerp(gait,moving?1:0,1-Mathf.Exp(-20*dt));
        kneeLift=Mathf.Lerp(kneeLift,kick?prepare:0,1-Mathf.Exp(-42*dt));
        extension=Mathf.Lerp(extension,kick?impact:0,1-Mathf.Exp(-49*dt));
        wind=Mathf.Lerp(wind,kick?0:prepare,1-Mathf.Exp(-42*dt));
        blow=Mathf.Lerp(blow,kick?0:impact,1-Mathf.Exp(-47*dt));
        var j=skin.joint;float u=skin.unit;
        float wave=Mathf.Cos(phase*6.283185f)*gait;
        float up=(.5f-.5f*Mathf.Cos(phase*12.56637f))*gait;
        float breath=Mathf.Sin(clock*(heavy?2.95f:3.9f)+phase*6.28f)*(1-gait);
        var shift=new Vector3(1.9f*wave+4*wind-6*blow+3*hurt,up*(heavy?1.6f:2.4f)-2*blow,0)*u;
        shift+=new Vector3(3*kneeLift-4*extension,-3*kneeLift-2*extension,0)*u;
        Pose(Hips,j[Hips]+shift,Spin(1.3f*wave));
        Leg(Near,phase,shift,300*strideInHeights);
        Leg(Far,phase+.5f,shift,300*strideInHeights);
        var lean=Spin(-4*kneeLift-7*extension-7.5f*wind+10*blow-3*hurt+(fast?2.3f:1.3f)*wave+.45f*breath);
        Vector3 spine=j[Chest]+shift+new Vector3(6*wind-11*blow+5*hurt,1.4f*breath-3*hurt,0)*u;
        Pose(Chest,spine,lean);
        Pose(Head,spine+lean*(j[Head]-j[Chest]),lean*Spin(-.75f*wave-2*blow-3*hurt));
        Vector3 shoulder=spine+lean*(j[Shoulder]-j[Chest]);
        float arc=club?(-25*wind+17*blow-7*kneeLift-11*extension):0;
        var arm=lean*Spin(arc-struggle*(54+9*Mathf.Sin(clock*17))+reach*(-30*wind+25*blow-(fast?7:4)*wave));
        Pose(Shoulder,shoulder,arm);
        Pose(Hand,shoulder+arm*(j[Hand]-j[Shoulder]),arm*Spin((club?-7*wind+5*blow:0)+reach*(-21*wind+15*blow+2*wave)));
        Pose(Guard,spine+lean*(j[Guard]-j[Chest])+Vector3.up*(struggle*31*u),lean*Spin(struggle*(29+10*Mathf.Sin(clock*13))+reach*(4*wave+6*wind-5*blow)));
    }
}
