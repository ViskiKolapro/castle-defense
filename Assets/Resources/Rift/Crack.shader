Shader "Rift/Crack" {
 Properties {
  _MainTex ("Deep field",2D)="black"{}
  _Seconds ("Age",Float)=0
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Seconds;
   struct OutData {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   OutData vert(float4 p:POSITION,float2 uv:TEXCOORD0){
       OutData o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;
   }
   float sparkle(float2 p,float t){
       float2 cell=floor(p);
       float seed=frac(sin(dot(cell,float2(41.31,91.73)))*43271.0);
       float2 a=abs(frac(p)-.18-.64*float2(seed,frac(seed*18.14)));
       return step(.73,seed)*(.52+.48*sin(t*5+seed*41))*
          saturate(1-min(a.x*3+a.y*32,a.x*27+a.y*5));
   }
   half4 frag(OutData i):SV_Target{
       float2 uv=i.uv;
       float t=max(0,_Seconds-2);
       float glow=smoothstep(0,.36,t)*(1-smoothstep(2.45,3,t));
       float wall=min(uv.y,1-uv.y);
       float2 st=float2(.04+uv.x*.91+.014*sin(t*1.6+uv.x*5),
                       .487+(uv.y-.5)*.245+.019*sin(uv.x*12+t));
       float3 galaxy=tex2D(_MainTex,st).rgb;
       float sparkleLight=sparkle(uv*float2(56,4)+float2(.18*t,-t*.6),t);
       float3 light=lerp(float3(.46,.14,1),float3(.12,.8,1),.5+.5*sin(uv.x*23+t*3));
       float3 inner=galaxy*1.45+light*(.11+.85*exp(-wall*17))+sparkleLight*float3(.8,.91,1);
       float3 dark=float3(.022,.011,.019)+float3(.18,.076,.023)*exp(-wall*14);
       return half4(lerp(dark,inner,glow),1);
   }
   ENDCG
  }
 }
}
