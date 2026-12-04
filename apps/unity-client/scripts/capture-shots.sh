#!/usr/bin/env bash
# Open the URP project, import vendor meshes, capture day/close-up/night shots.
set -euo pipefail
export PATH="${HOME}/.local/bin:${PATH}"
export UNITY_NON_INTERACTIVE=1
export UNITY_NO_BANNER=1

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
REPO="$(cd "${ROOT}/../.." && pwd)"
LOG="${UNITY_CAPTURE_LOG:-/tmp/unity-capture.log}"

EDITOR_BIN="$(find "${HOME}/Unity/Hub/Editor" /opt/unity -name Unity -type f 2>/dev/null | head -n 1 || true)"
if [[ -z "${EDITOR_BIN}" ]]; then
  echo "Unity editor not found" >&2
  exit 2
fi

mkdir -p /opt/cursor/artifacts "${ROOT}/Shots"
bash "${ROOT}/scripts/fetch-vendor.sh"

xvfb-run -a -s "-screen 0 1600x1000x24" "${EDITOR_BIN}" \
  -batchmode \
  -force-glcore \
  -projectPath "${ROOT}" \
  -executeMethod Neuralis.Editor.CaptureShots.Run \
  -quit \
  -logFile "${LOG}"

echo "Capture log: ${LOG}"
ls -la "${ROOT}/Shots" /opt/cursor/artifacts 2>/dev/null | head
