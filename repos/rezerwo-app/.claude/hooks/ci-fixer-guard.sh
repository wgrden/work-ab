#!/usr/bin/env bash
set -euo pipefail
payload=$(cat)
path=$(jq -r '.tool_input.file_path // empty' <<<"$payload" | tr '\\' '/')
case "$path" in
  */.github/*|*/.claude/*|*/rezerwo-e2e/*|*/tests/*|*/test/*|*/__tests__/*|\
  *.test.*|*.spec.*|*Tests.cs|*/vitest.config.*|*/playwright.config.*|\
  */package.json|*/package-lock.json|*.csproj|*.sln|*/global.json)
    echo "ci-fixer zmienia tylko kod aplikacji. Plik $path to test, workflow albo konfiguracja. Zatrzymaj się i opisz przeszkodę." >&2
    exit 2 ;;
esac
exit 0
