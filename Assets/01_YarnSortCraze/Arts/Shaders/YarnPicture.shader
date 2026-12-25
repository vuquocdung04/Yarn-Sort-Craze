Shader "YarnSortCraze/YarnPicture"
{
    Properties
    {
        _MainTex ("Colors", 2D) = "white" {}
        [NoScaleOffset] _PullTex ("Column Pull (Row, Progress)", 2D) = "black" {}
        _ViewRows ("View Rows", Float) = 80
        _Fringe ("Fringe Rows", Float) = 0.55
        _Arch ("Stitch Arch", Range(0, 1)) = 0.45
        _Volume ("Volume", Range(0, 2)) = 1
        _Crease ("Crease Darkness", Range(0, 1)) = 0.75
        _Highlight ("Highlight", Range(0, 1)) = 0.12
        _Fiber ("Fiber", Range(0, 0.5)) = 0.07
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "False" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        ColorMask [_ColorMask]

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D_float _PullTex;
            float _ViewRows;
            float _Fringe;
            float _Arch;
            half _Volume;
            half _Crease;
            half _Highlight;
            half _Fiber;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            half3 Shade(half3 color, half3 normal, half crease)
            {
                half light = dot(normal, normalize(half3(-0.45, 0.55, 0.75)));
                half3 deep = color * color * 0.55 + color * 0.12;
                half3 result = lerp(deep, color, saturate(1 - _Crease * crease));
                result *= 1 + (light - 0.72) * 0.55 * _Volume;
                half shine = saturate(light);
                shine *= shine;
                shine *= shine;
                return result + shine * shine * _Highlight * (color * 0.75 + 0.12) * (1 - crease);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw;
                float x = input.uv.x * size.x;
                float column = (floor(x) + 0.5) / size.x;
                float across = frac(x) - 0.5;
                float side = abs(across);
                float2 pull = tex2Dlod(_PullTex, float4(column, 0.5, 0, 0)).rg;
                float row = input.uv.y * (_ViewRows + _Fringe) - _Fringe;

                float2 loop = float2(across, row * 0.5 / _Fringe);
                float ring = length(loop);

                if (row < 0.12 * _Fringe || ring < 0.2)
                {
                    half4 bottom = tex2Dlod(_MainTex, float4(column, 0.5 / size.y, 0, 0));
                    clip(bottom.a - 0.5);
                    clip(0.5 - ring);
                    half3 loopColor = bottom.rgb;
                    half tube = (ring - 0.34) / 0.16;
                    half2 outward = loop / max(ring, 0.001);
                    half3 loopNormal = normalize(half3(outward * clamp(tube, -1, 1), 0.8));
                    half hole = 1 - smoothstep(0.12, 0.24, ring);
                    half3 shaded = Shade(loopColor, loopNormal, saturate(tube * tube));
                    return half4(lerp(shaded, loopColor * loopColor * 0.12 + 0.012, hole), 1);
                }

                float y = row + side * side * 4 * _Arch;
                float above = y - pull.x;
                half tear = above >= 0 && pull.y > 0 ? 1 - smoothstep(0, 0.45, above) : 0;
                y += above >= 0 ? pull.y : 0;
                clip(size.y - y);

                half4 color = tex2Dlod(_MainTex, float4(column, (floor(y) + 0.5) / size.y, 0, 0));
                clip(color.a - 0.5);

                float along = frac(y);
                float lean = lerp(0.29, 0.21, along);
                half tubeWidth = side < lean ? lean : 0.5 - lean;
                half profile = (side - lean) / tubeWidth;
                half bulge = along * 2 - 1;

                half3 normal = normalize(half3(profile * sign(across) * 0.85, bulge * 0.55, 0.75));

                half seam = smoothstep(0.55, 1, abs(profile));
                half joint = smoothstep(0.62, 1, abs(bulge));
                half notch = (1 - smoothstep(0.02, 0.17, side)) * (1 - smoothstep(0.1, 0.55, along));
                half crease = saturate(seam * 0.6 + joint * 0.4 + notch * 0.7 + tear);

                half fiber = sin((y * 3 + side * 9) * 6.2832) * _Fiber * (1 - crease);
                return half4(Shade(color.rgb * (1 + fiber), normal, crease), 1);
            }
            ENDHLSL
        }
    }
}
