// The colour ball rolls: its sprinkles are taken from the sprite and turned as on a real ball, the light on it stays.
Shader "Gamebox/Sprite Swirl"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Light ("Ball in the light", Color) = (0.53, 0.44, 0.8, 1)
        _Dark ("Ball in the shade", Color) = (0.07, 0.03, 0.16, 1)
        _Heat ("Colour when charged", Color) = (1, 0.9, 1, 1)
        _Radius ("Radius of the ball, part of the sprite", Range(0.2, 1)) = 0.615
        _Axis ("Tilt of the axis", Range(-3.2, 3.2)) = 0.5
        _Sprinkles ("Colourful from", Range(0, 1)) = 0.3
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
                half4 _Light, _Dark, _Heat;
                float _Radius, _Axis, _Sprinkles;
            CBUFFER_END

            struct SwirlVaryings
            {
                Varyings base;
                nointerpolation float4 turn : TEXCOORD2; // cosine and sine of the axis and of the turn
            };

            SwirlVaryings Vertex(Attributes input)
            {
                SwirlVaryings o;
                o.base = SpriteFxVertex(input);
                o.base.at.zw = UvPerUnit(input);
                float turn = o.base.fx.r * TWO_PI;
                o.turn = float4(cos(_Axis), sin(_Axis), cos(turn), sin(turn));
                return o;
            }

            // fx: r = turn, 0 to 1 is once around, g = charge, a = alpha
            half4 Fragment(SwirlVaryings v) : SV_Target
            {
                Varyings i = v.base;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float2 at = i.at.xy / _Radius;
                float square = dot(at, at);
                float3 ball = float3(at, sqrt(saturate(1 - square)));

                // Turn the point of the ball around the tilted axis, then lay the picture on both halves of the ball.
                float2 flat = float2(dot(ball.xy, v.turn.xy), dot(ball.xy, float2(-v.turn.y, v.turn.x)));
                float2 spun = float2(flat.x * v.turn.z + ball.z * v.turn.w, ball.z * v.turn.z - flat.x * v.turn.w);
                float2 place = float2(spun.x, flat.y) / (1 + 0.45 * abs(spun.y)) * 0.94;
                place = float2(dot(place, float2(v.turn.x, -v.turn.y)), dot(place, v.turn.yx));
                half3 candy = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + (place * _Radius - i.at.xy) * i.at.zw).rgb;

                half colourful = max(candy.r, max(candy.g, candy.b)) - min(candy.r, min(candy.g, candy.b));
                half light = saturate(dot(ball, float3(-0.45, 0.55, 0.7)));
                half3 surface = lerp(lerp(_Dark.rgb, _Light.rgb, light * light), candy * (0.75 + 0.45 * light), smoothstep(_Sprinkles, _Sprinkles + 0.25, colourful));
                half shine = light * light;
                shine *= shine; shine *= shine; shine *= shine; shine *= shine;
                surface += shine * 0.85;
                half rim = square * square;
                surface = lerp(surface, _Heat.rgb, i.fx.g * (0.35 + 0.65 * rim));
                half inside = smoothstep(1, 0.94, square);
                return Premultiplied(lerp(tex.rgb, surface, inside), tex.a * i.fx.a);
            }
            ENDHLSL
        }
    }
}
