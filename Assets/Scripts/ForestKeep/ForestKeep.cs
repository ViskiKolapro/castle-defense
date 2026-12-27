using System.Collections.Generic;
using UnityEngine;

// Scene-local composition. Coordinates in the art are measured from the top left.
// The gameplay managers consume this layout in Start, after sceneLoaded.
[DefaultExecutionOrder(-8000)]
public sealed class ForestKeep : MonoBehaviour
{
    static ForestKeep live;
    public static bool Active => live != null;
    public static float ContactX(float footY,float fallback)
    {
        if(!live) return fallback;
        // In the rear lanes the wall itself is a valid 2D attack surface.
        float k=Mathf.InverseLerp(live.nearY,live.kneeY,footY);
        return Mathf.Lerp(live.nearX,live.farX,k);
    }
    public static Vector4 FireBoundary=>live ?
        new Vector4(live.nearX+3*live.ux,live.farX+3*live.ux,live.nearY,
            1f/Mathf.Max(.0001f,live.kneeY-live.nearY)):Vector4.zero;
    public static float SpellEdge(float fallback) => live ? live.nearX : fallback;
    public static void PlaceArcher(GameObject unit)
    {
        if(!live || !unit) return;
        var r=unit.GetComponent<SpriteRenderer>();
        if(!r || !r.sprite) return;
        var t=unit.transform;
        if(unit.TryGetComponent<CityArcherUnit>(out var archer))archer.PrepareRig(r);
        var b=r.sprite.bounds;
        if(archer && archer.Rigged && r.sprite==ArcherSkin.Guard)
        {
            // Cell centre and boot contact are defined in the same coordinate system.
            float fit=47*live.ux/b.size.y;
            t.localScale=new Vector3(fit,fit,1);
            t.position-=Vector3.right*(4*live.ux);
            return;
        }
        float size=Mathf.Min(49*live.sy/b.size.y,55*live.ux/b.size.x);
        t.localScale=new Vector3(Mathf.Sign(t.localScale.x)*size,size,1);
        Vector3 feet=t.position-Vector3.up*(23*live.sy);
        t.position+=new Vector3(feet.x-r.bounds.center.x,feet.y-r.bounds.min.y-(archer && archer.Rigged ? r.bounds.size.y*UIPortraitTrim.BootLine(r.sprite).x:0),0);
    }
    public static void SeatHero(SpriteRenderer r,Vector3 center,float height,float width)
    {
        if(!live||!r||!r.sprite) return;
        var b=r.bounds;
        float fit=Mathf.Min(width/Mathf.Max(.001f,b.size.x),height/Mathf.Max(.001f,b.size.y));
        var t=r.transform;
        var s=t.localScale;
        t.localScale=new Vector3(s.x*fit,s.y*fit,s.z);
        b=r.bounds;
        t.position+=new Vector3(center.x-b.center.x,center.y-height*.5f-b.min.y,0);
    }

