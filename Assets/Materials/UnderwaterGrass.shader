Shader "Undertow/UnderwaterGrass"
{
    Properties
    {
        [Header(Look)]
        [MainTexture] _BaseMap ("Sprite (optional)", 2D) = "white" {}
        _RootColor ("Root Color", Color) = (0.02, 0.10, 0.08, 1)
        _TipColor ("Tip Color", Color) = (0.12, 0.50, 0.32, 1)
        _ColorVariation ("Color Variation", Range(0, 1)) = 0.35
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5

        [Header(Underwater sway)]
        _SwayAmount ("Sway Amount", Range(0, 1)) = 0.28
        _SwaySpeed ("Sway Speed", Range(0, 5)) = 0.9
        _WaveScale ("Wave Scale", Range(0, 2)) = 0.25
        _CurrentDirection ("Current Direction (X, Z)", Vector) = (1, 0.4, 0, 0)

        [Header(Player)]
        _PushStrength ("Push Strength", Range(0, 3)) = 1.1
        _WakeStrength ("Wake Strength", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _RootColor;
            half4 _TipColor;
            float4 _CurrentDirection;
            half _ColorVariation;
            half _Cutoff;
            float _SwayAmount;
            float _SwaySpeed;
            float _WaveScale;
            float _PushStrength;
            float _WakeStrength;
        CBUFFER_END

        // Set globally by GrassPusher.cs
        float4 _GrassPlayerPos;   // xyz = player feet, w = push radius (0 = no player)
        float4 _GrassPlayerTrail; // xyz = point that lags behind the player

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float2 uv         : TEXCOORD0; // y = 0 at the root, 1 at the tip
            float4 root       : TEXCOORD1; // xyz = root position, w = random 0-1
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS   : TEXCOORD1;
            float4 uv         : TEXCOORD2; // xy = sprite uv, z = height, w = random
            float  fogFactor  : TEXCOORD3;
        };

        float3 BendGrass(float3 positionWS, float3 rootWS, float t, float random)
        {
            // --- Player: find the closest point on the line player -> trail ---
            float influence = 0;
            float2 push = 0;
            float2 wake = 0;

            if (_GrassPlayerPos.w > 0.001)
            {
                float3 toTrail = _GrassPlayerTrail.xyz - _GrassPlayerPos.xyz;
                float2 toRoot = rootWS.xz - _GrassPlayerPos.xz;
                float along = saturate(dot(toRoot, toTrail.xz) / max(dot(toTrail.xz, toTrail.xz), 0.0001));

                float3 closest = _GrassPlayerPos.xyz + toTrail * along;
                float2 away = rootWS.xz - closest.xz;
                float dist = length(away);

                influence = saturate(1.0 - dist / _GrassPlayerPos.w);
                influence = influence * influence * (3.0 - 2.0 * influence);
                influence *= saturate(1.0 - abs(rootWS.y - closest.y) / 3.0); // Ignore other floors

                push = away / max(dist, 0.001) * influence * _PushStrength;
                wake = -toTrail.xz * influence * _WakeStrength; // Water dragged behind the player
            }

            // --- Slow current. The tip lags behind the root, like seaweed ---
            float2 dir = _CurrentDirection.xy / max(length(_CurrentDirection.xy), 0.001);
            float2 side = float2(-dir.y, dir.x);
            float phase = _Time.y * _SwaySpeed - dot(rootWS.xz, dir) * _WaveScale - t * 1.4 + random * 1.5;

            float2 sway = dir * (sin(phase) + 0.35 * sin(phase * 2.3 + random * 6.28) + 0.3);
            sway += side * 0.5 * sin(phase * 0.7 + random * 6.28);
            sway *= _SwayAmount;

            // --- Bend: root stays fixed, tip moves the most, length is preserved ---
            float height = max(positionWS.y - rootWS.y, 0.0);
            float2 bend = (sway * height + push + wake) * t * t;
            float bendLength = length(bend);
            float maxBend = height * 0.92;
            bend *= min(1.0, maxBend / max(bendLength, 0.0001));

            positionWS.xz += bend;
            positionWS.y = rootWS.y + sqrt(max(height * height - dot(bend, bend), 0.0));
            return positionWS;
        }

        Varyings GrassVertex(Attributes input)
        {
            Varyings output = (Varyings)0;

            float3 rootWS = TransformObjectToWorld(input.root.xyz);
            float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            positionWS = BendGrass(positionWS, rootWS, input.uv.y, input.root.w);

            output.positionWS = positionWS;
            output.positionCS = TransformWorldToHClip(positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), input.uv.y, input.root.w);
            output.fogFactor = ComputeFogFactor(output.positionCS.z);
            return output;
        }

        half4 SampleGrass(Varyings input)
        {
            half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy);
            clip(tex.a - _Cutoff);

            half3 tint = lerp(_RootColor.rgb, _TipColor.rgb, input.uv.z);
            tint *= 1.0 - _ColorVariation * input.uv.w;
            return half4(tex.rgb * tint, 1);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassVertex
            #pragma fragment GrassFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Soft lighting: thin blades let light through, so they never go fully black
            half3 GrassLight(Light light, half3 normalWS)
            {
                half facing = abs(dot(normalWS, light.direction));
                return light.color * (light.distanceAttenuation * light.shadowAttenuation) * lerp(0.45, 1.0, facing);
            }

            half4 GrassFragment(Varyings input) : SV_Target
            {
                half4 albedo = SampleGrass(input);
                half3 normalWS = normalize(input.normalWS);
                half4 shadowMask = half4(1, 1, 1, 1);

                // Used by the Forward+ light loop below
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = float4(inputData.normalizedScreenSpaceUV, 0, 1);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif

                half3 lighting = SampleSH(half3(0, 1, 0));
                lighting += GrassLight(GetMainLight(shadowCoord, input.positionWS, shadowMask), normalWS);

                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();

                    #if USE_FORWARD_PLUS
                    for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                    {
                        lighting += GrassLight(GetAdditionalLight(dirIndex, input.positionWS, shadowMask), normalWS);
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(lightCount)
                        lighting += GrassLight(GetAdditionalLight(lightIndex, input.positionWS, shadowMask), normalWS);
                    LIGHT_LOOP_END
                #endif

                half3 color = MixFog(albedo.rgb * lighting, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassVertex
            #pragma fragment DepthFragment

            half DepthFragment(Varyings input) : SV_Target
            {
                SampleGrass(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // Needed by the SSAO feature in PC_Renderer
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassVertex
            #pragma fragment DepthNormalsFragment

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                SampleGrass(input);
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}