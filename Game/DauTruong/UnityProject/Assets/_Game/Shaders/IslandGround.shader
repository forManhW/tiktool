Shader "DauTruong/IslandGround"
{
    Properties
    {
        _GrassTex ("Grass Watercolor", 2D) = "white" {}
        _DirtTex ("Dirt Watercolor", 2D) = "white" {}
        _StoneTex ("Stone Watercolor", 2D) = "white" {}
        _GrassLight ("Grass Light", Color) = (0.56, 0.80, 0.34, 1)
        _GrassDark ("Grass Dark", Color) = (0.34, 0.62, 0.24, 1)
        _CliffGrass ("Cliff Edge Grass", Color) = (0.28, 0.54, 0.21, 1)
        _SoilColor ("Edge Soil", Color) = (0.54, 0.38, 0.25, 1)
        _DirtColor ("Arena Dirt", Color) = (0.80, 0.66, 0.44, 1)
        _StoneLight ("Arena Stone Light", Color) = (0.82, 0.78, 0.70, 1)
        _StoneDark ("Arena Stone Mortar", Color) = (0.54, 0.49, 0.41, 1)
        _RingGold ("Arena Accent Trim", Color) = (0.90, 0.80, 0.56, 1)
        _ArenaCenter ("Arena Center XZ", Vector) = (0.0, -0.4, 0, 0)
        _TexScale ("World Texture Scale", Float) = 0.14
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

            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_DirtTex);  SAMPLER(sampler_DirtTex);
            TEXTURE2D(_StoneTex); SAMPLER(sampler_StoneTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _GrassLight;
                half4 _GrassDark;
                half4 _CliffGrass;
                half4 _SoilColor;
                half4 _DirtColor;
                half4 _StoneLight;
                half4 _StoneDark;
                half4 _RingGold;
                float4 _ArenaCenter;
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

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                v += 0.55 * Noise2D(p);
                v += 0.30 * Noise2D(p * 2.13 + 7.1);
                v += 0.15 * Noise2D(p * 4.31 + 19.4);
                return v;
            }

            // Vẽ mạch đá lát hình vòng cung đồng tâm quanh tâm đấu trường
            void ArenaStonePattern(float2 rel, out float mortar, out float tileVar)
            {
                float r = length(rel);
                float ang = atan2(rel.y, rel.x); // -pi..pi

                float ringStep = 1.15;
                float ringIdx = floor(r / ringStep);
                float ringFrac = frac(r / ringStep);

                // Số viên đá mỗi vòng tăng theo chu vi để viên đá cân đối
                float segs = max(8.0, floor(max(1.0, ringIdx) * 6.0));
                float angNorm = (ang + PI) / (2.0 * PI) * segs + fmod(ringIdx, 2.0) * 0.5;
                float segIdx = floor(angNorm);
                float segFrac = frac(angNorm);

                // Rãnh mạch vữa mềm kiểu đồ chơi/vẽ tay
                float mR = min(ringFrac, 1.0 - ringFrac);
                float mA = min(segFrac, 1.0 - segFrac) * (r * 0.55 + 0.5);
                float m = min(mR, mA);
                mortar = 1.0 - smoothstep(0.035, 0.095, m);
                tileVar = Hash21(float2(ringIdx, segIdx));
            }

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

                // Lấy mẫu texture màu nước theo tọa độ thế giới (không phụ thuộc UV lộn xộn của model GLB)
                float2 uvTop = wp.xz * _TexScale;
                float2 uvSide = float2((wp.x + wp.z) * _TexScale * 1.1, wp.y * _TexScale * 1.4);

                half3 grassTex = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, uvTop).rgb;
                half3 dirtTex  = SAMPLE_TEXTURE2D(_DirtTex,  sampler_DirtTex,  uvTop * 1.25).rgb;
                half3 stoneTex = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, uvTop * 1.35).rgb;
                half3 sideTex  = SAMPLE_TEXTURE2D(_DirtTex,  sampler_DirtTex,  uvSide).rgb;

                // Chuẩn hóa độ sáng texture màu nước quanh 1.0 để giữ chi tiết nét cọ
                half grassDetail = dot(grassTex, half3(0.33, 0.45, 0.22));
                half dirtDetail  = dot(dirtTex,  half3(0.35, 0.35, 0.30));
                half stoneDetail = dot(stoneTex, half3(0.34, 0.34, 0.32));
                half sideDetail  = dot(sideTex,  half3(0.35, 0.35, 0.30));

                float nBig = Fbm(wp.xz * 0.14 + 3.2);
                float nMed = Fbm(wp.xz * 0.45 + 11.7);

                // 1) Nền cỏ đồng màu nước nhiều sắc độ
                half3 meadow = lerp(_GrassDark.rgb, _GrassLight.rgb, saturate(nBig * 0.85 + nMed * 0.35));
                meadow *= lerp(0.84h, 1.14h, saturate(grassDetail * 1.15h));

                // 2) Sàn đấu lát đá vòng tròn + đất nén ở trung tâm đảo
                float2 rel = wp.xz - _ArenaCenter.xy;
                float dist = length(rel);
                float jitter = (nMed - 0.5) * 1.15;

                // Mặt đá lát chính ở bán kính ~1.8..6.8m + viền đất ấm lan ra tới ~8.6m
                float arenaOuter = 1.0 - smoothstep(6.2, 8.6, dist + jitter);
                float cobbleArea = 1.0 - smoothstep(5.4, 7.1, dist + jitter * 0.7);

                // Đường đất nhỏ dẫn lên làng (-Z), sang trại trái (+X), sang kho phải (-X)
                float pathBack  = exp(-pow((wp.x - 0.4) * 0.48, 2.0)) * smoothstep(-1.0, -5.5, wp.z) * smoothstep(-11.0, -8.0, wp.z);
                float pathLeft  = exp(-pow((wp.z + 0.5) * 0.45, 2.0)) * smoothstep(2.0, 5.0, wp.x) * smoothstep(10.8, 7.5, wp.x);
                float pathRight = exp(-pow((wp.z + 0.8) * 0.45, 2.0)) * smoothstep(-2.0, -5.0, wp.x) * smoothstep(-10.8, -7.5, wp.x);
                float dirtMask = saturate(max(arenaOuter * 0.85, max(pathBack, max(pathLeft, pathRight)) * 0.78));

                // Khảm đá lát đồng tâm
                float mortar, tileVar;
                ArenaStonePattern(rel, mortar, tileVar);

                // Hai vòng viền đá khắc vàng ấm của đấu trường (tại r = 3.8 và r = 6.3)
                float innerRing = 1.0 - smoothstep(0.18, 0.34, abs(dist - 3.7));
                float outerRing = 1.0 - smoothstep(0.22, 0.40, abs(dist - 6.35));
                float ringTrim = max(innerRing * 0.85, outerRing);

                half3 stoneCol = lerp(_StoneLight.rgb * 0.90h, _StoneLight.rgb * 1.08h, (half)tileVar);
                stoneCol = lerp(stoneCol, _RingGold.rgb, (half)(ringTrim * 0.75));
                stoneCol = lerp(stoneCol, _StoneDark.rgb, (half)(mortar * 0.78));
                stoneCol *= lerp(0.84h, 1.14h, saturate(stoneDetail * 1.15h));

                half3 dirtCol = _DirtColor.rgb * lerp(0.82h, 1.16h, saturate(dirtDetail * 1.15h));
                dirtCol *= lerp(0.92h, 1.06h, (half)nMed);

                // Trộn mặt đất: cỏ -> đất nén -> đá lát đấu trường (có rêu/cỏ nhẹ lọt khe để trông tự nhiên)
                half3 topCol = lerp(meadow, dirtCol, (half)(dirtMask * 0.85));
                float stoneBlend = saturate(cobbleArea * (0.84 + 0.16 * ringTrim) - nBig * 0.10);
                topCol = lerp(topCol, stoneCol, (half)stoneBlend);

                // 3) Sườn mép đảo (chỗ mặt nghiêng gần rìa cỏ): chuyển sang cỏ rìa đậm & đất vách
                float upMask = smoothstep(0.42, 0.72, wn.y);
                float steepSoil = 1.0 - smoothstep(-0.15, 0.48, wn.y);
                half3 rimCol = lerp(_CliffGrass.rgb, _SoilColor.rgb, (half)saturate(steepSoil * 0.82 + (1.0 - smoothstep(-4.8, -2.2, wp.y)) * 0.45));
                rimCol *= lerp(0.82h, 1.15h, saturate(sideDetail * 1.15h));

                half3 albedo = lerp(rimCol, topCol, (half)upMask);

                // Ánh sáng URP mềm + đổ bóng thực từ cây/nhà/võ sĩ
                float4 shadowCoord = TransformWorldToShadowCoord(wp);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(wn, mainLight.direction));
                half shadow = mainLight.shadowAttenuation;
                // Ánh sáng bán-toon mềm giữ cảm giác đồ chơi low-poly tươi sáng
                half lit = smoothstep(0.05h, 0.65h, ndl) * shadow;
                half3 ambient = SampleSH(wn) * 0.78h + half3(0.10h, 0.12h, 0.15h);
                half3 color = albedo * (ambient + mainLight.color * lit * 0.72h);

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

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings   { float4 positionCS : SV_POSITION; };
            Varyings DepthVert(Attributes IN) { Varyings O; O.positionCS = TransformObjectToHClip(IN.positionOS.xyz); return O; }
            half4 DepthFrag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
