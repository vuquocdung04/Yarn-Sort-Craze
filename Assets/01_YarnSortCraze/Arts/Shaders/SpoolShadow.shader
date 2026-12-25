Shader "YarnSortCraze/SpoolShadow"
{
    Properties
    {
        _Color ("Color", Color) = (0.2, 0.36, 0.5, 0.3)
        _PlaneY ("Plane Y", Float) = 0
        _Direction ("Direction", Vector) = (-0.35, -1, -0.15, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            Stencil
            {
                Ref 64
                ReadMask 64
                WriteMask 64
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _PlaneY;
                float4 _Direction;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float height = max(positionWS.y - _PlaneY, 0);
                positionWS += _Direction.xyz * (height / max(-_Direction.y, 0.001));
                return TransformWorldToHClip(positionWS);
            }

            half4 Frag() : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
