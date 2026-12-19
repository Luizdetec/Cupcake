#!/bin/bash
# Structural rules for Assets/Game. Each rule names the file that owns the thing it guards.
cd "$(dirname "$0")/.." || exit 1
status=0
rule() { # rule <description> <pattern> <allowed files regex>
    local hits
    hits=$(grep -rnE "$2" Assets/Game --include='*.cs' | grep -vE "^Assets/Game/($3):" )
    if [ -n "$hits" ]; then echo "lint: $1"; echo "$hits" | head -8; status=1; fi
}
exit $status
