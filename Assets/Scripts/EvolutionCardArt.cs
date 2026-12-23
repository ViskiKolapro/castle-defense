using UnityEngine;

// Reuse the original card pixels while removing the original illustration
// outside the ornamental frame. The hero illustration is a separate UI layer.
public static class EvolutionCardArt
{
    static Sprite cleanFrame,originalGem;
    static Sprite frameSource,gemSource;
    // Coordinates in the original 1536x1024 blank Fire Mage illustration, top-left origin.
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
        Hero h=panel!=null?panel.crossbowman:null;
        if(h==null){
            foreach(var hero in Object.FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(hero!=null&&hero.IsCrossbowman&&hero.crossbowCard1!=null){h=hero;break;}
        }
        var source=h!=null?h.crossbowCard1:null;
        if(source==null)return null;
        if(originalGem!=null&&gemSource==source)return originalGem;
        if(originalGem!=null){Object.Destroy(originalGem.texture);Object.Destroy(originalGem);}
        gemSource=source;
        originalGem=Cut(source,new Rect(1140f/1536f,94f/1024f,75f/1536f,77f/1024f),GemOutline);
        return originalGem;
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
    static Sprite Cut(Sprite source,Rect uv,Vector2[] poly)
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
            }
            output.SetPixels32(pixels);output.wrapMode=TextureWrapMode.Clamp;output.filterMode=FilterMode.Bilinear;output.Apply(false,true);
            var result=Sprite.Create(output,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            output=null;return result;
        }catch(System.Exception e){Debug.LogWarning("Evolution art: "+e.Message);return null;}
        finally{RenderTexture.active=old;if(rt!=null)RenderTexture.ReleaseTemporary(rt);if(output!=null)Object.Destroy(output);}
    }
}
