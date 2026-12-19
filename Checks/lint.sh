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
rule "ação, sinal ou som escrito como texto: use Act ou Cue (Duel.cs) ou Sfx (Soundtrack.cs)" '"[a-z]+"' '^$' 'PlayerPrefs\.|= Loop\(owner, "'
exit $status
