using UnityEngine;
using UnityEngine.UI;

internal static class ReportPortraits
{
    static readonly Sprite[] icons=new Sprite[4];
    static Sprite bow;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){
        for(int i=0;i<icons.Length;i++)if(icons[i])Object.Destroy(icons[i]);
        if(bow){Object.Destroy(bow.texture);Object.Destroy(bow);}
        bow=null;
    }

    internal static Sprite Drain(int stage,bool mana){
        bool blue=stage>=3||(stage==0&&mana);
        int k=(blue?2:0)+(mana?1:0);
        if(icons[k])return icons[k];
        var art=VictoriaEvolutionController.DrainArt(blue);
        if(!art||!art.texture||art.packed&&art.packingRotation!=SpritePackingRotation.None)
            return ReportArt.Get(mana?7:6);
        var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(art);
        var tex=art.texture;
        float sx=(uv.z-uv.x)*tex.width/1536f,sy=(uv.w-uv.y)*tex.height/1024f;
        float x=mana&&!blue?95:90,y=mana?(blue?280:318):210;
        Rect crop=new Rect(uv.x*tex.width+(896+x-32)*sx,uv.y*tex.height+(640-y-32)*sy,64*sx,64*sy);
        return icons[k]=Sprite.Create(tex,crop,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
    }

    internal static void DrawBow(RectTransform root){
        if(!bow)bow=MakeBow();
        var overlay=CastleUITheme.Rect(root,"ArmsAndBow",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        CastleUITheme.ImageAt(overlay,Color.white,bow).preserveAspect=true;
    }

    static Sprite MakeBow(){
        const int n=208;
        var pixels=new Color32[n*n];
        Color32 edge=new Color32(34,19,14,255),wood=new Color32(160,90,38,255),
            sleeve=new Color32(36,70,120,255),glove=new Color32(202,146,88,255),
            trim=new Color32(255,193,91,255);
        void Line(Vector2 a,Vector2 b,float width,Color32 color){
            var d=b-a;
            float r=width*.5f,den=Mathf.Max(.000001f,d.sqrMagnitude);
            int x0=Mathf.Max(0,Mathf.FloorToInt(n*(Mathf.Min(a.x,b.x)-r)));
            int x1=Mathf.Min(n-1,Mathf.CeilToInt(n*(Mathf.Max(a.x,b.x)+r)));
            int y0=Mathf.Max(0,Mathf.FloorToInt(n*(Mathf.Min(a.y,b.y)-r)));
            int y1=Mathf.Min(n-1,Mathf.CeilToInt(n*(Mathf.Max(a.y,b.y)+r)));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                Vector2 p=new Vector2((x+.5f)/n,(y+.5f)/n)-a;
                if((p-d*Mathf.Clamp01(Vector2.Dot(p,d)/den)).sqrMagnitude<=r*r)pixels[y*n+x]=color;
            }
        }
        var shoulder=new Vector2(.546f,.526f);
        var f=new Vector2(.848f,-.53f);var u=new Vector2(-f.y,f.x);
        var grip=shoulder+f*.324f+u*.013f;
        var tips=grip-.095f*f;var hand=tips;
        Line(shoulder,grip,.089f,edge);Line(shoulder,grip,.053f,sleeve);
        Line(tips-.344f*u,tips+.344f*u,.015f,edge);
        for(int sign=-1;sign<=1;sign+=2){
            var end=tips+u*(sign*.344f);
            var mid=grip+u*(sign*.212f)+f*.027f;
            for(int coat=0;coat<2;coat++){
                Vector2 prev=grip;
                for(int j=1;j<=10;j++){
                    float t=j/10f;
                    var p=Vector2.Lerp(Vector2.Lerp(grip,mid,t),Vector2.Lerp(mid,end,t),t);
                    Line(prev,p,Mathf.Lerp(.059f,.034f,t)*(coat==0?1f:.55f),coat==0?edge:j==9?trim:wood);
                    prev=p;
                }
            }
        }
        Line(grip-.035f*u,grip+.035f*u,.075f,edge);
        Line(grip-.03f*u,grip+.03f*u,.05f,glove);
        var s=shoulder+new Vector2(-.137f,-.021f);
        var e=Vector2.Lerp(s,hand,.42f)+Vector2.down*.093f;
        Line(s,e,.124f,edge);Line(e,hand,.099f,edge);
        Line(s,e,.087f,sleeve);Line(e,hand,.064f,sleeve);
        Line(hand-f*.067f,hand,.068f,glove);
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        tex.SetPixels32(pixels);tex.Apply(true,true);
        return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
    }
}
