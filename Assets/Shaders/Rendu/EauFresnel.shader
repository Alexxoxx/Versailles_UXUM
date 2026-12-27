// S2 — Alex : eau réfléchissante des bassins de Versailles (URP, opaque, compatible WebGL / GLES3).
// - Rides procédurales animées (somme de vagues, normales analytiques) en coordonnées monde :
//   les dalles d'eau mises à l'échelle (Water_1x1, bassins des fontaines) ne s'étirent pas.
// - Fresnel : l'eau reflète le ciel / la ReflectionProbe en vue rasante et laisse voir sa couleur de fond de face.
// - Reflet spéculaire du soleil (lumière principale) avec ombres portées, brouillard URP.
Shader "VersaillesUXUM/EauFresnel"
{
    Properties
    {
        _ShallowColor ("Couleur peu profonde", Color) = (0.30, 0.56, 0.62, 1)
        _DeepColor ("Couleur profonde", Color) = (0.08, 0.20, 0.27, 1)
        _FresnelPower ("Puissance Fresnel", Range(1, 8)) = 4
        _ReflectionStrength ("Force du reflet", Range(0, 1)) = 0.85
        _RippleScale ("Échelle des rides (1/m)", Range(0.05, 2)) = 0.45
        _RippleSpeed ("Vitesse des rides", Range(0, 3)) = 0.9
        _RippleStrength ("Amplitude des rides", Range(0, 1)) = 0.18
        _Smoothness ("Lissé (reflet soleil)", Range(0.5, 1)) = 0.94
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half _FresnelPower;
                half _ReflectionStrength;
                float _RippleScale;
                float _RippleSpeed;
                half _RippleStrength;
                half _Smoothness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogCoord = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // Gradient (d/dx, d/dz) d'une somme de 4 vagues sinusoïdales.
            float2 RippleGradient(float2 uv, float t)
            {
                const float2 d0 = float2(0.80, 0.60), d1 = float2(-0.55, 0.83), d2 = float2(0.20, -0.98), d3 = float2(-0.93, -0.36);
                float2 g = 0;
                g += d0 * 1.00 * cos(dot(d0, uv) * 1.00 + t * 1.00);
                g += d1 * 0.70 * cos(dot(d1, uv) * 1.70 + t * 1.30) * 1.70;
                g += d2 * 0.45 * cos(dot(d2, uv) * 2.90 + t * 1.90) * 2.90;
                g += d3 * 0.25 * cos(dot(d3, uv) * 4.30 + t * 2.60) * 4.30;
                return g;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 nGeom = normalize(i.normalWS);
                float2 g = RippleGradient(i.positionWS.xz * _RippleScale, _Time.y * _RippleSpeed) * _RippleStrength * 0.25;
                float3 nRipple = normalize(float3(-g.x, 1.0, -g.y));
                // Rides uniquement sur la surface horizontale (les flancs des dalles gardent leur normale).
                float3 n = normalize(lerp(nGeom, nRipple, saturate(nGeom.y * 2.0 - 1.0)));

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(dot(n, V));
                half fresnel = saturate(0.04 + 0.96 * pow(1.0 - ndv, _FresnelPower));

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sun = GetMainLight(shadowCoord);
                half shadow = sun.shadowAttenuation * sun.distanceAttenuation;

                // Couleur propre de l'eau (plus claire face au soleil, assombrie à l'ombre).
                half ndl = saturate(dot(n, sun.direction)) * 0.5 + 0.5;
                half3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, ndv) * (sun.color * ndl * (0.55 + 0.45 * shadow) + SampleSH(n));

                // Reflet du ciel / de la ReflectionProbe.
                float3 R = reflect(-V, n);
                half3 env = GlossyEnvironmentReflection(R, 1.0h - _Smoothness, 1.0h);
                half3 col = lerp(body, env, fresnel * _ReflectionStrength);

                // Éclat du soleil.
                float3 H = normalize(sun.direction + V);
                half spec = pow(saturate(dot(n, H)), exp2(10.0 * _Smoothness + 1.0));
                col += sun.color * spec * shadow * 1.6;

                col = MixFog(col, i.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
