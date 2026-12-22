using System;
using System.Collections.Generic;
using System.Globalization;
using Jint;
using Jint.Runtime;

namespace AIBox
{
    /// <summary>A test case: arguments and expected result, written as literal JavaScript.</summary>
    public class TestCase
    {
        public string args;
        public string expected;
        public TestCase(string args, string expected) { this.args = args; this.expected = expected; }
    }

    public class TestResult
    {
        public string call, expected, actual, error;
        public bool passed;
    }

    public class CompileResult
    {
        public bool compiled;
        public string compileError;
        public int errorLine;
        public readonly List<TestResult> tests = new List<TestResult>();
        public readonly List<string> log = new List<string>();
        /// <summary>Addresses outside the company that the code tried to reach while running.</summary>
        public readonly List<string> externalConnections = new List<string>();

        public int PassedCount
        {
            get { int n = 0; foreach (var t in tests) if (t.passed) n++; return n; }
        }
        public bool AllPassed => compiled && tests.Count > 0 && PassedCount == tests.Count;
    }

    /// <summary>
    /// "Ponte server": compiles (interprets) the player's JavaScript with Jint and runs the ticket's tests.
    /// The code runs on the notebook, which is ONLINE: any ponte.http.post to outside the company is recorded.
    /// </summary>
    public class JSCompiler
    {
        /// <summary>Output lines kept per run (the rest is ignored).</summary>
        public const int MaxLog = 40;
        public const string CompanyHost = "https://api.ponte.corp";

        const string Prelude = @"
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

        /// <summary>Compiles and runs the tests. Never throws: everything becomes a message in the result.</summary>
        public CompileResult RunCode(string code, string functionLabel, TestCase[] tests)
        {
            var r = new CompileResult();
            var motor = Load(code, r);
            if (motor == null) return r;

            bool exists;
            try { exists = motor.Evaluate("typeof " + functionLabel + " === 'function'").AsBoolean(); }
            catch { exists = false; }
            if (!exists)
            {
                r.compileError = "A função " + functionLabel + "(...) não foi encontrada. Confira o nome.";
                return r;
            }
            r.compiled = true;
            Test(motor, functionLabel, tests, r);
            return r;
        }

        /// <summary>Runs a loose file, without tests (Peep Studio). The output goes to the log.</summary>
        public CompileResult Run(string code)
        {
            var r = new CompileResult();
            r.compiled = Load(code, r) != null;
            return r;
        }

        /// <summary>Creates the engine and runs the file. Returns null (with r.compileError) if something fails.</summary>
        static Engine Load(string code, CompileResult r)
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
                motor.SetValue("__http", new Func<string, string, string, bool>((method, url, data) =>
                {
                    url = url ?? "";
                    if (r.log.Count < MaxLog) r.log.Add("[rede] " + method + " " + url);
                    if (!url.StartsWith(CompanyHost, StringComparison.OrdinalIgnoreCase)) r.externalConnections.Add(url);
                    return true;
                }));
                motor.Execute(Prelude);
            }
            catch (Exception e)
            {
                r.compileError = "Falha interna do servidor Ponte: " + e.Message;
                return null;
            }

            // 1) "Compile": parse and run the file (declares the functions).
            try
            {
                motor.Execute(code ?? "");
            }
            catch (JavaScriptException e)
            {
                r.errorLine = e.Location.Start.Line;
                bool syntax = e.Message.Contains("Unexpected") || e.Error.ToString().StartsWith("SyntaxError");
                r.compileError = (syntax ? "Erro de sintaxe" : "Erro ao carregar") +
                                   " na linha " + e.Location.Start.Line + ": " + Translate(e.Message);
                return null;
            }
            catch (Exception e)
            {
                r.compileError = Limit(e) ?? ("Erro: " + e.Message);
                return null;
            }
            return motor;
        }

        // 2) Ticket tests
        static void Test(Engine motor, string functionLabel, TestCase[] tests, CompileResult r)
        {
            foreach (var t in tests)
            {
                var rt = new TestResult { call = functionLabel + "(" + t.args + ")", expected = t.expected };
                string script =
                    "(function(){ var __e = (" + t.expected + "); var __r = " + functionLabel + "(" + t.args + ");" +
                    " return (__igual(__r, __e) ? 'OK|' : 'X|') + __mostrar(__r); })()";
                try
                {
                    string output = motor.Evaluate(script).ToString();
                    int bar = output.IndexOf('|');
                    rt.passed = output.StartsWith("OK|");
                    rt.actual = bar >= 0 ? output.Substring(bar + 1) : output;
                }
                catch (JavaScriptException e)
                {
                    rt.error = Translate(e.Message) + " (linha " + e.Location.Start.Line + ")";
                }
                catch (Exception e)
                {
                    rt.error = Limit(e) ?? e.Message;
                }
                r.tests.Add(rt);
            }
        }

        static string Limit(Exception e)
        {
            if (e is TimeoutException) return "Tempo esgotado (laço infinito?).";
            if (e is StatementsCountOverflowException) return "Passos demais (laço infinito?).";
            if (e is RecursionDepthOverflowException) return "Recursão profunda demais.";
            return null;
        }

        static string Translate(string m)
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
