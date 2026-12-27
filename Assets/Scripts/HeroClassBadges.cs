using UnityEngine;

using UnityEngine.UI;
using TMPro;

[System.Flags]
public enum HeroClassTag { Auto=0, Summoner=1, Physical=2, Magic=4, Lightning=8, Fire=16, Poison=32, Ice=64, Support=128 }

// Display only. Damage resolution and spell scaling never read the labels.
public sealed class HeroClassBadges : MonoBehaviour
{
    static readonly string[] names={"Призыватель","Физический урон","Магия","Молнии","Огонь","Яд","Лёд","Поддержка"};
    static readonly Color32[] colors={
        new Color32(91,244,179,255),new Color32(230,236,255,255),new Color32(210,139,255,255),
        new Color32(255,216,79,255),new Color32(255,102,47,255),new Color32(159,237,60,255),new Color32(94,211,255,255),
        new Color32(103,242,204,255)};
    static readonly Sprite[] sprites=new Sprite[names.Length];
    readonly Image[] icons=new Image[names.Length];
    TMP_Text title;

    RectTransform strip;
    float width;
    int count;
    const float Gap=7;
    static HeroClassTag Tags(Hero h)
    {
        if(h.IsBeast)return HeroClassTag.Summoner;
        if(h.IsSupport)return HeroClassTag.Support;
        if(h.cardClasses!=HeroClassTag.Auto){
            int tags=(int)h.cardClasses;
            // Map the former knowledge bit on existing serialized prefabs.
            return (HeroClassTag)((tags&255)|((tags&256)!=0?128:0));
        }

        if(h.IsShadeCaster)return HeroClassTag.Summoner|HeroClassTag.Magic;
        if(h.IsNecro||h.IsVoid)return HeroClassTag.Summoner;
        if(h.IsFireMage)return HeroClassTag.Magic|HeroClassTag.Fire;
        if(h.IsIceMage)return HeroClassTag.Magic|HeroClassTag.Ice;
        if(h.IsLightning)return HeroClassTag.Magic|HeroClassTag.Lightning|
            (h.IsThunder&&h.crossbowActiveEvolution==4?HeroClassTag.Summoner:HeroClassTag.Auto);
        return HeroClassTag.Physical;
    }
    static RectTransform Child(Transform parent,string id)
    {
        var node=new GameObject(id,typeof(RectTransform));
        node.layer=parent.gameObject.layer;
        var rt=(RectTransform)node.transform;
        rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
        return rt;
    }
    public static void Show(TMP_Text text,Hero hero)
    {
        if(!Application.isPlaying||!text)return;
        var row=text.GetComponent<HeroClassBadges>();
        if(!row)row=text.gameObject.AddComponent<HeroClassBadges>();
        row.Bind(text,Tags(hero));
    }
    void Bind(TMP_Text text,HeroClassTag tags)
    {
        if(!title){
            title=text;
            strip=Child(title.transform,"Классы");
            strip.pivot=new Vector2(0,.5f);
            title.OnPreRenderText+=Position;
        }
        count=0;
        for(int i=0;i<names.Length;i++)if(((int)tags&(1<<i))!=0)count++;
        strip.gameObject.SetActive(count>0);
        float area=title.rectTransform.rect.width;
        if(area<1)area=220;
        float size=Mathf.Clamp(area*.34f/Mathf.Max(1,count)-2,12,21);
        width=count*(size+2);
        strip.sizeDelta=new Vector2(width,size);
        int k=0;
        for(int i=0;i<names.Length;i++){
            if(((int)tags&(1<<i))==0)continue;
            if(!icons[k])icons[k]=Child(strip,"Знак").gameObject.AddComponent<Image>();
            Image icon=icons[k];
            icon.gameObject.SetActive(true);icon.name=names[i];
            icon.sprite=Symbol(i);icon.raycastTarget=false;
            icon.rectTransform.sizeDelta=new Vector2(size,size);
            icon.rectTransform.anchoredPosition=new Vector2(-width*.5f+size*.5f+k*(size+2),0);
            k++;
        }
        for(;k<icons.Length;k++)if(icons[k])icons[k].gameObject.SetActive(false);

        title.enableAutoSizing=true;
        title.fontSizeMin=Mathf.Min(10f,title.fontSizeMin);
        title.overflowMode=TextOverflowModes.Ellipsis;
        title.textWrappingMode=TextWrappingModes.NoWrap;
        title.margin=new Vector4(count>0?3+width+Gap:3,1,3,1);
        title.SetVerticesDirty();
    }
    void Position(TMP_TextInfo info)
    {
        if(count==0||!strip||info.characterCount==0)return;
        Rect r=title.rectTransform.rect;
        for(int i=0;i<info.characterCount;i++){
            var ch=info.characterInfo[i];if(!ch.isVisible)continue;
            float edge=Mathf.Min(ch.origin,ch.bottomLeft.x);
            float fit=Mathf.Clamp01((edge-Gap-r.xMin-1)/Mathf.Max(1f,width));
            strip.localScale=new Vector3(fit,fit,1);
            strip.anchoredPosition=new Vector2(edge-Gap-width*fit-r.center.x,0);
            break;
        }
    }
    void OnDestroy(){if(title)title.OnPreRenderText-=Position;}

