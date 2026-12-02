Shader "MurimRise/URP_InkWashVFX"
{
    Properties
    {
        _MainTex ("Brush Texture", 2D) = "white" {}
        _CoreColor ("Core Glow Color", Color) = (0.96, 0.80, 0.44, 1)
        _InkEdgeColor ("Ink Edge Color", Color) = (0.09, 0.08, 0.08, 1)
        _Intensity ("Emission Intensity", Range(0.5, 4.0)) = 1.6
        _Dissolve ("Ink Dissolve", Range(0, 1)) = 0.0
        _EdgeWidth ("Ink Edge Width", Range(0.02, 0.45)) = 0.16
        _ScrollSpeed ("UV Scroll Speed", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+50"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "MurimInkWashVFX"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _CoreColor;
                half4  _InkEdgeColor;
                half   _Intensity;
                half   _Dissolve;
                half   _EdgeWidth;
                float4 _ScrollSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex) + _Time.y * _ScrollSpeed.xy;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half mask = tex.a * max(tex.r, max(tex.g, tex.b));

                // Organic ink-wash dissolve from outer dry-brush bristles inward
                half alpha = smoothstep(_Dissolve, _Dissolve + 0.14, mask);
                half coreFactor = smoothstep(_Dissolve + _EdgeWidth * 0.35, _Dissolve + _EdgeWidth + 0.25, mask);

                half3 rgb = lerp(_InkEdgeColor.rgb, _CoreColor.rgb * _Intensity, coreFactor) * IN.color.rgb;
                half finalAlpha = alpha * IN.color.a * _CoreColor.a;
                clip(finalAlpha - 0.01);
                return half4(rgb, finalAlpha);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
