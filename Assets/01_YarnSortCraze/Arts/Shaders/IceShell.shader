Shader "YarnSortCraze/IceShell"
{
    Properties
    {
        [MainTexture] _MainTex ("Glass", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _MaskTex ("Silhouette (A)", 2D) = "white" {}
        [NoScaleOffset] _CrackTex ("Crack: Arrival (R), Line (G), Edge (B)", 2D) = "black" {}
        _CrackColor ("Crack Color", Color) = (0.97, 1, 1, 0.95)
        _EdgeColor ("Crack Edge Color", Color) = (0.05, 0.36, 0.72, 0.7)
        _CrackFlip ("Crack Flip", Vector) = (1, 1, 0, 0)
        _Reveal ("Reveal", Range(0, 1.05)) = 0
        _RevealFeather ("Reveal Feather", Range(0.01, 0.3)) = 0.06
        _ClearSize ("Clear Size", Vector) = (0.24, 0.2, 0, 0)
        _ClearKeep ("Clear Keep", Range(0, 1)) = 0.3
        _GlowColor ("Glow Color", Color) = (0.75, 0.96, 1, 0.55)
        _Glow ("Glow", Range(0, 1)) = 0
        _SweepStrength ("Sweep Strength", Range(0, 1)) = 0.65
        _SweepPeriod ("Sweep Period", Float) = 3.4
        _SweepDuration ("Sweep Duration", Float) = 0.9
        _SweepWidth ("Sweep Width", Range(0.01, 0.5)) = 0.12
        _Dim ("Dim", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);
            TEXTURE2D(_CrackTex);
            SAMPLER(sampler_CrackTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _CrackColor;
                half4 _EdgeColor;
                float4 _CrackFlip;
                float4 _ClearSize;
                half4 _GlowColor;
                half _Reveal;
                half _RevealFeather;
                half _ClearKeep;
                half _Glow;
                half _SweepStrength;
                float _SweepPeriod;
                float _SweepDuration;
                half _SweepWidth;
                half _Dim;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 crackUV : TEXCOORD1;
                float sweep : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.crackUV = (input.uv - 0.5) * _CrackFlip.xy + 0.5;

                float progress = fmod(_Time.y, _SweepPeriod) / _SweepDuration;
                output.sweep = input.uv.x + input.uv.y * 0.4 - lerp(-0.3, 1.7, progress);
                return output;
            }

            half4 Over(half4 under, half3 color, half alpha)
            {
                return half4(color * alpha, alpha) + under * (1 - alpha);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 glass = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
                half mask = saturate(SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, input.uv).a * 1.2);
                half3 crack = SAMPLE_TEXTURE2D(_CrackTex, sampler_CrackTex, input.crackUV).rgb;

                half shown = saturate((_Reveal - crack.r) / _RevealFeather) * mask;
                half outside = smoothstep(0.6, 1.1, length((input.uv - 0.5) / _ClearSize.xy));
                shown *= lerp(_ClearKeep, 1, outside);

                half4 color = half4(glass.rgb * glass.a, glass.a);
                color = Over(color, _EdgeColor.rgb, crack.b * shown * _EdgeColor.a);
                color = Over(color, _CrackColor.rgb, crack.g * shown * _CrackColor.a);

                half sweep = saturate(1 - abs(input.sweep) / _SweepWidth);
                color.rgb += sweep * sweep * _SweepStrength * mask * 0.6;
                color = Over(color, _GlowColor.rgb, _Glow * _GlowColor.a * mask);
                return half4(color.rgb * (1 - _Dim), color.a);
            }
            ENDHLSL
        }
    }
}
