using UnityEngine;

// Two independent persistent effects. No delayed Destroy/fire-and-forget arcs:
// the visual visibility follows the real Enemy timers every frame.
public sealed class ThunderStatusVisual : MonoBehaviour
{
    static int effectSequence;
    Enemy enemy; SpriteRenderer body, orbLight;
    Transform orbRoot, shellRoot;
    readonly LineRenderer[] orbCore=new LineRenderer[3], orbGlow=new LineRenderer[3];
    readonly LineRenderer[] shellCore=new LineRenderer[4], shellGlow=new LineRenderer[4];
    readonly Vector3[][] orbPoints={new Vector3[14],new Vector3[14],new Vector3[11]};
    readonly Vector3[][] shellPoints={new Vector3[16],new Vector3[16],new Vector3[11],new Vector3[11]};
    float seed;
    bool simple;
    System.Action<Vector3,float> orbDraw;
    public static void Ensure(Enemy enemy)
    { if(enemy!=null&&enemy.GetComponent<ThunderStatusVisual>()==null)enemy.gameObject.AddComponent<ThunderStatusVisual>(); }
    void Awake(){enemy=GetComponent<Enemy>();body=GetComponent<SpriteRenderer>();seed=(++effectSequence % 10000)*.031f;orbDraw=DrawOrb;}
    void Setup()
    {
        if(body==null||ThunderFx.LineMaterial==null)return;
        int layer=body.sortingLayerID;
        orbRoot=new GameObject("ElectroParalysisOrb").transform;orbRoot.SetParent(transform,false);
        shellRoot=new GameObject("ShockElectricShell").transform;shellRoot.SetParent(transform,false);
        var light=new GameObject("OrbSoftCore");light.transform.SetParent(orbRoot,false);
        orbLight=light.AddComponent<SpriteRenderer>();orbLight.sprite=ThunderFx.Orb;orbLight.sharedMaterial=body.sharedMaterial;
        orbLight.sortingLayerID=layer;orbLight.sortingOrder=55;
        Detail(Time.timeScale>=2.5f);
    }
    void Detail(bool compact)
    {
        simple=compact;
        int layer=body.sortingLayerID,order=Mathf.Max(45,body.sortingOrder+7);
        // At 3x retain the white orb and two perimeter arcs at full frame rate.
        for(int i=0;i<3;i++)
        {
            SetLine(ref orbCore[i],!simple||i==0,orbRoot,"OrbLightning",layer,57);
            SetLine(ref orbGlow[i],!simple,orbRoot,"OrbGlow",layer,56);
        }
        for(int i=0;i<4;i++)
        {
            SetLine(ref shellCore[i],!simple||i<2,shellRoot,"ShellLightning",layer,order+1);
            SetLine(ref shellGlow[i],!simple,shellRoot,"ShellGlow",layer,order);
        }
    }
    static void SetLine(ref LineRenderer line,bool show,Transform parent,string id,int layer,int order)
    {
        if(show&&!line)line=ThunderFx.Stroke(parent,id,layer,order);
        if(line)line.enabled=show;
    }
    static void Toggle(Transform root,bool show)
    {
        if(root&&root.gameObject.activeSelf!=show)root.gameObject.SetActive(show);
    }
    float N(float i,float t)=>Mathf.PerlinNoise(seed+i*1.171f,t*24f+seed*.1f)*2f-1f;
    void LateUpdate()
    {
        if(enemy==null||body==null)return;
        bool electro=!enemy.IsDead&&enemy.ElectroRemaining>0f;
        bool shock=!enemy.IsDead&&enemy.ShockMove>0f;
        if(!electro&&!shock){
            Toggle(orbRoot,false);Toggle(shellRoot,false);
            return;
        }
        if(orbRoot==null)Setup();
        if(orbRoot==null||shellRoot==null)return;
        if(Time.timeScale>0f&&simple!=(Time.timeScale>=2.5f))Detail(!simple);
        Toggle(orbRoot,electro);Toggle(shellRoot,shock);
        if(electro){
            // The line renderers use world-space points, so the HUD renders
            // the animated orb at its assigned anchor after all status updates.
            float oldR=Mathf.Max(.045f,Mathf.Min(body.bounds.size.x,body.bounds.size.y)*.22f);
            enemy.StatusHud.Custom(orbRoot,enemy.StatusHud.Small(oldR*3f),40,orbDraw);
        }
        if(shock)DrawShell(enemy.DisplayBounds,MotionPass.Now);
    }
    void DrawOrb(Vector3 center,float size)
    {
        float r=size/3f;
        float t=MotionPass.Now;
        orbLight.transform.position=center;
        var s=orbLight.transform.parent.lossyScale;
        orbLight.transform.localScale=new Vector3(r*3f/Mathf.Max(.001f,Mathf.Abs(s.x)),r*3f/Mathf.Max(.001f,Mathf.Abs(s.y)),1f);
        orbLight.color=new Color(.92f,.98f,1f,.65f+.18f*Mathf.Sin(t*18f));
        for(int k=0;k<(simple?1:3);k++){
            var pts=orbPoints[k];
            float rot=k*Mathf.PI*.33f+t*.8f;
            float co=Mathf.Cos(rot),si=Mathf.Sin(rot);
            for(int i=0;i<pts.Length;i++){
                float u=i/(float)(pts.Length-1);
                float angle=u*Mathf.PI*2f+t*(k==1?-6f:5f)+k*1.7f;
                float jag=1f+N(i+k*20,t)*.23f;
                float x=Mathf.Cos(angle)*r*jag,y=Mathf.Sin(angle)*r*jag*(k==0?1f:k==1?.45f:.65f);
                pts[i]=center+new Vector3(x*co-y*si,x*si+y*co,0);
            }
            float w=r*.16f;
            if(!simple)ThunderFx.Draw(orbGlow[k],pts,w*2.9f,new Color(.75f,.93f,1f,.23f),new Color(.75f,.93f,1f,.15f));
            ThunderFx.Draw(orbCore[k],pts,w,new Color(1,1,1,.94f),new Color(1,1,1,.72f));
        }
    }
    void DrawShell(Bounds b,float t)
    {
        float rx=Mathf.Max(.035f,b.extents.x*.95f),ry=Mathf.Max(.055f,b.extents.y*.98f);
        float strength=Mathf.Sqrt(Mathf.Clamp01(enemy.ShockMove/.9f));
        float w=Mathf.Max(.01f,Mathf.Min(rx,ry)*.075f)*(.65f+.35f*strength);
        for(int k=0;k<(simple?2:4);k++){
            var pts=shellPoints[k];
            for(int i=0;i<pts.Length;i++){
                float u=i/(float)(pts.Length-1);
                float x,y;
                if(k<2){
                    // Two moving, broken perimeter arcs form the electric shell.
                    float a=t*3.4f+k*Mathf.PI+u*Mathf.PI*.92f;
                    float n=1f+N(i+k*20,t)*.14f;
                    x=Mathf.Cos(a)*rx*n;y=Mathf.Sin(a)*ry*n;
                }else{
                    // Current travels through the body, not just next to it.
                    float y0=(u*2f-1f)*ry*.86f;
                    float centerline=Mathf.Sin(t*4f+k*1.8f+u*5f)*rx*.44f;
                    x=centerline+N(i+k*20,t)*rx*.24f;
                    y=y0;
                }
                pts[i]=b.center+new Vector3(x,y,0f);
            }
            float alpha=(.55f+.35f*strength)*(.85f+.15f*Mathf.Sin(t*26f+k));
            if(!simple)ThunderFx.Draw(shellGlow[k],pts,w*3.1f,new Color(.65f,.87f,1f,.21f*alpha),new Color(.65f,.87f,1f,.10f*alpha));
            ThunderFx.Draw(shellCore[k],pts,w,new Color(1,1,1,alpha),new Color(.9f,.97f,1f,.78f*alpha));
        }
    }
}
