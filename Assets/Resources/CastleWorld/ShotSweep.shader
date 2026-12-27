Shader "CastleWorld/ShotSweep"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct OutData {float4 pos:SV_POSITION; half4 tint:COLOR;};
            OutData vert(float4 pos:POSITION,half4 tint:COLOR)
            {
                OutData o; o.pos=UnityObjectToClipPos(pos); o.tint=tint;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.tint.rgb=GammaToLinearSpace(o.tint.rgb);
                #endif
                return o;
            }
            half4 frag(OutData i):SV_Target {return i.tint;}
            ENDCG
        }
    }
}
