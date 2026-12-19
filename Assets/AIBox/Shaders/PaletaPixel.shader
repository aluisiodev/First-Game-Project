// Leva a imagem do jogo (já renderizada em baixa resolução) para uma paleta fixa, com dither ordenado 4x4.
// Usado pelo EfeitoPixel numa RawImage em tela cheia e pela ferramenta de capturas (Graphics.Blit).
Shader "AIBox/PaletaPixel"
{
    Properties
    {
        _MainTex ("Imagem", 2D) = "white" {}
        _ForcaDither ("Força do dither", Range(0, 0.3)) = 0.07
        _UsarPaleta ("Paleta: 0 sem, 1 dura, 2 suave", Float) = 1
        _MisturaSuave ("Paleta suave: quanto da cor vem da paleta", Range(0, 1)) = 0.75
        _Paranoia ("Paranoia: vinheta, grão e linhas tremendo", Range(0, 1)) = 0
        _Infeccao ("Mistura com a paleta Sinal infectado", Range(0, 1)) = 0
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
            float4 _Resolucao;          // largura e altura da imagem em pixels grandes (definido pelo script)
            float _ForcaDither;
            float _UsarPaleta;
            float _MisturaSuave;
            float4 _Cores[16];          // cores da paleta em sRGB (0..1)
            float _NumCores;
            float4 _CoresInf[16];       // paleta "Sinal infectado"
            float _NumCoresInf;
            float _Paranoia;
            float _Infeccao;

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

            float3 ParaSRGB(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                    return c;
                #else
                    return pow(saturate(c), 1.0 / 2.2);
                #endif
            }

            float3 ParaSaida(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                    return c;
                #else
                    return pow(saturate(c), 2.2);
                #endif
            }

            float Ruido(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // Cor mais próxima da paleta (distância "redmean", mais parecida com o olho).
            float3 MaisProxima(float3 s, bool infectada)
            {
                float melhor = 1e9;
                float3 escolhida = s;
                int n = (int)(infectada ? _NumCoresInf : _NumCores);
                for (int k = 0; k < 16; k++)
                {
                    if (k >= n) break;
                    float3 c = infectada ? _CoresInf[k].rgb : _Cores[k].rgb;
                    float rm = (s.r + c.r) * 0.5;
                    float3 d = s - c;
                    float dist = (2.0 + rm) * d.r * d.r + 4.0 * d.g * d.g + (3.0 - rm) * d.b * d.b;
                    if (dist < melhor) { melhor = dist; escolhida = c; }
                }
                return escolhida;
            }

            // Paleta suave: a cor (matiz) vem da paleta, mas o brilho vem da imagem original,
            // então os detalhes das texturas continuam aparecendo.
            float3 Suavizar(float3 s, float3 escolhida, float3 original, float mistura)
            {
                const float3 pesos = float3(0.299, 0.587, 0.114);
                float brilhoOriginal = dot(s, pesos);
                float brilhoPaleta = max(dot(escolhida, pesos), 0.03);
                float3 tom = saturate(escolhida * min(brilhoOriginal / brilhoPaleta, 3.0));
                return lerp(original, tom, mistura);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 pixel = floor(i.uv * _Resolucao.xy);

                // Paranoia alta: algumas linhas "escorregam" para o lado por um instante.
                if (_Paranoia > 0.01)
                {
                    float quadro = floor(_Time.y * 10.0);
                    float r = Ruido(float2(pixel.y, quadro));
                    if (r > 1.0 - _Paranoia * 0.06) uv.x += (Ruido(float2(quadro, pixel.y)) - 0.5) * 0.05 * _Paranoia;
                }

                float3 cor = tex2D(_MainTex, uv).rgb;
                float3 original = ParaSRGB(cor);
                float3 resultado = original;

                // dither ordenado no espaço dos pixels grandes (mais fraco na paleta suave: só uma retícula leve)
                int2 p = int2(pixel) & 3;
                float limiar = bayer[p.y * 4 + p.x] / 16.0 - 0.5;

                if (_UsarPaleta > 0.5)
                {
                    bool suave = _UsarPaleta > 1.5;
                    float3 s = original + limiar * _ForcaDither * (suave ? 0.5 : 1.0);
                    float3 escolhida = MaisProxima(s, false);
                    resultado = suave ? Suavizar(s, escolhida, original, _MisturaSuave) : escolhida;
                }

                // "Sinal infectado": a imagem escorrega para a paleta da IA.
                if (_Infeccao > 0.001)
                {
                    float3 s2 = original + limiar * 0.12;
                    float3 inf = Suavizar(s2, MaisProxima(s2, true), original, 0.9);
                    resultado = lerp(resultado, inf, _Infeccao);
                }

                // Vinheta e grão crescem com a paranoia.
                if (_Paranoia > 0.001)
                {
                    float2 c = (i.uv - 0.5) * float2(1.25, 1.0);
                    float vinheta = 1.0 - smoothstep(0.25, 0.75, length(c));
                    resultado *= lerp(1.0, vinheta, _Paranoia * 0.85);
                    float grao = Ruido(pixel + frac(_Time.y * 7.0) * 113.0) - 0.5;
                    resultado += grao * 0.09 * _Paranoia;
                }
                return fixed4(ParaSaida(resultado), 1);
            }
            ENDCG
        }
    }
}
