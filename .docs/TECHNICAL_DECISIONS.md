# SATW 2.0 · Quyết định kỹ thuật (TECHNICAL_DECISIONS)

## TD-01 · Chuỗi biên dịch & Runtime trên máy đích (P0)
- **Bối cảnh**: Máy Windows 11 x64 (`10.0.26300.0`) có sẵn `.NET Framework 4.8` (`csc.exe` tại `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`) và `winsqlite3.dll` trong `System32`. Không có `.NET SDK` (`dotnet --info` báo `No SDKs were found`), không có `MSBuild` trên PATH, không có `tesseract` và `iscc` trên PATH.
- **Phương án**:
  1. Giữ chuỗi biên dịch thuần `csc.exe` (C# 5, .NET Framework 4.8 x64, WPF/XAML, `winsqlite3.dll`) qua `build.ps1`, không phụ thuộc NuGet/SDK ngoài mạng.
  2. Tải cài .NET SDK + biên dịch nguyên khối OpenRPA từ nguồn ngoài.
- **Quyết định**: Chọn Phương án 1 làm lõi chạy thực tế của SATW 2.0, đồng thời giữ ranh giới `IWorkflowAdapter` (Adapter Pattern) để có thể gắn tiến trình OpenRPA tách biệt (out-of-process) khi môi trường có sẵn OpenRPA build riêng.
- **Lý do & Bằng chứng**: `.\build.ps1 -Test` biên dịch và chạy 24/24 phép kiểm trong < 3 giây hoàn toàn ngoại tuyến, không cần cài thêm SDK hay kéo gói ngoài.
- **Cách quay lui**: Khi máy cài đặt `.NET SDK` và OpenRPA, chỉ cần thêm lớp triển khai `IWorkflowAdapter` gọi OpenRPA CLI/IPC mà không sửa Domain/Application.

## TD-02 · Lược đồ SQLite v2 (`upgrade-v2.sql`)
- **Bối cảnh**: Kho hiện tại dùng `user_version = 1` (bảng `workflow`, `run`, `record`, `run_event`). Các mô-đun P2 (M07 KnowledgeStore, M11 TaskScheduler, M06 ReportBuilder) cần `user_version = 2`.
- **Quyết định**: Kiểm chứng `upgrade-v2.sql` trên bản sao độc lập trước khi tích hợp. Khi nâng cấp tự động trong runtime, luôn sao lưu tệp DB cũ trước khi chạy transaction `BEGIN IMMEDIATE ... PRAGMA user_version = 2; COMMIT;`.
- **Cách quay lui**: Khôi phục tệp sao lưu `.bak` trước khi nâng cấp.

## TD-03 · Thành phần OCR, PDF, Excel, Word ngoại tuyến
- **Bối cảnh**: Máy hiện tại không cài sẵn `tesseract.exe` hoặc NuGet packages (`PdfPig`, `ClosedXML`).
- **Quyết định**: Xây dựng các adapter chuẩn qua cổng `IDocumentReader`, `IOcrEngine`, `ITabularDataAdapter`:
  - Hỗ trợ đọc/ghi trực tiếp TXT, CSV, JSON, XML/SpreadsheetML/WordprocessingML (OpenXML chuẩn không cần thư viện ngoài) bằng .NET Framework 4.8 (`System.IO.Compression`, `System.Xml.Linq`).
  - Hỗ trợ gọi `tesseract.exe` cục bộ qua tiến trình con (CLI adapter) khi có sẵn binary + `vie`/`eng` traineddata, và trả lỗi rõ ràng (không giả lập âm thầm) khi thiếu binary trong luồng thật.
- **Cách quay lui**: Khi đóng gói bộ cài có kèm `tesseract.exe` và DLL bên thứ ba, chỉ cần thay/bổ sung adapter trong `Infrastructure`.

## TD-04 · Global Input Hook, DPI PerMonitorV2, AI HTTP Client & Đóng gói Inno Setup (2026-12-16)
- **Bối cảnh**: Cần hoàn thiện trải nghiệm desktop thực tế trên Windows x64 mà vẫn giữ chuỗi biên dịch thuần `csc.exe` (C# 5, .NET Framework 4.8, 0 phụ thuộc NuGet).
- **Quyết định**:
  1. `WindowsGlobalInputHook` dùng P/Invoke `SetWindowsHookEx` (`WH_MOUSE_LL`/`WH_KEYBOARD_LL`) với delegate `readonly` + finalizer tránh GC, lọc tiêu đề cửa sổ đích, chặn trường mật khẩu và phím dừng khẩn `Ctrl+Shift+F12`.
  2. Nhúng `src/Bootstrap/app.manifest` khai báo `PerMonitorV2` trực tiếp qua `/win32manifest:` trong `build.ps1`.
  3. `OnlineAiHttpClient` dùng `HttpWebRequest` tích hợp chặt `OnlinePolicy` + `ProviderRouter` + `SensitiveLogRedactor`, bắt buộc `https://` (chỉ cho phép `http://` với loopback) và dùng `CancellationTokenSource.CancelAfter` đảm bảo timeout async thực sự có hiệu lực.
  4. Chuẩn bị sẵn `tools/SATW-Setup.iss` (UTF-8 BOM, x64) và `OpenRpaCliAdapter` (out-of-process) để khi máy có `iscc` / `OpenRPA.exe` / `tesseract.exe` là có thể biên dịch bộ cài `.exe` và vận hành ngay.
- **Cách quay lui**: Gỡ `/win32manifest:` trong `build.ps1` hoặc thay adapter bằng bản triển khai khác qua giao diện `IWorkflowAdapter`/`IOcrEngine`.

## TD-05 · Tái định hướng lõi Quan sát → AI Đa phương thức → Thực thi 2 tầng (2026-12-16)
- **Bối cảnh**: Hướng phát triển SCR-02 theo tọa độ cứng (Desktop 2.1–2.2.3) dễ vỡ khi trang web thay đổi bố cục/cuộn trang và chưa giải quyết được bài toán cốt lõi: người dùng copy/chụp ảnh/đọc bài tập → gửi AI giải → tự động điền kết quả & nộp bài (Auto) hoặc dừng chờ kiểm tra (Manual).
- **Quyết định**:
  1. **Quan sát đa nguồn (Observe)**: Hỗ trợ 3 nguồn đầu vào trên cùng luồng M10: (a) Clipboard (văn bản & ảnh), (b) Chụp vùng màn hình / toàn cửa sổ bằng Win32 GDI + `PngBitmapEncoder` (không cần thư viện ngoài), (c) Đọc cấu trúc câu hỏi & phương án trực tiếp từ DOM qua Chrome Extension cục bộ.
  2. **AI Đa phương thức (Think)**: Mở rộng M08 (`OnlineAiHttpClient` + `StudyAiService`) hỗ trợ cả **Gemini API** (`generateContent` với `inlineData` ảnh PNG base64) và **OpenAI-compatible** (`/chat/completions` với `image_url` data URI), ép đầu ra JSON cấu trúc (danh sách câu hỏi, đáp án, giải thích, độ tin cậy) và kiểm soát chặt quyền `DataClass.Text` / `DataClass.Image` qua `OnlinePolicy`. Giữ tùy chọn Web AI dự phòng.
  3. **Thực thi 2 tầng (Act)**:
     - **Tầng 1 (Web Chrome/Edge)**: Bộ cầu nối `LocalBridgeServer` (`HttpListener` chỉ lắng nghe `http://127.0.0.1:<port>/` kèm token phiên cục bộ) kết nối với **Chrome Extension Manifest V3** (`extensions/satw-chrome-bridge/`) nạp trực tiếp vào trình duyệt Chrome bình thường đang đăng nhập sẵn. Extension đọc DOM câu hỏi/phương án, tự điền radio/checkbox/input/textarea theo nội dung văn bản (không phụ thuộc vị trí A/B/C/D hay tọa độ), và chỉ bấm nộp khi nhận lệnh đã qua `SubmissionGuard`.
     - **Tầng 2 (Desktop)**: Dùng `WindowsTargetProbe` + UI Automation + gửi phím/dán văn bản khi đích là ứng dụng Windows.
  4. **An toàn & Vai trò Macro**: Giữ 3 chế độ `Suggest` / `Manual` / `Auto` + đối chiếu `KnowledgeStore` (M07). SCR-02 Macro giữ nguyên làm công cụ phụ trợ cho tác vụ lặp cố định.
- **Cách quay lui**: Tắt `LocalBridgeServer` hoặc gỡ Chrome Extension; toàn bộ lõi offline và Macro SCR-02 vẫn hoạt động độc lập.
