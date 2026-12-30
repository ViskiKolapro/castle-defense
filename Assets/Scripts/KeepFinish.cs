using UnityEngine;
using UnityEngine.UI;

internal static class KeepFinish
{
    static Sprite stone,corner,chain;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){
        foreach(var s in new[]{stone,corner,chain})if(s){Object.Destroy(s.texture);Object.Destroy(s);}
        stone=corner=chain=null;
    }
    static Sprite Paint(string name,int width,int height,System.Func<float,float,Color> sample){
        var tex=new Texture2D(width,height,TextureFormat.RGBA32,true){
            name=name,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[width*height];
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            pixels[y*width+x]=sample(x+.5f,y+.5f);
        tex.SetPixels32(pixels);tex.Apply(true,true);
        return Sprite.Create(tex,new Rect(0,0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
    static float Noise(float x,float y)=>Mathf.PerlinNoise(x+13.37f,y+19.71f)-.5f;
    static Color Slate(float x,float y){
        float u=x/384f,v=y/256f;
        float a=Noise(x*.016f,y*.021f),b=Noise(.052f*x,.061f*y);
        float fold=Noise(.024f*x+a,.037f*y+.83f*a+.24f*b);
        float grit=Noise(x*.33f,y*.41f);
        float seam=Mathf.Clamp01(1-Mathf.Abs(fold+.09f)*39);
        float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
        float light=.56f+.15f*v+.32f*a+.20f*b+.18f*fold+.14f*grit-.09f*seam
            -.34f*Mathf.Exp(-edge*17);
        var c=Color.Lerp(new Color(.043f,.056f,.072f),new Color(.245f,.304f,.35f),light);
        float patina=Mathf.Clamp01((a-b*.31f+.4f*grit-.12f)*1.15f);
        return Color.Lerp(c,new Color(.32f,.235f,.14f),patina*.39f);
    }
    static Color Brass(float t)=>Color.Lerp(new Color(.26f,.115f,.042f),new Color(1,.845f,.49f),t);
    static Color Corner(float x,float y){
        float a=Mathf.Min(x,y),b=Mathf.Max(x,y);
        float d=Mathf.Abs(x-17)+Mathf.Abs(y-17);
        if(d<7)return d<4?Brass(.8f+.18f*Mathf.Sin(y)):Brass(.23f);
        if(a<5&&b<91)return Brass(.45f+.4f*Mathf.Sin(a*.94f));
        if(b<68&&a<12&&a>8)return Brass(.8f-.006f*b);
        if(Mathf.Abs(a-10)+Mathf.Abs(b-70)<6)return Brass(.75f);
        if(a>=10&&x+y<31)return Brass(.47f+.25f*Mathf.Sin(x+y));
        if(a>10&&Mathf.Abs(x+y-46)<1.8f)return Brass(.75f);
        if(a>10&&a<18&&Mathf.Abs(x+y-55)<1.5f)return Brass(.55f);
        return Color.clear;
    }
    static Color Link(float x,float y){
        float u=x-24;
        Color c=Color.clear;
        if(Mathf.Abs(u)<6)c=Brass(.16f+.13f*Mathf.Cos(.69f*y-.4f*u));
        for(int i=0;i<11;i++){
            float v=y-25-36*i;
            if(Mathf.Abs(v)>27)continue;
            float w=i%2==0?12:5;
            float tail=v-Mathf.Clamp(v,-12,12);
            float r=Mathf.Sqrt(u*u+tail*tail*w*w/121)-w;
            float thickness=i%2==0?5:3.6f;
            if(Mathf.Abs(r)>thickness+1)continue;
            float light=.46f-.17f*u/w+.17f*v/24+.28f*Mathf.Cos(.58f*r+.9f);
            c=Mathf.Abs(r)>thickness?new Color(.05f,.034f,.023f):Brass(light);
        }
        float radius=Vector2.Distance(new Vector2(u,y-22),Vector2.zero);
        if(radius<21)c=radius>18?Brass(.22f):radius>14?Brass(.71f):radius>10?Brass(.09f):Brass(.57f+(y-22-u)*.028f);
        return c;
    }
    internal static void Panel(RectTransform host,bool tree=false){
        if(!host||host.Find("SlateInlay"))return;
        if(!stone)stone=Paint("Slate",384,256,Slate);
        if(!corner)corner=Paint("Corner",96,96,Corner);
        var r=CastleUITheme.Rect(host,"SlateInlay",Vector2.zero,Vector2.one,new Vector2(6,6),new Vector2(-6,-6));
        r.SetAsFirstSibling();
        CastleUITheme.ImageAt(r,tree?Color.white:new Color(.84f,.86f,.9f,.84f),stone);
        for(int i=0;i<4;i++){
            var a=new Vector2(i%2,i/2);
            var p=CastleUITheme.Rect(r,"Brass"+i,a,a,Vector2.zero,Vector2.zero);
            p.pivot=Vector2.zero;p.anchoredPosition=Vector2.zero;
            p.sizeDelta=Vector2.one*(tree?49:29);
            p.localScale=new Vector3(1-2*a.x,1-2*a.y,1);
            CastleUITheme.ImageAt(p,new Color(1,1,1,.84f),corner);
        }
    }
    internal static void Tree(GameObject tree){
        if(!tree)return;
        CastleUITheme.Panel(tree);
        Panel(tree.transform as RectTransform,true);
        var back=tree.transform.Find("BackButton");
        if(!back)return;
        CastleUITheme.StyleButton(back.GetComponent<Button>());
        var label=back.GetComponentInChildren<Text>(true);
        if(label){label.color=CastleUITheme.Ivory;label.resizeTextForBestFit=true;label.resizeTextMaxSize=22;}
    }
    internal static void Hang(RectTransform board){
        Panel(board);
        if(!chain)chain=Paint("Hanging iron",48,384,Link);
        for(int i=0;i<2;i++){
            var pin=new Vector2(i==0?.101f:.899f,1);
            var r=CastleUITheme.Rect(board,"Chain"+i,pin,pin,new Vector2(-12,-20),new Vector2(12,172));
            CastleUITheme.ImageAt(r,Color.white,chain);
        }
    }
    internal static Scrollbar Scroll(RectTransform frame){
        var track=CastleUITheme.Rect(frame,"HistoryTrack",new Vector2(.217f,.055f),new Vector2(.238f,.755f),Vector2.zero,Vector2.zero);
        CastleUITheme.ImageAt(track,new Color(.035f,.045f,.055f,.94f),null,true);
        var rail=CastleUITheme.Rect(track,"Rail",new Vector2(.43f,0),new Vector2(.57f,1),Vector2.zero,Vector2.zero);
        CastleUITheme.ImageAt(rail,new Color(.46f,.32f,.16f));
        var zone=CastleUITheme.Rect(track,"Travel",Vector2.zero,Vector2.one,new Vector2(2,2),new Vector2(-2,-2));
        var grip=CastleUITheme.Rect(zone,"Grip",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var img=CastleUITheme.ImageAt(grip,Color.white,CastleUITheme.Frame(true),true);
        for(int i=-1;i<=1;i++){
            var rib=CastleUITheme.Rect(grip,"Rib"+i,new Vector2(.26f,.5f),new Vector2(.74f,.5f),new Vector2(0,i*4-1),new Vector2(0,i*4+1));
            CastleUITheme.ImageAt(rib,CastleUITheme.Gold);
        }
        var bar=track.gameObject.AddComponent<Scrollbar>();
        bar.direction=Scrollbar.Direction.BottomToTop;bar.handleRect=grip;bar.targetGraphic=img;
        bar.navigation=new Navigation{mode=Navigation.Mode.None};
        return bar;
    }
}
