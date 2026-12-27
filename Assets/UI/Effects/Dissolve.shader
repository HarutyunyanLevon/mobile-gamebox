// A candy burns away like sugar, crystal by crystal from its edge, with a glowing rim.
Shader "Gamebox/Sprite Dissolve"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
        _Grain ("Finer crystals", Range(0.1, 2)) = 0.8
        _Rough ("Crystals against edge first", Range(0, 1)) = 0.55
        _Reach ("Body radius, part of the sprite", Range(0.2, 1.4)) = 0.62
        _Rim ("Rim width", Range(0.02, 0.6)) = 0.35
        [HDR] _Hot ("Rim at the hole", Color) = (1, 0.93, 0.6, 1)
        [HDR] _Ember ("Rim further in", Color) = (1, 0.4, 0.08, 1)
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
                half4 _Hot, _Ember;
                half _Grain, _Rough, _Reach, _Rim;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings o = SpriteFxVertex(input);
                o.at.zw = o.at.xy * _Grain + o.fx.g * float2(7.31, 3.77);
                return o;
            }

            // fx: r = how much is gone, g = which crystals, a = alpha
            half4 Fragment(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half2 noise = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.at.zw).rg;
                half inside = saturate(1 - length(i.at.xy) / _Reach);
                half burn = saturate(lerp(inside, noise.r * 0.5 + noise.g * 0.5, _Rough) * 1.45 - 0.12); // about even from 0 to 1
                half left = burn - i.fx.r * (1 + _Rim) + _Rim;
                half keep = smoothstep(0, 0.04, left);
                half rim = saturate(1 - left / _Rim);
                half body = smoothstep(0.55, 0.9, tex.a); // the shadow does not glow, and goes first
                half hot = rim * rim * rim;
                half3 fire = lerp(tex.rgb + _Ember.rgb * rim, _Hot.rgb, hot * hot) + tex.rgb * hot * 0.5;
                half alpha = tex.a * i.fx.a * keep * lerp(1, body, saturate(i.fx.r * 4));
                return Premultiplied(lerp(tex.rgb, fire, saturate(rim * 2) * body), alpha);
            }
            ENDHLSL
        }
    }
}
