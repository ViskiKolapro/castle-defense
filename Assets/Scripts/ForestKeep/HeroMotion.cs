using UnityEngine;
using Item=HeroItems.Item;

internal sealed class HeroMotion
{
    enum Role { Bow, Victoria, Crossbow, Fire, Ice, Treasurer, Lorekeeper, General }
    readonly Role role;
    readonly Hero hero;
    readonly HeroRig rig;
    readonly SpriteRenderer source;
    readonly SpriteRenderer[] items=new SpriteRenderer[8];
    readonly System.Random dice;
    readonly float phase;
    float clock,wait,progress,duration,cast,recoil,pose,variation;
    const float IdleFactor=6f;
    const float KickDuration=.31f;
    float kickAge=KickDuration;
    bool acting;
    readonly bool marksman;
    readonly SupportHero keeper;
    int count,used;
    int previousGesture;
    IceMageCombat ice;
    SupportHero support;

    static bool Final(int equipped,int end)=>end>0 && equipped==end;
    int Gesture()
    {
        if(hero.IsBeast)return hero.Pack.Stage==2?15:0;
        if(hero.IsShadeCaster)return hero.ShadeCaster.Stage==2?9:0;
        if(hero.IsNecro)return hero.Necro.Stage==1?10:0;
        if(hero.IsVoid)return hero.VoidUnit.Stage>0?10+hero.VoidUnit.Stage:0;
        if(hero.IsStorm)return hero.Storm.Stage>=2?11+hero.Storm.Stage:0;
        switch(role)
        {
            case Role.Bow:
            case Role.Crossbow:return 0;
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
                if(!support.owned2)return 0;
                int end=2;
                return Final(support.stage,end)?(role==Role.Treasurer?7:8):0;
            default:return 0;
        }
    }
    public HeroMotion(Hero actor,SpriteRenderer art)
    {
        hero=actor;source=art;
        role=actor.IsBeast||actor.IsShadeCaster||actor.IsNecro||actor.IsVoid||actor.IsStorm||actor.IsIceMage?Role.Ice:actor.IsFireMage?Role.Fire:actor.IsCrossbowman?Role.Crossbow:
            actor.heroName=="Victoria"?Role.Victoria:actor.heroName=="Treasurer"?Role.Treasurer:
            actor.heroName=="Lorekeeper"?Role.Lorekeeper:
            string.Equals(actor.heroName?.Trim(),"Bow Master",System.StringComparison.OrdinalIgnoreCase)?Role.Bow:Role.General;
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
    bool BaseStorm=>hero.IsStorm&&hero.Storm&&hero.Storm.Stage==0;
    bool BaseFire=>role==Role.Fire && hero.fireActiveEvolution==0;
    public void Shoot()
    {
        acting=false;
        if(BaseFire||BaseStorm)kickAge=0;
        else if(!marksman)recoil=1;
        else if(kickAge>=KickDuration)kickAge=0;
    }

    public void Cast(int style=0){if(style==0||!hero.IsVoid)cast=1;acting=false;wait=6;}
    public void Preview()
    {
        var g=GameStateManager.Instance;
        if(!hero.isPurchased||!hero.isInstalled||!g||g.currentState!=GameStateManager.GameState.Menu)return;
        wait=0;acting=false;
    }
    void Part(Item item,float x,float y,float width,float height,float angle,Color color,float opacity)
    {
        if(count>=items.Length)return;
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
    void FalconVisit(float t)
    {
        if(count>=items.Length)return;
        float arrival=1-Ease(.02f,.33f,t),departure=Ease(.70f,.99f,t);
        float air=arrival+departure;
        float dip=(1-air)*Mathf.Pow(Mathf.Sin(2*Mathf.PI*Mathf.InverseLerp(.33f,.70f,t)),2);
        int cel=t<.33f?(int)(t*24)%8:t<.70f?2:(int)((t-.70f)*26)%8;
        var bird=items[count++];
        bird.sprite=BeastArt.Hawk(cel);
        bird.enabled=true;
        bird.sortingLayerID=source.sortingLayerID;
        bird.sortingOrder=source.sortingOrder+2;
        bird.color=new Color(1,1,1,source.color.a*Ease(0,.09f,t)*(1-Ease(.9f,1,t)));
        float h=rig.Height;
        Vector3 palm=rig.Surface(.885f,.51f);
        Vector3 path=new Vector3(-.26f*arrival+.35f*departure,.068f+.37f*air-.014f*dip,0);
        bird.transform.SetLocalPositionAndRotation(palm+h*path,Quaternion.Euler(0,0,-12*arrival+16*departure-12*dip));
        bird.transform.localScale=Vector3.one*(.32f*h);
    }
    void Star(float x,float y,float size,float angle,Color color,float opacity)
        =>Part(Item.Spark,x,y,size,size,angle,color,opacity);
    bool bound;
    internal bool HasTowerArt => bound && rig.Mount && rig.Illustrated;
    internal Vector3 Palm(Vector2 uv)=>bound&&rig.Mount?rig.Mount.TransformPoint(rig.Surface(uv.x,uv.y)):hero.firePoint.position;
    public void Tick(bool aiming)
    {
        bound=rig.Sync();if(!bound){count=0;HideItems();return;}
        var game=GameStateManager.Instance;
        bool menu=game&&game.currentState==GameStateManager.GameState.Menu;
        var voidHero=hero.IsVoid?hero.VoidUnit:null;
        float hole=voidHero?voidHero.HoleAge:-1, crack=voidHero?voidHero.FractureAge:-1;
        bool channel=hole>=0||crack>=0;
        int gesture=menu&&!channel&&hero.isInstalled&&hero.isPurchased ? Gesture() : 0;
        if(menu)cast=0;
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
        if(marksman||BaseFire||BaseStorm)
        {
            kickAge=Mathf.Min(KickDuration,kickAge+dt);
            recoil=Ease(0,.078f,kickAge)*(1-Ease(.078f,KickDuration,kickAge));
        }
        if(gesture!=0)
        {
            if(!acting && (wait-=dt)<=0)
            {
                acting=true;progress=0;
                float length=gesture==15?2.9f:role==Role.Lorekeeper?3.45f:gesture==4?2.22f:1.85f;
                duration=length*Rand(.91f,1.15f);
                variation=Rand(.78f,1.1f);
                float old=role==Role.Lorekeeper?2.65f:1.62f;
                wait=IdleFactor*(Rand(4.4f,9.1f)+old*duration/length)-duration;
            }
            if(acting)
            {
                float last=progress;
                progress+=dt/duration;
                float cue=gesture==8?.415f:gesture==15?.07f:gesture==7?.115f:.19f;
                if(last<cue&&progress>=cue)KeepAudio.Play("idle"+gesture);
                if(gesture==7&&last<.89f&&progress>=.89f)KeepAudio.Play("catchCoin");
                if(progress>=1)acting=false;
            }
        }
        float t=acting?progress:0;
        float show=Ease(0,.19f,t)*(1-Ease(.78f,1,t));
        float wave=Mathf.Sin(t*2*Mathf.PI);
        float rhythm=clock*(1.64f+.11f*(int)role+.18f*Mathf.Sin(phase))+phase;
        float breath=Mathf.Sin(rhythm);
        if(BaseStorm){
            pose=Mathf.MoveTowards(pose,aiming?1:0,dt*(aiming?9f:6f));
            float charge=Mathf.Sin(Mathf.PI*cast);
            float brace=pose*(1f-recoil);
            float driftX=.002f*Mathf.Sin(.74f*rhythm)-.008f*brace+.014f*recoil;
            float driftY=.004f*breath+.005f*brace+.009f*charge;
            rig.Joint(0,0,0,0);
            rig.Joint(1,driftX,driftY,0);
            rig.Joint(4,driftX+.01f*recoil,driftY+.006f*brace+.014f*charge,0);
            HideItems();
            cast=Mathf.Max(0,cast-1.55f*dt);
            return;
        }
        float lag=Mathf.Sin(rhythm-.65f);
        pose=Mathf.MoveTowards(pose,aiming?1:0,dt*(aiming?11:6));
        const float idleGain=1f/3f;
        float lift=idleGain*breath*.009f,lean=0,nod=0,arm=0,hand=0,elbow=0,turn=0;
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
                if(BaseFire){
                    float wind=pose*(1-Ease(0,.09f,kickAge)+Ease(.24f,KickDuration,kickAge));
                    lean=-.012f*wind+.027f*recoil;
                    turn=-1.3f*recoil;
                    hand=.032f*recoil-.014f*wind;
                    elbow=hand*.8f;
                    arm=4f*wind-2.2f*recoil+14f*signal;
                    break;
                }
                lean=-.021f*pull+.043f*recoil;turn=-5*recoil;
                hand=.077f*recoil-.042f*pull;
                arm=19*pull-12*recoil+23*signal;
                nod=show*(12*toss-6);
                if(acting && gesture==4)
                {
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
                if(hero.IsBeast||hero.IsNecro||hero.IsVoid||hero.IsShadeCaster||hero.IsStorm){
                    float pulse=Mathf.Sin(cast*Mathf.PI);
                    float raise=Mathf.Max(pulse,show);
                    if(hero.IsNecro){arm=raise*8;hand=-.012f*raise;lift+=.039f*raise;turn=4*raise;elbow=-.036f*raise;}
                    if(hero.IsVoid){arm=raise*16+wave*7*show;hand=.056f*raise;turn=-7*raise;elbow=.05f*raise;nod=-9*raise;}
                    if(hero.IsStorm){
                        arm=5*pull+7*pulse-3*recoil;
                        hand=.012f*pull+.012f*pulse-.015f*recoil;
                        lean=.013f*recoil-.009f*pull;
                        nod=-2*pulse;turn=1.5f*pull;
                    }
                    if(hero.IsShadeCaster){arm=raise*17;lean=.032f*raise;nod=-10*raise;hand=.09f*raise;elbow=-.074f*raise;}
                    if(acting){
                        switch(gesture){
                            case 9: turn-=show*wave*8;hand+=show*.064f*wave;break;
                            case 10: nod+=show*wave*10;arm+=show*(12-8*wave);break;
                            case 11: lift+=show*.041f;arm+=show*wave*16;break;
                            case 12: turn+=show*wave*11;elbow-=show*.087f;break;
                            case 13: arm+=show*17;hand+=show*.04f*wave;break;
                            case 15:
                                arm=show*3;turn=-show*1.8f;
                                nod=-show*(4+2*Mathf.Cos(t*12.56637f));hand=.009f*show;
                                break;
                            case 14: elbow-=.065f*show;turn+=8*wave*show;break;
                        }
                    }
                    if(acting&&gesture!=15){
                        Color hue=gesture==9?new Color(1,.09f,.21f):gesture==10?new Color(.1f,1,.52f):gesture==11?Color.cyan:gesture==12?new Color(.63f,.24f,1):gesture==13?new Color(.3f,.63f,1):Color.magenta;
                        for(int j=0;j<3;j++){
                            float a=t*6.28f+j*2.094f;
                            float x=gesture==10?.28f:.17f+Mathf.Cos(a)*.21f;
                            float y=gesture==9?.4f+t*.57f:gesture==10?.5f+.18f*j+.08f*wave:.58f+.19f*Mathf.Sin(a*(gesture==12?2:1));
                            Star(x,y,.105f+.04f*wave,a*57,hue,show);
                            Part(Item.Light,x,y,.24f,.24f,0,hue,.6f*show);
                        }
                    }
                }
                else if(acting && gesture==6)
                {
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
        if(rig.Illustrated)
        {
            arm*=.66f;hand*=.80f;nod*=.77f;
            if(marksman){arm-=6f*(1-pose);hand-=.018f*(1-pose);}
        }
        float quiet=idleGain*(1-.82f*pose)*(1-.77f*signal)*(1-.55f*recoil);
        float cycle=clock*(1.49f+.15f*Mathf.Cos(phase))+phase;
        float shift=Mathf.Sin(cycle)*quiet;
        float bend=(.5f-.5f*Mathf.Cos(2*cycle))*quiet;
        float chest=quiet*breath;
        float reachIdle=quiet*Mathf.Sin(rhythm-.92f);
        float shoulder=quiet*lag;
        float hipX=.034f*shift;
        float hipY=-.026f*bend+.010f*chest;
        float baseFloat=hero.IsVoid?.028f*chest:0f;
        rig.Joint(0,0,baseFloat,0);
        rig.Joint(6,hipX,hipY+baseFloat,2.5f*shift);
        rig.Joint(7,.018f*shift-.024f*bend,.52f*hipY+.007f*shift+baseFloat,3.8f*bend-2*shift);
        rig.Joint(8,.018f*shift+.024f*bend,.52f*hipY-.007f*shift+baseFloat,-3.8f*bend-2*shift);
        lean+=hipX+.011f*quiet*Mathf.Sin(cycle-.48f);
        lift+=baseFloat+hipY+.011f*chest+.014f*signal+.009f*(marksman?pose:pull);
        turn-=2.8f*shift+idleGain*.68f*breath;
        float carry=marksman?6.3f:8.2f;
        if(role==Role.Crossbow)carry=4.8f;
        if(keeper)carry=4.2f;
        arm+=carry*reachIdle;
        hand+=.023f*shoulder;
        elbow-=.024f*reachIdle;
        float raised=Mathf.Max(show,Mathf.Sin(Mathf.PI*cast));
        if(role==Role.Crossbow && hero.crossbowActiveEvolution==3 && !menu)
        {
            ChargedAim(shift,chest);
            HideItems();
            cast=Mathf.Max(0,cast-1.55f*dt);
            return;
        }
        bool baseCrossbow=role==Role.Crossbow && hero.crossbowActiveEvolution==0;
        if(((role==Role.Bow && hero.activeEvolution==0)||baseCrossbow) && rig.Illustrated)
        {
            float draw=pose*(1f-Ease(0f,.045f,kickAge)*(1f-Ease(.21f,KickDuration,kickAge)));
            float settle=Ease(.09f,.19f,kickAge)*(1f-Ease(.19f,KickDuration,kickAge));
            float dx=.022f*shift-.025f*draw+.033f*recoil-.007f*settle;
            float dy=.020f*chest+.019f*draw-.014f*recoil+.004f*settle;
            if(baseCrossbow)
            {
                dx=.018f*shift+.012f*draw-.038f*recoil+.006f*settle;
                dy=.015f*chest+.012f*draw+.009f*recoil-.003f*settle;
            }
            rig.Joint(6,dx,dy,0);
            rig.Joint(7,.48f*dx,.5f*dy,1.8f*recoil);
            rig.Joint(8,.48f*dx,.5f*dy,-1.8f*recoil);
            for(int joint=1;joint<=5;joint++)rig.Joint(joint,dx,dy,0);
            HideItems();
            cast=Mathf.Max(0,cast-1.55f*dt);
            return;
        }
        if(marksman && rig.Illustrated)
        {
            float kick=role==Role.Bow?.014f:.017f;
            float sx=.015f*shift+.005f*pose-kick*recoil+.007f*show*wave;
            float sy=.015f*chest+.006f*pose+.005f*recoil+.010f*show;
            for(int j=1;j<=6;j++)rig.Joint(j,sx,sy,0);
            rig.Joint(7,sx*.5f,sy*.5f,1.1f*recoil);
            rig.Joint(8,sx*.5f,sy*.5f,-1.1f*recoil);
            HideItems();
            cast=Mathf.Max(0,cast-1.55f*dt);
            return;
        }
        rig.Joint(1,lean,lift,turn);
        rig.Joint(2,lean-.0063f*turn,lift,nod+.87f*turn);
        rig.Joint(3,lean+elbow-.004f*turn,lift-.019f*shoulder+.01f*show+(hero.IsShadeCaster?.088f*signal:0),turn-.49f*arm);
        rig.Joint(4,lean+hand-.004f*turn,lift+.026f*reachIdle+(hero.IsNecro?.094f:.055f)*raised,arm+turn);
        rig.Joint(5,hipX-.028f*quiet*Mathf.Sin(rhythm-1.24f),baseFloat+hipY+.008f*shoulder,4.8f*reachIdle+3*recoil);
        if(acting&&gesture==15)FalconVisit(t);
        if(voidHero)VoidPose(hole,crack,lean,lift,turn,nod,raised,show,hand,elbow);
        if(keeper)
        {
            if(acting)ReadBook(keeper.stage,t,show);
            else rig.HidePage();
        }
        HideItems();
        cast=Mathf.Max(0,cast-1.55f*dt);
        if(!marksman&&!BaseFire)recoil=Mathf.Max(0,recoil-6.6f*dt);
    }

    void ChargedAim(float shift,float chest)
    {
        bool active=hero.ThunderOverloaded;
        float u=active ? 1f-cast : 1f;
        float brace=Ease(0,.33f,u)*(1-Ease(.33f,.64f,u));
        float drive=Ease(.33f,.64f,u)*(1-Ease(.64f,1,u));
        float dx=.017f*shift-.052f*brace+.043f*drive-.031f*recoil;
        float dy=.013f*chest-.039f*brace+.034f*drive+.008f*recoil;
        for(int j=1;j<=5;j++)rig.Joint(j,dx,dy,0);
        rig.Joint(6,dx*.74f,dy*.83f,0);
        rig.Joint(7,dx*.38f-.012f*brace,dy*.39f,3f*brace);
        rig.Joint(8,dx*.38f+.012f*brace,dy*.39f,-3f*brace);
        if(!active || rig.Height<=0)return;
        float sweep=Ease(.12f,.66f,u);
        Vector3 rail=(rig.Surface(Mathf.Lerp(.51f,.84f,sweep),.61f)-rig.Bottom)/rig.Height;
        float pulse=.5f+.5f*Mathf.Sin(clock*5f);
        Color blue=new Color(.18f,.74f,1f);
        float radius=.14f+.12f*drive+.05f*recoil;
        Part(Item.Light,rail.x,rail.y,radius,radius,0,blue,.32f+.16f*pulse+.4f*drive);
        Star(rail.x,rail.y,.058f+.074f*drive+.028f*recoil,90*sweep+clock*24,Color.white,.52f+.45f*drive);
        if(u<.66f)
        {
            float gather=Ease(.03f,.62f,u);
            for(int j=0;j<3;j++){
                float angle=2.0944f*j+gather*1.65f;
                float d=.19f*(1-gather);
                Star(rail.x+Mathf.Cos(angle)*d,rail.y+Mathf.Sin(angle)*d,.047f,angle*Mathf.Rad2Deg,blue,Mathf.Sin(gather*Mathf.PI));
            }
        }
    }

    void VoidPose(float hole,float crack,float lean,float lift,float turn,float nod,float raised,float show,float hand,float elbow)
    {
        float gather=Ease(0,.34f,hole)*(1-Ease(.34f,.82f,hole));
        float send=Ease(.3f,.85f,hole)*(1-Ease(2.42f,3,hole));
        float draw=Ease(0,.65f,crack)*(1-Ease(4.42f,5,crack));
        float split=Ease(.61f,2,crack)*(1-Ease(4.21f,4.84f,crack));
        float close=Ease(4.18f,4.61f,crack)*(1-Ease(4.61f,5,crack));
        float accent=Mathf.Max(gather,Mathf.Max(send,draw));
        float push=.026f*send-.012f*gather;
        float rise=.018f*draw+.008f*close;
        float tilt=turn-3*send+2*gather+2.4f*split;
        float x=lean+push,y=lift+rise;
        float orbY=y+.033f*raised+.036f*gather+.017f*send+.054f*draw-.014f*close;
        float orbX=x+.037f*send-.012f*gather+.009f*raised;
        float spread=.033f*split+.012f*send-.011f*gather;
        rig.Joint(1,x,y,tilt);
        rig.Joint(2,x-.0063f*tilt,y,nod*.6f+tilt*.87f-3*split+3*gather);
        rig.Joint(9,orbX,orbY,tilt*.55f);
        rig.Joint(3,orbX-spread+elbow*.23f,orbY-.008f*split,-5*send-6*split+3*gather);
        rig.Joint(4,orbX+spread+hand*.24f,orbY+.007f*split,5*send+7*split-4*gather);
        if(accent<=0)return;
        Vector2 focus=rig.Focus;
        var p=(rig.Surface(focus.x,focus.y)-rig.Bottom)/rig.Height;
        if(hole>=0){
            float a=Mathf.Max(gather,send);
            Color hue=new Color(.37f,.82f,1);
            Part(Item.Light,p.x,p.y,.36f,.29f,0,hue,.43f*a);
            for(int i=0;i<3;i++){
                float f=Mathf.Repeat(hole*1.24f+i/3f,1);
                float phi=i*2.0944f+hole*4.1f;
                float rad=.225f-.161f*f;
                Star(p.x+Mathf.Cos(phi)*rad,p.y+Mathf.Sin(phi)*rad*.65f,.069f,phi*57.3f,hue,a*Mathf.Sin(f*Mathf.PI));
            }
        }
        if(crack>=0){
            Color violet=new Color(.88f,.49f,1);
            float span=.042f+.155f*split;
            for(int i=-1;i<=1;i+=2){
                float px=p.x+i*span,py=p.y+i*.046f*split;
                Part(Item.Light,px,py,.065f,.19f+split*.22f,-14,violet,.85f*draw);
                Star(px,py,.074f+.045f*close,crack*71*i,Color.white,draw);
            }
        }
    }

    void ReadBook(int form,float t,float show)
    {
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
