using System;
using System.Collections.Generic;
using System.Globalization;
using Jint;
using Jint.Runtime;

namespace AIBox
{
    /// <summary>Um caso de teste: argumentos e resultado esperado, escritos como JavaScript literal.</summary>
    public class CasoTeste
    {
        public string args;
        public string esperado;
        public CasoTeste(string args, string esperado) { this.args = args; this.esperado = esperado; }
    }

    public class ResultadoTeste
    {
        public string chamada, esperado, obtido, erro;
        public bool passou;
    }

    public class ResultadoCompilacao
    {
        public bool compilou;
        public string erroCompilacao;
        public int linhaErro;
        public readonly List<ResultadoTeste> testes = new List<ResultadoTeste>();
        public readonly List<string> log = new List<string>();
        /// <summary>Endereços fora da empresa que o código tentou acessar enquanto rodava.</summary>
        public readonly List<string> conexoesExternas = new List<string>();

        public int Passaram
        {
            get { int n = 0; foreach (var t in testes) if (t.passou) n++; return n; }
        }
        public bool TodosPassaram => compilou && testes.Count > 0 && Passaram == testes.Count;
    }

    /// <summary>
    /// "Servidor Ponte": compila (interpreta) o JavaScript do jogador com o Jint e roda os testes do chamado.
    /// O código roda no notebook, que está NA REDE: qualquer ponte.http.post para fora da empresa é registrado.
    /// </summary>
    public class CompiladorJS
    {
        /// <summary>Linhas de saída guardadas por execução (o resto é ignorado).</summary>
        public const int MaxLog = 40;
        public const string HostEmpresa = "https://api.ponte.corp";

        const string Preludio = @"
var console = { log: function() { __log(Array.prototype.slice.call(arguments).map(function(x){ return typeof x === 'string' ? x : __mostrar(x); }).join(' ')); } };
var ponte = {
  log: console.log,
  http: {
    post: function(url, dados) { return __http('POST', String(url), JSON.stringify(dados === undefined ? null : dados)); },
    get: function(url) { return __http('GET', String(url), ''); }
  }
};
function __igual(a, b) {
  if (typeof a === 'number' && typeof b === 'number') return Math.abs(a - b) < 1e-9;
  if (Array.isArray(a) && Array.isArray(b)) {
    if (a.length !== b.length) return false;
    for (var i = 0; i < a.length; i++) if (!__igual(a[i], b[i])) return false;
    return true;
  }
  if (a && b && typeof a === 'object' && typeof b === 'object' && !Array.isArray(a) && !Array.isArray(b)) {
    var ka = Object.keys(a).sort(), kb = Object.keys(b).sort();
    if (ka.length !== kb.length) return false;
    for (var j = 0; j < ka.length; j++) if (ka[j] !== kb[j] || !__igual(a[ka[j]], b[kb[j]])) return false;
    return true;
  }
  return a === b;
}
function __mostrar(v) {
  if (v === undefined) return 'undefined';
  if (typeof v === 'number' || typeof v === 'function') return String(v);
  if (typeof v === 'string') return JSON.stringify(v);
  try { return JSON.stringify(v); } catch (e) { return String(v); }
}
";

        /// <summary>Compila e roda os testes. Nunca lança exceção: tudo vira mensagem no resultado.</summary>
        public ResultadoCompilacao Rodar(string codigo, string nomeFuncao, CasoTeste[] testes)
        {
            var r = new ResultadoCompilacao();
            var motor = Carregar(codigo, r);
            if (motor == null) return r;

            bool existe;
            try { existe = motor.Evaluate("typeof " + nomeFuncao + " === 'function'").AsBoolean(); }
            catch { existe = false; }
            if (!existe)
            {
                r.erroCompilacao = "A função " + nomeFuncao + "(...) não foi encontrada. Confira o nome.";
                return r;
            }
            r.compilou = true;
            Testar(motor, nomeFuncao, testes, r);
            return r;
        }

        /// <summary>Roda um arquivo solto, sem testes (Peep Studio). A saída fica em log.</summary>
        public ResultadoCompilacao Executar(string codigo)
        {
            var r = new ResultadoCompilacao();
            r.compilou = Carregar(codigo, r) != null;
            return r;
        }

