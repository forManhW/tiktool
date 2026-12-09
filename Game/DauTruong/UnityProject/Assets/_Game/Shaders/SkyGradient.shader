Shader "DauTruong/SkyGradient"
{
    Properties
    {
        _TopColor ("Zenith Blue", Color) = (0.30, 0.66, 0.96, 1)
        _MidColor ("Sky Mid", Color) = (0.58, 0.84, 1.0, 1)
        _HorizonColor ("Warm Horizon", Color) = (0.90, 0.96, 1.0, 1)
        _BottomColor ("Lower Mist", Color) = (0.76, 0.90, 1.0, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _BottomColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float y = normalize(IN.dir).y;
                half3 c = lerp(_BottomColor.rgb, _HorizonColor.rgb, (half)smoothstep(-0.65, -0.05, y));
                c = lerp(c, _MidColor.rgb, (half)smoothstep(-0.08, 0.22, y));
                c = lerp(c, _TopColor.rgb, (half)smoothstep(0.18, 0.72, y));
                return half4(c, 1.0h);
            }
            ENDHLSL
        }
    }
}
