Shader "Hidden/CastleDefense/TowerFilter"
{
    Properties { _MainTex ("Source",2D)="white"{} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Crop, _StepUV, _MainTex_TexelSize;
            float _Profile;
            // The back is on the left of the original drawings. Each branch
            // has separate standing and drawn poses. Preserve the forward bow,
            // shooting arm, crown and planted boots. Feather in sprite space.
            float mantle(float2 p,half3 rgb)
            {
                if(_Profile<1.5)return 1;
                float y=p.y;
                float blue=step(3.5,_Profile);
                float aim=step(0.5,fmod(_Profile,2.0));
                float heel=lerp(.25,.137,aim);
                float cape=lerp(.212,.238,blue);
                float back=lerp(heel,cape,smoothstep(.05,.39,y));
                back+=.075*smoothstep(.34,.57,y);
                back-=.111*smoothstep(.53,.71,y);
                back+=.136*smoothstep(.71,.985,y);
                float cloth=lerp(rgb.r-max(rgb.g,rgb.b),rgb.b-rgb.r,blue);
                float dye=smoothstep(.006,.16,cloth);
                // A lighter touch for pale hair and dark, neutral armour.
                back+=.045*dye-.048*(1-dye);
                back-=.085*(1-smoothstep(.08,.28,y));
                float keep=smoothstep(back-.026,back+.020,p.x);
                float fringe=(1-smoothstep(.24,.42,p.x))*smoothstep(.18,.36,y);
                return keep*(1-.48*fringe*dye);
            }
            half4 frag(v2f_img i):SV_Target
            {
                float2 pad=.501*abs(_MainTex_TexelSize.xy);
                float2 center=_Crop.xy+i.uv*_Crop.zw;
                float2 stepUV=_StepUV.xy*_Crop.zw;
                half4 sum=0;
                // Integrate colour with coverage before mip generation, including
                // source textures imported with Point or no mip levels.
                [unroll] for(int j=0;j<4;j++)
                [unroll] for(int k=0;k<4;k++)
                {
                    float2 uv=center+(float2(k,j)-1.5)*.25*stepUV;
                    uv=clamp(uv,_Crop.xy+pad,_Crop.xy+_Crop.zw-pad);
                    half4 c=tex2Dlod(_MainTex,float4(uv,0,0));
                    sum+=half4(c.rgb*c.a,c.a);
                }
                sum*=.0625h;
                half3 pigment=sum.rgb/max(.001h,sum.a);
                half mask=mantle(i.uv,pigment);
                // Suppress isolated translucent sparks on the clothing, not
                // the outline of the city archer or the weapon in front.
                if(_Profile>.5)
                {
                    half fade=(1-smoothstep(.15,.78,sum.a))*(1-smoothstep(.48,.73,i.uv.x));
                    mask*=1-fade*(_Profile > 1.5 ? .56 : .22);
                }
                return sum*mask;
            }
            ENDCG
        }
    }
}