    public static Vector3 HeroFoot(Hero actor,SpriteRenderer source)
    {
        if(live&&live.slots&&actor)
        {
            var slot=live.slots.GetSlotTransform(actor.installedSlot);
            if(slot)return slot.position-Vector3.up*(live.slots.manualSlotSize.y*HeroHeight*.5f);
        }
        var b=source.bounds;
        return new Vector3(b.center.x,b.min.y,source.transform.position.z);
    }
    // Existing scenes are unpacked. Never rebuild them or move hand-placed props.
    [SerializeField,HideInInspector] bool yardSplit;
    public Vector3 UpgradePoint
    {
        get
        {
            var mark=gate.Find("Upgrade anchor");
            return mark?mark.position:At(494,1255);
        }
    }
    public bool PrepareWatch(System.Action<GameObject> record=null)
    {
        bool added=false;
        if(gate&&!gate.Find("Upgrade anchor"))
        {
            var anchor=new GameObject("Upgrade anchor");
            anchor.transform.SetParent(gate,false);
            anchor.transform.position=At(494,1255);
            record?.Invoke(anchor);added=true;
        }
        var yard=transform.Find("Yard");
        if(!yard || (yardSplit && record==null))return added;
        SpriteRenderer old=null;
        foreach(var sr in yard.GetComponentsInChildren<SpriteRenderer>(true))
            if(sr.sprite&&sr.sprite.name=="Yard"){old=sr;break;}
        if(!old)return added;
        const string folder="ForestKeep/Watch/";
        Sprite rail=Resources.Load<Sprite>(folder+"Rail");
        Sprite stand=Resources.Load<Sprite>(folder+"ArrowStand");
        Sprite cask=Resources.Load<Sprite>(folder+"ArrowBarrel");
        if(!rail||!stand||!cask)
        {
            Debug.LogWarning("Test08 · Проверь папку Resources/ForestKeep/Watch.");
            return added;
        }
        var t=old.transform;var b=old.sprite.bounds;
        void Add(string label,Sprite sprite,float x,float bottom,float width,float height,int order)
        {
            foreach(var existing in yard.GetComponentsInChildren<SpriteRenderer>(true))
                if(existing.sprite==sprite)return;
            var o=new GameObject(label);
            o.layer=old.gameObject.layer;
            var tr=o.transform;tr.SetParent(t.parent,false);
            if(old.flipX)x=420-x;
            Vector3 offset=new Vector3((x/420f-.5f)*b.size.x,(1-bottom/207f)*b.size.y,0);
            tr.position=t.TransformPoint(offset);tr.localRotation=t.localRotation;
            tr.localScale=Vector3.Scale(t.localScale,new Vector3(
                width/420f*b.size.x/sprite.bounds.size.x,height/207f*b.size.y/sprite.bounds.size.y,1));
            var sr=o.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.flipX=old.flipX;
            sr.color=old.color;sr.sharedMaterial=old.sharedMaterial;
            sr.sortingLayerID=old.sortingLayerID;sr.sortingOrder=old.sortingOrder+order;
            o.SetActive(old.gameObject.activeSelf);record?.Invoke(o);added=true;
        }
        Add("Fence",rail,210,186,398,131,0);
        Add("Arrow stand",stand,151,194,105,184,2);
        Add("Arrow barrel",cask,265,190,89,174,3);
        if(old.enabled || !yardSplit)added=true;
        old.enabled=false;yardSplit=true;
        return added;
    }
    public const int LiftPixels=157;
    public const float HeroSize=1.10f;
    public const float HeroHeight=.794f*HeroSize;
    public const float HeroWidth=.96f*HeroSize;
    public const float SlotPixels=70f;
    Sprite square;
    public static Sprite MenuSquare()
    {
        if(live.square)return live.square;
        const int n=64;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            int d=Mathf.Min(Mathf.Min(x,n-1-x),Mathf.Min(y,n-1-y));
            pixels[y*n+x]=new Color32(0,0,0,d<4?(byte)255:(byte)26);
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Menu square",wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pixels);tex.Apply(false,true);
        live.square=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        return live.square;
    }
    public static float SlotEdge=>live?SlotPixels*live.ux:0f;
    [SerializeField,HideInInspector] bool roadRaised;
    [HideInInspector] public Sprite meadowArt;
    public bool Raised=>roadRaised;
    HeroSlotManager slots;
    public Vector3 YardCenter=>roadMesh.TransformPoint(new Vector3(-664f*1671/1672/P,142.5f/P,0));
    // Same offset in Scene and Play. Formation and two-row click areas stay put.
    const float SquadMarkerOffset=87f/1.5f;
    public Vector3 SquadMarker(int index,float unitY)
        =>YardCenter+Vector3.up*((index==0?-SquadMarkerOffset:SquadMarkerOffset)*unitY);
    public static float ArcherRowY(int row,float fallback)
        =>live ? live.YardCenter.y+live.sy*(row==0?-87f:row==1?-27f:row==2?27f:87f) : fallback;
    public static Vector3 SquadMarkerAt(int index,Vector3 fallback)
        =>live?live.SquadMarker(index,live.sy):fallback;
    public bool RaiseRoad()
    {
        if(roadRaised || !painted || !gate || !roadMesh)return false;
        var hills=transform.Find("Terrain/Hills");
        var verge=transform.Find("Terrain/Verge");
        if(!hills||!verge||!verge.TryGetComponent<SpriteRenderer>(out var lawn))return false;
        if(!meadowArt)
        {
            var asset=Resources.Load<GameObject>("ForestKeep/Painted");
            if(asset && asset.TryGetComponent<ForestKeep>(out var data))meadowArt=data.meadowArt;
        }
        if(!meadowArt){Debug.LogWarning("Test04 — сделай Reimport для Painted.paintkeep.");return false;}
        lawn.sprite=meadowArt;
        var delta=transform.TransformVector(Vector3.up*(LiftPixels/P));
        foreach(var item in new[]{gate,roadMesh,hills,transform.Find("Yard"),transform.Find("Trees")})
            if(item)item.position+=delta;
        hills.localScale=Vector3.Scale(hills.localScale,new Vector3(1,.84f,1));
        var wind=transform.Find("Wind");
        if(wind)wind.position+=delta*.24f;
        roadRaised=true;
        return true;
    }
    static Sprite white;
    public static bool PinBar(Hero who,RectTransform bar,UnityEngine.UI.Image fill,Canvas canvas)
    {
        if(!live||!live.slots||!who||!bar||!fill||!(bar.parent is RectTransform parent))return false;
        var slot=live.slots.GetSlotTransform(who.installedSlot);
        var camera=Camera.main;
        if(!slot||!camera)return false;
        var root=canvas?canvas.rootCanvas:null;
        var ui=root&&root.renderMode!=RenderMode.ScreenSpaceOverlay?(root.worldCamera?root.worldCamera:camera):null;
        Vector3 p=slot.position+Vector3.up*(live.slots.manualSlotSize.y*(HeroHeight*.5f+.082f));
        Vector3 corner=p+new Vector3(live.slots.slotSpacing.x*.29f,live.sy*3,0);
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,camera.WorldToScreenPoint(p),ui,out var c)||
           !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,camera.WorldToScreenPoint(corner),ui,out var e))return false;
        Vector2 middle=new Vector2(.5f,.5f);
        if(bar.anchorMin!=middle||bar.anchorMax!=middle||bar.pivot!=middle)
            bar.anchorMin=bar.anchorMax=bar.pivot=middle;
        bar.localScale=Vector3.one;
        bar.sizeDelta=new Vector2(2*Mathf.Abs(e.x-c.x),2*Mathf.Abs(e.y-c.y));
        bar.localPosition=new Vector3(c.x,c.y,0);
        var f=fill.rectTransform;
        if(f!=bar && (f.anchorMin!=Vector2.zero||f.anchorMax!=Vector2.one||!Mathf.Approximately(f.offsetMin.x,bar.sizeDelta.y*.14f)))
        {
            f.localScale=Vector3.one;
            f.anchorMin=Vector2.zero;f.anchorMax=Vector2.one;
            float inset=bar.sizeDelta.y*.14f;
            f.offsetMin=Vector2.one*inset;f.offsetMax=-f.offsetMin;
        }
        if(!white)
        {
            var tex=Texture2D.whiteTexture;
            white=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f);
        }
        if(fill.sprite!=white)fill.sprite=white;
        fill.raycastTarget=false;
        if(bar.TryGetComponent<UnityEngine.UI.Image>(out var bg) && bg!=fill)
        {
            bg.raycastTarget=false;
            if(bg.sprite!=white){bg.type=UnityEngine.UI.Image.Type.Simple;bg.sprite=white;}
        }
        return true;
    }

    const float P=94.1f;
    public Transform gate,roadMesh;
    public List<Transform> torches=new List<Transform>();
    public List<Transform> clouds=new List<Transform>();
    float nearX,farX,nearY,kneeY,sy,ux;
    public bool painted;
    Vector3[] initial,cloudSizes,fireSizes;
    SpriteRenderer[] trees;
    MaterialPropertyBlock windBlock;
    Material windMaterial;
    static readonly int Bend=Shader.PropertyToID("_KeepBend");

    static readonly int TreeRect=Shader.PropertyToID("_KeepTree");
    void BendTree(SpriteRenderer tree,float angle,bool initialize=false)
    {
        var sprite=tree.sprite;
        if(!sprite)return;
        tree.GetPropertyBlock(windBlock);
        if(initialize || windBlock.GetVector(TreeRect).z<=0)
        {
            var rect=sprite.rect;
            float w=sprite.texture.width,h=sprite.texture.height;
            windBlock.SetVector(TreeRect,new Vector4(rect.x/w,rect.y/h,rect.width/w,rect.height/h));
        }
        // Pad the original quad along its own local axis. Root pixels always
        // sample their original UV, including for manually mirrored trees.
        var size=sprite.bounds.size;
        var axis=tree.transform.TransformVector(Vector3.right*(tree.flipX?-size.x:size.x));
        float height=tree.transform.TransformVector(Vector3.up*size.y).magnitude;
        float peak=-angle*Mathf.Deg2Rad*height/Mathf.Max(.001f,axis.magnitude);
        float lockY=size.y>size.x*1.35f ? .30f : .36f;
        if(tree.flipX)peak=-peak;
        windBlock.SetVector(Bend,new Vector4(Mathf.Clamp(peak,-.15f,.15f),tree.flipY?-lockY:lockY,axis.x,axis.y));
        tree.SetPropertyBlock(windBlock);
    }
    Quaternion[] fireAngles;
    float[] flamePower,treeBend,cloudX;
    public static float SkyWind=>live ? live.skyDrift : 0f;
    float phase,breezeTime,gustTime,nextGust,peak,wind,heading=1,skyDrift;
    float windGoal=1,depthWind,depthGoal;
    bool firstGust=true;
    System.Random weather;
    // A local random stream keeps cosmetic weather out of the combat rolls.
    float Range(float low,float high)=>Mathf.Lerp(low,high,(float)weather.NextDouble());
    void StartGust(bool preview)
    {
        gustTime=0;
        peak=preview?1f:Range(.57f,1f);
        breezeTime=preview?7:Range(5.5f,10.5f);
        nextGust=breezeTime+Range(10f,23f);
        // Alternate between banks. A varying depth component makes the wind
        // pass across the grove at different angles. Never jump at a reversal.
        windGoal=firstGust&&!preview?(weather.Next(2)==0?-1:1):-windGoal;
        firstGust=false;
        depthGoal=Range(-.68f,.68f);
    }
