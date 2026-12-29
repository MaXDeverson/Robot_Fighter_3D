// Toon look of the robots: three tint zones from a mask, soft two-step light, a two-coloured neon rim
// (left / right of the screen) and glowing visor parts. No shadows, one main light. URP, SRP Batcher compatible.
Shader "Neon/Character"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _MaskMap ("Zones (R armour, G joints, B accents)", 2D) = "black" {}
        _TintR ("Zone R", Color) = (1,1,1,1)
        _TintG ("Zone G", Color) = (1,1,1,1)
        _TintB ("Zone B", Color) = (1,1,1,1)
        _TintGlass ("Glass (outside the zones)", Color) = (1,1,1,1)
        _TintPower ("Zone brightness", Range(0.5, 3)) = 1.6
        [NoScaleOffset][Normal] _BumpMap ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _EmissionMap ("Emission mask", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        [Header(Light)]
        _ShadowColor ("Shadow tint", Color) = (0.36,0.28,0.55,1)
        _RampThreshold ("Ramp threshold", Range(0,1)) = 0.5
        _RampSmooth ("Ramp softness", Range(0.01,1)) = 0.22
        _SpecStrength ("Specular", Range(0,2)) = 0.45
        [Header(Rim)]
        [HDR] _RimLeft ("Rim left of screen", Color) = (0.1,0.8,1,1)
        [HDR] _RimRight ("Rim right of screen", Color) = (1,0.2,0.8,1)
        _RimMin ("Rim start", Range(0,1)) = 0.52
        _RimMax ("Rim end", Range(0,1)) = 0.92
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _TintR, _TintG, _TintB, _TintGlass, _EmissionColor, _ShadowColor, _RimLeft, _RimRight;
            half _TintPower, _RampThreshold, _RampSmooth, _SpecStrength, _RimMin, _RimMax;
        CBUFFER_END
        // set by StageLook: rgb = rim of the current level, a = how much of it is used
        half4 _StageRimLeft, _StageRimRight;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                half3 viewWS : TEXCOORD3;
                half3 ambient : TEXCOORD4;
                half fog : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.viewWS = GetWorldSpaceViewDir(ws);
                o.ambient = SampleSH(n.normalWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 zones = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb;
                half covered = saturate(zones.r + zones.g + zones.b);
                half3 tinted = albedo * (_TintR.rgb * zones.r + _TintG.rgb * zones.g + _TintB.rgb * zones.b) * _TintPower;
                albedo = lerp(albedo * _TintGlass.rgb, tinted, covered) * _BaseColor.rgb;

                half3 nTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                half3 n = normalize(i.normalWS);
                half3 t = normalize(i.tangentWS.xyz);
                n = normalize(t * nTS.x + cross(n, t) * i.tangentWS.w * nTS.y + n * nTS.z);
                half3 v = normalize(i.viewWS);

                Light light = GetMainLight();
                half ndl = dot(n, light.direction) * 0.5h + 0.5h;
                half ramp = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, ndl);
                half3 lit = lerp(_ShadowColor.rgb, half3(1,1,1), ramp) * light.color + i.ambient;
                half3 color = albedo * lit;

                half3 h = normalize(light.direction + v);
                half spec = pow(saturate(dot(n, h)), 48.0h) * ramp;
                color += spec * _SpecStrength * light.color * (0.35h + albedo);

                // neon rim: which side of the silhouette the normal points to on the screen
                half side = mul((half3x3)UNITY_MATRIX_V, n).x;
                half rim = smoothstep(_RimMin, _RimMax, 1.0h - saturate(dot(n, v)));
                half3 left = lerp(_RimLeft.rgb, _StageRimLeft.rgb, _StageRimLeft.a);
                half3 right = lerp(_RimRight.rgb, _StageRimRight.rgb, _StageRimRight.a);
                color += rim * (left * smoothstep(0.05h, 0.65h, -side) + right * smoothstep(0.05h, 0.65h, side));

                color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                return half4(MixFog(color, i.fog), 1);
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
            float4 vertDepth (float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 fragDepth () : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
