#!/usr/bin/env bash
# Install Unity 6 LTS (headless Linux editor), sign in, activate Personal, create the URP project.
# Requires UNITY_EMAIL (env) and UNITY_PASSWORD (secret). Never echo the password.
set -euo pipefail
export PATH="${HOME}/.local/bin:${PATH}"
export UNITY_NON_INTERACTIVE=1
export UNITY_NO_BANNER=1

log() { printf '%s\n' "$*"; }

if [[ -z "${UNITY_EMAIL:-}" || -z "${UNITY_PASSWORD:-}" ]]; then
  log "UNITY_EMAIL and/or UNITY_PASSWORD are not set."
  log "Cursor injects cloud-agent secrets only when a run starts. Re-launch an agent after adding them."
  exit 2
fi

if ! command -v unity >/dev/null 2>&1; then
  log "Installing Unity CLI…"
  curl -fsSL https://unity.com/install.sh | bash
  export PATH="${HOME}/.local/bin:${PATH}"
fi

log "Unity CLI $(unity --version 2>/dev/null || true)"
log "Account: $( [[ -n ${UNITY_EMAIL} ]] && printf 'email set (%s chars)' "${#UNITY_EMAIL}" )"
log "Password: set (${#UNITY_PASSWORD} chars)"

EDITOR_VERSION="${UNITY_EDITOR_VERSION:-6000.3.30f1}"
# Unity 6 LTS has no separate "headless" Linux editor; xvfb drives the regular one.
log "Installing editor ${EDITOR_VERSION} (Linux editor; WebGL module optional)…"
unity install "${EDITOR_VERSION}" -y --accept-eula || true
unity install-modules "${EDITOR_VERSION}" -m webgl -y --accept-eula --cm || true

EDITOR_BIN="$(unity editors --format json 2>/dev/null | python3 -c '
import json,sys
try:
    d=json.load(sys.stdin)
except Exception:
    sys.exit(0)
items=d.get("data",{}).get("items") or d.get("data") or []
if isinstance(items, dict):
    items=items.get("editors") or items.get("items") or []
for it in items if isinstance(items, list) else []:
    path=it.get("executable") or it.get("path") or it.get("editorPath")
    if path:
        print(path)
        break
' || true)"

if [[ -z "${EDITOR_BIN}" ]]; then
  EDITOR_BIN="$(find "${HOME}/Unity/Hub/Editor" /opt/unity -name Unity -type f 2>/dev/null | head -n 1 || true)"
fi
log "Editor binary: ${EDITOR_BIN:-not found}"

if [[ -n "${EDITOR_BIN}" ]]; then
  log "Activating Unity ID via editor username/password (log at /tmp/unity-login.log)…"
  xvfb-run -a "${EDITOR_BIN}" -batchmode -nographics -quit \
    -username "${UNITY_EMAIL}" -password "${UNITY_PASSWORD}" \
    -logfile /tmp/unity-login.log || true
fi

log "Activating Unity Personal…"
unity license activate --personal --accept-eula --verbose || true
unity license status --format json || true

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
if [[ ! -f "${ROOT}/ProjectSettings/ProjectVersion.txt" ]]; then
  log "Creating local URP project (no Unity Cloud)…"
  unity projects create NeuralisVillage --no-cloud --editor-version "${EDITOR_VERSION}" --path "${ROOT}" || \
    unity projects create "${ROOT}" --no-cloud --editor-version "${EDITOR_VERSION}" || true
fi

log "Vendor meshes live in ThirdParty/. Copy or move them into Assets/Vendor after the first Editor import."
log "Done. Next: open ${ROOT} in the Editor, assign KayKit prefabs on TownBuilder, enter Play Mode against ws://127.0.0.1:8787/ws"
