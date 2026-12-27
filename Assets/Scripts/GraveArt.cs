using UnityEngine;

internal static class GraveArt {
    static readonly Rect[] cells={
        new Rect(152,619,356,623),
        new Rect(694,619,397,633),
        new Rect(88,13,475,559),
        new Rect(659,13,488,606),
        new Rect(32,801,211,195),
        new Rect(286,798,212,206),
        new Rect(542,825,214,184),
        new Rect(800,798,213,197),
        new Rect(1053,801,212,189),
        new Rect(1307,802,215,191),
        new Rect(23,532,211,197),
        new Rect(263,537,213,196),
        new Rect(523,535,176,228),
        new Rect(773,535,240,194),
        new Rect(1023,536,250,180),
        new Rect(1293,535,232,173),
        new Rect(24,288,206,193),
        new Rect(287,287,196,205),
        new Rect(543,313,197,184),
        new Rect(800,286,195,194),
        new Rect(1052,287,197,187),
        new Rect(1312,289,199,189),
        new Rect(16,21,179,201),
        new Rect(267,19,194,203),
        new Rect(517,20,210,206),
        new Rect(766,20,228,206),
        new Rect(1020,19,253,204),
        new Rect(1273,20,259,200)
    };
    static readonly float[] hips={
        .46f,.46f,.46f,.46f,.46f,.46f,
        .45f,.46f,.48f,.41f,.35f,.34f,
        .45f,.45f,.45f,.45f,.45f,.45f,
        .47f,.44f,.41f,.38f,.34f,.32f
    };
    static Sprite[] parts=new Sprite[28];
    static Texture2D army,forms;
    static Sprite card,arrow;
    static Texture2D Load(string id){
        var data=Resources.Load<TextAsset>("Grave/"+id);
        var t=new Texture2D(2,2,TextureFormat.RGBA32,id!="Legion");
        t.LoadImage(data.bytes,true);Resources.UnloadAsset(data);
        t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;
        return t;
    }
    internal static Sprite Form(int stage,bool tower){
        int i=(tower?2:0)+(stage==1?1:0);
        if(!forms)forms=Load("Forms");
        if(!parts[i])parts[i]=Sprite.Create(forms,cells[i],Vector2.one*.5f,cells[i].height,0,SpriteMeshType.FullRect);
        return parts[i];
    }
    internal static Sprite Bone(bool bow,bool attack,int frame){
        int k=(bow?12:0)+(attack?6:0)+frame;
        if(!army)army=Load("Army");
        if(!parts[4+k])parts[4+k]=Sprite.Create(army,cells[4+k],new Vector2(hips[k],0),197,0,SpriteMeshType.FullRect);
        return parts[4+k];
    }
    internal static void Warm(bool archers){
        for(int i=0;i<(archers?24:12);i++)Bone(i>=12,i%12>=6,i%6);
    }
    internal static Sprite Card{
        get{
            if(!card){
                var t=Load("Legion");
                card=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,t.height,0,SpriteMeshType.FullRect);
            }
            return card;
        }
    }
    internal static Sprite Arrow{
        get{
            if(!arrow){
                var t=new Texture2D(64,12,TextureFormat.RGBA32,false);
                for(int x=0;x<64;x++)for(int y=0;y<12;y++){
                    float dy=Mathf.Abs(y-5.5f);
                    t.SetPixel(x,y,x>=51&&dy<(64-x)*.45f?new Color(.68f,1,.78f):
                        x<13&&dy<5-x*.28f?new Color(.08f,.61f,.32f):
                        dy<1.5f?new Color(.24f,.16f,.09f):Color.clear);
                }
                t.Apply(false,true);
                arrow=Sprite.Create(t,new Rect(0,0,64,12),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
            }
            return arrow;
        }
    }
}