        /// <summary>Cria o motor e executa o arquivo. Devolve null (com r.erroCompilacao) se algo falhar.</summary>
        static Engine Carregar(string codigo, ResultadoCompilacao r)
        {
            Engine motor;
            try
            {
                motor = new Engine(o =>
                {
                    o.TimeoutInterval(TimeSpan.FromMilliseconds(1500));
                    o.LimitRecursion(400);
                    o.MaxStatements(4_000_000);
                    o.Culture = CultureInfo.GetCultureInfo("pt-BR");
                });
                motor.SetValue("__log", new Action<string>(s => { if (r.log.Count < MaxLog) r.log.Add(s); }));
                motor.SetValue("__http", new Func<string, string, string, bool>((metodo, url, dados) =>
                {
                    url = url ?? "";
                    if (r.log.Count < MaxLog) r.log.Add("[rede] " + metodo + " " + url);
                    if (!url.StartsWith(HostEmpresa, StringComparison.OrdinalIgnoreCase)) r.conexoesExternas.Add(url);
                    return true;
                }));
                motor.Execute(Preludio);
            }
            catch (Exception e)
            {
                r.erroCompilacao = "Falha interna do servidor Ponte: " + e.Message;
                return null;
            }

            // 1) "Compilar": analisar e executar o arquivo (declara as funções).
            try
            {
                motor.Execute(codigo ?? "");
            }
            catch (JavaScriptException e)
            {
                r.linhaErro = e.Location.Start.Line;
                bool sintaxe = e.Message.Contains("Unexpected") || e.Error.ToString().StartsWith("SyntaxError");
                r.erroCompilacao = (sintaxe ? "Erro de sintaxe" : "Erro ao carregar") +
                                   " na linha " + e.Location.Start.Line + ": " + Traduzir(e.Message);
                return null;
            }
            catch (Exception e)
            {
                r.erroCompilacao = Limite(e) ?? ("Erro: " + e.Message);
                return null;
            }
            return motor;
        }

        // 2) Testes do chamado
        static void Testar(Engine motor, string nomeFuncao, CasoTeste[] testes, ResultadoCompilacao r)
        {
            foreach (var t in testes)
            {
                var rt = new ResultadoTeste { chamada = nomeFuncao + "(" + t.args + ")", esperado = t.esperado };
                string script =
                    "(function(){ var __e = (" + t.esperado + "); var __r = " + nomeFuncao + "(" + t.args + ");" +
                    " return (__igual(__r, __e) ? 'OK|' : 'X|') + __mostrar(__r); })()";
                try
                {
                    string saida = motor.Evaluate(script).ToString();
                    int barra = saida.IndexOf('|');
                    rt.passou = saida.StartsWith("OK|");
                    rt.obtido = barra >= 0 ? saida.Substring(barra + 1) : saida;
                }
                catch (JavaScriptException e)
                {
                    rt.erro = Traduzir(e.Message) + " (linha " + e.Location.Start.Line + ")";
                }
                catch (Exception e)
                {
                    rt.erro = Limite(e) ?? e.Message;
                }
                r.testes.Add(rt);
            }
        }

        static string Limite(Exception e)
        {
            if (e is TimeoutException) return "Tempo esgotado (laço infinito?).";
            if (e is StatementsCountOverflowException) return "Passos demais (laço infinito?).";
            if (e is RecursionDepthOverflowException) return "Recursão profunda demais.";
            return null;
        }

        static string Traduzir(string m)
        {
            if (string.IsNullOrEmpty(m)) return "erro desconhecido";
            int p = m.IndexOf(" (<anonymous>", StringComparison.Ordinal);
            if (p > 0) m = m.Substring(0, p);
            if (m.EndsWith(" is not defined")) return m.Replace(" is not defined", " não está definido");
            if (m.StartsWith("Unexpected token")) return m.Replace("Unexpected token", "Símbolo inesperado");
            if (m.StartsWith("Unexpected end of input")) return "O código terminou antes da hora (falta fechar { ou ( ?)";
            if (m.StartsWith("Cannot read properties of")) return m.Replace("Cannot read properties of", "Não dá para ler propriedades de");
            if (m.Contains("is not a function")) return m.Replace("is not a function", "não é uma função");
            return m;
        }
    }
}
