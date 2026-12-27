// What the sprite effects share. They run on sprites with a full rect mesh and their pivot in the middle, from an atlas too.
// Unity batches small sprites: vertices arrive in world space, and nothing here may ask for the object's matrix.
// So what differs from sprite to sprite comes in the vertices, and one material is one draw call:
// - the colour carries values from 0 to 1 instead of a tint, see Fx.cs
// - the second uv, written by Painter, is half the sprite's size in its texture, negative to the left and below
// - z is one more number, for lightning and trails: ten times the length, with a seed behind the point
#ifndef GAMEBOX_SPRITE_FX
#define GAMEBOX_SPRITE_FX

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_Noise); SAMPLER(sampler_Noise); // red: soft, green: crystals

float _FxTime; // seconds of the game's clock, set by Fx.Step

struct Attributes
{
    float3 positionOS : POSITION;
    float2 uv : TEXCOORD0;
    float2 corner : TEXCOORD1;
    half4 color : COLOR;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float4 at : TEXCOORD1; // xy = place in the sprite, -1 to 1, y up; the rest is up to the shader
    half4 fx : COLOR;
};

Varyings SpriteFxVertex(Attributes input)
{
    Varyings o = (Varyings)0;
    o.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
    o.uv = input.uv;
    o.at.xy = sign(input.corner);
    o.fx = input.color * unity_SpriteColor;
    return o;
}

// How far the texture moves for a step of 1 in the sprite.
float2 UvPerUnit(Attributes input) { return abs(input.corner); }

// x = length in units, y = seed
float2 LengthAndSeed(Attributes input)
{
    float z = TransformObjectToWorld(input.positionOS).z;
    return float2(floor(z) / 10, frac(z));
}

// Half a step of 8 bit, different at each pixel: hides the bands of a dark, slow gradient.
half Dither(float4 positionCS) { return (half)((frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5) / 255); }

half4 Premultiplied(half3 color, half alpha) { return half4(color * alpha, alpha); }

#endif
