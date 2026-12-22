namespace AIBox
{
    /// <summary>
    /// Conteúdo dos arquivos do notebook (PROVISÓRIO: textos curtos para testar o explorador; a história final vem depois).
    /// Arquivos sem texto (imagens, PDFs) mostram só uma prévia.
    /// </summary>
    public static class RoteiroArquivos
    {
        /// <summary>Senha da pasta nao_abrir: mês e ano do aniversário dela (07/12).</summary>
        public const string SenhaNaoAbrir = "0712";
        public const string DicaNaoAbrir = "o mês e ano de aniversário dela";

        public static string Texto(string arquivo) => arquivo switch
        {
            "anotacoes.txt" =>
                "- daily 9h. câmera ligada. sorrir.\n" +
                "- CH-2101: o assistente da empresa sugeriu push[] de novo. não confiar.\n" +
                "- perguntar pro Diego se a VPN cai às 3h03 pra ele também\n" +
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
            _ => RoteiroPeep.Codigo(arquivo),
        };

        /// <summary>O que está dentro da pasta nao_abrir (provisório).</summary>
        public static readonly (string nome, string texto)[] NaoAbrir =
        {
            (RoteiroPeep.Assistente, RoteiroPeep.Codigo(RoteiroPeep.Assistente)),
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
