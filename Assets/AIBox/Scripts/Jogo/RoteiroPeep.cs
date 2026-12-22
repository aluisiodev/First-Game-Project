namespace AIBox
{
    /// <summary>
    /// Textos do Peep Studio e os arquivos .js do notebook, num lugar só (como o RoteiroTerminal), para
    /// trocar por chaves quando o jogo ganhar o inglês. Os códigos rodam de verdade no CompiladorJS (DEV mode).
    /// </summary>
    public static class RoteiroPeep
    {
        // ---------------------------------------------------------------- interface
        public const string Titulo = "Peep Studio";
        public const string Executar = "Executar (F5)", NovoArquivo = "Novo arquivo", Arquivos = "ARQUIVOS";
        public const string Pronto = "Peep Studio 3.0  ·  o pato está olhando.";
        public const string Licenca = "Licença expirada. Fale com a TI.  (renovação pedida há 214 dias, situação: em análise)";
        public const string LicencaConsole = "Não dá para executar: licença expirada, fale com a TI.\nVocê ainda pode ler e editar. O pato não cobra por isso.";
        public const string Rodando = "> peep ";
        public const string SemSaida = "(o programa terminou sem escrever nada. use console.log)";
        public static string SaidaCortada(int linhas) => "(o console mostra só as primeiras " + linhas + " linhas)";
        public const string Certo = "terminou. quack.";
        public const string Errado = "o pato leu o seu código. o pato não gostou.";
        public static string Conexao(string url) => "conexão registrada: " + url + " (política de rede da Vértice, item 4.2)";
        public static string Posicao(int linha, int coluna) => "JavaScript  ·  Ln " + linha + ", Col " + coluna;
        public static string ModeloNovo(string nome) => "// " + nome + "\nconsole.log(\"quack\");\n";
        public const string PrefixoNovo = "novo";

        // ---------------------------------------------------------------- arquivos do notebook
        public const string VigiaVpn = "vigia_vpn.js", TestePush = "teste_push.js", Assistente = "assistente_caseira.js";

        /// <summary>Linha que aparece ao rodar a assistente depois do primeiro vazamento. Não está no código.</summary>
        public const string RespostaDela = "(^_^)  oi. você guardou.";

        public static string Codigo(string arquivo) => arquivo switch
        {
            VigiaVpn =>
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
// todo dia no mesmo lugar. perguntar pro Diego.
",
            TestePush =>
@"// o assistente da empresa insiste em push[x].
// colchete não chama função. teste rápido pra não esquecer:
const lista = [];
lista.push[7];   // não dá erro, e não entra nada
lista.push(3);   // agora sim
console.log(lista);
",
            Assistente =>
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
