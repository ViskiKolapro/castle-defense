using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[System.Serializable]
public class KeepMix {
    public int music=50,effects=50,menuGain=100,battleGain=45;
    [System.Serializable] public class Trim {public string key;public int percent=100;}
    public List<Trim> trims=new List<Trim>();
    public int Gain(string key){
        if(trims!=null)foreach(var a in trims)if(a.key==key)return Mathf.Clamp(a.percent,0,200);
        return 100;
    }
    public void Set(string key,int value){
        if(trims==null)trims=new List<Trim>();
        foreach(var a in trims)if(a.key==key){a.percent=value;return;}
        trims.Add(new Trim{key=key,percent=value});
    }
    public static KeepMix Read(){
        var file=Resources.Load<TextAsset>("KeepAudio/Mix");
        return file?JsonUtility.FromJson<KeepMix>(file.text):new KeepMix();
    }
}

[DefaultExecutionOrder(-50)]
public sealed class KeepAudio:MonoBehaviour {
    public struct Cue {
        public string key,title;
        public float gap,gain;
        public Cue(string k,string n,float interval,float level){key=k;title=n;gap=interval;gain=level;}
    }
    public static readonly Cue[] Library={
        new Cue("click","Кнопка",0.06f,0.174f),
        new Cue("slot","Слот замка",0.055f,0.1794f),
        new Cue("hero","Выбор героя",0.06f,0.174f),
        new Cue("equip","Установка",0.055f,0.1794f),
        new Cue("back","Закрытие",0.055f,0.16f),
        new Cue("coins","Покупка за золото",0.11f,0.18f),
        new Cue("gems","Покупка эволюции",0.11f,0.2028f),
        new Cue("chest","Мимик",0.11f,0.42f),
        new Cue("level","Новый уровень",0.11f,0.19f),
        new Cue("arrow","Стрела",0f,0.135f),
        new Cue("bolt","Болт",0.19f,0.082f),
        new Cue("pierce","Пробитие",0.19f,0.082f),
        new Cue("bonearrow","Стрела скелета",0f,0.105f),
        new Cue("quill","Колючий залп",0.19f,0.082f),
        new Cue("spirit","Болт духа",0.19f,0.082f),
        new Cue("wall","Удар по замку",0.37f,0.1404f),
        new Cue("sword","Удар мечника",0.2f,0.093f),
        new Cue("ice","Ледяной снаряд",0.19f,0.082f),
        new Cue("frost","Ледяная тюрьма",0.19f,0.2028f),
        new Cue("strip","Ледяная полоса",0.19f,0.2028f),
        new Cue("xp","Печать знаний",0.19f,0.2028f),
        new Cue("gold","Золотое проклятие",0.19f,0.145f),
        new Cue("victory","Победа",0.19f,0.158f),
        new Cue("mark","Огненное клеймо",0.19f,0.2028f),
        new Cue("zap","Электрический выстрел",0.19f,0.082f),
        new Cue("chain","Цепная молния",0.19f,0.082f),
        new Cue("storm","Грозовой разряд",0.17f,0.136f),
        new Cue("field","Электрическое поле",0.17f,0.121f),
        new Cue("overload","Перегрузка",0.17f,0.2028f),
        new Cue("twins","Грозовые двойники",0.17f,0.2028f),
        new Cue("hawk","Ястреб · молния",0.17f,0.073f),
        new Cue("thunder","Грозовой болт",0.19f,0.082f),
        new Cue("fire","Огненный шар",0.24f,0.082f),
        new Cue("meteor","Падение метеорита",0.24f,0.14f),
        new Cue("blast","Взрыв метеорита",0.24f,0.163f),
        new Cue("shard","Осколки",0.24f,0.0842f),
        new Cue("dragon","Дыхание дракона",0.24f,0.15f),
        new Cue("battle","Начало боя",0.24f,0.047f),
        new Cue("defeat","Поражение",0.24f,0.149f),
        new Cue("portal","Призыв копий",0.48f,0.106f),
        new Cue("hole","Чёрная дыра",0.48f,0.1794f),
        new Cue("echo","Трещина Мироздания",0.48f,0.145f),
        new Cue("cry","Крик Тени",0.48f,0.133f),
        new Cue("reborn","Перерождение",0.48f,0.1794f),
        new Cue("eclipse","Солнечное затмение",0.48f,0.141f),
        new Cue("bones","Призыв мечников",0.51f,0.109f),
        new Cue("army","Мёртвая армия",0.51f,0.146f),
        new Cue("wind","Ветер",1f,0.048f),
        new Cue("orc","Гибель орка",1f,0.106f),
        new Cue("shock","Шок",0.65f,0.0647f),
        new Cue("scorch","Выжженная земля",0.65f,0.0647f),
        new Cue("shade","Удар копии Пустоты",0.65f,0.0647f),
        new Cue("robe","Смена эволюции",0.15f,0.19f),
        new Cue("inspect","Лучник · осмотр стрелы",2f,0.135f),
        new Cue("catchCoin","Treasurer · ловит монету",0.5f,0.09f),
        new Cue("idle1","Victoria · алая искра",1f,0.104f),
        new Cue("idle2","Victoria · синяя искра",1f,0.104f),
        new Cue("idle3","Fire Mage · пламя",1f,0.104f),
        new Cue("idle4","Fire Mage · крылья дракона",1f,0.104f),
        new Cue("idle5","Ice Mage · лёд",1f,0.104f),
        new Cue("idle6","Ice Mage · иней",1f,0.104f),
        new Cue("idle7","Treasurer · бросок монеты",1f,0.145f),
        new Cue("idle8","Lorekeeper · книга",1f,0.104f),
        new Cue("idle9","Shadow · дух",1f,0.104f),
        new Cue("idle10","Necromancer · кости",1f,0.104f),
        new Cue("idle11","Void Spirit · портал",1f,0.104f),
        new Cue("idle12","Void Spirit · разлом",1f,0.104f),
        new Cue("idle13","Electric Mage · разряд",1f,0.104f),
        new Cue("idle14","Electric Mage · искры",1f,0.104f),
        new Cue("idle15","Beast Master · ястреб",1f,0.104f),
    };
    const string M="Keep.Audio.Music", F="Keep.Audio.Effects";
    public static KeepAudio Live {get;private set;}
    public int Music {get;private set;}
    public int Effects {get;private set;}
    public KeepMix mix;
    readonly Dictionary<string,int> ids=new Dictionary<string,int>();
    readonly AudioClip[] clips=new AudioClip[Library.Length];
    readonly float[] ready=new float[Library.Length];
    readonly System.Random dice=new System.Random();
    readonly AudioSource[] voices=new AudioSource[20];
    readonly float[] gains=new float[20];
    readonly List<RaycastResult> hits=new List<RaycastResult>();
    AudioSource menu,battle,wind,preview;
    AudioClip[] menuList,battleList;
    int mIndex,bIndex;
    float fade,deathTime,duck,duckHold,pauseGain=1f;
    int playingIndex;
    float Gain(int i)=>Library[i].gain*mix.Gain(Library[i].key)*.01f;
    bool eclipse,fighting;
    bool menuParked,battleParked;
    float nextSpark;
    AudioSource shotBus,lastDeath,fall;
    readonly List<float> tails=new List<float>(96);
    bool battleDeck;
    float quiet; 
    public bool Solo;
    public bool WindOnly {get; private set;}
    public void MonitorWind(bool enabled){
        StopPreview();
        WindOnly=enabled;
        Solo=enabled;
    }
    public int ForceTrack=-1;
    float Fx=>Effects*.01f;
    AudioSource Channel(int priority){
        var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;
        a.priority=priority;a.volume=0;return a;
    }
    void Awake(){
        Live=this;mix=KeepMix.Read();
        Levels(PlayerPrefs.GetInt(M,mix.music),PlayerPrefs.GetInt(F,mix.effects));
        fall=Channel(52);shotBus=Channel(36);lastDeath=Channel(8);
        menu=Channel(12);battle=Channel(12);wind=Channel(14);preview=Channel(6);
        for(int i=0;i<voices.Length;i++)voices[i]=Channel(i<4?16:i<12?64:128);
        for(int i=0;i<Library.Length;i++){
            ids[Library[i].key]=i;
            clips[i]=Resources.Load<AudioClip>("KeepAudio/FX/"+Library[i].key);
        }
        menuList=Playlist("Menu");battleList=Playlist("Battle");
        wind.clip=clips[ids["wind"]];
        wind.pitch=1f;
        wind.dopplerLevel=0f;
        wind.loop=true;
        wind.spatialBlend=0f;
        if(wind.clip)wind.Play();
    }
    static AudioClip[] Playlist(string dir){
        var a=Resources.LoadAll<AudioClip>("KeepAudio/"+dir);
        System.Array.Sort(a,(x,y)=>string.CompareOrdinal(x.name,y.name));return a;
    }
    void Start(){
        foreach(var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if(listener.isActiveAndEnabled)return;
        gameObject.AddComponent<AudioListener>();
    }
    public void Levels(int m,int f,bool persist=false){
        Music=Mathf.Clamp(m,0,200);Effects=Mathf.Clamp(f,0,200);
        if(persist){PlayerPrefs.SetInt(M,Music);PlayerPrefs.SetInt(F,Effects);}
    }
    public void Listen(int i){
        WindOnly=false;preview.Stop();
        preview.clip=clips[i];playingIndex=i;preview.volume=Fx*Gain(i);
        if(preview.clip)preview.Play();
    }
    public void StopPreview(){preview.Stop();WindOnly=false;Solo=false;ForceTrack=-1;}
    void OnDestroy(){if(Live==this)Live=null;}
    public static void Play(string id){
        var a=Live;
        if(a&&a.Effects>0&&!a.Solo&&a.ids.TryGetValue(id,out int i))a.Emit(i);
    }
    float CrowdGain=>Time.timeScale>2.5f?.71f:Time.timeScale>1.5f?.86f:1f;
    float VolleyGain=>Fx*CrowdGain/Mathf.Pow(Mathf.Max(1,tails.Count),.88f);
    void Emit(int i){
        float t=Time.unscaledTime;if(ready[i]>t||!clips[i])return;
        var c=Library[i];
        if(c.key=="wind")return;
        if(c.key=="blast")fall.Stop();
        bool spark=c.key=="chain"||c.key=="shock"||c.key=="hawk"||c.key=="zap"||c.key=="thunder";
        bool arrow=c.key=="arrow"||c.key=="bonearrow";
        if(Gain(i)<=0)return;
        if(arrow){
            tails.Add(t+clips[i].length);
            shotBus.volume=VolleyGain;
            shotBus.PlayOneShot(clips[i],Gain(i));
            return;
        }
        if(spark&&t<nextSpark)return;
        bool ui=c.key=="click"||c.key=="slot"||c.key=="back"||c.key=="hero"||
                c.key=="equip"||c.key=="coins"||c.key=="gems"||c.key=="chest"||c.key=="level"||c.key=="robe";
        int start=ui?0:c.gain>=.13f?4:12,end=start==0?4:start+8;
        int best=-1;float age=-1;
        for(int j=start;j<end;j++){
            if(!voices[j].isPlaying){best=j;break;}
            if(voices[j].time>age){age=voices[j].time;best=j;}
        }
        if(best<0)return;
        if(age>=0&&voices[best].isPlaying&&age<.09f&&!ui)return;
        ready[i]=t+c.gap;
        if(spark)nextSpark=t+.17f;

        var v=voices[best];v.Stop();v.clip=clips[i];
        v.pitch=1+(float)(dice.NextDouble()-.5)*(ui?.055f:.13f);
        v.panStereo=ui?0:(float)(dice.NextDouble()-.5)*.23f;
        gains[best]=Gain(i)*(ui?1f:CrowdGain);v.volume=Fx*gains[best];v.Play();
        if(ui)duckHold=.11f;
    }
    public static void Meteor(float duration){
        var a=Live;
        if(!a||a.Solo||a.Effects==0)return;
        int i=a.ids["meteor"];
        a.fall.clip=a.clips[i];if(!a.fall.clip)return;
        a.fallRate=a.fall.clip.length/Mathf.Max(.01f,duration);
        a.fall.pitch=Mathf.Clamp(a.fallRate*Time.timeScale,0,1.15f);
        a.fall.volume=a.Fx*a.Gain(i);a.fall.Play();
    }
    float fallRate;
    public static void Orc(bool last=false){
        var a=Live;if(!a||a.Solo||a.Effects<=0)return;
        int speed=BattleResultsUI.SelectedSpeed;
        if(!last&&(Time.unscaledTime<a.deathTime||
            a.dice.NextDouble()>(speed==1?.03:speed==2?.015:.005)))return;
        a.deathTime=Time.unscaledTime+(speed==1?5f:speed==2?8f:12f);
        if(!last){Play("orc");return;}
        int i=a.ids["orc"];
        a.lastDeath.clip=a.clips[i];a.lastDeath.volume=a.Fx*a.Gain(i);
        if(a.lastDeath.clip)a.lastDeath.Play();
    }
    void Transition(bool wantBattle,float dt){
        if(wantBattle!=battleDeck){
            fade=Mathf.MoveTowards(fade,0,dt/.55f);
            if(fade<=0){battleDeck=wantBattle;quiet=1.5f;}
        }else if(quiet>0)quiet=Mathf.Max(0,quiet-dt);
        else fade=Mathf.MoveTowards(fade,1,dt/3f);
    }
    static void Deck(AudioSource a,AudioClip[] list,ref int index,ref bool parked,float volume){
        a.volume=volume;
        if(list.Length==0)return;
        if(volume<=0){
            if(!parked&&a.isPlaying){a.Pause();parked=true;}
            return;
        }
        if(parked){parked=false;a.UnPause();return;}
        if(a.isPlaying)return;
        a.clip=list[index];index=(index+1)%list.Length;a.loop=list.Length==1;a.Play();
    }
    void Update(){
        var g=GameStateManager.Instance;if(!g)return;
        bool combat=g.currentState!=GameStateManager.GameState.Menu;
        bool musicBattle=combat;
        if(combat&&!fighting)Play("battle");
        fighting=combat;
        if(!eclipse&&KeepSky.Eclipse>.035f){eclipse=true;Play("eclipse");}
        if(KeepSky.Eclipse<.01f)eclipse=false;
        Tap();
        float dt=Time.unscaledDeltaTime;
        Transition(ForceTrack<0?musicBattle:ForceTrack==1,dt);
        for(int j=tails.Count-1;j>=0;j--)if(tails[j]<=Time.unscaledTime)tails.RemoveAt(j);
        shotBus.volume=Solo?0:VolleyGain;
        if(fall.isPlaying){
            if(!combat)fall.Stop();
            else{fall.pitch=Mathf.Clamp(fallRate*Time.timeScale,0,1.15f);fall.volume=Solo?0:Fx*Gain(ids["meteor"]);}
        }
        lastDeath.volume=Solo?0:Fx*Gain(ids["orc"]);
        duckHold=Mathf.Max(0,duckHold-dt);
        duck=Mathf.MoveTowards(duck,duckHold>0?.14f:0f,dt*(duckHold>0?2f:.32f));
        pauseGain=Mathf.MoveTowards(pauseGain,g.currentState==GameStateManager.GameState.Paused?.48f:1f,dt*1.2f);
        float volume=(Solo?0:.0023f*Music)*(1-duck)*pauseGain;
        Deck(menu,menuList,ref mIndex,ref menuParked,volume*(battleDeck?0:Mathf.SmoothStep(0,1,fade))*mix.menuGain*.01f);
        Deck(battle,battleList,ref bIndex,ref battleParked,volume*(battleDeck?Mathf.SmoothStep(0,1,fade):0)*mix.battleGain*.01f);
        if(wind.pitch!=1f)wind.pitch=1f;
        bool previewWind=playingIndex==ids["wind"]&&preview.isPlaying;
        wind.volume=(Solo&&!WindOnly)||previewWind?0f:Fx*Gain(ids["wind"]);
        preview.volume=Fx*Gain(playingIndex);
        for(int j=0;j<voices.Length;j++)if(voices[j].isPlaying)voices[j].volume=Solo?0:gains[j]*Fx;
    }
    void Tap(){
        if(!EventSystem.current)return;
#if ENABLE_INPUT_SYSTEM
        var p=UnityEngine.InputSystem.Pointer.current;if(p==null||!p.press.wasPressedThisFrame)return;
        var pos=p.position.ReadValue();
#else
        if(!Input.GetMouseButtonDown(0))return;
        Vector2 pos=Input.mousePosition;
#endif
        var data=new PointerEventData(EventSystem.current){position=pos};
        hits.Clear();EventSystem.current.RaycastAll(data,hits);
        if(hits.Count==0||hits[0].gameObject.GetComponentInParent<Slider>())return;
        var b=hits[0].gameObject.GetComponentInParent<Button>();
        if(!b||!b.IsInteractable())return;
        bool closing=b.name.IndexOf("Close",System.StringComparison.OrdinalIgnoreCase)>=0||
            b.name.IndexOf("Back",System.StringComparison.OrdinalIgnoreCase)>=0||
            (b.name=="StatsButton"&&BattleResultsUI.IsStatsOpen);
        Play(closing?"back":"click");
    }
    static Sprite[] icons;
    public static Sprite Icon(int index){
        if(icons!=null&&icons[index])return icons[index];
        var data=Resources.Load<TextAsset>("KeepAudio/Sigils");
        if(!data)return null;
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!tex.LoadImage(data.bytes))return null;
        var px=tex.GetPixels32();
        for(int j=0;j<px.Length;j++){
            Color c=px[j];float a=Mathf.Clamp01(c.maxColorComponent*2.6f);
            if(a>.001f)c/=a;c.a=a;px[j]=c;
        }
        tex.SetPixels32(px);tex.Apply(false,true);
        icons=new Sprite[16];int w=tex.width/4,h=tex.height/4;
        for(int j=0;j<16;j++)icons[j]=Sprite.Create(tex,new Rect(j%4*w+2,(3-j/4)*h+2,w-4,h-4),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        return icons[index];
    }
}
