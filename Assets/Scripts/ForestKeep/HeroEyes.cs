using UnityEngine;

internal sealed class HeroEyes
{
    static readonly int Blink=Shader.PropertyToID("_Blink");
    static readonly int A=Shader.PropertyToID("_EyeA"),B=Shader.PropertyToID("_EyeB"),Lid=Shader.PropertyToID("_Lid");
    System.Random rng;
    float next,last,offset;
    bool enabled;
    static float preview=-100;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()=>preview=-100;
#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Castle Defense/Preview Blinking")]
    static void Preview(){
        if(!Application.isPlaying){
            UnityEditor.EditorUtility.DisplayDialog("Castle Defense","Нажми Play в боевой сцене и повтори команду.","ОК");
            return;
        }
        preview=Time.unscaledTime+.25f;
    }
#endif
    public void Bind(Hero h,string name,MaterialPropertyBlock props){
        if(rng==null)rng=new System.Random(unchecked(System.Environment.TickCount+h.installedSlot*7919));
        offset=.043f*(Mathf.Abs(h.installedSlot)%12);
        next=Time.unscaledTime+30+50*(float)rng.NextDouble();
        last=-1;
        Vector4 a=Vector4.zero,b=Vector4.zero;
        void Eyes(float x,float y,float u=0,float v=0,float w=4,float r=4){
            a=new Vector4(x,y,w,r);
            if(u>0)b=new Vector4(u,v,w*.77f,r*.93f);
        }
        if(TowerMiniature.Enabled){
            if(h.IsVoid&&h.VoidUnit)name="Void"+h.VoidUnit.Stage;
            if(h.IsShadeCaster&&h.ShadeCaster)name="Shade"+h.ShadeCaster.Stage;
            if(h.IsNecro&&h.Necro)name="Necro"+h.Necro.Stage;
            if(h.IsBeast&&h.Pack)name="Beast"+h.Pack.Stage;
            if(h.IsStorm&&h.Storm)name="Storm"+h.Storm.Stage;
        }
        bool dark=false;
        switch(name){
            case "Bow0":Eyes(58,39,69,39);break;
            case "Bow1":Eyes(59,44,71,44);break;
            case "Bow2":Eyes(59,44,71,44);break;
            case "Vic0":Eyes(56,39,69,39,4.6f,5);break;
            case "Vic1":Eyes(48,39,62,39,4.6f,5);break;
            case "Vic2":Eyes(55,46,68,46,4.6f,5);break;
            case "Vic3":Eyes(43,38,57,38,4.6f,5);break;
            case "Vic4":Eyes(54,47,68,47,4.6f,5);break;
            case "Cross0":Eyes(56,41,64,41,3,3.5f);break;
            case "Cross1":Eyes(57,40,67,40,3,3.5f);break;
            case "Cross2":Eyes(57,42,66,42,3,3.5f);break;
            case "Cross3":Eyes(52,37,62,36,3.4f,3);break;
            case "Cross4":Eyes(57,43,67,44,4,3);dark=true;break;
            case "Fire0":Eyes(53,41,65,41);break;
            case "Fire1":Eyes(67,47,77,46);break;
            case "Fire2":Eyes(63,46,73,46);break;
            case "Fire3":Eyes(69,41,79,40,4,3);break;
            case "Fire4":Eyes(70,43,0,0,4,3);break;
            case "Ice0":Eyes(54,46,68,46);break;
            case "Ice1":Eyes(66,42,77,42);break;
            case "Ice2":Eyes(61,43,73,42,4,3);break;
            case "Ice3":Eyes(56,41,68,39);break;
            case "Ice4":Eyes(62,44,73,43,4,3);dark=true;break;
            case "Gold0":Eyes(52,32,68,30,4,3);break;
            case "Gold1":Eyes(59,37,72,36,4,3);break;
            case "Gold2":Eyes(61,39,76,37,4,3);break;
            case "Lore0":Eyes(62,37,73,36,4,3);break;
            case "Lore1":Eyes(65,39,76,38,4,3);break;
            case "Lore2":Eyes(66,37,77,37,4,3);break;
            case "Void0":Eyes(72,33,85,33,5,3);dark=true;break;
            case "Void1":Eyes(67,33,80,33,5,3);dark=true;break;
            case "Void2":Eyes(66,42,77,42,4,3);dark=true;break;
            case "Shade0":case "Shade1":Eyes(80,30,0,0,5,3);dark=true;break;
            case "Shade2":Eyes(80,39,0,0,4,3);dark=true;break;
            case "Necro0":Eyes(68,34,79,34,5,3);dark=true;break;
            case "Necro1":Eyes(72,42,81,42,4,3);dark=true;break;
            case "Beast0":Eyes(68,31,78,31);break;
            case "Beast1":Eyes(70,31,80,31);break;
            case "Beast2":Eyes(73,33,83,33);break;
            case "Storm0":Eyes(57,39,68,39,4,3.5f);break;
            case "Storm1":Eyes(57,40,66,40,4,3.5f);break;
            case "Storm2":Eyes(61,41,70,41,4,3.5f);break;
            case "Storm3":Eyes(58,44,68,44,4,3.5f);break;
        }
        enabled=a.z>0;
        props.SetVector(A,a);props.SetVector(B,b);
        props.SetColor(Lid,dark?new Color32(28,20,39,255):new Color32(246,184,139,255));
    }
    public bool Tick(MaterialPropertyBlock props){
        float now=Time.unscaledTime,t=now-next;
        if(t>=.15f)next=now+30+50*(float)rng.NextDouble();
        float q=now-preview-offset;
        float phase=t/.15f;
        if(q>=0&&q<4)phase=q<1.3f?q/.15f:q<2.6f?(q-1.3f)/.48f:(q-2.6f)/.15f;
        float amount=enabled&&phase>0&&phase<1?Mathf.SmoothStep(0,1,Mathf.Min(phase/.34f,(1-phase)/.45f)):0;
        if(last==amount)return false;
        last=amount;props.SetFloat(Blink,last);return true;
    }
}
