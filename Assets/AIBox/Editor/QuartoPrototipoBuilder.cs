using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIBox.Ferramentas
{
    /// <summary>
    /// Gera a cena "Quarto_Prototipo" em blocos simples (greybox): quarto, corredor, cozinha e banheiro, já com o jogo ligado.
    /// Menu: AI-Box > Gerar quarto protótipo. Pode rodar de novo: recria a cena do zero.
    /// Unidades em metros. Piso em y = 0. Quarto de 5 x 4 m, pé-direito 2,6 m.
    /// Norte = +Z (mesa de trabalho), Leste = +X (janela), Sul = -Z (porta, TV, impressora), Oeste = -X (cama).
    /// </summary>
    public static class QuartoPrototipoBuilder
    {
        const string PastaRaiz = "Assets/AIBox";
        const string PastaMateriais = PastaRaiz + "/Materiais";
        const string PastaTexturas = PastaRaiz + "/Texturas";
        const string PastaSuperficies = PastaTexturas + "/Superficies"; // fotos CC0 (Poly Haven) reduzidas, uma por material
        const string CaminhoCena = "Assets/Scenes/Quarto_Prototipo.unity";

        // Propriedades calculadas (sem campo estático), para não gerar o aviso UAL0013 do Unity 6.7.
        static Shader shaderLit => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        static Shader shaderUnlit => Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");

        [MenuItem("AI-Box/Gerar quarto protótipo")]
        public static void Gerar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            GarantirPasta("Assets", "Scenes");
            GarantirPasta("Assets", "AIBox");
            GarantirPasta(PastaRaiz, "Materiais");

            var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materiais ----------
            var mParede = Mat("Parede", new Color(0.62f, 0.60f, 0.55f));
            var mPiso = Mat("Piso_Madeira", new Color(0.36f, 0.26f, 0.19f), 0.35f);
            var mTeto = Mat("Teto", new Color(0.70f, 0.69f, 0.66f));
            var mRodape = Mat("Rodape", new Color(0.30f, 0.27f, 0.24f));
            var mMoldura = Mat("Moldura_Branca", new Color(0.85f, 0.84f, 0.80f));
            var mMadeira = Mat("Madeira_Escura", new Color(0.28f, 0.19f, 0.13f), 0.3f);
            var mMadeiraClara = Mat("Madeira_Clara", new Color(0.52f, 0.39f, 0.27f), 0.3f);
            var mPorta = Mat("Porta", new Color(0.40f, 0.27f, 0.17f), 0.3f);
            var mMetal = Mat("Metal_Escuro", new Color(0.12f, 0.12f, 0.13f), 0.5f);
            var mBege = Mat("Plastico_Bege", new Color(0.78f, 0.74f, 0.64f), 0.25f);
            var mBegeEscuro = Mat("Plastico_Bege_Escuro", new Color(0.58f, 0.54f, 0.46f), 0.2f);
            var mPreto = Mat("Plastico_Preto", new Color(0.06f, 0.06f, 0.07f), 0.4f);
            var mCinzaNote = Mat("Notebook_Cinza", new Color(0.32f, 0.33f, 0.36f), 0.5f);
            var mColchao = Mat("Colchao", new Color(0.85f, 0.83f, 0.78f));
            var mCoberta = Mat("Coberta", new Color(0.24f, 0.33f, 0.45f));
            var mTravesseiro = Mat("Travesseiro", new Color(0.90f, 0.88f, 0.84f));
            var mTapete = Mat("Tapete", new Color(0.42f, 0.20f, 0.18f));
            var mPuff = Mat("Puff", new Color(0.30f, 0.36f, 0.28f));
            var mFilamento = Mat("Filamento_Laranja", new Color(0.90f, 0.45f, 0.12f), 0.4f);
            var mCaneca = Mat("Caneca", new Color(0.80f, 0.78f, 0.72f), 0.6f);
            var mConcreto1 = Mat("Concreto_1", new Color(0.46f, 0.46f, 0.47f));
            var mConcreto2 = Mat("Concreto_2", new Color(0.36f, 0.37f, 0.39f));
            var mConcreto3 = Mat("Concreto_3", new Color(0.55f, 0.53f, 0.50f));
            var mChao = Mat("Chao_Rua", new Color(0.22f, 0.22f, 0.23f));
            // Coisas que "brilham" usam Unlit (cor cheia, ignora a luz). A emissão do Lit não apareceu nos testes;
            // quando entrar o bloom no passe visual, voltamos a usar emissão de verdade.
            var mLedVermelho = MatBrilho("LED_Vermelho", new Color(1f, 0.2f, 0.12f));
            var mLedVerde = MatBrilho("LED_Verde", new Color(0.35f, 1f, 0.45f));
            var mLampada = Mat("Lampada", new Color(0.92f, 0.9f, 0.85f), 0.6f); // plafon apagado
            var mAzulejo = Mat("Azulejo", new Color(0.72f, 0.74f, 0.72f), 0.5f);
            var mPisoCeramica = Mat("Piso_Ceramica", new Color(0.48f, 0.45f, 0.40f), 0.35f);
            var mBranco = Mat("Plastico_Branco", new Color(0.86f, 0.85f, 0.82f), 0.45f);
            var mInox = Mat("Inox", new Color(0.55f, 0.56f, 0.58f), 0.65f);
            var mEspelho = Mat("Espelho", new Color(0.62f, 0.68f, 0.74f), 0.95f);
            var mPapel = Mat("Papel", new Color(0.88f, 0.85f, 0.78f));
            var mLedWebcam = MatBrilho("LED_Webcam", new Color(1f, 0.15f, 0.1f));
            var mIris = MatBrilho("Iris_Impressa", new Color(0.55f, 0.9f, 0.84f));

            var mTelaIA = MatTela("Tela_IA", PastaTexturas + "/tela_ia_terminal.png", new Color(0.05f, 0.08f, 0.07f));
            var mTelaNote = MatTela("Tela_Notebook", PastaTexturas + "/tela_notebook.png", new Color(0.12f, 0.15f, 0.22f));
            var mTelaTV = MatTela("Tela_TV", PastaTexturas + "/tela_tv.png", new Color(0.1f, 0.15f, 0.25f));

            // ---------- Estrutura do quarto ----------
            var quarto = Grupo("Quarto");
            // Paredes, piso e teto grossos e sobrepostos: peças finas deixam a sombra do sol "vazar" nas quinas.
            Caixa("Piso", quarto, new Vector3(0f, -0.15f, 0f), new Vector3(5.6f, 0.3f, 4.6f), mPiso);
            Caixa("Teto", quarto, new Vector3(0f, 2.75f, 0f), new Vector3(5.6f, 0.3f, 4.6f), mTeto);
            Caixa("Parede_Oeste", quarto, new Vector3(-2.65f, 1.3f, 0f), new Vector3(0.3f, 3.0f, 4.6f), mParede);
            Caixa("Parede_Norte", quarto, new Vector3(0f, 1.3f, 2.15f), new Vector3(5.6f, 3.0f, 0.3f), mParede);

            // Parede sul com vão de porta (x -0.85 a 0.05, altura 2.05)
            Caixa("Parede_Sul_Esq", quarto, new Vector3(-1.775f, 1.3f, -2.15f), new Vector3(1.85f, 3.0f, 0.3f), mParede);
            Caixa("Parede_Sul_Dir", quarto, new Vector3(1.425f, 1.3f, -2.15f), new Vector3(2.75f, 3.0f, 0.3f), mParede);
            Caixa("Parede_Sul_Topo", quarto, new Vector3(-0.4f, 2.45f, -2.15f), new Vector3(0.9f, 0.8f, 0.3f), mParede);
            // Porta do quarto: dobradiça no lado leste do vão; abre para dentro do quarto.
            var dobradicaPorta = Grupo("Porta_Quarto", quarto);
            dobradicaPorta.localPosition = new Vector3(0.04f, 0f, -2.02f);
            var porta = Caixa("Folha", dobradicaPorta, new Vector3(-0.44f, 1.025f, 0f), new Vector3(0.88f, 2.05f, 0.05f), mPorta);
            Caixa("Macaneta", porta.transform, new Vector3(-0.38f, 0f, 0.8f), new Vector3(0.06f, 0.02f, 1.5f), mMetal);
            Caixa("Macaneta_Fora", porta.transform, new Vector3(-0.38f, 0f, -0.8f), new Vector3(0.06f, 0.02f, 1.5f), mMetal);
            var portaQuarto = dobradicaPorta.gameObject.AddComponent<PortaInterativa>();
            portaQuarto.nome = "Porta do quarto";
            portaQuarto.dobradica = dobradicaPorta;
            portaQuarto.anguloAberta = 90f;
            portaQuarto.aberta = true;
            Caixa("Batente_Esq", quarto, new Vector3(-0.87f, 1.05f, -1.99f), new Vector3(0.05f, 2.1f, 0.04f), mMoldura);
            Caixa("Batente_Dir", quarto, new Vector3(0.07f, 1.05f, -1.99f), new Vector3(0.05f, 2.1f, 0.04f), mMoldura);
            Caixa("Batente_Topo", quarto, new Vector3(-0.4f, 2.08f, -1.99f), new Vector3(0.99f, 0.05f, 0.04f), mMoldura);

            // Parede leste com janela (z 0.2 a 1.4, altura 0.9 a 2.0)
            Caixa("Parede_Leste_Baixo", quarto, new Vector3(2.65f, 0.3f, 0f), new Vector3(0.3f, 1.2f, 4.6f), mParede);
            Caixa("Parede_Leste_Cima", quarto, new Vector3(2.65f, 2.45f, 0f), new Vector3(0.3f, 0.9f, 4.6f), mParede);
            Caixa("Parede_Leste_Sul", quarto, new Vector3(2.65f, 1.45f, -1.2f), new Vector3(0.3f, 1.1f, 2.8f), mParede);
            Caixa("Parede_Leste_Norte", quarto, new Vector3(2.65f, 1.45f, 1.8f), new Vector3(0.3f, 1.1f, 0.8f), mParede);
            var janela = Grupo("Janela", quarto);
            Caixa("Peitoril", janela, new Vector3(2.5f, 0.91f, 0.8f), new Vector3(0.36f, 0.04f, 1.3f), mMoldura);
            Caixa("Montante", janela, new Vector3(2.55f, 1.45f, 0.8f), new Vector3(0.06f, 1.1f, 0.04f), mMoldura);
            Caixa("Travessa", janela, new Vector3(2.55f, 1.45f, 0.8f), new Vector3(0.06f, 0.04f, 1.2f), mMoldura);
            Caixa("Moldura_Sul", janela, new Vector3(2.52f, 1.45f, 0.2f), new Vector3(0.08f, 1.1f, 0.04f), mMoldura);
            Caixa("Moldura_Norte", janela, new Vector3(2.52f, 1.45f, 1.4f), new Vector3(0.08f, 1.1f, 0.04f), mMoldura);
            Caixa("Moldura_Topo", janela, new Vector3(2.52f, 2.0f, 0.8f), new Vector3(0.08f, 0.04f, 1.24f), mMoldura);
            var miraJanela = new GameObject("Mira_Janela");
            miraJanela.transform.SetParent(janela, false);
            miraJanela.transform.localPosition = new Vector3(2.55f, 1.45f, 0.8f);
            var gatilho = miraJanela.AddComponent<BoxCollider>();
            gatilho.size = new Vector3(0.1f, 1.1f, 1.2f);
            gatilho.isTrigger = true;
            var objJanela = ObjetoCasa(miraJanela, TipoObjetoCasa.Janela, "Janela (22º andar: a cidade lá embaixo)");
            // Maço e cinzeiro no peitoril: ele fuma na janela.
            var maco = Caixa("Maco_Cigarro", janela, new Vector3(2.42f, 0.965f, 0.36f), new Vector3(0.055f, 0.085f, 0.022f), mBranco);
            maco.transform.localEulerAngles = new Vector3(0f, 25f, 0f);
            Caixa("Faixa_Maco", maco.transform, new Vector3(0f, 0.3f, 0f), new Vector3(1.04f, 0.4f, 1.04f), Mat("Maco_Vermelho", new Color(0.55f, 0.08f, 0.06f), 0.3f));
            Cilindro("Cinzeiro", janela, new Vector3(2.42f, 0.94f, 0.52f), 0.05f, 0.012f, mMetal);
            Caixa("Bituca", janela, new Vector3(2.43f, 0.95f, 0.53f), new Vector3(0.035f, 0.008f, 0.008f), mCaneca);
            var objCigarro = ObjetoCasa(maco, TipoObjetoCasa.Cigarro, "Maço de cigarro");

            // Rodapés
            Caixa("Rodape_Norte", quarto, new Vector3(0f, 0.04f, 1.995f), new Vector3(5f, 0.08f, 0.02f), mRodape);
            Caixa("Rodape_Oeste", quarto, new Vector3(-2.495f, 0.04f, 0f), new Vector3(0.02f, 0.08f, 4f), mRodape);
            Caixa("Rodape_Leste", quarto, new Vector3(2.495f, 0.04f, 0f), new Vector3(0.02f, 0.08f, 4f), mRodape);

            // Luminária de teto (só o objeto; a luz é a da noite)
            Cilindro("Plafon", quarto, new Vector3(0f, 2.58f, 0.2f), 0.18f, 0.06f, mLampada);

            // ---------- Mesa de trabalho (parede norte) ----------
            var mesa = Grupo("Mesa_Trabalho");
            MesaSimples(mesa, new Vector3(0.4f, 0f, 1.62f), new Vector2(1.6f, 0.7f), 0.76f, mMadeiraClara, mMetal);

            // Notebook (na rede)
            var notebook = Grupo("Notebook", mesa);
            // Encostado no CRT dela e virado para a cadeira: sentado, dá para ler as duas telas ao mesmo tempo.
            notebook.localPosition = new Vector3(0.31f, 0.76f, 1.4f);
            notebook.localEulerAngles = new Vector3(0f, -18f, 0f);
            notebook.localScale = Vector3.one * 1.2f; // um notebook de 17": a tela é o que mais se lê no jogo
            Caixa("Base", notebook, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.02f, 0.24f), mCinzaNote);
            Caixa("Teclado", notebook, new Vector3(0f, 0.021f, 0.02f), new Vector3(0.29f, 0.003f, 0.11f), mPreto);
            var dobradica = Grupo("Dobradica", notebook);
            dobradica.localPosition = new Vector3(0f, 0.02f, 0.12f);
            dobradica.localEulerAngles = new Vector3(12f, 0f, 0f); // tampa inclinada para trás
            Caixa("Tampa", dobradica, new Vector3(0f, 0.115f, 0.006f), new Vector3(0.34f, 0.23f, 0.012f), mCinzaNote);
            var telaNotebook = Tela("Tela", dobradica, new Vector3(0f, 0.117f, -0.0005f), new Vector2(0.31f, 0.185f), mTelaNote); // mesma proporção do app (1040x620)
            var notebookInterativo = notebook.gameObject.AddComponent<NotebookTrabalho>();
            notebookInterativo.nome = "Notebook do trabalho (conectado à internet)";
            // (sem mesa) a câmera chega de frente para a tela
            notebookInterativo.pontoVista = PontoVista("Vista_Notebook", notebook,
                telaNotebook.transform.position - telaNotebook.transform.forward * 0.35f + Vector3.up * 0.05f, telaNotebook.transform.position);

            // Roteador (deixa claro qual lado tem rede)
            var roteador = Caixa("Roteador", mesa, new Vector3(0.33f, 0.785f, 1.88f), new Vector3(0.2f, 0.05f, 0.13f), mPreto);
            Caixa("Antena_1", roteador.transform, new Vector3(-0.35f, 2.2f, 0.3f), new Vector3(0.06f, 3.6f, 0.12f), mPreto);
            Caixa("Antena_2", roteador.transform, new Vector3(0.35f, 2.2f, 0.3f), new Vector3(0.06f, 3.6f, 0.12f), mPreto);
            var ledsRoteador = new Renderer[4];
            for (int i = 0; i < 4; i++)
                ledsRoteador[i] = Caixa("LED_" + i, roteador.transform, new Vector3(-0.3f + i * 0.2f, 0f, -0.51f), new Vector3(0.06f, 0.2f, 0.02f), mLedVerde).GetComponent<Renderer>();
            var objRoteador = ObjetoCasa(roteador, TipoObjetoCasa.Roteador, "Roteador (internet)");

            // PC da IA (desconectado): monitor CRT, teclado e mouse separados, gabinete
            var pcIA = Grupo("PC_da_IA", mesa);
            var monitor = Grupo("Monitor_CRT", pcIA);
            monitor.localPosition = new Vector3(0.78f, 0.76f, 1.62f);
            monitor.localEulerAngles = new Vector3(0f, 14f, 0f); // virado para a cadeira
            Caixa("Pe", monitor, new Vector3(0f, 0.015f, 0f), new Vector3(0.24f, 0.03f, 0.2f), mBegeEscuro);
            Caixa("Corpo", monitor, new Vector3(0f, 0.23f, 0f), new Vector3(0.42f, 0.38f, 0.38f), mBege);
            Caixa("Traseira", monitor, new Vector3(0f, 0.22f, 0.25f), new Vector3(0.3f, 0.28f, 0.14f), mBegeEscuro);
            Caixa("Moldura_Tela", monitor, new Vector3(0f, 0.24f, -0.191f), new Vector3(0.37f, 0.3f, 0.004f), mPreto);
            var telaIA = Tela("Tela", monitor, new Vector3(0f, 0.245f, -0.1945f), new Vector2(0.33f, 0.25f), mTelaIA);
            Caixa("LED_Monitor", monitor, new Vector3(0.16f, 0.07f, -0.192f), new Vector3(0.012f, 0.012f, 0.004f), mLedVerde);
            Caixa("Teclado_PC", pcIA, new Vector3(0.78f, 0.773f, 1.33f), new Vector3(0.42f, 0.025f, 0.14f), mBege);
            Caixa("Mouse_PC", pcIA, new Vector3(1.06f, 0.773f, 1.34f), new Vector3(0.06f, 0.025f, 0.1f), mBege);
            var gabinete = Caixa("Gabinete", pcIA, new Vector3(1.0f, 0.22f, 1.68f), new Vector3(0.2f, 0.44f, 0.45f), mBege);
            var ledGabinete = Caixa("LED_Gabinete", gabinete.transform, new Vector3(0.3f, 0.35f, -0.51f), new Vector3(0.1f, 0.025f, 0.02f), mLedVermelho);
            // Webcam velha em cima do monitor (a luz acende quando ela pede e o jogador pluga)
            Caixa("Webcam", pcIA, new Vector3(0.78f, 1.205f, 1.53f), new Vector3(0.07f, 0.05f, 0.05f), mPreto);
            var ledWebcam = Caixa("LED_Webcam", pcIA, new Vector3(0.80f, 1.205f, 1.5035f), new Vector3(0.01f, 0.01f, 0.003f), mLedWebcam);
            var pcComp = pcIA.gameObject.AddComponent<PCdaIA>();
            pcComp.nome = "PC velho (a IA)";
            pcComp.tela = telaIA.GetComponent<Renderer>();
            pcComp.texturaLigada = CarregarTexturaPixel(PastaTexturas + "/tela_ia_terminal.png");
            pcComp.ledGabinete = ledGabinete.GetComponent<Renderer>();
            pcComp.pontoVista = PontoVista("Vista_PC_IA", pcIA, new Vector3(0.78f, 1.17f, 0.98f), new Vector3(0.78f, 1.0f, 1.43f));
            var nomesMascote = new[] { "normal", "feliz", "pidao", "triste", "bugado", "ofendido", "piscando" };
            pcComp.nomesExpressoes = nomesMascote;
            pcComp.expressoes = new Texture2D[nomesMascote.Length];
            for (int i = 0; i < nomesMascote.Length; i++)
                pcComp.expressoes[i] = CarregarSpriteLegivel(PastaTexturas + "/Mascote/" + nomesMascote[i] + ".png");

            // Caneca e luminária de mesa
            Cilindro("Caneca", mesa, new Vector3(0.02f, 0.81f, 1.38f), 0.045f, 0.1f, mCaneca);
            var luminaria = Grupo("Luminaria", mesa);
            luminaria.localPosition = new Vector3(-0.29f, 0.76f, 1.84f);
            // Articulada: base, braço de baixo inclinado para trás, braço de cima descendo para a frente, cúpula apontada para a mesa.
            Cilindro("Base", luminaria, new Vector3(0f, 0.012f, 0f), 0.075f, 0.024f, mPreto);
            Vector3 juntaBase = new Vector3(0f, 0.03f, 0.01f), cotovelo = new Vector3(0f, 0.38f, 0.08f), pontaBraco = new Vector3(0f, 0.36f, -0.17f);
            Barra("Braco_Baixo", luminaria, juntaBase, cotovelo, 0.016f, mMetal);
            Barra("Braco_Cima", luminaria, cotovelo, pontaBraco, 0.014f, mMetal);
            Esfera("Junta_Cotovelo", luminaria, cotovelo, Vector3.one * 0.03f, mPreto);
            Esfera("Junta_Base", luminaria, juntaBase, Vector3.one * 0.03f, mPreto);
            var cupula = Cilindro("Cupula", luminaria, pontaBraco + new Vector3(0f, -0.035f, -0.02f), 0.06f, 0.09f, mPreto);
            cupula.transform.localEulerAngles = new Vector3(-28f, 0f, 0f);
            var lampada = Esfera("Lampada", cupula.transform, new Vector3(0f, -0.9f, 0f), new Vector3(0.6f, 0.4f, 0.6f), mLampada);
            // A luz da luminária nasce dentro da cúpula: cúpula e lâmpada não podem fazer sombra nela.
            cupula.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            lampada.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Rotulo(luminaria.gameObject, "Luminária");

            // Papéis espalhados na mesa e post-its na parede ao lado do CRT
            var mPapel1 = MatFoto("Papel_1", PastaTexturas + "/Posteres/papel_1.png", new Color(0.9f, 0.89f, 0.84f));
            var mPapel2 = MatFoto("Papel_2", PastaTexturas + "/Posteres/papel_2.png", new Color(0.9f, 0.89f, 0.84f));
            var mPostit = MatFoto("Postit", PastaTexturas + "/Posteres/postit.png", new Color(0.91f, 0.84f, 0.42f));
            var papeis = Grupo("Papeis", mesa);
            Papel("Papel_A", papeis, new Vector3(-0.16f, 0.7605f, 1.47f), 12f, mPapel1);
            Papel("Papel_B", papeis, new Vector3(-0.04f, 0.7612f, 1.58f), -21f, mPapel2);
            Papel("Papel_C", papeis, new Vector3(-0.28f, 0.7619f, 1.5f), 4f, mPapel2);
            Papel("Papel_D", papeis, new Vector3(-0.27f, 0.7626f, 1.49f), -7f, mPapel1);
            Rotulo(papeis.gameObject, "Papéis do trabalho");
            Tela("Postit_1", mesa, new Vector3(1.08f, 1.2f, 1.992f), new Vector2(0.075f, 0.075f), mPostit).transform.localEulerAngles = new Vector3(0f, 0f, 6f);
            Tela("Postit_2", mesa, new Vector3(1.17f, 1.13f, 1.992f), new Vector2(0.075f, 0.075f), mPostit).transform.localEulerAngles = new Vector3(0f, 0f, -9f);
            Tela("Postit_3", mesa, new Vector3(1.1f, 1.04f, 1.992f), new Vector2(0.075f, 0.075f), mPostit).transform.localEulerAngles = new Vector3(0f, 0f, 3f);

            // Cadeira
            var cadeira = Grupo("Cadeira");
            cadeira.localPosition = new Vector3(0.4f, 0f, 0.92f);
            cadeira.localEulerAngles = new Vector3(0f, -8f, 0f); // virada para a mesa, entre o notebook e o PC dela
            Cilindro("Base", cadeira, new Vector3(0f, 0.03f, 0f), 0.28f, 0.04f, mMetal);
            Cilindro("Coluna", cadeira, new Vector3(0f, 0.25f, 0f), 0.03f, 0.4f, mMetal);
            Caixa("Assento", cadeira, new Vector3(0f, 0.48f, 0f), new Vector3(0.46f, 0.07f, 0.46f), mPreto);
            Caixa("Encosto", cadeira, new Vector3(0f, 0.8f, -0.22f), new Vector3(0.44f, 0.55f, 0.06f), mPreto);
            var mesaComp = cadeira.gameObject.AddComponent<MesaTrabalho>();
            mesaComp.nome = "Cadeira da mesa de trabalho";
            // Sentado: as duas telas inteiras (notebook à esquerda, CRT à direita). Perto: uma tela enche a visão.
            Transform vidroNote = telaNotebook.transform, vidroIA = telaIA.transform;
            Vector3 meioTelas = (vidroNote.position + vidroIA.position) * 0.5f;
            Vector3 frenteTelas = -(vidroNote.forward + vidroIA.forward).normalized; // de onde o jogador olha
            // O vidro do CRT fica mais à frente que o do notebook: a cabeça puxa um pouco para o lado do notebook.
            Vector3 ladoNote = Vector3.ProjectOnPlane(vidroNote.position - vidroIA.position, Vector3.up).normalized;
            mesaComp.pontoVista = PontoVista("Vista_Mesa", cadeira,
                meioTelas + frenteTelas * 0.52f + Vector3.up * 0.1f + ladoNote * 0.06f, meioTelas);
            mesaComp.vistaNotebook = PontoVista("Vista_Mesa_Notebook", cadeira,
                vidroNote.position - vidroNote.forward * (vidroNote.lossyScale.x * 0.7f) + Vector3.up * 0.015f, vidroNote.position);
            mesaComp.vistaPC = PontoVista("Vista_Mesa_PC", cadeira,
                vidroIA.position - vidroIA.forward * 0.23f + Vector3.up * 0.015f, vidroIA.position);
            mesaComp.notebook = notebookInterativo;
            mesaComp.pcIA = pcComp;
            notebookInterativo.mesa = mesaComp;
            pcComp.mesa = mesaComp;
            // No editor (fora do Play) as telas já mostram o conteúdo, para ver como fica sem rodar o jogo.
            var previa = cadeira.gameObject.AddComponent<PreviaTelas>();
            previa.notebook = notebookInterativo;
            previa.pcIA = pcComp;

            // ---------- Cama (parede oeste) ----------
            var cama = Grupo("Cama");
            Caixa("Estrutura", cama, new Vector3(-1.98f, 0.15f, 0.98f), new Vector3(1.0f, 0.3f, 2.0f), mMadeira);
            Caixa("Cabeceira", cama, new Vector3(-1.98f, 0.45f, 1.97f), new Vector3(1.0f, 0.9f, 0.05f), mMadeira);
            Caixa("Colchao", cama, new Vector3(-1.98f, 0.39f, 0.97f), new Vector3(0.94f, 0.18f, 1.9f), mColchao);
            Caixa("Travesseiro", cama, new Vector3(-1.98f, 0.53f, 1.72f), new Vector3(0.6f, 0.1f, 0.32f), mTravesseiro);
            Caixa("Coberta", cama, new Vector3(-1.98f, 0.49f, 0.62f), new Vector3(0.97f, 0.05f, 1.15f), mCoberta);
            var objCama = ObjetoCasa(cama.gameObject, TipoObjetoCasa.Cama, "Cama");
            var criado = Caixa("Criado_Mudo", cama, new Vector3(-1.22f, 0.25f, 1.78f), new Vector3(0.4f, 0.5f, 0.4f), mMadeira);
            Rotulo(criado, "Criado-mudo");

            // ---------- Mesa da impressora 3D (canto sudoeste) ----------
            var mesaImp = Grupo("Mesa_Impressora3D");
            MesaSimples(mesaImp, new Vector3(-1.95f, 0f, -1.65f), new Vector2(1.0f, 0.6f), 0.76f, mMadeira, mMetal);
            var impressora = Grupo("Impressora3D", mesaImp);
            impressora.localPosition = new Vector3(-2.1f, 0.76f, -1.65f);
            Caixa("Base", impressora, new Vector3(0f, 0.025f, 0f), new Vector3(0.42f, 0.05f, 0.42f), mMetal);
            float[] cantos = { -0.19f, 0.19f };
            foreach (float px in cantos)
            foreach (float pz in cantos)
                Caixa("Coluna", impressora, new Vector3(px, 0.28f, pz), new Vector3(0.03f, 0.46f, 0.03f), mMetal);
            Caixa("Topo_Frente", impressora, new Vector3(0f, 0.51f, -0.19f), new Vector3(0.41f, 0.03f, 0.03f), mMetal);
            Caixa("Topo_Tras", impressora, new Vector3(0f, 0.51f, 0.19f), new Vector3(0.41f, 0.03f, 0.03f), mMetal);
            Caixa("Topo_Esq", impressora, new Vector3(-0.19f, 0.51f, 0f), new Vector3(0.03f, 0.03f, 0.41f), mMetal);
            Caixa("Topo_Dir", impressora, new Vector3(0.19f, 0.51f, 0f), new Vector3(0.03f, 0.03f, 0.41f), mMetal);
            Caixa("Mesa_Aquecida", impressora, new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.01f, 0.3f), mPreto);
            Caixa("Eixo_X", impressora, new Vector3(0f, 0.34f, 0f), new Vector3(0.36f, 0.02f, 0.02f), mMetal);
            var cabecote = Caixa("Cabecote", impressora, new Vector3(0.05f, 0.32f, 0f), new Vector3(0.07f, 0.07f, 0.06f), mBegeEscuro);
            var pecaAntiga = Caixa("Peca_Impressa", impressora, new Vector3(0f, 0.15f, 0f), new Vector3(0.06f, 0.05f, 0.06f), mFilamento);
            var painelImp = Caixa("Painel", impressora, new Vector3(0.12f, 0.04f, -0.215f), new Vector3(0.1f, 0.04f, 0.01f), mLedVerde);
            var impComp = impressora.gameObject.AddComponent<Impressora3D>();
            impComp.nome = "Impressora 3D";
            impComp.cabecote = cabecote.transform;
            var pontoMesa = new GameObject("Ponto_Mesa").transform;
            pontoMesa.SetParent(impressora, false);
            pontoMesa.localPosition = new Vector3(0f, 0.125f, 0f);
            impComp.pontoMesa = pontoMesa;
            impComp.pecaAntiga = pecaAntiga;
            impComp.materialPeca = mBranco;
            impComp.materialIris = mIris;
            impComp.materialPupila = mPreto;
            impComp.painel = painelImp.GetComponent<Renderer>();
            var carretel = Cilindro("Carretel_Filamento", mesaImp, new Vector3(-1.62f, 0.86f, -1.65f), 0.1f, 0.06f, mFilamento);
            carretel.transform.localEulerAngles = new Vector3(0f, 0f, 90f);
            Rotulo(carretel, "Filamento");

            // ---------- Canto da TV e videogame (canto sudeste) ----------
            var cantoTV = Grupo("Canto_TV");
            var rack = Caixa("Rack", cantoTV, new Vector3(1.35f, 0.225f, -1.78f), new Vector3(1.2f, 0.45f, 0.4f), mMadeira);
            Rotulo(rack, "Rack");
            var tv = Grupo("TV_CRT", cantoTV);
            tv.localPosition = new Vector3(1.25f, 0.45f, -1.76f);
            Caixa("Corpo", tv, new Vector3(0f, 0.24f, 0f), new Vector3(0.6f, 0.48f, 0.42f), mPreto);
            Caixa("Traseira", tv, new Vector3(0f, 0.23f, -0.16f), new Vector3(0.44f, 0.36f, 0.12f), mPreto);
            var telaTV = Tela("Tela", tv, new Vector3(0f, 0.26f, 0.2105f), new Vector2(0.46f, 0.34f), mTelaTV, 180f);
            var tvInterativa = tv.gameObject.AddComponent<TelevisaoInterativa>();
            tvInterativa.nome = "TV";
            tvInterativa.tela = telaTV.GetComponent<Renderer>();
            // como se estivesse sentado no puff
            tvInterativa.pontoVista = PontoVista("Vista_TV", tv, new Vector3(1.25f, 0.98f, -0.72f), new Vector3(1.25f, 0.71f, -1.55f));
            tvInterativa.canais = new Texture[]
            {
                CarregarTexturaPixel(PastaTexturas + "/tela_tv.png"),
                CarregarTexturaPixel(PastaTexturas + "/tela_tv_aviso.png"),
                null, // chuvisco
            };
            tvInterativa.nomesCanais = new[] { "JORNAL 24H", "REDE PÚBLICA", "" };
            tvInterativa.jornalPorDia = new Texture[]
            {
                CarregarTexturaPixel(PastaTexturas + "/Jornal/jornal_dia1.png"),
                CarregarTexturaPixel(PastaTexturas + "/Jornal/jornal_dia2.png"),
                CarregarTexturaPixel(PastaTexturas + "/Jornal/jornal_dia3.png"),
            };
            var videogame = Grupo("Videogame", cantoTV);
            videogame.localPosition = new Vector3(1.75f, 0.45f, -1.72f);
            Caixa("Console", videogame, new Vector3(0f, 0.035f, 0f), new Vector3(0.3f, 0.07f, 0.22f), mBegeEscuro);
            Caixa("LED", videogame, new Vector3(0.11f, 0.04f, 0.111f), new Vector3(0.015f, 0.01f, 0.004f), mLedVermelho);
            Caixa("Controle_1", videogame, new Vector3(-0.05f, 0.015f, 0.17f), new Vector3(0.14f, 0.03f, 0.08f), mPreto);
            var videogameComp = videogame.gameObject.AddComponent<Videogame>();
            videogameComp.nome = "Videogame";
            videogameComp.tv = tvInterativa;
            Caixa("Tapete", cantoTV, new Vector3(1.35f, 0.005f, -0.75f), new Vector3(1.6f, 0.01f, 1.2f), mTapete);
            var puff = Esfera("Puff", cantoTV, new Vector3(1.35f, 0.2f, -0.45f), new Vector3(0.75f, 0.42f, 0.75f), mPuff);
            Rotulo(puff, "Puff");
            var controle2 = Caixa("Controle_2", cantoTV, new Vector3(1.0f, 0.025f, -0.7f), new Vector3(0.14f, 0.03f, 0.08f), mPreto);
            controle2.transform.localEulerAngles = new Vector3(0f, 25f, 0f);
            var controleComp = controle2.AddComponent<Videogame>();
            controleComp.nome = "Controle do videogame";
            controleComp.redirecionarPara = videogameComp;

            // ---------- Cidade lá fora (selva de pedra) ----------
            var cidade = Grupo("Cidade");
            // O apartamento é a cobertura de um prédio de 22 andares: piso do quarto = y 0, rua = y -70.
            // Os prédios da frente ficam abaixo da janela (vê-se o telhado deles); os do fundo sobem e fecham o horizonte.
            const float rua = -70f;
            Caixa("Chao_Rua", cidade, new Vector3(45f, rua, 0f), new Vector3(170f, 0.1f, 210f), mChao);
            var aleatorio = new System.Random(7);
            Material[] concretos = { mConcreto1, mConcreto2, mConcreto3 };
            var janelasTodas = new List<Vector3>();  // vidro escuro (sempre visível; dá cara de prédio de dia)
            var janelasAcesas = new List<Vector3>(); // só à noite, um pouco à frente do vidro
            for (int linha = 0; linha < 6; linha++)
            for (int coluna = 0; coluna < 12; coluna++)
            {
                float x = 16f + linha * 11f + (float)aleatorio.NextDouble() * 4f;
                float z = -60f + coluna * 11f + (float)aleatorio.NextDouble() * 4f;
                float altura = 28f + (float)aleatorio.NextDouble() * (30f + linha * 17f);
                float largura = 6f + (float)aleatorio.NextDouble() * 3f;
                var predio = Caixa("Predio", cidade, new Vector3(x, rua + altura * 0.5f, z),
                    new Vector3(largura, altura, largura), concretos[aleatorio.Next(concretos.Length)]);
                Object.DestroyImmediate(predio.GetComponent<Collider>());
                predio.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; // não bloquear o sol
                predio.isStatic = true;

                // Telhado visível lá de cima: caixa d'água e casa de máquinas nos prédios mais baixos que o quarto
                float topo = rua + altura;
                if (topo < -1f)
                {
                    float ox = ((float)aleatorio.NextDouble() - 0.5f) * (largura - 2.5f);
                    float oz = ((float)aleatorio.NextDouble() - 0.5f) * (largura - 2.5f);
                    var caixaDagua = Caixa("Caixa_Dagua", cidade, new Vector3(x + ox, topo + 0.9f, z + oz), new Vector3(2.2f, 1.8f, 2.2f), mConcreto3);
                    Object.DestroyImmediate(caixaDagua.GetComponent<Collider>());
                    var maquinas = Caixa("Casa_Maquinas", cidade, new Vector3(x - ox * 0.5f, topo + 1.2f, z - oz), new Vector3(1.8f, 2.4f, 2.6f), mConcreto2);
                    Object.DestroyImmediate(maquinas.GetComponent<Collider>());
                    caixaDagua.isStatic = maquinas.isStatic = true;
                }

                // Janelas na fachada que olha para o quarto (-X); algumas acendem à noite
                float faceX = x - largura * 0.5f - 0.03f;
                for (float y = rua + 2.5f; y < rua + altura - 1.5f; y += 3f)
                for (float dz = -largura * 0.5f + 1f; dz < largura * 0.5f - 0.8f; dz += 1.6f)
                {
                    janelasTodas.Add(new Vector3(faceX, y, z + dz));
                    if (aleatorio.NextDouble() < 0.3) janelasAcesas.Add(new Vector3(faceX - 0.03f, y, z + dz));
                }
            }
            var mVidroPredio = Mat("Vidro_Predio", new Color(0.16f, 0.19f, 0.23f), 0.8f);
            CriarQuadsVoltadosParaOeste("Janelas_Predios", cidade, janelasTodas, new Vector2(0.9f, 1.1f), mVidroPredio);
            var mJanelaAcesa = MatBrilho("Janela_Acesa_Noite", new Color(1f, 0.74f, 0.38f));
            var luzesCidade = CriarQuadsVoltadosParaOeste("Janelas_Acesas_Noite", cidade, janelasAcesas,
                new Vector2(0.9f, 1.1f), mJanelaAcesa);

            // ---------- O próprio prédio (torre de 22 andares embaixo do apartamento e do corredor) ----------
            var predioProprio = Grupo("Predio_Proprio");
            float alturaTorre = -0.3f - rua;
            Caixa("Torre_Apartamento", predioProprio, new Vector3(0f, rua + alturaTorre * 0.5f, -2.1f), new Vector3(5.6f, alturaTorre, 8.8f), mConcreto1);
            Caixa("Torre_Corredor", predioProprio, new Vector3(6.05f, rua + alturaTorre * 0.5f, -3.375f), new Vector3(6.5f, alturaTorre, 2.25f), mConcreto1);
            // Fachada leste (a das janelas): lajes de cada andar e as janelas dos apartamentos de baixo
            for (int andar = 1; andar <= 22; andar++)
            {
                float yLaje = -andar * 3.05f;
                Caixa("Laje_" + andar, predioProprio, new Vector3(2.85f, yLaje, -2.1f), new Vector3(0.1f, 0.22f, 8.8f), mConcreto3);
                Caixa("Janela_Quarto_" + andar, predioProprio, new Vector3(2.81f, yLaje + 1.5f, 0.8f), new Vector3(0.02f, 1.1f, 1.2f), mVidroPredio);
                Caixa("Janela_Cozinha_" + andar, predioProprio, new Vector3(2.81f, yLaje + 1.5f, -4.9f), new Vector3(0.02f, 1.1f, 1.0f), mVidroPredio);
            }

            // ---------- Resto da casa (ao sul do quarto): corredor, cozinha e banheiro ----------
            var objetosCasa = new List<ObjetoDaCasa> { objJanela, objRoteador, objCama, objCigarro };
            var casa = Grupo("Casa");
            // Área: x -2,5 a 2,5; z -2,3 a -6,2. Banheiro no canto noroeste (x -2,5 a -0,96; z -2,3 a -4,34).
            Caixa("Piso_Casa", casa, new Vector3(0f, -0.15f, -4.35f), new Vector3(5.6f, 0.3f, 4.1f), mPisoCeramica);
            Caixa("Teto_Casa", casa, new Vector3(0f, 2.75f, -4.35f), new Vector3(5.6f, 0.3f, 4.1f), mTeto);
            Caixa("Parede_Oeste_Banheiro", casa, new Vector3(-2.65f, 1.3f, -3.35f), new Vector3(0.3f, 3.0f, 2.1f), mAzulejo);
            Caixa("Parede_Oeste_Cozinha", casa, new Vector3(-2.65f, 1.3f, -5.4f), new Vector3(0.3f, 3.0f, 2.0f), mParede);
            Caixa("Parede_Sul_Casa", casa, new Vector3(0f, 1.3f, -6.35f), new Vector3(5.6f, 3.0f, 0.3f), mParede);
            // Parede leste com a janela da cozinha (z -5,4 a -4,4; altura 0,9 a 2,0)
            // ...e o vão da porta do apartamento (z -2,7 a -3,6; altura 2,05), que dá no corredor do prédio.
            Caixa("Parede_Leste_Casa_Baixo", casa, new Vector3(2.65f, 0.3f, -4.975f), new Vector3(0.3f, 1.2f, 2.75f), mParede);
            Caixa("Parede_Leste_Casa_Cima", casa, new Vector3(2.65f, 2.45f, -4.975f), new Vector3(0.3f, 0.9f, 2.75f), mParede);
            Caixa("Parede_Leste_Casa_Sul", casa, new Vector3(2.65f, 1.45f, -5.875f), new Vector3(0.3f, 1.1f, 0.95f), mParede);
            Caixa("Parede_Leste_Casa_Norte", casa, new Vector3(2.65f, 1.45f, -4.0f), new Vector3(0.3f, 1.1f, 0.8f), mParede);
            Caixa("Parede_Leste_Casa_Pilar", casa, new Vector3(2.65f, 0.875f, -2.5f), new Vector3(0.3f, 2.35f, 0.4f), mParede);
            Caixa("Parede_Leste_Casa_SobrePorta", casa, new Vector3(2.65f, 2.475f, -2.95f), new Vector3(0.3f, 0.85f, 1.3f), mParede);
            var janelaCozinha = Grupo("Janela_Cozinha", casa);
            Caixa("Peitoril", janelaCozinha, new Vector3(2.5f, 0.91f, -4.9f), new Vector3(0.36f, 0.04f, 1.1f), mMoldura);
            Caixa("Montante", janelaCozinha, new Vector3(2.55f, 1.45f, -4.9f), new Vector3(0.06f, 1.1f, 0.04f), mMoldura);
            Caixa("Moldura_Topo", janelaCozinha, new Vector3(2.52f, 2.0f, -4.9f), new Vector3(0.08f, 0.04f, 1.04f), mMoldura);
            var miraJanela2 = new GameObject("Mira_Janela_Cozinha");
            miraJanela2.transform.SetParent(janelaCozinha, false);
            miraJanela2.transform.localPosition = new Vector3(2.55f, 1.45f, -4.9f);
            var gatilho2 = miraJanela2.AddComponent<BoxCollider>();
            gatilho2.size = new Vector3(0.1f, 1.1f, 1.0f);
            gatilho2.isTrigger = true;
            objetosCasa.Add(ObjetoCasa(miraJanela2, TipoObjetoCasa.Janela, "Janela da cozinha"));

            // Divisória do banheiro (x -0,9) com vão de porta (z -3,35 a -2,55)
            Caixa("Divisoria_Norte", casa, new Vector3(-0.9f, 1.3f, -2.425f), new Vector3(0.12f, 3.0f, 0.25f), mParede);
            Caixa("Divisoria_Sul", casa, new Vector3(-0.9f, 1.3f, -3.905f), new Vector3(0.12f, 3.0f, 1.11f), mParede);
            Caixa("Divisoria_Topo", casa, new Vector3(-0.9f, 2.475f, -2.95f), new Vector3(0.12f, 0.85f, 0.8f), mParede);
            Caixa("Parede_Sul_Banheiro", casa, new Vector3(-1.67f, 1.3f, -4.4f), new Vector3(1.66f, 3.0f, 0.12f), mAzulejo);
            Caixa("Batente_Banheiro", casa, new Vector3(-0.83f, 2.07f, -2.95f), new Vector3(0.03f, 0.04f, 0.84f), mMoldura);

            // Banheiro
            var banheiro = Grupo("Banheiro", casa);
            var box = Caixa("Box_Chuveiro", banheiro, new Vector3(-2.1f, 0.03f, -3.9f), new Vector3(0.75f, 0.06f, 0.75f), mBranco);
            Caixa("Chuveiro", banheiro, new Vector3(-2.44f, 2.05f, -3.9f), new Vector3(0.12f, 0.05f, 0.14f), mInox);
            Caixa("Cano", banheiro, new Vector3(-2.48f, 1.6f, -3.9f), new Vector3(0.03f, 0.9f, 0.03f), mInox);
            var miraChuveiro = new GameObject("Mira_Chuveiro");
            miraChuveiro.transform.SetParent(banheiro, false);
            miraChuveiro.transform.localPosition = new Vector3(-2.1f, 1.1f, -3.9f);
            var gatilhoChuveiro = miraChuveiro.AddComponent<BoxCollider>();
            gatilhoChuveiro.size = new Vector3(0.7f, 2.0f, 0.7f);
            gatilhoChuveiro.isTrigger = true;
            objetosCasa.Add(ObjetoCasa(miraChuveiro, TipoObjetoCasa.Chuveiro, "Chuveiro"));
            var pia = Caixa("Pia_Banheiro", banheiro, new Vector3(-1.45f, 0.84f, -4.12f), new Vector3(0.5f, 0.12f, 0.38f), mBranco);
            Caixa("Pe_Pia", banheiro, new Vector3(-1.45f, 0.4f, -4.2f), new Vector3(0.16f, 0.78f, 0.16f), mBranco);
            Caixa("Torneira", banheiro, new Vector3(-1.45f, 0.95f, -4.26f), new Vector3(0.03f, 0.1f, 0.06f), mInox);
            objetosCasa.Add(ObjetoCasa(pia, TipoObjetoCasa.Pia, "Pia do banheiro"));
            var espelho = Caixa("Espelho", banheiro, new Vector3(-1.45f, 1.55f, -4.33f), new Vector3(0.45f, 0.6f, 0.02f), mEspelho);
            objetosCasa.Add(ObjetoCasa(espelho, TipoObjetoCasa.Espelho, "Espelho"));
            var armarinho = Caixa("Armarinho_Remedios", banheiro, new Vector3(-2.0f, 1.5f, -4.27f), new Vector3(0.36f, 0.46f, 0.12f), mBranco);
            Caixa("Cruz", armarinho.transform, new Vector3(0f, 0f, 0.55f), new Vector3(0.3f, 0.08f, 0.1f), mLedVermelho);
            Caixa("Cruz_V", armarinho.transform, new Vector3(0f, 0f, 0.55f), new Vector3(0.08f, 0.24f, 0.1f), mLedVermelho);
            objetosCasa.Add(ObjetoCasa(armarinho, TipoObjetoCasa.Remedios, "Armarinho (remédio da paranoia)"));
            var vaso = Caixa("Vaso", banheiro, new Vector3(-2.2f, 0.2f, -2.75f), new Vector3(0.38f, 0.4f, 0.5f), mBranco);
            Caixa("Caixa_Descarga", banheiro, new Vector3(-2.42f, 0.6f, -2.75f), new Vector3(0.14f, 0.4f, 0.42f), mBranco);
            Rotulo(vaso, "Vaso sanitário");

            // Cozinha
            var cozinha = Grupo("Cozinha", casa);
            Caixa("Balcao", cozinha, new Vector3(-1.05f, 0.44f, -5.9f), new Vector3(2.7f, 0.88f, 0.6f), mMadeira);
            Caixa("Tampo_Balcao", cozinha, new Vector3(-1.05f, 0.9f, -5.9f), new Vector3(2.74f, 0.04f, 0.64f), mInox);
            var piaCozinha = Caixa("Cuba", cozinha, new Vector3(-1.7f, 0.915f, -5.88f), new Vector3(0.5f, 0.02f, 0.38f), mMetal);
            Caixa("Torneira_Cozinha", cozinha, new Vector3(-1.7f, 1.02f, -6.12f), new Vector3(0.03f, 0.2f, 0.03f), mInox);
            Rotulo(piaCozinha, "Pia da cozinha (louça de três dias)");
            var fogao = Caixa("Fogao", cozinha, new Vector3(0.6f, 0.45f, -5.9f), new Vector3(0.6f, 0.9f, 0.6f), mBranco);
            Caixa("Tampo_Fogao", cozinha, new Vector3(0.6f, 0.91f, -5.9f), new Vector3(0.58f, 0.02f, 0.58f), mPreto);
            Rotulo(fogao, "Fogão (o gás acabou faz uma semana)");
            var cafeteira = Caixa("Cafeteira", cozinha, new Vector3(-0.4f, 1.05f, -6.0f), new Vector3(0.2f, 0.26f, 0.2f), mPreto);
            Cilindro("Jarra", cozinha, new Vector3(-0.4f, 0.98f, -5.92f), 0.06f, 0.12f, mInox);
            objetosCasa.Add(ObjetoCasa(cafeteira, TipoObjetoCasa.Cafeteira, "Cafeteira"));
            Cilindro("Caneca_Cozinha", cozinha, new Vector3(-0.15f, 0.96f, -5.85f), 0.045f, 0.1f, mCaneca);
            var geladeira = Caixa("Geladeira", cozinha, new Vector3(-2.12f, 0.9f, -4.95f), new Vector3(0.66f, 1.8f, 0.66f), mBranco);
            Caixa("Puxador", geladeira.transform, new Vector3(0.52f, 0.1f, 0.3f), new Vector3(0.04f, 0.25f, 0.06f), mInox);
            Caixa("Divisao_Freezer", geladeira.transform, new Vector3(0.51f, 0.22f, 0f), new Vector3(0.02f, 0.01f, 0.96f), mMetal);
            objetosCasa.Add(ObjetoCasa(geladeira, TipoObjetoCasa.Geladeira, "Geladeira"));
            var mesaCozinha = Grupo("Mesa_Cozinha", cozinha);
            MesaSimples(mesaCozinha, new Vector3(1.4f, 0f, -4.9f), new Vector2(0.9f, 0.7f), 0.75f, mMadeiraClara, mMetal);
            Caixa("Contas", mesaCozinha, new Vector3(1.3f, 0.755f, -4.85f), new Vector3(0.21f, 0.004f, 0.3f), mPapel);
            Rotulo(mesaCozinha.gameObject, "Mesa (contas e boletos)");
            var cadeiraCozinha = Grupo("Cadeira_Cozinha", cozinha);
            Caixa("Assento", cadeiraCozinha, new Vector3(1.4f, 0.45f, -4.3f), new Vector3(0.42f, 0.05f, 0.42f), mMadeira);
            Caixa("Encosto", cadeiraCozinha, new Vector3(1.4f, 0.72f, -4.1f), new Vector3(0.42f, 0.5f, 0.04f), mMadeira);
            Caixa("Pernas", cadeiraCozinha, new Vector3(1.4f, 0.22f, -4.3f), new Vector3(0.36f, 0.44f, 0.36f), mMetal);

            // Porta do apartamento (2201), na parede leste do corredor de casa. Dobradiça no lado norte; abre para dentro.
            var dobradicaApto = Grupo("Porta_Apartamento", casa);
            dobradicaApto.localPosition = new Vector3(2.53f, 0f, -2.7f);
            Caixa("Folha", dobradicaApto, new Vector3(0f, 1.025f, -0.45f), new Vector3(0.05f, 2.05f, 0.9f), mPorta);
            Caixa("Macaneta_Dentro", dobradicaApto, new Vector3(-0.05f, 1.0f, -0.8f), new Vector3(0.06f, 0.02f, 0.12f), mMetal);
            Caixa("Macaneta_Fora", dobradicaApto, new Vector3(0.05f, 1.0f, -0.8f), new Vector3(0.06f, 0.02f, 0.12f), mMetal);
            Caixa("Corrente", dobradicaApto, new Vector3(-0.035f, 1.35f, -0.72f), new Vector3(0.01f, 0.03f, 0.18f), mInox);
            var portaApto = dobradicaApto.gameObject.AddComponent<PortaDoApartamento>();
            portaApto.nome = "Porta do apartamento (dá no corredor do prédio)";
            portaApto.dobradica = dobradicaApto;
            portaApto.anguloAberta = 95f;
            portaApto.aberta = false;
            Caixa("Batente_Apto", casa, new Vector3(2.48f, 2.07f, -3.15f), new Vector3(0.04f, 0.05f, 1.0f), mMoldura);

            // ---------- Corredor do 22º andar (cobertura): elevador, escada e o vizinho do 2202 ----------
            // Área: x 2,8 a 9,0; z -2,55 a -4,2. Estreito, de propósito: nada bloqueia a vista das janelas.
            var corredor = Grupo("Corredor_Predio");
            Caixa("Piso_Corredor", corredor, new Vector3(5.9f, -0.15f, -3.375f), new Vector3(6.2f, 0.3f, 1.65f), mPisoCeramica);
            Caixa("Teto_Corredor", corredor, new Vector3(5.9f, 2.75f, -3.375f), new Vector3(6.2f, 0.3f, 1.65f), mTeto);
            Caixa("Parede_Norte_Corredor", corredor, new Vector3(5.975f, 1.3f, -2.4f), new Vector3(6.65f, 3.0f, 0.3f), mParede);
            Caixa("Parede_Sul_Corredor", corredor, new Vector3(5.975f, 1.3f, -4.35f), new Vector3(6.65f, 3.0f, 0.3f), mParede);
            Caixa("Parede_Fundo_Corredor", corredor, new Vector3(9.15f, 1.3f, -3.375f), new Vector3(0.3f, 3.0f, 2.25f), mParede);
            Caixa("Capacho", corredor, new Vector3(3.15f, 0.01f, -3.15f), new Vector3(0.45f, 0.02f, 0.8f), mCoberta);
            Caixa("Numero_2201", corredor, new Vector3(2.81f, 1.75f, -3.15f), new Vector3(0.01f, 0.08f, 0.2f), mInox);

            // Elevador (parede norte)
            var elevador = Grupo("Elevador", corredor);
            Caixa("Moldura_Elevador", elevador, new Vector3(5.0f, 1.1f, -2.56f), new Vector3(1.2f, 2.25f, 0.04f), mMetal);
            Caixa("Portas_Elevador", elevador, new Vector3(5.0f, 1.05f, -2.585f), new Vector3(1.0f, 2.1f, 0.02f), mInox);
            Caixa("Fresta_Elevador", elevador, new Vector3(5.0f, 1.05f, -2.597f), new Vector3(0.01f, 2.1f, 0.005f), mMetal);
            Caixa("Visor_Andar_22", elevador, new Vector3(5.0f, 2.32f, -2.575f), new Vector3(0.28f, 0.1f, 0.02f), mLedVermelho);
            Caixa("Botao_Chamar", elevador, new Vector3(5.8f, 1.15f, -2.575f), new Vector3(0.07f, 0.12f, 0.02f), mInox);
            var objElevador = elevador.gameObject.AddComponent<ObjetoDoPredio>();
            objElevador.nome = "Elevador  ·  22º andar (cobertura)";
            objElevador.acao = "Chamar o elevador";
            objElevador.pensamentosPorDia = new[]
            {
                "Apertei o botão. Quando a porta abriu, eu voltei pra dentro. Vinte e dois andares de gente lá embaixo.",
                "O visor diz 22. Ninguém sobe até aqui. Melhor assim.",
                "Desce até o térreo e encontra o quê? O Conselho na portaria?",
            };
            objElevador.paranoia = 2f;

            // Escada de incêndio (fundo do corredor)
            var escada = Grupo("Escada", corredor);
            Caixa("Porta_Corta_Fogo", escada, new Vector3(8.98f, 1.025f, -3.375f), new Vector3(0.05f, 2.05f, 0.9f), mMetal);
            Caixa("Barra_Antipanico", escada, new Vector3(8.95f, 1.0f, -3.375f), new Vector3(0.03f, 0.05f, 0.7f), mInox);
            Caixa("Placa_Saida", escada, new Vector3(8.97f, 2.25f, -3.375f), new Vector3(0.02f, 0.14f, 0.42f), mLedVerde);
            var objEscada = escada.gameObject.AddComponent<ObjetoDoPredio>();
            objEscada.nome = "Escada de incêndio  ·  SAÍDA";
            objEscada.acao = "Abrir a porta da escada";
            objEscada.pensamentosPorDia = new[]
            {
                "Quatrocentos e poucos degraus até a rua. Fiquei olhando pro vão da escada até ficar tonto.",
                "Tem um eco lá embaixo. Alguém subindo? Fechei a porta.",
                "A escada desce. Eu não.",
            };

            // Porta do vizinho (parede sul)
            var vizinho = Grupo("Apartamento_2202", corredor);
            Caixa("Porta_2202", vizinho, new Vector3(6.9f, 1.025f, -4.18f), new Vector3(0.9f, 2.05f, 0.05f), mPorta);
            Caixa("Macaneta_2202", vizinho, new Vector3(7.25f, 1.0f, -4.14f), new Vector3(0.12f, 0.02f, 0.06f), mMetal);
            Caixa("Numero_2202", vizinho, new Vector3(6.9f, 1.75f, -4.15f), new Vector3(0.2f, 0.08f, 0.01f), mInox);
            var objVizinho = vizinho.gameObject.AddComponent<ObjetoDoPredio>();
            objVizinho.nome = "Apartamento 2202 (o vizinho)";
            objVizinho.acao = "Escutar na porta";
            objVizinho.pensamentosPorDia = new[]
            {
                "Silêncio. Só uma TV ligada baixinho, no mesmo canal do governo.",
                "Ele tossiu. Ou riu. Será que ele ouve ela falando comigo?",
                "A TV dele está no mesmo canal que a minha. Na mesma hora. No mesmo segundo.",
            };

            var luzCorredor = NovaLuz("Luz_Corredor", corredor, LightType.Point, new Vector3(5.9f, 2.35f, -3.375f), new Color(0.82f, 0.92f, 1f), 1.1f, 4.5f);
            Cilindro("Plafon_Corredor", corredor, new Vector3(5.9f, 2.58f, -3.375f), 0.16f, 0.06f, mLampada);

            // Calendário no quarto (parede norte, ao lado da mesa)
            var calendario = Tela("Calendario", quarto, new Vector3(-0.85f, 1.55f, 1.995f), new Vector2(0.3f, 0.4f),
                MatFoto("Calendario", PastaTexturas + "/calendario.png", new Color(0.88f, 0.85f, 0.78f)));
            var colCal = calendario.AddComponent<BoxCollider>();
            colCal.size = new Vector3(1f, 1f, 0.05f);
            objetosCasa.Add(ObjetoCasa(calendario, TipoObjetoCasa.Calendario, "Calendário"));

            // Pôsteres (gerados por Ferramentas/gerar_posteres.py): um em cima da cabeceira, outro à direita da mesa
            var posterCidade = Tela("Poster_Noite_Azul", quarto, new Vector3(-1.98f, 1.56f, 1.993f), new Vector2(0.42f, 0.595f),
                MatFoto("Poster_Cidade", PastaTexturas + "/Posteres/poster_cidade.png", new Color(0.1f, 0.14f, 0.3f)));
            Rotulo(posterCidade, "Pôster: Noite Azul");
            posterCidade.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.05f);
            var posterSinal = Tela("Poster_Sinal", quarto, new Vector3(1.78f, 1.6f, 1.993f), new Vector2(0.4f, 0.567f),
                MatFoto("Poster_Sinal", PastaTexturas + "/Posteres/poster_sinal.png", new Color(0.3f, 0.12f, 0.3f)));
            Rotulo(posterSinal, "Pôster de um show que ele não foi");
            posterSinal.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.05f);

            // Prateleira acima da mesa, com livros e uma caixa
            var prateleira = Grupo("Prateleira", quarto);
            var mPrateleira = mMadeiraClara;
            Caixa("Tabua", prateleira, new Vector3(0.1f, 1.9f, 1.88f), new Vector3(1.1f, 0.025f, 0.22f), mPrateleira);
            Caixa("Suporte_Esq", prateleira, new Vector3(-0.35f, 1.85f, 1.97f), new Vector3(0.02f, 0.1f, 0.04f), mMetal);
            Caixa("Suporte_Dir", prateleira, new Vector3(0.55f, 1.85f, 1.97f), new Vector3(0.02f, 0.1f, 0.04f), mMetal);
            Color[] coresLivros =
            {
                new Color(0.45f, 0.12f, 0.1f), new Color(0.12f, 0.2f, 0.35f), new Color(0.75f, 0.68f, 0.5f), new Color(0.15f, 0.3f, 0.2f),
                new Color(0.2f, 0.2f, 0.22f), new Color(0.55f, 0.35f, 0.15f), new Color(0.12f, 0.2f, 0.35f), new Color(0.6f, 0.58f, 0.55f),
            };
            float xLivro = -0.4f;
            for (int i = 0; i < coresLivros.Length; i++)
            {
                float espessura = 0.025f + (i * 7 % 4) * 0.008f, altura = 0.17f + (i * 5 % 3) * 0.03f;
                var livro = Caixa("Livro_" + i, prateleira, new Vector3(xLivro + espessura * 0.5f, 1.9125f + altura * 0.5f, 1.87f),
                    new Vector3(espessura, altura, 0.15f + (i % 2) * 0.02f), Mat("Livro_" + i, coresLivros[i], 0.2f));
                if (i == coresLivros.Length - 1) // o último tombado no anterior
                {
                    livro.transform.localEulerAngles = new Vector3(0f, 0f, 18f);
                    livro.transform.localPosition += new Vector3(0.03f, -0.005f, 0f);
                }
                xLivro += espessura + 0.002f;
            }
            Caixa("Caixa_Papelao", prateleira, new Vector3(0.42f, 1.985f, 1.88f), new Vector3(0.2f, 0.145f, 0.18f), Mat("Papelao", new Color(0.55f, 0.42f, 0.28f), 0.1f));
            Rotulo(prateleira.gameObject, "Prateleira");

            // Ponto onde o jogador acorda (ao lado da cama)
            var pontoAcordar = new GameObject("Ponto_Acordar").transform;
            pontoAcordar.position = new Vector3(-1.15f, 0f, 0.45f);
            pontoAcordar.rotation = Quaternion.Euler(0f, 60f, 0f);

            // ---------- Luzes ----------
            var luzes = Grupo("Luzes");
            var sol = NovaLuz("Sol", luzes, LightType.Directional, Vector3.zero, new Color(1f, 0.92f, 0.8f), 2.2f, 0f);
            sol.transform.localEulerAngles = new Vector3(28f, -100f, 0f);
            sol.shadows = LightShadows.Soft;

            var luzLuminaria = NovaLuz("Luz_Luminaria", luzes, LightType.Spot, new Vector3(-0.29f, 1.08f, 1.64f),
                new Color(1f, 0.78f, 0.5f), 2.5f, 3f);
            luzLuminaria.transform.localEulerAngles = new Vector3(70f, 0f, 0f);
            luzLuminaria.spotAngle = 95f;
            luzLuminaria.shadows = LightShadows.Soft;

            // Claridade do céu entrando pela janela (só de dia): deixa o lado da janela mais claro que o fundo do quarto
            var luzCeu = NovaLuz("Claridade_Janela", luzes, LightType.Spot, new Vector3(2.45f, 1.55f, 0.8f),
                new Color(0.78f, 0.86f, 1f), 1.4f, 6.5f);
            luzCeu.transform.localEulerAngles = new Vector3(18f, -90f, 0f);
            luzCeu.spotAngle = 130f;
            luzCeu.innerSpotAngle = 40f;

            var brilhoIA = NovaLuz("Brilho_Tela_IA", luzes, LightType.Point, new Vector3(0.78f, 1.12f, 1.12f), new Color(0.45f, 1f, 0.75f), 0.6f, 1.8f);
            var brilhoNote = NovaLuz("Brilho_Notebook", luzes, LightType.Point, new Vector3(0.33f, 0.98f, 1.22f), new Color(0.5f, 0.65f, 1f), 0.4f, 1.2f);
            var brilhoTV = NovaLuz("Brilho_TV", luzes, LightType.Point, new Vector3(1.25f, 0.8f, -1.25f), new Color(0.45f, 0.6f, 1f), 0.5f, 2f);
            tvInterativa.brilho = brilhoTV;
            var luzCozinha = NovaLuz("Luz_Cozinha", luzes, LightType.Point, new Vector3(0.2f, 2.4f, -5.0f), new Color(1f, 0.85f, 0.62f), 1.6f, 5.5f);
            luzCozinha.shadows = LightShadows.Soft;
            var luzBanheiro = NovaLuz("Luz_Banheiro", luzes, LightType.Point, new Vector3(-1.7f, 2.3f, -3.3f), new Color(0.85f, 0.95f, 1f), 1.1f, 2.6f);
            var luzCeuCozinha = NovaLuz("Claridade_Janela_Cozinha", luzes, LightType.Spot, new Vector3(2.45f, 1.55f, -4.9f),
                new Color(0.78f, 0.86f, 1f), 1.2f, 6f);
            luzCeuCozinha.transform.localEulerAngles = new Vector3(18f, -90f, 0f);
            luzCeuCozinha.spotAngle = 130f;
            luzCeuCozinha.innerSpotAngle = 40f;
            // Só no menu: o luar entrando pela janela (o caixilho desenha a cruz no chão) e o brilho frio do CRT em espera.
            var luzMenuJanela = NovaLuz("Luz_Menu_Janela", luzes, LightType.Spot, new Vector3(3.7f, 2.2f, 0.85f),
                new Color(0.45f, 0.58f, 1f), 28f, 10f);
            luzMenuJanela.transform.rotation = Quaternion.LookRotation(new Vector3(-0.5f, 0f, 0.9f) - luzMenuJanela.transform.position);
            luzMenuJanela.spotAngle = 38f;
            luzMenuJanela.innerSpotAngle = 22f;
            luzMenuJanela.shadows = LightShadows.Soft;
            luzMenuJanela.enabled = false;
            var luzMenuCRT = NovaLuz("Luz_Menu_CRT", luzes, LightType.Point, new Vector3(0.74f, 1.05f, 1.2f), new Color(0.55f, 0.68f, 0.95f), 0.18f, 1.6f); // fraca: mais que isso estoura a moldura bege
            luzMenuCRT.enabled = false;
            Cilindro("Plafon_Cozinha", casa, new Vector3(0.2f, 2.58f, -5.0f), 0.18f, 0.06f, mLampada);
            Cilindro("Plafon_Banheiro", casa, new Vector3(-1.7f, 2.58f, -3.3f), 0.14f, 0.06f, mLampada);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 190f; // neblina/poluição: os prédios do fundo somem no céu
            RenderSettings.skybox = null;

            // ---------- Jogador ----------
            var jogador = new GameObject("Jogador");
            jogador.transform.SetPositionAndRotation(pontoAcordar.position, pontoAcordar.rotation);
            var cc = jogador.AddComponent<CharacterController>();
            cc.height = 1.55f;
            cc.radius = 0.25f;
            cc.center = new Vector3(0f, 0.775f, 0f);
            var cabeca = new GameObject("Cabeca_Camera");
            cabeca.tag = "MainCamera";
            cabeca.transform.SetParent(jogador.transform, false);
            cabeca.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            var cam = cabeca.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 250f;
            cabeca.AddComponent<AudioListener>();
            var controle = jogador.AddComponent<ControlePrimeiraPessoa>();
            controle.cabeca = cabeca.transform;
            controle.alturaOlhos = 1.45f;

            // Pixelização + paleta (VHS lavado de dia, Noite azul à noite)
            var efeito = cabeca.AddComponent<EfeitoPixel>();
            efeito.shader = AssetDatabase.LoadAssetAtPath<Shader>(PastaRaiz + "/Shaders/PaletaPixel.shader");
            if (efeito.shader == null) Debug.LogWarning("[AI-Box] Não achei Assets/AIBox/Shaders/PaletaPixel.shader");

            // ---------- Dia / noite ----------
            var ciclo = new GameObject("Ciclo_Dia_Noite").AddComponent<CicloDiaNoite>();
            ciclo.sol = sol;
            ciclo.luzesNoite = new[] { luzLuminaria, luzCozinha };
            ciclo.luzesDia = new[] { luzCeu, luzCeuCozinha };
            ciclo.objetosNoite = new[] { luzesCidade };
            ciclo.brilhosTela = new[] { brilhoIA, brilhoNote, brilhoTV };
            ciclo.intensidadesBrilho = new[] { brilhoIA.intensity, brilhoNote.intensity, brilhoTV.intensity };
            ciclo.cameraJogador = cam;
            ciclo.efeitoPixel = efeito;
            ciclo.jogador = controle;
            ciclo.noite = false;
            ciclo.Aplicar();

            // ---------- Jogo: estado, telas de texto e ligações ----------
            var jogo = new GameObject("Jogo");
            var estado = jogo.AddComponent<EstadoJogo>();
            var telaTexto = jogo.AddComponent<TelaTexto>();
            var menu = jogo.AddComponent<MenuPrincipal>();
            menu.cursor = CarregarCursor(PastaTexturas + "/cursor.png");
            estado.menu = menu;
            estado.videogame = videogameComp;
            videogameComp.estado = estado;
            controleComp.estado = estado;
            estado.jogador = controle;
            estado.ciclo = ciclo;
            estado.efeito = efeito;
            estado.tv = tvInterativa;
            estado.notebook = notebookInterativo;
            estado.pcIA = pcComp;
            estado.impressora = impComp;
            estado.telaTexto = telaTexto;
            estado.pontoAcordar = pontoAcordar;
            estado.luzesCasa = new[] { luzLuminaria, luzCozinha, luzBanheiro, luzCeu, luzCeuCozinha, luzCorredor };
            estado.minutosPorSegundo = 0.2f; // 1 h do jogo = 5 min reais
            mesaComp.estado = estado;
            portaApto.estado = estado;
            objElevador.estado = objEscada.estado = objVizinho.estado = estado;
            estado.ledsRoteador = ledsRoteador;
            estado.ledWebcam = ledWebcam.GetComponent<Renderer>();
            controle.estado = estado;

            // ---------- Menu diegético (fase 1): câmera fixa da porta, luz da noite, viagem até o jogador ----------
            // Vista_Menu é a pose da câmera no menu: mova/gire no editor para ajustar o enquadramento.
            var vistaMenu = PontoVista("Vista_Menu", quarto, new Vector3(-0.15f, 1.55f, -1.8f), new Vector3(0.05f, 0.95f, 1.4f));
            var cameraMenu = jogo.AddComponent<CameraMenu>();
            cameraMenu.cabeca = cabeca.transform;
            cameraMenu.vista = vistaMenu;
            cameraMenu.campoDeVisao = 66f;
            var luzMenu = jogo.AddComponent<LuzMenu>();
            luzMenu.ciclo = ciclo;
            luzMenu.luzesDoMenu = new[] { luzMenuJanela, luzMenuCRT };
            luzMenu.luzesOscilando = new[] { luzLuminaria, brilhoIA };
            luzMenu.vidroCRT = telaIA.GetComponent<Renderer>();
            var menuDiegetico = jogo.AddComponent<MenuDiegetico>();
            menuDiegetico.estado = estado;
            menuDiegetico.opcoes = menu;
            menuDiegetico.cameraMenu = cameraMenu;
            menuDiegetico.luz = luzMenu;
            menuDiegetico.portaQuarto = portaQuarto;

            // ---------- Menu diegético (fase 2): o CRT liga sozinho (BOX/BIOS) e o menu aparece nele ----------
            // Vista_CRT: a câmera desliza da porta até aqui enquanto o computador liga. Um pouco puxada para o lado
            // do notebook, para ele e a luminária entrarem no quadro.
            {
                Transform vidroCRT = telaIA.transform;
                Vector3 paraNote = Vector3.ProjectOnPlane(telaNotebook.transform.position - vidroCRT.position, Vector3.up).normalized;
                Vector3 alvoCRT = vidroCRT.position + paraNote * 0.1f;
                menuDiegetico.vistaCRT = PontoVista("Vista_Menu_CRT", quarto,
                    vidroCRT.position - vidroCRT.forward * 0.92f + Vector3.up * 0.12f + paraNote * 0.2f, alvoCRT);
                menuDiegetico.campoDeVisaoCRT = 50f;

                var somMenu = new GameObject("Som_Menu_CRT");
                somMenu.transform.SetParent(monitor, false);
                somMenu.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                AudioSource NovaFonte(float volume)
                {
                    var saida = somMenu.AddComponent<AudioSource>();
                    saida.playOnAwake = false;
                    saida.spatialBlend = 0.6f;
                    saida.minDistance = 1f;
                    saida.maxDistance = 8f;
                    saida.volume = volume;
                    return saida;
                }
                var telaMenu = jogo.AddComponent<TelaComputador>();
                telaMenu.vidro = telaIA.GetComponent<Renderer>();
                telaMenu.som = NovaFonte(0.8f);
                var bootMenu = jogo.AddComponent<SequenciaBoot>();
                bootMenu.tela = telaMenu;
                bootMenu.som = telaMenu.som;
                bootMenu.zumbido = NovaFonte(0.35f);
                menuDiegetico.tela = telaMenu;
                menuDiegetico.boot = bootMenu;
            }

            tvInterativa.estado = estado;
            notebookInterativo.estado = estado;
            notebookInterativo.telaMundo = telaNotebook.GetComponent<Renderer>();
            notebookInterativo.retratoMarina = CarregarTexturaPixel(PastaTexturas + "/Retratos/marina.png");
            notebookInterativo.retratoDiego = CarregarTexturaPixel(PastaTexturas + "/Retratos/diego.png");
            notebookInterativo.retratoRogerio = CarregarTexturaPixel(PastaTexturas + "/Retratos/rogerio.png");
            notebookInterativo.retratoMarinaFala = CarregarTexturaPixel(PastaTexturas + "/Retratos/marina_fala.png");
            notebookInterativo.retratoDiegoFala = CarregarTexturaPixel(PastaTexturas + "/Retratos/diego_fala.png");
            notebookInterativo.retratoRogerioFala = CarregarTexturaPixel(PastaTexturas + "/Retratos/rogerio_fala.png");
            pcComp.estado = estado;
            pcComp.brilho = brilhoIA;
            impComp.estado = estado;
            foreach (var o in objetosCasa) o.estado = estado;

            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena, CaminhoCena);
            AdicionarNoBuild();
            AssetDatabase.SaveAssets();
            Debug.Log("[AI-Box] Quarto protótipo gerado em " + CaminhoCena + ". Aperte Play para andar.");
        }

        // ---------- Ajudantes ----------

        static Transform PontoVista(string nome, Transform pai, Vector3 posicaoMundo, Vector3 olharPara)
        {
            var g = new GameObject(nome).transform;
            g.SetParent(pai, false);
            g.SetPositionAndRotation(posicaoMundo, Quaternion.LookRotation(olharPara - posicaoMundo, Vector3.up));
            return g;
        }

        static Texture2D CarregarTexturaPixel(string caminho, bool repetir = false)
        {
            if (AssetImporter.GetAtPath(caminho) is TextureImporter imp)
            {
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        }

        static ObjetoDaCasa ObjetoCasa(GameObject g, TipoObjetoCasa tipo, string nome)
        {
            var o = g.AddComponent<ObjetoDaCasa>();
            o.tipo = tipo;
            o.nome = nome;
            return o;
        }

        /// <summary>Cursor do jogo: importado como tipo Cursor (precisa de Read/Write e alfa).</summary>
        static Texture2D CarregarCursor(string caminho)
        {
            if (AssetImporter.GetAtPath(caminho) is TextureImporter imp)
            {
                imp.textureType = TextureImporterType.Cursor;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                imp.isReadable = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        }

        /// <summary>Sprite pequeno (mascote) com Read/Write ligado: o jogo repinta a luz da antena.</summary>
        static Texture2D CarregarSpriteLegivel(string caminho)
        {
            if (AssetImporter.GetAtPath(caminho) is TextureImporter imp)
            {
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                imp.isReadable = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        }

        static void GarantirPasta(string pai, string nome)
        {
            if (!AssetDatabase.IsValidFolder(pai + "/" + nome)) AssetDatabase.CreateFolder(pai, nome);
        }

        static Transform Grupo(string nome, Transform pai = null)
        {
            var g = new GameObject(nome);
            if (pai != null) g.transform.SetParent(pai, false);
            return g.transform;
        }

        static GameObject Caixa(string nome, Transform pai, Vector3 pos, Vector3 tamanho, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = nome;
            g.transform.SetParent(pai, false);
            g.transform.localPosition = pos;
            g.transform.localScale = tamanho;
            g.GetComponent<MeshFilter>().sharedMesh = MalhaCaixaEmMetros(nome, pos, tamanho, MetrosPorRepeticao(m.name));
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        /// <summary>
        /// Cubo unitário (escalado pelo transform) com UV em metros reais: a textura repete a cada
        /// "metrosPorRepeticao" e não estica em paredes compridas. Caixas vizinhas no mesmo grupo
        /// continuam a textura sem emenda, porque o UV vem da posição no grupo.
        /// </summary>
        static Mesh MalhaCaixaEmMetros(string nome, Vector3 pos, Vector3 tamanho, float metrosPorRepeticao)
        {
            // (normal, eixo u, eixo v). u x v = -normal, para a textura não sair espelhada.
            Vector3[,] faces =
            {
                { Vector3.right,   Vector3.forward, Vector3.up },
                { Vector3.left,    Vector3.back,    Vector3.up },
                { Vector3.forward, Vector3.left,    Vector3.up },
                { Vector3.back,    Vector3.right,   Vector3.up },
                { Vector3.up,      Vector3.right,   Vector3.forward },
                { Vector3.down,    Vector3.right,   Vector3.back },
            };
            var verts = new List<Vector3>(24);
            var normais = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);
            float k = 1f / Mathf.Max(0.01f, metrosPorRepeticao);
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = faces[f, 0], a = faces[f, 1] * 0.5f, b = faces[f, 2] * 0.5f, c = n * 0.5f;
                int i = verts.Count;
                foreach (var v in new[] { c - a - b, c - a + b, c + a + b, c + a - b })
                {
                    verts.Add(v);
                    normais.Add(n);
                    Vector3 p = pos + Vector3.Scale(v, tamanho);
                    uvs.Add(new Vector2(Vector3.Dot(p, faces[f, 1]), Vector3.Dot(p, faces[f, 2])) * k);
                }
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var malha = new Mesh { name = "Caixa_" + nome };
            malha.SetVertices(verts);
            malha.SetNormals(normais);
            malha.SetUVs(0, uvs);
            malha.SetTriangles(tris, 0);
            malha.RecalculateTangents();
            malha.RecalculateBounds();
            return malha;
        }

        /// <summary>Tamanho real (m) que uma repetição da textura cobre, por material.</summary>
        static float MetrosPorRepeticao(string nomeMaterial) => nomeMaterial switch
        {
            "Parede" => 2f,
            "Piso_Madeira" => 2f,
            "Teto" => 1f,
            "Rodape" => 0.5f,
            "Madeira_Escura" => 0.55f,
            "Madeira_Clara" => 0.85f,
            "Colchao" or "Coberta" or "Travesseiro" => 0.5f,
            "Tapete" => 0.6f,
            "Concreto_1" or "Concreto_2" or "Concreto_3" or "Chao_Rua" => 4f,
            "Azulejo" => 1.2f,
            "Piso_Ceramica" => 1.6f,
            _ => 1f,
        };

        static GameObject Cilindro(string nome, Transform pai, Vector3 pos, float raio, float altura, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = nome;
            g.transform.SetParent(pai, false);
            g.transform.localPosition = pos;
            g.transform.localScale = new Vector3(raio * 2f, altura * 0.5f, raio * 2f);
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static GameObject Esfera(string nome, Transform pai, Vector3 pos, Vector3 tamanho, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = nome;
            g.transform.SetParent(pai, false);
            g.transform.localPosition = pos;
            g.transform.localScale = tamanho;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        /// <summary>Quad sem colisor. Por padrão a face visível aponta para -Z (para quem está ao sul).</summary>
        static GameObject Tela(string nome, Transform pai, Vector3 pos, Vector2 tamanho, Material m, float girarY = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            g.name = nome;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(pai, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = new Vector3(0f, girarY, 0f);
            g.transform.localScale = new Vector3(tamanho.x, tamanho.y, 1f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        /// <summary>Barra fina (caixa) ligando dois pontos no espaço do pai: braços da luminária.</summary>
        static GameObject Barra(string nome, Transform pai, Vector3 de, Vector3 ate, float espessura, Material m)
        {
            Vector3 meio = (de + ate) * 0.5f;
            float comprimento = Vector3.Distance(de, ate);
            var g = Caixa(nome, pai, meio, new Vector3(espessura, espessura, comprimento), m);
            g.transform.localRotation = Quaternion.LookRotation(ate - de, Vector3.up);
            return g;
        }

        /// <summary>Folha de papel deitada na mesa (quad virado para cima), girada no plano da mesa.</summary>
        static GameObject Papel(string nome, Transform pai, Vector3 pos, float giro, Material m)
        {
            var g = Tela(nome, pai, pos, new Vector2(0.21f, 0.284f), m);
            g.transform.localEulerAngles = new Vector3(90f, giro, 0f);
            return g;
        }

        static void MesaSimples(Transform pai, Vector3 centroNoChao, Vector2 tampo, float altura, Material mTampo, Material mPernas)
        {
            Caixa("Tampo", pai, centroNoChao + new Vector3(0f, altura - 0.02f, 0f), new Vector3(tampo.x, 0.04f, tampo.y), mTampo);
            float dx = tampo.x * 0.5f - 0.04f, dz = tampo.y * 0.5f - 0.04f;
            float hp = altura - 0.04f;
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Caixa("Perna", pai, centroNoChao + new Vector3(sx * dx, hp * 0.5f, sz * dz), new Vector3(0.04f, hp, 0.04f), mPernas);
        }

        static void Rotulo(GameObject g, string texto)
        {
            if (!g.TryGetComponent(out Interagivel i)) i = g.AddComponent<Interagivel>();
            i.nome = texto;
        }

        /// <summary>Junta vários retângulos virados para -X (para o quarto) numa malha só.</summary>
        static GameObject CriarQuadsVoltadosParaOeste(string nome, Transform pai, List<Vector3> centros, Vector2 tamanho, Material m)
        {
            var verts = new List<Vector3>(centros.Count * 4);
            var tris = new List<int>(centros.Count * 6);
            float hz = tamanho.x * 0.5f, hy = tamanho.y * 0.5f;
            foreach (var c in centros)
            {
                int i = verts.Count;
                verts.Add(c + new Vector3(0f, -hy, hz));
                verts.Add(c + new Vector3(0f, hy, hz));
                verts.Add(c + new Vector3(0f, hy, -hz));
                verts.Add(c + new Vector3(0f, -hy, -hz));
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var malha = new Mesh { name = nome, indexFormat = IndexFormat.UInt32 };
            malha.SetVertices(verts);
            malha.SetTriangles(tris, 0);
            malha.RecalculateNormals();
            malha.RecalculateBounds();

            var g = new GameObject(nome);
            g.transform.SetParent(pai, false);
            g.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        static Light NovaLuz(string nome, Transform pai, LightType tipo, Vector3 pos, Color cor, float intensidade, float alcance)
        {
            var g = new GameObject(nome);
            g.transform.SetParent(pai, false);
            g.transform.localPosition = pos;
            var l = g.AddComponent<Light>();
            l.type = tipo;
            l.color = cor;
            l.intensity = intensidade;
            if (alcance > 0f) l.range = alcance;
            l.shadows = LightShadows.None;
            return l;
        }

        static Material Mat(string nome, Color cor, float suavidade = 0.15f)
        {
            string caminho = PastaMateriais + "/" + nome + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(shaderLit);
                AssetDatabase.CreateAsset(m, caminho);
            }
            m.shader = shaderLit;
            // Se existir foto da superfície (Texturas/Superficies/<nome>.png), ela já vem com a cor média
            // ajustada para "cor"; então o tom fica branco para não escurecer duas vezes.
            var foto = CarregarTexturaPixel(PastaSuperficies + "/" + nome + ".png", repetir: true);
            var tom = foto != null ? Color.white : cor;
            m.SetTexture("_BaseMap", foto);
            m.SetTexture("_MainTex", foto);
            m.SetColor("_BaseColor", tom);
            m.SetColor("_Color", tom);
            m.SetFloat("_Smoothness", suavidade);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material com luz e uma imagem inteira (sem repetir): calendário, papéis.</summary>
        static Material MatFoto(string nome, string caminhoTextura, Color corReserva)
        {
            string caminho = PastaMateriais + "/" + nome + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(shaderLit);
                AssetDatabase.CreateAsset(m, caminho);
            }
            m.shader = shaderLit;
            var tex = CarregarTexturaPixel(caminhoTextura);
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_MainTex", tex);
            m.SetColor("_BaseColor", tex != null ? Color.white : corReserva);
            m.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material sem iluminação, de cor sólida: LEDs, janelas acesas, etc.</summary>
        static Material MatBrilho(string nome, Color cor)
        {
            string caminho = PastaMateriais + "/" + nome + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(shaderUnlit);
                AssetDatabase.CreateAsset(m, caminho);
            }
            m.shader = shaderUnlit;
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_MainTex", null);
            m.SetColor("_BaseColor", cor);
            m.SetColor("_Color", cor);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material de tela sem iluminação (brilha sozinho), com textura em pixel (filtro Point).</summary>
        static Material MatTela(string nome, string caminhoTextura, Color corReserva)
        {
            string caminho = PastaMateriais + "/" + nome + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(shaderUnlit);
                AssetDatabase.CreateAsset(m, caminho);
            }
            m.shader = shaderUnlit;

            var importador = AssetImporter.GetAtPath(caminhoTextura) as TextureImporter;
            if (importador != null)
            {
                importador.filterMode = FilterMode.Point;
                importador.mipmapEnabled = false;
                importador.textureCompression = TextureImporterCompression.Uncompressed;
                importador.wrapMode = TextureWrapMode.Clamp;
                importador.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(caminhoTextura);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTexture("_MainTex", tex);
                m.SetColor("_BaseColor", Color.white);
            }
            else
            {
                m.SetColor("_BaseColor", corReserva);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void AdicionarNoBuild()
        {
            var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!lista.Exists(s => s.path == CaminhoCena))
            {
                lista.Insert(0, new EditorBuildSettingsScene(CaminhoCena, true));
                EditorBuildSettings.scenes = lista.ToArray();
            }
        }
    }
}
