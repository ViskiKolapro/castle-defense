using UnityEngine;

public sealed class ThunderStatusVisual : MonoBehaviour
{
    static int effectSequence;
    Enemy enemy; SpriteRenderer body, orbLight;
    Transform orbRoot, shellRoot;
    readonly LineRenderer[] shellCore=new LineRenderer[4], shellGlow=new LineRenderer[4];
    readonly Vector3[][] shellPoints={new Vector3[16],new Vector3[16],new Vector3[11],new Vector3[11]};
    float seed;
    bool simple,painted;
    EnemyVisual visual;
    void OnDisable(){
        if(painted&&visual)visual.SetShock(0,seed);
        painted=false;
        Toggle(orbRoot,false);
        Toggle(shellRoot,false);
    }
    static Sprite bolt;
    static Sprite Bolt(){
        if(bolt)return bolt;
        var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<32;y++)for(int x=0;x<32;x++){
            float left=y<14?6f+.39f*y:5f+.53f*(y-14);
            float right=y<18?6f+1.13f*y:19f+.48f*(y-18);
            float edge=Mathf.Min(Mathf.Min(x-left,right-x),Mathf.Min(y-2,29-y));
            Color ink=edge< -1.7f?Color.clear:edge<0?new Color(.05f,.16f,.36f):
                edge<2?new Color(.18f,.67f,1f):new Color(.87f,.99f,1f);
            tex.SetPixel(x,y,ink);
        }
        tex.Apply(false,true);
        bolt=Sprite.Create(tex,new Rect(0,0,32,32),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
        return bolt;
    }
    public static void Ensure(Enemy enemy)
    { if(enemy!=null&&enemy.GetComponent<ThunderStatusVisual>()==null)enemy.gameObject.AddComponent<ThunderStatusVisual>(); }
    void Awake(){enemy=GetComponent<Enemy>();body=GetComponent<SpriteRenderer>();seed=(++effectSequence % 10000)*.031f;}
    void Setup()
    {
        if(body==null)return;
        int layer=body.sortingLayerID;
        orbRoot=new GameObject("ElectroParalysisOrb").transform;orbRoot.SetParent(transform,false);
        shellRoot=new GameObject("ShockElectricShell").transform;shellRoot.SetParent(transform,false);
        orbLight=orbRoot.gameObject.AddComponent<SpriteRenderer>();
        orbLight.sprite=Bolt();
        orbLight.sortingLayerID=layer;orbLight.sortingOrder=55;
        Detail(Time.timeScale>=2.5f);
    }
    void Detail(bool compact)
    {
        simple=compact;
        int layer=body.sortingLayerID,order=Mathf.Max(45,body.sortingOrder+7);
        if(painted||ThunderFx.LineMaterial==null)return;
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
        bool electro=!enemy.IsDead&&(enemy.ElectroRemaining>0f||enemy.ShockMove>0f);
        bool shock=!enemy.IsDead&&enemy.ShockMove>0f;
        if(shock||painted){
            if(!visual)visual=GetComponent<EnemyVisual>();
            bool bound=visual&&visual.SetShock(shock?Mathf.Sqrt(Mathf.Clamp01(enemy.ShockMove/.9f)):0f,seed);
            painted=bound&&shock;
            if(bound)shock=false; 
        }
        if(!electro&&!shock){
            Toggle(orbRoot,false);Toggle(shellRoot,false);
            return;
        }
        if(orbRoot==null)Setup();
        if(orbRoot==null||shellRoot==null)return;
        if(Time.timeScale>0f&&simple!=(Time.timeScale>=2.5f))Detail(!simple);
        if(shock&&!shellCore[0])Detail(simple);
        Toggle(orbRoot,electro);Toggle(shellRoot,shock);
        if(electro)enemy.StatusHud.Icon(orbLight,enemy.StatusHud.Small(Mathf.Clamp(enemy.StatusHud.LegacyWidth*.22f,.16f,.30f)),40);
        if(shock&&shellCore[0])DrawShell(enemy.DisplayBounds,MotionPass.Now);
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
                    float a=t*3.4f+k*Mathf.PI+u*Mathf.PI*.92f;
                    float n=1f+N(i+k*20,t)*.14f;
                    x=Mathf.Cos(a)*rx*n;y=Mathf.Sin(a)*ry*n;
                }else{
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
