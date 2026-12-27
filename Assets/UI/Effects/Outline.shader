// A line of light around the selected piece. Made of the sprite itself, drawn larger behind it: for round and simple shapes.
Shader "Gamebox/Sprite Outline"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tint ("Light", Color) = (1, 0.93, 0.55, 1)
        _Width ("Width, part of the sprite", Range(0.01, 0.5)) = 0.13
        _Beat ("Beats per second", Float) = 1.4
        _BeatAmount ("Narrower between the beats", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend One OneMinusSrcAlpha, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "SpriteFx.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Beat;
                half _Width, _BeatAmount;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings o = SpriteFxVertex(input);
                float width = _Width * o.fx.g * (1 - _BeatAmount * (0.5 - 0.5 * cos(_FxTime * _Beat * TWO_PI)));
                o.at.zw = input.uv - o.at.xy * UvPerUnit(input) * width / (1 + width); // the same sprite, larger
                return o;
            }

            // fx: g = width, a = alpha
            half4 Fragment(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half large = smoothstep(0.5, 0.95, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.at.zw).a);
                half light = large * (1 - smoothstep(0.5, 0.95, tex.a)) * _Tint.a;
                return half4(lerp(tex.rgb * tex.a, _Tint.rgb, light), max(tex.a, light)) * i.fx.a;
            }
            ENDHLSL
        }
    }
}
