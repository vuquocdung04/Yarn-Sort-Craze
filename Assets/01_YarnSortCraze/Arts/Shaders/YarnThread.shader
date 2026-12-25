Shader "YarnSortCraze/YarnThread"
{
    Properties
    {
        _Beads ("Beads Per Unit", Float) = 13.5
        _Slant ("Bead Slant", Range(-1, 1)) = 0.55
        _Groove ("Groove Darkness", Range(0, 1)) = 0.8
        _Bump ("Edge Bump", Range(0, 0.5)) = 0.2
        _Edge ("Edge Darkness", Range(0, 1)) = 0.8
        _Highlight ("Highlight", Range(0, 1)) = 0.2
        _Shadow ("Shadow Alpha", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Beads;
                half _Slant;
                half _Groove;
                half _Bump;
                half _Edge;
                half _Highlight;
                half _Shadow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half across = input.uv.y;
                half edge = abs(across);

                if (input.color.a < 0.5)
                    return half4(0.02, 0.03, 0.08, _Shadow * (1 - smoothstep(0.35, 1, edge)));

                half bead = frac(input.uv.x * _Beads + across * _Slant * 0.5) * 2 - 1;
                half groove = bead * bead;
                half border = 1 - _Bump * groove;
                half softness = max(fwidth(input.uv.y), 0.001);
                half alpha = saturate((border - edge) / softness + 0.5);

                half3 color = input.color.rgb;
                half3 deep = color * color * 0.4 + color * 0.08;
                half dark = saturate(groove * groove * _Groove + edge * edge * edge * _Edge);
                half2 spot = half2(bead * 0.8 + 0.1, across * 1.3 - 0.35);
                half shine = saturate(1 - dot(spot, spot));
                half3 result = lerp(color, deep, dark) + shine * shine * _Highlight * (color * 0.7 + 0.15);
                return half4(result, alpha);
            }
            ENDHLSL
        }
    }
}
