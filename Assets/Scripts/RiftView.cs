using UnityEngine;

internal sealed class RiftView
{
    readonly Hero actor;
    readonly GameObject root;
    readonly SpriteRenderer source,hole;
    readonly SpriteRenderer[] bar=new SpriteRenderer[4];
    readonly Material ring,abyss;
    float opened;

    bool prepared;
    readonly RoadFracture fault=new RoadFracture();
    public RiftView(SpriteRenderer mage){
        root=new GameObject("Пустота");source=mage;actor=mage.GetComponent<Hero>();
        ring=new Material(Resources.Load<Shader>("Rift/Gate"));
        abyss=new Material(Resources.Load<Shader>("Rift/Abyss"));
        hole=Sprite("Чёрная дыра",ThunderFx.Pixel,21);
        hole.sharedMaterial=abyss;
        hole.gameObject.SetActive(false);
        for(int i=0;i<4;i++){
            bar[i]=Sprite("Индикатор",ThunderFx.Pixel,65+i);
            bar[i].color=i%2==0?new Color(.04f,.02f,.12f):i==1?new Color(.14f,.97f,1):new Color(.79f,.44f,1);
        }
    }
    public SpriteRenderer Sprite(string label,Sprite spr,int order){
        var go=new GameObject(label);go.transform.SetParent(root.transform,false);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=spr;r.sortingOrder=order;
        r.sortingLayerID=source.sortingLayerID;return r;
    }
    public SpriteRenderer Gate(){
        var r=Sprite("Врата",ThunderFx.Pixel,RoadDepth.ReferenceOrder);
        r.sharedMaterial=ring;return r;
    }
    public void Open(Vector2 p,Vector2 span){
        opened=Time.time;abyss.SetFloat("_Clock",0);
        hole.transform.position=p;hole.transform.localScale=new Vector3(span.x*2.68f/1.5f,span.y*2.68f/1.5f,1);
        hole.gameObject.SetActive(true);
    }
    public void Close(){hole.gameObject.SetActive(false);}
    public void Tick(float time,float mana,bool second,float passive){
        if(second&&!prepared){fault.Prepare();prepared=true;}
        if(hole.gameObject.activeSelf)abyss.SetFloat("_Clock",time-opened);
        ring.SetFloat("_Clock",time);
        Vector3 foot=ForestKeep.HeroFoot(actor,source);
        float h=ForestKeep.Active?ForestKeep.SlotEdge:source.bounds.size.y;
        for(int i=0;i<4;i++){
            var r=bar[i];r.enabled=i<2||second;if(!r.enabled)continue;
            float fraction=i%2==0?1:(i==1?mana:passive);
            float w=h*.64f;
            r.transform.position=foot+new Vector3((fraction-1)*w*.5f,h*(1.03f+(i/2)*.073f),0);
            r.transform.localScale=new Vector3(w*fraction,h*(i%2==0?.055f:.033f),1);
        }
    }
    public void Echo(bool on){if(on)fault.Open();else fault.Close();}
    public void Fracture(float progress)=>fault.Tick(Mathf.Clamp01(progress)*5f);
    public void Hide(){
        if(!root)return;
        Close();Echo(false);foreach(var r in bar)r.enabled=false;
    }
    public void Dispose(){
        fault.Dispose();
        Object.Destroy(root);Object.Destroy(ring);Object.Destroy(abyss);
    }
}

// Two disconnected banks sharing the original terrain UVs. Only the gap between
// the banks uses the depth material. The collision lanes remain in world space.
internal sealed class RoadFracture
{
    const int Columns=169,Stride=8;
    readonly Vector3[] vertices=new Vector3[Columns*Stride];
    readonly float[] axis=new float[Columns],opening=new float[Columns];
    Mesh surface;
    Material depth;
    Texture2D stars;
    SpriteRenderer original;
    MeshRenderer draw;
    Camera eye;
    Vector3 offset;
    bool visible;
    Rect lane;
    float rim;

