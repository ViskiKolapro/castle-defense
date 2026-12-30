using UnityEngine;
using UnityEngine.Rendering;
public sealed class BeastMaster:MonoBehaviour {
    public const string Title="Повелитель зверей";
    internal static readonly string[] Names={"Медведь","Кабаны","Ястреб"};
    [field: SerializeField] public int Mask{get;private set;}
    [field: SerializeField] public int Stage{get;private set;}
    Hero hero;
    WaveSpawner wave;
    Rect road;
    GameObject root;
    readonly Pet[] pets=new Pet[4];
    bool running;
    public const int HawkBounces=2;
    public const float HawkRetention=.30f;
    public static float Interval(int kind)=>kind==0?1f:kind==1?.8f:1.25f;
    public static int PowerAt(int kind,int level)=>(kind==1?25:75)+level;
    public int Power(int kind)=>PowerAt(kind,hero.heroLevel);
    public static void Ensure(HeroSlotManager slots){
        var panel=slots.heroPanel;
        if(!panel)foreach(var p in FindObjectsByType<HeroPanelController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(p.name=="HeroPanel"){panel=p;break;}
        if(!panel||panel.beastHero||!panel.heroListPanel)return;
        var go=new GameObject(Title);go.SetActive(false);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=BeastArt.Form(0);r.sortingOrder=21;
        if(slots.bowMaster&&slots.bowMaster.TryGetComponent<SpriteRenderer>(out var b)){
            r.sortingLayerID=b.sortingLayerID;r.sharedMaterial=b.sharedMaterial;r.sortingOrder=b.sortingOrder;
        }
        var h=go.AddComponent<Hero>();h.heroName=Title;h.heroLevel=0;h.maxHeroLevel=300;
        h.damage=h.damagePerLevel=0;h.attackCooldown=1;h.purchasePrice=Hero.SummonerGold;h.firstUpgradeCost=20;h.upgradeCostIncrease=10;
        h.isInstalled=h.isPurchased=false;h.installedSlot=0;h.ultimateUnlocked=false;
        h.readySprite=h.releaseSprite=h.aimSprite=r.sprite;
        go.AddComponent<BoxCollider2D>().size=Vector2.one;
        go.AddComponent<HeroClickOpenPanel>().heroPanel=panel;
        go.AddComponent<BeastMaster>().hero=h;
        go.SetActive(true);h.SetInstalled(false);panel.beastHero=h;
        SupportHeroSetup.EnsureInRoster(slots,h);SupportHeroSetup.EnsureButton(panel,h);SupportHeroSetup.Reflow(panel);
    }
    SpriteRenderer Make(string label,Sprite sprite,int order){
        var go=new GameObject(label);go.transform.SetParent(root.transform,false);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;
        r.sortingLayerID=GetComponent<SpriteRenderer>().sortingLayerID;return r;
    }
    public void Restore(int mask,int stage){
        ResetWave();Mask=mask&6;if((Mask&4)!=0)Mask|=2;
        Stage=stage>=1&&stage<=2&&(Mask&(1<<stage))!=0?stage:0;
        hero.ultimateUnlocked=false;
        GetComponent<SpriteRenderer>().sprite=hero.readySprite=hero.releaseSprite=hero.aimSprite=BeastArt.Form(Stage);
        TowerMiniature.Refresh();
    }
    bool Battle=>hero&&hero.isPurchased&&hero.isInstalled&&GameStateManager.Instance&&
        GameStateManager.Instance.currentState==GameStateManager.GameState.Battle&&
        GameStateManager.Instance.waveSpawner&&GameStateManager.Instance.waveSpawner.IsWaveActive;
    public void Begin(){
        if(WaveSpawner.FinalScene||running||!Battle||!Castle.BattleCastle)return;
        wave=GameStateManager.Instance.waveSpawner;
        road=IceMageCombat.Road(Castle.BattleCastle);
        bool rebuild=!root;
        foreach(var pet in pets)if(pet!=null&&!pet.Intact)rebuild=true;
        if(rebuild){
            if(root){root.SetActive(false);Destroy(root);}
            System.Array.Clear(pets,0,pets.Length);
            root=new GameObject("Звери");
        }
        root.SetActive(true);
        running=true;
        activePack=this;
        for(int i=0;i<4;i++){
            int kind=i==0?0:i==3?2:1;
            if(kind>Stage)continue;
            if(pets[i]==null)pets[i]=new Pet(this,kind);
            pets[i].StartWave(SummonSites.Next(road,wave),i);
        }
    }
    public void ResetWave(){
        running=false;
        if(activePack==this)activePack=null;
        if(root)root.SetActive(false);
        for(int i=0;i<pets.Length;i++){
            if(!root){pets[i]=null;continue;}
            pets[i]?.Hide();
        }
    }
    static BeastMaster activePack;
    internal static void ProjectPack(WorldShadows shadows){
        if(WaveSpawner.FinalScene||!activePack||!activePack.running)return;
        foreach(var p in activePack.pets)
            if(p!=null&&p.Intact&&p.kind<=activePack.Stage)p.Project(shadows);
    }
    void OnDisable()=>ResetWave();
    void OnDestroy(){if(root)Destroy(root);}
    void Update(){
        if(GameStateManager.Instance&&GameStateManager.Instance.currentState==GameStateManager.GameState.Paused)return;
        if(!Battle){if(running)ResetWave();return;}
        if(SpellAim.Busy||Time.deltaTime<=0)return;
        Begin();
        foreach(var p in pets)if(running&&p!=null&&p.Intact&&p.kind<=Stage)p.Tick();
    }
    static bool Live(Enemy e)=>e&&e.isActiveAndEnabled&&!e.IsDead;
    static Vector2 Feet(Enemy e)=>new Vector2(e.transform.position.x,e.GroundFeetY);
    Enemy Nearest(Vector2 point,Enemy skip=null){
        float best=float.PositiveInfinity;Enemy pick=null;
        foreach(var e in EnemyRoster.All){
            if(!Live(e)||e==skip||e.transform.position.x>road.xMax)continue;
            float d=(Feet(e)-point).sqrMagnitude;
            if(d<best){best=d;pick=e;}
        }
        return pick;
    }
    sealed class Pet {
        readonly BeastMaster owner;
        internal readonly int kind;
        readonly SpriteRenderer body,shade,spike;
        readonly WildRig rig;
        readonly SortingGroup ground;
        readonly SpriteRenderer contacts;
        readonly float height;
        Vector2 pos,launch,last;
        Enemy target,previous,victim,lastShot;
        bool inReach;
        float next,hit,scan,impact,flight,chain,phase,face,wind;
        float altitude,wingClock,stepClock;
        int jumps;
        internal bool Intact=>body&&shade&&(kind==2||(ground&&contacts))&&(kind!=1||spike);
        public Pet(BeastMaster master,int type){
            owner=master;kind=type;
            height=owner.road.height*(type==0?.42f:type==1?.24f:.21f);
            body=owner.Make(Names[type],BeastArt.Form(3+type),26);
            shade=owner.Make("Тень зверя",EnemyVisual.MakeShadow(),RoadDepth.BackOrder-1);
            shade.transform.localScale=new Vector3(height*1.91f,height*.64f,1)*(type==0?.83f:1f);
            if(type!=2){
                var foot=new GameObject("Опора зверя");
                foot.transform.SetParent(owner.root.transform,false);
                ground=foot.AddComponent<SortingGroup>();
                body.transform.SetParent(foot.transform,false);
                body.sortingOrder=0;
                ground.sortingLayerID=body.sortingLayerID=shade.sortingLayerID=RoadDepth.Layer(owner.wave);
                contacts=owner.Make("Под лапами",EnemyVisual.MakeShadow(),RoadDepth.BackOrder-1);
                contacts.sortingLayerID=ground.sortingLayerID;
                contacts.transform.localScale=new Vector3(1.66f*height,.34f*height,1)*(type==0?.83f:1f);
                contacts.color=new Color(1,1,1,.88f);
            }
            if(type==2)shade.color=new Color(1,1,1,.52f);
            if(type==1)spike=owner.Make("Шип",BeastArt.Spike,32);
            var shader=Resources.Load<Shader>("ForestKeep/OrcSkin");
            if(type==1&&shader&&shader.isSupported)rig=new WildRig(body,shader,type);
        }
        public void Hide(){
            if(body)body.gameObject.SetActive(false);if(shade)shade.enabled=false;if(contacts)contacts.enabled=false;
            if(spike)spike.enabled=false;
            lastShot=victim=previous=target=null;inReach=false;
        }
        public void StartWave(Vector2 start,int i){
            Hide();body.gameObject.SetActive(true);shade.enabled=true;if(contacts)contacts.enabled=true;
            pos=start;next=Time.time+i*.087f;scan=0;hit=wind=-1;phase=i;face=1;jumps=0;
            wingClock=stepClock=0;
            if(kind==2){
                altitude=owner.road.center.y+owner.road.height*.86f;
                var manager=Castle.BattleCastle.heroSlotManager;
                if(manager){
                    float top=float.NegativeInfinity;
                    for(int slot=1;slot<=HeroSlotManager.TotalSlots;slot++){
                        var t=manager.GetSlotTransform(slot);
                        if(t)top=Mathf.Max(top,t.position.y);
                    }
                    if(top>owner.road.yMax)altitude=top;
                }
            }
            Pose(false);
        }
        internal void Project(WorldShadows shadows){
            if(!body||!body.gameObject.activeInHierarchy||!body.sprite)return;
            float lift=kind==2?Mathf.Max(0,body.transform.position.y-pos.y):0;
            shadows.Cast(body,pos,RoadDepth.GroundOrder+1,kind==2?.19f:.26f,.19f,21f,lift);
        }
        void Pose(bool moving){
            float now=Time.time;
            float age=wind<0?10:now-wind;
            float action=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.44f));
            Vector2 at=pos;
            if(kind==0){
                int frame=0;
                if(age<.51f){
                    frame=age<.08f?8:age<.205f?9:age<.295f?10:age<.405f?11:8;
                    float push=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.105f,.235f,age))*
                               (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.51f,age)));
                    at.x+=face*height*.051f*push;
                }else if(moving)frame=(int)stepClock%8;
                body.sprite=BeastArt.Bear(frame);
            }else if(kind==2){
                wingClock=Mathf.Repeat(wingClock+Mathf.Min(Time.deltaTime,Time.unscaledDeltaTime*1.15f)*1.65f,1);
                body.sprite=BeastArt.Hawk((int)(wingClock*8));
                at.y=altitude+height*(.10f*Mathf.Sin(wingClock*6.283185f)+.22f*Mathf.Sin(now*1.6f)-.18f*action);
                body.transform.rotation=Quaternion.Euler(0,0,-face*action*12);
            }else{
                at+=new Vector2(-face*height*action*.07f,height*.5f);
            }
            if(ground){
                RoadDepth.Place(ground,pos,owner.wave);
                contacts.transform.position=pos+Vector2.down*(height*.018f);
            }
            body.transform.position=at;
            float drawn=kind==0?height*.83f:height;
            body.transform.localScale=new Vector3(face*drawn,drawn,drawn);
            body.sortingOrder=kind==2?35:0;
            shade.transform.position=pos-Vector2.up*(height*.026f);
            if(kind==2){
                float lift=Mathf.Max(0,at.y-pos.y);
                shade.transform.position=pos+Vector2.right*(lift*.23f*Mathf.Clamp(KeepSky.ShadowSide*1.05f,-1,1));
                shade.color=new Color(1,1,1,.36f*(1f-.85f*KeepSky.Eclipse));
            }
            rig?.Pose(body,phase,moving,action,now);
        }
        float hawkPower;
        void Strike(Enemy e){
            bool crit=(kind!=2||jumps==HawkBounces)&&Random.value<.01f;
            float power=owner.Power(kind)*(crit?2:1);
            if(kind==2){
                hawkPower=jumps==HawkBounces?power:hawkPower*HawkRetention;
                power=hawkPower;
                crit=crit&&jumps==HawkBounces;
            }
            float damage=e.PrepareIncomingDamage(power,false,kind!=0,out var flags,kind==2);
            if(crit&&damage>0)flags|=CombatHitFlags.Critical;
            CombatFeedback.Show(e,flags);
            if(damage<=0)return;
            if(kind==2)e.TakeMagic(damage,Names[2],true,null,Title,true);
            else{
                float actual=e.TakePreparedDamage(damage,Names[kind],true,null,Title,hit:flags);
                if(kind==1&&actual>0&&Live(e))e.QuillSlow();
            }
        }
        void Zap(Vector2 source,Enemy e){
            previous=e;last=ThunderFx.EnemyCenter(e);
            ThunderArcVisual.Bolt(source,last,null,e,0);
            Strike(e);
        }
        void Fire(Enemy e,float now){
            if(kind!=0)KeepAudio.Play(kind==1?"quill":"hawk");
            Vector2 from=(Vector2)body.transform.position+Vector2.right*face*height*.46f;
            if(kind==0){
                if((Feet(e)-pos).magnitude<=height*1.2f)Strike(e);
            }else if(kind==1){
                launch=from;victim=e;last=ThunderFx.EnemyCenter(e);
                flight=Mathf.Clamp((last-launch).magnitude/(owner.road.width*1.65f),.09f,.57f);
                impact=now+flight;spike.enabled=true;
                spike.transform.localScale=Vector3.one*height*.81f;
            }else{
                from=body.transform.TransformPoint(new Vector3(.435f,.015f,0));
                jumps=HawkBounces;chain=now+.25f;Zap(from,e);
            }
        }
        bool Available(Enemy e)=>Live(e)&&e.transform.position.x<=owner.road.xMax;
        bool Reserved(Enemy e){
            foreach(var other in owner.pets){
                if(other==null||other==this||other.kind!=1)continue;
                if((other.hit>=0&&other.target==e)||(other.spike&&other.spike.enabled&&other.victim==e))return true;
            }
            return false;
        }
        Enemy Choose(float rangeSquared,Enemy skip=null){
            int best=-1,count=0;
            Enemy pick=null;
            foreach(var e in EnemyRoster.All){
                if(e==skip||!Available(e)||(Feet(e)-pos).sqrMagnitude>rangeSquared)continue;
                int score=kind==2?(StormMage.InField(e)?4:0):
                    ((!e.IsBoss&&!e.QuillActive?4:0)+(Reserved(e)?0:2));
                if(skip==null&&e!=lastShot)score++;
                if(score<best)continue;
                if(score>best){count=0;best=score;}
                if(Random.Range(0,++count)==0)pick=e;
            }
            return pick;
        }
        void Face(float dx){
            if(Mathf.Abs(dx)>height*.05f)face=Mathf.Sign(dx);
        }
        public void Tick(){
            float now=Time.time;
            if(spike&&spike.enabled){
                if(Live(victim))last=ThunderFx.EnemyCenter(victim);
                float t=Mathf.Clamp01(1-(impact-now)/flight);
                Vector2 p=Vector2.Lerp(launch,last,t)+Vector2.up*(height*t*(1-t));
                spike.transform.position=p;spike.transform.right=last-launch+Vector2.up*height*(1-2*t);
                if(now>=impact){spike.enabled=false;if(Live(victim))Strike(victim);}
            }
            if(WaveSpawner.FinalScene){
                if(body)body.gameObject.SetActive(false);if(shade)shade.enabled=false;
                if(contacts)contacts.enabled=false;
                return;
            }
            while(owner.running&&jumps>0&&now>=chain){
                Enemy bounce=Choose(float.PositiveInfinity,previous);
                if(!bounce){jumps=0;break;}
                jumps--;chain+=.25f;Zap(last,bounce);
            }
            if(!owner.running)return;
            if(hit>=0&&now>=hit){
                hit=-1;
                if(Available(target)){lastShot=target;Fire(target,now);}
                else next=now;
                if(!owner.running)return;
            }
            if(hit>=0||(wind>=0&&now-wind<(kind==0?.51f:.44f))){
                Pose(false);return;
            }
            float reach=kind==0?height*.79f:owner.road.height*Necromancer.ArcherReach;
            float limit=reach*reach;
            bool valid=Available(target);
            if(!valid||(Feet(target)-pos).sqrMagnitude>limit){
                if(inReach||(!valid&&target!=null)||now>=scan){
                    Enemy nearest=owner.Nearest(pos);
                    if(!valid||inReach||!nearest||(Feet(nearest)-pos).sqrMagnitude<=limit)target=nearest;
                    scan=now+.06f;
                }
            }
            inReach=false;
            if(!Available(target)){Pose(false);return;}
            Vector2 delta=Feet(target)-pos;
            float distance=delta.magnitude;
            bool moving=distance>reach;
            inReach=!moving;
            if(moving){
                Face(delta.x);
                float step=Mathf.Min(distance-reach*.975f,owner.road.height*Time.deltaTime*1.07f);
                pos+=delta.normalized*step;phase+=step*5f/height;
                stepClock=Mathf.Repeat(stepClock+step*6.25f/height,8);
            }else if(now>=next){
                if(kind!=0)target=Choose(limit);
                if(!target){Pose(false);return;}
                Face(Feet(target).x-pos.x);
                wind=now;hit=now+(kind==0?.215f:.19f);next=now+Interval(kind);
            }
            Pose(moving);
        }
    }
}
internal static class BeastArt {
    static readonly Rect[] people={
        new Rect(105,511,299,512),new Rect(581,511,323,512),new Rect(1049,511,409,512),
    };
    static Texture2D atlas,units,bears,hawks;
    static Sprite boar;
    static readonly Sprite[] forms=new Sprite[6],cards=new Sprite[2],walk=new Sprite[12],flight=new Sprite[8];
    static Texture2D mini;
    static readonly Rect[] tower={new Rect(61,7,601,708),new Rect(744,7,642,708),new Rect(1469,7,642,708)};
    static Sprite Tower(int i){
        if(!mini)mini=Load("WatchLord");
        if(!forms[3+i])forms[3+i]=Sprite.Create(mini,tower[i],Vector2.one*.5f,708,0,SpriteMeshType.FullRect);
        return forms[3+i];
    }
    static readonly int[,] bearsXY={
        {11,76,357,222,190,294},{400,76,356,221,578,293},{780,75,360,222,960,293},{1168,80,360,217,1348,293},
        {20,400,357,218,199,614},{407,398,354,219,584,613},{801,396,344,222,973,614},{1186,395,341,223,1357,614},
        {15,748,369,222,199,966},{393,710,359,259,570,965},{764,718,387,250,942,964},{1157,741,373,229,1340,966}};
    internal static Sprite Bear(int i){
        if(!bears)bears=Load("Paws");
        if(!walk[i]){
            int x=bearsXY[i,0],y=bearsXY[i,1],w=bearsXY[i,2],h=bearsXY[i,3];
            var pivot=new Vector2((bearsXY[i,4]-x)/(float)w,(y+h-bearsXY[i,5])/(float)h);
            walk[i]=Sprite.Create(bears,new Rect(x,bears.height-y-h,w,h),pivot,213,0,SpriteMeshType.FullRect);
        }
        return walk[i];
    }
    internal static Sprite Hawk(int i){
        if(!hawks)hawks=Load("Wings");
        if(!flight[i]){
            var cell=new Rect(384*(i%4),i<4?512:0,384,512);
            flight[i]=Sprite.Create(hawks,cell,new Vector2(.5f,i<4?218f/512:220f/512),370,0,SpriteMeshType.FullRect);
        }
        return flight[i];
    }
    internal static Sprite Portrait(int i){
        if(!units)units=Load("Keeper");
        if(!forms[i])forms[i]=Sprite.Create(units,people[i],Vector2.one*.5f,people[i].height,0,SpriteMeshType.FullRect);
        return forms[i];
    }
    static void PaintFur(Texture2D sheet){
        int w=sheet.width,h=sheet.height;
        var src=sheet.GetPixels32();
        var dst=(Color32[])src.Clone();
        for(int y=2;y<h-2;y++)for(int x=2;x<w-2;x++){
            int i=y*w+x;
            var p=src[i];if(p.a<32)continue;
            var l=src[i-2];var r=src[i+2];var t=src[i+2*w];var b=src[i-2*w];
            if(l.a<92||r.a<92||t.a<92||b.a<92){
                dst[i]=new Color32(57,35,32,p.a);continue;
            }
            int red=(p.r*4+l.r+r.r+t.r+b.r)/8;
            int green=(p.g*4+l.g+r.g+t.g+b.g)/8;
            int blue=(p.b*4+l.b+r.b+t.b+b.b)/8;
            int lum=(red*3+green*6+blue)/10;
            int step=((lum+9)/18*18-lum)/2;
            dst[i]=new Color32((byte)Mathf.Clamp((red*84+lum*11)/100+step+3,0,255),
                (byte)Mathf.Clamp((green*91+lum*8)/100+step+1,0,255),
                (byte)Mathf.Clamp((blue*88+lum*10)/100+step+5,0,255),p.a);
        }
        sheet.SetPixels32(dst);sheet.Apply(true,true);
    }
    static Texture2D Load(string name){
        var src=Resources.Load<TextAsset>("Beasts/"+name);
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,name!="I"&&name!="II");
        tex.LoadImage(src.bytes,name!="Paws");
        if(name=="Paws")PaintFur(tex);
        Resources.UnloadAsset(src);tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
        return tex;
    }
    internal static Sprite Form(int i){
        if(i<3)return Tower(i);
        if(i==3)return Bear(0);
        if(i==5)return Hawk(1);
        if(!atlas)atlas=Load("Forms");
        if(!boar)boar=Sprite.Create(atlas,new Rect(537,49,498,334),Vector2.one*.5f,334,0,SpriteMeshType.FullRect);
        return boar;
    }
    internal static Sprite Card(int stage){
        int i=stage-1;
        if(!cards[i]){
            var tex=Load(i==0?"I":"II");
            cards[i]=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.height,0,SpriteMeshType.FullRect);
        }
        return cards[i];
    }
    static Sprite point;
    internal static Sprite Spike{
        get{
            if(point)return point;
            var t=new Texture2D(64,12,TextureFormat.RGBA32,false);
            for(int x=0;x<64;x++)for(int y=0;y<12;y++){
                float w=x<10?x*.56f:5.6f*(64-x)/54f;
                float d=Mathf.Abs(y-5.5f);
                t.SetPixel(x,y,d>w?Color.clear:d>w-1.6f?new Color(.18f,.09f,.04f):y<6?new Color(.65f,.35f,.12f):new Color(1,.89f,.65f));
            }
            t.Apply(false,true);
            return point=Sprite.Create(t,new Rect(0,0,64,12),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
        }
    }
}

