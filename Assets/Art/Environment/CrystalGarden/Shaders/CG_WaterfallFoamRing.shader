Shader "CrystalGarden/URP/WaterfallFoamRing"
{
    Properties
    {
        _FoamColor ("Foam Color", Color) = (0.90, 0.98, 1.00, 0.88)
        _TurquoiseTint ("Turquoise Edge Tint", Color) = (0.28, 0.88, 0.95, 0.55)
        _Normal01 ("Noise Normal Map", 2D) = "bump" {}
        _RippleSpeed ("Ripple Speed", Float) = 1.1
        _NoiseTiling ("Noise Tiling", Float) = 3.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+4"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardFoamRing"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float  fogFactor   : TEXCOORD1;
            };

            TEXTURE2D(_Normal01); SAMPLER(sampler_Normal01);

            CBUFFER_START(UnityPerMaterial)
                half4 _FoamColor;
                half4 _TurquoiseTint;
                float _RippleSpeed;
                float _NoiseTiling;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv * 2.0 - 1.0;
                float r = length(centered);
                float angle = atan2(centered.y, centered.x);

                float t = _Time.y * _RippleSpeed;
                float2 noiseUV = float2(angle * 0.32, r * _NoiseTiling - t);
                half3 n = UnpackNormal(SAMPLE_TEXTURE2D(_Normal01, sampler_Normal01, noiseUV));
                float nVal = saturate(n.x * 0.5 + 0.5);

                // Bright dense impact core + expanding foamy ripple ring
                float core = smoothstep(0.55, 0.08, r);
                float ringWave = sin((r * 9.0 - t * 3.5) + nVal * 2.4) * 0.5 + 0.5;
                float ring = smoothstep(0.95, 0.25, r) * smoothstep(0.45, 0.82, ringWave * (0.65 + 0.35 * nVal));
                float outerFade = smoothstep(1.0, 0.65, r);

                float foamMask = saturate(core * 0.92 + ring * 0.62);
                half3 rgb = lerp(_TurquoiseTint.rgb, _FoamColor.rgb, saturate(core + ring * 0.75));
                float alpha = saturate(foamMask * _FoamColor.a) * outerFade;

                rgb = MixFog(rgb, IN.fogFactor);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
