using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class SupportHeroSetup
{
    public static Hero FindByButton(string name){
        var s=name=="TreasurerListButton"?SupportHero.Find(true):name=="LorekeeperListButton"?SupportHero.Find(false):null;
        return s!=null?s.hero:null;
    }
    public static void Ensure(HeroSlotManager slots){
        if(slots==null)return;
        var p=slots.heroPanel;
        if(p==null)foreach(var candidate in UnityEngine.Object.FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(candidate.name=="HeroPanel"){p=candidate;break;}
        if(p==null||p.heroListPanel==null){Debug.LogWarning("SupportHeroes: HeroPanel or HeroListPanel is missing.");return;}
        Add(slots,p,true);Add(slots,p,false);
        Reflow(p);
    }
    static void Add(HeroSlotManager slots,HeroPanelController panel,bool gold){
        string name=gold?"Treasurer":"Lorekeeper";
        var existing=SupportHero.Find(gold);
        if(existing!=null&&existing.hero!=null){
            EnsureInRoster(slots,existing.hero);
            EnsureButton(panel,existing.hero);
            return;
        }
        var tex=LoadTexture(name,"Sprites");
        var cards=LoadTexture(name,"Cards");
        Sprite[] forms=null;
        try{
            if(tex!=null)forms=ExtractForms(tex,gold);
        }catch(Exception e){Debug.LogWarning("SupportHeroes: "+name+" texture extraction: "+e.Message);}
        if(forms==null){
            Debug.LogError("SupportHeroes: "+name+" sprite unavailable. Check Assets/Resources/"+name+"/"+name+"Sprites.png. The hero is still registered.");
            forms=new Sprite[3];
            for(int i=0;i<3;i++)forms[i]=tex!=null?Slice(tex,i,3):CastleUITheme.Icon(!gold);
        }
        var art=new Sprite[3];
        art[0]=forms[0];
        for(int i=1;i<=2;i++)art[i]=cards!=null?Slice(cards,i-1,2):forms[i];
        var go=new GameObject(name);go.SetActive(false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=forms[0];
        var bow=slots.bowMaster!=null?slots.bowMaster.GetComponent<SpriteRenderer>():null;
        if(bow!=null){sr.sharedMaterial=bow.sharedMaterial;sr.sortingLayerID=bow.sortingLayerID;sr.sortingOrder=bow.sortingOrder;}
        else sr.sortingOrder=21;
        var h=go.AddComponent<Hero>();h.heroName=name;h.isPurchased=false;h.isInstalled=false;h.installedSlot=0;
        h.damage=h.damagePerLevel=0;h.heroLevel=1;h.maxHeroLevel=99;h.purchasePrice=20;h.firstUpgradeCost=20;h.upgradeCostIncrease=10;
        h.readySprite=h.aimSprite=h.releaseSprite=forms[0];
        var sup=go.AddComponent<SupportHero>();sup.hero=h;sup.forms=forms;sup.art=art;sup.Register();
        var collider=go.AddComponent<BoxCollider2D>();collider.size=new Vector2(.66f,1);
        var click=go.AddComponent<HeroClickOpenPanel>();click.heroPanel=panel;
        go.SetActive(true);h.SetInstalled(false);
        EnsureInRoster(slots,h);
        EnsureButton(panel,h);
        Debug.Log("SupportHeroes: "+name+" registered.");
    }
    internal static void EnsureInRoster(HeroSlotManager slots,Hero h){
        var all=slots.additionalHeroes??Array.Empty<Hero>();
        if(Array.IndexOf(all,h)>=0)return;
        Array.Resize(ref all,all.Length+1);all[all.Length-1]=h;slots.additionalHeroes=all;
    }
    internal static void EnsureButton(HeroPanelController panel,Hero h){
        var scroll=panel.heroListPanel.GetComponentInChildren<ScrollRect>(true);
        if(scroll==null||scroll.content==null){Debug.LogError("SupportHeroes: HeroListPanel ScrollRect or Content not assigned.");return;}
        var old=scroll.content.Find(h.heroName+"ListButton");
        if(old!=null){old.gameObject.SetActive(true);return;}
        var rect=CastleUITheme.Rect(scroll.content,h.heroName+"ListButton",new Vector2(0,1),new Vector2(0,1),Vector2.zero,Vector2.zero);
        rect.sizeDelta=new Vector2(400,55);
        CastleUITheme.NewButton(rect,h.heroName,()=>panel.SelectHeroFromList(h));
        var l=rect.gameObject.AddComponent<LayoutElement>();l.preferredHeight=55;rect.SetAsLastSibling();
        LayoutRebuilder.MarkLayoutForRebuild(scroll.content);
    }
    // Keep the original 55-unit hero rows and the fixed scene viewport.
    // The content, not the buttons or outer panel, grows as heroes are added.
    public static void Reflow(HeroPanelController panel){
        if(panel==null||panel.heroListPanel==null)return;
        var scroll=panel.heroListPanel.GetComponentInChildren<ScrollRect>(true);
        if(scroll==null||scroll.content==null)return;
        var c=scroll.content;
        var group=c.GetComponent<VerticalLayoutGroup>();
        if(group==null)group=c.gameObject.AddComponent<VerticalLayoutGroup>();
        var fitter=c.GetComponent<ContentSizeFitter>();
        if(fitter==null)fitter=c.gameObject.AddComponent<ContentSizeFitter>();

        // Match the original scene: 55 high, 5 between rows, full width.
        const float rowHeight=55f;
        c.anchorMin=new Vector2(0,1);
        c.anchorMax=new Vector2(1,1);
        c.pivot=new Vector2(0,1);
        c.sizeDelta=new Vector2(0,c.sizeDelta.y);
        group.spacing=5f;
        group.childAlignment=TextAnchor.UpperCenter;
        group.childControlWidth=true;
        group.childForceExpandWidth=true;
        group.childControlHeight=true;
        group.childForceExpandHeight=false;
        group.childScaleHeight=false;
        fitter.horizontalFit=ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        fitter.enabled=true;

        var names=new[]{"TreasurerListButton","LorekeeperListButton"};
        foreach(var name in names){var b=c.Find(name);if(b!=null)b.SetAsLastSibling();}
        foreach(Transform t in c){
            var r=t as RectTransform;
            if(r==null||t.GetComponent<Button>()==null)continue;
            var le=t.GetComponent<LayoutElement>();
            if(le==null)le=t.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout=false;
            le.minHeight=le.preferredHeight=rowHeight;
            le.flexibleHeight=0f;
            r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,rowHeight);
        }

        // Retain the original viewport and masking; never show rows outside it.
        var view=scroll.viewport;
        if(view!=null&&view.GetComponent<Mask>()==null&&view.GetComponent<RectMask2D>()==null)
            view.gameObject.AddComponent<RectMask2D>();
        scroll.vertical=true;
        scroll.horizontal=false;
        scroll.movementType=ScrollRect.MovementType.Clamped;
        scroll.inertia=true;
        scroll.decelerationRate=.074f;
        if(!scroll.GetComponent<RosterGlide>())scroll.gameObject.AddComponent<RosterGlide>();
        scroll.elasticity=0f;
        scroll.scrollSensitivity=0;
        scroll.StopMovement();
        c.anchoredPosition=Vector2.zero;
        if(panel.heroListPanel.activeInHierarchy){
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(c);
            scroll.verticalNormalizedPosition=1f;
            scroll.StopMovement();
        }else LayoutRebuilder.MarkLayoutForRebuild(c);
    }
    static Texture2D LoadTexture(string name,string suffix){
        string file=name+suffix;
        foreach(string path in new[]{name+"/"+file,"SupportHeroes/"+file}){
            var t=Resources.Load<Texture2D>(path);if(t!=null)return t;
            var sprite=Resources.Load<Sprite>(path);if(sprite!=null)return sprite.texture;
        }
#if UNITY_EDITOR
        foreach(string guid in UnityEditor.AssetDatabase.FindAssets(file+" t:Texture2D")){
            string path=UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            if(!string.Equals(System.IO.Path.GetFileNameWithoutExtension(path),file,StringComparison.OrdinalIgnoreCase))continue;
            var t=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(t!=null)return t;
        }
#endif
        return null;
    }
    static Color32[] ReadPixels(Texture2D t){
        if(t.isReadable)return t.GetPixels32();
        var previous=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(t.width,t.height,0,RenderTextureFormat.ARGB32);
        Texture2D copy=null;
        try{
            Graphics.Blit(t,rt);RenderTexture.active=rt;
            copy=new Texture2D(t.width,t.height,TextureFormat.RGBA32,false);
            copy.ReadPixels(new Rect(0,0,t.width,t.height),0,0,false);copy.Apply(false,false);
            return copy.GetPixels32();
        }finally{
            RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);
            if(copy!=null)UnityEngine.Object.Destroy(copy);
        }
    }
    static Sprite Slice(Texture2D t,int n,int total){
        float x=t.width*n/(float)total,w=t.width/(float)total;
        var rect=new Rect(x,0,w,t.height);
        return Sprite.Create(t,rect,new Vector2(.5f,.5f),t.height,0,SpriteMeshType.FullRect);
    }
    // The silhouettes do not touch, but their bounding boxes overlap. Read the
    // connected alpha component of each form so the adjacent hero never leaks in.
    static Sprite[] ExtractForms(Texture2D t,bool gold){
        int w=t.width,h=t.height;
        var src=ReadPixels(t);var seen=new byte[src.Length];var queue=new int[src.Length];
        var result=new Sprite[3];
        int[] points=gold?new[]{350,350,950,350,1720,400}:new[]{220,400,750,450,1350,400};
        float originalW=gold?2172:1752,originalH=gold?724:897;
        for(int i=0;i<3;i++){
            int x0=Mathf.Clamp((int)(points[i*2]*w/originalW),0,w-1);
            int y0=Mathf.Clamp(h-1-(int)(points[i*2+1]*h/originalH),0,h-1);
            byte tag=(byte)(i+1);
            int start=y0*w+x0,head=0,tail=0;
            if(src[start].a<=10||seen[start]!=0)return null;
            queue[tail++]=start;seen[start]=tag;
            int minX=x0,maxX=x0,minY=y0,maxY=y0;
            while(head<tail){
                int p=queue[head++],x=p%w,y=p/w;
                minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);
                if(x>0)Visit(p-1);if(x<w-1)Visit(p+1);if(y>0)Visit(p-w);if(y<h-1)Visit(p+w);
            }
            void Visit(int j){if(seen[j]!=0||src[j].a<=10)return;seen[j]=tag;queue[tail++]=j;}
            minX=Mathf.Max(0,minX-2);minY=Mathf.Max(0,minY-2);maxX=Mathf.Min(w-1,maxX+2);maxY=Mathf.Min(h-1,maxY+2);
            int cw=maxX-minX+1,ch=maxY-minY+1;
            var pixels=new Color32[cw*ch];
            for(int j=0;j<tail;j++){int p=queue[j];pixels[(p/w-minY)*cw+p%w-minX]=src[p];}
            var form=new Texture2D(cw,ch,TextureFormat.RGBA32,false){name=t.name+"Form"+i,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            form.SetPixels32(pixels);form.Apply(false,true);
            result[i]=Sprite.Create(form,new Rect(0,0,cw,ch),new Vector2(.5f,.5f),ch,0,SpriteMeshType.FullRect);
        }
        return result;
    }
}