internal sealed class WildRig {
    sealed class Rest {
        internal Vector3[] bind;
        internal Mesh mesh;
        internal Material paint;
    }
    static readonly Rest[] cache=new Rest[3];
    readonly int kind;
    readonly Transform[] joints=new Transform[10];
    readonly SkinnedMeshRenderer skin;
    readonly Vector3[] bind;
    float gait;
    const int N=36;
    static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        static BoneWeight Pair(int a,int b,float u){
            return u<=.5f?new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-u,weight1=u}:
                new BoneWeight{boneIndex0=b,boneIndex1=a,weight0=u,weight1=1-u};
        }

    static BoneWeight Link(float x,float y,int kind){
        if(y<.39f){
            int leg=x<.205f?2:x<.46f?4:x<.71f?6:8;
            return y<.18f?Pair(leg+1,leg,S(.08f,.18f,y)):Pair(leg,0,S(.20f,.39f,y));
        }
        return Pair(0,1,S(.64f,.78f,x));
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){
        for(int i=0;i<3;i++)if(cache[i]!=null){
            Object.Destroy(cache[i].mesh);Object.Destroy(cache[i].paint);cache[i]=null;
        }
    }
    static Rest Bake(Sprite sprite,Shader shader,int kind){
        if(cache[kind]!=null&&cache[kind].mesh&&cache[kind].paint)return cache[kind];
        Bounds b=sprite.bounds;
        Vector3 P(float x,float y)=>b.min+Vector3.Scale(b.size,new Vector3(x,y,0));
        var bind=new[]{P(.48f,.46f),P(.72f,.55f),P(.15f,.36f),P(.14f,.17f),
                       P(.28f,.36f),P(.30f,.17f),P(.58f,.37f),P(.60f,.16f),P(.72f,.38f),P(.76f,.16f)};
        
            var matrices=new Matrix4x4[bind.Length];
            for(int i=0;i<bind.Length;i++)matrices[i]=Matrix4x4.Translate(-bind[i]);
            var pts=new Vector3[(N+1)*(N+1)];var uv=new Vector2[pts.Length];var weights=new BoneWeight[pts.Length];
            var tris=new int[N*N*6];int k=0;
            Rect r=sprite.rect;
            for(int j=0;j<=N;j++)for(int i=0;i<=N;i++){
                float u=i/(float)N,v=j/(float)N;int id=j*(N+1)+i;
                pts[id]=P(u,v);weights[id]=Link(u,v,kind);
                uv[id]=new Vector2((r.x+u*r.width)/sprite.texture.width,(r.y+v*r.height)/sprite.texture.height);
                if(i==N||j==N)continue;
                tris[k++]=id;tris[k++]=id+N+1;tris[k++]=id+1;
                tris[k++]=id+1;tris[k++]=id+N+1;tris[k++]=id+N+2;
            }
            var mesh=new Mesh{name="Beast",vertices=pts,uv=uv,triangles=tris,bindposes=matrices,boneWeights=weights};
            return cache[kind]=new Rest{bind=bind,mesh=mesh,paint=new Material(shader){mainTexture=sprite.texture}};
        }

    internal WildRig(SpriteRenderer body,Shader shader,int type){
        kind=type;
        var rest=Bake(body.sprite,shader,type);
        bind=rest.bind;
        var root=body.transform;
        body.enabled=false;
            for(int i=0;i<joints.Length;i++){
                var j=new GameObject("Joint "+i).transform;j.SetParent(root,false);j.localPosition=bind[i];joints[i]=j;
            }
            var child=new GameObject("Familiar");child.transform.SetParent(root,false);skin=child.AddComponent<SkinnedMeshRenderer>();
            skin.rootBone=root;skin.bones=joints;skin.sharedMesh=rest.mesh;skin.sharedMaterial=rest.paint;
            skin.quality=SkinQuality.Bone2;skin.updateWhenOffscreen=true;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;skin.receiveShadows=false;
            skin.localBounds=new Bounds(Vector3.zero,new Vector3(2.6f,2,.2f));
            skin.sortingLayerID=body.sortingLayerID;

    }
    void Place(int i,Vector3 shift,float angle){
        joints[i].SetLocalPositionAndRotation(bind[i]+shift,Quaternion.Euler(0,0,angle));
    }
    internal void Pose(SpriteRenderer body,float phase,bool moving,float attack,float time){
        skin.sortingOrder=body.sortingOrder;
        gait=Mathf.MoveTowards(gait,moving?1:0,Time.deltaTime*9);
        float rise=.009f*Mathf.Sin(time*4)+gait*.025f*Mathf.Sin(2*phase);
        Place(0,Vector3.up*rise,-6*attack);
        Place(1,Vector3.up*rise,14*attack);
        for(int i=2;i<10;i+=2){
            float a=phase+((i==4||i==6)?Mathf.PI:0);
            float swing=21*gait*Mathf.Cos(a);
            float lift=gait*Mathf.Max(0,Mathf.Sin(a));
            
            float upper=swing;
            Place(i,Vector3.up*rise,upper);
            Vector3 delta=bind[i+1]-bind[i];
            Place(i+1,Vector3.up*rise+Quaternion.Euler(0,0,upper)*delta-delta,swing-32*lift);
        }
    }
}
