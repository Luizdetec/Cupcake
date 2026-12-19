#!/bin/bash
# Recompiles, enters Play mode on Porto and runs every check. Needs an Editor open on this project.
# Usage: Checks/run.sh            run everything
#        Checks/run.sh --bless    also rewrite Checks/golden.txt and Checks/meshes.txt from the current code
cd "$(dirname "$0")/.." || exit 1
project="$PWD"
fail() { echo "FALHOU: $1"; exit 1; }
ready() { unity status --until-ready --project-path "$project" >/dev/null 2>&1; }

Checks/lint.sh || fail "lint"
unity command editor.playmode stop >/dev/null 2>&1; ready
unity recompile --project-path "$project" >/dev/null 2>&1
ready
unity command console status --format json | grep -q '"compilationFailed":false' || {
    unity command console get -- --level error --tail 20; fail "compilação"; }
unity command script eval --code 'if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/Porto.unity") UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Porto.unity");' >/dev/null
unity command editor set_auto_tick >/dev/null
unity command editor.playmode set_run_in_background >/dev/null
unity command editor.playmode start >/dev/null; ready
unity command job wait -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 15 >/dev/null || fail "o jogo não avança"

status=0
for check in Combat Motion Juice Menus Bugs Feel Chapter; do
    if out=$(unity command script eval --file "Checks/$check.cs" --result-only -- --timeout 240 2>&1); then
        echo "ok      $check"
    else
        echo "FALHOU  $check"; echo "$out" | tail -5; status=1
    fi
done
for check in Golden Meshes; do
    file="Checks/$(echo "$check" | tr '[:upper:]' '[:lower:]').txt"
    out=$(unity command script eval --file "Checks/$check.cs" --result-only -- --timeout 240 2>&1 | sed 's/^"//; s/"$//; s/\\n/\n/g')
    if [ "$1" = "--bless" ]; then echo "$out" > "$file"; echo "gravado $check"
    elif [ "$out" = "$(cat "$file")" ]; then echo "ok      $check"
    else echo "FALHOU  $check"; diff <(echo "$out") "$file" | head -10; status=1; fi
done
errors=$(unity command console status --format json | grep -o '"consoleErrors":[0-9]*' | head -1)
[ "$errors" = '"consoleErrors":0' ] || { echo "FALHOU  console ($errors)"; unity command console get -- --level error --tail 10; status=1; }
unity command editor.playmode stop >/dev/null 2>&1
exit $status
