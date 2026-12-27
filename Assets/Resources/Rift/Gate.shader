Shader "Rift/Gate" {
 Properties { [PerRendererData] _MainTex ("Sprite",2D)="white"{} _Clock("Clock",Float)=0 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Clock;
 struct OutData {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 OutData vert(float4 p:POSITION,float2 uv:TEXCOORD0){OutData o;o.p=UnityObjectToClipPos(p);o.uv=uv;return o;}

 float _Phase,_Aspect;
 half4 frag(OutData i):SV_Target {
 float2 uv=i.uv;
 
 float2 p=2*uv-1;float r=length(p);float angle=atan2(p.y,p.x);
 float spiral=sin(5*angle-7*_Clock+r*17+sin(angle*3+_Clock));
 float thread=abs(r-.82-.043*spiral);
 float hot=exp(-thread*43)+.6*exp(-abs(r-.93)*95);
 float ring=pow(saturate(.5+.5*spiral),4)*r;
 float3 col=float3(.023,.005,.085)+float3(.2,.04,.48)*(ring+.3)+float3(.32,1,1)*hot;
 return half4(col,(1-smoothstep(.94,1,r))*(.83+.17*saturate(hot)));

 }
 ENDCG
 }
 }
}
