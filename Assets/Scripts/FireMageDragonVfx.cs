using System.Collections.Generic;
using UnityEngine;

// Cosmetic only. Combat and all effect durations are owned by FireMageCombat.
// All renderers are allocated once per cast, animated on scaled game time,
// and destroyed together. No particle physics, scene objects or shaders required.
public sealed class FireMageDragonVfx : MonoBehaviour
{
    sealed class Jet
    {
        public SpriteRenderer renderer;
        public int stream;
        public float offset,seed;
        public bool core;
    }
    sealed class GroundFire
    {
        public SpriteRenderer renderer;
        public Vector2 position;
        public float size,seed;
        public int type; // 0 flame, 1 spark, 2 smoke
    }
    sealed class GroundStrip
    {
        public GameObject root;
        public float ignite;
        public readonly List<SpriteRenderer> tiles=new List<SpriteRenderer>();
        public readonly List<GroundFire> fires=new List<GroundFire>();
    }

    readonly List<Jet> jets=new List<Jet>();
    readonly List<GroundStrip> strips=new List<GroundStrip>();
    Rect road;
    float start,travel,z;
    int layer,groundOrder;
    Material material;
    Sprite flame,scorch,ember,smoke;
    Texture2D emberTex,smokeTex;
    bool ready,breathing;
    Vector3 mouth;
    float front,breathAlpha;
    const int StreamCount=6,ParticleCount=11;

