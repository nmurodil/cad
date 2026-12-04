#!/usr/bin/env bash
# Tugatilgan ishni GitHub'ga saqlaydi: git add -A + commit + push.
# Ishlatish: ./save.sh "feat: qisqa tavsif"
set -euo pipefail
cd "$(dirname "$0")"

message="${1:-}"
if [ -z "$message" ]; then
  echo "Xato: commit xabari kerak. Masalan: ./save.sh \"fix: o'lcham xatosi\""
  exit 1
fi

git add -A
if git diff --cached --quiet; then
  echo "Saqlash uchun o'zgarish yo'q."
  exit 0
fi

git commit -m "$message"
git push
echo "GitHub'ga saqlandi: $(git rev-parse --short HEAD) $message"
