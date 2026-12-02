Shader "MurimRise/URP_3D_LitSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 3)) = 1.2
        _RimColor ("Qi / Lantern Rim Color", Color) = (0.85, 0.72, 0.45, 0.35)
        _RimPower ("Rim Tightness", Range(0.5, 6)) = 2.5
        _HitFlash ("Hit Flash Amount", Range(0, 1)) = 0
        _HitFlashColor ("Hit Flash Color", Color) = (1, 0.96, 0.88, 1)
        _AuraGlow ("Realm Aura Emission", Color) = (0, 0, 0, 0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.08
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "MurimLitSpriteForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float4 color       : COLOR;
                float3 positionWS  : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float3 tangentWS   : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
                float  fogFactor   : TEXCOORD5;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half   _BumpScale;
                half4  _RimColor;
                half   _RimPower;
                half   _HitFlash;
                half4  _HitFlashColor;
                half4  _AuraGlow;
                half   _Cutoff;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;

                // Sprite quad sits upright facing camera (-Z normal in local space)
                float3 nOS = length(IN.normalOS) > 0.001 ? IN.normalOS : float3(0, 0, -1);
                float3 tOS = length(IN.tangentOS.xyz) > 0.001 ? IN.tangentOS.xyz : float3(1, 0, 0);
                float3 nWS = normalize(TransformObjectToWorldNormal(nOS));
                float3 tWS = normalize(TransformObjectToWorldDir(tOS));
                float3 bWS = normalize(cross(nWS, tWS));

                OUT.normalWS = nWS;
                OUT.tangentWS = tWS;
                OUT.bitangentWS = bWS;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                clip(tex.a - _Cutoff);

                // Sample tangent-space normal map for dynamic lantern & Qi lighting across robes
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                float3x3 tbn = float3x3(normalize(IN.tangentWS), normalize(IN.bitangentWS), normalize(IN.normalWS));
                float3 N = normalize(mul(normalTS, tbn));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Ensure normal faces the camera side even when sprite is flipped horizontally via negative X scale
                if (dot(N, V) < 0) N = -N;

                // Ambient spherical harmonics (cool misty Murim twilight fill)
                half3 ambient = SampleSH(N) * 0.65 + half3(0.22, 0.25, 0.30);

                // Main directional light (wrapped half-Lambert for crisp manhwa cel warmth)
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(N, mainLight.direction) * 0.55 + 0.45);
                half3 lit = ambient + mainLight.color * (NdotL * 0.85);

                // Additional 3D URP point lights (arena paper lanterns & dynamic Qi bursts!)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                    half addNdotL = saturate(dot(N, addLight.direction) * 0.65 + 0.35);
                    half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    lit += addLight.color * (addNdotL * atten * 1.35);
                LIGHT_LOOP_END

                // Subtle manhwa rim glow
                half rim = pow(1.0 - saturate(dot(N, V)), _RimPower);
                half3 finalRgb = tex.rgb * lit + _RimColor.rgb * (rim * _RimColor.a) + _AuraGlow.rgb * _AuraGlow.a;

                // Crisp hit flash override
                finalRgb = lerp(finalRgb, _HitFlashColor.rgb, _HitFlash);

                // Atmospheric valley mist fog
                finalRgb = MixFog(finalRgb, IN.fogFactor);
                return half4(finalRgb, tex.a);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
