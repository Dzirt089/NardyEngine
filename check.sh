#!/usr/bin/env bash
# Полная проверка репозитория: сборка, тесты, --smoke, --render. Любой сбой даёт ненулевой код возврата.
# Использование: ./check.sh [--restore] [--incremental] [--skip-tests] [--skip-render]
#   --restore      выполнить restore; без флага везде --no-restore
#   --incremental  не пересобирать с нуля (по умолчанию --no-incremental)
#   --skip-tests   пропустить dotnet test
#   --skip-render  пропустить --smoke и --render
set -euo pipefail
cd "$(dirname "$0")"

restore=0; incremental=0; skip_tests=0; skip_render=0
for arg in "$@"; do
  case "$arg" in
    --restore) restore=1 ;;
    --incremental) incremental=1 ;;
    --skip-tests) skip_tests=1 ;;
    --skip-render) skip_render=1 ;;
    *) echo "Неизвестный параметр: $arg" >&2; exit 2 ;;
  esac
done

restore_flag="--no-restore"
if [[ $restore -eq 1 ]]; then
  echo "== restore"
  dotnet restore NardyEngine.sln
  restore_flag=""
fi
build_flag="--no-incremental"
if [[ $incremental -eq 1 ]]; then build_flag=""; fi

echo "== build"
dotnet build NardyEngine.sln $restore_flag -m:1 $build_flag

if [[ $skip_tests -eq 1 ]]; then
  echo "== test: пропущено (--skip-tests)"
else
  # Тесты — по проектам, а не по решению: параллельные сборщики тестов на решении ловят гонку таймаута 60 с в UI-тестах.
  echo "== test: Nardy.Tests"
  dotnet test tests/Nardy.Tests/Nardy.Tests.csproj $restore_flag --no-build -m:1
  echo "== test: Nardy.App.Tests"
  dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj $restore_flag --no-build -m:1
fi

if [[ $skip_render -eq 1 ]]; then
  echo "== smoke/render: пропущено (--skip-render)"
else
  head="src/Nardy.App.Desktop/bin/Debug/net8.0/Nardy.App.Desktop.dll"
  mkdir -p artifacts
  echo "== smoke"
  dotnet "$head" --smoke
  echo "== render"
  dotnet "$head" --render artifacts/check.png
  test -s artifacts/check.png
fi
echo "ПРОВЕРКА ПРОЙДЕНА"
