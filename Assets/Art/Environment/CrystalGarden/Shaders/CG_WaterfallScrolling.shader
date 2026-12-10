Shader "CrystalGarden/URP/WaterfallScrolling"
{
    Properties
    {
        _TopColor ("Top Water Color", Color) = (0.28, 0.86, 0.94, 0.84)
        _BaseColor ("Base Water Color", Color) = (0.14, 0.72, 0.84, 0.78)
        _FoamColor ("Foam Color", Color) = (0.92, 0.99, 1.00, 0.96)
        _Normal01 ("Normal Map 1", 2D) = "bump" {}
        _Normal02 ("Normal Map 2", 2D) = "bump" {}
        _Tiling1 ("Tiling 1 (XY)", Vector) = (1.8, 3.0, 0, 0)
        _Tiling2 ("Tiling 2 (XY)", Vector) = (2.6, 4.5, 0, 0)
        _ScrollSpeed1 ("Scroll Speed 1", Float) = 1.35
        _ScrollSpeed2 ("Scroll Speed 2", Float) = 1.95
        _FoamStrength ("Foam Strength", Range(0, 1.5)) = 0.85
        _EdgeSoftness ("Horizontal Edge Softness", Range(0.02, 0.35)) = 0.14
        _SpecularColor ("Specular Tint", Color) = (0.85, 0.98, 1.0, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+5"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardUnlitWaterfall"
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            TEXTURE2D(_Normal01); SAMPLER(sampler_Normal01);
            TEXTURE2D(_Normal02); SAMPLER(sampler_Normal02);

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _BaseColor;
                half4 _FoamColor;
                float4 _Tiling1;
                float4 _Tiling2;
                float _ScrollSpeed1;
                float _ScrollSpeed2;
                float _FoamStrength;
                float _EdgeSoftness;
                half4 _SpecularColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y;

                // Dual scrolling UV layers moving downward (v=1 at top lip, v=0 at bottom plunge)
                float2 uv1 = uv * _Tiling1.xy + float2(0.0, t * _ScrollSpeed1);
                float2 uv2 = uv * _Tiling2.xy + float2(0.17, t * _ScrollSpeed2);

                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_Normal01, sampler_Normal01, uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_Normal02, sampler_Normal02, uv2));
                half3 blendedN = normalize(half3(n1.xy + n2.xy, 1.4));

                // Vertical bright water streaks derived from dual normal perturbations + ridged sine bands
                float streak = saturate((n1.x * 0.5 + 0.5) * 0.55 + (n2.y * 0.5 + 0.5) * 0.45);
                float bands = sin(uv.x * 26.0 + n1.x * 3.5) * 0.5 + 0.5;
                float verticalFoam = smoothstep(0.52, 0.84, streak * 0.72 + bands * 0.38) * 0.72;

                // Lip crest foam near top (uv.y > 0.84) and plunge splash foam near water entry (uv.y < 0.24)
                float lipFoam = smoothstep(0.80, 0.96, uv.y) * 0.85;
                float plungeFoam = smoothstep(0.28, 0.05, uv.y) * 0.95;
                float totalFoam = saturate((verticalFoam + lipFoam + plungeFoam) * _FoamStrength);

                // Base gradient from sunlit crest to richer turquoise core
                half4 waterCol = lerp(_BaseColor, _TopColor, saturate(uv.y * 0.75 + 0.25));

                // Simple directional sunlit highlight without SceneDepth dependency
                Light mainLight = GetMainLight();
                float3 N = normalize(IN.normalWS + float3(blendedN.x * 0.35, blendedN.y * 0.2, 0.0));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 H = normalize(mainLight.direction + V);
                float ndotl = saturate(dot(N, mainLight.direction) * 0.5 + 0.5);
                float spec = pow(saturate(dot(N, H)), 24.0) * 0.45;
                float fresnel = pow(1.0 - saturate(abs(dot(N, V))), 2.5) * 0.25;

                half3 litWater = waterCol.rgb * (0.76 + 0.36 * ndotl * mainLight.color) + _SpecularColor.rgb * (spec + fresnel);
                half3 finalRgb = lerp(litWater, _FoamColor.rgb, totalFoam);

                // Soft organic horizontal edge feather + gentle top/bottom fade
                float edgeNoise = (n1.x * 0.04);
                float edgeX = smoothstep(0.0, _EdgeSoftness, uv.x + edgeNoise) * smoothstep(0.0, _EdgeSoftness, 1.0 - uv.x - edgeNoise);
                float topFade = smoothstep(1.0, 0.93, uv.y);
                float botFade = smoothstep(0.0, 0.09, uv.y);
                float alpha = saturate(lerp(waterCol.a, _FoamColor.a, totalFoam)) * edgeX * topFade * botFade;

                finalRgb = MixFog(finalRgb, IN.fogFactor);
                return half4(finalRgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
