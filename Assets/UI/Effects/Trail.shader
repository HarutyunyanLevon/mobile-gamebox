// The burning trail of something that flies: draw any sprite stretched from the tail to the head.
Shader "Gamebox/Energy Trail"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
        _Speed ("Speed of the flames", Float) = 1.6
        _Scale ("Flames per unit of length", Float) = 0.3
        _Core ("White core", Range(0, 1)) = 0.38
        _Ragged ("Ragged", Range(0, 1)) = 0.7
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha One, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "SpriteFx.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Speed, _Scale;
                half _Core, _Ragged;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings o = SpriteFxVertex(input);
                float2 trail = LengthAndSeed(input);
                float along = (o.at.x - 1) * trail.x / 2 * _Scale;
                o.at.zw = float2(along + frac(_FxTime * _Speed), o.at.y * 0.16 + trail.y);
                return o;
            }

            // fx: rgb = colour, a = strength. The sprite does not matter; its right end is the head.
            half4 Fragment(Varyings i) : SV_Target
            {
                half noise = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.at.zw).r;
                half t = i.at.x * 0.5 + 0.5; // 0 at the tail, 1 at the head
                half nose = saturate((1 - t) * 5);
                half wide = t * sqrt(nose) * lerp(1, 0.35 + noise, _Ragged * (1 - t * 0.6)) + 0.001;
                half across = saturate(1 - abs(i.at.y) / wide);
                half flame = across * (2 - across) * across * (t * 0.8 + 0.2) * lerp(1, 0.4 + 1.2 * noise, _Ragged);
                half core = saturate(across * 2 - 2 + _Core * 2 * t) * t;
                return half4(i.fx.rgb * flame * 1.5 + core * core, i.fx.a);
            }
            ENDHLSL
        }
    }
}
