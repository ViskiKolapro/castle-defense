using UnityEngine;

internal static class ReportArt
{
    const int N=96;
    static readonly Sprite[] badges=new Sprite[8];
    static readonly Color32[] hues={
        new Color32(240,168,46,255),new Color32(91,169,232,255),
        new Color32(169,94,241,255),new Color32(55,200,179,255),
        new Color32(242,98,67,255),new Color32(230,143,51,255),
        new Color32(229,53,84,255),new Color32(56,130,254,255)};
    static Texture2D sheet;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){
        for(int i=0;i<badges.Length;i++)if(badges[i])Object.Destroy(badges[i]);
        if(sheet)Object.Destroy(sheet);
        sheet=null;
    }
    internal static Sprite Get(int k){
        if(!sheet)Bake();
        return badges[k];
    }

    static float Line(float x,float y,float a,float b,float c,float d){
        float dx=c-a,dy=d-b,t=Mathf.Clamp01(((x-a)*dx+(y-b)*dy)/(dx*dx+dy*dy));
        x-=a+t*dx;y-=b+t*dy;return Mathf.Sqrt(x*x+y*y);
    }
    static bool Mark(int k,float x,float y){
        float a=Mathf.Abs(x),b=Mathf.Abs(y);
        switch(k){
        case 0: return (a<.055f&&b<.46f)||(b<.055f&&a<.40f)||
                Line(a,y,.04f,-.36f,.34f,-.08f)<.058f;
        case 1: return a<.33f&&y<.35f-.32f*a&&y>-.42f+.94f*a&&
                (a<.047f||y>.23f-.32f*a||a>.231f||y<-.28f+.94f*a);
        case 2: return a+.67f*b<.32f&&(a+.67f*b>.21f||a*b<.005f)
                ||Line(a,b,.3f,.25f,.38f,.34f)<.035f;
        case 3: return Line(x,y,-.04f,.36f,.30f,.03f)<.068f||
                Line(x,y,.30f,.03f,-.04f,-.30f)<.068f||
                Line(x,y,-.36f,.22f,-.14f,.02f)<.05f||
                Line(x,y,-.14f,.02f,-.36f,-.19f)<.05f;
        case 4: return Mathf.Abs(Mathf.Sqrt(x*x+y*y)-.32f)<.046f||
                Line(x,y,-.34f,-.34f,.36f,.36f)<.063f;
        case 5: return Line(a,y,.31f,.36f,0,-.10f)<.063f||
                Line(a,y,0,-.10f,.17f,-.34f)<.054f||
                Line(a,y,.04f,-.26f,.22f,-.10f)<.05f;
        case 6: return (a-.17f)*(a-.17f)+(y-.15f)*(y-.15f)<.042f||
                (y<.16f&&a<.37f&&y>-.36f+1.15f*a);
        default: return y<.47f&&y>-.34f&&
                (y>-.06f?a<(.47f-y)*.54f:x*x+(y+.06f)*(y+.06f)<.078f);
        }
    }
    static void Bake(){
        var pixels=new Color32[8*N*N];
        for(int k=0;k<8;k++)for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            float x=(i+.5f)*2/N-1,y=(j+.5f)*2/N-1,a=Mathf.Abs(x),b=Mathf.Abs(y);
            float d=(k==0||k==1||k==5)?Mathf.Max(a/.79f,Mathf.Max(y+.30f*a,-y+.73f*a)):
                Mathf.Max(b,Mathf.Max(a,.73f*(a+b)));
            if(d>.91f)continue;
            Color hue=hues[k];
            float gleam=Mathf.Clamp01(.54f+.4f*y-.24f*x);
            Color edge=Color.Lerp(new Color(.44f,.23f,.08f),new Color(1,.91f,.59f),gleam);
            Color ink=Color.Lerp(hue*.23f,hue,Mathf.Clamp01(.84f-.70f*d+.22f*y));
            if(d>.86f||d>.72f&&d<.765f)ink=new Color(.09f,.05f,.08f);
            else if(d>.76f)ink=Color.Lerp(edge,Color.white,d>.835f?.24f:0);
            else if(d>.67f)ink=Color.Lerp(hue,Color.white,.26f);
            else if(Mark(k,x,y))ink=Color.Lerp(new Color(1,.87f,.57f),Color.white,gleam);
            else if(Mark(k,x-.02f,y+.052f))ink*=.29f;
            ink.a=1;pixels[j*N*8+k*N+i]=ink;
        }
        sheet=new Texture2D(N*8,N,TextureFormat.RGBA32,true){name="Battle emblems",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        sheet.SetPixels32(pixels);sheet.Apply(true,true);
        for(int i=0;i<8;i++)badges[i]=Sprite.Create(sheet,new Rect(i*N,0,N,N),Vector2.one*.5f,N,0,SpriteMeshType.FullRect);
    }
}
