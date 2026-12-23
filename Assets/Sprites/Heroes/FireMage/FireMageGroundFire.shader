Shader "CastleDefense/LivingGroundFire"
{
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  [HideInInspector] _RendererColor("Renderer color",Color)=(1,1,1,1)
  _Mode("Mode",Float)=0
  _Shape("Shape",Float)=0
  _Size("World dimensions",Vector)=(1,1,0,0)
  _Timing("Start, sweep, duration, now",Vector)=(0,0,3,0)
  _Range("Local X start and span",Vector)=(0,1,0,0)
  _Seed("Seed",Float)=0
  _Strength("Strength",Float)=1
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" "DisableBatching"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   float _Mode,_Shape,_Seed,_Strength;
   float4 _Size,_Timing,_Range,_RendererColor;
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_RendererColor;return o;}
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float noise(float2 p){
    float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float fbm(float2 p){
    float n=noise(p)*.55; p=p*2.03+17.1;
    n+=noise(p)*.28;p=p*2.01+13.4;
    n+=noise(p)*.12;p=p*2.02+5.7;return n+noise(p)*.05;
   }
   // Nearest-cell edge approximation; makes glowing, branching fissures.
   float crack(float2 p){
    float2 ip=floor(p),fp=frac(p);float a=10,b=10;
    [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++){
     float2 k=float2(x,y); float2 h=float2(hash(ip+k),hash(ip+k+43.2));
     float2 d=k+h-fp;float q=dot(d,d);
     if(q<a){b=a;a=q;}else if(q<b)b=q;
    }
    return sqrt(b)-sqrt(a);
   }
   fixed4 frag(v2f i):SV_Target
   {
    float2 uv=i.uv; float t=max(0,_Timing.w-_Timing.x)+9.1; float2 world=uv*_Size.xy;
    if(_Mode>1.5){
     float2 p=(uv-.5)*2;float r=length(p);
     if(_Mode<2.5){
      float a=1-smoothstep(.10,1,r);float core=1-smoothstep(.05,.42,r);
      return fixed4(1,lerp(.39,1,core),lerp(.06,.76,core),a*a*i.color.a);
     }
     float a=(1-smoothstep(.12,1,r))*(.42+.58*fbm(p*3+_Seed+t*.45));
     return fixed4(.22,.17,.15,a*a*i.color.a);
    }
    float ignition=_Timing.x+_Timing.y*saturate(_Range.x+uv.x*_Range.y);
    float age=_Timing.w-ignition;
    float remaining=_Timing.z-age;
    float appear=.36+.64*smoothstep(0,.075,age);
    float fade=smoothstep(0,.44,remaining);
    float life=appear*fade;
    if(age<0||remaining<=0) return 0;
    float2 q=world+float2(_Seed,0);
    if(_Mode<.5){
     float2 p=uv*2-1;
     float edge=_Shape>.5?length(p):max(abs(p.x),abs(p.y));
     float rough=fbm(q*5.3+37);
     float mask=_Shape>.5?1-smoothstep(.83,1.01,edge+(rough-.47)*.16):1-smoothstep(.975,1.018,edge+(rough-.47)*.035);
     float grain=fbm(q*22);
     float cells=crack(q*4.1+(rough-.5)*.8);
     float fissure=1-smoothstep(.016,.074,cells);
     float glow=fissure*(.55+.45*noise(q*2.9+float2(t*1.5,0)))*fade;
     float3 charred=lerp(float3(.045,.018,.012),float3(.24,.085,.028),saturate(grain*1.25));
     float3 col=lerp(charred,float3(1,.25,.015),glow);
     col=lerp(col,float3(1,.77,.22),glow*glow*.72);
     return fixed4(col,mask*appear*(.75+.22*fade)*smoothstep(0,.12,remaining));
    }
    // Continuous, advecting multi-scale flame field; no repeated fire sprites.
    // Break the ruler-straight bright baseline into small irregular flame
    // roots. The fire is still anchored in world space, not to moving actors.
    float baseWarp=.018+.115*fbm(float2(q.x*2.75,_Seed*.19));
    float groundY=(uv.y-baseWarp)/max(.01,1-baseWarp);
    float y=saturate(groundY);
    float speed=t*3.15;
    float drift=(fbm(float2(q.x*2.4,y*3.5-speed*.60))-.5)*(.22+.46*y);
    float xn=q.x+drift;
    float n=fbm(float2(xn*4.1,y*3.5-speed)+_Seed*.11);
    float fine=fbm(float2(xn*9.6,y*6.1-speed*1.38)+_Seed*.31);
    float plume=fbm(float2(xn*2.15,-speed*.30+_Seed));
    float height=.29+.57*plume+.28*n;
    float irregular=height-y+(n-.48)*.38+(fine-.5)*.15;
    float flame=smoothstep(-.085,.11,irregular);
    float openings=fbm(float2(q.x*2.25,_Seed*.13+t*.55));
    float gaps=smoothstep(.16,.64,n+(.42-y)*.29);
    gaps=max(gaps,.37*smoothstep(.27,.72,openings)*(1-smoothstep(.10,.48,y)));
    gaps*=lerp(.50,1,smoothstep(.20,.65,openings+n*.17));
    float bottom=smoothstep(-.012,.11,groundY);
    float sides=smoothstep(0,.045,uv.x)*smoothstep(0,.045,1-uv.x);
    float alpha=flame*gaps*bottom*sides*(1-smoothstep(.83,1,y))*life*_Strength;
    float heat=saturate((1-y)*.68+n*.58-fine*.15+(openings-.5)*.12);
    float3 color=lerp(float3(.67,.025,.003),float3(1,.24,.009),smoothstep(.12,.57,heat));
    color=lerp(color,float3(1,.69,.075),smoothstep(.47,.79,heat));
    color=lerp(color,float3(1,.96,.72),smoothstep(.76,1,heat));
    // Fleeting hotter veins inside the moving tongues.
    color=lerp(color,float3(1,.90,.40),smoothstep(.58,.78,fine)*smoothstep(.36,.85,heat)*.35);
    return fixed4(color,saturate(alpha));
   }
   ENDCG
  }
 }
 Fallback Off
}
