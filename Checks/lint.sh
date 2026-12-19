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
# What differs per chapter step lives in the Story.cs table. Comparing or switching on a Chapter elsewhere brings back the scattered switches.
rule "capítulo comparado fora da tabela: leia o campo do Step (Story.cs)" '(==|!=|<|>|\b(is|or|and|not|case))\s*Chapter\.[A-Z]|Chapter\.[A-Z]\w*\s*(==|!=|<|>|=>|\b(or|and)\b)' 'Story\.cs'
exit $status
