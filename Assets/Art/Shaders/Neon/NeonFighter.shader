// Look of the human fighters: painted colour with a warm edge between light and shadow on skin, tight highlights on
// sweat and leather, a two-coloured neon rim (left / right of the screen) and glowing trims. One main light, no shadow maps.
// Mask: R metal, G gloss, B skin, A glow. Vertex colour: rgb soft shade of parts that share a place in the picture, a openness for the rim.
// URP, SRP Batcher compatible.
Shader "Neon/Fighter"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset][Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Relief ("Relief of muscles and folds", Range(0,3)) = 2.0
        [NoScaleOffset] _MaskMap ("Metal, gloss, skin, glow", 2D) = "black" {}
        _GlowPower ("Glow", Range(0, 6)) = 2.2
        [Header(Clothes)]
        [NoScaleOffset] _ZoneMap ("Map of the clothes", 2D) = "black" {}
        _JacketColor ("Jacket", Color) = (1,1,1,0)
        _TrousersColor ("Trousers, shorts", Color) = (1,1,1,0)
        _ShoesColor ("Shoes", Color) = (1,1,1,0)
        _GlovesColor ("Gloves, wraps", Color) = (1,1,1,0)
        _ShirtColor ("Shirt", Color) = (1,1,1,0)
        _HairColor ("Hair", Color) = (1,1,1,0)
        _BeltsColor ("Belts, straps, bands", Color) = (1,1,1,0)
        _AccentColor ("Prints, trims, neon", Color) = (1,1,1,0)
        [HideInInspector] _ZoneLightA ("1 / brightness: jacket, trousers, shoes, gloves", Vector) = (0,0,0,0)
        [HideInInspector] _ZoneLightB ("1 / brightness: shirt, hair, belts, accents", Vector) = (0,0,0,0)
        [Header(Light)]
        _ShadowColor ("Shadow tint", Color) = (0.30,0.23,0.44,1)
        _RampThreshold ("Ramp threshold", Range(0,1)) = 0.55
        _RampSmooth ("Ramp softness", Range(0.01,1)) = 0.26
        _Scatter ("Skin edge colour", Color) = (0.24,0.07,0.05,1)
        _SpecStrength ("Highlights", Range(0,3)) = 1.1
        [Header(Rim)]
        [HDR] _RimLeft ("Rim left of screen", Color) = (0.1,0.8,1,1)
        [HDR] _RimRight ("Rim right of screen", Color) = (1,0.2,0.8,1)
        _RimMin ("Rim start", Range(0,1)) = 0.50
        _RimMax ("Rim end", Range(0,1)) = 0.95
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _ShadowColor, _Scatter, _RimLeft, _RimRight;
            half _Relief, _GlowPower, _RampThreshold, _RampSmooth, _SpecStrength, _RimMin, _RimMax;
            half4 _JacketColor, _TrousersColor, _ShoesColor, _GlovesColor, _ShirtColor, _HairColor, _BeltsColor, _AccentColor, _ZoneLightA, _ZoneLightB;
        CBUFFER_END
        // set by StageLook: rgb = rim of the current level, a = how much of it is used
        half4 _StageRimLeft, _StageRimRight;
        // x = height of the street, y = strength of the mirror image (0 = no wet street), z = tile size of the puddles
        float4 _StageFloor;
        TEXTURE2D(_StageWetMap); SAMPLER(sampler_StageWetMap);

        // The painted colour, with the clothes in the colours of the material (alpha 1 = recoloured). A part keeps its folds, seams and
        // wear: its paint divided by its mean brightness is the shade for the new colour. The map is written by FighterZones.
        TEXTURE2D(_ZoneMap); SAMPLER(sampler_ZoneMap);
        half3 Paint (float2 uv)
        {
            half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
            #if defined(_RECOLOR)
                half4 z = smoothstep(0.15h, 0.85h, SAMPLE_TEXTURE2D(_ZoneMap, sampler_ZoneMap, uv));
                half3 no = 1.0h - z.rgb;
                half4 a = half4(z.r * no.g * no.b, no.r * z.g * no.b, z.r * z.g * no.b, no.r * no.g * z.b) * (1.0h - z.a);
                half4 b = half4(half3(z.r * no.g, no.r * z.g, z.r * z.g) * (z.b * (1.0h - z.a)), z.a);
                a *= half4(_JacketColor.a, _TrousersColor.a, _ShoesColor.a, _GlovesColor.a);
                b *= half4(_ShirtColor.a, _HairColor.a, _BeltsColor.a, _AccentColor.a);
                half much = dot(a, half4(1,1,1,1)) + dot(b, half4(1,1,1,1)), per = 1.0h / max(much, 0.001h);
                half3 dye = (_JacketColor.rgb * a.x + _TrousersColor.rgb * a.y + _ShoesColor.rgb * a.z + _GlovesColor.rgb * a.w
                           + _ShirtColor.rgb * b.x + _HairColor.rgb * b.y + _BeltsColor.rgb * b.z + _AccentColor.rgb * b.w) * per;
                dye *= min(dot(paint, half3(0.30h, 0.59h, 0.11h)) * (dot(a, _ZoneLightA) + dot(b, _ZoneLightB)) * per, 1.8h);   // the limit: soft edges of bright prints on dark cloth
                dye = min(dye, 1.0h) + max(max(dye.r, max(dye.g, dye.b)) - 1.0h, 0.0h) * 0.25h;   // lighter than full colour: towards white
                paint = lerp(paint, saturate(dye), saturate(much));
            #endif
            return paint * _BaseColor.rgb;
        }
        ENDHLSL

        // The fighter upside down in the wet street. It is drawn on the ground (with the depth of the ground at that place of the
        // screen), so everybody who stands in front of it covers it. Costs one cheap extra pass instead of a second camera.
        Pass
        {
            Name "StreetMirror"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Front                                                                  // mirrored: inside out
            HLSLPROGRAM
            #pragma vertex vertMirror
            #pragma fragment fragMirror
            #pragma shader_feature_local_fragment _RECOLOR
            #pragma multi_compile_vertex _ LOW_QUALITY_SHADING

            struct MirrorIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct MirrorOut { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half4 light : TEXCOORD2; };

            MirrorOut vertMirror (MirrorIn v)
            {
                MirrorOut o;
                #if defined(LOW_QUALITY_SHADING)                                             // nothing is drawn
                    o = (MirrorOut)0;
                    o.positionCS = float4(0, 0, 0, -1);
                    return o;
                #else
                float3 ws = TransformObjectToWorld(v.positionOS.xyz), n = TransformObjectToWorldNormal(v.normalOS), eye = _WorldSpaceCameraPos;
                float high = ws.y - _StageFloor.w;                                          // w: height of the soles, a little above the street
                ws.y = _StageFloor.w - high;
                float4 cs = TransformWorldToHClip(ws);
                float4 ground = TransformWorldToHClip(eye + (ws - eye) * ((eye.y - _StageFloor.x) / max(eye.y - ws.y, 0.01)));
                #if UNITY_REVERSED_Z
                    cs.z = (ground.z / ground.w + 0.00012) * cs.w;
                #else
                    cs.z = (ground.z / ground.w - 0.00024) * cs.w;
                #endif
                o.positionCS = _StageFloor.y > 0.001 ? cs : float4(0, 0, 0, -1);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.ws = ws;
                half lit = smoothstep(0.17h, 0.77h, (half)dot(n, _MainLightPosition.xyz) * 0.5h + 0.5h);
                o.light = half4(lerp(_ShadowColor.rgb, half3(1,1,1), lit) * _MainLightColor.rgb + SampleSH(n) * (1.0h - 0.72h * lit), high);
                return o;
                #endif
            }

            half4 fragMirror (MirrorOut i) : SV_Target
            {
                half3 paint = Paint(i.uv);
                half glow = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).a;
                // the place of the street that shows this point
                float3 eye = _WorldSpaceCameraPos;
                float2 place = eye.xz + (i.ws.xz - eye.xz) * ((eye.y - _StageFloor.x) / max(eye.y - i.ws.y, 0.01));
                half3 wet = SAMPLE_TEXTURE2D(_StageWetMap, sampler_StageWetMap, place / _StageFloor.z).rgb;
                half fade = saturate(1.0h - i.light.a * 0.62h);
                half much = fade * lerp(0.62h, 1.0h, wet.b) * saturate(0.9h + (wet.r - 0.5h) * 1.4h) * _StageFloor.y;
                half3 color = paint * i.light.rgb + paint * (glow * _GlowPower * 0.7h);
                return half4(color * (much * 0.80h), much * 0.92h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _RECOLOR
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                half3 viewWS : TEXCOORD3;
                half3 ambient : TEXCOORD4;
                half fog : TEXCOORD5;
                half4 shade : COLOR;                                                    // rgb: soft shade, a: how open the place is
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
                o.shade = v.color;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 paint = Paint(i.uv);
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);          // metal, gloss, skin, glow
                half3 albedo = paint * i.shade.rgb * lerp(1.0h, 0.46h + 0.62h * paint, 0.50h + 0.50h * mask.b); // deeper colour in the middle tones, as in painted figures

                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _Relief);
                half3 n = normalize(i.normalWS);
                half3 t = normalize(i.tangentWS.xyz);
                n = normalize(t * nTS.x + cross(n, t) * i.tangentWS.w * nTS.y + n * nTS.z);
                half3 v = normalize(i.viewWS);
                half3 nv = mul((half3x3)UNITY_MATRIX_V, n);
                half facing = saturate(dot(n, v));

                Light light = GetMainLight();
                half ndl = dot(n, light.direction) * 0.5h + 0.5h;
                half ramp = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, ndl);
                half3 lit = lerp(_ShadowColor.rgb, half3(1,1,1), ramp) * light.color + i.ambient * (1.0h - 0.72h * ramp);
                // blood under the skin shows where light turns into shadow
                lit += _Scatter.rgb * light.color * (mask.b * 4.0h * ramp * (1.0h - ramp));
                half3 color = albedo * lit;

                // highlights: a wide sheen and a tight one, coloured by the metal
                half gloss = mask.g;
                half nh = saturate(dot(n, normalize(light.direction + v)));
                half power = exp2(3.0h + 6.0h * gloss);
                half spec = (pow(nh, power) * (0.25h + gloss) + pow(nh, 8.0h) * 0.10h) * gloss * ramp;
                half3 tone = lerp(half3(0.55,0.55,0.55) + albedo * 0.45h, albedo * 2.6h, mask.r);
                color += spec * _SpecStrength * light.color * tone;

                // neon rim: which side of the silhouette the normal points to on the screen
                half3 left = lerp(_RimLeft.rgb, _StageRimLeft.rgb, _StageRimLeft.a);
                half3 right = lerp(_RimRight.rgb, _StageRimRight.rgb, _StageRimRight.a);
                half rim = smoothstep(_RimMin, _RimMax, 1.0h - facing) * i.shade.a;
                half3 sides = left * smoothstep(0.05h, 0.65h, -nv.x) + right * smoothstep(0.05h, 0.65h, nv.x);
                half3 edge = sides * (0.70h + 0.45h * gloss);
                color = lerp(color, max(color * 0.35h, edge), saturate(rim * dot(sides, half3(0.45h,0.45h,0.45h)))); // keeps its colour on bright cloth and lit skin
                // the neon street mirrored in metal and wet leather
                color += sides * tone * (gloss * gloss * (0.10h + 0.55h * mask.r) * (1.0h - facing * 0.6h));

                // bright cloth and lit skin keep their colour instead of burning out
                half3 over = max(color - 0.70h, 0.0h);
                color = min(color, 0.70h) + over / (1.0h + over * 1.6h);

                color += paint * (mask.a * _GlowPower);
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
    CustomEditor "FighterMaterialGUI"
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
