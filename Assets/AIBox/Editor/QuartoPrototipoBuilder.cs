using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIBox.Ferramentas
{
    /// <summary>
    /// Gera a cena "Quarto_Prototipo" em blocos simples (greybox).
    /// Menu: AI-Box > Gerar quarto protótipo. Pode rodar de novo: recria a cena do zero.
    /// Unidades em metros. Piso em y = 0. Quarto de 5 x 4 m, pé-direito 2,6 m.
    /// Norte = +Z (mesa de trabalho), Leste = +X (janela), Sul = -Z (porta, TV, impressora), Oeste = -X (cama).
    /// </summary>
    public static class QuartoPrototipoBuilder
    {
        const string PastaRaiz = "Assets/AIBox";
        const string PastaMateriais = PastaRaiz + "/Materiais";
        const string PastaTexturas = PastaRaiz + "/Texturas";
        const string CaminhoCena = "Assets/Scenes/Quarto_Prototipo.unity";

        static Shader shaderLit, shaderUnlit;

        [MenuItem("AI-Box/Gerar quarto protótipo")]
        public static void Gerar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            GarantirPasta("Assets", "Scenes");
            GarantirPasta("Assets", "AIBox");
            GarantirPasta(PastaRaiz, "Materiais");

            shaderLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            shaderUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");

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
            var mLedVermelho = MatEmissivo("LED_Vermelho", new Color(1f, 0.15f, 0.1f), 3f);
            var mLedVerde = MatEmissivo("LED_Verde", new Color(0.3f, 1f, 0.4f), 3f);
            var mLampada = MatEmissivo("Lampada", new Color(1f, 0.9f, 0.7f), 2f);

            var mTelaIA = MatTela("Tela_IA", PastaTexturas + "/tela_ia.png", new Color(0.05f, 0.08f, 0.07f));
            var mTelaNote = MatTela("Tela_Notebook", PastaTexturas + "/tela_notebook.png", new Color(0.12f, 0.15f, 0.22f));
            var mTelaTV = MatTela("Tela_TV", PastaTexturas + "/tela_tv.png", new Color(0.1f, 0.15f, 0.25f));

            // ---------- Estrutura do quarto ----------
            var quarto = Grupo("Quarto");
            Caixa("Piso", quarto, new Vector3(0f, -0.05f, 0f), new Vector3(5.2f, 0.1f, 4.2f), mPiso);
            Caixa("Teto", quarto, new Vector3(0f, 2.65f, 0f), new Vector3(5.2f, 0.1f, 4.2f), mTeto);
            Caixa("Parede_Oeste", quarto, new Vector3(-2.55f, 1.3f, 0f), new Vector3(0.1f, 2.6f, 4.2f), mParede);
            Caixa("Parede_Norte", quarto, new Vector3(0f, 1.3f, 2.05f), new Vector3(5.2f, 2.6f, 0.1f), mParede);

            // Parede sul com vão de porta (x -0.85 a 0.05, altura 2.05)
            Caixa("Parede_Sul_Esq", quarto, new Vector3(-1.725f, 1.3f, -2.05f), new Vector3(1.75f, 2.6f, 0.1f), mParede);
            Caixa("Parede_Sul_Dir", quarto, new Vector3(1.325f, 1.3f, -2.05f), new Vector3(2.55f, 2.6f, 0.1f), mParede);
            Caixa("Parede_Sul_Topo", quarto, new Vector3(-0.4f, 2.325f, -2.05f), new Vector3(0.9f, 0.55f, 0.1f), mParede);
            var porta = Caixa("Porta", quarto, new Vector3(-0.4f, 1.025f, -2.02f), new Vector3(0.88f, 2.05f, 0.05f), mPorta);
            Caixa("Macaneta", porta.transform, new Vector3(0.38f, 0f, 0.8f), new Vector3(0.06f, 0.02f, 1.5f), mMetal);
            Rotulo(porta, "Porta (resto da casa)");
            Caixa("Batente_Esq", quarto, new Vector3(-0.87f, 1.05f, -1.99f), new Vector3(0.05f, 2.1f, 0.04f), mMoldura);
            Caixa("Batente_Dir", quarto, new Vector3(0.07f, 1.05f, -1.99f), new Vector3(0.05f, 2.1f, 0.04f), mMoldura);
            Caixa("Batente_Topo", quarto, new Vector3(-0.4f, 2.08f, -1.99f), new Vector3(0.99f, 0.05f, 0.04f), mMoldura);

            // Parede leste com janela (z 0.2 a 1.4, altura 0.9 a 2.0)
            Caixa("Parede_Leste_Baixo", quarto, new Vector3(2.55f, 0.45f, 0f), new Vector3(0.1f, 0.9f, 4.2f), mParede);
            Caixa("Parede_Leste_Cima", quarto, new Vector3(2.55f, 2.3f, 0f), new Vector3(0.1f, 0.6f, 4.2f), mParede);
            Caixa("Parede_Leste_Sul", quarto, new Vector3(2.55f, 1.45f, -0.95f), new Vector3(0.1f, 1.1f, 2.3f), mParede);
            Caixa("Parede_Leste_Norte", quarto, new Vector3(2.55f, 1.45f, 1.75f), new Vector3(0.1f, 1.1f, 0.7f), mParede);
            var janela = Grupo("Janela", quarto);
            Caixa("Peitoril", janela, new Vector3(2.45f, 0.91f, 0.8f), new Vector3(0.22f, 0.04f, 1.3f), mMoldura);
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
            Rotulo(miraJanela, "Janela (a cidade lá fora)");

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
            notebook.localPosition = new Vector3(-0.02f, 0.76f, 1.52f);
            Caixa("Base", notebook, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.02f, 0.24f), mCinzaNote);
            Caixa("Teclado", notebook, new Vector3(0f, 0.021f, 0.02f), new Vector3(0.29f, 0.003f, 0.11f), mPreto);
            var dobradica = Grupo("Dobradica", notebook);
            dobradica.localPosition = new Vector3(0f, 0.02f, 0.12f);
            dobradica.localEulerAngles = new Vector3(12f, 0f, 0f); // tampa inclinada para trás
            Caixa("Tampa", dobradica, new Vector3(0f, 0.115f, 0.006f), new Vector3(0.34f, 0.23f, 0.012f), mCinzaNote);
            Tela("Tela", dobradica, new Vector3(0f, 0.117f, -0.0005f), new Vector2(0.31f, 0.195f), mTelaNote);
            Rotulo(notebook.gameObject, "Notebook do trabalho (conectado à internet)");

            // Roteador (deixa claro qual lado tem rede)
            var roteador = Caixa("Roteador", mesa, new Vector3(0.33f, 0.785f, 1.88f), new Vector3(0.2f, 0.05f, 0.13f), mPreto);
            Caixa("Antena_1", roteador.transform, new Vector3(-0.35f, 2.2f, 0.3f), new Vector3(0.06f, 3.6f, 0.12f), mPreto);
            Caixa("Antena_2", roteador.transform, new Vector3(0.35f, 2.2f, 0.3f), new Vector3(0.06f, 3.6f, 0.12f), mPreto);
            for (int i = 0; i < 4; i++)
                Caixa("LED_" + i, roteador.transform, new Vector3(-0.3f + i * 0.2f, 0f, -0.51f), new Vector3(0.06f, 0.2f, 0.02f), mLedVerde);
            Rotulo(roteador, "Roteador (internet)");

            // PC da IA (desconectado): monitor CRT, teclado e mouse separados, gabinete
            var pcIA = Grupo("PC_da_IA", mesa);
            var monitor = Grupo("Monitor_CRT", pcIA);
            monitor.localPosition = new Vector3(0.78f, 0.76f, 1.62f);
            Caixa("Pe", monitor, new Vector3(0f, 0.015f, 0f), new Vector3(0.24f, 0.03f, 0.2f), mBegeEscuro);
            Caixa("Corpo", monitor, new Vector3(0f, 0.23f, 0f), new Vector3(0.42f, 0.38f, 0.38f), mBege);
            Caixa("Traseira", monitor, new Vector3(0f, 0.22f, 0.25f), new Vector3(0.3f, 0.28f, 0.14f), mBegeEscuro);
            Caixa("Moldura_Tela", monitor, new Vector3(0f, 0.24f, -0.191f), new Vector3(0.37f, 0.3f, 0.004f), mPreto);
            Tela("Tela", monitor, new Vector3(0f, 0.245f, -0.1945f), new Vector2(0.33f, 0.25f), mTelaIA);
            Caixa("LED_Monitor", monitor, new Vector3(0.16f, 0.07f, -0.192f), new Vector3(0.012f, 0.012f, 0.004f), mLedVerde);
            Caixa("Teclado_PC", pcIA, new Vector3(0.78f, 0.773f, 1.33f), new Vector3(0.42f, 0.025f, 0.14f), mBege);
            Caixa("Mouse_PC", pcIA, new Vector3(1.06f, 0.773f, 1.34f), new Vector3(0.06f, 0.025f, 0.1f), mBege);
            var gabinete = Caixa("Gabinete", pcIA, new Vector3(1.0f, 0.22f, 1.68f), new Vector3(0.2f, 0.44f, 0.45f), mBege);
            Caixa("LED_Gabinete", gabinete.transform, new Vector3(0.3f, 0.35f, -0.51f), new Vector3(0.1f, 0.025f, 0.02f), mLedVermelho);
            Rotulo(pcIA.gameObject, "PC da IA (desconectado da rede)");

            // Caneca e luminária de mesa
            Cilindro("Caneca", mesa, new Vector3(0.36f, 0.81f, 1.42f), 0.045f, 0.1f, mCaneca);
            var luminaria = Grupo("Luminaria", mesa);
            luminaria.localPosition = new Vector3(-0.29f, 0.76f, 1.84f);
            Cilindro("Base", luminaria, new Vector3(0f, 0.01f, 0f), 0.08f, 0.02f, mMetal);
            Caixa("Haste", luminaria, new Vector3(0f, 0.2f, 0f), new Vector3(0.02f, 0.4f, 0.02f), mMetal);
            Caixa("Braco", luminaria, new Vector3(0f, 0.4f, -0.1f), new Vector3(0.02f, 0.02f, 0.22f), mMetal);
            Cilindro("Cupula", luminaria, new Vector3(0f, 0.37f, -0.2f), 0.07f, 0.08f, mMetal);
            Rotulo(luminaria.gameObject, "Luminária");

            // Cadeira
            var cadeira = Grupo("Cadeira");
            cadeira.localPosition = new Vector3(0.55f, 0f, 1.0f);
            Cilindro("Base", cadeira, new Vector3(0f, 0.03f, 0f), 0.28f, 0.04f, mMetal);
            Cilindro("Coluna", cadeira, new Vector3(0f, 0.25f, 0f), 0.03f, 0.4f, mMetal);
            Caixa("Assento", cadeira, new Vector3(0f, 0.48f, 0f), new Vector3(0.46f, 0.07f, 0.46f), mPreto);
            Caixa("Encosto", cadeira, new Vector3(0f, 0.8f, -0.22f), new Vector3(0.44f, 0.55f, 0.06f), mPreto);
            Rotulo(cadeira.gameObject, "Cadeira");

            // ---------- Cama (parede oeste) ----------
            var cama = Grupo("Cama");
            Caixa("Estrutura", cama, new Vector3(-1.98f, 0.15f, 0.98f), new Vector3(1.0f, 0.3f, 2.0f), mMadeira);
            Caixa("Cabeceira", cama, new Vector3(-1.98f, 0.45f, 1.97f), new Vector3(1.0f, 0.9f, 0.05f), mMadeira);
            Caixa("Colchao", cama, new Vector3(-1.98f, 0.39f, 0.97f), new Vector3(0.94f, 0.18f, 1.9f), mColchao);
            Caixa("Travesseiro", cama, new Vector3(-1.98f, 0.53f, 1.72f), new Vector3(0.6f, 0.1f, 0.32f), mTravesseiro);
            Caixa("Coberta", cama, new Vector3(-1.98f, 0.49f, 0.62f), new Vector3(0.97f, 0.05f, 1.15f), mCoberta);
            Rotulo(cama.gameObject, "Cama");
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
            Caixa("Cabecote", impressora, new Vector3(0.05f, 0.32f, 0f), new Vector3(0.07f, 0.07f, 0.06f), mBegeEscuro);
            Caixa("Peca_Impressa", impressora, new Vector3(0f, 0.15f, 0f), new Vector3(0.06f, 0.05f, 0.06f), mFilamento);
            Caixa("Painel", impressora, new Vector3(0.12f, 0.04f, -0.215f), new Vector3(0.1f, 0.04f, 0.01f), mLedVerde);
            Rotulo(impressora.gameObject, "Impressora 3D");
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
            Tela("Tela", tv, new Vector3(0f, 0.26f, 0.2105f), new Vector2(0.46f, 0.34f), mTelaTV, 180f);
            Rotulo(tv.gameObject, "TV (notícias)");
            var videogame = Grupo("Videogame", cantoTV);
            videogame.localPosition = new Vector3(1.75f, 0.45f, -1.72f);
            Caixa("Console", videogame, new Vector3(0f, 0.035f, 0f), new Vector3(0.3f, 0.07f, 0.22f), mBegeEscuro);
            Caixa("LED", videogame, new Vector3(0.11f, 0.04f, 0.111f), new Vector3(0.015f, 0.01f, 0.004f), mLedVermelho);
            Caixa("Controle_1", videogame, new Vector3(-0.05f, 0.015f, 0.17f), new Vector3(0.14f, 0.03f, 0.08f), mPreto);
            Rotulo(videogame.gameObject, "Videogame");
            Caixa("Tapete", cantoTV, new Vector3(1.35f, 0.005f, -0.75f), new Vector3(1.6f, 0.01f, 1.2f), mTapete);
            var puff = Esfera("Puff", cantoTV, new Vector3(1.35f, 0.2f, -0.45f), new Vector3(0.75f, 0.42f, 0.75f), mPuff);
            Rotulo(puff, "Puff");
            var controle2 = Caixa("Controle_2", cantoTV, new Vector3(1.0f, 0.025f, -0.7f), new Vector3(0.14f, 0.03f, 0.08f), mPreto);
            controle2.transform.localEulerAngles = new Vector3(0f, 25f, 0f);
            Rotulo(controle2, "Controle do videogame");

            // ---------- Cidade lá fora (selva de pedra) ----------
            var cidade = Grupo("Cidade");
            Caixa("Chao_Rua", cidade, new Vector3(40f, -25f, 0f), new Vector3(120f, 0.1f, 160f), mChao);
            var aleatorio = new System.Random(7);
            Material[] concretos = { mConcreto1, mConcreto2, mConcreto3 };
            for (int linha = 0; linha < 6; linha++)
            for (int coluna = 0; coluna < 12; coluna++)
            {
                float x = 9f + linha * 9f + (float)aleatorio.NextDouble() * 3f;
                float z = -55f + coluna * 9.5f + (float)aleatorio.NextDouble() * 3f;
                float altura = 30f + (float)aleatorio.NextDouble() * (40f + linha * 15f);
                float largura = 5f + (float)aleatorio.NextDouble() * 3f;
                var predio = Caixa("Predio", cidade, new Vector3(x, -25f + altura * 0.5f, z),
                    new Vector3(largura, altura, largura), concretos[aleatorio.Next(concretos.Length)]);
                Object.DestroyImmediate(predio.GetComponent<Collider>());
                predio.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; // não bloquear o sol
                predio.isStatic = true;
            }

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

            NovaLuz("Brilho_Tela_IA", luzes, LightType.Point, new Vector3(0.78f, 1.0f, 1.25f), new Color(0.45f, 1f, 0.75f), 0.6f, 1.6f);
            NovaLuz("Brilho_Notebook", luzes, LightType.Point, new Vector3(-0.02f, 0.92f, 1.3f), new Color(0.5f, 0.65f, 1f), 0.4f, 1.2f);
            NovaLuz("Brilho_TV", luzes, LightType.Point, new Vector3(1.25f, 0.75f, -1.3f), new Color(0.45f, 0.6f, 1f), 0.5f, 2f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 110f;
            RenderSettings.skybox = null;

            // ---------- Jogador ----------
            var jogador = new GameObject("Jogador");
            jogador.transform.position = new Vector3(0.2f, 0f, -0.6f);
            var cc = jogador.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.25f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            var cabeca = new GameObject("Cabeca_Camera");
            cabeca.tag = "MainCamera";
            cabeca.transform.SetParent(jogador.transform, false);
            cabeca.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = cabeca.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 250f;
            cabeca.AddComponent<AudioListener>();
            var controle = jogador.AddComponent<ControlePrimeiraPessoa>();
            controle.cabeca = cabeca.transform;

            // ---------- Dia / noite ----------
            var ciclo = new GameObject("Ciclo_Dia_Noite").AddComponent<CicloDiaNoite>();
            ciclo.sol = sol;
            ciclo.luzesNoite = new[] { luzLuminaria };
            ciclo.cameraJogador = cam;
            ciclo.noite = false;
            ciclo.Aplicar();

            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena, CaminhoCena);
            AdicionarNoBuild();
            AssetDatabase.SaveAssets();
            Debug.Log("[AI-Box] Quarto protótipo gerado em " + CaminhoCena + ". Aperte Play para andar.");
        }

        // ---------- Ajudantes ----------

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
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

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
            m.SetColor("_BaseColor", cor);
            m.SetColor("_Color", cor);
            m.SetFloat("_Smoothness", suavidade);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MatEmissivo(string nome, Color cor, float forca)
        {
            var m = Mat(nome, cor, 0.5f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", cor * forca);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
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
