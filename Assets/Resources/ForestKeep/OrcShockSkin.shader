Shader "CastleDefense/OrcShockSkin"
{
    Properties {
        [PerRendererData] _ShockParams ("Strength and phase",Vector)=(0,0,0,0)
        _MainTex ("Original orc",2D)="white"{}
        [PerRendererData] _OrcTint ("Hit and fade",Color)=(1,1,1,1)
    }
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Pass {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0

            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _KeepLight;
            float4 _KeepView;
            half4 _OrcTint;
            float _KeepStrength, _KeepNight, _KeepTwilight;
            half4 _KeepUnitTint;


            float4 _ShockParams;
            struct InputVertex {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct Interpolator {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float2 world:TEXCOORD1;};
            Interpolator vert(InputVertex v){
                Interpolator o;
                o.clip=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy;
                return o;
            }
            float jitter(float x){
                x=frac(x*.1031);
                x*=x+33.33;
                return frac(x*(x+x))-.5;
            }
            float offsetAt(float y,float seed){
                float n=floor(y);
                return lerp(jitter(n+seed),jitter(n+1.+seed),frac(y));
            }
            half4 frag(Interpolator i):SV_Target{
                half4 c=tex2D(_MainTex,i.uv)*_OrcTint;
                half3 pigment=c.rgb;
                if(_KeepNight>0 || _KeepTwilight>0)c.rgb*=_KeepUnitTint.rgb;
                c.rgb+=tex2D(_KeepLight,(i.world-_KeepView.xy)*_KeepView.zw).rgb*_KeepStrength*(.11+.65*pigment);
                float pixel=clamp(fwidth(i.uv.x),.003,.033);
                UNITY_BRANCH if(_ShockParams.x>0. && c.a>.05){
                    float t=_Time.y*2.7+_ShockParams.y*7.;
                    float sweep=frac(t)*1.45-.22;
                    float s=floor(t*3.)+_ShockParams.y*139.;
                    float2 p=i.uv;
                    float path=.5+.32*offsetAt(p.y*6.,s)+.108*offsetAt(p.y*21.,s+19.);
                    float fork=path+(p.y-.53)*.85+.095*offsetAt(p.y*15.,s+41.);
                    float gap=min(abs(p.x-path),abs(p.x-fork)+max(0.,.53-p.y));
                    float band=1.-smoothstep(.065,.36,abs(p.y-sweep));
                    float core=1.-smoothstep(.003,.006+.86*pixel,gap);
                    float halo=1.-smoothstep(0.,.052+pixel,gap);
                    c.rgb+=_ShockParams.x*(.23+.77*band)*(core*half3(.88,1.12,1.2)+halo*half3(.07,.36,.92));
                }
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
