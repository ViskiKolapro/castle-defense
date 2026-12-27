Shader "CastleDefense/WorldSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite",2D)="white"{}
        [HideInInspector] _Color ("Tint",Color)=(1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer color",Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip",Vector)=(1,1,1,1)
        [PerRendererData] _AlphaTex ("External alpha",2D)="white"{}
        [PerRendererData] _EnableExternalAlpha ("External alpha",Float)=0
        [PerRendererData] _CDKind ("Surface", Float)=0
        [PerRendererData] _KeepWall ("Fire edge",Vector)=(0,0,0,0)
        [PerRendererData] _KeepBend ("Wind, root and axis",Vector)=(0,0,0,0)
        [PerRendererData] _KeepTree ("Tree atlas rectangle",Vector)=(0,0,0,0)
        _CDLight ("Light field",2D)="black"{}
        _CDView ("World area",Vector)=(0,0,1,1)
        _CDStrength ("Light gain",Float)=1
        _CDSun ("Relief",Float)=1
        _SkyDirection ("Key light direction",Float)=1
        _CDTime ("Scaled time",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True"}
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex WorldVert
            #pragma fragment WorldFrag
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            sampler2D _CDLight;
            float4 _KeepWall;
            float4 _CDView, _CDTower, _CDRoad, _KeepBend, _KeepTree;
            float4 _MainTex_TexelSize;
            float _CDKind, _CDTime, _CDSun, _CDStrength, _SkyDirection;
            float _KeepNight, _KeepTwilight;
            half4 _KeepNightTint, _KeepUnitTint;
            float4 _SoulHeat; float _SoulClock;
            struct WorldPixel {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float2 xy:TEXCOORD1;
                half4 tint:COLOR;
            };
            WorldPixel WorldVert(appdata_t v)
            {
                WorldPixel o;
                v.vertex=UnityFlipSprite(v.vertex.xyz,_Flip);
                float4 world=mul(unity_ObjectToWorld,v.vertex);
                o.uv=v.texcoord.xy;
                if(_KeepTree.z>0)
                {
                    float extra=((v.texcoord.x-_KeepTree.x)/max(_KeepTree.z,.00001)-.5)*.32;
                    world.xy+=extra*_KeepBend.zw;
                    o.uv.x+=extra*_KeepTree.z;
                }
                o.pos=mul(UNITY_MATRIX_VP,world);
                o.xy=world.xy;
                o.tint=v.color*_Color*_RendererColor;
                return o;
            }
            half heightAt(half4 c) {return c.a*(.57h+dot(c.rgb,half3(.095h,.265h,.07h)));}
            half4 WorldFrag(WorldPixel i):SV_Target
            {
                float2 sampleUV=i.uv;
                // Refract painted terrain only, without copying the camera or distorting UI.
                if(_SoulHeat.z>0 && _CDKind>.5 && _CDKind<1.5){
                    float2 q=(i.xy-_SoulHeat.xy)/max(_SoulHeat.zw,float2(.001,.001));
                    float phase=6.2831853*(q.x*3.65-_SoulClock*2);
                    float w=.075+.45*q.x;
                    float mask=(1-smoothstep(.70,1.,abs(q.y)/max(.001,w)))*smoothstep(0,.12,q.x)*(1-smoothstep(.88,1,q.x));
                    float a=sin(q.y*71+phase+sin(q.x*38+_SoulClock*4));
                    float b=sin(q.x*90-_SoulClock*15+q.y*26);
                    mask*=smoothstep(0,.16,_SoulClock)*(1-smoothstep(4.65,5,_SoulClock));
                    sampleUV+=mask*(.77+.32*cos(phase))*(a*ddx(i.uv)+b*ddy(i.uv))*1.7;
                }
                if(_KeepTree.z>0)
                {
                    float v=(i.uv.y-_KeepTree.y)/max(_KeepTree.w,.00001);
                    float root=abs(_KeepBend.y);
                    float bend=saturate(((_KeepBend.y<0?1-v:v)-root)/(1-root));
                    sampleUV.x-=_KeepBend.x*_KeepTree.z*bend*bend*(1.4-.4*bend);
                    float2 endUV=_KeepTree.xy+_KeepTree.zw;
                    if(sampleUV.x<_KeepTree.x || sampleUV.x>endUV.x)return 0;
                    float2 inset=.5*abs(_MainTex_TexelSize.xy);
                    sampleUV=clamp(sampleUV,_KeepTree.xy+inset,endUV-inset);
                }
                half4 src=SampleSpriteTexture(sampleUV);
                half4 c=src*i.tint;
                // A few existing VFX copy their caster's shared material. Only
                // registered renderers carry a per-renderer surface identifier.
                if(_CDKind<-.5 && _KeepWall.w>0)
                {
                    float k=saturate((i.xy.y-_KeepWall.z)*_KeepWall.w);
                    c.a*=smoothstep(0,.036,i.xy.x-lerp(_KeepWall.x,_KeepWall.y,k));
                }
                if(_CDKind>5.5)
                {
                    // Preserve the dark contour. Turn every hue, including gold, to pearl.
                    half peak=max(src.r,max(src.g,src.b));
                    #ifndef UNITY_COLORSPACE_GAMMA
                        peak=sqrt(max(peak,0));
                    #endif
                    half3 pearl=lerp(half3(.055,.14,.25),half3(.69,.87,.98),smoothstep(.045,.275,peak));
                    pearl=lerp(pearl,half3(1,1,1),smoothstep(.20,.62,peak));
                    #ifndef UNITY_COLORSPACE_GAMMA
                        pearl*=pearl;
                    #endif
                    return half4(pearl*c.a,c.a);
                }
                if(_CDKind<.5){c.rgb*=c.a; return c;}
                half3 light=tex2D(_CDLight,(i.xy-_CDView.xy)*_CDView.zw).rgb*_CDStrength;
                half3 pigment=c.rgb;
                if(_CDKind<1.5 || _CDKind>4.5)
                {
                    c.rgb*=_KeepNightTint.rgb;
                    // Only the distant sky layer gets stars. Clouds and trees
                    // pass in front of it, the HUD is never darkened.
                    if(_CDKind>4.5)
                    {
                        float2 q=(i.xy-_CDView.xy)*_CDView.zw;
                        half sky=smoothstep(.855,.969,q.y);
                        c.rgb*=lerp(half3(1,1,1),half3(.46h,.48h,.66h),sky*_KeepNight);
                        c.rgb+=half3(.22h,.059h,.014h)*_KeepTwilight*saturate(1-abs(q.y-.857)*7);
                        if(_KeepNight>.02 && sky>0)
                        {
                            float2 cell=q*float2(54,30);
                            float3 hsh=frac(floor(cell).xyx*float3(.1031,.1030,.0973));
                            hsh+=dot(hsh,hsh.yzx+33.33);
                            float3 seeds=frac((hsh.xxy+hsh.yzz)*hsh.zyx);
                            float2 delta=frac(cell)-(.10+.80*seeds.xy);
                            half spark=saturate(1-dot(delta,delta)*360)*smoothstep(.55,.99,seeds.z);
                            c.rgb+=half3(.63h,.77h,.92h)*spark*sky*_KeepNight;
                        }
                    }
                    c.rgb+=light*(.102h+.55h*pigment);
                }
                else
                {
                    // Height gradient from the visible frame, sampled one screen
                    // pixel toward the key and away from it, including alpha edges.
                    // World UV derivatives also follow packed and flipped frames.
                    float2 d=ddx(i.uv)*(.80*_SkyDirection)+ddy(i.uv)*(-.74*sign(ddy(i.xy.y)));
                    half nearH=heightAt(SampleSpriteTexture(i.uv-d));
                    half farH=heightAt(SampleSpriteTexture(i.uv+d));
                    half edge=clamp(farH-nearH,-.8h,.8h);
                    half rim=saturate(edge*1.6h);
                    half3 sky=half3(.96h,.972h,.997h)+edge*half3(.40h,.34h,.26h);
                    half3 key=half3(.122h,.084h,.042h)*rim;
                    if(_CDKind>2.5 && _CDKind<3.5)
                    {
                        float2 f=saturate((i.xy-_CDTower.xy)*_CDTower.zw);
                        half facing=saturate(.5h+(.5h-f.x)*_SkyDirection);
                        half masonry=.86h+.22h*f.y+.105h*facing;
                        half toe=smoothstep(.0,.080,f.y);
                        sky*=masonry*lerp(.68h,1.0h,toe);
                        key+=half3(.022h,.014h,.005h)*facing*f.y;
                    }
                    else
                    {
                        half rear=saturate((i.xy.y-_CDRoad.x)*_CDRoad.y);
                        sky*=lerp(half3(.93h,.91h,.89h),half3(1.03h,1.04h,1.07h),rear);
                    }
                    c.rgb+=_CDSun*((sky-1)*c.rgb+key);
                    half3 albedo=c.rgb;
                    c.rgb*=(_CDKind>2.5 && _CDKind<3.5) ? _KeepNightTint.rgb : _KeepUnitTint.rgb;
                    c.rgb+=light*(.118h+.66h*albedo+.22h*abs(edge));
                    if(_CDKind>3.5)
                    {
                        // Ice catches a travelling glint on the cut facets.
                        float wave=frac(.43*i.xy.x+.18*i.xy.y-.56*_CDTime);
                        half shine=saturate(1-abs(wave-.5)*18);
                        c.rgb+=half3(.30h,.74h,1)*(.045h+.44h*shine*shine*(rim+.18h));
                    }
                }
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
