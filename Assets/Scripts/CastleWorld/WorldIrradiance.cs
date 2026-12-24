using UnityEngine;

// Screen-aligned XY field. One upload per frame, independent of how many sprites
// receive the light. The camera in BattleScene is orthographic, looking along +Z.
internal sealed class WorldIrradiance
{
    const int W=192,H=108;
    readonly Color32[] pixels=new Color32[W*H];
    readonly Texture2D map;
    float left,bottom,px,py;
    readonly bool[] occupied=new bool[24*14];
    public WorldIrradiance(Material target)
    {
        map=new Texture2D(W,H,TextureFormat.RGBA32,false,true)
        {
            name="Castle · incident light", filterMode=FilterMode.Bilinear,
            wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.DontSave
        };
        target.SetTexture("_CDLight",map);
    }
    public void Begin(Camera camera,Material target)
    {
        System.Array.Clear(pixels,0,pixels.Length);
        System.Array.Clear(occupied,0,occupied.Length);
        float height=Mathf.Max(.01f,camera.orthographicSize*2);
        float width=height*camera.aspect;
        Vector3 c=camera.transform.position;
        left=c.x-width*.5f; bottom=c.y-height*.5f;
        px=W/width; py=H/height;
        target.SetVector("_CDView", new Vector4(left,bottom,1/width,1/height));
    }
    // Soft union. A pile of frozen enemies must not create a white rectangle.
    static byte Mix(byte v,float power)
    {
        int b=Mathf.Clamp((int)(255f*power+.5f),0,255);
        return (byte)(v>b?v:b);
    }
    public void Paint(Vector2 pos,Vector2 radius,Vector3 rgb,Vector2 core=default)
    {
        float x=(pos.x-left)*px-.5f,y=(pos.y-bottom)*py-.5f;
        float rx=Mathf.Max(1,radius.x*px),ry=Mathf.Max(1,radius.y*py);
        float cx=core.x*px,cy=core.y*py;
        int x0=Mathf.Max(0,Mathf.CeilToInt(x-rx-cx)),x1=Mathf.Min(W-1,Mathf.FloorToInt(x+rx+cx));
        int y0=Mathf.Max(0,Mathf.CeilToInt(y-ry-cy)),y1=Mathf.Min(H-1,Mathf.FloorToInt(y+ry+cy));
        if(x0>x1||y0>y1)return;
        // Mark 8x8 tiles touched by this light, with room for all four
        // bilinear taps of the shadow slope. Unlit tiles have zero slope.
        int ax=Mathf.Max(0,x0-5)>>3,bx=Mathf.Min(W-1,x1+5)>>3;
        int ay=Mathf.Max(0,y0-5)>>3,by=Mathf.Min(H-1,y1+5)>>3;
        for(int j=ay;j<=by;j++)for(int i=ax;i<=bx;i++)occupied[j*24+i]=true;
        float ix=1/rx,iy=1/ry;
        for(int j=y0;j<=y1;j++)
        {
            float dy=Mathf.Max(0,Mathf.Abs(j-y)-cy)*iy;
            float fall=1-dy*dy;
            for(int i=x0;i<=x1;i++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(i-x)-cx)*ix;
                float k=fall-dx*dx;
                if(k<=0)continue;
                k=k*k;
                int index=j*W+i;
                Color32 v=pixels[index];
                pixels[index]=new Color32(Mix(v.r,rgb.x*k),Mix(v.g,rgb.y*k),Mix(v.b,rgb.z*k),255);
            }
        }
    }
    // Read the existing CPU light grid, never the GPU texture. Interpolation
    // keeps the cast stable when a foot crosses a texel or a flame moves.
    float Luma(int i)
    {
        var c=pixels[i];
        return (.36f*c.r+.43f*c.g+.21f*c.b)/255f;
    }
    float Energy(float x,float y)
    {
        x=Mathf.Clamp(x,0,W-1.001f);y=Mathf.Clamp(y,0,H-1.001f);
        int i=(int)y*W+(int)x;
        float u=x-(int)x,v=y-(int)y;
        return Mathf.Lerp(Mathf.Lerp(Luma(i),Luma(i+1),u),Mathf.Lerp(Luma(i+W),Luma(i+W+1),u),v);
    }
    public Vector2 Slope(Vector3 foot)
    {
        float x=(foot.x-left)*px-.5f,y=(foot.y-bottom)*py-.5f;
        int tile=(Mathf.Clamp((int)y,0,H-1)>>3)*24+(Mathf.Clamp((int)x,0,W-1)>>3);
        if(!occupied[tile])return Vector2.zero;
        // Positive X points away from a brighter light on the left.
        float l=Energy(x-3,y),r=Energy(x+3,y),b=Energy(x,y-2.4f),t=Energy(x,y+2.4f);
        return new Vector2(l-r,Mathf.Max(Mathf.Max(l,r),Mathf.Max(b,t)));
    }
    public void End(){map.SetPixels32(pixels);map.Apply(false,false);}
    public void Dispose(){Object.Destroy(map);}
}
