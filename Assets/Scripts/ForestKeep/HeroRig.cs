using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Read-only skeletal view of the original art. No changes to the gameplay
// transform, FirePoint or the colliders. Packed sprites retain their own UVs.
internal sealed class HeroRig
{
    sealed class Skin
    {
        public Mesh mesh;
        public Material ink;
        public Vector3[] at;
        public Bounds bounds;
    }
    static readonly string[] names={"Boots","Spine","Head","Rear elbow","Casting hand","Mantle","Pelvis","Rear knee","Front knee","Void focus"};
    static readonly Dictionary<Sprite,Skin> cache=new Dictionary<Sprite,Skin>();
    static readonly int Tint=Shader.PropertyToID("_OrcTint");
    static Shader shader;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        foreach(var s in cache.Values)
            if(s!=null){if(s.mesh)Object.Destroy(s.mesh);if(s.ink)Object.Destroy(s.ink);}
        cache.Clear();shader=null;
    }
    static float Blend(float from,float to,float value)
        =>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,value));
    internal Vector2 Focus {
        get {
            int form=owner.VoidUnit.Stage;
            return form==0?new Vector2(.655f,.371f):form==1?new Vector2(.619f,.382f):new Vector2(.605f,.385f);
        }
    }
    BoneWeight Weights(float x,float y)
    {
        if(owner.IsNecro){
            // Both outfits have a slanted staff right of the cloak.
            float edge=.723f+.175f*y;
            float grip=Blend(edge-.046f,edge+.026f,x);
            if(y>.56f)grip=Blend(.741f,.785f,x);
            if(grip>0){
                float necroHeadWeight=Blend(.526f,.597f,y);
                return Sorted(4,grip,2,(1-grip)*necroHeadWeight,1,(1-grip)*(1-necroHeadWeight),0,0);
            }
            if(y>.53f)return Sorted(2,Blend(.53f,.594f,y),1,1-Blend(.53f,.594f,y),0,0,0,0);
        }
        if(owner.IsBeast&&y>.36f){
            // A single head joint for the brow, eyes, beard and circlet.
            float crown=Blend(.55f,.65f,y);
            float palm=Blend(.68f,.82f,x)*Blend(.36f,.46f,y)*(1-crown);
            float belt=(1-Blend(.36f,.48f,y))*(1-palm);
            return Sorted(2,crown,4,palm,6,belt,1,Mathf.Max(0,1-crown-palm-belt));
        }
        // These sprites include a painted charge. Keep its full silhouette
        // on the hand, including the lightning above the top of the palm.
        if(owner.IsStorm && x>.545f && y>.37f){
            float right=Blend(.545f,.712f,x);
            float grip=right*Blend(.37f,.50f,y);
            float neck=(1-right)*Blend(.51f,.59f,y);
            return Sorted(4,grip,2,neck,1,Mathf.Max(0,1-grip-neck),0,0);
        }
        if(owner.IsVoid){
            Vector2 center=Focus;
            float dx=x-center.x;
            float band=Blend(.17f,.305f,y)*(1-Blend(.455f,.57f,y));
            float hands=band*Blend(.34f,.20f,Mathf.Abs(dx));
            float core=hands*Blend(.20f,.105f,Mathf.Abs(dx));
            if(hands>0){
                float neck=Blend(.505f,.59f,y)*Blend(.065f,.195f,x)*Blend(.865f,.735f,x);
                return Sorted(9,core,dx<0?3:4,hands-core,2,neck*(1-hands),1,(1-neck)*(1-hands));
            }
        }
        // Feet -> two independent knee chains -> pelvis -> rib cage.
        // Adjacent regions share identical weights at their seams.
        float cloth=Blend(.055f,.27f,y)*Blend(.31f,.055f,x)*(1-Blend(.405f,.50f,y));
        if(y<.36f)
        {
            float leg=Blend(.065f,.205f,y);
            float hip=Blend(.205f,.36f,y);
            float knee=leg*(1-hip)*(1-cloth);
            float right=knee*Blend(.405f,.595f,x);
            return Sorted(hip>0?6:0,(hip>0?hip:1-leg)*(1-cloth),7,knee-right,8,right,5,cloth);
        }
        if(y<.5f)
        {
            float spine=Blend(.36f,.50f,y);
            return Sorted(6,(1-spine)*(1-cloth),1,spine*(1-cloth),5,cloth,0,0);
        }
        // Give the entire face a rigid neck transform. Reserve only the
        // outer strips for weapons; blend to the chest under the chin.
        float face=Blend(.065f,.195f,x)*Blend(.865f,.735f,x);
        float head=Blend(.505f,.59f,y)*face;
        float side=Blend(.50f,.59f,y)*(1-head);
        float front=Blend(.51f,.765f,x)*side;
        float back=Blend(.465f,.195f,x)*side;
        return Sorted(1,Mathf.Max(0,1-head-front-back-cloth),2,head,3,back,4,front);
    }
    static void Swap(ref int a,ref float x,ref int b,ref float y)
    {
        if(x>=y)return;
        int id=a;a=b;b=id;float w=x;x=y;y=w;
    }
    static BoneWeight Sorted(int a,float x,int b,float y,int c,float z,int d,float w)
    {
        Swap(ref a,ref x,ref b,ref y);Swap(ref c,ref z,ref d,ref w);
        Swap(ref a,ref x,ref c,ref z);Swap(ref b,ref y,ref d,ref w);Swap(ref b,ref y,ref c,ref z);
        return new BoneWeight{boneIndex0=a,weight0=x,boneIndex1=b,weight1=y,
                              boneIndex2=c,weight2=z,boneIndex3=d,weight3=w};
    }
    readonly Hero owner;
    Skin Get(Sprite pose)
    {
        if(!pose)return null;
        if(cache.TryGetValue(pose,out var cached)&&cached!=null&&cached.mesh&&cached.ink)return cached;
        if(!shader)shader=Resources.Load<Shader>("ForestKeep/OrcSkin");
        if(!shader||!shader.isSupported||!pose.texture)return null;
        var b=pose.bounds;
        if(b.size.x<=.0001f||b.size.y<=.0001f)return null;
        var pts=pose.vertices;var st=pose.uv;var idx=pose.triangles;
        if(pts.Length!=st.Length||idx.Length<3||idx.Length>12000)return null;
        Vector3 At(float u,float v)=>b.min+new Vector3(b.size.x*u,b.size.y*v,0);
        var pivots=new[]{At(.5f,.07f),At(.50f,.34f),At(.49f,.705f),At(.41f,.625f),At(.57f,.62f),At(.29f,.45f),At(.5f,.35f),At(.36f,.207f),At(.64f,.207f),At(.62f,.38f)};
        if(owner.IsNecro)pivots[4]=At(.798f,.409f);
        var bind=new Matrix4x4[pivots.Length];
        for(int j=0;j<bind.Length;j++)bind[j]=Matrix4x4.Translate(-pivots[j]);

        // Subdivide the actual triangles, not the entire atlas rectangle.
        int n=idx.Length<=12?(owner.IsVoid||owner.IsStorm||owner.IsNecro?48:24):idx.Length<=120?9:idx.Length<=600?4:idx.Length<=3000?2:1;
        int count=idx.Length/3*(n+1)*(n+2)/2;
        var v=new Vector3[count];var uv=new Vector2[count];var weights=new BoneWeight[count];
        var faces=new int[idx.Length*n*n];int k=0,m=0;
        for(int t=0;t<idx.Length;t+=3)
        {
            int a=idx[t],c=idx[t+1],d=idx[t+2];
            for(int y=0;y<=n;y++)
            {
                int width=n+1-y;
                for(int x=0;x<width;x++)
                {
                    float u=x/(float)n,w=y/(float)n;
                    Vector2 p=pts[a]*(1-u-w)+pts[c]*u+pts[d]*w;
                    v[k]=p;uv[k]=st[a]*(1-u-w)+st[c]*u+st[d]*w;
                    weights[k]=Weights((p.x-b.min.x)/b.size.x,(p.y-b.min.y)/b.size.y);
                    if(x+1<width)
                    {
                        faces[m++]=k;faces[m++]=k+1;faces[m++]=k+width;
                        if(x+2<width){faces[m++]=k+1;faces[m++]=k+width+1;faces[m++]=k+width;}
                    }
                    k++;
                }
            }
        }
        var mesh=new Mesh{name="Hero joints "+pose.name,vertices=v,uv=uv,triangles=faces,bindposes=bind,boneWeights=weights};
        mesh.RecalculateBounds();
        var skin=new Skin{mesh=mesh,at=pivots,bounds=b,
            ink=new Material(shader){mainTexture=pose.texture,name="Hero "+pose.name}};

        cache[pose]=skin;
        return skin;
    }
    readonly Transform[] bones=new Transform[names.Length];
    readonly SpriteRenderer source;
    readonly Transform mount;
    readonly SkinnedMeshRenderer body;
    readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
    Color last;
    Sprite art;
    Skin current;
    public Transform Mount=>mount;
    public Vector3 Bottom=>new Vector3(current.bounds.center.x,current.bounds.min.y,0);
    public float Height=>current.bounds.size.y;
    public HeroRig(SpriteRenderer original)
    {
        source=original;owner=source.GetComponent<Hero>();
        mount=new GameObject("Hero motion").transform;
        mount.SetParent(source.transform,false);
        mount.gameObject.layer=source.gameObject.layer;
        for(int i=0;i<bones.Length;i++)
        {
            var joint=new GameObject(names[i]).transform;
            joint.SetParent(mount,false);
            bones[i]=joint;
        }
        body=mount.gameObject.AddComponent<SkinnedMeshRenderer>();
        body.rootBone=mount;body.bones=bones;body.quality=SkinQuality.Bone4;
        body.shadowCastingMode=ShadowCastingMode.Off;body.receiveShadows=false;
        body.lightProbeUsage=LightProbeUsage.Off;body.reflectionProbeUsage=ReflectionProbeUsage.Off;
        body.enabled=false;
    }
    int revision=-1;
    public bool Illustrated {get;private set;}
    public void Warm(Sprite pose)
    {
        Sprite unit=TowerMiniature.Get(owner);
        if(unit)Get(unit);else if(pose)Get(pose);
    }
    public void Hide()
    {
        HidePage();
        if(body)body.enabled=false;
        if(source)source.forceRenderingOff=false;
    }
    public void Dispose()
    {
        Hide();
        if(pageMesh)Object.Destroy(pageMesh);
        if(paper)Object.Destroy(paper);
        if(mount)Object.Destroy(mount.gameObject);
    }
    public bool Sync()
    {
        if(!source||!source.sprite||!source.enabled){Hide();return false;}
        Sprite unit=TowerMiniature.Get(owner);
        Illustrated=unit!=null;
        Sprite chosen=unit?unit:source.sprite;
        if(art!=chosen||current==null||!current.mesh||!current.ink||revision!=TowerMiniature.Revision)
        {
            current=Get(chosen);
            if(current==null){Hide();return false;}
            art=chosen;
            revision=TowerMiniature.Revision;
            body.sharedMesh=null;
            body.forceRenderingOff=false;
            current.ink.mainTexture=chosen.texture;
            body.sharedMesh=current.mesh;body.sharedMaterial=current.ink;
            var b=current.bounds;b.Expand(Height*.45f);body.localBounds=b;
            for(int i=0;i<bones.Length;i++)bones[i].SetLocalPositionAndRotation(current.at[i],Quaternion.identity);
        }
        if(body.sortingOrder!=source.sortingOrder)body.sortingOrder=source.sortingOrder;
        if(body.sortingLayerID!=source.sortingLayerID)body.sortingLayerID=source.sortingLayerID;
        var scale=new Vector3(source.flipX?-1:1,source.flipY?-1:1,1);
        Vector3 basePosition=Vector3.zero;
        if(Illustrated)
        {
            Vector3 parent=source.transform.lossyScale;
            float factor=TowerMiniature.Scale(unit,ForestKeep.SlotEdge);
            scale.x*=factor/Mathf.Max(.0001f,Mathf.Abs(parent.x));
            scale.y*=factor/Mathf.Max(.0001f,Mathf.Abs(parent.y));
            var foot=ForestKeep.HeroFoot(owner,source);
            basePosition=source.transform.InverseTransformPoint(foot)-Vector3.Scale(Bottom,scale);
        }
        if(mount.localPosition!=basePosition)mount.localPosition=basePosition;
        if(mount.localScale!=scale)mount.localScale=scale;
        if(last!=source.color||!body.enabled)
        {
            last=source.color;tint.SetColor(Tint,last);body.SetPropertyBlock(tint);
        }
        if(!body.enabled)body.enabled=true;
        if(!source.forceRenderingOff)source.forceRenderingOff=true;
        return true;
    }
    public void Joint(int id,float x,float y,float degrees)
    {
        bones[id].SetLocalPositionAndRotation(current.at[id]+new Vector3(x,y,0)*Height,
            Quaternion.AngleAxis(degrees,Vector3.forward));
    }

    // Same bind poses and weights as the skinned body. Returns a mount-local point.
    public Vector3 Surface(float u,float v)
    {
        Vector3 p=current.bounds.min+Vector3.Scale(current.bounds.size,new Vector3(u,v,0));
        var weights=Weights(u,v);
        Vector3 Move(int i)=>bones[i].localPosition+bones[i].localRotation*(p-current.at[i]);
        return Move(weights.boneIndex0)*weights.weight0+Move(weights.boneIndex1)*weights.weight1+
               Move(weights.boneIndex2)*weights.weight2+Move(weights.boneIndex3)*weights.weight3;
    }
    const int Segments=8;
    Mesh pageMesh;
    Material paper;
    MeshRenderer leaf;
    Vector3[] strip;
    public void PreparePage(Sprite page)
    {
        if(!shader||!page)return;
        var node=new GameObject("Turning page");
        node.layer=source.gameObject.layer;
        node.transform.SetParent(mount,false);
        pageMesh=new Mesh{name="Flexible book leaf"};
        pageMesh.MarkDynamic();
        strip=new Vector3[2*(Segments+1)];
        var uv=new Vector2[strip.Length];
        var triangles=new int[6*Segments];
        var atlas=page.texture;
        Rect r=page.rect;
        for(int i=0;i<=Segments;i++)
        {
            int j=i*2;
            float u=(r.x+1+(r.width-2)*i/Segments)/atlas.width;
            uv[j]=new Vector2(u,(r.y+7.25f)/atlas.height);
            uv[j+1]=new Vector2(u,(r.y+24.75f)/atlas.height);
            if(i==Segments)break;
            int k=i*6;
            triangles[k]=j;triangles[k+1]=j+1;triangles[k+2]=j+2;
            triangles[k+3]=j+2;triangles[k+4]=j+1;triangles[k+5]=j+3;
        }
        pageMesh.vertices=strip;pageMesh.uv=uv;pageMesh.triangles=triangles;
        node.AddComponent<MeshFilter>().sharedMesh=pageMesh;
        paper=new Material(shader){mainTexture=atlas,name="Parchment"};
        leaf=node.AddComponent<MeshRenderer>();leaf.sharedMaterial=paper;
        leaf.shadowCastingMode=ShadowCastingMode.Off;leaf.receiveShadows=false;leaf.enabled=false;
    }
    public void HidePage(){if(leaf&&leaf.enabled)leaf.enabled=false;}
    public void TurnPage(Vector3 spine,float width,float degrees,float turn,float opacity)
    {
        if(!leaf)return;
        float curl=Mathf.Sin(Mathf.PI*turn);
        float a=Mathf.PI*turn;
        for(int j=0;j<=Segments;j++)
        {
            float u=j/(float)Segments;
            float phi=a+.54f*curl*(1-2*u);
            // The spine stays still while the outer edge lags through the turn.
            float x=.46f*u*Mathf.Cos(phi);
            float y=.46f*u*(.78f*Mathf.Sin(phi)+.30f);
            strip[2*j]=new Vector3(x,y,0);
            strip[2*j+1]=new Vector3(x+.044f*u*curl,y+.15f+.08f*u*curl,0);
        }
        pageMesh.vertices=strip;
        pageMesh.bounds=new Bounds(Vector3.zero,Vector3.one*2);
        leaf.transform.SetLocalPositionAndRotation(spine,Quaternion.Euler(0,0,degrees));
        leaf.transform.localScale=Vector3.one*(Height*width);
        leaf.sortingLayerID=source.sortingLayerID;leaf.sortingOrder=source.sortingOrder+3;
        Color shade=Color.Lerp(Color.white,new Color(.78f,.68f,.87f),curl);
        shade.a=opacity*source.color.a;
        paper.SetColor(Tint,shade);
        if(!leaf.enabled)leaf.enabled=true;
    }
}
