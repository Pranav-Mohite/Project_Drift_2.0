Shader "Drift/Sun Rays"
{
    Properties
    {
        _Strength ("Strength", Range(0, 3)) = 0.8
        _Reach ("Reach in metres", Range(20, 200)) = 150
        _Focus ("Focus around the sun", Range(1, 16)) = 4
        _Steps ("Steps", Range(8, 64)) = 48
        _PixelSize ("Pixel size", Range(1, 16)) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Blend One One

        Pass
        {
            Name "Sun Rays"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Strength, _Reach, _Focus, _Steps, _PixelSize;

            half4 Frag(Varyings input) : SV_Target
            {
                // Cameras without shadows, like the overlay one, get no rays.
                if (!MainLightShadowsAvailable() || _MainLightShadowParams.w >= 0) return 0;

                // Big pixels: the light in one block is the light at its centre. Same look at any resolution.
                float size = max(1, round(_PixelSize * _ScreenParams.y / 1080));
                float2 block = floor(input.texcoord * _ScreenParams.xy / size);
                float2 centre = (block + 0.5) * size / _ScreenParams.xy;
                float3 direction = normalize(ComputeWorldSpacePosition(centre, 0.5, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos);

                // The depth stays sharp, so trees keep their own outlines.
                float2 uv = input.texcoord;
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif

                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float distance = min(length(world - _WorldSpaceCameraPos), _Reach);

                int steps = (int)_Steps;
                float lit = 0;
                for (int i = 0; i < steps; i++)
                {
                    float3 air = _WorldSpaceCameraPos + direction * distance * (i + 0.5) / steps;
                    lit += MainLightRealtimeShadow(TransformWorldToShadowCoord(air));
                }
                lit = lit / steps * distance / _Reach;

                float towardsSun = saturate(dot(direction, _MainLightPosition.xyz) * 0.5 + 0.5);
                float glow = 0.1 + pow(towardsSun, _Focus);
                return half4(_MainLightColor.rgb * lit * glow * _Strength, 0);
            }
            ENDHLSL
        }
    }
}