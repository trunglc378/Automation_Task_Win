# SATW 2.0 · Kết quả kiểm thử (TEST_RESULTS)

## Lần chạy 1 · 2026-12-15 (P0 Baseline)
- **Commit**: `a987901` · **Kết quả**: **24/24 PASS**.

## Lần chạy 2 · 2026-12-15 (Lõi P0–P4)
- **Commit**: `765a556` · **Kết quả**: **60/60 PASS**.

## Lần chạy 3 · 2026-12-15 (Kiểm toán Multi-Agent, SQLite v2, JSON/XLSX, WPF 5 tab)
- **Commit**: `23cc1e3` · **Kết quả**: **93/93 PASS** · Báo cáo 5: 35 Pass / 22 Blocked / 31 NotRun.

## Lần chạy 4 · 2026-12-15 (Phủ 31/31 ca NotRun, Adapter Infrastructure, nối SqliteV2Store WPF)
- **Commit**: `19ddaee` · **Kết quả**: **130/130 PASS** · Báo cáo 5: 66 Pass / 22 Blocked / 0 NotRun.

## Lần chạy 5 · 2026-12-16 (Global Hook, Tài liệu/OCR UI, AI HTTP Client, Lịch nền, DPI PerMonitorV2, Inno Setup)
- **Môi trường**: Windows 11 x64 (`10.0.26300.0`), .NET Framework 4.8 (`csc.exe`, C# 5 `/warn:4`), `winsqlite3.dll` (System32).
- **Lệnh**: `.\tools\package-offline.ps1` (tự động gọi `.\build.ps1 -Test` và đóng gói offline tại `dist\SATW-2.0-win-x64`).
- **Kết quả tự động**: **136/136 PASS** (0 lỗi biên dịch, 0 cảnh báo, exit code 0) — bổ sung 6 ca mới trong `tests/Integration/V2FullFeatureChecks.cs`:
  - `HOOK-01`: `WindowsGlobalInputHook` lọc tiêu đề cửa sổ, bắt phím dừng khẩn `Ctrl+Shift+F12`, `Dispose()` an toàn.
  - `AIHTTP-01`, `AIHTTP-02`: `OnlineAiHttpClient` chặn Offline, chặn trả phí/không rõ giá khi ngân sách = 0, bắt buộc HTTPS trừ loopback, timeout async.
  - `OPENRPA-01`: `OpenRpaCliAdapter` báo lỗi tiếng Việt rõ ràng khi thiếu `OpenRPA.exe`.
  - `PACK-01`: `src/Bootstrap/app.manifest` (`PerMonitorV2`) và `tools/SATW-Setup.iss` (`x64compatible`, `Automation.exe`).
  - `WPF-V2-CONTROLS`: Xác minh 20 control V2 mới trên 6 tab `WorkflowsView.xaml`.
- **Tổng hợp đối chiếu 88 ca Báo cáo 5** (`.docs/Bao cao 5/Report5.1..5.4.csv`):
  - **66 Pass** | **22 Blocked** | **0 NotRun** | **0 Failed**.
- **Ghi chú trung thực**: 22 ca `Blocked` vẫn giữ nguyên vì máy phát triển chưa cài binary ngoài (`tesseract.exe` + `vie`/`eng`, `iscc` Inno Setup, `OpenRPA.exe`) và chưa nghiệm thu thủ công trên máy Windows sạch ngắt mạng.
