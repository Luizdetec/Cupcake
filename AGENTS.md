Antes de criar ou alterar jogabilidade, movimentação, combate, animações, efeitos, áudio ou menus, use a skill `craft-game-floors`. Se ela estiver ausente, peça autorização ao usuário antes de executar `unity skill install <client>`.

## Onde cada coisa mora

O conteúdo do jogo é dado em tabelas. Código novo lê a tabela; não compara "qual é" o rival, o gato ou o capítulo.

| Para adicionar | Mexa em | E em mais nada de |
| --- | --- | --- |
| Rival ou duelo | uma entrada em `Rivals` e nas listas `All` e `Arena` do mesmo arquivo (`Assets/Game/Rival.cs`). O gato dele precisa de `Armed` em `Cats/Look.cs`. A história só chega nele se um `Step` apontar para ele | `Duel.cs`, `Swordplay.cs`, `Hud/`, `CupcakeGame.cs` |
| Passo da história | uma entrada em `steps` (`Assets/Game/Story.cs`). `Chapter` só cresce no fim: o save guarda o número | `CupcakeGame.cs` |
| Vizinho | `Person` e uma entrada em `Townsfolk` (`Story.cs`) | `Promenade.cs` |
| Gato | `Cat` e uma entrada em `Looks` (`Cats/Look.cs`) | `Cats/Costume.cs`, se as peças já existem |
| Ação de luta | `Act` (`Duel.cs`) e a pose em `Cats/Cut.cs` | |
| Som | o clipe em `Assets/Resources/Clips` e o nome em `Sfx` (`Soundtrack.cs`) | |
| Tipo de golpe e seu impacto | uma linha em `Kinds` (`Swordplay.cs`) | |
| Opção do jogador | uma propriedade em `Settings.cs` e um item no menu em `CupcakeGame.cs` | |
| Tela de menu | um `Menu` com itens de rótulo e ação (`Menu.cs`) | `Hud/MenuPanel.cs` |
| Texto que cita uma tecla | `{Verbo}` ou um par em `Hint.cs` | |
| Parte nova do HUD | uma classe em `Assets/Game/Hud/`, feita com `Kit.cs` e criada em `Hud.cs` | |

Quem é dono de quê:

- `Duel.cs`, `Rival.cs` e `Footwork.cs` são as regras, a 60 passos por segundo. Não conhecem tela, som nem câmera.
- `Swordplay.cs` mostra um `Duel`. `Promenade.cs` é a cidade a pé. `CupcakeGame.cs` são as telas e as transições.
- `Settings.cs` e `Progress.cs` são os únicos que tocam em `PlayerPrefs`. `Controls.cs` é o único que lê dispositivos e aciona a vibração.

## Antes de entregar

Com o Editor aberto no projeto, rode `Checks/run.sh`. Ele passa o lint, recompila, entra em Play e roda todos os checks. Só entregue com todas as linhas em `ok`.

- `Checks/lint.sh` barra os atalhos que as tabelas substituíram. Se ele reclamar, siga a mensagem; não abra exceção na regra.
- `Checks/golden.txt` é o traço das regras do duelo e `Checks/meshes.txt` o das malhas e poses. Uma refatoração não muda nenhum dos dois. Se a mudança for intencional, rode `Checks/run.sh --bless` e diga no commit quais linhas mudaram e por quê.
- Bug corrigido ganha um caso em `Checks/Bugs.cs` que falhava antes. Comportamento novo ganha um caso em `Checks/Feel.cs` ou `Checks/Menus.cs`.
- Um check afirma o que o jogador vê ou ouve. Não mude o que um check afirma para fazê-lo passar. Quando o comportamento muda de propósito (um item novo no menu, por exemplo), atualize o check no mesmo commit e diga por quê.
