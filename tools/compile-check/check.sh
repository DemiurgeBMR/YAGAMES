#!/usr/bin/env bash
# Проверка компиляции C# без Unity. Нужен .NET SDK 8, curl и unzip.
set -euo pipefail
cd "$(dirname "$0")"

for tool in dotnet curl unzip; do
  if ! command -v "$tool" >/dev/null 2>&1; then
    echo "Ошибка: не найдена обязательная команда '$tool'." >&2
    exit 127
  fi
done

mkdir -p refs/engine refs/editor

if ! compgen -G "refs/engine/*.dll" >/dev/null || [ ! -f "refs/editor/UnityEditor.dll" ]; then
  tmp_dir="$(mktemp -d)"
  trap 'rm -rf "$tmp_dir"' EXIT

  echo "Загрузка эталонных сборок Unity из NuGet..."
  curl -fsSL -o "$tmp_dir/engine.nupkg" \
    https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg
  curl -fsSL -o "$tmp_dir/editor.nupkg" \
    https://api.nuget.org/v3-flatcontainer/unity3d.sdk/2021.1.14.1/unity3d.sdk.2021.1.14.1.nupkg

  mkdir -p "$tmp_dir/engine" "$tmp_dir/editor"
  unzip -qo "$tmp_dir/engine.nupkg" -d "$tmp_dir/engine"
  unzip -qo "$tmp_dir/editor.nupkg" -d "$tmp_dir/editor"

  cp "$tmp_dir"/engine/lib/netstandard2.0/*.dll refs/engine/
  cp "$tmp_dir"/editor/lib/UnityEditor.dll refs/editor/
  rm -rf "$tmp_dir"
  trap - EXIT
fi

for mode in Player Editor; do
  echo "=== Компиляция: $mode ==="
  log_file="$(mktemp)"
  if dotnet build CompileCheck.csproj -nologo -v minimal -p:Mode="$mode" >"$log_file" 2>&1; then
    cat "$log_file"
    rm -f "$log_file"
    echo "Успешно: $mode"
  else
    status=$?
    cat "$log_file" >&2
    rm -f "$log_file"
    echo "Ошибка: компиляция $mode завершилась с кодом $status." >&2
    exit "$status"
  fi
done

echo "Проверка компиляции завершена успешно."
