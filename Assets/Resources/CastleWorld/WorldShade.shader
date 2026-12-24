Shader "CastleDefense/WorldShade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite",2D)="white"{}
        [HideInInspector] _Color ("Tint",Color)=(1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer color",Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip",Vector)=(1,1,1,1)
        [PerRendererData] _AlphaTex ("External alpha",2D)="white"{}
        [PerRendererData] _EnableExternalAlpha ("External alpha",Float)=0
        _Blur ("Penumbra", Float)=1
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SpriteVert
            #pragma fragment Shade
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            float _Blur;
            half4 Shade(v2f i):SV_Target
            {
                float2 uv=i.texcoord;
                float2 u=ddx(uv)*_Blur;
                float2 v=ddy(uv)*_Blur;
                half a=SampleSpriteTexture(uv).a;
                if(_Blur>0)
                {
                    a=a*.36h+.16h*(SampleSpriteTexture(uv+u).a+SampleSpriteTexture(uv-u).a+
                        SampleSpriteTexture(uv+v).a+SampleSpriteTexture(uv-v).a);
                }
                return half4(.015h,.011h,.022h,a*i.color.a);
            }
            ENDCG
        }
    }
}
