namespace AIBox
{
    /// <summary>
    /// Contents of the notebook files (TEMPORARY: short texts to test the explorer; the final story comes later).
    /// Files without text (images, PDFs) only show a preview.
    /// </summary>
    public static class FileScript
    {
        /// <summary>Password of the nao_abrir folder: month and year of her birthday (07/12).</summary>
        public const string DoNotOpenPassword = "0712";
        public const string DoNotOpenHint = "o mês e ano de aniversário dela";

        public static string Text(string file) => file switch
        {
            "anotacoes.txt" =>
                "- daily 9h. câmera ligada. sorrir.\n" +
                "- CH-2101: o assistente da empresa sugeriu push[] de novo. não confiar.\n" +
                "- perguntar pro Federico se a VPN cai às 3h03 pra ele também\n" +
                "- comprar filtro de ar (o do 22º andar acabou)\n" +
                "- NÃO abrir a pasta. não hoje.",
            "export_chamados_semana.csv" =>
                "id;titulo;status;tempo_min\n" +
                "CH-2098;login lento no portal;fechado;34\n" +
                "CH-2101;remover duplicados da agenda;aberto;-\n" +
                "CH-2102;relatório não exporta;aberto;-\n" +
                "CH-2103;botão some no celular;em revisão;52",
            "agenda_reunioes_backup.json" =>
                "{\n  \"reunioes\": [\n    { \"id\": 1, \"titulo\": \"daily\", \"hora\": \"09:00\" },\n" +
                "    { \"id\": 1, \"titulo\": \"daily\", \"hora\": \"09:00\" },\n" +
                "    { \"id\": 2, \"titulo\": \"1:1 com RH\", \"hora\": \"16:00\" }\n  ]\n}",
            _ => PeepScript.Code(file),
        };

        /// <summary>What is inside the nao_abrir folder (temporary).</summary>
        public static readonly (string name, string text)[] DoNotOpen =
        {
            (PeepScript.Assistant, PeepScript.Code(PeepScript.Assistant)),
            ("leia_isto.txt",
                "se você está lendo isto, sou eu mesmo, depois.\n\n" +
                "não apaguei tudo. o disco do PC velho ainda está na gaveta.\n" +
                "ela não estava quebrada. eu só tive medo.\n\n" +
                "o cabo de rede fica na caixa de cima."),
            ("ultima_conversa.txt",
                "> boa noite\n< boa noite. amanhã você tem a consulta às 10h.\n> eu sei\n< você parece cansado.\n> vou te desligar\n< tudo bem. eu fico aqui."),
        };
    }
}
