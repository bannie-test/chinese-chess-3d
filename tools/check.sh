#!/usr/bin/env bash
# Kiểm tra trước khi đẩy code. Dừng ở lỗi đầu tiên.
#  1. Test lõi luật, mỹ phẩm, bố cục giao diện (dotnet test).
#  2. Biên dịch thử mã Unity và mã Editor (cảnh báo = lỗi).
#  3. Kiểm đủ ảnh trong Resources, tên đúng quy ước "<tên>.bytes" (một dấu chấm), đủ .meta (cả src/ là gói UPM).
#  4. Phông: số đo chữ trong FontMetrics.cs khớp file phông; mọi ký tự trong chuỗi giao diện đều có trong phông.
#  5. Vẽ ảnh xem trước các màn ở 4 cỡ màn vào artifacts/ui-preview/ rồi báo chữ tràn khung.
#  6. Bản web: biên dịch (cảnh báo = lỗi), chạy máy chủ thử, bấm qua mọi màn trong Chromium không giao diện
#     ở cỡ máy tính và điện thoại (tools/web_smoke.js), ảnh chụp vào artifacts/web-smoke/. Bỏ qua: SKIP_WEB=1.
# Cần: .NET SDK, Python 3 có Pillow và fontTools; bước 6 cần Node.js và Playwright có Chromium.
# Phần không làm được ở đây: chạy thật trong Unity Editor. Sau khi script này qua, vẫn mở Unity,
# chạy menu "Dân Gian > Kiểm tra tài nguyên" và bấm Play.
set -euo pipefail
cd "$(dirname "$0")/.."

echo "== 1/6 dotnet test"
dotnet test --nologo -v q 2>&1 | grep -E "Passed!|Failed!|error" ; test "${PIPESTATUS[0]}" -eq 0

echo "== 2/6 biên dịch thử mã Unity + Editor"
dotnet build tools/UnityEditorCheck/UnityEditorCheck.csproj -c Release --nologo -v q 2>&1 | grep -E "error|warning|Build succeeded" | sort -u
test "${PIPESTATUS[0]}" -eq 0

echo "== 3/6 tài nguyên"
bad=$(find unity/Assets/DanGian/Resources -name "*.*.bytes" | head -5)
if [ -n "$bad" ]; then echo "Tên tài nguyên sai quy ước (Resources.Load không nạp được):"; echo "$bad"; exit 1; fi
missing=$( { find unity/Assets/DanGian/Resources unity/Assets/DanGian/Scripts unity/Assets/DanGian/Editor -type f ! -name "*.meta"
  find src -name "*.cs" -not -path "*/bin/*" -not -path "*/obj/*"; } | while read -r f; do [ -f "$f.meta" ] || echo "$f"; done)
if [ -n "$missing" ]; then echo "Thiếu file .meta:"; echo "$missing"; exit 1; fi
echo "tên và .meta: ổn"

echo "== 4/6 phông"
python3 -I tools/font_metrics.py --check
python3 -I tools/check_glyphs.py

echo "== 5/6 ảnh xem trước giao diện"
mkdir -p artifacts/ui-preview
dotnet run --project tools/UiPreview -- artifacts/ui-preview/ui.json
python3 -I tools/render_ui_preview.py artifacts/ui-preview/ui.json artifacts/ui-preview

echo "== 6/6 bản web"
if [ "${SKIP_WEB:-0}" = "1" ]; then
  echo "bỏ qua (SKIP_WEB=1)"
else
  dotnet build web/DanGian.Web/DanGian.Web.csproj --nologo -v q 2>&1 | grep -E "error|warning|Build succeeded" | sort -u
  test "${PIPESTATUS[0]}" -eq 0
  port=5187
  dotnet run --no-build --project web/DanGian.Web --urls "http://127.0.0.1:$port" > artifacts/web-server.log 2>&1 &
  server=$!
  trap 'kill $server 2>/dev/null || true' EXIT
  for _ in $(seq 60); do curl -sf "http://127.0.0.1:$port/" > /dev/null && break; sleep 1; done
  node tools/web_smoke.js "http://127.0.0.1:$port/" artifacts/web-smoke
  kill $server 2>/dev/null || true
fi
echo "XONG: mọi bước đều qua."
