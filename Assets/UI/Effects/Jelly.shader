// Wobbles softly inside of its cell, more for a moment when something lands on it.
Shader "Gamebox/Sprite Jelly"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Amount ("How far, part of the sprite", Range(0, 0.3)) = 0.12
        _Waves ("Waves in the sprite", Float) = 4.5
        _Speed ("Speed", Float) = 7
        _Gloss ("Light on the waves", Range(0, 1)) = 0.25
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
                float _Waves, _Speed;
                half _Amount, _Gloss;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings o = SpriteFxVertex(input);
                o.at.zw = UvPerUnit(input);
                return o;
            }

            // fx: r = phase, g = how much, a = alpha
            half4 Fragment(Varyings i) : SV_Target
            {
                float2 wave = sin(i.at.yx * _Waves + _FxTime * float2(_Speed, _Speed * 0.83) + i.fx.r * TWO_PI);
                float2 quiet = 1 - i.at.xy * i.at.xy; // still at the border: never shows the neighbour in the atlas
                float2 push = wave * quiet * quiet.yx * _Amount * i.fx.g;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + push * i.at.zw);
                half gloss = saturate(wave.x * wave.y) * _Gloss * i.fx.g;
                return Premultiplied(tex.rgb * (1 + gloss), tex.a * i.fx.a);
            }
            ENDHLSL
        }
    }
}
