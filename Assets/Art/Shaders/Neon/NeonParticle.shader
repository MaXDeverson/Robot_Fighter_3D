// Additive particle: texture alpha is the shape, vertex colour the light. Drawn over the fighters.
Shader "Neon/Particle"
{
    Properties { [MainTexture] _MainTex ("Texture", 2D) = "white" {} _Power ("Power", Range(0, 4)) = 1.4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off ZTest LEqual Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half _Power;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert (A v)
            {
                V o;
                // pulled towards the camera, so that the body that was hit does not cut the flash in half
                float3 view = TransformWorldToView(TransformObjectToWorld(v.p.xyz));
                view *= 0.93;
                o.p = TransformWViewToHClip(view);
                o.c = v.c; o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                return half4(t.rgb * i.c.rgb * _Power, t.a * i.c.a);
            }
            ENDHLSL
        }
    }
}
