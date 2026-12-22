// Maps the game image (already rendered at low resolution) to a fixed palette, with ordered 4x4 dither.
// Used by PixelEffect on a full screen RawImage and by the capture tool (Graphics.Blit).
Shader "AIBox/PixelPalette"
{
    Properties
    {
        _MainTex ("Image", 2D) = "white" {}
        _DitherStrength ("Dither strength", Range(0, 0.3)) = 0.07
        _UsePalette ("Palette: 0 none, 1 hard, 2 soft", Float) = 1
        _SoftBlend ("Soft palette: how much of the color comes from the palette", Range(0, 1)) = 0.75
        _Paranoia ("Paranoia: vignette, grain and shaking lines", Range(0, 1)) = 0
        _Infection ("Blend with the Infected signal palette", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Resolution;          // width and height of the image in big pixels (set by the script)
            float _DitherStrength;
            float _UsePalette;
            float _SoftBlend;
            float4 _Colors[16];          // palette colors in sRGB (0..1)
            float _ColorCount;
            float4 _InfectedColors[16];       // "Infected signal" palette
            float _InfectedColorCount;
            float _Paranoia;
            float _Infection;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            static const float bayer[16] = {
                 0.0,  8.0,  2.0, 10.0,
                12.0,  4.0, 14.0,  6.0,
                 3.0, 11.0,  1.0,  9.0,
                15.0,  7.0, 13.0,  5.0 };

            float3 ToSRGB(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                    return c;
                #else
                    return pow(saturate(c), 1.0 / 2.2);
                #endif
            }

            float3 ToOutput(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                    return c;
                #else
                    return pow(saturate(c), 2.2);
                #endif
            }

            float Noise(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // Closest palette color ("redmean" distance, closer to how the eye sees).
            float3 Closest(float3 s, bool infected)
            {
                float best = 1e9;
                float3 chosen = s;
                int n = (int)(infected ? _InfectedColorCount : _ColorCount);
                for (int k = 0; k < 16; k++)
                {
                    if (k >= n) break;
                    float3 c = infected ? _InfectedColors[k].rgb : _Colors[k].rgb;
                    float rm = (s.r + c.r) * 0.5;
                    float3 d = s - c;
                    float dist = (2.0 + rm) * d.r * d.r + 4.0 * d.g * d.g + (3.0 - rm) * d.b * d.b;
                    if (dist < best) { best = dist; chosen = c; }
                }
                return chosen;
            }

            // Soft palette: the color (hue) comes from the palette, but the brightness comes from the original image,
            // so the texture details still show.
            float3 Soften(float3 s, float3 chosen, float3 original, float blend)
            {
                const float3 weights = float3(0.299, 0.587, 0.114);
                float originalLuma = dot(s, weights);
                float paletteLuma = max(dot(chosen, weights), 0.03);
                float3 tone = saturate(chosen * min(originalLuma / paletteLuma, 3.0));
                return lerp(original, tone, blend);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 pixel = floor(i.uv * _Resolution.xy);

                // High paranoia: some lines "slip" sideways for a moment.
                if (_Paranoia > 0.01)
                {
                    float frame = floor(_Time.y * 10.0);
                    float r = Noise(float2(pixel.y, frame));
                    if (r > 1.0 - _Paranoia * 0.06) uv.x += (Noise(float2(frame, pixel.y)) - 0.5) * 0.05 * _Paranoia;
                }

                float3 color = tex2D(_MainTex, uv).rgb;
                float3 original = ToSRGB(color);
                float3 result = original;

                // ordered dither in big pixel space (weaker in the soft palette: just a light grid)
                int2 p = int2(pixel) & 3;
                float threshold = bayer[p.y * 4 + p.x] / 16.0 - 0.5;

                if (_UsePalette > 0.5)
                {
                    bool soft = _UsePalette > 1.5;
                    float3 s = original + threshold * _DitherStrength * (soft ? 0.5 : 1.0);
                    float3 chosen = Closest(s, false);
                    result = soft ? Soften(s, chosen, original, _SoftBlend) : chosen;
                }

                // "Infected signal": the image slips into the AI's palette.
                if (_Infection > 0.001)
                {
                    float3 s2 = original + threshold * 0.12;
                    float3 inf = Soften(s2, Closest(s2, true), original, 0.9);
                    result = lerp(result, inf, _Infection);
                }

                // Vignette and grain grow with paranoia.
                if (_Paranoia > 0.001)
                {
                    float2 c = (i.uv - 0.5) * float2(1.25, 1.0);
                    float vignette = 1.0 - smoothstep(0.25, 0.75, length(c));
                    result *= lerp(1.0, vignette, _Paranoia * 0.85);
                    float grain = Noise(pixel + frac(_Time.y * 7.0) * 113.0) - 0.5;
                    result += grain * 0.09 * _Paranoia;
                }
                return fixed4(ToOutput(result), 1);
            }
            ENDCG
        }
    }
}
