#!/usr/bin/env bash
# Try WebGL, then Windows x64. Copies a successful WebGL build into apps/server/public.
set -euo pipefail
export PATH="${HOME}/.local/bin:${PATH}"
export UNITY_NON_INTERACTIVE=1
export UNITY_NO_BANNER=1

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
LOG="${UNITY_BUILD_LOG:-/tmp/unity-build.log}"
EDITOR_BIN="$(find "${HOME}/Unity/Hub/Editor" /opt/unity -name Unity -type f 2>/dev/null | head -n 1 || true)"
if [[ -z "${EDITOR_BIN}" ]]; then
  echo "Unity editor not found" >&2
  exit 2
fi

bash "${ROOT}/scripts/fetch-vendor.sh"
mkdir -p "${ROOT}/Builds" /opt/cursor/artifacts

run_build() {
  local method="$1"
  xvfb-run -a -s "-screen 0 1280x720x24" "${EDITOR_BIN}" \
    -batchmode \
    -nographics \
    -projectPath "${ROOT}" \
    -executeMethod "$method" \
    -quit \
    -logFile "${LOG}" && return 0
  return 1
}

if run_build Neuralis.Editor.BuildPlayer.WebGL; then
  echo "WEBGL_OK"
  ls -la "${ROOT}/../server/public" | head
  exit 0
fi
echo "WebGL build failed; see ${LOG}. Trying Windows x64…"
if run_build Neuralis.Editor.BuildPlayer.Win64; then
  echo "WIN64_OK"
  ls -la "${ROOT}/Builds/win64" | head
  exit 0
fi
echo "No player build produced. Log: ${LOG}"
exit 1
