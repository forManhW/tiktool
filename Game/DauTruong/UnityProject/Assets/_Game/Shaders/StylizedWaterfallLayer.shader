Shader "DauTruong/StylizedWaterfallLayer"
{
    Properties
    {
        _NoiseTex ("Flow Noise (Uber)", 2D) = "white" {}
        _FoamTex ("Foam Pattern (Uber)", 2D) = "white" {}
        _TopColor ("Top Cyan Color", Color) = (0.30, 0.88, 0.96, 1)
        _MidColor ("Mid Turquoise Color", Color) = (0.14, 0.72, 0.90, 1)
        _DeepColor ("Deep Cerulean Color", Color) = (0.07, 0.48, 0.78, 1)
        _FoamColor ("Foam White", Color) = (0.96, 0.99, 1.0, 1)
        _FlowSpeed ("Flow Speed", Float) = 1.65
        _Opacity ("Base Opacity", Range(0, 1)) = 0.88
        _IsFoamVeil ("Is Outer Foam Veil (0/1)", Float) = 0
        _WaveAmp ("Vertex Wave Amplitude", Float) = 0.08
        _DepthFoam ("Depth Intersection Width", Float) = 0.75
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            TEXTURE2D(_FoamTex);  SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _FlowSpeed;
                float _Opacity;
                float _IsFoamVeil;
                float _WaveAmp;
                float _DepthFoam;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(IN.normalOS));

                // Gợn sóng dọc theo thân thác (giữ yên ở đỉnh v=0 để khớp khít mặt hồ)
                float t = _Time.y;
                float waveMask = smoothstep(0.0, 0.22, IN.uv.y) * (1.0 - smoothstep(0.85, 1.0, IN.uv.y));
                float w1 = sin(IN.uv.y * 14.0 - t * (_FlowSpeed * 4.8) + IN.uv.x * 5.0);
                float w2 = cos(IN.uv.y * 9.0 - t * (_FlowSpeed * 3.1) - IN.uv.x * 7.5);
                posWS += normWS * ((w1 * 0.65 + w2 * 0.35) * _WaveAmp * waveMask);

                OUT.positionWS = posWS;
                OUT.normalWS = normWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y;
                float3 wn = normalize(IN.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Hai lớp noise & foam của Uber-Stylized-Water cuộn dọc xuống lệch tốc độ
                float2 nUv1 = float2(uv.x * 1.45, uv.y * 1.35 - t * _FlowSpeed * 0.68);
                float2 nUv2 = float2(uv.x * 2.65 + 0.31, uv.y * 2.15 - t * _FlowSpeed * 1.08);
                half n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, nUv1).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, nUv2).r;
                half distort = (n1 - 0.5h) * 0.14h;

                float2 fUv1 = float2(uv.x * 1.8 + (float)distort, uv.y * 1.9 - t * _FlowSpeed * 0.92);
                float2 fUv2 = float2(uv.x * 3.1 - (float)distort * 0.7, uv.y * 2.8 - t * _FlowSpeed * 1.38);
                half fm1 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, fUv1).r;
                half fm2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, fUv2).r;
                half streaks = saturate(fm1 * 0.58h + fm2 * 0.42h);

                // Mép hai bên thác bị bọt xé mềm để không thành hình chữ nhật cứng
                float sideDist = min(uv.x, 1.0 - uv.x);
                float sideMask = smoothstep(0.0, 0.17, sideDist + ((float)n1 - 0.5) * 0.09);
                float topFade = smoothstep(0.0, 0.05, uv.y);
                float bottomFade = 1.0 - smoothstep(0.72, 1.0, uv.y + ((float)n2 - 0.5) * 0.10);

                // Bọt trắng dày ngay đỉnh vòm nơi nước đổ qua đá và vệt bọt ở chân thác
                float crest = (1.0 - smoothstep(0.02, 0.24, uv.y + ((float)n1 - 0.5) * 0.08));
                float bottomMist = smoothstep(0.60, 0.92, uv.y);

                // Bọt tiếp xúc theo chiều sâu với các tảng đá xung quanh (URP SceneDepth)
                float2 scrUv = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                float rawDepth = SampleSceneDepth(scrUv);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float fragEye = LinearEyeDepth(IN.positionCS.z, _ZBufferParams);
                float depthDiff = max(0.0, sceneEye - fragEye);
                float interFoam = (1.0 - smoothstep(0.0, max(0.05, _DepthFoam), depthDiff)) * step(0.001, depthDiff);

                // Ánh sáng nắng + Fresnel lấp lánh
                Light mainLight = GetMainLight();
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(wn, halfVec)), 36.0);
                float fresnel = pow(1.0 - saturate(abs(dot(wn, viewDir))), 2.6);

                if (_IsFoamVeil > 0.5)
                {
                    // Lớp ngoài: dải bọt trắng hoạt hình chảy nhanh, trong suốt giữa các dải bọt
                    float ribbon = smoothstep(0.42, 0.74, (float)streaks * 0.72 + (float)n2 * 0.38);
                    float edgeRibbon = (1.0 - smoothstep(0.06, 0.26, sideDist)) * smoothstep(0.32, 0.65, (float)n1);
                    float alpha = saturate(ribbon * 0.85 + crest * 0.95 + edgeRibbon * 0.65 + interFoam * 0.85 + bottomMist * 0.45);
                    alpha *= sideMask * topFade * bottomFade * _Opacity;
                    half3 col = lerp(_TopColor.rgb, _FoamColor.rgb, (half)saturate(0.65 + ribbon * 0.35 + crest * 0.4));
                    col += _FoamColor.rgb * (half)(spec * 0.35);
                    col = MixFog(col, IN.fogFactor);
                    return half4(col, (half)alpha);
                }
                else
                {
                    // Lớp lõi: dòng nước xanh ngọc bán trong suốt chuyển sắc từ đỉnh xuống đáy
                    half3 body = lerp(_TopColor.rgb, _MidColor.rgb, (half)smoothstep(0.05, 0.52, uv.y));
                    body = lerp(body, _DeepColor.rgb, (half)smoothstep(0.45, 0.95, uv.y));

                    float innerFoam = smoothstep(0.56, 0.84, (float)streaks) * 0.55;
                    float totalFoam = saturate(innerFoam + crest * 0.88 + interFoam * 0.85 + bottomMist * 0.55);
                    half3 col = lerp(body, _FoamColor.rgb, (half)totalFoam);

                    half ndl = saturate(dot(wn, mainLight.direction));
                    col *= lerp(0.84h, 1.10h, ndl);
                    col += _FoamColor.rgb * (half)(spec * 0.50 + fresnel * 0.32);

                    float alpha = saturate(_Opacity * (0.86 + totalFoam * 0.14)) * sideMask * bottomFade;
                    col = MixFog(col, IN.fogFactor);
                    return half4(col, (half)alpha);
                }
            }
            ENDHLSL
        }
    }
}
