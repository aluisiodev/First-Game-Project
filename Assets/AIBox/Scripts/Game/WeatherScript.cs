namespace AIBox
{
    /// <summary>
    /// Forecast for "Clima da Selva de Pedra" (climaselva.com in Kez(i)avana) and for the badge in the corner of the desktop.
    /// Day 1 of the game is a Wednesday. Days 1 to 3 match PantheonScript.AirOfDay (air index and summary).
    /// </summary>
    public static class WeatherScript
    {
        public struct Day
        {
            public string time;   // sun, cloud, rain, acid, soot, drizzle (icon name without "weather_")
            public string condition;
            public int max, min, air, humidity, wind;
            public Day(string time, string condition, int max, int min, int air, int humidity, int wind)
            { this.time = time; this.condition = condition; this.max = max; this.min = min; this.air = air; this.humidity = humidity; this.wind = wind; }
        }

        // From day 1 (Wednesday) to day 9: the weekend and the "audit Monday" come after the game.
        static readonly Day[] days =
        {
            new Day("acid", "Chuva ácida à tarde", 19, 14, 162, 88, 12),
            new Day("soot", "Fuligem a noite toda", 21, 15, 204, 71, 6),
            new Day("drizzle", "Garoa ácida fraca", 17, 13, 131, 93, 9),
            new Day("cloud", "Nublado e abafado", 23, 16, 148, 76, 8),
            new Day("acid", "Tempestade ácida", 18, 14, 175, 95, 31),
            new Day("sun", "Sol (raro, aproveite)", 27, 18, 119, 58, 7),
            new Day("soot", "Fuligem e calor", 26, 19, 211, 62, 4),
            new Day("rain", "Chuva comum, quase limpa", 20, 15, 98, 90, 14),
            new Day("drizzle", "Garoa, como antigamente", 16, 12, 104, 94, 10),
        };

        static readonly string[] week = { "qua", "qui", "sex", "sáb", "dom", "seg", "ter" };

        public static Day OfDay(int day) => days[UnityEngine.Mathf.Clamp(day, 1, days.Length) - 1];
        public static string Abbreviation(int day) => week[(UnityEngine.Mathf.Max(1, day) - 1) % 7];

        public static string AirLabel(int air) => air <= 50 ? "bom" : air <= 100 ? "moderado" : air <= 200 ? "ruim" : "muito ruim";
        public static string AirColor(int air) => air <= 50 ? "2e9d4a" : air <= 100 ? "c99a1a" : air <= 200 ? "c8402e" : "7b1fa2";

        /// <summary>Advice of the day, in the site's tone (end-of-the-world joke, as in aluOS's weather app).</summary>
        public static string Advice(string time) => time switch
        {
            "acid" => "Guarda-chuva: obrigatório (o de plástico grosso).",
            "soot" => "Máscara: sim. Varal: não.",
            "drizzle" => "Lave as mãos ao chegar. E o rosto. E o cachorro.",
            "sun" => "Sol de verdade. Não olhe direto, você perdeu o costume.",
            "rain" => "Chuva quase limpa. Seus avós chamavam isso de \"tempo bom\".",
            _ => "Abafado. O ar-condicionado do prédio agradece a preferência.",
        };
    }
}
