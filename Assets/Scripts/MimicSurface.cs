using UnityEngine;

public sealed class MimicSurface : MonoBehaviour
{
    const int W=160,H=176;
    const float Ppu=72f;
    readonly Color32[] pixels=new Color32[W*H];
    readonly float[] depths=new float[W*H];
    sealed class Piece {
        internal Transform node;
        internal Vector3[] vertices,screen;
        internal int[] indices;
        internal Color32[] colors;
    }
    readonly Piece[] pieces=new Piece[4];
    Texture2D map;
    Sprite frame;
    float last=-1f;
    bool wasOpen;
    internal void Init(SpriteRenderer image)
    {
        map=new Texture2D(W,H,TextureFormat.RGBA32,false){
            name="Mimic RGBA",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        frame=Sprite.Create(map,new Rect(0,0,W,H),new Vector2(.5f,32f/H),Ppu,0,SpriteMeshType.FullRect);
        frame.hideFlags=HideFlags.DontSave;
        image.sprite=frame;
        image.spriteSortPoint=SpriteSortPoint.Pivot;
    }
    internal void Bind(int i,Transform node,Mesh mesh){
        pieces[i]=new Piece{node=node,vertices=mesh.vertices,indices=mesh.triangles,
            colors=mesh.colors32,screen=new Vector3[mesh.vertexCount]};
    }
    internal void Draw(float age,float opened)
    {
        bool open=opened>=0;
        if(age>last&&age-last<1f/40f&&open==wasOpen)return;
        last=age;wasOpen=open;
        System.Array.Clear(pixels,0,pixels.Length);
        var inv=transform.worldToLocalMatrix;
        foreach(var piece in pieces){
            var matrix=inv*piece.node.localToWorldMatrix;
            var q=piece.screen;
            for(int i=0;i<q.Length;i++){
                var v=matrix.MultiplyPoint3x4(piece.vertices[i]);
                q[i]=new Vector3(W*.5f+Ppu*v.x,32+Ppu*v.y,v.z);
            }
            var ids=piece.indices;
            var colors=piece.colors;
            for(int k=0;k<ids.Length;k+=3){
                int a=ids[k],b=ids[k+1],c=ids[k+2];
                Triangle(q[a],q[b],q[c],colors[a],colors[b],colors[c],piece==pieces[0]);
            }
        }
        for(int y=1;y<H-1;y++)
        for(int x=1;x<W-1;x++){
            int i=y*W+x;
            var c=pixels[i];
            if(c.a<245)continue;
            if(pixels[i-1].a<245||pixels[i+1].a<245||pixels[i-W].a<245||pixels[i+W].a<245)
                pixels[i]=new Color32(39,26,30,c.a);
            else if(pixels[i+W].r+42<c.r && c.r>95)
                pixels[i]=new Color32((byte)Mathf.Min(255,c.r+24),(byte)Mathf.Min(255,c.g+17),(byte)Mathf.Min(255,c.b+9),c.a);
        }
        map.SetPixels32(pixels);
        map.Apply(false,false);
    }
    void Triangle(Vector3 a,Vector3 b,Vector3 c,Color32 A,Color32 B,Color32 C,bool shadow)
    {
        float ux=b.x-a.x,uy=b.y-a.y,vx=c.x-a.x,vy=c.y-a.y;
        float det=ux*vy-uy*vx;
        if(Mathf.Abs(det)<.00001f)return;
        float inv=1f/det;
        int left=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))));
        int right=Mathf.Min(W-1,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
        int lo=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))));
        int hi=Mathf.Min(H-1,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
        for(int y=lo;y<=hi;y++){
            float dy=y+.5f-a.y;
            for(int x=left;x<=right;x++){
                float dx=x+.5f-a.x;
                float u=(dx*vy-dy*vx)*inv,v=(dy*ux-dx*uy)*inv,w=1f-u-v;
                if(u<-.00001f||v<-.00001f||w<-.00001f)continue;
                int index=y*W+x;
                float z=shadow?100f:w*a.z+u*b.z+v*c.z;
                if(pixels[index].a!=0&&depths[index]<z)continue;
                depths[index]=z;
                pixels[index]=new Color32((byte)(A.r*w+B.r*u+C.r*v+.5f),
                    (byte)(A.g*w+B.g*u+C.g*v+.5f),(byte)(A.b*w+B.b*u+C.b*v+.5f),
                    shadow?(byte)(A.a*w+B.a*u+C.a*v+.5f):(byte)255);
            }
        }
    }
    void OnDestroy(){
        if(frame)Destroy(frame);
        if(map)Destroy(map);
    }
}
