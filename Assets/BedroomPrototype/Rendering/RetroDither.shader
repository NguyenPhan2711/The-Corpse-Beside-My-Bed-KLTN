// Quantizes colours to a few bits per channel with a 4x4 ordered (Bayer) dither, per pixel of the low-res target.
// Quantizing happens in sRGB so the dark end gets as many steps as the bright end; near-black is not dithered.
Shader "Hidden/BedroomPrototype/RetroDither"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always
        Pass
        {
            Name "RetroDither"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _RetroStrength;
            float _RetroLevels;
            static const float Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
                uint2 p = (uint2)input.positionCS.xy & 3;
                float b = (Bayer[p.y * 4 + p.x] + .5) / 16 - .5;
                float3 over = max(c.rgb - 1, 0);
                float3 g = LinearToSRGB(saturate(c.rgb));
                float luma = dot(g, float3(.299, .587, .114));
                float amp = smoothstep(.5 / _RetroLevels, 3 / _RetroLevels, luma);
                float3 q = floor(g * _RetroLevels + .5 + b * amp) / _RetroLevels;
                q = SRGBToLinear(saturate(q)) + over;
                c.rgb = lerp(c.rgb, q, _RetroStrength);
                return c;
            }
            ENDHLSL
        }
    }
}
