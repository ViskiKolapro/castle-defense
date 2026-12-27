Shader "StormMage/Field" {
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
 float arc(float2 p,float t){
    float a=p.x*17+t;
    float y=.5+.24*sin(a*.51)+.08*sin(a*1.9+t)+.031*sin(a*7)+.009*sin(a*19);
    float dist=abs(p.y-y);
    return .65*exp(-dist*77)+.35*exp(-dist*255);
 }
 half4 frag(OutData i):SV_Target {
    float2 p=i.uv;float t=_Clock*2.2;
    float2 d=min(p,1-p);
    float edge=min(d.x,d.y);
    float glow=exp(-edge*26);
    float sparks=arc(p,t)+arc(1-p,t*1.25)+arc(p.yx,t*.75);
    float grid=.5+.5*cos(p.y*48+t)*sin(p.x*37-t);
    return half4(lerp(float3(.18,.12,.63),float3(.72,.97,1),saturate(glow+sparks)),saturate(.19+.06*grid+.45*glow+sparks)*smoothstep(0,.018,edge));
 }
 ENDCG
 }
 }
}
