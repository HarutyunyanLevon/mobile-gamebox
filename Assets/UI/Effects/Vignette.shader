// Colours the edge of the screen: draw any sprite that is on the screen, last. Or all but a spot: the sprite drawn there, large enough to cover the screen.
Shader "Gamebox/Vignette"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Inner ("Clear until, part of the way to the edge", Range(0, 2)) = 0.55
        _Outer ("Full from", Range(0, 3)) = 1.45
        _Middle ("Strength in the clear part", Range(0, 1)) = 0
        [ToggleUI] _Screen ("Covers the screen, not only the sprite", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "SpriteFx.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Inner, _Outer, _Middle, _Screen;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings o = SpriteFxVertex(input);
                if (_Screen > 0.5) o.positionCS = float4(o.at.xy, UNITY_NEAR_CLIP_VALUE, 1);
                return o;
            }

            // fx: rgb = colour, a = strength. The sprite does not matter.
            half4 Fragment(Varyings i) : SV_Target
            {
                half dark = lerp(_Middle, 1, smoothstep(_Inner, _Outer, length(i.at.xy)));
                return half4(i.fx.rgb, i.fx.a * dark + Dither(i.positionCS));
            }
            ENDHLSL
        }
    }
}