    bool Build(){
        var keep=ForestKeep.Existing();
        if(!keep||!keep.roadMesh)return false;
        original=keep.roadMesh.GetComponent<SpriteRenderer>();
        var shader=Resources.Load<Shader>("Rift/Crack");
        var bytes=Resources.Load<TextAsset>("Rift/Nebula");
        if(!original||!original.sprite||!shader||!shader.isSupported||!bytes)return false;
        stars=new Texture2D(2,2,TextureFormat.RGBA32,true);
        if(!stars.LoadImage(bytes.bytes,true)){Object.Destroy(stars);return false;}
        stars.wrapMode=TextureWrapMode.Clamp;
        depth=new Material(shader){mainTexture=stars};
        var go=new GameObject("Разлом дороги",typeof(MeshFilter),typeof(MeshRenderer));
        go.SetActive(false);
        go.transform.SetParent(original.transform,false);
        draw=go.GetComponent<MeshRenderer>();
        draw.sortingLayerID=original.sortingLayerID;draw.sortingOrder=original.sortingOrder;
        draw.sharedMaterials=new[]{original.sharedMaterial,depth};
        var props=new MaterialPropertyBlock();
        original.GetPropertyBlock(props);
        props.SetTexture("_MainTex",original.sprite.texture);
        props.SetVector("_Flip",Vector4.one);
        props.SetColor("_RendererColor",original.color);
        draw.SetPropertyBlock(props,0);
        surface=new Mesh{name="Road banks and aperture"};surface.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh=surface;
        var b=original.sprite.bounds;
        var tex=UnityEngine.Sprites.DataUtility.GetOuterUV(original.sprite);
        var uv=new Vector2[vertices.Length];
        var colors=shades;
        var bank=new System.Collections.Generic.List<int>();
        var gap=new System.Collections.Generic.List<int>();
        var tr=original.transform;
        float lo=tr.InverseTransformPoint(new Vector3(lane.xMin,lane.center.y,0)).x;
        float hi=tr.InverseTransformPoint(new Vector3(lane.xMax,lane.center.y,0)).x;
        float mid=tr.InverseTransformPoint(new Vector3(0,lane.center.y,0)).y;
        float scale=lane.height/tr.lossyScale.y;
        rim=scale*.018f;
        lo=Mathf.Clamp(lo,b.min.x,b.max.x);
        hi=Mathf.Clamp(hi,lo,b.max.x);
        var rng=new System.Random(347);
        for(int i=0;i<Columns;i++){
            int k=i*Stride;
            float u=Mathf.Clamp01((i-1f)/(Columns-3));
            float x=i==0?b.min.x:i==Columns-1?b.max.x:Mathf.Lerp(lo,hi,u);
            float jag=(float)rng.NextDouble()-.5f;
            float seam=mid+scale*(.025f*Mathf.Sin(32*u)+.014f*Mathf.Sin(93*u)+.044f*jag);
            axis[i]=seam;
            opening[i]=scale*(.106f+.023f*Mathf.Sin(43*u)+.032f*jag)*Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)*32);
            for(int j=0;j<Stride;j++){
                float y=j==0?b.min.y:j==5?b.max.y:j==1?seam-scale*.018f:j==4?seam+scale*.018f:seam;
                vertices[k+j]=new Vector3(x,y,0);
                colors[k+j]=Color.white;
                uv[k+j]=j>=6?new Vector2(u,j-6):new Vector2(
                    Mathf.Lerp(tex.x,tex.z,Mathf.InverseLerp(b.min.x,b.max.x,x)),
                    Mathf.Lerp(tex.y,tex.w,Mathf.InverseLerp(b.min.y,b.max.y,y)));
            }
            if(i==0)continue;
            Quad(bank,k);Quad(bank,k+1);Quad(bank,k+3);Quad(bank,k+4);Quad(gap,k+6);
        }
        surface.vertices=vertices;surface.uv=uv;surface.colors=colors;surface.subMeshCount=2;
        surface.SetTriangles(bank,0);surface.SetTriangles(gap,1);
        return true;
    }
    static void Quad(System.Collections.Generic.List<int> index,int k){
        index.Add(k-Stride);index.Add(k-Stride+1);index.Add(k);
        index.Add(k);index.Add(k-Stride+1);index.Add(k+1);
    }
    public void Prepare(){
        if(draw||!Camera.main||!Castle.BattleCastle)return;
        lane=IceMageCombat.Road(Castle.BattleCastle);
        Build();
    }
    public void Open(){
        Close();
        eye=Camera.main;
        if(!eye||!Castle.BattleCastle)return;
        lane=IceMageCombat.Road(Castle.BattleCastle);
        if(!draw&&!Build())return;
        if(!original||!original.enabled||original.forceRenderingOff)return;
        visible=true;original.forceRenderingOff=true;draw.gameObject.SetActive(true);
        Tick(0);
    }
    void Unshake(){
        if(eye&&offset.sqrMagnitude>0)eye.transform.position-=offset;
        offset=Vector3.zero;
    }
    public void Tick(float seconds){
        if(!visible)return;
        if(!draw||!original||!eye){Close();return;}
        Unshake();
        float shake=.0031f*eye.orthographicSize*Mathf.Clamp01(seconds*9)*Mathf.Clamp01((2-seconds)*3);
        offset=new Vector3(Mathf.Sin(seconds*63)+.32f*Mathf.Cos(seconds*91),Mathf.Sin(seconds*84),0)*shake;
        eye.transform.position+=offset;
        float seal=Mathf.SmoothStep(0,1,Mathf.Clamp01((5-seconds)/.62f));
        float glow=Mathf.SmoothStep(0,1,Mathf.Clamp01((seconds-2)*3))*seal;
        var colors=shades;
        for(int i=0;i<Columns;i++){
            float u=Mathf.Clamp01((i-1f)/(Columns-3));
            float split=Mathf.SmoothStep(0,1,Mathf.Clamp01((seconds-u*1.78f)/.22f))*seal;
            int k=i*Stride;
            float half=opening[i]*split;
            float edge=axis[i];
            vertices[k+1].y=edge-half-rim;
            vertices[k+2].y=vertices[k+6].y=edge-half;
            vertices[k+3].y=vertices[k+7].y=edge+half;
            vertices[k+4].y=edge+half+rim;
            // Stretch a thin band of the same road texture into a fractured stone lip.
            float strength=split*Mathf.Clamp01(Mathf.Min(u,1-u)*32);
            Color lip=Color.Lerp(Color.white,new Color(.29f+.23f*glow,.19f+.22f*glow,.17f+.66f*glow),strength);
            colors[k]=colors[k+1]=colors[k+4]=colors[k+5]=colors[k+6]=colors[k+7]=Color.white;
            colors[k+2]=colors[k+3]=lip;
        }
        surface.vertices=vertices;surface.colors=colors;
        depth.SetFloat("_Seconds",seconds);
        if(glow>0)CastleWorld.Flash(new Vector2(lane.xMin,lane.center.y),new Vector2(lane.xMax,lane.center.y),.37f*glow);
    }
    readonly Color[] shades=new Color[Columns*Stride];
    public void Close(){
        Unshake();
        if(!visible)return;
        if(original)original.forceRenderingOff=false;
        if(draw)draw.gameObject.SetActive(false);
        visible=false;
    }
    public void Dispose(){
        Close();
        if(draw)Object.Destroy(draw.gameObject);
        if(surface)Object.Destroy(surface);
        if(depth)Object.Destroy(depth);
        if(stars)Object.Destroy(stars);
    }
}
