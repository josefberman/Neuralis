#!/usr/bin/env bash
# Pull CC0 meshes from Git LFS and copy ThirdParty → Assets/Vendor.
# Safe to re-run. Unity import happens on the next Editor open / capture.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
REPO="$(cd "${ROOT}/../.." && pwd)"
cd "${REPO}"

if git lfs version >/dev/null 2>&1; then
  git lfs pull --include="apps/unity-client/ThirdParty/**"
else
  echo "git-lfs not found; assuming ThirdParty files are already present" >&2
fi

SRC="${ROOT}/ThirdParty"
DST="${ROOT}/Assets/Vendor"
if [[ ! -d "${SRC}" ]]; then
  echo "Missing ${SRC}" >&2
  exit 1
fi
mkdir -p "${DST}"
cp -a "${SRC}/." "${DST}/"
echo "Vendor meshes ready at ${DST}"
