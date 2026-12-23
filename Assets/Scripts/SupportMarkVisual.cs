using UnityEngine;

public sealed class SupportMarkVisual:MonoBehaviour
{
    static Sprite book;
    Enemy enemy;SpriteRenderer goldMark,xpMark;
    public static Sprite Book(){
        if(book!=null)return book;
        const int n=48;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=(x+.5f)/n,v=(y+.5f)/n;float k=Mathf.Abs(u-.5f);
            if(k<.43f&&v>.16f&&v<.84f-k*.25f){
                bool edge=k>.37f||v<.23f||v>.76f-k*.25f||k<.028f;
                pixels[y*n+x]=edge?new Color(.48f,.18f,.90f):new Color(.88f,.78f,1f);
                if(!edge&&Mathf.Repeat(v*12f,1)<.18f)pixels[y*n+x]=new Color(.47f,.32f,.70f);
            }
        }
        t.SetPixels32(pixels);t.Apply();book=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),n);return book;
    }
    public static void Show(Enemy e,bool gold){
        var m=e.GetComponent<SupportMarkVisual>()??e.gameObject.AddComponent<SupportMarkVisual>();m.enemy=e;
        if(gold&&m.goldMark==null)m.goldMark=m.Make(CastleUITheme.Icon(false));
        if(!gold&&m.xpMark==null)m.xpMark=m.Make(Book());
    }
    SpriteRenderer Make(Sprite s){
        var go=new GameObject("SupportMark");go.transform.SetParent(transform,false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=s;
        var body=enemy.GetComponent<SpriteRenderer>();
        if(body!=null){sr.sortingLayerID=body.sortingLayerID;sr.sortingOrder=body.sortingOrder+12;sr.sharedMaterial=body.sharedMaterial;}
        return sr;
    }
    void LateUpdate(){
        if(enemy==null||enemy.IsDead){if(goldMark!=null)goldMark.enabled=false;if(xpMark!=null)xpMark.enabled=false;return;}
        var body=enemy.GetComponent<SpriteRenderer>();
        float oldWidth=body!=null?body.bounds.size.x:enemy.StatusHud.LegacyWidth;
        float size=enemy.StatusHud.Small(Mathf.Clamp(oldWidth*.20f,.15f,.35f));
        if(goldMark!=null)enemy.StatusHud.Icon(goldMark,size,70);
        if(xpMark!=null)enemy.StatusHud.Icon(xpMark,size,71);
    }
}
