Shader "CastleDefense/HeroEyes"
{
    Properties {
        _MainTex ("Hero",2D)="white"{}
        [PerRendererData] _EyeA ("Left",Vector)=(0,0,0,0)
        [PerRendererData] _EyeB ("Right",Vector)=(0,0,0,0)
        [PerRendererData] _Blink ("Closure",Float)=0
        [PerRendererData] _Lid ("Eyelids",Color)=(0,0,0,1)
        [PerRendererData] _OrcTint ("Hit and fade",Color)=(1,1,1,1)
    }
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Pass {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma multi_compile_local _ CD_MINI CD_BOW
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _KeepLight;
            float4 _KeepView;
            half4 _OrcTint;
            float _KeepStrength, _KeepNight, _KeepTwilight;
            half4 _KeepUnitTint;

            struct FigureVertex { float4 vertex:POSITION; float2 texcoord:TEXCOORD0; float2 edge:TEXCOORD1; };
            struct OutV {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float2 world:TEXCOORD1;float2 edge:TEXCOORD2;};
            OutV vert(FigureVertex v){
                OutV o;o.clip=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;
                o.edge=v.edge;

                o.world=mul(unity_ObjectToWorld,v.vertex).xy;return o;
            }
            float4 _EyeA, _EyeB;
            float _Blink;
            half4 _Lid;
            half3 closeEye(half3 ink,float2 pos,float4 eye){
                float2 p=(pos-eye.xy)/max(.01,eye.zw);
                float cover=(1-smoothstep(.56,1.12,dot(p,p)))*step(.1,eye.z);
                float lineY=lerp(-1.25,.28,_Blink)-.24*p.x*p.x;
                float lash=1-smoothstep(.10,.32,abs(p.y-lineY));
                float lid=1-smoothstep(lineY,lineY+.23,p.y);
                float lower=smoothstep(.55,1.,_Blink);
                half3 shade=lerp(_Lid.rgb,half3(.024,.01,.018),lash);
                return lerp(ink,shade,cover*max(lower,lid));
            }
            half4 frag(OutV i):SV_Target{
                #if defined(CD_MINI)
                    float2 dx=ddx(i.uv)*.64,dy=ddy(i.uv)*.64;
                    half4 mid=tex2Dbias(_MainTex,float4(i.uv,0,-.47));
                    half4 a=tex2Dbias(_MainTex,float4(i.uv-dx,0,-.34));
                    half4 b=tex2Dbias(_MainTex,float4(i.uv+dx,0,-.34));
                    half4 d=tex2Dbias(_MainTex,float4(i.uv-dy,0,-.34));
                    half4 e=tex2Dbias(_MainTex,float4(i.uv+dy,0,-.34));
                    half sumA=a.a+b.a+d.a+e.a;
                    half3 avg=(a.rgb*a.a+b.rgb*b.a+d.rgb*d.a+e.rgb*e.a)/max(sumA,.0001h);
                    half3 detail=clamp((mid.rgb-avg)*.37h,-.065h,.065h);
                    half alpha=saturate(lerp(mid.a,sumA*.25h,.14h)*1.145h-.067h);
                    half4 c=half4(saturate(mid.rgb+detail*saturate(sumA)),alpha);
                #else
                    half4 c=tex2D(_MainTex,i.uv);
                #endif
                #if defined(CD_BOW)
                    float footprint=max(.0001,fwidth(i.edge.x));
                    float halfLine=max(i.edge.y,.42*footprint);
                    c.a*=saturate((halfLine-abs(i.edge.x))/footprint+.5);
                #endif
                if(_Blink>0){
                    c.rgb=closeEye(c.rgb,i.edge,_EyeA);
                    c.rgb=closeEye(c.rgb,i.edge,_EyeB);
                }
                c*=_OrcTint;
                half3 pigment=c.rgb;
                if(_KeepNight>0 || _KeepTwilight>0)c.rgb*=_KeepUnitTint.rgb;
                c.rgb+=tex2D(_KeepLight,(i.world-_KeepView.xy)*_KeepView.zw).rgb*_KeepStrength*(.11+.65*pigment);
                c.rgb*=c.a;return c;
            }
            ENDCG
        }
    }
}
