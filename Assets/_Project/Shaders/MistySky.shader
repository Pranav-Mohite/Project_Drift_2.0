// The horizon uses the scene's fog colour, so distant land always melts into the sky.
Shader "Drift/Misty Sky"
{
    Properties
    {
        _Top ("Colour overhead", Color) = (0.42, 0.62, 0.82, 1)
        _Mist ("Mist height", Range(0.05, 1)) = 0.45
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Top;
            float _Mist;
            CBUFFER_END

            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(vertex.xyz);
                o.direction = vertex.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = normalize(i.direction);
                // Same pixel size as the painted skies: 1024 across the full circle.
                const float pixel = TWO_PI / 1024;
                float2 angle = (floor(float2(atan2(view.x, view.z), asin(clamp(view.y, -1, 1))) / pixel) + 0.5) * pixel;
                view = float3(sin(angle.x) * cos(angle.y), sin(angle.y), cos(angle.x) * cos(angle.y));
                half3 sky = lerp(unity_FogColor.rgb, _Top.rgb, smoothstep(0, _Mist, view.y));
                float sun = saturate(dot(view, _MainLightPosition.xyz));
                sky += _MainLightColor.rgb * (step(0.9985, sun) * 4 + floor(pow(sun, 16) * 6) / 6 * 0.35);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
