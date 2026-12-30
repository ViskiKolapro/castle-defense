Shader "CastleDefense/MimicInk" {
 Properties { _Landscape ("Landscape",Color)=(1,1,1,1) }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Pass {
   Cull Off ZWrite Off ZTest LEqual
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   fixed4 _Landscape;
   struct vertexData { float4 pos:POSITION; fixed4 tint:COLOR; };
   struct interpolated { float4 pos:SV_POSITION; fixed4 tint:COLOR; };
   interpolated vert(vertexData v){
    interpolated o;
    o.pos=UnityObjectToClipPos(v.pos);
    o.tint=v.tint;
    #ifndef UNITY_COLORSPACE_GAMMA
    o.tint.rgb=GammaToLinearSpace(o.tint.rgb);
    #endif
    return o;
   }
   fixed4 frag(interpolated i):SV_Target { return i.tint*_Landscape; }
   ENDCG
  }
 }
}
