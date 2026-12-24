using System;
using System.Collections.Generic;
using UnityEngine;

// Discard transparent import margins only in UI copies. Never edit source
// textures, SpriteRenderer sprites, atlas, pixels-per-unit or game colliders.
public static class UIPortraitTrim
{
    static readonly Dictionary<Sprite,Sprite> cache=new Dictionary<Sprite,Sprite>();
    static readonly Dictionary<Sprite,Vector3> ground=new Dictionary<Sprite,Vector3>();
    // Bottom offset and horizontal extents of the opaque boot pixels in the trimmed sprite.
    public static Vector3 BootLine(Sprite sprite)=>sprite && ground.TryGetValue(sprite,out var v)?v:new Vector3(.024f,.24f,.56f);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){cache.Clear();ground.Clear();}
    public static Sprite Visible(Sprite source)
    {
        if(source==null)return null;
        if(cache.TryGetValue(source,out var result)&&result!=null)return result;
        try{result=Build(source);}
        catch(Exception){result=source;}
        if(result==null)result=source;
        cache[source]=result;
        return result;
    }
    static Sprite Build(Sprite source)
    {
        var tex=source.texture;if(tex==null)return source;
        // Rotated packed atlas sprites cannot be read as simple rectangles.
        if(source.packed&&source.packingRotation!=SpritePackingRotation.None)return source;
        Rect rect;
        try{rect=source.textureRect;}
        catch{if(source.packed)return source;rect=source.rect;}
        int x=Mathf.RoundToInt(rect.x),y=Mathf.RoundToInt(rect.y);
        int w=Mathf.RoundToInt(rect.width),h=Mathf.RoundToInt(rect.height);
        if(w<2||h<2||x<0||y<0||x+w>tex.width||y+h>tex.height)return source;
        Color32[] pixels=null;
        if(tex.isReadable)
        {
            try
            {
                var all=tex.GetPixels32();pixels=new Color32[w*h];
                for(int j=0;j<h;j++)Array.Copy(all,(y+j)*tex.width+x,pixels,j*w,w);
            }
            catch{pixels=null;}
        }
        if(pixels==null)
        {
            // Imported sprites are usually non-readable; a temporary GPU copy is
            // enough to inspect alpha without changing texture import settings.
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            Texture2D read=null;
            try
            {
                Graphics.Blit(tex,rt,new Vector2(w/(float)tex.width,h/(float)tex.height),new Vector2(x/(float)tex.width,y/(float)tex.height));
                RenderTexture.active=rt;
                read=new Texture2D(w,h,TextureFormat.RGBA32,false);
                read.ReadPixels(new Rect(0,0,w,h),0,0,false);
                read.Apply(false,false);pixels=read.GetPixels32();
            }
            finally
            {
                RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
                if(read!=null)UnityEngine.Object.Destroy(read);
            }
        }
        int minX=w,minY=h,maxX=-1,maxY=-1;
        for(int yy=0;yy<h;yy++)for(int xx=0;xx<w;xx++)
        {
            if(pixels[yy*w+xx].a<20)continue;
            minX=Mathf.Min(minX,xx);maxX=Mathf.Max(maxX,xx);minY=Mathf.Min(minY,yy);maxY=Mathf.Max(maxY,yy);
        }
        if(maxX<minX||maxY<minY)return source;
        int sole=minY,lo=maxX,hi=minX;
        for(int row=sole;row<=Mathf.Min(maxY,sole+Mathf.Max(1,(maxY-sole)/20));row++)
            for(int col=minX;col<=maxX;col++)if(pixels[row*w+col].a>=50){lo=Mathf.Min(lo,col);hi=Mathf.Max(hi,col);}
        if(hi<=lo){lo=minX;hi=maxX;}
        // Keep a small symmetric padding around the visible sprite.
        int margin=Mathf.Max(1,Mathf.RoundToInt(Mathf.Max(maxX-minX+1,maxY-minY+1)*.025f));
        minX=Mathf.Max(0,minX-margin);minY=Mathf.Max(0,minY-margin);
        maxX=Mathf.Min(w-1,maxX+margin);maxY=Mathf.Min(h-1,maxY+margin);
        int cw=maxX-minX+1,ch=maxY-minY+1;
        Vector3 footprint=new Vector3((sole-minY)/(float)ch,(lo-minX)/(float)cw,(hi+1-minX)/(float)cw);
        if(cw==w&&ch==h){ground[source]=footprint;return source;}
        var cropped=new Color32[cw*ch];
        for(int j=0;j<ch;j++)Array.Copy(pixels,(minY+j)*w+minX,cropped,j*cw,cw);
        var output=new Texture2D(cw,ch,TextureFormat.RGBA32,false);
        output.name=source.name+"_UIVisible";output.filterMode=FilterMode.Bilinear;output.wrapMode=TextureWrapMode.Clamp;
        output.SetPixels32(cropped);output.Apply(false,true);
        var sprite=Sprite.Create(output,new Rect(0,0,cw,ch),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
        sprite.name=source.name+"_UIVisible";
        ground[sprite]=footprint;
        return sprite;
    }
}
