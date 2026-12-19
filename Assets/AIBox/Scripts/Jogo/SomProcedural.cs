using UnityEngine;

namespace AIBox
{
    /// <summary>Sons de protótipo gerados por código (sem arquivos de áudio): toque de chamada, notificação, bipes e zumbido.</summary>
    public static class SomProcedural
    {
        const int Taxa = 22050;

        static AudioClip Criar(string nome, float segundos, System.Func<float, float> onda)
        {
            int n = Mathf.Max(1, (int)(segundos * Taxa));
            var dados = new float[n];
            for (int i = 0; i < n; i++) dados[i] = Mathf.Clamp(onda(i / (float)Taxa), -1f, 1f);
            var clip = AudioClip.Create(nome, n, 1, Taxa, false);
            clip.SetData(dados, 0);
            return clip;
        }

        /// <summary>Toque de chamada: dois bipes duplos e silêncio (3 s, para tocar em loop).</summary>
        public static AudioClip Toque() => Criar("Toque", 3f, t =>
        {
            float ciclo = t % 1.5f;
            if (ciclo > 0.9f) return 0f;
            float env = Mathf.Clamp01(ciclo * 40f) * Mathf.Clamp01((0.9f - ciclo) * 40f);
            float f = (ciclo % 0.45f) < 0.22f ? 660f : 880f;
            return 0.22f * env * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.6f;
        });

        /// <summary>Notificação curta ("plim").</summary>
        public static AudioClip Plim() => Criar("Plim", 0.35f, t =>
            0.3f * Mathf.Exp(-t * 14f) * (Mathf.Sin(2f * Mathf.PI * 1320f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1980f * t)));

        public static AudioClip Bip(float frequencia, float segundos) => Criar("Bip", segundos, t =>
            0.25f * Mathf.Clamp01((segundos - t) * 30f) * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * frequencia * t)));

        /// <summary>Estalo do botão de ligar e do relé da fonte: um "toc" seco.</summary>
        public static AudioClip Estalo() => Criar("Estalo", 0.12f, t =>
            0.5f * Mathf.Exp(-t * 70f) * (Ruido(t * 9000f) * 0.7f + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.6f));

        /// <summary>CRT ligando: baque grave da desmagnetização que some devagar.</summary>
        public static AudioClip LigarCRT() => Criar("LigarCRT", 1.1f, t =>
            0.35f * Mathf.Exp(-t * 5f) * Mathf.Sin(2f * Mathf.PI * (55f + 20f * Mathf.Exp(-t * 8f)) * t) +
            0.06f * Mathf.Exp(-t * 3f) * Ruido(t * 3000f));

        /// <summary>Disco rígido procurando: estalinhos irregulares (para o POST e o carregamento).</summary>
        public static AudioClip Disco(float segundos) => Criar("Disco", segundos, t =>
        {
            float passo = t * 23f;
            float fase = passo - Mathf.Floor(passo);
            bool toca = Mathf.PerlinNoise(Mathf.Floor(passo) * 0.71f, 0.2f) > 0.42f;
            return toca ? 0.22f * Mathf.Exp(-fase * 60f) * Ruido(t * 12000f) : 0f;
        });

        /// <summary>Tecla mecânica (navegar no menu).</summary>
        public static AudioClip Tecla() => Criar("Tecla", 0.06f, t =>
            0.3f * Mathf.Exp(-t * 120f) * (Ruido(t * 15000f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.3f));

        static float Ruido(float x) => Mathf.PerlinNoise(x, 0.37f) * 2f - 1f;

        /// <summary>Zumbido grave de cooler/CRT (loop de 2 s).</summary>
        public static AudioClip Zumbido() => Criar("Zumbido", 2f, t =>
            0.08f * Mathf.Sin(2f * Mathf.PI * 60f * t) + 0.04f * Mathf.Sin(2f * Mathf.PI * 120f * t) +
            0.015f * (Mathf.PerlinNoise(t * 900f, 0.3f) - 0.5f));
    }
}
