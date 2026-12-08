// Shader caricatura de WINGMEN para URP:
// luz en dos tonos (iluminado / sombra) con borde duro, brillo de contorno (rim),
// emisión para neones y un contorno negro opcional (casco invertido).
Shader "WINGMEN/Toon"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Textura (patrón)", 2D) = "white" {}
        _ShadowTint ("Color de la sombra", Color) = (0.55, 0.5, 0.7, 1)
        _ShadowEdge ("Dureza de la sombra", Range(0.001, 0.5)) = 0.04
        _RimColor ("Color del brillo de contorno", Color) = (1, 0.9, 0.8, 1)
        _RimStrength ("Fuerza del brillo de contorno", Range(0, 1)) = 0.25
        _RimPower ("Ancho del brillo de contorno", Range(0.5, 8)) = 3
        [HDR] _EmissionColor ("Emisión", Color) = (0, 0, 0, 1)
        _OutlineColor ("Color del contorno", Color) = (0.08, 0.05, 0.07, 1)
        _OutlineWidth ("Grosor del contorno (pixeles)", Range(0, 6)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half _ShadowEdge;
            half4 _RimColor;
            half _RimStrength;
            half _RimPower;
            half4 _EmissionColor;
            half4 _OutlineColor;
            half _OutlineWidth;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardToon"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 _AmbienteToon;
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogCoord = ComputeFogFactor(p.positionCS.z);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half Banda(half ndl)
            {
                return smoothstep(0.0, _ShadowEdge, ndl);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half3 baseColor = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;

                // Luz ambiente (la pone el componente Ambiente de la escena)
                half3 color = baseColor * _AmbienteToon.rgb * lerp(0.75, 1.0, n.y * 0.5 + 0.5);

                // Luz principal (la luna) en dos tonos
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light luzPrincipal = GetMainLight(shadowCoord);
                half lit = Banda(dot(n, luzPrincipal.direction)) * luzPrincipal.shadowAttenuation;
                color += baseColor * luzPrincipal.color * lerp(_ShadowTint.rgb * 0.25, 1.0, lit);

                // Luces del restaurante
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint cuantas = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(cuantas)
                    Light luz = GetAdditionalLight(lightIndex, i.positionWS);
                    half atenuacion = luz.distanceAttenuation * luz.shadowAttenuation;
                    half banda = Banda(dot(n, luz.direction));
                    color += baseColor * luz.color * atenuacion * lerp(_ShadowTint.rgb * 0.35, 1.0, banda);
                LIGHT_LOOP_END
                #endif

                // Brillo de contorno: le da volumen "de caricatura"
                half rim = pow(saturate(1.0 - dot(n, v)), _RimPower);
                color += _RimColor.rgb * smoothstep(0.45, 0.55, rim) * _RimStrength;

                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogCoord);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogCoord : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float4 pos = TransformObjectToHClip(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                float2 dir = TransformWorldToHClipDir(normalWS).xy;
                float len = length(dir);
                if (len > 1e-5 && _OutlineWidth > 0)
                    pos.xy += (dir / len) * (_OutlineWidth * 2.0 / _ScreenParams.xy) * pos.w;
                o.positionCS = pos;
                o.fogCoord = ComputeFogFactor(pos.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_OutlineWidth <= 0) discard;
                return half4(MixFog(_OutlineColor.rgb, i.fogCoord), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