    // Deterministic cosmetic variation, independent of the global combat RNG.
    static float Hash(float n)
    {
        float value=Mathf.Sin(n*91.3458f+17.237f)*43758.5453f;
        return value-Mathf.Floor(value);
    }
    static float Envelope(float u,float edge=.16f)
    {
        return Mathf.SmoothStep(0f,1f,Mathf.Clamp01(u/edge))*
            (1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((u-.72f)/.28f)));
    }
    SpriteRenderer Make(Transform parent,string label,Sprite sprite,int order)
    {
        var go=new GameObject(label);go.transform.SetParent(parent,false);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;
        sr.sortingLayerID=layer;sr.sortingOrder=Mathf.Clamp(order,-32768,32767);
        if(material!=null)sr.sharedMaterial=material;
        FireMageGroundFireVfx.ClipSprite(sr);
        sr.enabled=false;return sr;
    }
    static void Size(SpriteRenderer sr,float w,float h)
    {
        if(sr==null||sr.sprite==null)return;
        var b=sr.sprite.bounds.size;
        sr.transform.localScale=new Vector3(Mathf.Max(.001f,w)/Mathf.Max(.001f,b.x),Mathf.Max(.001f,h)/Mathf.Max(.001f,b.y),1f);
    }
    static void Height(SpriteRenderer sr,float h,float widthMultiplier=1f)
    {
        if(sr==null||sr.sprite==null)return;
        var b=sr.sprite.bounds.size;
        Size(sr,h*b.x/Mathf.Max(.001f,b.y)*widthMultiplier,h);
    }

    public void Configure(Rect area,float ignitionStart,float sweepDuration,float worldZ,int sortingLayerId,int order,
        Material spriteMaterial,Sprite flameSprite,Sprite scorchSprite)
    {
        road=area;start=ignitionStart;travel=Mathf.Max(.1f,sweepDuration);z=worldZ;
        layer=sortingLayerId;groundOrder=RoadDepth.GroundOrder;material=spriteMaterial;
        flame=flameSprite;scorch=scorchSprite;
        BuildBreath();
        // Use the continuous procedural ground shader; retain the prior sprite
        // effect only if the shader cannot be loaded on this renderer.
        if(!FireMageGroundFireVfx.Attach(transform,road,false,start,travel,3f,z,layer,groundOrder)){
            ember=ParticleSprite(true,out emberTex);
            smoke=ParticleSprite(false,out smokeTex);
            BuildRoad();
        }
        ready=true;
        // Scaled lifetime, so even if an owning component stops, no fire can remain.
        Destroy(gameObject,travel+3.08f);
    }

    void BuildBreath()
    {
        for(int i=0;i<StreamCount;i++){
            for(int j=0;j<ParticleCount;j++){
                float seed=1f+i*17.31f+j*2.15f;
                var sprite=Make(transform,"DragonBreathFlame",flame,38);
                jets.Add(new Jet{renderer=sprite,stream=i,offset=(j+Hash(seed)*.4f)/ParticleCount,seed=seed});
            }
        }
        // A dense, brilliant central plume where every flame stream begins.
        for(int j=0;j<8;j++){
            var sprite=Make(transform,"DragonBreathHotCore",flame,38);
            jets.Add(new Jet{renderer=sprite,stream=StreamCount/2,offset=j/8f,seed=300f+j*3.5f,core=true});
        }
    }
    void BuildRoad()
    {
        // Short wide strips, each igniting at its own X coordinate when the
        // mouth reaches it. Slightly overlapping scorch art hides seams,
        // but these are cosmetic and cannot duplicate damage.
        int count=Mathf.Clamp(Mathf.CeilToInt(road.width/.85f),1,40);
        float step=road.width/count;
        var wave=FireMageGroundFireVfx.FindRoad();
        int rows=Mathf.Clamp(Mathf.CeilToInt(road.height/1.25f),2,4);
        float laneHeight=road.height/rows;
        for(int i=0;i<count;i++){
            float x=road.xMin+(i+.5f)*step;
            var group=new GameObject("DragonBurningRoadStrip");
            group.transform.SetParent(transform,false);
            group.SetActive(false);
            var strip=new GroundStrip{root=group,ignite=start+travel*(i+.5f)/count};
            strips.Add(strip);
            for(int r=0;r<rows;r++){
                float seed=1000f+i*53f+r*17f;
                float y=road.yMin+(r+.5f)*laneHeight;
                var tile=Make(group.transform,"DragonCharredEarth",scorch,groundOrder);
                tile.transform.position=new Vector3(x,y,z);
                float tileWidth=step*((i==0||i==count-1)?1.12f:1.38f);
                float tileHeight=laneHeight*((r==0||r==rows-1)?1.13f:1.45f);
                Size(tile,tileWidth,tileHeight);
                tile.flipX=Hash(seed)>.5f;tile.flipY=Hash(seed+1f)>.5f;
                strip.tiles.Add(tile);
                // The flame is anchored to the soil, and its tips sway and grow.
                int flameCount=2;
                for(int j=0;j<flameCount;j++){
                    float k=seed+j*7.71f;
                    Vector2 position=new Vector2(x+(Hash(k+5f)-.5f)*step*.78f,
                        y+(Hash(k+6f)-.5f)*laneHeight*.62f);
                    var anchor=FireMageGroundFireVfx.DepthAnchor(group.transform,
                        new Vector3(position.x,position.y,z),layer,wave);
                    var f=Make(anchor,"DragonGroundFlame",flame,0);
                    float size=Mathf.Clamp(laneHeight*(.52f+Hash(k+7f)*.46f),.25f,1.12f);
                    strip.fires.Add(new GroundFire{renderer=f,position=position,size=size,seed=k,type=0});
                }
                for(int j=0;j<2;j++){
                    float k=seed+42f+j*19f;
                    var spark=Make(group.transform,"DragonGroundEmber",ember,RoadDepth.FrontOrder+1);
                    strip.fires.Add(new GroundFire{renderer=spark,position=new Vector2(x+(Hash(k)-.5f)*step*.9f,y),
                        size=.045f+Hash(k+1)*.045f,seed=k,type=1});
                }
                if((r+i)%2==0){
                    var m=Make(group.transform,"DragonGroundSmoke",smoke,RoadDepth.FrontOrder+1);
                    strip.fires.Add(new GroundFire{renderer=m,position=new Vector2(x,y),
                        size=Mathf.Clamp(laneHeight*.7f,.25f,.95f),seed=seed+313f,type=2});
                }
            }
        }
    }

    public void SetBreath(Vector3 source,float impactX,float alpha)
    {
        mouth=source;front=impactX;breathAlpha=Mathf.Clamp01(alpha);breathing=true;
    }
    public void StopBreath()
    {
        breathing=false;
        foreach(var part in jets)if(part.renderer!=null)part.renderer.enabled=false;
    }
    void LateUpdate()
    {
        if(!ready)return;
        float now=Time.time;
        if(breathing)DrawBreath(now);
        DrawRoad(now);
    }
    void DrawBreath(float now)
    {
        // Animated tongues flow from the mouth and diverge into a fan covering
        // the whole road width. Continuous overlapping particles rather than
        // five static stretched meteor sprites.
        foreach(var p in jets){
            var sr=p.renderer;if(sr==null)continue;
            float lane=(p.stream+.5f)/StreamCount;
            float phase=Mathf.Repeat(p.offset+(now-start)*(p.core?4.3f:2.55f),1f);
            float flicker=Mathf.PerlinNoise(p.seed*.23f,(now-start)*16f+9.1f);
            float noise=Mathf.Sin((now-start)*22f+p.seed*2f);
            float y=Mathf.Lerp(road.yMin,road.yMax,lane);
            var target=new Vector3(front-.08f-(1f-lane)*.37f,y,z);
            if(p.core)target=Vector3.Lerp(mouth,target,.52f);
            Vector3 path=target-mouth;
            Vector3 direction=path.sqrMagnitude<.0001f?Vector3.down:path.normalized;
            Vector3 perpendicular=new Vector3(-direction.y,direction.x,0f);
            float stretch=p.core?phase*.96f:phase;
            float spread=(p.core? .025f:.08f)*road.height*stretch*(.5f+flicker);
            Vector3 pos=Vector3.Lerp(mouth,target,stretch)
                +perpendicular*noise*spread*.65f;
            sr.transform.position=pos;
            sr.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90f+noise*10f);
            float width=Mathf.Lerp(.19f,Mathf.Clamp(road.height*.19f,.3f,.93f),phase);
            width*=p.core? .86f:(.76f+flicker*.38f);
            float length=width*(p.core?1.75f:1.9f);
            if(p.core)length=Mathf.Max(.38f,length);
            Size(sr,width,length);
            sr.flipX=Hash(p.seed)>.5f;
            float envelope=Envelope(phase,.10f);
            float alpha=breathAlpha*envelope*(p.core? .97f:.77f);
            sr.color=new Color(1f,p.core?1f:(.76f+flicker*.17f),p.core? .92f:(.48f+flicker*.25f),alpha);
            sr.enabled=alpha>.015f;
        }
    }
    void DrawRoad(float now)
    {
        foreach(var strip in strips){
            if(strip.root==null)continue;
            float age=now-strip.ignite;
            float remaining=3f-age;
            if(age<0f||remaining<=0f){
                if(strip.root.activeSelf)strip.root.SetActive(false);
                continue;
            }
            if(!strip.root.activeSelf)strip.root.SetActive(true);
            float appear=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age/.09f));
            float fade=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(remaining/.36f));
            float alpha=appear*fade;
            float pulse=.94f+.06f*Mathf.Sin(now*13f+strip.ignite*31f);
            foreach(var tile in strip.tiles){
                tile.color=new Color(1f,pulse,.87f,alpha*.99f);tile.enabled=true;
            }
            foreach(var f in strip.fires){
                var sr=f.renderer;if(sr==null)continue;
                float k=f.seed;
                float n=Mathf.PerlinNoise(k*.073f,now*13f);
                float sway=Mathf.Sin(now*(8f+Hash(k)*7f)+k);
                if(f.type==0){
                    float h=f.size*(.72f+.50f*n)*Mathf.Lerp(.45f,1f,appear);
                    // Keep base planted; animate the tongue and its lean.
                    sr.transform.position=new Vector3(f.position.x+sway*h*.055f,f.position.y+h*.34f,z);
                    sr.transform.rotation=Quaternion.Euler(0,0,sway*11f);
                    Height(sr,h,.82f+.35f*n);
                    sr.flipX=Hash(k+15f)>.5f;
                    sr.color=new Color(1f,.85f+.12f*n,.62f+.15f*n,alpha*(.78f+.20f*n));
                }else if(f.type==1){
                    float u=Mathf.Repeat((now-strip.ignite)*(1.4f+Hash(k)*1.1f)+Hash(k+5f),1f);
                    float lift=(.35f+Hash(k+8f)*.90f)*u;
                    sr.transform.position=new Vector3(f.position.x+u*.31f+sway*.08f,f.position.y+lift,z);
                    Size(sr,f.size*(1f-u*.55f),f.size*(1.6f+u*.5f));
                    sr.transform.rotation=Quaternion.Euler(0,0,-18f+sway*10f);
                    sr.color=new Color(1f,.79f,.27f,alpha*Envelope(u,.12f)*.95f);
                }else{
                    float u=Mathf.Repeat((now-strip.ignite)*(.72f+Hash(k)*.35f)+Hash(k+11f),1f);
                    float size=f.size*(.42f+u*.95f);
                    sr.transform.position=new Vector3(f.position.x+u*.43f+sway*.05f,f.position.y+.2f+u*.93f,z);
                    Size(sr,size,size*.86f);
                    sr.transform.rotation=Quaternion.Euler(0,0,sway*10f);
                    sr.color=new Color(.29f,.24f,.22f,alpha*Envelope(u,.25f)*.22f);
                }
                sr.enabled=true;
            }
        }
    }

    static Sprite ParticleSprite(bool hot,out Texture2D tex)
    {
        const int n=48;
        tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
        tex.name=hot?"DragonEmber":"DragonSoftSmoke";
        tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=(x+.5f-n*.5f)/(n*.5f),v=(y+.5f-n*.5f)/(n*.5f);
            float radius=Mathf.Sqrt(u*u+v*v);
            float a=1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01(radius));
            if(hot){
                float core=1f-Mathf.SmoothStep(.07f,.36f,radius);
                pixels[y*n+x]=new Color(1f,.48f+.52f*core,.07f+.93f*core,Mathf.Clamp01(a*a+core*.6f));
            }else{
                float variation=.55f+.45f*Mathf.PerlinNoise(u*3.2f+7.3f,v*3.2f+11.2f);
                pixels[y*n+x]=new Color(1f,1f,1f,a*a*variation);
            }
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect);
    }
    void OnDestroy()
    {
        if(ember!=null)Destroy(ember);
        if(smoke!=null)Destroy(smoke);
        if(emberTex!=null)Destroy(emberTex);
        if(smokeTex!=null)Destroy(smokeTex);
    }
}
