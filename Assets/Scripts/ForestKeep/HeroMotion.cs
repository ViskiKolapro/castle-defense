using UnityEngine;
using Item=HeroItems.Item;

// No gameplay random numbers, attack scheduling, collision or target selection here.
internal sealed class HeroMotion
{
    enum Role { Bow, Victoria, Crossbow, Fire, Ice, Treasurer, Lorekeeper }
    readonly Role role;
    readonly Hero hero;
    readonly HeroRig rig;
    readonly SpriteRenderer source;
    readonly SpriteRenderer[] items=new SpriteRenderer[4];
    readonly System.Random dice;
    readonly float phase;
    float clock,wait,progress,duration,cast,recoil,pose,variation;
    const float IdleFactor=3f;
    const float KickDuration=.31f;
    float kickAge=KickDuration;
    bool acting;
    readonly bool marksman;
    readonly SupportHero keeper;
    int count,used;
    int previousGesture;
    IceMageCombat ice;
    SupportHero support;

    // Return one action per terminal node. A one-step path passes 1 as its end.
    static bool Final(int equipped,int end)=>end>0 && equipped==end;
    int Gesture()
    {
        switch(role)
        {
            case Role.Victoria:
                return Final(hero.victoriaActiveEvolution,2)?1:Final(hero.victoriaActiveEvolution,4)?2:0;
            case Role.Fire:
                return Final(hero.fireActiveEvolution,2)?3:Final(hero.fireActiveEvolution,4)?4:0;
            case Role.Ice:
                if(!ice)ice=hero.GetComponent<IceMageCombat>();
                return !ice?0:Final(ice.Stage,2)?5:Final(ice.Stage,4)?6:0;
            case Role.Treasurer:
            case Role.Lorekeeper:
                if(!support)support=hero.GetComponent<SupportHero>();
                if(!support)return 0;
                int end=support.forms!=null && support.forms.Length==2?1:2;
                return Final(support.stage,end)?(role==Role.Treasurer?7:8):0;
            default:return 0;
        }
    }
    public HeroMotion(Hero actor,SpriteRenderer art)
    {
        hero=actor;source=art;
        role=actor.IsIceMage?Role.Ice:actor.IsFireMage?Role.Fire:actor.IsCrossbowman?Role.Crossbow:
            actor.heroName=="Victoria"?Role.Victoria:actor.heroName=="Treasurer"?Role.Treasurer:
            actor.heroName=="Lorekeeper"?Role.Lorekeeper:Role.Bow;
        marksman=role==Role.Bow || role==Role.Victoria || role==Role.Crossbow;
        if(role==Role.Lorekeeper)keeper=actor.GetComponent<SupportHero>();
        dice=new System.Random(unchecked(System.Environment.TickCount+7919*(int)role+401*actor.installedSlot));
        phase=Rand(0,6.28f);
        wait=IdleFactor*(.7f+((int)role*3%7)*.72f+Rand(0,.42f));
        rig=new HeroRig(art);
        rig.Warm(actor.readySprite);
        rig.Warm(actor.aimSprite);
        if(!marksman)rig.Warm(actor.releaseSprite);
        if(keeper)rig.PreparePage(HeroItems.Get(Item.Page));
        if(role==Role.Bow || role==Role.Crossbow)return;
        for(int i=0;i<items.Length;i++)
        {
            var part=new GameObject("Hand prop "+i);
            part.layer=actor.gameObject.layer;
            part.transform.SetParent(rig.Mount,false);
            var sr=part.AddComponent<SpriteRenderer>();
            sr.sprite=HeroItems.Get(Item.Spark);sr.enabled=false;
            items[i]=sr;
        }
    }
    float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)dice.NextDouble());
    static float Ease(float a,float b,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
    void HideItems()
    {
        for(int i=count;i<used;i++)if(items[i])items[i].enabled=false;
        used=count;
    }
    public void Hide(){acting=false;progress=0;count=0;HideItems();rig.Hide();}
    public void Dispose(){count=0;used=items.Length;HideItems();rig.Dispose();}
    public void Reset()
    {
        acting=false;pose=cast=recoil=progress=0;kickAge=KickDuration;wait=IdleFactor*Rand(1,5);count=0;HideItems();
    }
    public void Shoot()
    {
        acting=false;
        // Never queue body motion. Many shots may fit into one recovery.
        if(!marksman)recoil=1;
        else if(kickAge>=KickDuration)kickAge=0;
    }
    public void Cast(){cast=1;acting=false;wait=3;}
    public void Preview()
    {
        var g=GameStateManager.Instance;
        if(!hero.isPurchased||!hero.isInstalled||!g||g.currentState!=GameStateManager.GameState.Menu)return;
        wait=0;acting=false;
    }
    void Part(Item item,float x,float y,float width,float height,float angle,Color color,float opacity)
    {
        var r=items[count++];
        float h=rig.Height;
        var icon=HeroItems.Get(item);
        if(r.sprite!=icon)r.sprite=icon;
        r.sortingLayerID=source.sortingLayerID;r.sortingOrder=source.sortingOrder+count;
        color.a*=Mathf.Clamp01(opacity)*source.color.a;r.color=color;
        r.transform.SetLocalPositionAndRotation(rig.Bottom+new Vector3(x,y,0)*h,Quaternion.Euler(0,0,angle));
        r.transform.localScale=new Vector3(width*h,height*h,1);
        if(!r.enabled)r.enabled=true;
    }
    void Star(float x,float y,float size,float angle,Color color,float opacity)
        =>Part(Item.Spark,x,y,size,size,angle,color,opacity);
    public void Tick(bool aiming)
    {
        if(!rig.Sync()){count=0;HideItems();return;}
        var game=GameStateManager.Instance;
        bool menu=game&&game.currentState==GameStateManager.GameState.Menu;
        int gesture=menu?Gesture():0;
        if(gesture!=previousGesture)
        {
            previousGesture=gesture;acting=false;progress=0;
            count=0;HideItems();if(keeper)rig.HidePage();
        }
        if(gesture==0)
        {
            acting=false;progress=0;
            if(used!=0){count=0;HideItems();}
            if(keeper)rig.HidePage();
        }
        if(game&&game.currentState==GameStateManager.GameState.Paused)return;
        float dt=Mathf.Min(.075f,Time.unscaledDeltaTime);
        clock+=dt;
        count=0;
        if(marksman)
        {
            kickAge=Mathf.Min(KickDuration,kickAge+dt);
            recoil=Ease(0,.078f,kickAge)*(1-Ease(.078f,KickDuration,kickAge));
        }
        if(gesture!=0)
        {
            if(!acting && (wait-=dt)<=0)
            {
                acting=true;progress=0;
                float length=role==Role.Lorekeeper?3.45f:gesture==4?2.22f:1.85f;
                duration=length*Rand(.91f,1.15f);
                variation=Rand(.78f,1.1f);
                // Space starts by three old cycles, including the old gesture itself.
                float old=role==Role.Lorekeeper?2.65f:1.62f;
                wait=IdleFactor*(Rand(4.4f,9.1f)+old*duration/length)-duration;
            }
            if(acting)
            {
                progress+=dt/duration;
                if(progress>=1)acting=false;
            }
        }
        float t=acting?progress:0;
        float show=Ease(0,.19f,t)*(1-Ease(.78f,1,t));
        float wave=Mathf.Sin(t*2*Mathf.PI);
        float breath=Mathf.Sin(clock*(2.1f+.11f*(int)role)+phase);
        pose=Mathf.MoveTowards(pose,aiming?1:0,dt*(aiming?11:6));
        float lift=breath*.009f,lean=0,nod=0,arm=0,hand=0,elbow=0,turn=0;
        float signal=Mathf.Max(cast,show);
        float toss=4*t*(1-t);
        float pull=pose*(1-recoil);
        var white=Color.white;
        switch(role)
        {
            case Role.Bow:
                lean=-.012f*recoil;arm=2*recoil;
                elbow=.023f*recoil;hand=-.011f*recoil;
                break;
            case Role.Victoria:
                lean=.008f*pose-.012f*recoil;
                turn=3*show*wave;
                nod=6*show*Mathf.Sin(t*5);
                arm=1.8f*recoil+show*(14+9*wave);hand=-.008f*recoil;
                elbow=.019f*recoil;
                if(acting)
                {
                    if(gesture==1)
                    {
                        // Scarlet: a spark runs along the strung arrow and blooms on the tip.
                        float f=Ease(.12f,.74f,t);
                        float x=-.135f+.54f*f,y=.48f+.08f*Mathf.Sin(f*Mathf.PI);
                        Part(Item.Light,x,y,.36f,.26f,0,new Color(1,.13f,.05f),show);
                        Star(x,y,.13f+.09f*f,90*f,new Color(1,.76f,.34f),show);
                        Star(x-.055f,y+.049f,.08f,25,white,show);
                        nod=-6*show;arm=3*show;
                    }
                    else
                    {
                        float x=.18f+wave*.13f,y=.52f+.38f*toss;
                        Part(Item.Feather,x,y,.29f,.30f,-28+65*wave,white,show);
                        Star(x-.09f,y-.08f,.11f,t*154,new Color(.58f,.9f,1),show);
                        Star(x+.075f,y+.09f,.065f,-t*135,white,show);
                    }
                }
                break;
            case Role.Crossbow:
                lean=-.019f*recoil;nod=1.3f*recoil;
                arm=2.7f*recoil;hand=-.016f*recoil;
                break;
            case Role.Fire:
                lean=-.021f*pull+.043f*recoil;turn=-5*recoil;
                hand=.077f*recoil-.042f*pull;
                arm=19*pull-12*recoil+23*signal;
                nod=show*(12*toss-6);
                if(acting && gesture==4)
                {
                    // Dragon: a brief ribbon of sparks escapes the muzzle.
                    float f=Ease(.14f,.73f,t);
                    nod=show*(8-14*f);lean+=.018f*wave;
                    Part(Item.Light,.31f,.64f,.44f,.35f,0,new Color(1,.25f,.03f),show);
                    for(int j=0;j<3;j++)
                    {
                        float p=Mathf.Clamp01((t-.09f*j)/.8f);
                        float scale=.17f-.084f*p;
                        Part(Item.Flame,.29f+.27f*p,.61f+.29f*p*p+.021f*j,scale,scale*1.28f,
                            -66+52*p,white,show*Mathf.Sin(Mathf.PI*p));
                    }
                }
                else if(acting)
                {
                    float x=.235f+.055f*wave,y=.53f+toss*.43f*variation;
                    Part(Item.Light,x,y,.54f,.54f,0,new Color(1,.32f,.04f),signal*.66f);
                    Part(Item.Flame,x,y,.232f,.274f+.034f*Mathf.Sin(18*clock),-10*wave,white,signal);
                    Star(x+.125f,y+.07f,.09f,t*190,new Color(1,.87f,.30f),signal);
                    Star(x-.105f,y+.134f,.074f,50,white,signal);
                }
                break;
            case Role.Ice:
                lean=.020f*recoil;turn=3*pull;
                arm=13*pull+23*signal-6*recoil;hand=.045f*recoil;
                nod=-5*show+show*wave*4;
                if(acting && gesture==6)
                {
                    // Hunter: the three shards align, then fold into a single ice tip.
                    float f=show*(1-Ease(.44f,.82f,t));
                    arm-=show*10;nod=show*(4-10*f);
                    Part(Item.Light,.31f,.60f,.38f,.42f,0,new Color(.2f,.71f,1),show);
                    for(int j=-1;j<=1;j++)
                        Part(Item.Frost,.32f-.07f*f*j*j,.61f+j*.17f*f,.118f,.234f,
                            -90+j*35*f,white,show);
                }
                else if(acting)
                {
                    float y=.63f+.123f*signal+.048f*wave;
                    Part(Item.Light,.25f,y,.56f,.48f,0,new Color(.23f,.69f,1),.66f*signal);
                    for(int i=0;i<3;i++)
                    {
                        float a=t*6.28f+i*2.094f+phase;
                        Part(Item.Frost,.25f+.138f*Mathf.Cos(a),y+.112f*Mathf.Sin(a),.15f,.228f,a*57.3f,white,signal);
                    }
                }
                break;
            case Role.Treasurer:
                nod=signal*(14*toss-6);arm=signal*(17+7*wave);
                turn=signal*wave*3;elbow=-.032f*signal;
                if(acting)
                {
                    float x=.18f+.065f*wave,y=.50f+.48f*variation*toss;
                    float spin=.18f+.82f*Mathf.Abs(Mathf.Cos(4*Mathf.PI*t));
                    Star(.19f,.54f,.17f,135*t,new Color(1,.91f,.55f),show*(1-toss));
                    Part(Item.Light,x,y,.42f,.42f,0,new Color(1,.75f,.18f),.69f*signal);
                    Part(Item.Gold,x,y,.228f*spin,.228f,22*wave,white,signal);
                    Star(x+.074f*spin,y+.072f,.105f,t*80,white,signal);
                }
                break;
            case Role.Lorekeeper:
            {
                int form=keeper?keeper.stage:0;
                float slide=Ease(.38f,.69f,t);
                float curl=Mathf.Sin(Mathf.PI*slide);
                float read=Ease(.10f,.32f,t)*(1-Ease(.73f,.97f,t));
                lean=.014f*read;
                nod=(form==2?-3:-9)*read-2*curl;
                arm=(form==2?1.6f:3f)*read+2*curl;
                elbow=.012f*read;
                break;
            }
        }
        // Preserve a coherent silhouette on the shorter figures during large gestures.
        if(rig.Illustrated)
        {
            arm*=.66f;hand*=.80f;nod*=.77f;
            if(marksman){arm-=6f*(1-pose);hand-=.018f*(1-pose);}
        }
        // Transfer weight at the spine; the feet never move. Quieter during aim.
        float quiet=(1-.72f*pose)*(1-.65f*signal);
        float weight=Mathf.Sin(clock*1.58f+phase*1.71f)*quiet;
        lean+=.012f*weight;
        lift+=.006f*quiet*breath;
        turn-=.79f*weight;
        lift+=.014f*signal+.009f*(marksman?pose:pull);
        rig.Joint(1,lean,lift,turn-.68f*breath);
        rig.Joint(2,lean*1.2f-.005f*weight,lift+.005f*breath-.006f*quiet*breath,nod+turn+.79f*weight+1.2f*breath);
        rig.Joint(3,lean+elbow,lift+.01f*show,turn-.37f*arm);
        rig.Joint(4,lean+hand,lift+.036f*signal,arm+turn+1.35f*breath);
        rig.Joint(5,lean-.008f*breath,lift*.5f,2.6f*Mathf.Sin(clock*2.43f+phase)+3*recoil);
        if(keeper)
        {
            if(acting)ReadBook(keeper.stage,t,show);
            else rig.HidePage();
        }
        HideItems();
        cast=Mathf.Max(0,cast-1.55f*dt);
        if(!marksman)recoil=Mathf.Max(0,recoil-6.6f*dt);
    }

    void ReadBook(int form,float t,float show)
    {
        // Local UVs of the binding on the three original cropped Lorekeeper forms.
        // Only the first (closed) form needs a visible open cover.
        float u=form==2?.849f:form==1?.823f:.514f;
        float v=form==2?.847f:form==1?.676f:.635f;
        float w=form==2?.214f:form==1?.217f:.274f;
        float tilt=form==1?10:form==2?-3:-7;
        if(rig.Illustrated)
        {
            u=form==0?.70f:.79f;v=form==0?.55f:.555f;
            w=form==0?.344f:.295f;tilt=-5f;
        }
        Vector3 point=rig.Surface(u,v);
        Vector3 at=(point-rig.Bottom)/rig.Height;
        float page=Ease(.38f,.69f,t);
        float curl=Mathf.Sin(Mathf.PI*page);
        Part(Item.Light,at.x,at.y,w*1.8f,w*1.2f,0,new Color(.71f,.45f,1),(.36f+.20f*curl)*show);
        if(!rig.Illustrated&&form==0)Part(Item.Book,at.x,at.y-.034f,w*1.2f,w*.94f,tilt,Color.white,show);
        if(form==2)
        {
            float rune=Ease(.32f,.53f,t)*(1-Ease(.70f,.88f,t));
            Star(at.x-.037f,at.y+.18f*page,.11f,90*page,new Color(.91f,.72f,1),rune);
            Star(at.x+.052f,at.y+.11f*page,.068f,-90*page,Color.white,rune);
        }
        float fade=show*Ease(.30f,.41f,t)*(1-Ease(.68f,.77f,t));
        if(fade<=0)rig.HidePage();
        else rig.TurnPage(point,w,tilt,page,fade);
    }
}
