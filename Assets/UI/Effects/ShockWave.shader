// Bends the picture in rings. Drawn by ShockWaveFeature, only while a wave runs.
Shader "Hidden/Gamebox/Shock Wave"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off Blend Off

        Pass
        {
            Name "Shock Wave"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _WaveCount; // of the four, the first ones run
            float4 _WaveRings[4]; // xy = middle in units from the middle of the view, z = radius, w = 1 / half width
            float4 _WaveForces[4]; // x = push in units, y = colour split, z = light
            float4 _WaveView; // xy = size of the view in units, zw = 1 / size

            // xy = push, z = split, w = light. Places need float, what comes out does not.
            half4 Ring(float2 at, float4 ring, float4 force)
            {
                float2 from = at - ring.xy;
                float away = max(length(from), 0.0001);
                float d = (away - ring.z) * ring.w; // -1 to 1 through the ring
                half hill = saturate(1 - d * d);
                hill *= hill;
                return half4(from * (hill * force.x / away), hill * force.y, hill * saturate(0.5 + d) * force.z);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 at = (uv - 0.5) * _WaveView.xy;
                half4 sum = 0;
                half split = 0;
                for (int i = 0; i < (int)_WaveCount; i++)
                {
                    half4 ring = Ring(at, _WaveRings[i], _WaveForces[i]);
                    sum += ring;
                    split = max(split, ring.z); // the pushes add up, the split must not
                }
                float2 push = sum.xy * _WaveView.zw;
                half3 color;
                color.r = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - push * (1 + split), 0).r;
                color.g = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - push, 0).g;
                color.b = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - push * (1 - split), 0).b;
                return half4(color + color * sum.w + sum.w * 0.12, 1);
            }
            ENDHLSL
        }
    }
}
