namespace AIBox
{
    /// <summary>
    /// Previsão do "Clima da Selva de Pedra" (site climaselva.com do Kez(i)avana) e do selo do canto da área de trabalho.
    /// O dia 1 do jogo é uma quarta-feira. Os dias 1 a 3 batem com o RoteiroPanteao.ArDoDia (índice do ar e resumo).
    /// </summary>
    public static class RoteiroClima
    {
        public struct Dia
        {
            public string tempo;   // sol, nuvem, chuva, acida, fuligem, garoa (nome do ícone sem "tempo_")
            public string condicao;
            public int max, min, ar, umidade, vento;
            public Dia(string tempo, string condicao, int max, int min, int ar, int umidade, int vento)
            { this.tempo = tempo; this.condicao = condicao; this.max = max; this.min = min; this.ar = ar; this.umidade = umidade; this.vento = vento; }
        }

        // Do dia 1 (quarta) ao dia 9: o fim de semana e a "segunda da auditoria" vêm depois do jogo.
        static readonly Dia[] dias =
        {
            new Dia("acida", "Chuva ácida à tarde", 19, 14, 162, 88, 12),
            new Dia("fuligem", "Fuligem a noite toda", 21, 15, 204, 71, 6),
            new Dia("garoa", "Garoa ácida fraca", 17, 13, 131, 93, 9),
            new Dia("nuvem", "Nublado e abafado", 23, 16, 148, 76, 8),
            new Dia("acida", "Tempestade ácida", 18, 14, 175, 95, 31),
            new Dia("sol", "Sol (raro, aproveite)", 27, 18, 119, 58, 7),
            new Dia("fuligem", "Fuligem e calor", 26, 19, 211, 62, 4),
            new Dia("chuva", "Chuva comum, quase limpa", 20, 15, 98, 90, 14),
            new Dia("garoa", "Garoa, como antigamente", 16, 12, 104, 94, 10),
        };

        static readonly string[] semana = { "qua", "qui", "sex", "sáb", "dom", "seg", "ter" };

        public static Dia DoDia(int dia) => dias[UnityEngine.Mathf.Clamp(dia, 1, dias.Length) - 1];
        public static string Sigla(int dia) => semana[(UnityEngine.Mathf.Max(1, dia) - 1) % 7];

        public static string RotuloAr(int ar) => ar <= 50 ? "bom" : ar <= 100 ? "moderado" : ar <= 200 ? "ruim" : "muito ruim";
        public static string CorAr(int ar) => ar <= 50 ? "2e9d4a" : ar <= 100 ? "c99a1a" : ar <= 200 ? "c8402e" : "7b1fa2";

        /// <summary>Conselho do dia, no tom do site (piada sobre o fim do mundo, como no clima do aluOS).</summary>
        public static string Conselho(string tempo) => tempo switch
        {
            "acida" => "Guarda-chuva: obrigatório (o de plástico grosso).",
            "fuligem" => "Máscara: sim. Varal: não.",
            "garoa" => "Lave as mãos ao chegar. E o rosto. E o cachorro.",
            "sol" => "Sol de verdade. Não olhe direto, você perdeu o costume.",
            "chuva" => "Chuva quase limpa. Seus avós chamavam isso de \"tempo bom\".",
            _ => "Abafado. O ar-condicionado do prédio agradece a preferência.",
        };
    }
}
