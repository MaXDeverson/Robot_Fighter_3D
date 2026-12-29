// Additive glow cards: lamp cones, sign halos. Optional tube flicker, different for every object.
Shader "Neon/Glow"
{
    Properties
    {
        [MainTexture] _BaseMap ("Glow", 2D) = "white" {}
        [HDR][MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        _Flicker ("Flicker amount", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Flicker;
            CBUFFER_END
            struct Attributes { float4 p : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 color : TEXCOORD1; };
            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.p.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                float seed = UNITY_MATRIX_M._m03 * 3.7;
                float wave = sin(_Time.y * 2.1 + seed) * sin(_Time.y * 7.3 + seed * 2.0);
                float drop = step(0.86, frac(sin(floor(_Time.y * 11.0) + seed) * 437.58)) * step(0.55, sin(_Time.y * 0.7 + seed));
                o.color = v.color.rgb * _BaseColor.rgb * _BaseColor.a * (1.0 - _Flicker * saturate(0.18 * wave + 0.75 * drop));
                return o;
            }
            half4 frag (Varyings i) : SV_Target { half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); return half4(c.rgb * c.a * i.color, 1); }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
