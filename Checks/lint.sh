#!/bin/bash
# Structural rules for Assets/Game. Each rule names the file that owns the thing it guards.
cd "$(dirname "$0")/.." || exit 1
status=0
rule() { # rule <description> <pattern> <allowed files regex> [allowed lines regex]
    local hits
    hits=$(grep -rnE "$2" Assets/Game --include='*.cs' | grep -vE "^Assets/Game/($3):" | grep -vE "${4:-^$}")
    if [ -n "$hits" ]; then echo "lint: $1"; echo "$hits" | head -8; status=1; fi
}
# PlayerPrefs keys and the music loops in Soundtrack are the only lower-case names that stay strings.
rule "ação, sinal ou som escrito como texto: use Act ou Cue (Duel.cs) ou Sfx (Soundtrack.cs)" '"[a-z]+"' 'Settings\.cs|Progress\.cs' '= Loop\(owner, "'
# Options live in Settings.cs and the save in Progress.cs. A key read anywhere else drifts from the one that writes it.
rule "PlayerPrefs fora do dono: use Settings (Settings.cs) ou Progress (Progress.cs)" 'PlayerPrefs\.' 'Settings\.cs|Progress\.cs'
# What differs per duel lives in Rival.cs as data. Branching on a duel number brings back the switches it replaced.
rule "duelo escolhido por número: leia o campo do Rival (Rival.cs)" '\b[Rr]ound\b *(==|!=|<=|>=|<|>|switch\b)' '^$'
# Asking which rival this is, is the duel number again under another name. Give Rival a field with a neutral default.
rule "rival comparado pela identidade: leia um campo do Rival (Rival.cs)" '(==|!=|\b(is|or|and|not|case))\s*Rivals\.[A-Z]|Rivals\.[A-Z]\w*\s*(==|!=|=>|\b(or|and)\b)' '^$'
# What differs per chapter step lives in the Story.cs table. Comparing or switching on a Chapter elsewhere brings back the scattered switches.
rule "capítulo comparado fora da tabela: leia o campo do Step (Story.cs)" '(==|!=|<=|>=|<|>|\b(is|or|and|not|case))\s*Chapter\.[A-Z]|Chapter\.[A-Z]\w*\s*(==|!=|<=|>=|<|>|=>|\b(or|and)\b)' 'Story\.cs'
# What differs per cat lives in the Cats/Look.cs table. Comparing or switching on a Cat elsewhere brings back the scattered branches.
rule "gato comparado fora da tabela: leia o campo do Look (Cats/Look.cs)" '(==|!=|\b(is|or|and|not|case))\s*Cat\.[A-Z]|Cat\.[A-Z]\w*\s*(==|!=|=>|\b(or|and)\b)' 'Cats/Look\.cs'
# Control names live in the Hint.cs table. A name typed into a sentence keeps the old key after a rebinding.
rule "nome de controle escrito no texto: use {Verbo} ou Hint.Key (Hint.cs)" '"[^"]*\b(Shift|WASD|setas|Enter|Esc|Espaço|Start|RB|[Aa]nalógico|botão (direito|esquerdo)|[Cc]lique (direito|esquerdo))\b' 'Hint\.cs'
# Hint.cs picks the wording, Controls.cs detects the device and the HUD parts that show keys redraw keycaps and mouse icons when it changes.
rule "UsingPad lido fora do dono: escreva o texto com Hint (Hint.cs)" '\bUsingPad\b' 'Hint\.cs|Controls\.cs|Hud/(PortHud|BattleHud|ActionCue)\.cs'
# Rumble in Controls.cs starts and stops the gamepad's motors. A motor driven anywhere else keeps buzzing through a pause or with reduced motion.
rule "motor do controle acionado fora do dono: use Rumble (Controls.cs)" '\b(SetMotorSpeeds|ResetHaptics|PauseHaptics|ResumeHaptics)\b' 'Controls\.cs'
exit $status
