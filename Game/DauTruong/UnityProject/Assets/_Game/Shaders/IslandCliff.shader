Shader "DauTruong/IslandCliff"
{
    Properties
    {
        _StoneTex ("Stone Watercolor", 2D) = "white" {}
        _DirtTex ("Dirt Watercolor", 2D) = "white" {}
        _TopEarth ("Upper Earth Color", Color) = (0.64, 0.45, 0.30, 1)
        _MidRock ("Middle Rock Color", Color) = (0.54, 0.40, 0.31, 1)
        _DeepRock ("Bottom Rock Color", Color) = (0.37, 0.36, 0.42, 1)
        _TexScale ("World Texture Scale", Float) = 0.16
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_StoneTex); SAMPLER(sampler_StoneTex);
            TEXTURE2D(_DirtTex);  SAMPLER(sampler_DirtTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _TopEarth;
                half4 _MidRock;
                half4 _DeepRock;
                float _TexScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normalize(normInputs.normalWS);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 wp = IN.positionWS;
                float3 wn = normalize(IN.normalWS);

                // Triplanar đơn giản cho vách đá
                float3 aw = abs(wn);
                aw = pow(aw, 4.0);
                aw /= max(0.0001, aw.x + aw.y + aw.z);

                half3 sX = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, wp.zy * _TexScale).rgb;
                half3 sY = SAMPLE_TEXTURE2D(_DirtTex,  sampler_DirtTex,  wp.xz * _TexScale).rgb;
                half3 sZ = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, wp.xy * _TexScale).rgb;
                half3 tex = sX * (half)aw.x + sY * (half)aw.y + sZ * (half)aw.z;
                half detail = dot(tex, half3(0.34, 0.34, 0.32));

                // Địa tầng đá theo độ cao (y khoảng -3 ở trên xuống -19 ở đáy đảo)
                float strata = sin(wp.y * 1.45 + sin(wp.x * 0.35 + wp.z * 0.35) * 1.2) * 0.5 + 0.5;
                float hTop = smoothstep(-9.0, -3.2, wp.y);
                float hBot = smoothstep(-18.5, -8.5, wp.y);

                half3 rock = lerp(_DeepRock.rgb, _MidRock.rgb, (half)hBot);
                rock = lerp(rock, _TopEarth.rgb, (half)hTop);
                rock *= lerp(0.88h, 1.12h, (half)strata);
                rock *= lerp(0.82h, 1.18h, saturate(detail * 1.15h));

                // Tối nhẹ ở đáy đảo để tạo chiều sâu
                half ao = lerp(0.68h, 1.0h, saturate((half)smoothstep(-18.0, -4.0, wp.y)));

                float4 shadowCoord = TransformWorldToShadowCoord(wp);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(wn, mainLight.direction));
                half lit = smoothstep(0.04h, 0.70h, ndl) * mainLight.shadowAttenuation;
                half3 ambient = SampleSH(wn) * 0.72h + half3(0.08h, 0.10h, 0.14h);

                half3 color = rock * ao * (ambient + mainLight.color * lit * 0.70h);
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; };
            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                posWS = ApplyShadowBias(posWS, normWS, _LightDirection);
                OUT.positionCS = TransformWorldToHClip(posWS);
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }
            half4 ShadowPassFragment(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
