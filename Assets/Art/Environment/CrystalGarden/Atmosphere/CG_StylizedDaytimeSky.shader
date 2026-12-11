Shader "CrystalGarden/URP/StylizedDaytimeSky"
{
    Properties
    {
        [Header(Sky Gradient)]
        _ZenithColor ("Zenith Color", Color) = (0.16, 0.50, 0.94, 1)
        _MidSkyColor ("Mid Sky Color", Color) = (0.36, 0.74, 0.98, 1)
        _HorizonColor ("Horizon Color", Color) = (0.76, 0.90, 0.98, 1)
        _HorizonWarmTint ("Horizon Warm Tint", Color) = (1.00, 0.94, 0.80, 1)
        _LowerMistColor ("Lower Mist Color", Color) = (0.64, 0.84, 0.96, 1)
        _NadirColor ("Nadir Color", Color) = (0.46, 0.71, 0.90, 1)
        _HorizonExponent ("Horizon Curve", Range(0.2, 1.5)) = 0.55

        [Header(Stylized Cumulus Clouds)]
        _CloudLitColor ("Cloud Lit Color", Color) = (0.99, 0.97, 0.92, 1)
        _CloudShadowColor ("Cloud Shadow Color", Color) = (0.64, 0.79, 0.94, 1)
        _CloudScale ("Cloud Scale", Range(0.5, 4.0)) = 1.35
        _CloudDomeCurvature ("Cloud Dome Curvature", Range(0.08, 0.5)) = 0.22
        _CloudCoverage ("Cloud Coverage Threshold", Range(0.2, 0.8)) = 0.48
        _CloudSoftness ("Cloud Edge Softness", Range(0.05, 0.6)) = 0.28
        _CloudOpacity ("Cloud Opacity", Range(0.0, 1.0)) = 0.90
        _CloudWindSpeed ("Cloud Wind Speed (XY)", Vector) = (0.008, 0.004, 0, 0)

        [Header(Sun and Atmospheric Scatter)]
        [HDR] _SunDiskColor ("Sun Disk Color (HDR)", Color) = (1.75, 1.58, 1.22, 1)
        _SunGlowColor ("Sun Glow Color", Color) = (1.00, 0.93, 0.76, 1)
        _SunSize ("Sun Disk Size", Range(0.005, 0.1)) = 0.032
        _SunHaloIntensity ("Sun Halo Intensity", Range(0.0, 1.0)) = 0.26
        _FallbackSunDir ("Fallback Sun Direction", Vector) = (-0.649, 0.743, -0.162, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "StylizedDaytimeSkyPass"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidSkyColor;
                half4 _HorizonColor;
                half4 _HorizonWarmTint;
                half4 _LowerMistColor;
                half4 _NadirColor;
                float _HorizonExponent;

                half4 _CloudLitColor;
                half4 _CloudShadowColor;
                float _CloudScale;
                float _CloudDomeCurvature;
                float _CloudCoverage;
                float _CloudSoftness;
                float _CloudOpacity;
                float4 _CloudWindSpeed;

                half4 _SunDiskColor;
                half4 _SunGlowColor;
                float _SunSize;
                float _SunHaloIntensity;
                float4 _FallbackSunDir;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm2(float2 p)
            {
                const float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                float v = 0.0;
                float a = 0.55;
                v += a * ValueNoise(p);
                p = mul(rot, p) * 2.04 + float2(17.1, 31.7);
                a *= 0.45;
                v += a * ValueNoise(p);
                return v;
            }

            float Fbm3(float2 p)
            {
                const float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                float v = 0.0;
                float a = 0.52;
                [unroll]
                for (int i = 0; i < 3; i++)
                {
                    v += a * ValueNoise(p);
                    p = mul(rot, p) * 2.03 + float2(13.7, 29.3);
                    a *= 0.48;
                }
                return v;
            }

            float Fbm4(float2 p)
            {
                const float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                float v = 0.0;
                float a = 0.50;
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    v += a * ValueNoise(p);
                    p = mul(rot, p) * 2.02 + float2(19.3, 47.1);
                    a *= 0.50;
                }
                return v;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dir);
                float3 sunDir = (dot(_MainLightPosition.xyz, _MainLightPosition.xyz) > 0.001)
                    ? normalize(_MainLightPosition.xyz)
                    : normalize(_FallbackSunDir.xyz);

                // 1. Seamless Upper + Lower Sky Gradient (no horizon seam, no grey/dark void)
                float yUp = saturate(dir.y);
                half3 upper = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, smoothstep(0.0, 0.34, pow(yUp, _HorizonExponent)));
                upper = lerp(upper, _ZenithColor.rgb, smoothstep(0.18, 0.88, yUp));

                float yDown = saturate(-dir.y);
                half3 lower = lerp(_HorizonColor.rgb, _LowerMistColor.rgb, smoothstep(0.0, 0.28, yDown));
                lower = lerp(lower, _NadirColor.rgb, smoothstep(0.20, 0.85, yDown));

                half3 sky = (dir.y >= 0.0) ? upper : lower;

                // Subtle sunlit horizon mist straddling y = 0
                float sunDot = saturate(dot(dir, sunDir));
                float horizonBand = exp(-abs(dir.y) * 7.5);
                sky = lerp(sky, _HorizonWarmTint.rgb, horizonBand * (0.14 + 0.34 * pow(sunDot, 3.0)));

                // 2. Soft atmospheric sun scatter + sun disk
                float upperMask = smoothstep(-0.08, 0.06, dir.y);
                float halo = (pow(sunDot, 10.0) * _SunHaloIntensity + pow(sunDot, 96.0) * 0.40) * upperMask;
                sky += _SunGlowColor.rgb * halo;

                float cosInner = cos(_SunSize * 0.65);
                float cosOuter = cos(_SunSize * 1.25);
                float sunDisk = smoothstep(cosOuter, cosInner, sunDot) * smoothstep(-0.01, 0.03, dir.y);

                // 3. Zero-texture stylized cumulus clouds on curved dome
                float horizonFade = smoothstep(0.03, 0.24, dir.y);
                half3 cloudCol = _CloudLitColor.rgb;
                float cloudAlpha = 0.0;

                if (horizonFade > 0.001)
                {
                    float2 cloudUV = (dir.xz / max(dir.y + _CloudDomeCurvature, 0.08)) * _CloudScale;
                    float2 drift = _CloudWindSpeed.xy * _Time.y;

                    float warp = Fbm2(cloudUV * 0.60 + drift * 0.50);
                    float baseNoise = Fbm4(cloudUV + drift + (warp - 0.5) * 0.32);
                    float detailNoise = Fbm3(cloudUV * 2.30 - drift * 0.60);

                    float combined = baseNoise * 0.78 + detailNoise * 0.22;
                    float density = saturate((combined - _CloudCoverage) / max(1.0 - _CloudCoverage, 0.01));
                    cloudAlpha = smoothstep(0.0, _CloudSoftness, density) * _CloudOpacity * horizonFade;

                    // Directional sun-lit cloud tops and soft azure undersides
                    float2 sunStep = (sunDir.xz / max(sunDir.y + 0.50, 0.25)) * 0.14;
                    float sunSample = Fbm3(cloudUV + drift + sunStep);
                    float lit = saturate((baseNoise - sunSample) * 2.4 + 0.55 + pow(sunDot, 6.0) * 0.28);

                    cloudCol = lerp(_CloudShadowColor.rgb, _CloudLitColor.rgb, lit);
                    half3 distantMist = lerp(_HorizonColor.rgb, _HorizonWarmTint.rgb, 0.20);
                    cloudCol = lerp(distantMist, cloudCol, lerp(0.55, 1.0, horizonFade));
                }

                // 4. Composite sun + clouds
                sky += _SunDiskColor.rgb * sunDisk * (1.0 - cloudAlpha * 0.82);
                half3 finalCol = lerp(sky, cloudCol, cloudAlpha);

                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
