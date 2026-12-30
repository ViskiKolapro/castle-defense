using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class EvolutionButtonFace
{
    static int Minimum(Hero hero,int stage)=>stage==4||(stage==2&&!hero.IsVoid)?20:10;
    public static bool Allows(Hero hero,int stage)=>hero && hero.heroLevel>=Minimum(hero,stage);
    public static string Required(Hero hero,int stage)=>"Требуется "+Minimum(hero,stage)+" ур.";
    public static void Refresh(Button button, bool purchased, bool equipped, HeroPanelController panel, int overridePrice=0, Hero hero=null,int stage=0)
    {
        if (button == null || !button.gameObject.activeInHierarchy) return;
        Transform face = button.transform.Find("EvolutionActionFace");
        if (face == null)
        {
            Image card = FindCard(button);
            if (card == null) return;
            if (!TryMakePlate(card.sprite, out Sprite plate, out Rect uv))
            {
                plate = SimplePressScale.InsetSprite;
                var fallback = MakeFace(button, plate, panel, new Vector2(.06f,.12f),new Vector2(.94f,.88f));
                fallback.GetComponent<Image>().color = new Color(.055f,.33f,.12f,1);
                face = fallback.transform;
            }
            else
            {
                RectTransform hit = button.GetComponent<RectTransform>();
                hit.SetParent(card.transform,false);
                hit.localScale = Vector3.one;
                hit.localRotation = Quaternion.identity;
                hit.pivot = new Vector2(.5f,.5f);
                Rect normalized = DrawnRect(card, uv);
                hit.anchorMin = normalized.min;
                hit.anchorMax = normalized.max;
                hit.offsetMin = hit.offsetMax = Vector2.zero;
                hit.SetAsLastSibling();
                face = MakeFace(button, plate, panel, Vector2.zero,Vector2.one).transform;
                var lifetime = face.gameObject.AddComponent<EvolutionButtonFaceLifetime>();
                lifetime.plate = plate;
            }
        }
        bool locked=!purchased && hero && !Allows(hero,stage);
        bool quote=!locked && !purchased && overridePrice>0;
        if(locked){
            button.interactable=false;
            face.gameObject.SetActive(true);
            var hint=face.GetComponentInChildren<TMP_Text>(true);
            CastleUITheme.Zone(hint.rectTransform,.03f,.05f,.94f,.90f);
            hint.text=Required(hero,stage);
            var old=face.Find("PriceGem");if(old)old.gameObject.SetActive(false);
            return;
        }
        face.gameObject.SetActive(purchased||quote);
        if(!purchased&&!quote)return;
        var label=face.GetComponentInChildren<TMP_Text>(true);
        label.text=quote?overridePrice.ToString():equipped?"СНЯТЬ":"НАДЕТЬ";
        if(overridePrice==0)return;
        CastleUITheme.Zone(label.rectTransform,quote?.51f:.045f,.05f,quote?.32f:.91f,.90f);
        var icon=face.Find("PriceGem");
        if(quote&&!icon){
            var rect=CastleUITheme.Rect(face,"PriceGem",new Vector2(.28f,.12f),new Vector2(.50f,.88f),Vector2.zero,Vector2.zero);
            var gem=CastleUITheme.ImageAt(rect,Color.white,EvolutionCardArt.Gem(panel)??CastleUITheme.Icon(true));
            gem.preserveAspect=true;gem.raycastTarget=false;icon=rect;
        }
        if(icon)icon.gameObject.SetActive(quote);
    }

    public static void ApplySharedFace(Button button,Sprite source,Rect crop,string caption,HeroPanelController panel)
    {
        if(button==null)return;
        GameObject face;
        if(TryMakePlate(source,out Sprite plate,out Rect uv))
        {
            Vector2 min=new Vector2((uv.xMin-crop.xMin)/crop.width,(uv.yMin-crop.yMin)/crop.height);
            Vector2 max=new Vector2((uv.xMax-crop.xMin)/crop.width,(uv.yMax-crop.yMin)/crop.height);
            face=MakeFace(button,plate,panel,min,max);
            face.AddComponent<EvolutionButtonFaceLifetime>().plate=plate;
        }
        else
        {
            face=MakeFace(button,SimplePressScale.InsetSprite,panel,new Vector2(.06f,.12f),new Vector2(.94f,.88f));
            face.GetComponent<Image>().color=new Color(.055f,.33f,.12f,1);
        }
        face.GetComponentInChildren<TMP_Text>(true).text=caption;
    }

    public static void ApplyStandardAction(Button button,Sprite source,Rect crop,string caption,int? price,HeroPanelController panel)
    {
        if(button==null)return;
        var existing=button.GetComponentInChildren<TMP_Text>(true);
        if(existing!=null){
            CastleUITheme.PriceButton(button,existing,price.HasValue?"Купить":caption,price.HasValue?(long?)price.Value:null,true,true);
            return;
        }
        ApplySharedFace(button,source,crop,price.HasValue?price.Value.ToString():caption,panel);
        if(!price.HasValue)return;
        var face=button.transform.Find("EvolutionActionFace");
        if(face==null)return;
        var text=face.GetComponentInChildren<TMP_Text>(true);
        if(text!=null)CastleUITheme.Zone(text.rectTransform,.51f,.05f,.32f,.90f);
        var rect=CastleUITheme.Rect(face,"PriceGem",new Vector2(.28f,.12f),new Vector2(.50f,.88f),Vector2.zero,Vector2.zero);
        var gem=CastleUITheme.ImageAt(rect,Color.white,EvolutionCardArt.Gem(panel)??CastleUITheme.Icon(true));
        gem.preserveAspect=true;gem.raycastTarget=false;
    }

    static Image FindCard(Button button)
    {
        Transform parent = button.transform.parent;
        Image result = null;
        float largest = 0;
        if (parent == null) return null;
        foreach (Image im in parent.GetComponentsInChildren<Image>(true))
        {
            if (im.sprite == null || im.transform.IsChildOf(button.transform)) continue;
            Rect r = im.sprite.rect;
            if (r.width < 300 || r.height < 220 || r.width / r.height < 1.05f) continue;
            float area = r.width * r.height;
            if (area > largest) { largest = area; result = im; }
        }
        return result;
    }

    static Rect DrawnRect(Image card, Rect uv)
    {
        if (!card.preserveAspect) return uv;
        Rect r = card.rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return uv;
        float artAspect = card.sprite.rect.width / card.sprite.rect.height;
        float actualAspect = r.width / r.height;
        Vector2 size = Vector2.one;
        if (actualAspect > artAspect) size.x = artAspect / actualAspect;
        else size.y = actualAspect / artAspect;
        Vector2 start = Vector2.Scale(Vector2.one-size,card.rectTransform.pivot);
        return new Rect(start + Vector2.Scale(uv.position,size),Vector2.Scale(uv.size,size));
    }

    static GameObject MakeFace(Button button, Sprite plate, HeroPanelController panel, Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject("EvolutionActionFace",typeof(RectTransform),typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(button.transform,false);
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.sprite = plate; image.type = Image.Type.Simple;
        image.color = Color.white; image.raycastTarget = false;
        var label = new GameObject("Action",typeof(RectTransform),typeof(TextMeshProUGUI));
        var lr = (RectTransform)label.transform; lr.SetParent(r,false);
        lr.anchorMin = new Vector2(.045f,.06f); lr.anchorMax = new Vector2(.955f,.94f);
        lr.offsetMin = lr.offsetMax = Vector2.zero;
        var t = label.GetComponent<TextMeshProUGUI>();
        if (panel != null && panel.heroNameText != null) t.font = panel.heroNameText.font;
        t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold;
        t.enableAutoSizing = true; t.fontSizeMin = 9; t.fontSizeMax = 25;
        t.color = Color.white; t.raycastTarget = false;
        return go;
    }

    static bool Green(Color32 c)
    {
        return c.a > 120 && c.g > 30 && c.g > c.r * 1.18f && c.g > c.b * 1.08f;
    }

    static bool TryMakePlate(Sprite source, out Sprite plate, out Rect uv)
    {
        plate = null; uv = default;
        if (source == null || source.texture == null) return false;
        Texture2D read = null;
        RenderTexture rt = null;
        RenderTexture previous = RenderTexture.active;
        try
        {
            var sr = source.textureRect;
            int width = Mathf.RoundToInt(sr.width), height = Mathf.RoundToInt(sr.height);
            if (width < 300 || height < 200) return false;
            rt = RenderTexture.GetTemporary(source.texture.width,source.texture.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Graphics.Blit(source.texture,rt);
            RenderTexture.active = rt;
            read = new Texture2D(width,height,TextureFormat.RGBA32,false);
            read.ReadPixels(sr,0,0,false);
            read.Apply(false,false);
            Color32[] pixels = read.GetPixels32();

            int x0 = Mathf.FloorToInt(width*.55f), x1 = Mathf.CeilToInt(width*.98f);
            int y0 = Mathf.FloorToInt(height*.025f), y1 = Mathf.CeilToInt(height*.28f);
            int rw = x1-x0, rh = y1-y0;
            var visited = new bool[rw*rh];
            var queue = new int[rw*rh];
            int bestCount = 0;
            int[] best = null;
            int bestL=0,bestR=0,bestB=0,bestT=0;
            for (int j=0;j<rw*rh;j++)
            {
                if (visited[j]) continue;
                visited[j] = true;
                int px = j%rw, py = j/rw;
                if (!Green(pixels[(y0+py)*width+x0+px])) continue;
                int head=0, tail=1, l=px,r=px,b=py,t=py;
                queue[0]=j;
                while(head<tail)
                {
                    int k=queue[head++], x=k%rw,y=k/rw;
                    l=Mathf.Min(l,x); r=Mathf.Max(r,x); b=Mathf.Min(b,y); t=Mathf.Max(t,y);
                    if (x>0) Visit(k-1);
                    if (x+1<rw) Visit(k+1);
                    if (y>0) Visit(k-rw);
                    if (y+1<rh) Visit(k+rw);
                }
                void Visit(int k)
                {
                    if(visited[k]) return;
                    visited[k]=true;
                    if(Green(pixels[(y0+k/rw)*width+x0+k%rw])) queue[tail++]=k;
                }
                int bw=r-l+1,bh=t-b+1;
                if (bw<width*.08f || bh<height*.022f || bw/(float)bh<1.35f || bw/(float)bh>10f) continue;
                if(tail< bw*bh*.25f || tail<=bestCount) continue;
                bestCount=tail; bestL=l; bestR=r; bestB=b; bestT=t;
                best = new int[tail]; Array.Copy(queue,best,tail);
            }
            if(best==null) return false;
            int w=bestR-bestL+1,h=bestT-bestB+1;
            var left=new int[h]; var right=new int[h];
            for(int y=0;y<h;y++){left[y]=w;right[y]=-1;}
            foreach(int k in best)
            {
                int x=k%rw-bestL,y=k/rw-bestB;
                left[y]=Mathf.Min(left[y],x);right[y]=Mathf.Max(right[y],x);
            }

            var output = new Color32[w*h];
            for(int y=0;y<h;y++)
            {
                int l=left[y],r=right[y],span=r-l;
                if(span<5) continue;
                int row=(y0+bestB+y)*width+x0+bestL;
                int sampleInset=Mathf.Max(1,Mathf.RoundToInt(span*.07f));
                Color32 a=pixels[row+l+sampleInset], z=pixels[row+r-sampleInset];
                if(!Green(a)) a=pixels[row+l];
                if(!Green(z)) z=pixels[row+r];
                for(int x=l+1;x<r;x++)
                {
                    Color32 c=Color32.Lerp(a,z,(x-l)/(float)span);
                    c.a=255;
                    output[y*w+x]=c;
                }
            }
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            tex.name="EvolutionCleanButton";tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
            tex.SetPixels32(output);tex.Apply(false,false);
            plate=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
            uv=new Rect((x0+bestL)/(float)width,(y0+bestB)/(float)height,w/(float)width,h/(float)height);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Evolution button artwork could not be sampled: "+e.Message);
            return false;
        }
        finally
        {
            RenderTexture.active=previous;
            if(rt!=null) RenderTexture.ReleaseTemporary(rt);
            if(read!=null) UnityEngine.Object.Destroy(read);
        }
    }
}


public class EvolutionButtonFaceLifetime : MonoBehaviour
{
    public Sprite plate;
    void OnDestroy()
    {
        if (plate == null) return;
        Texture2D texture = plate.texture;
        Destroy(plate);
        if (texture != null) Destroy(texture);
    }
}
