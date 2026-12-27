using UnityEngine;

public static class ThunderFx
{
    static Material lineMaterial;
    static Sprite pixel, orb;
    public static Sprite Pixel {
        get {
            if(pixel==null) { var t=new Texture2D(1,1); t.SetPixel(0,0,Color.white);t.Apply(); pixel=Sprite.Create(t,new Rect(0,0,1,1),new Vector2(.5f,.5f),1); }
            return pixel;
        }
    }
    internal static Material LineMaterial {
        get {
            if(lineMaterial==null) {
                var shader=Shader.Find("Sprites/Default")??Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if(shader!=null)lineMaterial=new Material(shader);
            }
            return lineMaterial;
        }
    }
    // Soft white radial light, generated once and shared by every active orb.
    public static Sprite Orb
    {
        get
        {
            if(orb!=null)return orb;
            const int n=64;
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
            var colors=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float r=new Vector2((x+.5f-n*.5f)/(n*.5f),(y+.5f-n*.5f)/(n*.5f)).magnitude;
                float alpha=Mathf.Pow(Mathf.Clamp01(1f-r),2.1f);
                colors[y*n+x]=new Color32(255,255,255,(byte)(alpha*255));
            }
            t.SetPixels32(colors);t.Apply(false,true);t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
            orb=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),n);
            return orb;
        }
    }
    public static Vector3 EnemyCenter(Enemy e)
    {
        if(e==null)return Vector3.zero;
        var sr=e.BodySprite;
        return sr!=null&&sr.sprite!=null?sr.bounds.center:e.transform.position;
    }
    public static LineRenderer Stroke(Transform parent,string name,int layer,int order)
    {
        if(LineMaterial==null)return null;
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        var line=go.AddComponent<LineRenderer>();
        line.sharedMaterial=LineMaterial;line.useWorldSpace=true;
        line.sortingLayerID=layer;line.sortingOrder=order;
        line.numCapVertices=2;line.numCornerVertices=1;
        line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
        return line;
    }
    public static void Draw(LineRenderer line,Vector3[] points,float width,Color start,Color end)
    {
        if(line==null)return;
        if(line.positionCount!=points.Length)line.positionCount=points.Length;
        line.SetPositions(points);
        line.startWidth=width;line.endWidth=width*.72f;line.startColor=start;line.endColor=end;
    }
    // Keep a single cosmetic arc on overlapping endpoints. Damage is resolved by callers.
    static readonly System.Collections.Generic.HashSet<ulong> pairs=new System.Collections.Generic.HashSet<ulong>();
    static int drawnFrame=-1;
    public static void ChainArc(Enemy from,Enemy to,int stage,bool spirit)
    {
        if(from==null||to==null||LineMaterial==null)return;
        if(drawnFrame!=Time.frameCount){pairs.Clear();drawnFrame=Time.frameCount;}
        if(pairs.Count>=20)return;
        uint a=unchecked((uint)from.GetHashCode()),b=unchecked((uint)to.GetHashCode());
        ulong id=a<b?((ulong)a<<32)|b:((ulong)b<<32)|a;
        if(pairs.Add(id))ThunderArcVisual.Play(from,to,stage,spirit);
    }
    public static SpriteRenderer AddGlow(SpriteRenderer source,float strength,bool white)
    {
        var go=new GameObject("ThunderGlow");go.transform.SetParent(source.transform,false);
        go.transform.localScale=white?new Vector3(1.055f,1.055f,1):new Vector3(1.025f,1.17f,1);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=source.sprite;sr.sharedMaterial=source.sharedMaterial;
        sr.sortingLayerID=source.sortingLayerID;sr.sortingOrder=source.sortingOrder-1;
        sr.color=white?new Color(.95f,.98f,1f,strength):new Color(.25f,.85f,1f,strength);
        return sr;
    }
    public static void AddTrail(GameObject go,SpriteRenderer sr,Material material,bool white)
    {
        var m=material!=null && material.shader!=null&&material.shader.isSupported?material:LineMaterial;
        if(m==null)return;
        var trail=go.AddComponent<TrailRenderer>();trail.sharedMaterial=m;trail.time=white?.22f:.13f;
        trail.startWidth=white?.085f:.047f;trail.endWidth=0f;trail.minVertexDistance=.025f;
        trail.startColor=white?Color.white:new Color(.15f,.85f,1f,.85f);
        trail.endColor=new Color(.4f,.8f,1f,0);
        trail.sortingLayerID=sr.sortingLayerID;trail.sortingOrder=sr.sortingOrder-1;
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;trail.receiveShadows=false;
    }
    public static void Arc(Vector3 a,Vector3 b,bool white,float duration)
    {
        if(LineMaterial==null)return;
        var go=new GameObject("ThunderArc");
        var line=go.AddComponent<LineRenderer>();line.sharedMaterial=LineMaterial;line.useWorldSpace=true;
        line.sortingOrder=45;line.startWidth=white?.095f:.065f;line.endWidth=white?.065f:.037f;
        line.startColor=white?Color.white:new Color(.4f,.95f,1f);line.endColor=white?new Color(.85f,.96f,1f):new Color(.12f,.55f,1f);
        line.positionCount=8;line.numCapVertices=2;
        Vector2 delta=b-a;Vector2 perp=new Vector2(-delta.y,delta.x).normalized;
        for(int i=0;i<8;i++) { Vector3 p=Vector3.Lerp(a,b,i/7f);if(i>0&&i<7)p+=(Vector3)(perp*Random.Range(-.18f,.18f));line.SetPosition(i,p); }
        Object.Destroy(go,duration);
    }
}
