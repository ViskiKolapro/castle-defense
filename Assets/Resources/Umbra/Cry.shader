Shader "Umbra/Cry" {
Properties {
 [PerRendererData] _MainTex ("Sprite",2D)="white"{}
 _Age ("Time", Float)=0
}
SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True"}
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float _Age;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0){V o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;}
 half4 frag(V i):SV_Target{
    float x=i.uv.x,y=i.uv.y-.5;
    float w=(.075+.45*x)/1.14;
    w+=x*(.013*sin(30*x-10*_Age+sign(y))+.009*sin(47*x+6*_Age));
    float k=abs(y)/w;
    float front=length(float2(x+.14,y*.5));
    float rip=sin(37*y+_Age*5+sin(51*x-_Age*12))*.005;
    float d=abs(frac((front+rip)*3.65-_Age*2.0)-.5);
    float edge=exp(-40*abs(1-k));
    float lineGlow=exp(-29*d);
    float mist=exp(-8*d)*(.58+.32*sin(13*x+45*y-_Age*7));
    float3 rgb=lerp(float3(.18,.009,.095),float3(1,.04,.21),saturate(.22+mist+edge+lineGlow));
    rgb+=float3(.83,.46,.52)*lineGlow;
    float opacity=(.09+.35*mist+.68*lineGlow+.28*edge)*(1-smoothstep(.91,1,k));
    opacity*=smoothstep(0,.13,_Age)*(1-smoothstep(4.72,5,_Age))*(1-smoothstep(.965,1,x));
    return half4(rgb,saturate(opacity));
 }
 ENDCG
 }
}
}
