Shader "YarnSortCraze/SpoolToon"
{
    Properties
    {
        [MainTexture] _MainTex ("Palette", 2D) = "white" {}
        [MainColor] _Color ("Color", Color) = (1, 1, 1, 1)
        _Shade1 ("Shade 1", Color) = (0.86, 0.82, 0.84, 1)
        _Shade2 ("Shade 2", Color) = (0.66, 0.6, 0.63, 1)
        _ShadeParams ("Step 1, Feather 1, Step 2, Feather 2", Vector) = (1, 0.4, 1, 0.8)
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.2)) = 0
        _OutlineDepth ("Outline Depth", Range(0, 1)) = 0
        _UvMoveSpeed ("UV Scroll", Float) = 0
        _Dim ("Dim", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Color;
            half4 _Shade1;
            half4 _Shade2;
            half4 _ShadeParams;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineDepth;
            float _UvMoveSpeed;
            half _Dim;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float2 uv : TEXCOORD1;
        };
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex) + frac(_Time.y * _UvMoveSpeed);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb;
                half halfLambert = dot(normalize(input.normalWS), GetMainLight().direction) * 0.5 + 0.5;
                half shade1 = saturate((_ShadeParams.x - halfLambert) / max(_ShadeParams.y, 0.001));
                half shade2 = saturate((_ShadeParams.z - halfLambert) / max(_ShadeParams.w, 0.001));
                half3 tint = lerp(_Color.rgb, lerp(_Shade1.rgb, _Shade2.rgb, shade2), shade1);
                return half4(albedo * tint * (1 - _Dim), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(positionWS + normalWS * _OutlineWidth - UNITY_MATRIX_V[2].xyz * _OutlineDepth);
                output.normalWS = normalWS;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(_OutlineWidth - 0.0001);
                return half4(_OutlineColor.rgb * (1 - _Dim), 1);
            }
            ENDHLSL
        }
    }
}
