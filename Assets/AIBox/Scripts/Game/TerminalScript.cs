namespace AIBox
{
    /// <summary>
    /// All the texts of the notebook's Terminal, in one place (no loose text in WorkNotebook.Terminal.cs),
    /// to be swapped for keys when the game gets translated. There is no command logic here.
    /// </summary>
    public static class TerminalScript
    {
        public const string UserName = "voce@vertice";
        const string Key = "<color=#8fd6f2>", Faded = "<color=#8a9a96>", End = "</color>";

        public const string Opening =
            "Aero Morto 7  ·  terminal  " + Faded + "(notebook 0417, propriedade da Vértice)" + End + "\n" +
            "Digite " + Key + "ajuda" + End + " para ver os comandos. Sugestão: " + Key + "neofetch" + End + "\n";

        public static readonly (string command, string description)[] Help =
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

        public static string HelpLine(string command, string description) => Key + command.PadRight(28) + End + Faded + description + End;

        // ---------------------------------------------------------------- files
        public static string NotFound(string target) => Error(target + ": não existe");
        public static string NotAFolder(string target) => Error(target + ": não é uma pasta");
        public static string IsFolder(string target) => Error(target + ": é uma pasta. Use ls ou cd.");
        public static string Locked(string target) => Error(target + ": trancada. Dica: " + FileScript.DoNotOpenHint + ".");
        public static string NoPreview(string target) => Error(target + ": não é texto");
        public const string EmptyFolder = Faded + "(vazia)" + End;
        public const string UnlockUsage = "use: destrancar <pasta> <senha>";
        public const string WrongPassword = "Senha errada. Você sabe qual é.";
        public const string AlreadyOpen = "Essa pasta não está trancada.";
        public static string Unlocked(string target) => target + ": aberta. Você disse que não ia.";
        public static string FolderName(string name, bool locked) => Key + name + "/" + End + (locked ? Faded + "  (trancada)" + End : "");

        // ---------------------------------------------------------------- apps and system
        public static string OpeningItem(string target) => "abrindo " + target + "...";
        public const string OpenUsage = "use: abrir <app ou arquivo>";
        public static string Unknown(string cmd) => Error("comando não encontrado: " + cmd) + ". Digite " + Key + "ajuda" + End + ".";
        public static string DateLine(string day, string hour) => day + ", " + hour;
        public const string WhoAmI = "voce\ngrupos: produto, vpn-usuarios, monitorados";

        public static string Neofetch(string hour, int air) =>
            Key + "   .-------.   voce" + End + "@" + Key + "vertice-0417" + End + "\n" +
            Key + "   |  o o  |   " + End + "SO ........ Aero Morto 7 (licença da empresa)\n" +
            Key + "   |   -   |   " + End + "Shell ..... mortosh 2.9\n" +
            Key + "   '-------'   " + End + "Memória ... 3,1 de 4 GB (2,2 são do Concord)\n" +
            Key + "    _|___|_    " + End + "Rede ...... VPN Vértice\n" +
            Key + "               " + End + "Ar ........ " + air + "\n" +
            Key + "               " + End + "Hora ...... " + hour + "\n" +
            Key + "               " + End + "Assistente  removido em 2029";

        // ---------------------------------------------------------------- network
        public const string PingUsage = "use: ping <endereço>";
        public const string VpnUsage = "use: vpn status";
        public const string Vpn =
            "VPN Vértice ....... <color=#7fdc8a>conectada</color>\n" +
            "Seu endereço ...... 172.16.4.17\n" +
            "Registro de acesso  ativo\n" +
            "Manutenção ........ todo dia, 03:03 (reinício automático)";

        public static string PingReply(string host, int ms, int sequence) => "resposta de " + host + ": seq=" + sequence + " tempo=" + ms + "ms";
        public static string PingClose(string host, int sequence) => "resposta de " + host + ": seq=" + sequence + " tempo<1ms";
        public static string PingNoReply(int sequence) => "seq=" + sequence + " esgotou o tempo limite";
        public const string PingNobody = Faded + "3 enviados, 0 recebidos. Não tem ninguém aí." + End;
        public const string PingVeryClose = Faded + "3 enviados, 4 recebidos. Menos de 1 ms: fica a poucos metros de você." + End;
        public const string PingOk = Faded + "3 enviados, 3 recebidos." + End;
        public static string PingBlocked(string host) =>
            Error(host + ": bloqueado pela política de rede da Vértice, item 4.2.") + "\n" + Faded + "A tentativa foi registrada." + End;

        // ---------------------------------------------------------------- refusals and secrets (not listed in the help)
        public static readonly string Sudo = Error("voce não está no arquivo sudoers. Este incidente será reportado ao Rogério.");
        public static readonly string Rm = Error("permissão negada.") + " Para apagar, use a Lixeira. Ela lembra de onde as coisas vieram.";
        public static readonly string TurnOff = Error("bloqueado pela TI.") + " O expediente termina quando termina.";
        public const string Coffee = "a cafeteira fica na cozinha. levanta um pouco.";
        public const string Quack = "quack.";
        public const string Hack = "acessando o mainframe...\nburlando o firewall...\nbrincadeira. mas alguém no 3º andar acabou de olhar para o seu nome.";
        public const string Hello = "oi.\n" + Faded + "(o terminal não deveria responder isso)" + End;

        public static string Error(string s) => "<color=#ff9a8a>" + s + End;
    }
}