#if UNITY_EDITOR
    public static void TestGust(){if(live && live.weather!=null)live.StartGust(true);}
#endif
    public static ForestKeep Existing()
    {
        foreach(var layout in FindObjectsByType<ForestKeep>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(layout.painted)return layout;
        return null;
    }
    public static void Mount()
    {
        live=null;
        var camera=Camera.main;
        var bg=GameObject.Find("Background");
        var tower=FindAnyObjectByType<Castle>();
        var road=FindAnyObjectByType<WaveSpawner>();
        var heroes=FindAnyObjectByType<HeroSlotManager>();
        var archers=FindAnyObjectByType<CityArcherManager>();
        var floor=bg?bg.GetComponent<SpriteRenderer>():null;
        var body=tower?tower.GetComponent<SpriteRenderer>():null;
        var layout=Existing();
        if(!layout)
        {
            var template=Resources.Load<GameObject>("ForestKeep/Painted");
            if(template)layout=Instantiate(template).GetComponent<ForestKeep>();
        }
        if(!layout||!layout.gate||!layout.roadMesh||!camera||!camera.orthographic||
           !floor||!body||!body.sprite||!road||!heroes||!archers||
           !layout.gate.TryGetComponent<SpriteRenderer>(out var gateRenderer)||!gateRenderer.sprite)
        {
            if(layout)layout.gameObject.SetActive(false);
            Debug.LogWarning("Forest Keep: проверь Painted.paintkeep и BattleScene.");
            return;
        }
        foreach(var old in FindObjectsByType<ForestKeep>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(old!=layout)old.gameObject.SetActive(false);
        layout.Apply(camera,tower,body,road,heroes,archers);
        floor.forceRenderingOff=true;
        body.forceRenderingOff=true;
        live=layout;
    }
    Vector3 At(float pixelX,float pixelY)
    {
        return gate.TransformPoint(new Vector3((pixelX-520)/P,(1449-pixelY)/P,0));
    }
    void Apply(Camera camera,Castle tower,SpriteRenderer body,WaveSpawner road,HeroSlotManager heroes,CityArcherManager archers)
    {
        sy=camera.orthographicSize/470.5f;
        float sx=sy*camera.aspect*941f/1672;
        ux=Mathf.Min(sx,sy);
        Vector3 eye=camera.transform.position;
        transform.position=new Vector3(eye.x,eye.y,0);
        transform.localScale=new Vector3(P*sx,P*sy,1);
        RaiseRoad();
        PrepareWatch();
        slots=heroes;
        gameObject.AddComponent<KeepHud>().Init(tower,road);
        var near=At(889,1405);var far=At(991,1132);
        nearX=near.x;farX=far.x;nearY=near.y;kneeY=far.y;
        float roadTop=roadMesh.TransformPoint(Vector3.up*((841-574)/P)).y;
        float roadBottom=roadMesh.TransformPoint(Vector3.up*((841-823)/P)).y;
        road.roadCenterY=(roadTop+roadBottom)*.5f;
        road.roadHeight=Mathf.Max(.1f,roadTop-roadBottom);
        var visual=gate.GetComponent<SpriteRenderer>();
        var t=body.transform;
        body.sprite=visual.sprite;
        t.position=gate.position;
        var parent=t.parent?t.parent.lossyScale:Vector3.one;
        t.localScale=new Vector3(gate.lossyScale.x/parent.x,gate.lossyScale.y/parent.y,1);
        tower.upgradeSlotOffset=UpgradePoint-t.position;
        tower.upgradeSlotSize=new Vector2(SlotPixels*ux/Mathf.Max(.001f,Mathf.Abs(t.lossyScale.x)),
            SlotPixels*ux/Mathf.Max(.001f,Mathf.Abs(t.lossyScale.y)));
        tower.heroSlotManager=heroes;
        heroes.castle=t;heroes.useManualGrid=true;heroes.autoFitHeroHeight=true;
        var foot=At(501,1035);
        float step=At(501,840).y-foot.y;
        float cell=step*.91f;
        heroes.gridOffset=foot+Vector3.up*(step*1.5f+cell*HeroHeight*.5f)-t.position;
        heroes.slotSpacing=new Vector2(At(716,840).x-foot.x,step);
        heroes.manualSlotSize=new Vector2(91*sx,cell);
        heroes.heroHeightInCell=HeroHeight;
        archers.castle=t;
        Vector3 center=YardCenter;
        archers.formationOffset=center-t.position;
        archers.formationSpacing=new Vector2(61*sx,60*sy);
        archers.squad1ControlSlotOffset=center-Vector3.up*(57*sy)-t.position;
        archers.squad2ControlSlotOffset=center+Vector3.up*(57*sy)-t.position;
        archers.controlSlotSize=new Vector2(299*sx,114*sy);
        weather=new System.Random(unchecked(System.Environment.TickCount+37501));
        nextGust=Range(4,7);
        cloudX=new float[clouds.Count];
        initial=new Vector3[clouds.Count];cloudSizes=new Vector3[clouds.Count];
        for(int i=0;i<clouds.Count;i++)if(clouds[i])
        {initial[i]=clouds[i].localPosition;cloudSizes[i]=clouds[i].localScale;}
        fireAngles=new Quaternion[torches.Count];flamePower=new float[torches.Count];
        fireSizes=new Vector3[torches.Count];
        for(int i=0;i<torches.Count;i++)if(torches[i])
        {
            fireSizes[i]=torches[i].localScale;
            fireAngles[i]=torches[i].localRotation;flamePower[i]=.92f;
        }
        var grove=transform.Find("Trees");
        trees=grove?grove.GetComponentsInChildren<SpriteRenderer>(true):new SpriteRenderer[0];
        treeBend=new float[trees.Length];windBlock=new MaterialPropertyBlock();
        var shade=Resources.Load<Shader>("CastleWorld/WorldSprite");
        if(shade && shade.isSupported)
        {
            // Also bend in Original mode, when the lighting manager restores materials.
            windMaterial=new Material(shade){name="Foliage · unlit",hideFlags=HideFlags.DontSave};
            foreach(var tree in trees)
            {
                if(!tree||!tree.sprite||tree.sprite.packed)continue;
                tree.sharedMaterial=windMaterial;
                BendTree(tree,0,true);
            }
        }
        foreach(var r in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if(torches.Contains(r.transform))continue;
            CastleWorld.Bind(r,r==visual?CastleWorld.Kind.Tower:CastleWorld.Kind.Terrain);
        }
    }
    void Update()
    {
        if(live!=this)return;
        if(GameStateManager.Instance!=null&&GameStateManager.Instance.currentState==GameStateManager.GameState.Paused)return;
        float dt=Mathf.Min(Time.unscaledDeltaTime,.09f);
        phase+=dt;
        gustTime+=dt;
        if(gustTime>=nextGust)StartGust(false);
        float strength=0;
        if(gustTime<breezeTime)
        {
            float rise=Mathf.SmoothStep(0,1,gustTime/1.6f);
            float fade=Mathf.SmoothStep(0,1,(breezeTime-gustTime)/2.4f);
            strength=peak*rise*fade*(.83f+.11f*Mathf.Sin(phase*2.76f)+.06f*Mathf.Sin(phase*4.2f));
        }
        heading=Mathf.MoveTowards(heading,windGoal,dt*1.25f);
        depthWind=Mathf.MoveTowards(depthWind,depthGoal,dt*.65f);
        wind=heading*(.06f+.94f*strength);
        // Integrate velocity, so changing directions never teleports the clouds.
        float drift=wind*(.38f-.033f)+.033f*heading;
        skyDrift=Mathf.Lerp(skyDrift,drift,1-Mathf.Exp(-dt*.95f));
        for(int i=0;i<initial.Length && i<clouds.Count;i++)
        {
            var c=clouds[i];if(!c)continue;
            var p=initial[i];
            cloudX[i]+=dt*skyDrift*(1+.18f*(i%3));
            p.x=Mathf.Repeat(p.x+cloudX[i]+12,24)-12;
            p.y+=.052f*depthWind*strength+.009f*Mathf.Sin(.31f*phase+i*2);
            c.localPosition=p;
            float k=(.016f+.027f*strength)*Mathf.Sin(phase*.21f+i*2.3f);
            c.localScale=Vector3.Scale(cloudSizes[i],new Vector3(1+k,1-k*.8f,1));
        }
        for(int i=0;i<fireSizes.Length && i<torches.Count;i++)if(torches[i])
        {
            float slow=Mathf.Sin(phase*3.2f+i*2.75f);
            float flutter=.68f*Mathf.Sin(phase*10.3f+i*4.31f)+.32f*Mathf.Sin(phase*16.5f+i);
            float wave=.016f*slow+strength*(.071f*flutter+.105f);
            float tilt=.85f*slow-wind*(24+5.4f*flutter);
            torches[i].localScale=Vector3.Scale(fireSizes[i],new Vector3(1-.43f*wave,1+wave,1));
            torches[i].localRotation=fireAngles[i]*Quaternion.Euler(0,0,tilt);
            flamePower[i]=.93f+.019f*slow+strength*(.078f*flutter-.05f);
        }
        for(int i=0;i<trees.Length;i++)if(trees[i])
        {
            float sway=.66f*Mathf.Sin(phase*(1.21f+.057f*(i%4))+i*2f)
                +.21f*Mathf.Sin(phase*2.41f+i*.84f);
            float flex=2.14f+.37f*Mathf.Sin(phase*3.05f-i*.84f)+.15f*Mathf.Sin(phase*4.95f+i);
            float target=sway-wind*flex*(.78f+.14f*(i%4))
                +depthWind*strength*.46f*Mathf.Sin(i+phase*1.86f);
            treeBend[i]=Mathf.Lerp(treeBend[i],target,1-Mathf.Exp(-dt*(3.2f+.54f*(i%5))));
            if(windMaterial && trees[i].sprite && !trees[i].sprite.packed)BendTree(trees[i],treeBend[i]);
        }
    }
    internal static void Lights(WorldIrradiance field,float night)
    {
        if(!live)return;
        for(int i=0;i<live.torches.Count && i<live.flamePower.Length;i++)
        {
            var flame=live.torches[i];
            if(!flame||!flame.gameObject.activeInHierarchy)continue;
            var p=flame.position+flame.up*(14*live.sy);
            float k=live.flamePower[i];
            field.Paint(p,new Vector2(.79f,.86f)*(1+.49f*night),new Vector3(1,.46f,.09f)*k);
            if(night>0)
                field.Paint(p-Vector3.up*(58*live.sy),new Vector2(1.06f,.42f),new Vector3(.48f,.204f,.048f)*night*k);
        }
        if(night>0 && live.gate)
        {
            // Turret and side windows in the original keep art.
            Vector3 amber=new Vector3(.92f,.426f,.119f)*night;
            field.Paint(live.At(165,301),new Vector2(.51f,.59f),amber);
            for(int i=0;i<3;i++)field.Paint(live.At(926,494+205*i),new Vector2(.41f,.54f),amber*.86f);
        }
    }
    void OnDestroy()
    {
        if(windMaterial)Destroy(windMaterial);
        if(square){Destroy(square.texture);Destroy(square);}
        if(live==this)live=null;
    }
}
