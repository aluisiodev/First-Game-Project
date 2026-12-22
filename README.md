# A.I. BOX

Protótipo de um jogo de terror psicológico em primeira pessoa, feito na Unity.

É 2031. Você trabalha de casa, num apartamento no 22º andar, e no quarto há um computador velho com uma IA presa dentro dele: a "caixa". Durante a noite você divide o tempo entre o trabalho remoto no notebook, as conversas com a IA no terminal do PC antigo e os cuidados com a própria cabeça (remédio, cigarro, sono). Às 6 ou 7 da manhã o personagem desmaia de cansaço e o dia seguinte começa. As escolhas de cada noite levam a finais diferentes.

> Projeto pessoal em andamento. Ainda não é um jogo completo: é o protótipo do quarto, do primeiro ciclo de dias e do menu.

## O que já existe

- **O quarto:** apartamento no 22º andar com cozinha, banheiro, cama, TV, videogame, impressora 3D e uma mesa com o notebook do trabalho e o PC da IA.
- **Telas de verdade nos modelos:** o notebook, o terminal da IA e a TV mostram interfaces que funcionam dentro do mundo 3D, sem trocar para uma tela à parte.
- **Notebook do trabalho (aluOS):** chat da equipe, chamadas de vídeo, chamados com pequenos puzzles de código em JavaScript (interpretados com Jint) e um navegador com sites fictícios.
- **Terminal da IA:** conversa com a IA que vive no PC antigo, com respostas que mudam conforme o dia e as escolhas.
- **Tempo e estado do personagem:** relógio do jogo (0,2 minuto de jogo por segundo real), cansaço, psicose e desmaio no fim da noite.
- **Menu diegético:** o jogo começa olhando o quarto da porta. O PC velho liga, faz o boot "BOX/BIOS" e mostra o menu no próprio monitor de tubo. Novo Jogo leva a câmera até os olhos do personagem.
- **Visual:** render em baixa resolução com paleta reduzida, no estilo dos jogos de PS1, e luz de abajur e de monitor no quarto escuro.
- **Sons gerados em código:** estalos, zumbido do tubo, disco e bipes, sem arquivos de áudio.

## Controles

| Ação | Tecla |
| --- | --- |
| Andar | WASD |
| Olhar | Mouse |
| Correr | Shift |
| Usar / interagir | E |
| Sair de uma tela, soltar o mouse | Esc |
| Menu no monitor | Setas, Enter e Esc (ou mouse) |
| Terminal do notebook | Enter roda, setas ↑ ↓ percorrem o histórico, Tab completa |
| Peep Studio (IDE do notebook) | F5 executa (só no DEV mode), Tab insere 2 espaços |

Atalhos de teste no protótipo: **F8** avança uma hora e **F9** encerra o dia.

## Como abrir

1. Instale a **Unity 6000.7.1f1** pelo Unity Hub (com o Universal Render Pipeline, que já vem no projeto).
2. Clone o repositório e abra a pasta no Unity Hub.
3. No menu da Unity, rode **AI-Box > Gerar quarto protótipo**. Isso monta a cena `Assets/Scenes/Quarto_Prototipo.unity` a partir do código.
4. Abra essa cena e aperte Play.

O quarto inteiro é construído por um script de editor (`Assets/AIBox/Editor/QuartoPrototipoBuilder.cs`). Para mudar a cena, altere o script e gere de novo, em vez de editar a cena à mão.

## Organização

```
Assets/AIBox/
  Editor/        gerador do quarto, testes automáticos e captura de vistas
  Scripts/       jogo: personagem, objetos do quarto, telas e efeito de pixel
    Jogo/        estado do jogo, roteiros dos dias, chat, IA, sites e interface
    Menu/        menu diegético: câmera, luz, boot do PC e menu no monitor
    Trabalho/    chamados e puzzles de código do notebook
    Teste/       roteiro que joga sozinho para os testes automáticos
  Resources/     fontes e imagens carregadas em tempo de execução
  Texturas/      texturas do quarto, pôsteres, retratos e jornal
  Shaders/       paleta de cores do efeito de pixel
  Plugins/       Jint e Acornima (JavaScript dos chamados)
Ferramentas/     scripts Python que desenham os pôsteres e retratos em pixel art
```

## Testes automáticos

Em **AI-Box > Teste automático** há roteiros que jogam sozinhos e chegam a cada final (A a E), tirando fotos e registrando um log em `Capturas/teste/`. Essa pasta fica fora do Git.

## Créditos e licenças

- **Ideia e direção:** Aluísio.
- **Motor:** Unity 6 (URP).
- **Fontes** (SIL Open Font License): [Pixelify Sans](https://fonts.google.com/specimen/Pixelify+Sans), [Workbench](https://fonts.google.com/specimen/Workbench), [DotGothic16](https://fonts.google.com/specimen/DotGothic16) e [VT323](https://fonts.google.com/specimen/VT323). A Workbench foi fixada numa única variação e a DotGothic16 foi reduzida aos caracteres latinos.
- **Texturas de superfície:** [Poly Haven](https://polyhaven.com), CC0 (lista em `Assets/AIBox/Texturas/Superficies/CREDITOS.txt`).
- **Bibliotecas:** [Jint](https://github.com/sebastienros/jint) (BSD 2-Clause) e [Acornima](https://github.com/adams85/acornima) (BSD 3-Clause), listadas em `Assets/AIBox/Plugins/LICENCAS.txt`.
- Pôsteres e retratos são pixel art gerada pelos scripts em `Ferramentas/`. Jornal e mascote também foram desenhados para o projeto. Não há imagens de terceiros com direitos reservados. Sons são gerados em código.

Feito só com ferramentas gratuitas.
