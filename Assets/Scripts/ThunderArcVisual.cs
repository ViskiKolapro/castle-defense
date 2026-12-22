using UnityEngine;

// A bright white lightning core, wider transparent bloom and tapering branches.
// Endpoints track the visual centers, while damage remains instantaneous.
public sealed class ThunderArcVisual : MonoBehaviour
{
    static int effectSequence;
    Enemy source,target;
    Vector3 a,b;
    LineRenderer core,halo;
    readonly LineRenderer[] branchCore=new LineRenderer[2], branchHalo=new LineRenderer[2];
    Vector3[] points;
    readonly Vector3[][] branches={new Vector3[6],new Vector3[5]};
    float born,delay,life,width,seed,scale;
    bool initialized;
    public void Setup(Enemy from,Enemy to,int stage,bool spirit)
    {
        source=from;target=to;a=ThunderFx.EnemyCenter(from);b=ThunderFx.EnemyCenter(to);
        born=Time.time;delay=stage==1?0f:.055f;life=stage==1?.29f:.23f;
        var sr=to.GetComponent<SpriteRenderer>();
        int layer=sr!=null?sr.sortingLayerID:0;
        int order=sr!=null?Mathf.Max(45,sr.sortingOrder+8):45;
        scale=sr!=null?Mathf.Clamp(sr.bounds.size.y,.4f,1.6f):1f;
        width=(stage==1?.056f:.034f)*scale*(spirit?1.08f:1f);
        seed=(++effectSequence % 10000)*.0317f;
        int n=Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a,b)*7f)+7,10,32);
        points=new Vector3[n];
        halo=ThunderFx.Stroke(transform,"WhiteBloom",layer,order);
        core=ThunderFx.Stroke(transform,"WhiteCore",layer,order+1);
        for(int i=0;i<2;i++){
            branchHalo[i]=ThunderFx.Stroke(transform,"BranchBloom",layer,order);
            branchCore[i]=ThunderFx.Stroke(transform,"BranchCore",layer,order+1);
        }
        initialized=true;SetVisible(delay==0f);
        if(delay==0f)Render(0f);
    }
    void SetVisible(bool on)
    {
        if(core!=null)core.enabled=on;if(halo!=null)halo.enabled=on;
        for(int i=0;i<2;i++){if(branchCore[i]!=null)branchCore[i].enabled=on;if(branchHalo[i]!=null)branchHalo[i].enabled=on;}
    }
    void LateUpdate()
    {
        if(!initialized)return;
        float t=Time.time-born-delay;
        if(t<0f)return;
        if(t>=life){Destroy(gameObject);return;}
        if(source!=null)a=ThunderFx.EnemyCenter(source);
        if(target!=null)b=ThunderFx.EnemyCenter(target);
        SetVisible(true);Render(t);
    }
    float Noise(float k,float time)
    {
        // Perlin noise avoids perturbing Unity's shared combat RNG.
        return Mathf.PerlinNoise(seed+k*1.721f,time*33f+seed*.11f)*2f-1f;
    }
    void Render(float t)
    {
        Vector2 d=(Vector2)(b-a);float length=d.magnitude;
        Vector2 dir=length>.001f?d/length:Vector2.right;
        Vector2 side=new Vector2(-dir.y,dir.x);
        float jagged=Mathf.Min(length*.15f,.20f*scale);
        points[0]=a;points[points.Length-1]=b;
        for(int i=1;i<points.Length-1;i++){
            float u=i/(float)(points.Length-1);
            float n=Noise(i,t)*.65f+Noise(i*.43f,t*.71f)*.35f;
            points[i]=Vector3.Lerp(a,b,u)+(Vector3)(side*n*jagged*Mathf.Sin(Mathf.PI*u));
        }
        float fade=Mathf.Clamp01((life-t)/Mathf.Max(.06f,life*.6f));
        float flicker=.84f+.16f*Mathf.Abs(Mathf.Sin(t*100f+seed));
        float opacity=fade*flicker;
        ThunderFx.Draw(halo,points,width*3.6f,new Color(1,1,1,.32f*opacity),new Color(1,1,1,.20f*opacity));
        ThunderFx.Draw(core,points,width,new Color(1,1,1,opacity),new Color(1,1,1,.9f*opacity));
        for(int k=0;k<2;k++){
            Vector3[] branch=branches[k];
            int at=Mathf.Clamp(Mathf.RoundToInt((points.Length-1)*(k==0?.35f:.67f)),1,points.Length-2);
            Vector3 start=points[at];branch[0]=start;
            float reach=Mathf.Min(length*.20f,.34f*scale)*(k==0?1f:.7f);
            Vector2 aim=(dir*.75f+side*(k==0?1f:-1f)).normalized;
            for(int j=1;j<branch.Length;j++){
                float u=j/(float)(branch.Length-1);
                branch[j]=start+(Vector3)(aim*(u*reach)+side*(Noise(j+10+k*7,t)*.10f*scale*Mathf.Sin(Mathf.PI*u)));
            }
            ThunderFx.Draw(branchHalo[k],branch,width*1.8f,new Color(1,1,1,.22f*opacity),new Color(1,1,1,0));
            ThunderFx.Draw(branchCore[k],branch,width*.60f,new Color(1,1,1,.85f*opacity),new Color(1,1,1,.08f*opacity));
        }
    }
}
