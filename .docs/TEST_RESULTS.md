# SATW 2.0 · Kết quả kiểm thử (TEST_RESULTS)

## Lần chạy 1 · 2026-12-15 (P0 Baseline)
- **Commit**: `a987901` · **Kết quả**: **24/24 PASS**.

## Lần chạy 2 · 2026-12-15 (Lõi P0–P4)
- **Commit**: `765a556` · **Kết quả**: **60/60 PASS**.

## Lần chạy 3 · 2026-12-15 (Kiểm toán Multi-Agent, khắc phục chênh lệch & cập nhật Báo cáo 5)
- **Môi trường**: Windows 11 x64 (`10.0.26300.0`), .NET Framework 4.8 (`csc.exe`, C# 5 `/warn:4`), `winsqlite3.dll` (System32).
- **Lệnh**: `.\build.ps1 -Test`
- **Kết quả tự động**: **93/93 PASS** (0 lỗi biên dịch, 0 cảnh báo, exit code 0).
- **Tổng hợp đối chiếu 88 ca Báo cáo 5** (`.docs/Bao cao 5/Report5.1..5.4.csv`):
  - `Report5.1_Unit.csv` (18 ca): **14 Pass** | 0 Blocked | 4 NotRun
  - `Report5.2_Integration.csv` (15 ca): **9 Pass** | 0 Blocked | 6 NotRun
  - `Report5.3_System.csv` (47 ca): **12 Pass** | 14 Blocked | 21 NotRun
  - `Report5.4_Acceptance.csv` (8 ca): **0 Pass** | 8 Blocked | 0 NotRun
  - **Tổng 88 ca**: **35 Pass** | **22 Blocked** | **31 NotRun** | **0 Failed**.
- **Ghi chú trung thực**: 22 ca `Blocked` do thiếu môi trường/binary ngoài (`tesseract.exe` + `vie`/`eng`, `Inno Setup`, OpenRPA, máy sạch ngắt mạng, kiểm thử tương tác đa DPI/ứng dụng đích thật). Không gán `Pass` từ thiết kế.
