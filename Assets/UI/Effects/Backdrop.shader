// The picture behind a board with three large soft lights that drift: put its material on the backdrop's renderer. No blending.
Shader "Gamebox/Backdrop"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _LightA ("Light", Color) = (0.55, 0.3, 0.75, 0.35)
        _LightB ("Light", Color) = (0.95, 0.45, 0.6, 0.25)
        _LightC ("Light", Color) = (0.3, 0.45, 0.95, 0.28)
        _Size ("Size of the lights, part of the width", Range(0.2, 4)) = 1.5
        _Speed ("Speed", Float) = 0.12
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend Off
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "SpriteFx.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _LightA, _LightB, _LightC;
                float _Size, _Speed;
            CBUFFER_END

            struct BackdropVaryings
            {
                Varyings base; // zw = from the first light
                float4 from : TEXCOORD2; // the second and the third
            };

            BackdropVaryings Vertex(Attributes input)
            {
                BackdropVaryings o;
                o.base = SpriteFxVertex(input);
                float tall = _ScreenParams.y / _ScreenParams.x, t = _FxTime * _Speed;
                float2 at = o.base.positionCS.xy * float2(1, tall * _ProjectionParams.x); // the camera never turns or tilts
                o.base.at.zw = (at - float2(sin(t * 1.3) * 0.7, (0.55 + 0.2 * cos(t)) * tall)) / _Size;
                o.from.xy = (at - float2(cos(t * 0.9) * 0.8, (-0.6 + 0.25 * sin(t * 1.1)) * tall)) / _Size;
                o.from.zw = (at - float2(sin(t * 0.7 + 2) * 0.9, 0.35 * sin(t * 0.8 + 4) * tall)) / _Size;
                return o;
            }

            half Spot(float2 from) { half s = saturate(1 - dot(from, from)); return s * s; }

            // fx: a = strength of the lights
            half4 Fragment(BackdropVaryings v) : SV_Target
            {
                half3 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, v.base.uv).rgb;
                half3 light = _LightA.rgb * (_LightA.a * Spot(v.base.at.zw)) + _LightB.rgb * (_LightB.a * Spot(v.from.xy)) + _LightC.rgb * (_LightC.a * Spot(v.from.zw));
                color += light * (1 - color) * v.base.fx.a;
                return half4(color + Dither(v.base.positionCS), 1);
            }
            ENDHLSL
        }
    }
}
