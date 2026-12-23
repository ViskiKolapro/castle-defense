using UnityEngine;

// Original PNGs use a top-left origin. Sprite.rect uses the lower left.
// Only the aiming poses need a non-rectangular outline (the hand of the
// previous mage is above the hem of the next mage).
public static class FrostArt
{
    static readonly Sprite[] forms=new Sprite[10], effects=new Sprite[6],
        mageScenes=new Sprite[4], supportScenes=new Sprite[4];
    static readonly int[] column={0,3,4,1,2};
    static readonly int[,] idleBounds={
        {12,22,264,438,141},{379,25,625,439,517},{722,10,969,441,855},
        {1047,0,1310,440,1190},{1385,0,1687,441,1534}
    };
    static readonly int[,] fxBounds={
        {12,20,480,464},{490,101,1024,393},{1043,7,1502,479},
        {4,482,485,996},{492,482,1007,983},{1016,496,1534,990}
    };
    static readonly int[] top={0,377,710,1062,1400,1774};
    static readonly int[] bottom={0,310,639,984,1312,1774};
    static readonly int[] foot={135,472,817,1162,1546};
    // All full-width images are individual assets. The legacy atlas is accepted
    // only as an alternative to the four separate support backgrounds.
    public static readonly string[] ResourceKeys={
        "Frost/MageForms","Frost/MageEffects","Frost/MagePanoramas",
        "Treasurer/TreasurerEvolution1Background","Treasurer/TreasurerEvolution2Background",
        "Lorekeeper/LorekeeperEvolution1Background","Lorekeeper/LorekeeperEvolution2Background"
    };
    static readonly System.Collections.Generic.Dictionary<string,Texture2D> textures =
        new System.Collections.Generic.Dictionary<string,Texture2D>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntimeCache()=>ClearCache();
    static void ClearCache()
    {
        textures.Clear();
        foreach(var array in new[]{forms,effects,mageScenes,supportScenes})
            System.Array.Clear(array,0,array.Length);
    }
#if UNITY_EDITOR
    public static void RefreshEditorCache()=>ClearCache();
#endif
    public static string SupportKey(bool gold,int stage)
    {
        string hero=gold?"Treasurer":"Lorekeeper";
        return hero+"/"+hero+"Evolution"+stage+"Background";
    }
    public static Texture2D LoadResourceTexture(string key)
    {
        var tex=Resources.Load<Texture2D>(key);
        if(tex!=null)return tex;
        var sprite=Resources.Load<Sprite>(key);
        if(sprite!=null)return sprite.texture;
        foreach(var item in Resources.LoadAll<Sprite>(key))
            if(item!=null&&item.texture!=null)return item.texture;
        return null;
    }
    static Texture2D LoadTexture(string key)
    {
        if(textures.TryGetValue(key,out var tex)&&tex!=null)return tex;
        tex=LoadResourceTexture(key);
#if UNITY_EDITOR
        // As with the Fire Mage, imported PNGs also work in Play Mode if
        // accidentally placed under Sprites or Scripts. The build check still
        // requires real Resources assets, and Prepare copies them there.
        if(tex==null)
        {
            string canonical="Assets/Resources/"+key+".png";
            tex=EditorTexture(canonical);
            if(tex==null)
            {
                string name=System.IO.Path.GetFileName(key);
                foreach(var path in UnityEditor.AssetDatabase.GetAllAssetPaths())
                {
                    if(!path.StartsWith("Assets/",System.StringComparison.OrdinalIgnoreCase)||
                        !path.EndsWith(".png",System.StringComparison.OrdinalIgnoreCase)||
                        !string.Equals(System.IO.Path.GetFileNameWithoutExtension(path),name,System.StringComparison.OrdinalIgnoreCase))continue;
                    tex=EditorTexture(path);
                    if(tex!=null)break;
                }
            }
        }
#endif
        if(tex!=null)textures[key]=tex;
        return tex;
    }
#if UNITY_EDITOR
    static Texture2D EditorTexture(string path)
    {
        if(!System.IO.File.Exists(path))return null;
        var tex=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(tex!=null)return tex;
        foreach(var obj in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
            if(obj is Sprite sprite&&sprite.texture!=null)return sprite.texture;
        // Last-resort editor recovery when Unity has not imported the PNG yet.
        // Never read outside the project or use this in a Windows build.
        Texture2D decoded=null;
        try{
            decoded=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(ImageConversion.LoadImage(decoded,System.IO.File.ReadAllBytes(path),true))
            {
                decoded.name=System.IO.Path.GetFileNameWithoutExtension(path);
                decoded.filterMode=FilterMode.Bilinear;decoded.wrapMode=TextureWrapMode.Clamp;
                return decoded;
            }
        }catch(System.Exception ex){Debug.LogWarning("Castle Defense art: "+path+" — "+ex.Message);}
        if(decoded!=null)
        {
            if(Application.isPlaying)Object.Destroy(decoded);else Object.DestroyImmediate(decoded);
        }
        return null;
    }
#endif
    public static string MissingIceAssets()
    {
        var missing=new System.Collections.Generic.List<string>();
        for(int i=0;i<3;i++)
            if(LoadTexture(ResourceKeys[i])==null)missing.Add("Assets/Resources/"+ResourceKeys[i]+".png");
        return string.Join("\n",missing);
    }
    static Sprite Cut(string key,int w,int h,int l,int t,int r,int b,float pivotX=.5f)
    {
        var tex=LoadTexture("Frost/"+key);
        if(tex==null)return null;
        float sx=tex.width/(float)w, sy=tex.height/(float)h;
        var rect=Rect.MinMaxRect(Mathf.Round(l*sx),Mathf.Round((h-b)*sy),Mathf.Round(r*sx),Mathf.Round((h-t)*sy));
        Sprite s=Sprite.Create(tex,rect,new Vector2(pivotX,.5f),rect.height,0,SpriteMeshType.FullRect);
        s.name=key+"_"+l+"_"+t;
        return s;
    }
    public static Sprite Form(int stage,bool aim=false)
    {
        stage=Mathf.Clamp(stage,0,4);
        int i=column[stage], id=stage+(aim?5:0);
        if(forms[id]!=null)return forms[id];
        if(!aim)
        {
            int a=idleBounds[i,0], b=idleBounds[i,2];
            return forms[id]=Cut("MageForms",1774,887,a,idleBounds[i,1],b,idleBounds[i,3],(idleBounds[i,4]-a)/(float)(b-a));
        }
        int left=bottom[i], right=top[i+1];
        var s=Cut("MageForms",1774,887,left,447,right,858,(foot[i]-left)/(float)(right-left));
        if(s==null)return Form(stage);
        var vertices=new Vector2[8];
        var indices=new ushort[18];
        for(int j=0;j<4;j++)
        {
            float y=j==0?0:j==1?150:j==2?269:411;
            float x1=j<2?0:top[i]-left, x2=j<2?bottom[i+1]-left:right-left;
            float scale=s.rect.width/(right-left);
            vertices[2*j]=new Vector2(Mathf.Clamp(x1*scale,0,s.rect.width),y/411f*s.rect.height);
            vertices[2*j+1]=new Vector2(Mathf.Clamp(x2*scale,0,s.rect.width),y/411f*s.rect.height);
            if(j==3)break;
            int k=2*j;
            indices[6*j]=(ushort)k; indices[6*j+1]=(ushort)(k+2); indices[6*j+2]=(ushort)(k+1);
            indices[6*j+3]=(ushort)(k+1); indices[6*j+4]=(ushort)(k+2); indices[6*j+5]=(ushort)(k+3);
        }
        s.OverrideGeometry(vertices,indices);
        return forms[id]=s;
    }
    public static Sprite Fx(int i)
    {
        if(effects[i]==null) effects[i]=Cut("MageEffects",1536,1024,fxBounds[i,0],fxBounds[i,1],fxBounds[i,2],fxBounds[i,3]);
        return effects[i];
    }
    static Sprite Scene(Sprite[] store,string sheet,int index)
    {
        if(store[index]!=null)return store[index];
        int x=index%2*768, y=index/2*512;
        return store[index]=Cut(sheet,1536,1024,x+2,y+2,x+766,y+510);
    }
    public static Sprite Card(int stage)=>Scene(mageScenes,"MagePanoramas",stage-1);
    public static Sprite SupportCard(bool gold,int stage)
    {
        if(stage<1||stage>2)return null;
        int index=stage-1+(gold?0:2);
        var key=SupportKey(gold,stage);
        if(supportScenes[index]!=null&&supportScenes[index].name==key)return supportScenes[index];
        var tex=LoadTexture(key);
        if(tex!=null)
        {
            // Use every pixel of the full 3:2 artwork. No portrait crop,
            // no mirrored silhouette and no replacement right-hand strip.
            var sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),
                new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            sprite.name=key;
            return supportScenes[index]=sprite;
        }
        return Scene(supportScenes,"SupportPanoramas",index);
    }
}
