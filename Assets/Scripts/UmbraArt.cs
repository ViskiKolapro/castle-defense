using UnityEngine;
internal static class UmbraArt {
    static readonly Rect[] rects={
        new Rect(8,527,424,467),new Rect(527,527,425,465),new Rect(1036,527,487,495),
        new Rect(40,8,386,449),new Rect(553,8,390,448),new Rect(1049,7,425,497)};
    static Texture2D atlas;
    static Sprite[] forms=new Sprite[6], cards=new Sprite[2];
    static Texture2D Load(string name){
        var src=Resources.Load<TextAsset>("Umbra/"+name);
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,name=="Forms");
        tex.LoadImage(src.bytes,true);Resources.UnloadAsset(src);tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
        return tex;
    }
    internal static Sprite Form(int stage,bool tower){
        int i=(tower?3:0)+Mathf.Clamp(stage,0,2);
        if(!atlas)atlas=Load("Forms");
        if(!forms[i])forms[i]=Sprite.Create(atlas,rects[i],Vector2.one*.5f,rects[i].height,0,SpriteMeshType.FullRect);
        return forms[i];
    }
    internal static Sprite Card(int stage){
        int i=stage-1;
        if(!cards[i]){
            var tex=Load(i==0?"I":"II");
            cards[i]=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.height,0,SpriteMeshType.FullRect);
        }
        return cards[i];
    }
    internal static Vector2 Range(int stage)=>new Vector2(.62f,.972f);
}
