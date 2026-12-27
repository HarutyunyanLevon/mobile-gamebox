// A bolt between two ends: draw any sprite stretched from one to the other.
Shader "Gamebox/Lightning"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
        _Core ("Width of the white core", Range(0.005, 0.3)) = 0.05
        _Halo ("Width of the halo", Range(0.05, 1)) = 0.55
        _Swing ("Swing", Range(0, 1)) = 0.55
        _Scale ("Kinks per unit of length", Float) = 0.11
        _Rate ("New shapes per second", Float) = 16
        _Second ("Second, thinner bolt", Range(0, 1)) = 0.6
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
                float _Scale, _Rate;
                half _Core, _Halo, _Swing, _Second;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings o = SpriteFxVertex(input);
                float2 bolt = LengthAndSeed(input);
                float along = o.at.x * bolt.x / 2 * _Scale;
                float shape = frac(floor(_FxTime * _Rate) * 0.381 + bolt.y); // jumps, as lightning does
                o.at.zw = float2(along + shape, frac(shape * 1.7) + frac(_FxTime * 0.15));
                return o;
            }

            // fx: rgb = colour, a = strength. The sprite does not matter.
            half4 Fragment(Varyings i) : SV_Target
            {
                half wide = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.at.zw).r;
                half fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.at.zw * float2(3.7, 1) + 0.37).r;
                half ends = 1 - i.at.x * i.at.x; // starts and ends in the middle
                half path = (wide * 0.7 + fine * 0.3 - 0.5) * 2 * _Swing * ends;
                half other = (fine * 0.8 - wide * 0.8) * _Swing * 1.3 * ends;
                half off = abs(i.at.y - path), offOther = abs(i.at.y - other);
                half halo = saturate(1 - off / _Halo);
                half thin = saturate(1 - offOther / (_Core * 1.6)) * _Second;
                half core = saturate(1.6 - off / _Core);
                half border = saturate((1 - abs(i.at.y)) * 5);
                half3 light = i.fx.rgb * (halo * halo * halo * 1.1 + thin) + core + thin * 0.4;
                return half4(light, i.fx.a * border * saturate((1 - abs(i.at.x)) * 12));
            }
            ENDHLSL
        }
    }
}