    // Normalized silhouettes. Generated once per class at first use.
    static bool Mark(int id,float x,float y)
    {
        float a=Mathf.Abs(x),b=Mathf.Abs(y);
        switch(id){
            case 0:
                if(y<-.19f)return y>-.54f&&a<.36f&&(a<.08f||Mathf.Abs(a-.27f)<.075f);
                return x*x+(y-.1f)*(y-.1f)<.26f && (a-.205f)*(a-.205f)+y*y>.015f;
            case 1:
                float u=(x+y)*.7071f,v=Mathf.Abs((y-x)*.7071f);
                return (u>-.27f&&u<.7f&&v<Mathf.Min(.14f,.7f-u))||
                    (Mathf.Abs(u+.28f)<.07f&&v<.39f)||(u>-.65f&&u<-.3f&&v<.082f);
            case 2:return a<.155f/(b+.22f)-.16f&&b<.69f||Mathf.Abs(a+b-.63f)<.053f;
            case 3:return (y>-.09f&&y<.69f&&x>.72f*y-.35f&&x<.15f+.29f*y)||(y<.09f&&y>-.69f&&x<.72f*y+.35f&&x>-.15f+.29f*y);
            case 4:return y>-.58f&&y<.69f&&a<Mathf.Min(.47f-.36f*y,.6f-y*.83f)&&
                x*x+(y+.12f)*(y+.12f)<.27f+Mathf.Max(0,y)*.65f&&!(y<-.03f&&a<-.39f*y);
            case 5:return y>-.58f&&y<.64f&&a<Mathf.Min(.50f,.34f-y*.54f)&&
                x*x+(y+.15f)*(y+.15f)<.25f+Mathf.Max(0,y)*.66f&&
                (x+.13f)*(x+.13f)+(y+.17f)*(y+.17f)>.017f;
            case 7: // One shield and cross for both support heroes.
                float edge=Mathf.Min(.555f,.685f+y*.99f);
                bool shield=y>-.68f&&y<.62f-.28f*a&&a<edge;
                bool rim=a>edge-.105f||y>.51f-.28f*a;
                bool cross=(a<.087f&&Mathf.Abs(y-.059f)<.302f)||
                           (a<.284f&&Mathf.Abs(y-.059f)<.087f);
                return shield&&(rim||cross);
            default:
                for(int j=0;j<3;j++){
                    float d=Mathf.Abs(x),h=Mathf.Abs(y);
                    if(h<.66f&&(d<.067f||d<.24f&&Mathf.Abs(h-.27f-d)<.082f))return true;
                    float t=x*.5f-y*.8660254f;y=x*.8660254f+y*.5f;x=t;
                }
                return false;
        }
    }
    static Sprite Symbol(int i)
    {
        if(sprites[i])return sprites[i];
        const int n=64;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;
        var pixels=new Color32[n*n];Color c=colors[i];
        for(int j=0;j<n*n;j++){
            float x=(j%n+.5f)/32f-1,y=(j/n+.5f)/32f-1,r=Mathf.Sqrt(x*x+y*y);
            if(r>.98f)continue;
            Color ink=r>.86f?Color.Lerp(new Color(.42f,.25f,.11f),new Color(1,.86f,.52f),.55f+y*.45f):
                Color.Lerp(new Color(.025f,.04f,.08f),c,.21f*(1-r));
            if(Mark(i,x,y))ink=Color.Lerp(c,Color.white,Mathf.Clamp01(.2f+y*.44f));
            pixels[j]=ink;
        }
        tex.SetPixels32(pixels);tex.Apply(true,true);
        return sprites[i]=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect);
    }
}
