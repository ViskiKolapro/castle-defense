using UnityEngine;
internal static class RiftArt
{
    static readonly Sprite[] actors=new Sprite[6],portraits=new Sprite[6];
    static Sprite apprentice;
    static Texture2D Load(string id,bool story=false,bool discard=false){
        if(story)id="Chronicle/"+id;else id="Rift/"+id;
        var data=Resources.Load<TextAsset>(id);
        if(!data)throw new System.InvalidOperationException("Missing "+id);
        var t=new Texture2D(2,2,TextureFormat.RGBA32,!discard);
        if(!t.LoadImage(data.bytes,discard))throw new System.InvalidOperationException(id);
        t.wrapMode=TextureWrapMode.Clamp;t.filterMode=discard?FilterMode.Bilinear:FilterMode.Trilinear;
        return t;
    }
    static Sprite Full(string id){
        var t=Load(id);
        return Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,t.height,0,SpriteMeshType.FullRect);
    }
    static readonly string[] scenes={"Volts","Thunder","Field","Legion","Cosmos"};
    static readonly Sprite[] cards=new Sprite[5],veil=new Sprite[6],symbols=new Sprite[16];
    static int Index(bool abyss,int stage)=>abyss?stage+2:stage-1;
    public static Sprite Card(bool abyss,int stage){
        int i=Index(abyss,stage);
        if(!cards[i]){
            var t=Load(scenes[i],true,true);
            cards[i]=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,t.height,0,SpriteMeshType.FullRect);
        }
        return cards[i];
    }
    static readonly Vector2[] bounds={new Vector2(.626f,.948f),new Vector2(.635f,.946f),new Vector2(.63f,.948f),new Vector2(.625f,.946f),new Vector2(.64f,.957f)};
    static readonly float[] bottoms={.121f,.108f,.099f,.108f,.105f};
    static readonly Color[] accents={new Color32(255,206,102,255),new Color32(104,203,255,255),new Color32(255,138,234,255),new Color32(91,238,251,255),new Color32(214,150,255,255)};
    public static Vector2 Range(bool abyss,int stage)=>bounds[Index(abyss,stage)];
    public static float Bottom(bool abyss,int stage)=>bottoms[Index(abyss,stage)];
    public static Color Accent(bool abyss,int stage)=>accents[Index(abyss,stage)];
    static readonly Sprite[] busts=new Sprite[5],poses=new Sprite[6];
    static readonly Rect[] swings={
        new Rect(43,544,377,408),new Rect(561,544,355,466),new Rect(1093,544,414,468),
        new Rect(10,68,524,351),new Rect(539,66,472,368),new Rect(1068,53,388,397)
    };
    // Pin the hip rather than the centre of the extended sword and its trail.
    static readonly float[] hips={.44f,.46f,.38f,.345f,.36f,.41f};
    public static Sprite Swing(int frame){
        if(!poses[frame]){
            var t=Load("Slashes",true,true);
            for(int i=0;i<poses.Length;i++){
                poses[i]=Sprite.Create(t,swings[i],new Vector2(hips[i],187f/swings[i].height),374,0,SpriteMeshType.FullRect);
                poses[i].name="ShadeSwing"+i;
            }
        }
        return poses[frame];
    }
    public static Sprite Bust(bool abyss,int stage){
        int k=Index(abyss,stage);
        if(!busts[k]){
            var t=Load("Regalia",true,true);
            for(int i=0;i<5;i++){
                var cell=new Rect((i%3)*512+32,i<3?514:0,448,i<3?510:514);
                busts[i]=Sprite.Create(t,cell,Vector2.one*.5f,508,0,SpriteMeshType.FullRect);
            }
        }
        return busts[k];
    }
    static Sprite Tile(bool icon,int key){
        var sheet=icon?symbols:veil;
        if(!sheet[key]){
            var t=Load(icon?"Symbols":"Veil",true);
            for(int i=0;i<sheet.Length;i++){
                Rect r=tiles[(icon?6:0)+i];
                sheet[i]=Sprite.Create(t,r,Vector2.one*.5f,r.height,0,SpriteMeshType.FullRect);
                sheet[i].name=(icon?"Skill":i<3?"RiftStory":"RiftMini")+i;
            }
        }
        return sheet[key];
    }
    public static Sprite Icon(int key)=>Tile(true,key);
    static readonly Rect[] tiles={
        new Rect(31, 523, 366, 492),
        new Rect(533, 523, 368, 492),
        new Rect(1027, 523, 401, 501),
        new Rect(37, 12, 399, 467),
        new Rect(560, 13, 388, 469),
        new Rect(1043, 10, 448, 499),
        new Rect(72, 946, 190, 276),
        new Rect(330, 954, 278, 259),
        new Rect(698, 945, 194, 279),
        new Rect(1023, 952, 182, 266),
        new Rect(27, 654, 268, 267),
        new Rect(337, 663, 270, 258),
        new Rect(639, 683, 302, 204),
        new Rect(965, 654, 282, 265),
        new Rect(25, 356, 269, 244),
        new Rect(347, 355, 251, 258),
        new Rect(647, 354, 282, 265),
        new Rect(969, 348, 273, 282),
        new Rect(22, 41, 282, 268),
        new Rect(330, 42, 285, 261),
        new Rect(640, 39, 296, 283),
        new Rect(969, 44, 278, 271),
    };
    public static Sprite Portrait(bool abyss,int stage){
        if(!abyss&&stage==0)return apprentice?apprentice:(apprentice=Full("Base"));
        return abyss?Tile(false,Mathf.Clamp(stage,0,2)):Cell(false,stage-1);
    }
    public static Sprite Unit(int stage,bool copy)=>copy?Cell(true,3):Tile(false,3+Mathf.Clamp(stage,0,2));
    // Measured alpha bounds, lower-left coordinates. No full texture readback at runtime.
    static readonly Rect[] cells={
        new Rect(52,497,367,458),
        new Rect(553,488,375,456),
        new Rect(1020,473,478,542),
        new Rect(21,17,426,378),
        new Rect(517,17,441,364),
        new Rect(982,17,526,430),
        new Rect(66,549,348,472),
        new Rect(583,550,359,470),
        new Rect(1107,549,321,469),
        new Rect(84,8,287,532),
        new Rect(572,5,321,532),
        new Rect(1012,4,495,545)
    };
    static Sprite Cell(bool small,int key){
        var sprites=small?actors:portraits;
        if(sprites[key])return sprites[key];
        var t=Load(small?"Units":"Portraits");
        for(int i=0;i<6;i++){
            Rect rect=cells[(small?0:6)+i];
            sprites[i]=Sprite.Create(t,rect,Vector2.one*.5f,rect.height,0,SpriteMeshType.FullRect);
            sprites[i].name=(small?"RiftMini":"RiftStory")+i;
        }
        return sprites[key];
    }
}
