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
Assets/Resources/   Texturas, shaders e áudios carregados em tempo de execução
Assets/Scenes/      Cena principal (Porto.unity)
Art/                Fontes da arte e geradores de áudio e imagem
Checks/             Testes executados no Editor em modo Play
```

Arquivos principais em `Assets/Game/`:

- `CupcakeGame.cs`: laço principal, menus e troca de telas
- `Story.cs`: capítulos, missões e diálogos
- `Duel.cs` e `Swordplay.cs`: regras e golpes dos duelos
- `CatRig.cs` e `CatLocomotion.cs`: montagem e animação dos gatos
- `PortTown.cs` e `Promenade.cs`: a cidade e quem anda por ela
- `Hud.cs`: interface na tela

## Testes

Os scripts em `Checks/` rodam dentro do Editor, com o jogo em Play, pela Unity CLI:

```bash
unity command script eval --file Checks/Combat.cs
```

| Script | O que verifica |
| --- | --- |
| `Chapter.cs` | O capítulo inteiro, do cais ao embarque. Comece na tela de título com o save vazio. |
| `Combat.cs` | As regras de combate dos duelos |
| `Motion.cs` | A locomoção e as passadas dos gatos |
| `Juice.cs` | O impacto visual e sonoro dos golpes. Comece na tela de título com a mira manual. |

## Créditos

Criado por Luiz Estrella. Parte das ilustrações foi gerada com IA.

## Licença

[MIT](LICENSE).
