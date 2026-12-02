Shader "MurimRise/SG_InkSlash_Modular"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ink Slash Texture", 2D) = "white" {}
        _PrimaryColor ("Org Primary VFX Color", Color) = (0.22, 0.74, 0.97, 1)
        _AccentColor  ("Org Accent VFX Color", Color)  = (1, 1, 1, 1)
        _InkCore      ("Ink Core Darkness", Range(0, 1)) = 0.25
        _Intensity    ("Emission Intensity", Range(0.5, 4.0)) = 1.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "InkSlashModularForward"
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
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _PrimaryColor;
                half4  _AccentColor;
                half   _InkCore;
                half   _Intensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half luma = dot(tex.rgb, half3(0.299, 0.587, 0.114));
                half3 inkRgb = lerp(_PrimaryColor.rgb * _InkCore, _PrimaryColor.rgb, saturate(luma * 1.4));
                inkRgb = lerp(inkRgb, _AccentColor.rgb, smoothstep(0.65, 0.98, luma)) * _Intensity;
                return half4(inkRgb * IN.color.rgb, tex.a * IN.color.a * _PrimaryColor.a);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
