Shader "CastleDefense/RoadIce"
{
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _IceShape("Width Height Strip Seed",Vector)=(3,1,0,0)
  _IceAge("Normalized age",Float)=0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" "DisableBatching"="True" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   Tags {"LightMode"="SRPDefaultUnlit"}
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   float4 _IceShape;
   float _IceAge;
   V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
       V o;o.pos=UnityObjectToClipPos(p);o.uv=uv*2.0-1.0;return o;
   }
   float2 rand2(float2 p){
       float3 t=frac(p.xyx*float3(.1031,.1030,.0973));
       t+=dot(t,t.yzx+33.33);
       return frac((t.xx+t.yz)*t.zy);
   }
   float grain(float2 p){
       float2 cell=floor(p),f=frac(p);
       f=f*f*(3.-2.*f);
       return lerp(lerp(rand2(cell).x,rand2(cell+float2(1,0)).x,f.x),
                   lerp(rand2(cell+float2(0,1)).x,rand2(cell+1.).x,f.x),f.y);
   }
   // Difference of nearest distances creates joined fracture edges between plates.
   float2 plates(float2 p){
       float2 cell=floor(p),f=frac(p);
       float first=9.,second=9.,tint=0.;
       [unroll] for(int y=-1;y<=1;y++){
           [unroll] for(int x=-1;x<=1;x++){
               float2 d=float2(x,y);
               float2 h=rand2(cell+d);
               float2 delta=d+.14+.72*h-f;
               float dist=dot(delta,delta);
               if(dist<first){second=first;first=dist;tint=h.x;}
               else second=min(second,dist);
           }
       }
       return float2(sqrt(second)-sqrt(first),tint);
   }
   float4 frag(V i):SV_Target {
       float2 q=i.uv;
       float strip=_IceShape.z;
       float edge=lerp(length(q),max(abs(q.x),abs(q.y)),strip);
       clip(1.-edge);
       float2 p=q*float2(_IceShape.x*.5,_IceShape.y*1.087);
       float seed=_IceShape.w;
       float n=grain(p*6.+seed),fine=grain(p*29.-seed);
       float2 warp=(float2(n,grain(p*7.-seed))-.5)*.084+(fine-.5)*.026;
       float2 v=p+warp;
       float2 cells=plates(v*2.75+seed);
       float t=saturate(_IceAge);
       float wave=lerp(edge,abs(q.x)*.81+abs(q.y)*.19,strip);
       float front=1.24*(1.-pow(saturate(1.-t*3.4),2.))-.12;
       float advance=front-wave+.11*(n-.5)+.043*(fine-.5);
       float frozen=smoothstep(-.12,.1,advance);
       float pulse=1.-smoothstep(.015,.15,abs(advance));
       float wet=1.-smoothstep(.72,1.,t+.09*(n-.5));
       float mask=1.-smoothstep(.84+.09*fine,1.,edge);
       // Long primary splits radiate from the impact; short branches follow the plates.
       float a=atan2(v.y,v.x+.0001);
       float ray=abs(sin(5.*a+1.3*sin(a*3.+seed)+seed))*max(.035,length(v))*.17;
       float gap=min(ray,cells.x*.165);
       float aa=clamp(fwidth(gap)*.62,.003,.021);
       float vein=1.-smoothstep(.002,.006+aa,gap);
       float halo=1.-smoothstep(0.,.055,gap);
       float shine=pow(saturate(1.-abs(dot(p,float2(.27,.46))+.85-2.7*t)*5.),3.);
       float crystal=saturate(.45*cells.y+.28*n+.18*fine+.24*shine);
       float3 rgb=lerp(float3(.045,.26,.46),float3(.40,.84,.97),crystal);
       rgb+=halo*float3(.03,.19,.28)+pulse*float3(.19,.35,.37);
       rgb=lerp(rgb,float3(.84,.99,1.),vein*(.77+.23*shine));
       float alpha=mask*wet*saturate(frozen*(.31+.23*crystal+.24*halo+.39*vein)+.19*pulse);
       return float4(saturate(rgb),alpha);
   }
   ENDCG
  }
 }
}
