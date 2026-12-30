using UnityEngine;

public static class EvolutionCardArt
{
    static Sprite cleanFrame,originalGem;
    static Sprite frameSource;
    static float nextGemSearch;
    static readonly Vector2[] FrameOutline={
        new Vector2(884,88),new Vector2(895,56),new Vector2(931,42),new Vector2(952,51),
        new Vector2(1198,53),new Vector2(1216,45),new Vector2(1230,53),new Vector2(1427,53),
        new Vector2(1474,42),new Vector2(1509,50),new Vector2(1524,65),new Vector2(1531,88),
        new Vector2(1520,124),new Vector2(1520,876),new Vector2(1533,924),new Vector2(1527,952),
        new Vector2(1493,977),new Vector2(1469,976),new Vector2(1446,962),new Vector2(970,962),
        new Vector2(929,978),new Vector2(903,970),new Vector2(887,944),new Vector2(884,924),
        new Vector2(899,886),new Vector2(899,131),new Vector2(894,116)
    };
    static readonly Vector2[] GemOutline={
        new Vector2(1144,890),new Vector2(1158,872),new Vector2(1178,857),new Vector2(1197,869),
        new Vector2(1210,890),new Vector2(1194,909),new Vector2(1178,925),new Vector2(1158,909)
    };
    public static Sprite SharedFrame()
    {
        if(cleanFrame!=null)return cleanFrame;
        if(frameSource==null)frameSource=FireMageSetup.LoadEvolutionCard(1);
        return Frame(frameSource);
    }
    static Sprite Frame(Sprite source)
    {
        if(source==null)return null;
        if(cleanFrame!=null&&frameSource==source)return cleanFrame;
        if(cleanFrame!=null){Object.Destroy(cleanFrame.texture);Object.Destroy(cleanFrame);}
        frameSource=source;cleanFrame=Cut(source,new Rect(.575f,0,.425f,1),FrameOutline);
        return cleanFrame;
    }
    public static Sprite Gem(HeroPanelController panel=null)
    {
        if(originalGem)return originalGem;
        if(Time.realtimeSinceStartup<nextGemSearch)return null;
        nextGemSearch=Time.realtimeSinceStartup+1f;
        Sprite red=null,blue=null;
        foreach(var image in Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!image.sprite)continue;
            if(image.name=="VictoriaRedEvolution1Image")red=image.sprite;
            else if(image.name=="VictoriaBlueEvolution1Image")blue=image.sprite;
            if(red&&blue)break;
        }
        if(red)originalGem=VictoriaGem(red);
        if(!originalGem&&blue)originalGem=VictoriaGem(blue);
        if(originalGem)return originalGem;
        Hero h=panel!=null?panel.crossbowman:null;
        if(!h||!h.crossbowCard1)
            foreach(var hero in Object.FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(hero&&hero.IsCrossbowman&&hero.crossbowCard1){h=hero;break;}
        if(h&&h.crossbowCard1)
        {
            originalGem=Cut(h.crossbowCard1,new Rect(1140f/1536f,94f/1024f,75f/1536f,77f/1024f),GemOutline);
            if(originalGem)originalGem.name="Emerald - Evolution price";
        }
        return originalGem;
    }
    static Sprite VictoriaGem(Sprite source)
    {
        var previous=RenderTexture.active;
        RenderTexture rt=null;
        Texture2D read=null,output=null;
        try
        {
            var rect=source.textureRect;
            if(rect.width<300||rect.height<200)return null;
            const int w=288,h=174;
            rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Vector2 atlas=new Vector2(source.texture.width,source.texture.height);
            var size=new Vector2(rect.width/atlas.x,rect.height/atlas.y);
            var origin=new Vector2(rect.x/atlas.x,rect.y/atlas.y);
            Graphics.Blit(source.texture,rt,Vector2.Scale(size,new Vector2(w/1536f,h/1024f)),
                origin+Vector2.Scale(size,new Vector2(1024f/1536f,48f/1024f)));
            RenderTexture.active=rt;
            read=new Texture2D(w,h,TextureFormat.RGBA32,false);
            read.ReadPixels(new Rect(0,0,w,h),0,0,false);
            var pixels=read.GetPixels32();
            var columns=new int[w];var rows=new int[h];
            int left=0,right=w-1,bottom=0,top=h-1,count=0;
            for(int y=6;y<h-6;y++)for(int x=24;x<w-20;x++)
            {
                var c=pixels[y*w+x];
                if(c.a<128||c.g<125||c.b<75||c.g<c.r+48||c.b<c.r+24||c.b<c.g*.38f)continue;
                columns[x]++;rows[y]++;count++;
            }
            while(left<w&&columns[left]<4)left++;
            while(right>left&&columns[right]<4)right--;
            while(bottom<h&&rows[bottom]<4)bottom++;
            while(top>bottom&&rows[top]<4)top--;
            int bw=right-left+1,bh=top-bottom+1;
            if(count<120||bw<28||bh<28||bw>106||bh>106||bw<bh*.68f||bh<bw*.68f)return null;
            const int side=80;
            var dst=new Color32[side*side];
            float cx=(left+right)*.5f,cy=(bottom+top)*.5f;
            float radius=Mathf.Max(bw,bh)*.525f;
            for(int y=0;y<side;y++)for(int x=0;x<side;x++)
            {
                float u=(x-39.5f)/37f,v=(y-39.5f)/37f;
                if(!Inside(new Vector2(1177f+u*33f,891f-v*34f),GemOutline))continue;
                int sx=Mathf.Clamp(Mathf.RoundToInt(cx+u*radius),0,w-1);
                int sy=Mathf.Clamp(Mathf.RoundToInt(cy+v*radius),0,h-1);
                dst[y*side+x]=pixels[sy*w+sx];
            }
            output=new Texture2D(side,side,TextureFormat.RGBA32,true);
            output.wrapMode=TextureWrapMode.Clamp;output.filterMode=FilterMode.Trilinear;
            output.SetPixels32(dst);output.Apply(true,true);
            var result=Sprite.Create(output,new Rect(0,0,side,side),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            result.name="Emerald - Victoria price";
            output=null;
            return result;
        }
        catch(System.Exception e){Debug.LogWarning("Victoria emerald: "+e.Message);return null;}
        finally
        {
            RenderTexture.active=previous;
            if(rt!=null)RenderTexture.ReleaseTemporary(rt);
            if(read)Object.Destroy(read);
            if(output)Object.Destroy(output);
        }
    }
    static bool Inside(Vector2 point,Vector2[] poly)
    {
        bool inside=false;
        for(int i=0,j=poly.Length-1;i<poly.Length;j=i++){
            var a=poly[i];var b=poly[j];
            if((a.y>point.y)!=(b.y>point.y)&&point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
        }
        return inside;
    }
    static Sprite violetFrame;
    internal static Sprite KnowledgeFrame(){
        if(violetFrame)return violetFrame;
        if(!frameSource)frameSource=FireMageSetup.LoadEvolutionCard(1);
        if(frameSource)violetFrame=Cut(frameSource,new Rect(.575f,0,.425f,1),FrameOutline,true);
        return violetFrame;
    }
    static Sprite Cut(Sprite source,Rect uv,Vector2[] poly,bool violet=false)
    {
        RenderTexture rt=null;Texture2D output=null;var old=RenderTexture.active;
        try{
            var r=source.textureRect;
            int x=Mathf.RoundToInt(r.x+r.width*uv.x),y=Mathf.RoundToInt(r.y+r.height*uv.y);
            int w=Mathf.Min(Mathf.RoundToInt(r.width*uv.width),source.texture.width-x);
            int h=Mathf.Min(Mathf.RoundToInt(r.height*uv.height),source.texture.height-y);
            if(w<1||h<1)return null;
            rt=RenderTexture.GetTemporary(source.texture.width,source.texture.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Graphics.Blit(source.texture,rt);RenderTexture.active=rt;
            output=new Texture2D(w,h,TextureFormat.RGBA32,false);
            output.ReadPixels(new Rect(x,y,w,h),0,0,false);output.Apply();
            var pixels=output.GetPixels32();
            for(int py=0;py<h;py++)for(int px=0;px<w;px++){
                float sx=(x+px+.5f-r.x)/r.width*1536f;
                float sy=(1f-(y+py+.5f-r.y)/r.height)*1024f;
                if(!Inside(new Vector2(sx,sy),poly))pixels[py*w+px].a=0;
                else if(violet){
                    Color c=pixels[py*w+px];
                    float v=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
                    Color dark=new Color(.025f,.013f,.058f,c.a);
                    Color mid=new Color(.48f,.24f,.76f,c.a);
                    Color light=new Color(.96f,.87f,1,c.a);
                    pixels[py*w+px]=v<.62f?Color.Lerp(dark,mid,v/.62f):Color.Lerp(mid,light,(v-.62f)/.38f);
                }
            }
            output.SetPixels32(pixels);output.wrapMode=TextureWrapMode.Clamp;output.filterMode=FilterMode.Bilinear;output.Apply(false,true);
            var result=Sprite.Create(output,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            output=null;return result;
        }catch(System.Exception e){Debug.LogWarning("Evolution art: "+e.Message);return null;}
        finally{RenderTexture.active=old;if(rt!=null)RenderTexture.ReleaseTemporary(rt);if(output!=null)Object.Destroy(output);}
    }
}
