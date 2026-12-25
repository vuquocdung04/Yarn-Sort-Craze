Shader "YarnSortCraze/IceShards"
{
    Properties
    {
        [MainTexture] _MainTex ("Glass", 2D) = "white" {}
        _RimColor ("Rim Color", Color) = (0.93, 1, 1, 0.9)
        _RimWidth ("Rim Width", Range(0.01, 0.5)) = 0.1
        _Push ("Push", Float) = 0.4
        _Spin ("Spin", Float) = 5
        _Gravity ("Gravity", Float) = 5
        _Shrink ("Shrink", Range(0, 1)) = 0.35
        _Fade ("Fade Start, Fade End", Vector) = (0.16, 0.4, 0, 0)
        _Age ("Age", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor;
                float4 _Fade;
                float _Push;
                float _Spin;
                float _Gravity;
                float _Shrink;
                float _Age;
                half _RimWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 uv : TEXCOORD0;
                float4 piece : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                float progress = saturate(_Age / _Fade.y);
                float2 center = input.piece.xy;
                float2 direction = center / max(length(center), 0.001);

                float angle = input.piece.z * _Spin * _Age;
                float sine;
                float cosine;
                sincos(angle, sine, cosine);

                float2 local = (input.positionOS.xy - center) * (1 - _Shrink * progress);
                local = float2(local.x * cosine - local.y * sine, local.x * sine + local.y * cosine);

                float2 position = center + local;
                position += direction * (input.piece.w * _Push * progress * (2 - progress));
                position.y -= 0.5 * _Gravity * _Age * _Age;

                Varyings output;
                output.positionCS = TransformObjectToHClip(float3(position, input.positionOS.z));
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 glass = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv.xy);
                half rim = saturate((input.uv.z - 1 + _RimWidth) / _RimWidth) * _RimColor.a;
                half fade = 1 - smoothstep(_Fade.x, _Fade.y, _Age);
                half3 color = lerp(glass.rgb, _RimColor.rgb, rim);
                half alpha = glass.a * fade;
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
