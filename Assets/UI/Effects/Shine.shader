// A light sweeps over a sprite now and then.
Shader "Gamebox/Sprite Shine"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tint ("Light", Color) = (1, 1, 0.9, 0.6)
        _Every ("Seconds from one to the next", Float) = 2.6
        _Sweep ("Seconds of one sweep", Float) = 0.6
        _Width ("Width", Range(0.05, 1)) = 0.26
        _Tilt ("Tilt", Range(-1, 1)) = 0.45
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
                float _Every, _Sweep;
                half _Width, _Tilt;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings o = SpriteFxVertex(input);
                float t = frac(_FxTime / _Every - o.fx.r) * _Every / _Sweep; // 0 to 1 in a sweep, then waits
                float reach = 1 + abs(_Tilt) + _Width;
                o.at.z = (o.at.x + o.at.y * _Tilt - lerp(-reach, reach, saturate(t))) / _Width;
                return o;
            }

            // fx: r = later by this part of the time, g = strength, a = alpha
            half4 Fragment(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half band = saturate(1 - abs(i.at.z));
                half light = band * band * (3 - 2 * band) * _Tint.a * i.fx.g * smoothstep(0.55, 0.9, tex.a);
                return Premultiplied(tex.rgb + _Tint.rgb * light, tex.a * i.fx.a);
            }
            ENDHLSL
        }
    }
}
