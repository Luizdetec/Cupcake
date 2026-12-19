<p align="center">
  <img src="Assets/Settings/Cupcake.png" alt="Cupcake, a gata espadachim" width="220">
</p>

<h1 align="center">Cupcake</h1>

<p align="center">
  Um jogo de aventura e esgrima com gatos, feito em Unity.<br>
  Beta 0.2 · Primeiro capítulo completo
</p>

---

Cupcake quer comprar a *Sardinha*, o barco do Tito, mas só tem doze coroas e uma bússola que aponta pra padaria. O barco custa novecentas, que é justamente o prêmio do torneio de esgrima de Porto Ronrom.

Então ela precisa se inscrever com o Capitão Bento, treinar com a Mestra Bruma e passar pelas quartas, pela semifinal e pela Final das Nove Vidas antes de zarpar.

## O que tem no jogo

- **Porto Ronrom:** uma cidade portuária para explorar, com cais, praça, pátio, mercado e vizinhos.
- **Duelos em tempo real:** ataque automático, esquiva, estocada, giro e técnicas em sequência.
- **Quatro rivais:** Lila, a Veloz; Balu do Forno; Capitão Bento; e Mestra Bruma.
- **Tudo em código:** os gatos são montados e animados por código, sem modelos importados. Parte dos efeitos sonoros sai de um script em Python (`Art/foley.py`).
- **Opções de acessibilidade:** mira automática e redução de flashes.

## Controles

| Ação | Teclado e mouse | Controle |
| --- | --- | --- |
| Mover | `WASD` ou setas | Analógico esquerdo |
| Mirar | Mouse | Analógico esquerdo |
| Interagir / confirmar | `E`, `Enter` ou clique | `A` / `✕` |
| Esquivar | `Shift` ou botão direito | `B` / `◯` |
| Estocada | `J` ou `Q` | `X` / `□` |
| Giro | `K` ou `R` | `Y` / `△` |
| Pular | `Espaço` ou `F` | `RB` / `R1` |
| Menu | `Esc` | `Start` |
| Voltar nos menus | `Esc` | `B` / `◯` |

## Como rodar

1. Instale o **Unity 6000.7.0f1** pelo Unity Hub.
2. Clone o repositório:
   ```bash
   git clone https://github.com/Luizdetec/Cupcake.git
   ```
3. No Unity Hub, clique em **Add project from disk** e escolha a pasta `Cupcake`.
4. Abra a cena `Assets/Scenes/Porto.unity` e aperte **Play**.

O projeto usa URP e o Input System. Os pacotes são baixados automaticamente na primeira abertura.

## Estrutura

```
Assets/Game/        Código do jogo (namespace Mare)
Assets/Game/Cats/   Montagem, visual e animação dos gatos
Assets/Game/Town/   Peças da cidade e o traçado de Porto Ronrom
Assets/Game/Hud/    Interface na tela, uma classe por parte
Assets/Resources/   Texturas, shaders e áudios carregados em tempo de execução
Assets/Scenes/      Cena principal (Porto.unity)
Art/                Fontes da arte e geradores de áudio e imagem
Checks/             Testes executados no Editor em modo Play
```

O conteúdo fica em tabelas, e o resto do código lê delas:

- `Rival.cs`: cada duelo, com vida, golpes, regras e dicas
- `Story.cs`: os passos do capítulo, os diálogos e os vizinhos
- `Cats/Look.cs`: o visual de cada gato
- `Hint.cs`: o nome de cada comando no teclado e no controle

Arquivos principais em `Assets/Game/`:

- `CupcakeGame.cs`: as telas e a troca entre elas
- `Duel.cs` e `Swordplay.cs`: as regras dos duelos e como eles aparecem
- `Promenade.cs` e `Town/PortTown.cs`: a cidade a pé e o que há nela
- `Cats/CatRig.cs` e `Cats/CatLocomotion.cs`: a animação dos gatos
- `Settings.cs` e `Progress.cs`: as opções e o save

`AGENTS.md` diz onde mexer para adicionar um rival, um gato, um passo da história ou uma opção.

## Testes

Com o Editor aberto no projeto, um comando passa o lint, recompila, entra em Play e roda tudo:

```bash
Checks/run.sh
```

| Script | O que verifica |
| --- | --- |
| `lint.sh` | Regras de estrutura: nada de nomes soltos em texto nem comparações que as tabelas substituíram |
| `Combat.cs` | As regras de combate dos duelos |
| `Motion.cs` | A locomoção e as passadas dos gatos |
| `Juice.cs` | Avisos clicáveis, pausa, acessibilidade e mira nos duelos |
| `Menus.cs` | Os itens de cada menu e as dicas que seguem o teclado ou o controle |
| `Bugs.cs` | Um caso para cada bug já corrigido |
| `Feel.cs` | Conforto dos menus, diálogo, áudio e vibração |
| `Chapter.cs` | O capítulo inteiro, do cais ao embarque |
| `Golden.cs` | O traço de 45 duelos, comparado com `golden.txt` |
| `Meshes.cs` | As malhas e poses dos gatos e da cidade, comparadas com `meshes.txt` |

Os checks começam na tela de título com o save do Editor vazio. `Checks/run.sh --bless` regrava `golden.txt` e `meshes.txt` quando a mudança é intencional.

## Créditos

Criado por Luiz Estrella. Parte das ilustrações foi gerada com IA.

## Licença

[MIT](LICENSE).
