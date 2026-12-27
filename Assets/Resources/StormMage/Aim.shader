Shader "StormMage/Target"
{
 Properties { _MainTex ("UI",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Overlay" "RenderType"="Transparent" }
 Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Area;
 float _Box;
 struct OutData{ float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 OutData vert(float4 p:POSITION,float2 uv:TEXCOORD0){OutData o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;}
 half4 frag(OutData i):SV_Target{
 float2 d=abs(i.uv-_Area.xy)/max(_Area.zw,.00001);
 float r=lerp(length(d),max(d.x,d.y),_Box);
 return half4(.008,.016,.043,.69*smoothstep(.98,1.02,r));
 }
 ENDCG
 }
 }
}
