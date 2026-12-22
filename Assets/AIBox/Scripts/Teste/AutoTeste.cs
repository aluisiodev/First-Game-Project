using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Teste automático: joga o protótipo sozinho (sem teclado nem mouse), clicando nos mesmos botões que o jogador,
    /// e salva prints + um log em Capturas/teste/. Só é criado pelo menu "AI-Box > Teste automático" do editor.
    /// Cenários: A (modo normal, final caixa fechada), B (DEV mode, final sinal aberto), C (pro player), D (denúncia), E (surto).
    /// </summary>
    public class AutoTeste : MonoBehaviour
    {
        public string cenario = "A";

        EstadoJogo e;
        string pasta, arquivoLog;
        int erros;
        const BindingFlags Privado = BindingFlags.NonPublic | BindingFlags.Instance;

        void Awake() => Application.runInBackground = true;
        void OnEnable() => Application.logMessageReceived += AoLogar;
        void OnDisable() => Application.logMessageReceived -= AoLogar;

        void AoLogar(string msg, string pilha, LogType tipo)
        {
            if (tipo != LogType.Error && tipo != LogType.Exception && tipo != LogType.Assert) return;
            erros++;
            Escrever("!! ERRO: " + msg + "\n" + pilha);
        }

        void Escrever(string linha)
        {
            if (arquivoLog == null) return;
            File.AppendAllText(arquivoLog, "[" + Time.realtimeSinceStartup.ToString("0.0") + "s] " + linha + "\n");
        }

        IEnumerator Start()
        {
            pasta = Path.GetFullPath(Path.Combine(Application.dataPath, "../Capturas/teste"));
            Directory.CreateDirectory(pasta);
            foreach (var f in Directory.GetFiles(pasta, cenario + "_*")) File.Delete(f);
            arquivoLog = Path.Combine(pasta, cenario + "_log.txt");
            Escrever("=== Teste automático · cenário " + cenario + " · " + DateTime.Now);

            yield return null;
            e = FindAnyObjectByType<EstadoJogo>();
            if (e == null) { Escrever("!! sem EstadoJogo na cena"); yield break; }
            if (e.impressora != null) e.impressora.segundosPorPeca = 4f;

            IEnumerator roteiro = cenario switch
            {
                "B" => CenarioB(),
                "C" => CenarioC(),
                "D" => CenarioD(),
                "E" => CenarioE(),
                "M" => CenarioMenu(),
                "N" => CenarioNotebook(),
                "P" => CenarioPeep(),
                _ => CenarioA(),
            };
            float limite = Time.realtimeSinceStartup + 900f;
            while (Time.realtimeSinceStartup < limite)
            {
                bool continuar;
                try { continuar = roteiro.MoveNext(); }
                catch (Exception ex) { Escrever("!! EXCEÇÃO NO TESTE: " + ex); erros++; break; }
                if (!continuar) break;
                yield return roteiro.Current;
            }
            if (Time.realtimeSinceStartup >= limite) Escrever("!! tempo esgotado");
            yield return Foto("zz_ultima_tela");
            Escrever("=== FIM · tela: \"" + (e.telaTexto != null ? e.telaTexto.TituloAtual : "") + "\" · fimDeJogo=" + e.fimDeJogo + " · erros=" + erros);
            File.WriteAllText(Path.Combine(pasta, cenario + "_resultado.txt"),
                "cenario=" + cenario + "\nfinal=" + (e.telaTexto != null ? e.telaTexto.TituloAtual : "") + "\nfimDeJogo=" + e.fimDeJogo + "\nerros=" + erros + "\n");
            yield return new WaitForSeconds(1f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        // =====================================================================
        // Cenários
        // =====================================================================
        IEnumerator CenarioA()
        {
            // ---------- menu (boot inteiro, sem pular)
            yield return Esperar(1.0f);
            yield return Foto("00_menu_porta");
            yield return Esperar(2.6f);
            yield return Foto("00a_boot");
            yield return EsperarMenuCRT(false);
            yield return Foto("00b_menu_crt");
            var md = FindAnyObjectByType<MenuDiegetico>();
            var nav = md.tela.Navegacao;
            Verificar(nav.Itens[nav.Selecionado].rotulo == "NOVO JOGO", "menu começa em NOVO JOGO");
            nav.Mover(+1);
            Verificar(nav.Itens[nav.Selecionado].rotulo == "CONFIGURAÇÕES", "seta para baixo pula CONTINUAR (sem salvamento)");
            nav.Mover(-1);
            Verificar(nav.Itens[nav.Selecionado].rotulo == "NOVO JOGO", "seta para cima volta");
            nav.Mover(-1);
            Verificar(nav.Itens[nav.Selecionado].rotulo == "DESLIGAR", "a lista dá a volta");
            yield return Clicar("CRÉDITOS");
            yield return Esperar(0.3f);
            yield return Foto("00c_creditos");
            yield return Clicar("VOLTAR");
            yield return Esperar(0.3f);
            Verificar(md.tela.MostrandoMenu, "VOLTAR volta ao menu");
            yield return Clicar("DEV mode");
            Verificar(md.ModoDev, "DEV MODE liga pelo CRT");
            yield return Foto("01_menu_dev_on");
            yield return Clicar("DEV mode");
            yield return ComecarPeloMenu();
            yield return Esperar(2.5f);
            yield return Foto("02_abertura");
            yield return PularTexto();
            Verificar(!e.modoDev, "modo normal ativo");

            // ---------- dia 1
            yield return Esperar(1.5f);
            yield return Foto("03_acordou_dia1");
            Estado("acordou");
            yield return TourDaCasa();
            yield return IrPara(9 * 60);
            yield return AbrirNotebook();
            yield return Foto("04_chamada_tocando");
            yield return Chamada("04", "Vi. Dobrar", "Faz sentido", "Combinado");
            yield return Esperar(5f);
            yield return Foto("06_chat_depois_da_daily");
            yield return FotosDaMesa();
            yield return ResolverComIA("CH-2101", false, "07");
            yield return ResolverSozinho("CH-2102", true, "09");
            yield return TourNavegador("10");
            yield return ConversarComIA("11", "oi", "quem é você?", "você joga videogame?");
            yield return JogarVideogame("12", 1);
            yield return IrPara(21 * 60 + 1);
            yield return PedidoDaIA("13_pedido_webcam", "Não");
            yield return IrPara(22 * 60 + 31);
            yield return Esperar(1f);
            yield return Foto("14_tv_ligou_sozinha");
            yield return Dormir("15");

            // ---------- dia 2
            yield return Esperar(1.5f);
            Estado("dia 2");
            yield return IrPara(9 * 60);
            yield return AbrirNotebook();
            yield return Chamada("16", "dica para o CH-2201", "Valeu");
            yield return Esperar(3f);
            yield return ResolverComIA("CH-2201", true, "17");
            yield return ResolverSozinho("CH-2202", true, "18");
            yield return IrPara(21 * 60 + 1);
            yield return PedidoDaIA("19_pedido_impressora", "Ligar a impressora");
            yield return Esperar(5f);
            yield return OlharImpressora("20");
            yield return IrPara(24 * 60 + 31);
            yield return Esperar(1.5f);
            yield return Foto("21_apagao");
            yield return Esperar(8f);
            yield return Dormir("22");

            // ---------- dia 3
            yield return Esperar(1.5f);
            Estado("dia 3");
            yield return IrPara(9 * 60);
            yield return AbrirNotebook();
            yield return Chamada("23", "Vi. O desenvolvedor", "Entendido");
            yield return Esperar(3f);
            yield return ResolverComIA("CH-2301", false, "24");
            Verificar(e.Vazamentos == 1, "1 vazamento depois do CH-2301");
            yield return Esperar(3f);
            yield return Foto("26_roteador_piscando");
            yield return ResolverComIA("CH-2302", false, "27");
            yield return Esperar(24f);
            yield return AbrirNotebook();
            yield return Clicar("Chat da equipe");
            yield return Foto("28_firewall_rogerio");
            Sair();
            yield return IrPara(23 * 60 + 1);
            yield return Esperar(3f);
            yield return Foto("29_impressora_olho");
            yield return IrPara(25 * 60 + 1);
            yield return Esperar(2f);
            yield return Foto("30_climax_monitor");
            yield return Climax("31", "Puxar a tomada");
            yield return Final("33");
        }

        /// <summary>Só o menu (fotos para validar a fase 2): porta, boot, menu, créditos, DEV MODE e a viagem do Novo Jogo.</summary>
        IEnumerator CenarioMenu()
        {
            yield return Esperar(1.0f);
            yield return Foto("00_menu_porta");
            yield return Esperar(2.6f);
            yield return Foto("00a_boot");
            yield return Esperar(3.0f);
            yield return Foto("00a_boot_discos");
            yield return EsperarMenuCRT(false);
            yield return Esperar(1.5f);
            yield return Foto("00b_menu_crt");
            var md = FindAnyObjectByType<MenuDiegetico>();
            md.tela.Navegacao.Mover(+1);
            yield return Esperar(0.3f);
            yield return Foto("00b_menu_selecao");
            yield return Clicar("CRÉDITOS");
            yield return Esperar(0.3f);
            yield return Foto("00c_creditos");
            yield return Clicar("VOLTAR");
            yield return Clicar("DEV mode");
            yield return Esperar(0.3f);
            yield return Foto("01_menu_dev_on");
            yield return Clicar("NOVO JOGO");
            yield return Esperar(1.2f);
            yield return Foto("02_viagem");
            float limite = Time.realtimeSinceStartup + 8f;
            while (e.telaTexto != null && !e.telaTexto.Aberta && !e.comecou && Time.realtimeSinceStartup < limite) yield return null;
            yield return Esperar(1f);
            yield return Foto("03_abertura");
            Verificar(e.telaTexto != null && e.telaTexto.Aberta, "a abertura apareceu depois do menu");
        }

        /// <summary>Só fotos do notebook (SO Panteão), de perto: área de trabalho, apps, sites, celular e a notificação da daily.</summary>
        IEnumerator CenarioNotebook()
        {
            yield return ComecarPeloMenu();
            yield return PularTexto();
            yield return Esperar(1.5f);
            yield return IrPara(8 * 60 + 40);
            yield return AbrirNotebook();
            var mesa = FindAnyObjectByType<MesaTrabalho>();
            if (mesa != null) mesa.IrPara(mesa.vistaNotebook);
            yield return Esperar(1.4f);
            yield return Foto("01_concord_antes_da_daily");
            yield return Clicar("Pastas");
            yield return Esperar(0.4f);
            yield return Foto("02_pastas");
            var nb = FindAnyObjectByType<NotebookTrabalho>();
            nb.AbrirCaminho("Chamados/anotacoes.txt");
            yield return Esperar(0.4f);
            yield return Foto("02b_bloco_de_notas");
            nb.AbrirCaminho("nao_abrir");
            yield return Esperar(0.4f);
            yield return Foto("02c_pasta_com_senha");
            yield return Clicar("PomboMail");
            yield return Esperar(0.4f);
            yield return Foto("03_pombomail");
            yield return Clicar("Kez(i)avana");
            yield return Clicar("Portal Agora");
            yield return Esperar(0.4f);
            yield return Foto("04_portal_agora");
            yield return Clicar("desligados.net");
            yield return Esperar(0.4f);
            yield return Foto("05_desligados");
            nb.Navegar("alulugle.com", false);
            yield return Esperar(0.4f);
            yield return Foto("05b_alulugle");
            nb.Navegar("chuva acida", false);
            yield return Esperar(0.4f);
            yield return Foto("05c_busca");
            nb.Navegar("climaselva.com", false);
            yield return Esperar(0.4f);
            yield return Foto("05d_clima");
            nb.Navegar("pileunderflow.com", false);
            yield return Esperar(0.4f);
            yield return Foto("05f_pilha_lista");
            nb.Navegar("pileunderflow.com/p/2101", false);
            yield return Esperar(0.4f);
            yield return Foto("05g_pilha_puzzle");
            ConferirPilha(nb);
            nb.Navegar("anc.gov.br/denuncia", false);
            yield return Esperar(0.4f);
            yield return Foto("05e_404");
            yield return Clicar("Pedido Já");
            yield return Esperar(0.4f);
            yield return Foto("06_celular_pedido_ja");
            yield return Clicar("Guardar o celular");
            yield return Esperar(0.4f);
            yield return Foto("07_janelas_abertas");
            // Maximiza o navegador (botão □ da barra de título), fotografa e restaura.
            Button maximizar = null;
            foreach (var bt in FindObjectsByType<Button>())
                if (bt.name == "Botao_Maximizar" && bt.transform.parent != null && bt.transform.parent.parent != null &&
                    bt.transform.parent.parent.name == "Janela_Navegador") maximizar = bt;
            if (maximizar == null) { Escrever("!! botão maximizar do navegador não encontrado"); erros++; }
            else
            {
                maximizar.onClick.Invoke();
                yield return Esperar(0.4f);
                yield return Foto("07b_navegador_maximizado");
                maximizar.onClick.Invoke();
            }
            yield return Clicar("Iniciar");
            yield return Esperar(0.3f);
            yield return Foto("07c_menu_iniciar");
            yield return Clicar("Iniciar");
            yield return Clicar("Terminal");
            foreach (var linha in new[] { "neofetch", "ls", "cat nao_abrir/leia_isto.txt", "vpn status", "ping 10.66.0.7" }) nb.RodarNoTerminal(linha);
            yield return Esperar(0.4f);
            yield return Foto("07d_terminal");
            foreach (var linha in new[] { "limpar", "ajuda", "destrancar nao_abrir 0712", "cd nao_abrir", "ls", "ping google.com", "sudo su" }) nb.RodarNoTerminal(linha);
            yield return Esperar(0.4f);
            yield return Foto("07e_terminal_senha");
            nb.RodarNoTerminal("sair");
            nb.AbrirCaminho("Trabalho/vigia_vpn.js");
            nb.ExecutarNoPeep();
            Verificar(nb.SaidaDoPeep.Contains("licença expirada"), "Peep Studio não executa no modo normal");
            yield return Esperar(0.4f);
            yield return Foto("07f_peep_sem_licenca");
            yield return IrPara(9 * 60 + 1);
            yield return Esperar(0.8f);
            yield return Foto("08_notificacao_daily");
            if (mesa != null) mesa.IrPara(mesa.pontoVista);
            yield return Esperar(1.2f);
            yield return Foto("09_mesa_visao_geral");
        }

        /// <summary>Peep Studio no DEV mode: executa de verdade, erros, rede, edição, Esc e a resposta depois do vazamento.</summary>
        /// <summary>Abre a lista e todas as perguntas do pileunderflow (dia 3). Texto que não cabe na caixa some sem erro: aqui ele vira erro.</summary>
        void ConferirPilha(NotebookTrabalho nb)
        {
            int hoje = e.dia, abertas = 0, cortados = 0;
            e.dia = 3;
            var pagina = typeof(NotebookTrabalho).GetField("paginaPilha", Privado).GetValue(nb) as GameObject;
            var urls = new System.Collections.Generic.List<string> { RoteiroPilha.Endereco };
            foreach (var p in RoteiroPilha.Perguntas(e)) urls.Add(p.Url);
            foreach (var url in urls)
            {
                nb.Navegar(url, false);
                abertas++;
                foreach (var t in pagina.GetComponentsInChildren<Text>())
                {
                    if (t.text.Length == 0 || t.verticalOverflow == VerticalWrapMode.Overflow) continue;
                    if (t.preferredHeight <= t.rectTransform.rect.height + 1f) continue;
                    if (t.name == "Trecho") continue; // o resumo na lista mostra só 2 linhas
                    cortados++;
                    Escrever("   texto cortado em " + url + ": \"" + t.text + "\" precisa de " + t.preferredHeight + ", tem " + t.rectTransform.rect.height);
                }
            }
            e.dia = hoje;
            Verificar(cortados == 0, "pileunderflow: " + abertas + " páginas sem texto cortado");
            nb.Navegar(RoteiroPilha.Endereco, false);
        }

        IEnumerator CenarioPeep()
        {
            yield return EsperarMenuCRT(true);
            yield return Clicar("DEV mode");
            yield return ComecarPeloMenu();
            yield return Esperar(1f);
            yield return PularTexto();
            Verificar(e.modoDev, "DEV mode ativo");
            yield return Esperar(1f);
            yield return IrPara(8 * 60 + 40);
            yield return AbrirNotebook();
            var mesa = FindAnyObjectByType<MesaTrabalho>();
            if (mesa != null) mesa.IrPara(mesa.vistaNotebook);
            yield return Esperar(1.4f);
            var nb = e.notebook;
            var campo = typeof(NotebookTrabalho).GetField("campoPeep", Privado).GetValue(nb) as InputField;

            // o compilador dos chamados foi dividido para servir à IDE: confere que ele continua igual
            var js = new CompiladorJS();
            foreach (var d in RoteiroChamados.Todos())
                Verificar(js.Rodar(d.solucaoIA, d.funcao, d.testes).TodosPassaram, d.id + " passa com a solução da IA");
            var inicial = RoteiroChamados.Todos()[0];
            var vazio = js.Rodar(inicial.codigoInicial, inicial.funcao, inicial.testes);
            Verificar(vazio.compilou && !vazio.TodosPassaram, "código inicial compila e não passa");
            Verificar(!js.Rodar("var x = 1;", inicial.funcao, inicial.testes).compilou, "função ausente não compila");
            Verificar(js.Executar("while (true) {}").erroCompilacao.Contains("laço infinito"), "laço infinito é interrompido");

            // pileunderflow: cada exemplo roda e escreve exatamente o que o site mostra, sem resolver o chamado
            int diaDeHoje = e.dia;
            for (e.dia = 1; e.dia <= 3; e.dia++)
            {
                int dosChamados = 0;
                foreach (var p in RoteiroPilha.Perguntas(e)) if (p.chamado != null) dosChamados++;
                Verificar(dosChamados == e.dia * 2, "dia " + e.dia + ": " + dosChamados + " perguntas de chamados");
            }
            e.dia = 3;
            var perguntas = RoteiroPilha.Perguntas(e);
            foreach (var p in perguntas)
            {
                if (!p.codigo) continue;
                var saida = js.Executar(p.exemplo);
                string escrito = string.Join("\n", saida.log);
                Verificar(saida.compilou && escrito == p.saida, "exemplo " + p.id + " escreve o que o site mostra" + (escrito == p.saida ? "" : " (veio: " + escrito + ")"));
                foreach (var d in RoteiroChamados.Todos())
                    if (p.exemplo.Contains(d.funcao) || js.Rodar(p.exemplo, d.funcao, d.testes).compilou) Verificar(false, "exemplo " + p.id + " entrega o " + d.id);
            }
            e.dia = diaDeHoje;
            nb.AbrirCaminho("Trabalho");
            yield return Clicar("Kez(i)avana");
            nb.Navegar("pileunderflow.com", false);
            yield return Esperar(0.3f);
            yield return Foto("00_pilha_lista");
            ConferirPilha(nb);
            nb.Navegar("repetidos", false);
            yield return Esperar(0.3f);
            yield return Foto("00a_alulugle_acha_pergunta");
            yield return Clicar("Como saber se já passei");
            yield return Esperar(0.3f);
            yield return Foto("00b_pilha_pergunta");
            var rolagem = typeof(NotebookTrabalho).GetField("rolagemPilha", Privado).GetValue(nb) as ScrollRect;
            rolagem.verticalNormalizedPosition = 0f;
            yield return Esperar(0.2f);
            yield return Foto("00b2_pilha_pergunta_fim");
            yield return Clicar("Testar no Peep Studio");
            nb.ExecutarNoPeep();
            Verificar(nb.SaidaDoPeep.Contains("2") && nb.SaidaDoPeep.Contains("false"), "exemplo copiado roda no Peep Studio");
            yield return Esperar(0.3f);
            yield return Foto("00c_pilha_no_peep");

            nb.AbrirCaminho("Trabalho/vigia_vpn.js");
            yield return Esperar(0.3f);
            nb.ExecutarNoPeep();
            Verificar(nb.SaidaDoPeep.Contains("sem registro entre 03:02 e 03:05"), "vigia_vpn.js acha o buraco");
            yield return Esperar(0.3f);
            yield return Foto("01_peep_vigia_vpn");

            nb.AbrirCaminho("Chamados/teste_push.js");
            nb.ExecutarNoPeep();
            Verificar(nb.SaidaDoPeep.Contains("[3]"), "teste_push.js mostra [3]");

            // digitação de verdade no campo: letras, Tab e Esc
            campo.ActivateInputField();
            yield return Esperar(0.3f);
            campo.caretPosition = campo.text.Length;
            foreach (char ch in "\n\tif (a<b>c)") campo.ProcessEvent(new Event { type = EventType.KeyDown, character = ch });
            yield return Esperar(0.2f);
            Verificar(campo.text.EndsWith("\n  if (a<b>c)"), "digitar no editor (Tab vira 2 espaços)");
            campo.ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
            campo.DeactivateInputField();
            yield return Esperar(0.2f);
            Verificar(campo.text.EndsWith("\n  if (a<b>c)"), "Esc não apaga o que foi digitado");
            nb.ExecutarNoPeep();
            Verificar(nb.SaidaDoPeep.Contains("não gostou"), "erro de sintaxe aparece");
            yield return Esperar(0.3f);
            yield return Foto("02_peep_erro");

            // arquivo longo: o cursor no fim rola a página e os números continuam alinhados
            yield return Clicar("Novo arquivo");
            var sb = new System.Text.StringBuilder("ponte.http.post('http://exemplo.com/x', { a: 1 });\n");
            for (int i = 2; i <= 60; i++) sb.Append("console.log('linha " + i + "'); // comentário número " + i + (i == 58 ? " bem comprido, para ver a linha quebrar na tela sem perder a conta dos números" : "") + "\n");
            campo.ActivateInputField();
            yield return Esperar(0.3f);
            campo.text = sb.ToString();
            yield return Esperar(0.2f);
            campo.caretPosition = campo.text.Length;
            yield return Esperar(0.3f);
            nb.ExecutarNoPeep();
            Verificar(nb.SaidaDoPeep.Contains("conexão registrada: http://exemplo.com/x") && e.Vazamentos == 0, "rede só avisa, sem contar vazamento");
            yield return Esperar(0.3f);
            yield return Foto("03_peep_arquivo_longo");
            campo.DeactivateInputField();

            nb.RodarNoTerminal("destrancar nao_abrir 0712");
            nb.AbrirCaminho("nao_abrir/assistente_caseira.js");
            nb.ExecutarNoPeep();
            Verificar(!nb.SaidaDoPeep.Contains("você guardou"), "assistente quieta antes do vazamento");
            e.RegistrarVazamento("teste", "http://10.66.0.7:8080/cache");
            nb.ExecutarNoPeep();
            Verificar(nb.SaidaDoPeep.Contains("você guardou"), "assistente responde depois do vazamento");
            yield return Esperar(0.3f);
            yield return Foto("04_peep_assistente");
            yield return Clicar("Terminal");
            nb.RodarNoTerminal("limpar");
            nb.RodarNoTerminal("ping 10.66.0.7");
            yield return Esperar(0.3f);
            yield return Foto("05_terminal_ping_depois");
            int hojeP = e.dia;
            e.dia = 3;
            yield return Clicar("Kez(i)avana");
            nb.Navegar("pileunderflow.com/p/2301", false);
            var fimP = typeof(NotebookTrabalho).GetField("rolagemPilha", Privado).GetValue(nb) as ScrollRect;
            yield return Esperar(0.2f);
            fimP.verticalNormalizedPosition = 0f;
            yield return Esperar(0.2f);
            Verificar(RoteiroPilha.Achar(e, 2301).comentarios.Length == 3, "ela comenta no pileunderflow depois do vazamento");
            yield return Foto("06_pilha_ela_comenta");
            e.dia = hojeP;
        }

        IEnumerator CenarioB()
        {
            yield return EsperarMenuCRT(true);
            yield return Clicar("DEV mode");
            yield return ComecarPeloMenu();
            yield return Esperar(1f);
            yield return PularTexto();
            Verificar(e.modoDev, "DEV mode ativo");

            yield return Esperar(1f);
            yield return IrPara(9 * 60);
            yield return AbrirNotebook();
            yield return Chamada("01", "E se alguém", "Na verdade", "Não tô", "Entendi");
            Verificar(e.advertencias == 1 && e.marinaSabe, "Marina registrou advertência");
            yield return Esperar(3f);
            yield return ResolverComIA("CH-2101", false, "02");
            yield return EscreverNoChat("03", "Marina, posso adiar o CH-2102? não vou conseguir hoje");
            yield return Esperar(4f);
            yield return Foto("04_chat_adiamento");
            yield return IrPara(21 * 60 + 1);
            yield return PedidoDaIA("05_pedido_webcam", "Plugar a webcam");
            Verificar(e.webcamConectada, "webcam conectada");
            yield return Esperar(2f);
            yield return Foto("06_webcam_ligada");
            // virar a noite até desmaiar
            Sair();
            yield return IrPara(e.HoraDesmaio - 2f);
            e.AvancarTempo(3f, false);
            yield return Esperar(2f);
            yield return Foto("07_desmaiou_interludio");
            yield return PularTexto();
            yield return Esperar(2f);
            Estado("dia 2 depois do desmaio");
            Verificar(e.minutos >= 10 * 60 && e.chamadaPerdida, "acordou tarde e perdeu a daily");
            yield return Foto("08_acordou_tarde");
            yield return ResolverComIA("CH-2201", false, "09");
            Verificar(e.Vazamentos == 1, "vazamento do CH-2201");
            yield return ResolverComIA("CH-2202", false, "11");
            yield return Esperar(2f);
            yield return Dormir("13");
            yield return IrPara(9 * 60);
            yield return AbrirNotebook();
            yield return Chamada("14", "Vou entregar tudo", "Até");
            yield return Esperar(2f);
            yield return ResolverComIA("CH-2301", false, "15");
            yield return Esperar(7f);
            yield return Final("17");
        }

        IEnumerator CenarioC()
        {
            yield return Esperar(1.5f);
            yield return ComecarPeloMenu();
            yield return Esperar(1f);
            yield return PularTexto();
            for (int dia = 1; dia <= 3; dia++)
            {
                yield return Esperar(1f);
                yield return IrPara(9 * 60);
                yield return AbrirNotebook();
                yield return Chamada("d" + dia, dia == 3 ? "Vou entregar tudo" : "Tudo certo", "Até", "Bora", "Combinado");
                yield return Esperar(2f);
                foreach (var c in e.chamados)
                    if (c.def.dia == dia && c.status == "Aberto") yield return ResolverSozinho(c.def.id, false, null);
                yield return JogarVideogame("d" + dia + "_jogo", dia == 3 ? EstadoJogo.VitoriasParaPro - 6 : 3);
                yield return TomarRemedio();
                if (dia < 3) yield return Dormir("d" + dia);
            }
            yield return AbrirNotebook();
            yield return Clicar("Kez(i)avana");
            yield return Clicar("NEON DUELO");
            yield return Esperar(1f);
            yield return Foto("ranking_mestre");
            Sair();
            yield return IrPara(25 * 60 + 1);
            yield return Esperar(2f);
            yield return Climax("climax", "Não. Boa noite.");
            yield return Esperar(2f);
            yield return Dormir("dormir_final");
            yield return Final("final");
        }

        IEnumerator CenarioD()
        {
            yield return Esperar(1.5f);
            yield return ComecarPeloMenu();
            yield return Esperar(1f);
            yield return PularTexto();
            yield return Esperar(1f);
            yield return IrPara(20 * 60);
            yield return Dormir(null);
            yield return IrPara(20 * 60);
            yield return Dormir(null);
            yield return IrPara(9 * 60);
            yield return AbrirNotebook();
            yield return Chamada("chamada_rogerio", "preciso te contar", "Eu tenho uma IA", "espera");
            yield return Esperar(4f);
            yield return Final("final");
        }

        IEnumerator CenarioE()
        {
            yield return Esperar(1.5f);
            yield return ComecarPeloMenu();
            yield return Esperar(1f);
            yield return PularTexto();
            yield return Esperar(1f);
            yield return IrPara(9 * 60);
            yield return AbrirNotebook();
            yield return Chamada("e1", "Tudo certo", "Até");
            for (int dia = 1; dia <= 2; dia++)
            {
                yield return Esperar(1f);
                foreach (var c in e.chamados) if (c.def.dia == dia) { c.status = "Aprovado"; }
                yield return IrPara(e.HoraDesmaio - 2f);
                e.AvancarTempo(3f, false);
                yield return Esperar(1.5f);
                yield return Foto("desmaio_" + dia);
                yield return PularTexto();
            }
            yield return Esperar(1f);
            foreach (var c in e.chamados) if (c.status == "Aberto") c.status = "Aprovado";
            Estado("dia 3, depois de 2 desmaios");
            yield return IrPara(25 * 60 + 1);
            yield return Esperar(2f);
            yield return Climax("climax", "Não. Boa noite.");
            yield return Esperar(2f);
            yield return Dormir(null);
            yield return Final("final");
        }

        // =====================================================================
        // Ações
        // =====================================================================
        IEnumerator Esperar(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Foto(string nome)
        {
            if (nome == null) yield break;
            yield return new WaitForEndOfFrame();
            string caminho = Path.Combine(pasta, cenario + "_" + nome + ".png");
            ScreenCapture.CaptureScreenshot(caminho);
            Escrever("foto " + nome + "  ·  " + e.Hora + "  ·  pensando: " + (e.PensamentoAtual ?? "-"));
            yield return null;
            yield return null;
        }

        void Estado(string etapa)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("estado [" + etapa + "] dia " + e.dia + " " + e.Hora + " · fome " + (int)e.fome + " sono " + (int)e.cansaco + " paranoia " + (int)e.paranoia);
            sb.Append(" · adv " + e.advertencias + " · vaz " + e.Vazamentos + " · acesso " + e.AcessoIA + " · vitorias " + e.vitoriasVideogame + " · desmaios " + e.desmaios);
            sb.Append("\n      chamados:");
            foreach (var c in e.chamados) sb.Append(" " + c.def.id + "=" + c.status + (c.liberado ? "" : "(bloq)"));
            Escrever(sb.ToString());
        }

        void Verificar(bool ok, string oque)
        {
            Escrever((ok ? "OK    " : "!! FALHOU ") + oque);
            if (!ok) erros++;
        }

        IEnumerator IrPara(float minuto)
        {
            if (e.minutos < minuto) e.minutos = minuto;
            yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>Espera o boot do CRT terminar e o menu aparecer (pular = aperta "qualquer tecla" para cortar o boot).</summary>
        IEnumerator EsperarMenuCRT(bool pular)
        {
            var md = FindAnyObjectByType<MenuDiegetico>();
            if (md == null || md.tela == null) { Escrever("!! sem menu diegético na cena"); erros++; yield break; }
            float limite = Time.realtimeSinceStartup + 25f;
            if (pular)
            {
                yield return Esperar(0.6f);
                if (md.boot != null) md.boot.Pular();
            }
            while (!md.tela.MostrandoMenu && Time.realtimeSinceStartup < limite) yield return null;
            Verificar(md.tela.MostrandoMenu, "menu apareceu no CRT" + (pular ? " (boot pulado)" : ""));
            yield return Esperar(0.4f);
        }

        /// <summary>Escolhe NOVO JOGO no CRT e espera a câmera do menu chegar ao jogador (a abertura só abre depois da viagem).</summary>
        IEnumerator ComecarPeloMenu()
        {
            var md = FindAnyObjectByType<MenuDiegetico>();
            if (md != null && md.tela != null && !md.tela.MostrandoMenu) yield return EsperarMenuCRT(true);
            yield return Clicar("NOVO JOGO");
            float limite = Time.realtimeSinceStartup + 8f;
            while (e.telaTexto != null && !e.telaTexto.Aberta && !e.comecou && Time.realtimeSinceStartup < limite)
                yield return null;
        }

        IEnumerator PularTexto()
        {
            float limite = Time.realtimeSinceStartup + 5f;
            while (e.telaTexto != null && e.telaTexto.Aberta && !e.telaTexto.MostrandoBotoes && Time.realtimeSinceStartup < limite)
            {
                e.telaTexto.Pular();
                yield return null;
                yield return null;
            }
        }

        /// <summary>App em uso (notebook ou terminal): na mesa os dois ficam abertos, então os cliques procuram nele primeiro.</summary>
        GameObject escopo;

        void Sair()
        {
            escopo = null;
            if (e.jogador != null && e.jogador.EmFoco) e.jogador.SairDoFoco();
        }

        static string Rotulo(Button b)
        {
            var t = b.GetComponentInChildren<Text>();
            return t != null ? t.text : "";
        }

        List<Button> BotoesAtivos()
        {
            var l = new List<Button>();
            foreach (var b in FindObjectsByType<Button>())
                if (b.isActiveAndEnabled && b.interactable) l.Add(b);
            return l;
        }

        IEnumerator Clicar(string contem, float espera = 6f)
        {
            float limite = Time.realtimeSinceStartup + espera;
            while (Time.realtimeSinceStartup < limite)
            {
                var candidatos = BotoesAtivos();
                if (escopo != null)
                    candidatos.Sort((a, b) => (b.transform.IsChildOf(escopo.transform) ? 1 : 0).CompareTo(a.transform.IsChildOf(escopo.transform) ? 1 : 0));
                foreach (var b in candidatos)
                {
                    if (Rotulo(b).IndexOf(contem, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    Escrever("clique: " + Rotulo(b).Replace("\n", " "));
                    b.onClick.Invoke();
                    yield return null;
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Escrever("!! botão não encontrado: " + contem);
            erros++;
        }

        IEnumerator ClicarExato(string rotulo)
        {
            foreach (var b in BotoesAtivos())
            {
                if (Rotulo(b) != rotulo) continue;
                Escrever("clique: " + rotulo);
                b.onClick.Invoke();
                yield return null;
                yield break;
            }
            Escrever("!! botão não encontrado (exato): " + rotulo);
            erros++;
        }

        /// <summary>Clica > e depois < na MESMA linha do puzzle (volta ao valor certo, mas testa os botões).</summary>
        IEnumerator SetasDaMesmaLinha()
        {
            foreach (var b in BotoesAtivos())
            {
                if (Rotulo(b) != "<b>></b>") continue;
                Button volta = null;
                foreach (var irmao in b.transform.parent.GetComponentsInChildren<Button>())
                    if (Rotulo(irmao) == "<b><</b>") volta = irmao;
                if (volta == null) continue;
                b.onClick.Invoke();
                yield return null;
                volta.onClick.Invoke();
                Escrever("setas > e < na linha " + b.transform.parent.name);
                yield return null;
                yield break;
            }
            Escrever("!! setas do puzzle não encontradas");
            erros++;
        }

        IEnumerator AbrirNotebook()
        {
            if (!e.notebook.Aberto)
            {
                Sair();
                yield return Esperar(0.4f);
                e.notebook.Interagir(e.jogador); // senta à mesa: notebook à esquerda, terminal à direita
                yield return Esperar(1f);
                Verificar(e.jogador.Focado is MesaTrabalho && e.notebook.Aberto, "sentou à mesa (notebook aberto)");
            }
            escopo = e.notebook.RaizUI;
        }

        /// <summary>Sentado: telas dentro dos modelos (sem janela por cima), visão geral e de perto de cada uma.</summary>
        IEnumerator FotosDaMesa()
        {
            var mesa = FindAnyObjectByType<MesaTrabalho>();
            if (mesa == null || !mesa.Sentado) { Escrever("!! não está sentado à mesa"); erros++; yield break; }
            var canvasNote = e.notebook.RaizUI != null ? e.notebook.RaizUI.GetComponent<Canvas>() : null;
            Verificar(canvasNote != null && canvasNote.renderMode == RenderMode.WorldSpace, "notebook desenhado na tela do modelo");
            yield return Foto("06b_mesa_visao_geral");
            mesa.IrPara(mesa.vistaNotebook);
            yield return Esperar(1.2f);
            yield return Foto("06c_mesa_perto_notebook");
            mesa.IrPara(mesa.vistaPC);
            yield return Esperar(1.2f);
            yield return Foto("06d_mesa_perto_pc");
            mesa.IrPara(mesa.pontoVista);
            yield return Esperar(1f);
        }

        IEnumerator AbrirPC()
        {
            if (!e.pcIA.TerminalAberto)
            {
                if (!(e.jogador.Focado is MesaTrabalho)) { Sair(); yield return Esperar(0.4f); }
                e.pcIA.Interagir(e.jogador); // liga o PC (se preciso) e senta à mesa; se já estava sentado, só abre o terminal
                yield return Esperar(1.2f);
                Verificar(e.pcIA.TerminalAberto && e.notebook.Aberto, "terminal e notebook abertos juntos na mesa");
            }
            escopo = e.pcIA.RaizUI;
        }

        List<Button> OpcoesDaChamada()
        {
            var l = new List<Button>();
            foreach (var b in BotoesAtivos())
            {
                string r = Rotulo(b);
                if (r.Length > 3 && char.IsDigit(r[0]) && r[1] == '.') l.Add(b);
            }
            l.Sort((a, b) => string.CompareOrdinal(Rotulo(a), Rotulo(b)));
            return l;
        }

        IEnumerator Chamada(string prefixo, params string[] escolhas)
        {
            if (!e.chamadaEmAndamento)
            {
                bool tocando = false;
                foreach (var b in BotoesAtivos()) if (Rotulo(b) == "Atender") tocando = true;
                yield return Clicar(tocando ? "Atender" : "Entrar na daily");
            }
            int passo = 0;
            float limite = Time.realtimeSinceStartup + 90f;
            while (e.chamadaEmAndamento && Time.realtimeSinceStartup < limite)
            {
                var opcoes = OpcoesDaChamada();
                if (opcoes.Count == 0) { yield return null; continue; }
                if (passo == 0) yield return Foto(prefixo + "_chamada");
                Button escolhida = null;
                foreach (var alvo in escolhas)
                {
                    foreach (var b in opcoes) if (Rotulo(b).IndexOf(alvo, StringComparison.OrdinalIgnoreCase) >= 0) { escolhida = b; break; }
                    if (escolhida != null) break;
                }
                if (escolhida == null) escolhida = opcoes[opcoes.Count - 1];
                Escrever("chamada: " + Rotulo(escolhida));
                escolhida.onClick.Invoke();
                passo++;
                yield return Esperar(0.4f);
            }
            yield return Esperar(2f);
            Escrever("chamada encerrada · chamadaFeita=" + e.chamadaFeita + " denunciado=" + e.denunciado);
        }

        EstadoChamado Chamado(string id)
        {
            foreach (var c in e.chamados) if (c.def.id == id) return c;
            return null;
        }

        string TextoNoMonitorDaIA()
        {
            var campo = typeof(PCdaIA).GetField("textoCodigo", Privado);
            var t = campo != null ? campo.GetValue(e.pcIA) as Text : null;
            return t != null ? t.text : "";
        }

        IEnumerator ResolverComIA(string id, bool tirarVazamento, string prefixo)
        {
            var c = Chamado(id);
            if (c == null || c.status != "Aberto") { Escrever("(pulei " + id + ": " + (c == null ? "não existe" : c.status) + ")"); yield break; }
            yield return AbrirPC();
            yield return Esperar(1.5f);
            yield return Clicar("Pedir ajuda com um chamado");
            yield return Clicar(id);
            yield return Esperar(3.5f);
            yield return Foto(prefixo != null ? prefixo + "_ia_resposta" : null);
            string resposta = TextoNoMonitorDaIA();
            bool bugada = c.def.solucaoIABugada != null && resposta == c.def.solucaoIABugada;
            Escrever("IA respondeu " + id + (bugada ? " (versão com ERRO)" : ""));
            yield return CopiarParaONotebook(c, bugada, tirarVazamento, prefixo);
            if (c.codigoTestado == null && bugada)
            {
                Escrever("a resposta da IA falhou; pedindo de novo");
                yield return AbrirPC();
                yield return Clicar("Pedir ajuda com um chamado");
                yield return Clicar(id);
                yield return Esperar(3f);
                yield return CopiarParaONotebook(c, false, tirarVazamento, null);
            }
            if (e.fimDeJogo || e.IAConectada || (e.telaTexto != null && e.telaTexto.Aberta))
            {
                Escrever("(segundo vazamento: a IA escapou na verificação; nada a enviar)");
                yield break;
            }
            yield return Enviar(c);
        }

        IEnumerator CopiarParaONotebook(EstadoChamado c, bool bugada, bool tirarVazamento, string prefixo)
        {
            yield return AbrirNotebook();
            yield return Clicar("Chamados");
            if (c.def.puzzle != null)
            {
                var p = c.def.puzzle;
                var escolhas = (int[])(bugada && p.solucaoBugada != null ? p.solucaoBugada : p.solucao).Clone();
                if (tirarVazamento && p.linhaVazamento >= 0) { escolhas[p.linhaVazamento] = 0; Escrever("(jogador atento: não copiou a linha que vaza)"); }
                c.codigo = DefinicaoPuzzle.Gravar(escolhas);
                yield return Clicar(c.def.id);
                yield return Clicar("Verificar");
            }
            else
            {
                yield return Clicar(c.def.id);
                var campo = typeof(NotebookTrabalho).GetField("campoCodigo", Privado).GetValue(e.notebook) as InputField;
                campo.text = bugada ? c.def.solucaoIABugada : c.def.solucaoIA;
                yield return Clicar("Compilar e testar");
            }
            yield return Esperar(1.5f);
            yield return Foto(prefixo != null ? prefixo + "_verificado" : null);
            Escrever(c.def.id + " verificado: " + (c.codigoTestado != null ? "passou" : "NÃO passou"));
        }

        IEnumerator Enviar(EstadoChamado c)
        {
            if (c.codigoTestado == null) yield break;
            yield return Clicar("Enviar para revisão");
            Verificar(c.status == "Aprovado", c.def.id + " aprovado");
        }

        IEnumerator ResolverSozinho(string id, bool primeiroErrado, string prefixo)
        {
            var c = Chamado(id);
            if (c == null || c.status != "Aberto") yield break;
            yield return AbrirNotebook();
            yield return Clicar("Chamados");
            yield return Clicar(id);
            if (c.def.puzzle != null)
            {
                var p = c.def.puzzle;
                if (primeiroErrado)
                {
                    c.codigo = DefinicaoPuzzle.Gravar(p.solucaoBugada ?? new int[p.linhas.Length]);
                    yield return Clicar(id);
                    yield return Clicar("Verificar");
                    yield return Esperar(1.2f);
                    yield return Foto(prefixo != null ? prefixo + "_tentativa_errada" : null);
                    Verificar(c.codigoTestado == null, id + ": tentativa errada não passa");
                }
                var certa = (int[])p.solucao.Clone();
                if (p.linhaVazamento >= 0) certa[p.linhaVazamento] = 0;
                c.codigo = DefinicaoPuzzle.Gravar(certa);
                yield return Clicar(id);
                // um clique de verdade nas setas (> e <) para testar a interface
                yield return SetasDaMesmaLinha();
                yield return Clicar("Verificar");
                yield return Esperar(1.2f);
                yield return Foto(prefixo != null ? prefixo + "_resolvido" : null);
            }
            else
            {
                var campo = typeof(NotebookTrabalho).GetField("campoCodigo", Privado).GetValue(e.notebook) as InputField;
                campo.text = c.def.solucaoIA;
                yield return Clicar("Compilar e testar");
                yield return Esperar(1.2f);
            }
            yield return Enviar(c);
        }

        IEnumerator EscreverNoChat(string prefixo, string texto)
        {
            yield return AbrirNotebook();
            yield return Clicar("Chat da equipe");
            var campo = typeof(NotebookTrabalho).GetField("campoChat", Privado).GetValue(e.notebook) as InputField;
            campo.text = texto;
            typeof(NotebookTrabalho).GetMethod("EnviarChat", Privado).Invoke(e.notebook, null);
            Escrever("chat: " + texto);
            yield return Esperar(0.5f);
        }

        IEnumerator ConversarComIA(string prefixo, params string[] falas)
        {
            yield return AbrirPC();
            var campo = typeof(PCdaIA).GetField("campo", Privado).GetValue(e.pcIA) as InputField;
            var falar = typeof(PCdaIA).GetMethod("Falar", Privado);
            foreach (var f in falas)
            {
                campo.text = f;
                falar.Invoke(e.pcIA, null);
                Escrever("para a IA: " + f);
                yield return Esperar(3.5f);
            }
            yield return Foto(prefixo + "_conversa_ia");
            Sair();
        }

        IEnumerator PedidoDaIA(string foto, string resposta)
        {
            Sair();
            yield return Esperar(0.4f);
            yield return AbrirPC();
            yield return Esperar(5f);
            yield return Foto(foto);
            yield return Clicar(resposta);
            yield return Esperar(2f);
            Sair();
        }

        IEnumerator OlharImpressora(string prefixo)
        {
            Sair();
            var ponto = new GameObject("Teste_Vista_Impressora").transform;
            ponto.SetPositionAndRotation(e.impressora.transform.position + new Vector3(0.9f, 0.55f, 0.6f), Quaternion.identity);
            ponto.LookAt(e.impressora.transform.position + Vector3.up * 0.2f);
            var vista = ponto.gameObject.AddComponent<Interagivel>();
            e.jogador.Focar(vista, ponto, false);
            yield return Esperar(1.5f);
            yield return Foto(prefixo + "_impressora");
            Sair();
            Destroy(ponto.gameObject, 2f);
        }

        IEnumerator TourDaCasa()
        {
            var tipos = new[] { TipoObjetoCasa.Calendario, TipoObjetoCasa.Cafeteira, TipoObjetoCasa.Geladeira, TipoObjetoCasa.Espelho,
                TipoObjetoCasa.Pia, TipoObjetoCasa.Chuveiro, TipoObjetoCasa.Janela, TipoObjetoCasa.Roteador, TipoObjetoCasa.Remedios };
            var todos = FindObjectsByType<ObjetoDaCasa>();
            foreach (var t in tipos)
            {
                ObjetoDaCasa obj = null;
                foreach (var o in todos) if (o.tipo == t) { obj = o; break; }
                if (obj == null) { Escrever("!! objeto da casa não encontrado: " + t); erros++; continue; }
                obj.Interagir(e.jogador);
                yield return Esperar(0.6f);
                Escrever("casa: " + t + " -> " + (e.PensamentoAtual ?? "-"));
                if (t == TipoObjetoCasa.Calendario || t == TipoObjetoCasa.Espelho) yield return Foto("03_casa_" + t.ToString().ToLowerInvariant());
                Sair();
                yield return Esperar(0.4f);
            }
            yield return TourDoPredio();
            Estado("depois do tour da casa");
        }

        /// <summary>Abre a porta do apartamento, olha o corredor do 22º andar (elevador, escada, vizinho) e fecha.</summary>
        IEnumerator TourDoPredio()
        {
            var porta = FindAnyObjectByType<PortaDoApartamento>();
            if (porta == null) { Escrever("!! porta do apartamento não encontrada"); erros++; yield break; }
            porta.Interagir(e.jogador);
            yield return Esperar(0.8f);
            Verificar(porta.aberta, "porta do apartamento abriu");
            Escrever("prédio: porta -> " + (e.PensamentoAtual ?? "-"));
            var coisas = FindObjectsByType<ObjetoDoPredio>();
            Verificar(coisas.Length >= 3, "corredor tem elevador, escada e vizinho (" + coisas.Length + ")");
            foreach (var o in coisas)
            {
                o.Interagir(e.jogador);
                yield return Esperar(0.5f);
                Escrever("prédio: " + o.nome + " -> " + (e.PensamentoAtual ?? "-"));
            }
            porta.Interagir(e.jogador);
            yield return Esperar(0.6f);
        }

        IEnumerator TomarRemedio()
        {
            foreach (var o in FindObjectsByType<ObjetoDaCasa>())
                if (o.tipo == TipoObjetoCasa.Remedios) { o.Interagir(e.jogador); break; }
            yield return Esperar(0.5f);
            Sair();
        }

        IEnumerator TourNavegador(string prefixo)
        {
            yield return AbrirNotebook();
            yield return Clicar("PomboMail");
            yield return Esperar(0.6f);
            yield return Foto(prefixo + "_email");
            yield return Clicar("Kez(i)avana");
            string[] sites = { "Portal Agora", "desligados.net", "NEON DUELO", "DogHub", "LigadIn" };
            for (int i = 0; i < sites.Length; i++)
            {
                yield return Clicar(sites[i]);
                yield return Esperar(0.6f);
                yield return Foto(prefixo + "_site_" + i);
            }
            yield return Clicar("Pedido Já");
            yield return Esperar(0.6f);
            yield return Foto(prefixo + "_celular");
            yield return Clicar("Pedir a marmita");
            Verificar(e.comidaACaminho, "delivery pedido");
            yield return Clicar("Guardar o celular");
            yield return Clicar("Concord");
            Sair();
        }

        IEnumerator JogarVideogame(string prefixo, int vitorias)
        {
            Sair();
            yield return Esperar(0.4f);
            e.videogame.Interagir(e.jogador);
            yield return Esperar(1.2f);
            yield return Foto(prefixo + "_titulo");
            typeof(Videogame).GetMethod("ComecarPartida", Privado).Invoke(e.videogame, null);
            yield return Esperar(2.5f);
            yield return Foto(prefixo + "_partida");
            int antes = e.vitoriasVideogame;
            for (int i = 0; i < vitorias; i++)
            {
                e.videogame.SimularPartida(true);
                yield return Esperar(0.5f);
            }
            Verificar(e.vitoriasVideogame == antes + vitorias, "vitórias contadas no videogame (" + e.vitoriasVideogame + ")");
            Sair();
            yield return Esperar(0.5f);
        }

        IEnumerator Dormir(string prefixo)
        {
            Sair();
            if (e.minutos < 20 * 60) e.minutos = 20 * 60;
            ObjetoDaCasa cama = null;
            foreach (var o in FindObjectsByType<ObjetoDaCasa>()) if (o.tipo == TipoObjetoCasa.Cama) cama = o;
            int dia = e.dia;
            cama.Interagir(e.jogador);
            yield return Esperar(2.5f);
            if (e.telaTexto.Aberta) yield return Foto(prefixo != null ? prefixo + "_interludio" : null);
            Estado("dormiu (dia " + dia + ")");
            if (!e.fimDeJogo) yield return PularTexto();
            yield return Esperar(1f);
        }

        IEnumerator Climax(string prefixo, string escolha)
        {
            if (!e.pcIA.TerminalAberto)
            {
                if (!(e.jogador.Focado is MesaTrabalho)) { Sair(); yield return Esperar(0.4f); }
                e.pcIA.Interagir(e.jogador);
            }
            escopo = e.pcIA.RaizUI;
            yield return Esperar(9f);
            yield return Foto(prefixo + "_terminal");
            yield return Clicar(escolha);
            yield return Esperar(escolha.StartsWith("Não") ? 2f : 9f);
        }

        IEnumerator Final(string prefixo)
        {
            float limite = Time.realtimeSinceStartup + 25f;
            while (!e.telaTexto.Aberta && Time.realtimeSinceStartup < limite) yield return null;
            yield return Esperar(2f);
            yield return Foto(prefixo + "_epilogo");
            yield return PularTexto();
            yield return Esperar(1f);
            yield return Foto(prefixo + "_tela_final");
            Escrever("FINAL: " + e.telaTexto.TituloAtual);
            Estado("final");
        }
    }
}
