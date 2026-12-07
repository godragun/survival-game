Shader "LastSignal/URPWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.14, 0.72, 0.78, 0.78)
        _DeepColor ("Deep Color", Color) = (0.03, 0.24, 0.44, 0.94)
        _FoamColor ("Foam Color", Color) = (0.94, 0.98, 1.0, 0.90)
        _BaseMap ("Water Surface Texture", 2D) = "white" {}
        _BumpMap ("Water Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 0.65
        _Tiling ("Texture Tiling", Float) = 95.0
        _DepthMaxDistance ("Depth Gradient Distance", Float) = 3.8
        _FoamDistance ("Shoreline Foam Distance", Float) = 1.05
        _FoamCutoff ("Foam Cutoff", Range(0.05, 0.95)) = 0.36
        _WaveSpeed ("Wave Speed", Float) = 0.95
        _WaveHeight ("Wave Height", Float) = 0.055
        _WaveFreq ("Wave Frequency", Float) = 0.32
        _Smoothness ("Smoothness", Range(0, 1)) = 0.90
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float4 _BaseMap_ST;
                float _BumpScale;
                float _Tiling;
                float _DepthMaxDistance;
                float _FoamDistance;
                float _FoamCutoff;
                float _WaveSpeed;
                float _WaveHeight;
                float _WaveFreq;
                float _Smoothness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);

                float t = _Time.y * _WaveSpeed;
                float wave1 = sin(posWS.x * _WaveFreq + t);
                float wave2 = cos(posWS.z * (_WaveFreq * 1.25) - t * 0.85);
                float wave3 = sin((posWS.x + posWS.z) * (_WaveFreq * 0.7) + t * 1.2);
                posWS.y += (wave1 * 0.45 + wave2 * 0.35 + wave3 * 0.20) * _WaveHeight;

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.uv = posWS.xz * (_Tiling / 440.0);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 screenUV = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneLinearDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterLinearDepth = IN.screenPos.w;
                float depthDiff = max(0.0, sceneLinearDepth - waterLinearDepth);

                float depthT = saturate(depthDiff / max(0.05, _DepthMaxDistance));
                half4 waterColor = lerp(_ShallowColor, _DeepColor, depthT);

                // Dual scrolling water surface & normal ripples
                float t = _Time.y;
                float2 uvA = IN.uv + float2(t * 0.022, t * 0.015);
                float2 uvB = IN.uv * 1.35 + float2(-t * 0.018, t * 0.024);

                half3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvA), _BumpScale);
                half3 nB = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvB), _BumpScale * 0.85);
                half3 worldNormal = normalize(half3(nA.x + nB.x, 1.0, nA.y + nB.y));

                half surfaceNoise = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvA).r * 0.6
                                  + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvB).g * 0.4;

                // Lighting & Sun Specular
                Light mainLight = GetMainLight();
                float3 viewDir = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float ndotl = saturate(dot(worldNormal, mainLight.direction));
                float specPower = lerp(32.0, 220.0, _Smoothness);
                float spec = pow(saturate(dot(worldNormal, halfVec)), specPower) * 0.85;
                float fresnel = pow(1.0 - saturate(dot(worldNormal, viewDir)), 3.5);

                half3 litRgb = waterColor.rgb * (0.48 + 0.52 * ndotl * mainLight.color)
                             + mainLight.color * spec
                             + half3(0.45, 0.72, 0.88) * fresnel * 0.35;

                // Animated shoreline foam & surf rings where water meets beaches/rocks
                float shoreMask = 1.0 - saturate(depthDiff / max(0.05, _FoamDistance));
                float surfPulse = 0.5 + 0.5 * sin(depthDiff * 11.0 - t * 2.6);
                float foamNoise = saturate(surfaceNoise * 0.85 + surfPulse * 0.35);
                float foamAlpha = smoothstep(_FoamCutoff * (1.0 - shoreMask * 0.75), _FoamCutoff + 0.15, shoreMask * foamNoise * 1.45);
                foamAlpha = saturate(foamAlpha + pow(shoreMask, 3.0) * 0.85);

                half3 finalRgb = lerp(litRgb, _FoamColor.rgb, foamAlpha * _FoamColor.a);
                half finalAlpha = saturate(lerp(waterColor.a, 0.96, foamAlpha));
                finalRgb = MixFog(finalRgb, IN.fogFactor);

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
