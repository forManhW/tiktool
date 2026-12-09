Shader "DauTruong/IntroOverlay"
{
    Properties
    {
        _MainTex ("Video Texture", 2D) = "black" {}
        _Mode ("0=Alpha 1=ChromaGreen 2=LumaBlack", Float) = 1
        _Opacity ("Opacity", Range(0, 1)) = 1
        _KeyThreshold ("Key Threshold", Range(0, 1)) = 0.14
        _KeySmooth ("Key Smoothness", Range(0.01, 0.5)) = 0.22
        _Spill ("Green Spill Suppress", Range(0, 1)) = 0.92
        _MaskWatermark ("Mask Gemini Watermark", Float) = 1
        _EdgeFade ("Edge Fade (L,R,B,T)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Mode;
            float _Opacity;
            float _KeyThreshold;
            float _KeySmooth;
            float _Spill;
            float _MaskWatermark;
            float4 _EdgeFade;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                fixed4 raw = tex2D(_MainTex, uv);

                // Đưa về xấp xỉ sRGB để tính tách phông xanh/đen đồng nhất dù dự án dùng Linear color space
                #if !UNITY_COLORSPACE_GAMMA
                    float3 srgb = pow(max(raw.rgb, 0.00001), 1.0 / 2.2);
                #else
                    float3 srgb = raw.rgb;
                #endif

                float3 outSrgb = srgb;
                float alpha = raw.a;

                if (_Mode > 0.5 && _Mode < 1.5)
                {
                    // Mode 1: Chroma Key xanh lá (#00FF00) + khử ánh xanh viền cho khói/tuyết/ánh sáng
                    float maxRB = max(srgb.r, srgb.b);
                    float greenness = srgb.g - maxRB;
                    // Vùng nền xanh đậm (greenness lớn) -> alpha = 0; vật thể / khói -> alpha mượt 0..1
                    float key = smoothstep(_KeyThreshold, _KeyThreshold + _KeySmooth, greenness);
                    alpha = 1.0 - key;

                    // Khử ám xanh (green spill suppression) ở mép khói, tuyết, tia sáng
                    float spillLimit = maxRB * 1.04 + 0.02;
                    float suppressedG = min(srgb.g, spillLimit);
                    float spillAmt = saturate(greenness * 2.5) * _Spill;
                    outSrgb.g = lerp(srgb.g, suppressedG, spillAmt);

                    // Tăng nhẹ độ sáng mép bán trong suốt (khói trắng/tuyết) để khỏi bị xỉn khi khử xanh
                    float lumaBoost = (srgb.g - outSrgb.g) * 0.28;
                    outSrgb = saturate(outSrgb + float3(lumaBoost * 0.85, lumaBoost * 0.5, lumaBoost * 0.95));
                }
                else if (_Mode >= 1.5)
                {
                    // Mode 2: Luma Key nền đen tuyệt đối (cho sấm sét phát sáng), đẩy sáng rìa để không bị viền xám
                    float mx = max(srgb.r, max(srgb.g, srgb.b));
                    alpha = smoothstep(_KeyThreshold, _KeyThreshold + _KeySmooth, mx);
                    float boost = 1.0 / max(alpha, 0.32);
                    outSrgb = saturate(srgb * boost);
                }

                // Ẩn đúng vị trí logo ngôi sao nhỏ của Gemini ở góc phải dưới (không cắt vào chân Thần Đất)
                if (_MaskWatermark > 0.5)
                {
                    float2 dWm = (uv - float2(0.916, 0.120)) / float2(0.038, 0.058);
                    float wmMask = 1.0 - smoothstep(0.75, 1.15, length(dWm));
                    alpha *= (1.0 - wmMask);
                }

                // Làm mềm cạnh tùy chọn (L, R, B, T) để luồng tuyết / vết nứt tan mượt vào sân đấu
                if (_EdgeFade.x > 0.001) alpha *= smoothstep(0.0, _EdgeFade.x, uv.x);
                if (_EdgeFade.y > 0.001) alpha *= smoothstep(0.0, _EdgeFade.y, 1.0 - uv.x);
                if (_EdgeFade.z > 0.001) alpha *= smoothstep(0.0, _EdgeFade.z, uv.y);
                if (_EdgeFade.w > 0.001) alpha *= smoothstep(0.0, _EdgeFade.w, 1.0 - uv.y);

                alpha *= _Opacity * i.color.a;

                #if !UNITY_COLORSPACE_GAMMA
                    float3 finalRgb = pow(max(outSrgb, 0.00001), 2.2);
                #else
                    float3 finalRgb = outSrgb;
                #endif

                return fixed4(finalRgb * i.color.rgb, saturate(alpha));
            }
            ENDCG
        }
    }
}
