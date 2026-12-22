namespace AIBox
{
    /// <summary>
    /// Todos os textos do Terminal do notebook, num lugar só (nada de texto solto no NotebookTerminal),
    /// para trocar por chaves quando o jogo ganhar o inglês. Aqui não há lógica de comando.
    /// </summary>
    public static class RoteiroTerminal
    {
        public const string Usuario = "voce@vertice";
        const string Chave = "<color=#8fd6f2>", Apagado = "<color=#8a9a96>", Fim = "</color>";

        public const string Abertura =
            "Aero Morto 7  ·  terminal  " + Apagado + "(notebook 0417, propriedade da Vértice)" + Fim + "\n" +
            "Digite " + Chave + "ajuda" + Fim + " para ver os comandos. Sugestão: " + Chave + "neofetch" + Fim + "\n";

        public static readonly (string comando, string descricao)[] Ajuda =
        {
            ("ls [pasta]", "lista os arquivos"),
            ("cd <pasta>", "entra numa pasta (cd .. volta)"),
            ("cat <arquivo>", "mostra um arquivo de texto"),
            ("pwd", "onde você está"),
            ("destrancar <pasta> <senha>", "abre uma pasta com senha"),
            ("abrir <app ou arquivo>", "concord, pombomail, kez, pastas, peep, pedido"),
            ("ping <endereço>", "testa uma conexão"),
            ("vpn status", "situação da VPN"),
            ("neofetch", "informações do notebook"),
            ("data", "dia e hora"),
            ("limpar", "limpa a tela"),
            ("sair", "fecha o terminal"),
        };

        public static string LinhaAjuda(string comando, string descricao) => Chave + comando.PadRight(28) + Fim + Apagado + descricao + Fim;

        // ---------------------------------------------------------------- arquivos
        public static string NaoEncontrado(string alvo) => Erro(alvo + ": não existe");
        public static string NaoEPasta(string alvo) => Erro(alvo + ": não é uma pasta");
        public static string EPasta(string alvo) => Erro(alvo + ": é uma pasta. Use ls ou cd.");
        public static string Trancada(string alvo) => Erro(alvo + ": trancada. Dica: " + RoteiroArquivos.DicaNaoAbrir + ".");
        public static string SemPrevia(string alvo) => Erro(alvo + ": não é texto");
        public const string PastaVazia = Apagado + "(vazia)" + Fim;
        public const string UsoDestrancar = "use: destrancar <pasta> <senha>";
        public const string SenhaErrada = "Senha errada. Você sabe qual é.";
        public const string JaAberta = "Essa pasta não está trancada.";
        public static string Destrancada(string alvo) => alvo + ": aberta. Você disse que não ia.";
        public static string NomePasta(string nome, bool trancada) => Chave + nome + "/" + Fim + (trancada ? Apagado + "  (trancada)" + Fim : "");

        // ---------------------------------------------------------------- apps e sistema
        public static string Abrindo(string alvo) => "abrindo " + alvo + "...";
        public const string UsoAbrir = "use: abrir <app ou arquivo>";
        public static string Desconhecido(string cmd) => Erro("comando não encontrado: " + cmd) + ". Digite " + Chave + "ajuda" + Fim + ".";
        public static string Data(string dia, string hora) => dia + ", " + hora;
        public const string QuemSou = "voce\ngrupos: produto, vpn-usuarios, monitorados";

        public static string Neofetch(string hora, int ar) =>
            Chave + "   .-------.   voce" + Fim + "@" + Chave + "vertice-0417" + Fim + "\n" +
            Chave + "   |  o o  |   " + Fim + "SO ........ Aero Morto 7 (licença da empresa)\n" +
            Chave + "   |   -   |   " + Fim + "Shell ..... mortosh 2.9\n" +
            Chave + "   '-------'   " + Fim + "Memória ... 3,1 de 4 GB (2,2 são do Concord)\n" +
            Chave + "    _|___|_    " + Fim + "Rede ...... VPN Vértice\n" +
            Chave + "               " + Fim + "Ar ........ " + ar + "\n" +
            Chave + "               " + Fim + "Hora ...... " + hora + "\n" +
            Chave + "               " + Fim + "Assistente  removido em 2029";

        // ---------------------------------------------------------------- rede
        public const string UsoPing = "use: ping <endereço>";
        public const string UsoVpn = "use: vpn status";
        public const string Vpn =
            "VPN Vértice ....... <color=#7fdc8a>conectada</color>\n" +
            "Seu endereço ...... 172.16.4.17\n" +
            "Registro de acesso  ativo\n" +
            "Manutenção ........ todo dia, 03:03 (reinício automático)";

        public static string PingResposta(string host, int ms, int seq) => "resposta de " + host + ": seq=" + seq + " tempo=" + ms + "ms";
        public static string PingPerto(string host, int seq) => "resposta de " + host + ": seq=" + seq + " tempo<1ms";
        public static string PingSemResposta(int seq) => "seq=" + seq + " esgotou o tempo limite";
        public const string PingNinguem = Apagado + "3 enviados, 0 recebidos. Não tem ninguém aí." + Fim;
        public const string PingMuitoPerto = Apagado + "3 enviados, 4 recebidos. Menos de 1 ms: fica a poucos metros de você." + Fim;
        public const string PingOk = Apagado + "3 enviados, 3 recebidos." + Fim;
        public static string PingBloqueado(string host) =>
            Erro(host + ": bloqueado pela política de rede da Vértice, item 4.2.") + "\n" + Apagado + "A tentativa foi registrada." + Fim;

        // ---------------------------------------------------------------- recusas e segredos (não aparecem na ajuda)
        public static readonly string Sudo = Erro("voce não está no arquivo sudoers. Este incidente será reportado ao Rogério.");
        public static readonly string Rm = Erro("permissão negada.") + " Para apagar, use a Lixeira. Ela lembra de onde as coisas vieram.";
        public static readonly string Desligar = Erro("bloqueado pela TI.") + " O expediente termina quando termina.";
        public const string Cafe = "a cafeteira fica na cozinha. levanta um pouco.";
        public const string Quack = "quack.";
        public const string Hack = "acessando o mainframe...\nburlando o firewall...\nbrincadeira. mas alguém no 3º andar acabou de olhar para o seu nome.";
        public const string Ola = "oi.\n" + Apagado + "(o terminal não deveria responder isso)" + Fim;

        public static string Erro(string s) => "<color=#ff9a8a>" + s + Fim;
    }
}
