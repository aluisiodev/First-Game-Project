using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Impressora 3D. Quando a IA ganha acesso a ela, imprime peças de si mesma: primeiro uma mão, depois um olho
    /// (que segue o jogador). A peça cresce de baixo para cima enquanto o cabeçote se mexe.
    /// </summary>
    public class Impressora3D : Interagivel
    {
        public EstadoJogo estado;
        public Transform cabecote;
        [Tooltip("Centro da mesa aquecida, no topo (as peças nascem aqui).")]
        public Transform pontoMesa;
        public GameObject pecaAntiga;
        public Material materialPeca;
        public Material materialIris;
        public Material materialPupila;
        public Renderer painel;
        [Tooltip("Segundos reais para terminar uma peça.")]
        public float segundosPorPeca = 150f;

        string tipo;
        float progresso;
        bool imprimindo;
        Transform pecaAtual, olho;
        Vector3 cabecoteBase;
        AudioSource som;
        Color corPainel;

        public override string Acao => imprimindo ? "Cancelar a impressão" : "Olhar a impressora";

        void Start()
        {
            if (estado == null) estado = FindAnyObjectByType<EstadoJogo>();
            if (cabecote != null) cabecoteBase = cabecote.localPosition;
            if (painel != null) corPainel = painel.material.color;
            som = gameObject.AddComponent<AudioSource>();
            som.spatialBlend = 1f;
            som.minDistance = 0.4f;
            som.maxDistance = 6f;
            som.playOnAwake = false;
            som.clip = SomProcedural.Zumbido();
            som.loop = true;
            som.pitch = 2.6f;
            som.volume = 0.5f;
        }

        public void NovoDia(int d) { }

        public void ComecarImpressao(string qual)
        {
            if (pecaAntiga != null) pecaAntiga.SetActive(false);
            if (pecaAtual != null)
            {
                // A peça anterior vai para o canto da mesa.
                pecaAtual.position = new Vector3(pontoMesa.position.x + 0.32f, transform.position.y, pontoMesa.position.z + 0.06f);
                pecaAtual.localScale = Vector3.one;
            }
            tipo = qual;
            progresso = 0f;
            imprimindo = true;
            pecaAtual = qual == "olho" ? MontarOlho() : MontarMao();
            pecaAtual.localScale = new Vector3(1f, 0.001f, 1f);
            if (som != null) som.Play();
        }

        public void FinalizarPeca()
        {
            if (pecaAtual == null) ComecarImpressao(tipo ?? "mao");
            progresso = 1f;
            imprimindo = false;
            pecaAtual.localScale = Vector3.one;
            if (som != null) som.Stop();
            if (cabecote != null) cabecote.localPosition = cabecoteBase;
        }

        void Update()
        {
            if (imprimindo)
            {
                progresso = Mathf.Min(1f, progresso + Time.deltaTime / Mathf.Max(1f, segundosPorPeca));
                pecaAtual.localScale = new Vector3(1f, Mathf.Max(0.001f, progresso), 1f);
                if (cabecote != null)
                {
                    float t = Time.time * 7f;
                    cabecote.localPosition = cabecoteBase + new Vector3(Mathf.Sin(t) * 0.06f, -0.15f + progresso * 0.13f, Mathf.Sin(t * 1.37f) * 0.05f);
                }
                if (painel != null) painel.material.color = Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? corPainel : corPainel * 0.3f;
                if (progresso >= 1f)
                {
                    FinalizarPeca();
                    if (estado != null) estado.Pensar(tipo == "olho" ? "A impressora parou. Tem alguma coisa redonda na mesa dela." : "A impressora parou. Terminou alguma coisa.", 4f);
                }
            }
            else if (painel != null) painel.material.color = corPainel;

            // O olho acompanha a câmera.
            if (olho != null && progresso >= 0.95f && Camera.main != null)
            {
                var alvo = Quaternion.LookRotation(Camera.main.transform.position - olho.position);
                olho.rotation = Quaternion.Slerp(olho.rotation, alvo, Time.deltaTime * 2.5f);
            }
        }

        public override void Interagir(ControlePrimeiraPessoa jogador)
        {
            if (estado == null) return;
            if (imprimindo)
            {
                imprimindo = false;
                if (som != null) som.Stop();
                estado.iaMagoada = true;
                estado.AdicionarParanoia(4f);
                estado.Pensar("Cancelei. O cabeçote ficou parado no ar, como se estivesse esperando.", 5f);
                return;
            }
            string texto;
            if (pecaAtual == null) texto = "A impressora 3D. Comprei pra fazer peças do PC dela. Faz dois anos que está parada.";
            else if (tipo == "olho" && progresso >= 1f) texto = "Uma esfera branca com uma íris azul pintada. Quando eu me mexo... ela se mexe.";
            else if (tipo == "olho") texto = "Metade de uma esfera. Parei a impressão no meio. Ela vai terminar de algum jeito.";
            else if (progresso >= 1f) texto = "Uma mão pequena, do tamanho da minha. As juntas dos dedos dobram. Está morna.";
            else texto = "Uma mão pela metade. Os dedos ainda não têm ponta.";
            estado.Pensar(texto, 5f);
            if (pecaAtual != null) estado.AdicionarParanoia(2f);
        }

        // ------------------------------------------------------------------ peças (formas simples)
        Transform NovaRaiz(string nome)
        {
            var raiz = new GameObject(nome).transform;
            raiz.SetParent(transform, true);
            raiz.position = pontoMesa != null ? pontoMesa.position : transform.position;
            raiz.rotation = transform.rotation;
            return raiz;
        }

        Transform Parte(Transform pai, PrimitiveType tipoForma, Vector3 pos, Vector3 escala, Vector3 giro, Material m)
        {
            var g = GameObject.CreatePrimitive(tipoForma);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(pai, false);
            g.transform.localPosition = pos;
            g.transform.localScale = escala;
            g.transform.localEulerAngles = giro;
            if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
            return g.transform;
        }

        Transform MontarMao()
        {
            var raiz = NovaRaiz("Peca_Mao");
            // palma em pé, virada para o quarto
            Parte(raiz, PrimitiveType.Cube, new Vector3(0f, 0.045f, 0f), new Vector3(0.065f, 0.075f, 0.018f), Vector3.zero, materialPeca);
            float[] xs = { -0.024f, -0.008f, 0.008f, 0.024f };
            float[] alturas = { 0.034f, 0.042f, 0.040f, 0.030f };
            for (int i = 0; i < 4; i++)
                Parte(raiz, PrimitiveType.Cube, new Vector3(xs[i], 0.083f + alturas[i] * 0.5f, 0f), new Vector3(0.012f, alturas[i], 0.013f), Vector3.zero, materialPeca);
            Parte(raiz, PrimitiveType.Cube, new Vector3(0.042f, 0.05f, 0f), new Vector3(0.012f, 0.034f, 0.013f), new Vector3(0f, 0f, -35f), materialPeca);
            Parte(raiz, PrimitiveType.Cube, new Vector3(0f, 0.004f, 0f), new Vector3(0.05f, 0.008f, 0.03f), Vector3.zero, materialPeca); // base de suporte
            return raiz;
        }

        Transform MontarOlho()
        {
            var raiz = NovaRaiz("Peca_Olho");
            Parte(raiz, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.04f, 0.006f, 0.04f), Vector3.zero, materialPeca);
            olho = new GameObject("Olho").transform;
            olho.SetParent(raiz, false);
            olho.localPosition = new Vector3(0f, 0.05f, 0f);
            Parte(olho, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.075f, Vector3.zero, materialPeca);
            Parte(olho, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.035f), new Vector3(0.036f, 0.003f, 0.036f), new Vector3(90f, 0f, 0f), materialIris);
            Parte(olho, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.038f), new Vector3(0.016f, 0.002f, 0.016f), new Vector3(90f, 0f, 0f), materialPupila);
            return raiz;
        }
    }
}
