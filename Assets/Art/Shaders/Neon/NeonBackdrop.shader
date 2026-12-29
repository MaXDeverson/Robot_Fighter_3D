// Painted backdrop layers (sky, skyline, water, walls). Lighting is baked into the picture, so this is unlit.
Shader "Neon/Backdrop"
{
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Lift ("Haze colour (alpha = amount)", Color) = (0,0,0,0)
        _Wave ("Water: amplitude, frequency, speed", Vector) = (0,60,1.4,0)
        [Enum(Opaque,0,Transparent,10)] _DstBlend ("Mode", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend One [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _Wave;
                half4 _BaseColor, _Lift;
                float _DstBlend, _ZWrite;
            CBUFFER_END
            struct Attributes { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 raw : TEXCOORD1; };
            Varyings vert (Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.p.xyz); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.raw = v.uv; return o; }
            half4 frag (Varyings i) : SV_Target
            {
                float depth = 1.0 - i.raw.y; // waves grow towards the viewer
                i.uv.x += sin(i.raw.y * _Wave.y / (0.15 + depth) + _Time.y * _Wave.z) * _Wave.x * depth;
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                c.rgb = lerp(c.rgb * _BaseColor.rgb, _Lift.rgb, _Lift.a);
                c.a *= _BaseColor.a;
                return half4(c.rgb * c.a, c.a);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
