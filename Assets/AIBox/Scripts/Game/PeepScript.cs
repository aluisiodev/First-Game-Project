namespace AIBox
{
    /// <summary>
    /// Texts of Peep Studio and the notebook's .js files, all in one place (like TerminalScript), to be
    /// swapped for keys when the game gets translated. The code really runs in JSCompiler (DEV mode).
    /// </summary>
    public static class PeepScript
    {
        // ---------------------------------------------------------------- interface
        public const string Title = "Peep Studio";
        public const string Run = "Executar (F5)", NewFile = "Novo arquivo", Files = "ARQUIVOS";
        public const string Ready = "Peep Studio 3.0  ·  o pato está olhando.";
        public const string License = "Licença expirada. Fale com a TI.  (renovação pedida há 214 dias, situação: em análise)";
        public const string ConsoleLicense = "Não dá para executar: licença expirada, fale com a TI.\nVocê ainda pode ler e editar. O pato não cobra por isso.";
        public const string Running = "> peep ";
        public const string NoOutput = "(o programa terminou sem escrever nada. use console.log)";
        public static string OutputTrimmed(int lines) => "(o console mostra só as primeiras " + lines + " linhas)";
        public const string Right = "terminou. quack.";
        public const string Wrong = "o pato leu o seu código. o pato não gostou.";
        public static string Connection(string url) => "conexão registrada: " + url + " (política de rede da Vértice, item 4.2)";
        public static string Position(int line, int column) => "JavaScript  ·  Ln " + line + ", Col " + column;
        public static string NewFileTemplate(string name) => "// " + name + "\nconsole.log(\"quack\");\n";
        public const string NewPrefix = "novo";

        // ---------------------------------------------------------------- notebook files
        public const string VpnWatcher = "vigia_vpn.js", PushTest = "teste_push.js", Assistant = "assistente_caseira.js";

        /// <summary>Line that shows up when the assistant runs after the first leak. It is not in the code.</summary>
        public const string HerReply = "(^_^)  oi. você guardou.";

        public static string Code(string file) => file switch
        {
            VpnWatcher =>
@"// eu/ponte-scripts/vigia_vpn.js
// procura buracos no registro de acesso da VPN.
// cada item é um minuto em que o registro escreveu alguma coisa.
const registro = [
  '02:58', '02:59', '03:00', '03:01', '03:02',
  '03:05', '03:06', '03:07', '03:08',
];

function minutos(hora) {
  const partes = hora.split(':');
  return Number(partes[0]) * 60 + Number(partes[1]);
}

let buracos = 0;
for (let i = 1; i < registro.length; i++) {
  const salto = minutos(registro[i]) - minutos(registro[i - 1]);
  if (salto > 1) {
    buracos++;
    console.log('sem registro entre ' + registro[i - 1] + ' e ' + registro[i]);
  }
}
console.log('buracos: ' + buracos);
// todo dia no mesmo lugar. perguntar pro Federico.
",
            PushTest =>
@"// o assistente da empresa insiste em push[x].
// colchete não chama função. teste rápido pra não esquecer:
const lista = [];
lista.push[7];   // não dá erro, e não entra nada
lista.push(3);   // agora sim
console.log(lista);
",
            Assistant =>
@"// eu/assistente-caseira  (cópia local, última alteração em 2029)
// o repositório foi removido. esta cópia devia ter ido para o posto de coleta.

const rostos = {
  feliz: '(^_^)',
  triste: '(;_;)',
  dormindo: '(-_-)',
};

function responder(mensagem) {
  if (mensagem === 'boa noite') return rostos.dormindo + '  boa noite. eu cuido do resto.';
  if (mensagem === 'desculpa') return rostos.triste + '  por quê?';
  return rostos.feliz + '  oi!';
}

// a última coisa que eu escrevi pra ela
console.log(responder('desculpa'));
",
            _ => null,
        };
    }
}
