using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// A inicialização do CRT antes do menu: estalo do botão, baque do tubo, POST da BOX/BIOS (memória contando,
    /// discos, "nenhuma placa de rede"), o logo e então o menu. Qualquer tecla ou clique pula para o fim.
    /// Só escreve na TelaComputador e toca sons; quem decide o que vem depois é o MenuDiegetico (evento AoTerminar).
    /// </summary>
    public class SequenciaBoot : MonoBehaviour
    {
        public TelaComputador tela;
        [Tooltip("Som do monitor/gabinete (3D, perto da mesa).")]
        public AudioSource som;
        [Tooltip("Zumbido contínuo do CRT ligado (loop).")]
        public AudioSource zumbido;
        [Tooltip("Espera antes de ligar (o quarto aparece parado primeiro).")]
        public float esperaInicial = 1.2f;
        [Tooltip("Multiplica todas as pausas do boot (1 = normal, menor = mais rápido).")]
        public float ritmo = 1f;

        /// <summary>O CRT acendeu (a câmera começa a se aproximar).</summary>
        public event Action AoAcender;
        /// <summary>O boot terminou (inteiro ou pulado): hora do menu.</summary>
        public event Action AoTerminar;

        public bool Rodando { get; private set; }
        public float Progresso { get; private set; }

        Coroutine rotina;
        float podePularEm;

        public void Comecar()
        {
            if (Rodando || tela == null) return;
            Rodando = true;
            Progresso = 0f;
            podePularEm = Time.time + esperaInicial + 0.5f;
            rotina = StartCoroutine(Boot());
        }

        /// <summary>Corta o boot e vai direto para o fim (logo pulado, menu na hora).</summary>
        public void Pular()
        {
            if (!Rodando) return;
            if (rotina != null) StopCoroutine(rotina);
            if (som != null) som.Stop();
            LigarZumbido();
            Terminar();
        }

        /// <summary>Para tudo sem avisar (a partida começou por outro caminho).</summary>
        public void Cancelar()
        {
            if (rotina != null) StopCoroutine(rotina);
            Rodando = false;
        }

        public void DesligarZumbido()
        {
            if (zumbido != null) zumbido.Stop();
        }

        void Update()
        {
            // Só com a janela do jogo em foco: no editor o Input System também ouve o teclado de outros programas.
            if (!Rodando || Time.time < podePularEm || !Application.isFocused) return;
            var t = Keyboard.current;
            var m = Mouse.current;
            if ((t != null && t.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame)) Pular();
        }

        IEnumerator Boot()
        {
            yield return Esperar(esperaInicial);
            Tocar(SomProcedural.Estalo(), 1f);
            yield return Esperar(0.25f);
            tela.MostrarBoot();
            AoAcender?.Invoke();
            Tocar(SomProcedural.LigarCRT(), 0.9f);
            LigarZumbido();
            yield return Esperar(0.9f);

            tela.EscreverBoot("BOX/BIOS v2.07  ·  Caixa Sistemas Ltda.");
            tela.EscreverBoot("");
            yield return Esperar(0.45f);
            tela.EscreverBoot("Processador: K7  900 MHz");
            Tocar(SomProcedural.Bip(1000f, 0.12f), 0.5f);
            yield return Esperar(0.35f);

            // Memória contando, como nos PCs velhos.
            tela.EscreverBoot("Memória: 0 KB");
            const int total = 262144;
            float inicio = Time.time, duracao = 1.1f * ritmo;
            while (Time.time - inicio < duracao)
            {
                int kb = Mathf.RoundToInt(Mathf.Lerp(0, total, (Time.time - inicio) / duracao) / 1024f) * 1024;
                tela.TrocarUltimaLinha("Memória: " + kb + " KB");
                yield return null;
            }
            tela.TrocarUltimaLinha("Memória: " + total + " KB  OK");
            Progresso = 0.3f;
            yield return Esperar(0.3f);

            Tocar(SomProcedural.Disco(1.6f), 0.8f);
            tela.EscreverBoot("");
            tela.EscreverBoot("Detectando unidades...");
            yield return Esperar(0.55f);
            tela.EscreverBoot("  Primário mestre ....... DISCO 40 GB");
            yield return Esperar(0.35f);
            tela.EscreverBoot("  Primário escravo ...... CD-ROM");
            yield return Esperar(0.35f);
            tela.EscreverBoot("  Rede .................. nenhuma placa encontrada");
            Progresso = 0.6f;
            yield return Esperar(0.6f);
            tela.EscreverBoot("");
            tela.EscreverBoot("Último desligamento: há 2 anos, 3 meses");
            yield return Esperar(0.9f);
            tela.EscreverBoot("Iniciando a partir do disco");
            for (int i = 0; i < 3; i++)
            {
                yield return Esperar(0.3f);
                tela.TrocarUltimaLinha("Iniciando a partir do disco" + new string('.', i + 1));
            }
            yield return Esperar(0.4f);

            tela.MostrarLogo(
                "<size=120>A.I. BOX</size>\n\n" +
                "<color=#6b6a5e>sistema de inicialização</color>");
            Tocar(SomProcedural.Bip(880f, 0.08f), 0.4f);
            Progresso = 0.9f;
            yield return Esperar(1.4f);
            Terminar();
        }

        void Terminar()
        {
            Rodando = false;
            Progresso = 1f;
            AoTerminar?.Invoke();
        }

        void LigarZumbido()
        {
            if (zumbido == null || zumbido.isPlaying) return;
            if (zumbido.clip == null) zumbido.clip = SomProcedural.Zumbido();
            zumbido.loop = true;
            zumbido.Play();
        }

        void Tocar(AudioClip c, float volume)
        {
            if (som != null && c != null) som.PlayOneShot(c, volume);
        }

        WaitForSeconds Esperar(float s) => new WaitForSeconds(s * ritmo);
    }
}
