Shader "CastleWorld/KeepCelestial"
{
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _Sky, _Transit;
 struct v2f {float4 pos:SV_POSITION; float2 q:TEXCOORD0;};
 v2f vert(float4 v:POSITION) {
   v2f o; o.pos=UnityObjectToClipPos(v); o.q=v.xy*7.1; return o;
 }
 float crater(float2 p,float2 c,float r){
   float d=distance(p,c)/r;
   return (1-smoothstep(.67,1.,d))-.5*(1-smoothstep(0.,.18,abs(d-1.)));
 }
 half4 frag(v2f i):SV_Target {
   float2 p=i.q;
   float r=length(p);
   float edge=max(.007,fwidth(r));
   float mask=1-smoothstep(1-edge,1+edge,r);
   float bloom=exp(-max(0.,r-1)*1.88)*(1-smoothstep(2.65,3.48,r));
   float3 col,halo;
   float alpha;
   if(_Sky.x>.5){
     float3 n=float3(p,sqrt(saturate(1-dot(p,p))));
     float lit=smoothstep(-.055,.055,dot(n,float3(sin(_Sky.y),0,-cos(_Sky.y))));
     float pits=crater(p,float2(-.38,.31),.235)+crater(p,float2(.28,-.37),.18)
         +crater(p,float2(.48,-.08),.078)+crater(p,float2(-.24,-.6),.105)
         +crater(p,float2(.02,.52),.1)+crater(p,float2(-.56,-.24),.125);
     float textureLight=.87+.13*n.z-.15*pits+.021*sin(23*p.x+sin(21*p.y))*sin(15*p.y+3*p.x);
     halo=lerp(float3(.55,.76,1),float3(1,.083,.018),_Sky.z);
     col=lerp(float3(.09,.15,.265),float3(.995,.965,.84),lit);
     col=lerp(col,lerp(float3(.63,.032,.025),float3(1,.42,.14),saturate(r*r+.14*p.y)),_Sky.z)*textureLight;
     alpha=bloom*(.09+.29*(.5-.5*cos(_Sky.y))+.42*_Sky.z);
   } else {
     float a=atan2(p.y,p.x+.00001);
     float rays=.5+.25*cos(13*a+_Transit.w*.22)+.14*cos(31*a)+.11*sin(49*a);
     halo=lerp(float3(1,.73,.28),float3(1,.945,.68),_Transit.y);
     col=lerp(float3(1,.76,.29),float3(1,1,.86),saturate(.37+_Transit.z-.38*r*r));
     float d=length(p-float2(_Transit.x*2.25,0));
     float occ=1-smoothstep(.936-edge,.936+edge,d);
     col=lerp(col,float3(.042,.054,.103),occ);
     alpha=saturate(bloom*(.64+.34*rays)+.23*rays*bloom*_Transit.y);
   }
   col=lerp(halo,col,mask);
   #ifndef UNITY_COLORSPACE_GAMMA
   col=GammaToLinearSpace(col);
   #endif
   return half4(col,lerp(alpha,1.,mask)*_Sky.w);
 }
 ENDCG
 }
 }
}
