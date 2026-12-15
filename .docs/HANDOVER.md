# SATW 2.0 · Bàn giao phiên làm việc (HANDOVER)

- **Cập nhật**: 2026-12-16
- **Giai đoạn hiện tại**: Hoàn thiện toàn bộ phần mã nguồn có thể tự chủ trên máy Windows x64 (Global Hook, 6 tab WPF, Tài liệu/OCR UI, AI HTTP Client, Lịch nền 30s, DPI `PerMonitorV2`, kịch bản Inno Setup `SATW-Setup.iss`, **136/136 phép kiểm tự động PASS**).
- **Đã hoàn thành mới nhất**:
  - **Win32 Global Hook (`SCR-02`)**: `src/Infrastructure/WindowsGlobalInputHook.cs` (`WH_MOUSE_LL`, `WH_KEYBOARD_LL`, phím dừng khẩn `Ctrl+Shift+F12`, lọc mật khẩu, delegate `readonly` + finalizer) nối trực tiếp vào `App.xaml.cs`, kèm nút Xóa quy trình.
  - **Tài liệu & OCR UI (`SCR-07/08`)**: Tab mới đọc `.docx`/`.txt` (`OpenXmlDocumentReader`), kiểm tra Regex & ngày (`DocumentIntake.ValidateDateField`), kiểm tra sẵn sàng `TesseractOcrEngine`.
  - **AI Online HTTP Client & Duyệt kế hoạch (`SCR-06`)**: `src/Infrastructure/OnlineAiHttpClient.cs` (bắt buộc HTTPS trừ loopback, timeout async qua `CancellationTokenSource`, redact bí mật, đi qua `OnlinePolicy` + `ProviderRouter`) và khung tạo/đánh giá/duyệt kế hoạch AI trên `SCR-06`.
  - **Lịch nền & Việc cá nhân (`SCR-11/12`)**: Lưu/đọc `personal_task` qua `SqliteV2Store`, dời hạn +1 ngày giữ lịch, `DispatcherTimer` 30 giây dọn dẹp sạch khi đóng cửa sổ.
  - **DPI & Đóng gói Offline**: `src/Bootstrap/app.manifest` (`PerMonitorV2`) nhúng trong `build.ps1`; `src/Infrastructure/OpenRpaCliAdapter.cs` (TD-01); `tools/SATW-Setup.iss` (UTF-8 BOM) và `tools/package-offline.ps1` tự gọi `iscc` nếu có.
- **Giới hạn & việc tiếp theo (22 ca Blocked phụ thuộc môi trường ngoài)**:
  - Cài `tesseract.exe` + `vie.traineddata`/`eng.traineddata`, cài `Inno Setup (iscc)` để biên dịch `SATW-Setup.iss` ra tệp cài đặt `.exe`, và thực hiện nghiệm thu thủ công trên máy Windows sạch ngắt mạng.
- **Lệnh tái hiện**:
  ```powershell
  .\build.ps1 -Test
  .\tools\package-offline.ps1
  .\bin\Automation.exe
  ```
