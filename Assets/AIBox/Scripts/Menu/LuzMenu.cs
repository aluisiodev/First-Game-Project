using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Iluminação do menu: noite, luar azul entrando pela janela, a luminária acesa e o CRT em espera.
    /// Faz uma oscilação bem discreta na luminária e no monitor (nada de pisca-pisca de filme de terror).
    /// Ao começar a partida, apaga as luzes extras aos poucos e devolve tudo como estava.
    /// </summary>
    public class LuzMenu : MonoBehaviour
    {
        public CicloDiaNoite ciclo;
        [Tooltip("Luzes que só existem no menu (luar da janela, brilho do CRT). Ficam apagadas no jogo.")]
        public Light[] luzesDoMenu;
        [Tooltip("Luzes que oscilam de leve no menu (luminária, brilho do monitor).")]
        public Light[] luzesOscilando;
        [Range(0f, 0.15f)] public float forcaOscilacao = 0.04f;
        [Tooltip("Vidro do CRT: no menu fica num brilho frio de espera.")]
        public Renderer vidroCRT;
        public Color corEsperaCRT = new Color(0.09f, 0.12f, 0.16f);

        float[] intensidadesMenu, intensidadesOscilando;
        float fatorExtras = 1f, alvoExtras = 1f;
        bool ativa;
        MaterialPropertyBlock bloco;

        public void Aplicar()
        {
            if (ciclo != null)
            {
                ciclo.noite = true;
                ciclo.Aplicar();
            }
            intensidadesMenu = Guardar(luzesDoMenu);
            intensidadesOscilando = Guardar(luzesOscilando);
            foreach (var l in luzesDoMenu) if (l != null) l.enabled = true;
            fatorExtras = alvoExtras = 1f;
            if (vidroCRT != null)
            {
                bloco ??= new MaterialPropertyBlock();
                vidroCRT.GetPropertyBlock(bloco);
                bloco.SetColor("_BaseColor", corEsperaCRT);
                vidroCRT.SetPropertyBlock(bloco);
            }
            ativa = true;
        }

        /// <summary>Começa a apagar as luzes do menu (a câmera está saindo).</summary>
        public void Apagar() => alvoExtras = 0f;

        /// <summary>Devolve a iluminação do jogo: luzes extras desligadas, intensidades originais, CRT normal.</summary>
        public void Restaurar()
        {
            if (!ativa) return;
            ativa = false;
            if (luzesDoMenu != null)
                for (int i = 0; i < luzesDoMenu.Length; i++)
                    if (luzesDoMenu[i] != null)
                    {
                        luzesDoMenu[i].intensity = intensidadesMenu[i];
                        luzesDoMenu[i].enabled = false;
                    }
            if (luzesOscilando != null)
                for (int i = 0; i < luzesOscilando.Length; i++)
                    if (luzesOscilando[i] != null) luzesOscilando[i].intensity = intensidadesOscilando[i];
            if (vidroCRT != null) vidroCRT.SetPropertyBlock(null);
        }

        void Update()
        {
            if (!ativa) return;
            fatorExtras = Mathf.MoveTowards(fatorExtras, alvoExtras, Time.deltaTime / 1.5f);
            if (luzesDoMenu != null)
                for (int i = 0; i < luzesDoMenu.Length; i++)
                    if (luzesDoMenu[i] != null) luzesDoMenu[i].intensity = intensidadesMenu[i] * fatorExtras;

            if (luzesOscilando != null)
                for (int i = 0; i < luzesOscilando.Length; i++)
                {
                    if (luzesOscilando[i] == null) continue;
                    // Ruído lento + uma queda rara e curta (a lâmpada "respira").
                    float ruido = Mathf.PerlinNoise(Time.time * 0.8f, i * 7.3f) * 2f - 1f;
                    float queda = Mathf.PerlinNoise(Time.time * 3.1f, 40f + i) > 0.86f ? -1.5f : 0f;
                    luzesOscilando[i].intensity = intensidadesOscilando[i] * (1f + (ruido + queda) * forcaOscilacao);
                }
        }

        void OnDisable() => Restaurar();

        static float[] Guardar(Light[] luzes)
        {
            if (luzes == null) return new float[0];
            var v = new float[luzes.Length];
            for (int i = 0; i < luzes.Length; i++) v[i] = luzes[i] != null ? luzes[i].intensity : 0f;
            return v;
        }
    }
}
