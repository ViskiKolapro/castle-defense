Shader "Umbra/Hands" {
Properties {
 [PerRendererData] _MainTex ("Sprite",2D)="white"{}
 _Lift ("Depth", Float)=0
 _Hands ("Layer", Float)=0
}
SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float _Lift,_Hands;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0){V o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;}
 float bone(float2 p,float2 a,float2 b,float w,float endW){
    float2 v=b-a;
    float u=saturate(dot(p-a,v)/max(dot(v,v),.00001));
    return length(p-a-v*u)-lerp(w,endW,u);
 }
 half4 frag(V i):SV_Target{
    float2 p=i.uv*2-1;
    float t=_Lift;
    float3 red=float3(1,.046,.17);
    if(_Hands<.5){
        float r=length(p);
        float a=atan2(p.y,p.x+.0001);
        float d=r-.75-.036*sin(a*9+8*t);
        float glow=exp(-abs(d)*22);
        float sparks=pow(saturate(.5+.5*sin(16*a+32*r+t*12)),5);
        return half4(float3(.035,.004,.038)+red*(glow+.34*sparks*exp(-abs(d)*7)),(1-smoothstep(.8,.98,r))*smoothstep(0,.13,t));
    }
    float grip=sin(3.14159*t);
    float side=sign(p.x);
    p=float2(abs(p.x),i.uv.y);
    float2 wrist=float2(.48-.12*t,.1+.39*grip+.035*side);
    float2 palm=wrist+float2(-.055,.075);
    float d=bone(p,float2(.55,.04),wrist,.112,.053);
    d=min(d,bone(p,wrist,palm,.06,.098));
    [unroll] for(int j=0;j<4;j++){
        float f=j-1.5;
        float2 basePos=palm+float2(f*.045,.025);
        float2 joint=basePos+float2(.042*f-.045,.14-.026*abs(f));
        float2 nail=joint+float2(-.088-.05*t,-.018-.065*t);
        d=min(d,min(bone(p,basePos,joint,.023,.017),bone(p,joint,nail,.017,.001)));
    }
    d=min(d,bone(p,palm,palm+float2(-.164,.026),.048,.011));
    float hot=exp(-abs(d)*84);
    return half4(float3(.035,.006,.045)+red*hot,(1-smoothstep(-.003,.023,d))*smoothstep(.05,.14,p.y)*smoothstep(0,.16,grip));
 }
 ENDCG
 }
}
}
