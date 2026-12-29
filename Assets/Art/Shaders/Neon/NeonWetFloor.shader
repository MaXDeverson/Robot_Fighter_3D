// Wet street. The reflection is a lookup in a small pre-rendered strip of the level wall (Tools > Neon Stages bakes it):
// the view ray is mirrored on the floor and hits the wall plane, so it moves correctly with the camera
// and costs two texture samples instead of a second camera.
Shader "Neon/Wet Floor"
{
    Properties
    {
        [MainTexture] _BaseMap ("Ground", 2D) = "gray" {}
        [NoScaleOffset] _WetMap ("Normal XY (RG), puddles (B)", 2D) = "bump" {}
        _Tile ("Tile size, metres", Float) = 6
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _ReflectionMap ("Wall strip", 2D) = "black" {}
        _StripRect ("Strip: x left, x right, y bottom, y top (world)", Vector) = (24,-36,0,6)
        _WallZ ("Wall plane Z", Float) = -7.4
        _Reflect ("Reflection, dry / puddle", Vector) = (0.35, 1.1, 0, 0)
        _Bump ("Ripple", Range(0,1)) = 0.35
        _Spill ("Neon light spilled on the ground", Range(0,3)) = 1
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_WetMap); SAMPLER(sampler_WetMap);
            TEXTURE2D(_ReflectionMap); SAMPLER(sampler_ReflectionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _StripRect, _Reflect, _LineZ, _EdgeZ;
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

                // painted markings
                float d = abs(i.ws.z - _LineZ.x);
                half ln = step(d, _LineZ.y) * step(frac(i.ws.x / max(_LineZ.z, 0.01)), _LineZ.w) * _LineColor.a;
                half edge = step(abs(i.ws.z - _EdgeZ.x), _EdgeZ.y);
                float2 cell = frac(i.ws.xz * 7.0) - 0.5;
                half dots = smoothstep(0.38, 0.30, length(cell));
                ground = lerp(ground, _LineColor.rgb * (0.55h + ground), ln * 0.75h);
                ground = lerp(ground, _EdgeColor.rgb * (0.62h + 0.45h * dots), edge * _EdgeColor.a);
                wet *= 1.0h - 0.8h * edge * _EdgeColor.a;

                // mirrored view ray against the wall plane
                float3 view = i.ws - _WorldSpaceCameraPos;
                view.x += bump.x * _Bump * abs(view.z);
                float t = (_WallZ - i.ws.z) / min(view.z, -0.01);
                float2 hit = float2(i.ws.x + view.x * t, -view.y * t * (1.0 + bump.y * _Bump));
                float2 suv = float2((hit.x - _StripRect.x) / (_StripRect.y - _StripRect.x), (hit.y - _StripRect.z) / (_StripRect.w - _StripRect.z));
                half3 refl = SAMPLE_TEXTURE2D_LOD(_ReflectionMap, sampler_ReflectionMap, suv, lerp(3.2, 0.6, wet)).rgb;

                // soft light of the signs on the ground, fades away from the wall
                float2 near = float2((i.ws.x - _StripRect.x) / (_StripRect.y - _StripRect.x), 0.42);
                half3 spill = SAMPLE_TEXTURE2D_LOD(_ReflectionMap, sampler_ReflectionMap, near, 5.0).rgb;
                half fade = saturate(1.0 - (i.ws.z - _WallZ) / 13.0);

                half3 color = ground * _BaseColor.rgb * (1.0h - 0.45h * wet);
                color += ground * spill * _Spill * (0.35h + fade * fade * 2.2h);
                color += refl * lerp(_Reflect.x, _Reflect.y, wet) * (0.45h + 0.55h * fade);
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
