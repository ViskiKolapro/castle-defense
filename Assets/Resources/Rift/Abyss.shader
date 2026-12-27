Shader "Rift/Abyss" {
 Properties {
 [PerRendererData] _MainTex ("Sprite",2D)="white"{}
 _Clock ("Elapsed",Float)=0
 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float _Clock;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.pos=UnityObjectToClipPos(p);o.uv=uv*2-1;return o;
 }
 half4 frag(V i):SV_Target {
    float t=_Clock;
    float size=.055+.945*smoothstep(0,.19,t)*(1-smoothstep(2.80,3,t));
    float2 p=i.uv/size;
    float r=length(p);
    float aa=max(.002,fwidth(r));
    float a=atan2(p.y,p.x+.00001);
    float d=r-.699;
    float curve=log(max(.018,d+.06));
    float orbit=a-1.65*t-.52*curve;
    float wave=sin(3*orbit+.45*sin(7*orbit-2*t));
    float spin=sin(8*orbit+22*d+3*t);
    float rim=exp(-abs(d)*37);
    float filament=exp(-abs(d-.026-.017*wave)*116);
    float arc=exp(-abs(d-.065-.029*spin)*96)*(.55+.45*wave);
    float glow=exp(-max(0.,d)*10);
    float3 spectral=lerp(float3(.29,.08,.87),float3(.09,.81,1),.5+.5*wave);
    float3 rgb=spectral*(.33*glow+arc+rim)+float3(.78,.94,1)*(filament+rim*.56);
    float alpha=saturate(glow*.78+rim+filament+arc);
    // Each angular lane has an independent radial phase. Curvature increases inward.
    float lane=(a/6.2831853+.5+.085*curve-.12*t)*38;
    float seed=frac(sin(floor(lane)*45.13)*231.87);
    float rad=.68+.32*(1-frac(t*1.62+seed));
    float speck=1-smoothstep(.38,1,length(float2((frac(lane)-.5)*7,(r-rad)*32)));
    rgb*=1-speck;
    alpha=max(alpha,speck);
    float edge=smoothstep(.691-aa,.691+aa,r);
    return half4(rgb*edge,lerp(1.,alpha,edge)*(1-smoothstep(.92,1.,r))*smoothstep(0,.06,size-.055));
 }
 ENDCG
 }
 }
}
