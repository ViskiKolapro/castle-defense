#if UNITY_EDITOR
using UnityEngine;
using UnityEditor.AssetImporters;
using System.IO;
using System.Collections.Generic;

// Three unmodified production textures. Sprite rectangles are in top-left art pixels.
// All sub-assets are persistent, so local changes to the unpacked scene survive a reload.
[ScriptedImporter(3,"paintkeep")]
public sealed class PaintedKeepImporter : ScriptedImporter
{
    const float P=94.1f;
    AssetImportContext context;
    Sprite meadowArt;
    Transform root;
    ForestKeep world;
    readonly Dictionary<string,Transform> groups=new Dictionary<string,Transform>();
    Texture2D Texture(BinaryReader b,string label,int width,int height)
    {
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false,false){name=label};
        var bytes=b.ReadBytes(b.ReadInt32());
        if(!ImageConversion.LoadImage(t,bytes,false)||t.width!=width||t.height!=height)
            throw new InvalidDataException("Unexpected layer "+label);
        t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
        if(label=="Valley")MakeMeadow(t);
        t.Apply(false,true);
        context.AddObjectToAsset("tex_"+label,t);
        return t;
    }
    // Continue the road border and the original flowers into a clear building area.
    void MakeMeadow(Texture2D valley)
    {
        int w=valley.width,h=101+ForestKeep.LiftPixels;
        var src=valley.GetPixels32();
        var dst=new Color32[w*h];
        // Sample at source resolution. Mirror the middle patch and hide the two
        // joins in short, irregular overlaps. Keep the original road fringe.
        for(int x=0;x<w;x++)
        {
            float bend=4*Mathf.Sin(x*.016f)+2*Mathf.Sin(x*.039f);
            for(int y=0;y<h;y++)
            {
                int top=h-1-y;
                int border=top<40?100-top:Mathf.Min(y,100);
                int first=Mathf.Clamp(439+top,439,555);
                int second=Mathf.Clamp(358+top,439,555);
                float cross=Mathf.SmoothStep(0,1,Mathf.InverseLerp(95,109,top+bend));
                var grass=Color32.Lerp(src[(940-first)*w+x],src[(940-second)*w+w-1-x],cross);
                float mix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,24,top))*
                          Mathf.SmoothStep(0,1,Mathf.InverseLerp(70,89,y+bend));
                dst[y*w+x]=Color32.Lerp(src[border*w+x],grass,mix);
            }
        }
        // A small luminance-only detail pass at import time. No extra draw call.
        var detail=(Color32[])dst.Clone();
        for(int y=2;y<h-7;y++)for(int x=2;x<w-2;x++)
        {
            int i=y*w+x;
            int near=Luma(dst[i-1])+Luma(dst[i+1])+Luma(dst[i-w])+Luma(dst[i+w]);
            int far=Luma(dst[i-2])+Luma(dst[i+2])+Luma(dst[i-2*w])+Luma(dst[i+2*w]);
            int delta=Mathf.Clamp((8*Luma(dst[i])-near-far)/16,-13,13);
            var c=dst[i];
            detail[i]=new Color32((byte)Mathf.Clamp(c.r+delta,0,255),
                (byte)Mathf.Clamp(c.g+delta,0,255),(byte)Mathf.Clamp(c.b+delta,0,255),c.a);
        }
        var meadow=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Meadow",wrapMode=TextureWrapMode.Clamp};
        meadow.SetPixels32(detail);meadow.Apply(false,true);
        context.AddObjectToAsset("tex_Meadow",meadow);
        meadowArt=Cut(meadow,"Meadow",0,0,w,h);
    }
    static int Luma(Color32 c)=>(c.r*3+c.g*6+c.b)/10;
    Sprite Cut(Texture2D t,string id,int x,int y,int w,int h)
    {
        var a=Sprite.Create(t,new Rect(x,t.height-y-h,w,h),new Vector2(.5f,0),P,0,SpriteMeshType.FullRect);
        a.name=id;context.AddObjectToAsset("art_"+id,a);
        return a;
    }
    Transform Group(string label)
    {
        if(!groups.TryGetValue(label,out var group))
        {
            group=new GameObject(label).transform;group.SetParent(root,false);
            groups.Add(label,group);
        }
        return group;
    }
    SpriteRenderer Put(string group,string id,Sprite sprite,float x,float bottom,float w,float h,int order)
    {
        var go=new GameObject(id);var t=go.transform;
        t.SetParent(Group(group),false);
        t.localPosition=new Vector3((x-836)/P,(470.5f-bottom)/P,0);
        t.localScale=new Vector3(w/sprite.rect.width,h/sprite.rect.height,1);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;
        return sr;
    }
    public override void OnImportAsset(AssetImportContext ctx)
    {
        context=ctx;groups.Clear();
        Texture2D valley,fort,atlas;
        using(var b=new BinaryReader(File.OpenRead(ctx.assetPath)))
        {
            if(b.ReadInt32()!=303)throw new InvalidDataException("Painted keep");
            valley=Texture(b,"Valley",1671,941);
            fort=Texture(b,"Stonekeep",1049,1499);
            atlas=Texture(b,"Grove",1254,1254);
        }
        root=new GameObject("Forest Keep · Painted").transform;
        world=root.gameObject.AddComponent<ForestKeep>();
        world.painted=true;world.meadowArt=meadowArt;
        Put("Terrain","Hills",Cut(valley,"Hills",0,0,1671,559),836,559,1672,559,-50);
        world.roadMesh=Put("Terrain","Road",Cut(valley,"Road",0,558,1671,283),836,841,1672,283,-49).transform;
        Put("Terrain","Verge",Cut(valley,"Verge",0,840,1671,101),836,941,1672,101,-48);
        var oak=Cut(atlas,"Oak",5,2,435,424);
        var birch=Cut(atlas,"Grove oak",442,62,393,353);
        var pine=Cut(atlas,"Pine",928,22,240,408);
        var cloud=Cut(atlas,"Cloud",2,921,420,225);
        var rocks=Cut(atlas,"Stones",428,926,400,229);
        var flame=Cut(atlas,"Fire",950,904,187,258);
        var fence=Cut(atlas,"Yard",5,543,420,207);
        var board=Cut(atlas,"Sign",490,497,304,265);
        var barrel=Cut(atlas,"Cask",919,483,250,289);
        world.clouds.Add(Put("Wind","Cloud west",cloud,538,159,312,119,-42).transform);
        world.clouds.Add(Put("Wind","Cloud east",cloud,1350,165,456,169,-42).transform);
        Put("Trees","Old oak",oak,110,445,505,475,-32);
        Put("Trees","Oak by the wall",birch,799,448,262,226,-34);
        Put("Trees","East oak",oak,1506,462,339,293,-33).flipX=true;
        Put("Trees","Pine left",pine,454,423,141,242,-36);
        Put("Trees","Pine middle",pine,520,423,102,184,-37);
        Put("Trees","Pine right",pine,1639,425,139,261,-38);
        Put("Trees","Distant pine",pine,949,418,77,133,-39);
        Put("Trees","Pine behind oak",pine,1297,410,76,126,-39);
        Put("Yard","Fence and quivers",fence,148,519,378,104,-22);
        Put("Front","Sign",board,862,922,101,88,-7);
        Put("Front","Cask",barrel,966,924,98,110,-7);
        Put("Stones","Boulders",rocks,276,957,236,118,-8);
        Put("Stones","East stones",rocks,1465,945,162,88,-8).flipX=true;
        Put("Stones","Small rocks",rocks,1238,877,115,57,-9);
        Put("Front","Leaves west",rocks,16,985,256,163,-6);
        Put("Front","Leaves east",rocks,1653,1003,268,176,-6).flipX=true;
        // Original reference extent 304..714 by 240..823. Bottom-centred art pivot.
        const float sx=410f/960,sy=583f/1426;
        var gate=Put("Fortress","Keep",Cut(fort,"Keep",40,23,960,1426),509,823,410,583,0);
        world.gate=gate.transform;
        var lip=Put("Fortress","Parapet",Cut(fort,"Lip",210,433,583,38),
            304+(501.5f-40)*sx,240+(471-23)*sy,583*sx,38*sy,22);
        lip.transform.SetParent(world.gate,true);
        foreach(int x in new[]{268,721})
        {
            var f=Put("Fortress","Torch "+x,flame,304+(x-40)*sx,240+(1194-23)*sy,26,38,3);
            f.transform.SetParent(world.gate,true);world.torches.Add(f.transform);
        }
        ctx.AddObjectToAsset("main",root.gameObject);ctx.SetMainObject(root.gameObject);
    }
}
#endif
