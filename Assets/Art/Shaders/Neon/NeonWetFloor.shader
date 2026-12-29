// Wet street. The reflection is a lookup in a small pre-rendered strip of the level wall (Tools > Neon Stages bakes it):
// the view ray is mirrored on the floor and hits the wall plane, so it moves correctly with the camera
// and costs a few texture samples instead of a second camera. The light of the lamps comes from a baked map.
Shader "Neon/Wet Floor"
{
    Properties
    {
        [MainTexture] _BaseMap ("Ground", 2D) = "gray" {}
        [NoScaleOffset] _WetMap ("Normal XY (RG), puddles (B)", 2D) = "bump" {}
        _Tile ("Tile size, metres", Float) = 6
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _ReflectionMap ("Wall strip: upper half sharp, lower half smeared; 0.5 = white", 2D) = "black" {}
        _StripRect ("Strip: x left, x right, y bottom, y top (world)", Vector) = (24,-36,0,6)
        _WallZ ("Wall plane Z", Float) = -7.4
        _Reflect ("Reflection: dry, puddle, height squeezed", Vector) = (0.35, 1.1, 1.5, 0)
        _Bump ("Ripple", Range(0,1)) = 0.12
        [NoScaleOffset] _LightMap ("Light of the lamps, 0.5 = full", 2D) = "black" {}
        _LightRect ("Light: x left, x right, z wall, z front (world)", Vector) = (24,-36,-7.4,4.8)
        _Spill ("Light of the lamps", Range(0,4)) = 1.5
        [Header(Markings)]
        _LineColor ("Line colour", Color) = (1,1,1,0)
        _LineZ ("Line Z, half width, dash length, dash fill", Vector) = (0.6, 0.05, 6, 0.6)
        _EdgeColor ("Platform edge colour", Color) = (1,0.75,0.2,0)
        _EdgeZ ("Edge Z, half width", Vector) = (-6.6, 0.28, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ LOW_QUALITY_SHADING
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_WetMap); SAMPLER(sampler_WetMap);
            TEXTURE2D(_ReflectionMap); SAMPLER(sampler_ReflectionMap);
            TEXTURE2D(_LightMap); SAMPLER(sampler_LightMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _StripRect, _Reflect, _LineZ, _EdgeZ, _LightRect;
                half4 _BaseColor, _LineColor, _EdgeColor;
                float _Tile, _WallZ;
                half _Bump, _Spill;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; };
            Varyings vert (float4 p : POSITION) { Varyings o; o.ws = TransformObjectToWorld(p.xyz); o.positionCS = TransformWorldToHClip(o.ws); return o; }

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = i.ws.xz / _Tile;
                half3 ground = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                half3 wetTex = SAMPLE_TEXTURE2D(_WetMap, sampler_WetMap, uv).rgb;
                half wet = wetTex.b;
                half2 bump = wetTex.rg * 2.0h - 1.0h;

                // painted markings, worn off by tyres
                float d = abs(i.ws.z - _LineZ.x);
                half ln = smoothstep(_LineZ.y + 0.012, _LineZ.y - 0.012, d) * step(frac(i.ws.x / max(_LineZ.z, 0.01)), _LineZ.w) * _LineColor.a * smoothstep(0.10h, 0.34h, ground.g);
                half edge = step(abs(i.ws.z - _EdgeZ.x), _EdgeZ.y);
                float2 cell = frac(i.ws.xz * 7.0) - 0.5;
                half dots = smoothstep(0.38, 0.30, length(cell));
                ground = lerp(ground, _LineColor.rgb * (0.45h + ground), ln * 0.75h);
                ground = lerp(ground, _EdgeColor.rgb * (0.62h + 0.45h * dots), edge * _EdgeColor.a);
                wet *= 1.0h - 0.8h * edge * _EdgeColor.a;

                // mirrored view ray against the wall plane; signs above the picture are pulled into it
                float3 view = i.ws - _WorldSpaceCameraPos;
                view.x += bump.x * _Bump * abs(view.z);
                float t = (_WallZ - i.ws.z) / min(view.z, -0.01);
                float2 hit = float2(i.ws.x + view.x * t, -view.y * t * (_Reflect.z + bump.y * _Bump * 4.0));
                float2 suv = float2((hit.x - _StripRect.x) / (_StripRect.y - _StripRect.x), saturate((hit.y - _StripRect.z) / (_StripRect.w - _StripRect.z)) * 0.488 + 0.006);
                half3 rough = SAMPLE_TEXTURE2D(_ReflectionMap, sampler_ReflectionMap, suv).rgb;
                #if defined(LOW_QUALITY_SHADING)
                    half3 clean = rough;
                #else
                    half3 clean = SAMPLE_TEXTURE2D(_ReflectionMap, sampler_ReflectionMap, suv + float2(0, 0.5)).rgb;
                #endif
                half3 refl = lerp(rough * _Reflect.x, clean * _Reflect.y, wet) * 2.0h;
                refl *= 0.18h + 0.82h * refl;                                                               // lamps and windows make streaks, dark walls leave the street dark
                refl *= lerp(0.45h + 1.7h * ground.g, 1.0h, wet);                                           // the grain of the stones breaks the streaks up

                half steep = saturate(-view.y / max(length(view), 0.01) * 4.6);                              // water mirrors more at a flat angle

                // light of lamps and signs on the ground
                float2 luv = float2((i.ws.x - _LightRect.x) / (_LightRect.y - _LightRect.x), (i.ws.z - _LightRect.z) / (_LightRect.w - _LightRect.z));
                half3 lamp = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, luv).rgb * (2.0h * _Spill);

                half3 color = ground * (_BaseColor.rgb + lamp) + refl * lerp(1.0h, 0.62h, steep);
                half3 over = max(color - 0.55h, 0.0h); color = min(color, 0.55h) + over / (1.0h + over * 2.2h); // bright signs keep their colour in the water
                return half4(color, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vertDepth (float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 fragDepth () : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
