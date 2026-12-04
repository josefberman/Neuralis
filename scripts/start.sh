#!/usr/bin/env bash
# One-command Neuralis server (owner token printed on first start).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
export PATH="${HOME}/.local/bin:$PATH"
if ! command -v pnpm >/dev/null 2>&1; then
  echo "pnpm is required" >&2
  exit 1
fi
if [[ ! -d node_modules ]]; then
  pnpm install
fi
mkdir -p apps/server/data apps/server/public
exec pnpm --filter @neuralis/server start
