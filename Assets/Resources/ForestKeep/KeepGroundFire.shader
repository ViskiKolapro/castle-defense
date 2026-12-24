Shader "CastleDefense/KeepGroundFire"
{
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  [HideInInspector] _RendererColor("Renderer color",Color)=(1,1,1,1)
  [PerRendererData] _KeepWall("Wall X, Y and inverse height",Vector)=(0,0,0,0)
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
   struct v2f { float4 vertex:SV_POSITION; float2 scenePos:TEXCOORD1; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   float _Mode,_Shape,_Seed,_Strength;
   float4 _KeepWall,_Size,_Timing,_Range,_RendererColor;
   float4 _KeepSealRect,_KeepSealTime;
   float sealCoverage(float2 xy){
    float elapsed=(_Timing.w-_KeepSealTime.x)*_KeepSealTime.y;
    float2 p=abs((xy-_KeepSealRect.xy)*_KeepSealRect.zw);
    float dist=lerp(length(p),max(p.x,p.y),_KeepSealTime.z);
    return _KeepSealTime.w*(1-smoothstep(.87,1,elapsed))*(1-smoothstep(1,1.09,dist));
   }
   v2f vert(appdata v){v2f o;o.scenePos=mul(unity_ObjectToWorld,v.vertex).xy;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_RendererColor;return o;}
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
    if(_KeepWall.w>0){
     float depth=saturate((i.scenePos.y-_KeepWall.z)*_KeepWall.w);
     float clearance=i.scenePos.x-lerp(_KeepWall.x,_KeepWall.y,depth);
     clip(clearance);
     float feather=.035;
     if(_Shape<.5 && _Mode<1.5)
      feather=.09+.28*noise(float2(i.scenePos.y*6.1,21.6));
     i.color.a*=smoothstep(0,feather,clearance);
    }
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
    float seal=sealCoverage(i.scenePos);
    if(_Mode>.5 && seal>=1)return 0;
    float border=1;
    float pockets=0;
    if(_Shape<.5){
     // Distances in world units keep the margin narrow on very long roads.
     float dy=i.scenePos.y-_Range.z;
     float dx=min(uv.x,1-uv.x)*_Size.x;
     float edgeDistance=min(dx,min(dy,_Range.w-dy));
     float ragged=noise(i.scenePos*float2(3.7,5.2)+11.4);
     float scallop=noise(i.scenePos*float2(1.45,2.9)-7.6);
     float inset=.085*ragged+.14*scallop;
     border=smoothstep(inset*.22,inset+.085,edgeDistance);
     if(border<=0)return 0;
     pockets=.64*scallop+.36*ragged;
    }
    if(_Mode<.5){
     float2 p=uv*2-1;
     float edge=_Shape>.5?length(p):max(abs(p.x),abs(p.y));
     float rough=fbm(q*5.3+37);
     float mask=_Shape>.5?1-smoothstep(.83,1.01,edge+(rough-.47)*.16):border*(.54+.46*smoothstep(.19,.72,pockets));
     float grain=fbm(q*22);
     float cells=crack(q*4.1+(rough-.5)*.8);
     float fissure=1-smoothstep(.016,.074,cells);
     float glow=fissure*(.55+.45*noise(q*2.9+float2(t*1.5,0)))*fade;
     float3 charred=lerp(float3(.045,.018,.012),float3(.24,.085,.028),saturate(grain*1.25));
     float3 col=lerp(charred,float3(1,.25,.015),glow);
     col=lerp(col,float3(1,.77,.22),glow*glow*.72);
     // Keep hot earth visible under the seal when foreground tongues recede.
     float heatPatch=seal;
     if(_Shape<.5)heatPatch=max(heatPatch,smoothstep(.25,.78,pockets));
     col+=float3(.64,.145,.014)*heatPatch*smoothstep(.29,.78,rough+.14*sin(t*4+world.x*3.2))*fade;
     return fixed4(col,i.color.a*mask*appear*(.75+.22*fade)*smoothstep(0,.12,remaining));
    }
    // Continuous, advecting multi-scale flame field; no repeated fire sprites.
    // Break the ruler-straight bright baseline into small irregular flame
    // roots. The fire is still anchored in world space, not to moving actors.
    float bank=noise(float2(q.x*1.72+t*.135,_Seed*.19));
    float rootWave=fbm(float2(q.x*2.75,_Seed*.19));
    float baseWarp=_Shape>.5?.018+.115*rootWave:.014+.30*bank*bank+.17*rootWave;
    float fuel=_Shape>.5?1:smoothstep(.21,.67,bank*.46+pockets*.54);
    float groundY=(uv.y-baseWarp)/max(.01,1-baseWarp);
    float y=saturate(groundY);
    float speed=t*3.15;
    float drift=(fbm(float2(q.x*2.4,y*3.5-speed*.60))-.5)*(.22+.46*y);
    float xn=q.x+drift;
    float n=fbm(float2(xn*4.1,y*3.5-speed)+_Seed*.11);
    float fine=fbm(float2(xn*9.6,y*6.1-speed*1.38)+_Seed*.31);
    float plume=fbm(float2(xn*2.15,-speed*.30+_Seed));
    float height=.29+.57*plume+.28*n;
    if(_Shape<.5)height*=.46+.76*fuel;
    float irregular=height-y+(n-.48)*.38+(fine-.5)*.15;
    float flame=smoothstep(-.085,.11,irregular);
    float openings=fbm(float2(q.x*2.25,_Seed*.13+t*.55));
    float gaps=smoothstep(.16,.64,n+(.42-y)*.29);
    gaps=max(gaps,.37*smoothstep(.27,.72,openings)*(1-smoothstep(.10,.48,y)));
    gaps*=lerp(.50,1,smoothstep(.20,.65,openings+n*.17));
    if(_Shape<.5){
     // Interrupt the white-hot line between plumes. Use independent phase per bank.
     float tongue=smoothstep(.26,.63,openings*.48+n*.28+fuel*.24);
     gaps*=lerp(.06,1,tongue)*(.35+.65*fuel);
    }
    float bottom=smoothstep(-.012,_Shape>.5?.11:.21,groundY);
    float sides=smoothstep(0,.045,uv.x)*smoothstep(0,.045,1-uv.x);
    float alpha=flame*gaps*bottom*sides*(1-smoothstep(.83,1,y))*life*_Strength;
    alpha*=border*(1-seal);
    float heat=saturate((1-y)*.68+n*.58-fine*.15+(openings-.5)*.12);
    if(_Shape<.5)heat*=.69+.21*fuel+.14*openings;
    float3 color=lerp(float3(.67,.025,.003),float3(1,.24,.009),smoothstep(.12,.57,heat));
    color=lerp(color,float3(1,.69,.075),smoothstep(.47,.79,heat));
    color=lerp(color,float3(1,.96,.72),smoothstep(.76,1,heat));
    // Fleeting hotter veins inside the moving tongues.
    color=lerp(color,float3(1,.90,.40),smoothstep(.58,.78,fine)*smoothstep(.36,.85,heat)*.35);
    return fixed4(color,i.color.a*saturate(alpha));
   }
   ENDCG
  }
 }
 Fallback Off
}
