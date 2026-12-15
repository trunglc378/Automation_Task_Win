# HƯỚNG DẪN SỬ DỤNG PHẦN MỀM SATW 2.0
## TRỢ LÝ TỰ ĐỘNG HÓA MÁY TÍNH TRÊN WINDOWS (BÁO CÁO 6)

| Thông tin tài liệu | Chi tiết |
|---|---|
| **Tên sản phẩm** | SATW 2.0 — Trợ lý tự động hóa máy tính trên Windows (`Automation.exe`) |
| **Phiên bản tài liệu** | 2.0 (Đồng bộ mã nguồn thực tế commit `23cc1e3`) |
| **Ngày ban hành** | 15/12/2026 |
| **Nền tảng mục tiêu** | Windows 10/11 x64, .NET Framework 4.8, WPF/XAML, `winsqlite3.dll` |
| **Đối tượng sử dụng** | Người dùng cuối (cán bộ nghiệp vụ), chuyên viên triển khai và kỹ thuật viên hỗ trợ |
| **Mức độ kiểm chứng** | 93/93 phép kiểm tự động PASS (`.\build.ps1 -Test`) |

---

## CHƯƠNG 1 · TỔNG QUAN VỀ PHẦN MỀM SATW 2.0

### 1.1. Mục đích của phần mềm
**SATW 2.0 (Smart Automation Task for Windows)** là phần mềm trợ lý tự động hóa thao tác cá nhân trên máy tính Windows, giúp người dùng giảm bớt công việc lặp lại khi xử lý văn bản, bảng dữ liệu, quy trình thao tác cửa sổ, kho kiến thức và sao lưu dữ liệu.

### 1.2. Các nguyên tắc vận hành cốt lõi
Phần mềm được thiết kế xoay quanh 6 nguyên tắc an toàn bắt buộc:

1. **Ngoại tuyến là mặc định (Offline-by-Default)**: Mọi chức năng xử lý văn bản, quản lý quy trình, kho kiến thức, lập báo cáo và sao lưu đều hoạt động bình thường khi ngắt Internet. Phần mềm không tự thay đổi cấu hình mạng Windows.
2. **Một máy – một người tại một thời điểm**: Cài đặt độc lập theo hồ sơ người dùng Windows hiện hành (`%LOCALAPPDATA%\SATW`). Không yêu cầu đăng nhập tài khoản SATW, không dùng máy chủ quản trị tập trung.
3. **Bảo toàn tuyệt đối tệp gốc**: Mọi thao tác đọc, tìm kiếm, trích xuất hay tạo bản làm việc đều **không ghi đè** dữ liệu nguồn; kết quả luôn được lưu sang thư mục mới hoặc bản sao đổi tên tự động.
4. **Độc quyền điều khiển máy tính (`DesktopLease`)**: Tại một thời điểm chỉ cho phép **duy nhất một** tác vụ giữ quyền điều khiển desktop (chạy lô hoặc ghi thao tác) để tránh tranh chấp chuột/bàn phím.
5. **Không thu thập mật khẩu & không phát sinh chi phí AI ngoài ý muốn**: Bộ ghi thao tác tự động bỏ qua các ô mật khẩu và trường nhạy cảm (`password`, `matkhau`, `otp`, `pin`, `token`, `secret`...). Ngân sách API AI mặc định bằng **0**; mọi nhà cung cấp trả phí hoặc không rõ giá đều bị chặn khi ngân sách bằng 0.
6. **Chống trùng lặp khi gián đoạn**: Tiến độ từng bản ghi được lưu bền vững trong SQLite trước và sau bước ghi. Khi gặp tạm dừng, dừng khẩn hoặc sự cố giữa chừng, hệ thống không tự chạy lại các bản ghi chưa rõ kết quả (`IN_FLIGHT` / `UNKNOWN`) khi chưa đối chiếu.

### 1.3. Giới hạn phạm vi hiện hành
Để sử dụng đúng kỳ vọng, người dùng cần lưu ý các giới hạn đã công bố của phiên bản 2.0 hiện tại:
- Không tích hợp mô hình AI chạy cục bộ (Ollama/LLM/VLM) vào bộ cài; không yêu cầu GPU.
- Chức năng nhận dạng quang học (OCR) trên ảnh/PDF scan thật yêu cầu máy có sẵn bộ `tesseract.exe` kèm dữ liệu ngôn ngữ `vie`/`eng`.
- Chức năng đóng gói bộ cài `.exe` chuẩn Windows Installer yêu cầu `Inno Setup (iscc)`; hiện tại dự án cung cấp kịch bản đóng gói thư mục chạy trực tiếp kèm mã kiểm tra toàn vẹn `SHA256SUMS.txt`.

---

## CHƯƠNG 2 · YÊU CẦU HỆ THỐNG, BIÊN DỊCH VÀ KHỞI CHẠY

### 2.1. Yêu cầu môi trường
| Thành phần | Yêu cầu tối thiểu | Ghi chú kiểm tra |
|---|---|---|
| **Hệ điều hành** | Windows 10 / Windows 11 (64-bit x64) | Kiểm tra bằng `winver` |
| **Runtime** | .NET Framework 4.8 (x64) | Có sẵn trên Windows 10/11 (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319`) |
| **Cơ sở dữ liệu** | `winsqlite3.dll` (64-bit) | Có sẵn tại `C:\Windows\System32\winsqlite3.dll` |
| **Shell** | Windows PowerShell 5.1 hoặc PowerShell 7 | Dùng để build, test và đóng gói |
| **Độ phân giải** | Tối thiểu `1024 × 768` | Cửa sổ ứng dụng mặc định `960 × 680` (tối thiểu `740 × 560`) |

### 2.2. Biên dịch và kiểm thử từ mã nguồn
1. Mở PowerShell tại thư mục gốc dự án (thư mục chứa `build.ps1`, `src`, `tests`, `.docs`):
   ```powershell
   cd e:\Project\Automation_Task_Win
   ```
2. **Biên dịch và chạy toàn bộ 93 phép kiểm tự động**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
   ```
   *(Nếu sử dụng PowerShell 7 `pwsh`, chỉ cần chạy `.\build.ps1 -Test`.)*
3. **Kết quả hợp lệ**: Màn hình in lần lượt 93 dòng bắt đầu bằng `PASS ...`, không có lỗi hay cảnh báo biên dịch, và sinh ra các tệp trong thư mục `bin/`:
   - `bin\Automation.Core.dll` — Thư viện lõi Domain & Application.
   - `bin\Automation.exe` — Chương trình giao diện WPF chạy trực tiếp.
   - `bin\Checks.exe` — Chương trình chạy bộ kiểm thử tự động.

### 2.3. Khởi chạy phần mềm
Từ PowerShell tại thư mục gốc dự án, chạy lệnh:
```powershell
.\bin\Automation.exe
```
Hoặc nhấp đúp trực tiếp vào tệp `bin\Automation.exe` trong Windows File Explorer.

### 2.4. Đóng gói bản phân phối chạy ngoại tuyến (Offline x64)
Để tạo thư mục triển khai độc lập (có thể chép sang máy Windows x64 khác không có Internet):
```powershell
powershell -ExecutionPolicy Bypass -File .\tools\package-offline.ps1
```
Kịch bản sẽ tự động biên dịch, chạy lại 93 phép kiểm, sao chép `Automation.exe`, `Automation.Core.dll`, thư mục `database\` (`schema.sql`, `upgrade-v2.sql`) vào `dist\SATW-2.0-win-x64\` và tạo tệp `SHA256SUMS.txt` để đối chiếu toàn vẹn trước khi sử dụng.

### 2.5. Cấu trúc thư mục dữ liệu người dùng
Khi khởi chạy lần đầu, SATW 2.0 tự động tạo không gian làm việc riêng theo tài khoản Windows hiện tại tại `%LOCALAPPDATA%\SATW\`:

| Đường dẫn | Mục đích lưu trữ |
|---|---|
| `%LOCALAPPDATA%\SATW\data\profile.cfg` | Cấu hình hồ sơ cá nhân (chế độ Offline/Online, ngân sách API, phím dừng khẩn, ngôn ngữ) |
| `%LOCALAPPDATA%\SATW\data\workflows\*.satw` | Danh mục quy trình cục bộ kèm mã băm phiên bản SHA-256 |
| `%LOCALAPPDATA%\SATW\data\knowledge.txt` | Dữ liệu kho kiến thức ngoại tuyến |
| `%LOCALAPPDATA%\SATW\backups\latest\` | Bản sao lưu gần nhất kèm tệp bảng kiểm `backup.manifest` (SHA-256) |

---

## CHƯƠNG 3 · TỔNG QUAN GIAO DIỆN NGƯỜI DÙNG

Cửa sổ chính mang tiêu đề **Trợ lý tự động hóa máy tính**, sử dụng bảng màu có độ tương phản cao (xanh ngọc đậm `#006D67` làm màu chính, xanh than `#17304A` cho chữ, nền sáng `#F2F5FA`, đỏ `#AB3030` cho cảnh báo/dừng khẩn) và phông chữ `Segoe UI` hỗ trợ đầy đủ dấu tiếng Việt.

Giao diện được tổ chức thành **5 thẻ chức năng (Tab)** tương ứng các màn hình thiết kế của hệ thống:

| Thứ tự | Tên thẻ trên giao diện | Ánh xạ màn hình | Chức năng chính |
|---|---|---|---|
| **Tab 1** | `SCR-01/04/05 · Thực thi & Phục hồi` | SCR-01, SCR-04, SCR-05 | Chọn lô tệp TXT UTF-8, tìm cụm từ, lưu/mở cấu hình, chạy lô, tạm dừng, tiếp tục, dừng khẩn |
| **Tab 2** | `SCR-02 · Quy trình & Ghi` | SCR-02 | Chỉ định cửa sổ đích, bật/dừng ghi thao tác (tự lọc mật khẩu), xem danh mục quy trình |
| **Tab 3** | `SCR-06 · Chính sách Online` | SCR-06 | Theo dõi trạng thái Ngoại tuyến/Online, ngân sách API mặc định 0, bật/tắt Online an toàn |
| **Tab 4** | `SCR-09/10 · Kho kiến thức` | SCR-09, SCR-10 | Tra cứu nhanh tri thức ngoại tuyến theo câu hỏi, nội dung trả lời hoặc nguồn tham chiếu |
| **Tab 5** | `SCR-11/12 · Lịch & Sao lưu` | SCR-11, SCR-12 | Tạo bản sao lưu ngoại tuyến và xác minh toàn vẹn SHA-256 + cấu trúc SQLite |

> **Lưu ý an toàn khi đóng cửa sổ**: Nếu hệ thống đang có lượt chạy hoạt động, phần mềm sẽ **chặn đóng cửa sổ** và hiển thị thông báo *"Hãy dừng lượt chạy trước khi đóng."* nhằm tránh làm hỏng giao dịch đang ghi.

---

## CHƯƠNG 4 · HƯỚNG DẪN SỬ DỤNG CHI TIẾT TỪNG CHỨC NĂNG

### 4.1. Xử lý văn bản theo lô & Kiểm soát gián đoạn (`Tab 1 · SCR-01/04/05`)

Chức năng này dùng để rà soát hàng loạt tệp văn bản `.txt` (mã hóa UTF-8, tối đa **16 MiB/tệp**), tìm cụm từ tiếng Việt có dấu và xuất báo cáo kết quả riêng cho từng tệp vào một thư mục mới.

#### Quy trình thao tác từng bước
1. **Bước 1 — Chọn tệp nguồn**:
   - Nhấn nút **Chọn tệp TXT…**.
   - Trong hộp thoại mở tệp, chọn một hoặc nhiều tệp `.txt` nằm trên ổ đĩa cục bộ (giữ `Ctrl` hoặc `Shift` để chọn nhiều tệp).
   - Danh sách tệp xuất hiện trong khung hiển thị; dòng tóm tắt cập nhật dạng `"N tệp đã chọn"`.
   - *Lưu ý*: Phần mềm tự động từ chối đường dẫn mạng UNC (`\\server\share\...`), đường dẫn tương đối và luồng ẩn ADS (`file.txt:stream`).
2. **Bước 2 — Nhập điều kiện tìm kiếm**:
   - Nhập cụm từ cần tìm vào ô **Cụm từ cần tìm (bỏ trống để kiểm tra văn bản có nội dung)** (tối đa 256 ký tự, hỗ trợ tiếng Việt có dấu chuẩn Unicode).
   - Nếu muốn tái sử dụng cụm từ tìm kiếm cho lần sau, nhấn **Lưu cấu hình…** để lưu thành tệp điều kiện; khi cần dùng lại, nhấn **Mở cấu hình…**.
3. **Bước 3 — Chạy và chọn thư mục lưu kết quả**:
   - Nhấn nút **Chạy và lưu…** (màu xanh ngọc).
   - Chọn hoặc tạo một **thư mục mới trống** để lưu kết quả và tệp tiến độ SQLite. Tệp nguồn ban đầu hoàn toàn không bị chỉnh sửa.
   - Thanh tiến độ và dòng trạng thái sẽ cập nhật theo thời gian thực số bản ghi đã xác nhận, lỗi hoặc cần đối chiếu.
4. **Bước 4 — Kiểm soát trong quá trình chạy**:
   - **Tạm dừng**: Tạm ngưng sau khi hoàn tất bản ghi đang xử lý và lưu điểm kiểm soát vào SQLite. Có thể nhấn **Tiếp tục** để chạy nốt phần còn lại.
   - **Tiếp tục**: Chỉ được phép khi lượt chạy đang ở trạng thái tạm dừng và **không còn bản ghi chờ đối chiếu** (`UNKNOWN`/`Review`).
   - **Dừng** (chữ màu đỏ): Dừng ngay lập tức, đồng thời gọi cơ chế nhả toàn bộ phím điều khiển và nút chuột đang giữ (`ReleaseAllHeldInputs`). Lượt chạy đã dừng không thể tiếp tục mà cần tạo lượt chạy mới để tránh ghi trùng.

---

### 4.2. Ghi thao tác cửa sổ đích & Quản lý danh mục quy trình (`Tab 2 · SCR-02`)

Chức năng này cho phép ghi lại chuỗi thao tác trên một cửa sổ Windows cụ thể được người dùng chủ động chỉ định.

#### Quy trình thao tác từng bước
1. Chuyển sang thẻ **SCR-02 · Quy trình & Ghi**.
2. Tại ô **Tên cửa sổ đích cần ghi**, nhập tên cửa sổ mục tiêu (ví dụ: `Notepad`, `Hệ thống quản lý văn bản`). Nếu để trống, phần mềm sẽ từ chối và báo *"Nhập tên cửa sổ đích trước khi bắt đầu ghi."*
3. Nhấn **Bắt đầu ghi**:
   - Hệ thống kiểm tra và cấp quyền độc quyền `DesktopLease`. Nếu đang có lượt chạy khác giữ quyền desktop, hệ thống sẽ từ chối ghi và thông báo rõ.
   - Nút chuyển thành **Dừng ghi & Lưu**, dòng trạng thái hiển thị cửa sổ đang ghi kèm nhắc nhở *"(không lưu mật khẩu/trường nhạy cảm)"*.
   - Mọi thao tác trên cửa sổ khác tên cửa sổ đích đều bị bỏ qua.
   - Mọi ô nhập liệu thuộc kiểu mật khẩu hoặc có tên chứa từ khóa nhạy cảm (`password`, `passwd`, `pwd`, `matkhau`, `mat_khau`, `secret`, `token`, `otp`, `pin`, `cvv`, `apikey`) đều **bị loại bỏ giá trị** và không được đưa vào các bước quy trình.
4. Nhấn **Dừng ghi & Lưu**:
   - Hệ thống dừng ghi, giải phóng `DesktopLease`, lưu quy trình mới vào `%LOCALAPPDATA%\SATW\data\workflows\<id>.satw` và tự động cập nhật **Danh mục quy trình cục bộ** bên dưới.

---

### 4.3. Quản lý Chính sách Online & Ngân sách API (`Tab 3 · SCR-06`)

Chức năng này giúp kiểm soát tập trung quyền truy cập mạng của phần mềm theo nguyên tắc an toàn mặc định.

#### Quy trình thao tác
1. Chuyển sang thẻ **SCR-06 · Chính sách Online**.
2. Kiểm tra khung trạng thái:
   - Mặc định khi cài đặt: **Trạng thái: Ngoại tuyến (Offline)** và **Ngân sách API: 0**.
   - Ở trạng thái này, mọi yêu cầu gọi kết nối ngoài hoặc AI đều bị chặn ngay từ tầng chính sách (`OnlinePolicy`).
3. Để chuyển đổi chế độ, nhấn nút **Bật chế độ Online** (hoặc **Tắt chế độ Online** khi đang bật):
   - Khi chuyển sang **Online**, phần mềm lưu cấu hình vào `profile.cfg` và chỉ cho phép gửi các loại dữ liệu đã được cấp quyền rõ ràng.
   - Khi **Tắt chế độ Online**, toàn bộ giấy phép gửi dữ liệu (`PolicyGrant`) đã cấp trước đó bị **vô hiệu hóa ngay lập tức** (tăng `generation`). Nếu sau đó bạn bật lại Online, các yêu cầu cũ tuyệt đối **không tự động phát lại**.
   - Với **Ngân sách API = 0**, mọi nhà cung cấp AI trả phí hoặc không công bố giá đều bị chặn tuyệt đối.

---

### 4.4. Tra cứu Kho kiến thức ngoại tuyến (`Tab 4 · SCR-09/10`)

Chức năng này hỗ trợ tra cứu nhanh các quy định, mẫu câu trả lời, hướng dẫn nghiệp vụ đã được xác minh ngay cả khi không có Internet.

#### Quy trình thao tác
1. Chuyển sang thẻ **SCR-09/10 · Kho kiến thức**.
2. Nhập từ khóa cần tra cứu vào ô **Từ khóa tìm kiếm (bỏ trống để xem tất cả)** (hỗ trợ tìm theo mã câu hỏi, nội dung trả lời hoặc nguồn tham chiếu, không phân biệt hoa thường).
3. Nhấn nút **Tìm kiếm**.
4. Khung **Kết quả tra cứu** liệt kê các mục phù hợp kèm nguồn tham chiếu, số phiên bản (`Revision`) và trạng thái xác minh (`Verified`).
   - *Nguyên tắc chống xung đột*: Nếu trong kho có hai bản ghi đã xác minh nhưng cho hai đáp án khác nhau cho cùng một mã câu hỏi, hệ thống học tập (`AnswerResolver`) sẽ tự động giữ lại ở trạng thái chờ người dùng đối chiếu (`ConflictHold`), không tự chọn bừa.

---

### 4.5. Sao lưu & Xác minh toàn vẹn dữ liệu (`Tab 5 · SCR-11/12`)

Chức năng này bảo vệ hồ sơ người dùng, danh mục quy trình, kho kiến thức và cơ sở dữ liệu cục bộ trước rủi ro hỏng ổ đĩa hoặc thao tác nhầm.

#### Quy trình thao tác
1. Chuyển sang thẻ **SCR-11/12 · Lịch & Sao lưu**.
2. **Tạo bản sao lưu**:
   - Nhấn **Tạo bản sao lưu**.
   - Hệ thống sao chép toàn bộ dữ liệu trong `%LOCALAPPDATA%\SATW\data\` sang `%LOCALAPPDATA%\SATW\backups\latest\` và tạo tệp `backup.manifest` chứa mã băm **SHA-256** của từng tệp.
3. **Xác minh bản sao lưu**:
   - Nhấn **Xác minh sao lưu**.
   - Hệ thống thực hiện 2 lớp kiểm tra:
     - **Lớp 1**: Đối chiếu mã băm SHA-256 thực tế của từng tệp với `backup.manifest` (phát hiện ngay tệp bị sửa đổi, thiếu hoặc hỏng byte).
     - **Lớp 2**: Đối với mọi tệp cơ sở dữ liệu `.db`, chạy lệnh SQLite `PRAGMA integrity_check;` để xác nhận cấu trúc cơ sở dữ liệu nguyên vẹn (`ok`).
   - Chỉ bản sao lưu vượt qua cả 2 lớp kiểm tra mới được phép phục hồi.

---

## CHƯƠNG 5 · HƯỚNG DẪN NÂNG CAO CHO KỸ THUẬT VIÊN & TÍCH HỢP LÕI

Bên cạnh 5 thẻ giao diện WPF, lõi SATW 2.0 (`Automation.Core.dll` và `Automation.exe`) đã tích hợp đầy đủ các dịch vụ nghiệp vụ phục vụ tự động hóa nâng cao và kiểm thử tích hợp:

| Mô-đun | Lớp dịch vụ chính | Khả năng đã kiểm chứng |
|---|---|---|
| **M02 · Đóng gói quy trình** | `WorkflowPackageService` | Xuất/nhập tệp `.satwpkg` kèm mã băm SHA-256 và danh sách phụ thuộc `DEPS=`; tự động từ chối nếu gói bị sửa đổi hoặc máy đích thiếu phụ thuộc. |
| **M03 · Điều phối thực thi** | `ExecutionCoordinator` | Hỗ trợ bỏ qua bước tắt (`Step.Enabled = false`), tự thử lại tối đa `RetryLimit` lần cho bước không có tác động ghi ngoài, chặn bước ghi ngoài nằm giữa chuỗi (chỉ cho phép ở bước cuối khi chưa có bằng chứng từng bước). |
| **M05 · Dữ liệu bảng** | `TabularDataAdapter` | Đọc/ghi **CSV**, **JSON** và **Excel `.xlsx`** (OpenXML thuần `inlineStr`) hỗ trợ đầy đủ tiếng Việt có dấu và **bảo toàn số 0 ở đầu** (ví dụ mã `"001"` không bị đổi thành `1`). |
| **M05/M06 · Hồ sơ & Báo cáo** | `DocumentIntake`, `TemplateRenderer`, `ReportBuilder` | Trích xuất trường bằng Regex; tạo bản làm việc không ghi đè bản gốc (tự thêm `(1)`, `(2)`); điền mẫu đánh dấu `[CHỜ SOÁT: key]` cho trường thiếu; tổng hợp báo cáo tự lọc trùng `(Metric, SourceKey)`, lấy tồn cuối kỳ cho chỉ tiêu `IsClosingBalance`, trả `"Chưa tính được"` khi mẫu số bằng `0`. |
| **M07/M11 · Lưu trữ SQLite v2** | `SqliteSchemaMigrator`, `SqliteV2Store` | Tự tạo bản sao `.v1.bak` trước khi chạy `upgrade-v2.sql` nâng `user_version` từ `1` lên `2`; lưu bền vững `knowledge_entry`, `personal_task`, `task_run` (chống trùng `occurrence`), `report_draft`/`report_source`. |
| **M11 · Lịch tác vụ** | `TaskSchedulerService` | Tách biệt hạn hoàn thành và lịch chạy (`Manual`, `Time`, `File`); tự động **hoãn tác vụ cần giao diện (`NeedsUi = true`) khi máy tính đang khóa màn hình** (`DeferredLocked`). |
| **M08/M09/M10 · AI & Học tập** | `ProviderRouter`, `PlanValidator`, `AnswerResolver`, `SubmissionGuard`, `SessionConnector` | Bắt buộc người dùng duyệt kế hoạch AI; chế độ `KnowledgeOnly` tuyệt đối không gọi AI; `AiVerify` đối chiếu nội dung chuẩn hóa (không so vị trí A/B/C/D); `SubmissionGuard` chỉ cho phép nộp tự động trên nền tảng nằm trong danh sách cho phép; `SessionConnector` chặn chỉ thị nâng quyền từ nội dung trang web (BR-12). |

---

## CHƯƠNG 6 · AN TOÀN THÔNG TIN VÀ QUY TẮC PHÒNG NGỪA RỦI RO

1. **Không dùng dữ liệu thật khi thử nghiệm**: Luôn tạo thư mục dữ liệu mẫu giả lập (đã loại bỏ thông tin cá nhân, bí mật nhà nước, mật khẩu, khóa API) trước khi chạy thử quy trình mới.
2. **Kiểm tra trạng thái Online trước khi thao tác tài liệu nhạy cảm**: Đảm bảo Tab 3 đang hiển thị `Trạng thái: Ngoại tuyến (Offline)` khi xử lý hồ sơ nội bộ.
3. **Không xóa tệp `.v1.bak` ngay sau khi nâng cấp cơ sở dữ liệu**: Chỉ xóa bản sao lưu cũ sau khi đã xác nhận hệ thống vận hành ổn định trên `user_version = 2`.
4. **Đối chiếu bản ghi `UNKNOWN` trước khi chạy tiếp**: Nếu có sự cố mất điện hoặc dừng đột ngột trong lúc ghi sang ứng dụng đích, hãy kiểm tra trực tiếp trên ứng dụng đích xem dữ liệu đã vào hay chưa rồi mới đánh dấu xác nhận, tránh ghi trùng lặp.
5. **Kiểm tra `SHA256SUMS.txt` khi nhận bản đóng gói**: Trước khi chạy `Automation.exe` từ thư mục `dist\SATW-2.0-win-x64`, có thể đối chiếu mã băm bằng PowerShell:
   ```powershell
   Get-FileHash .\Automation.exe -Algorithm SHA256
   ```

---

## CHƯƠNG 7 · XỬ LÝ SỰ CỐ THƯỜNG GẶP (TROUBLESHOOTING)

| STT | Hiện tượng / Thông báo lỗi | Nguyên nhân phổ biến | Cách khắc phục |
|---|---|---|---|
| 1 | `AuthorizationManager check failed` khi chạy `.\build.ps1` trên Windows PowerShell 5.1 | Chính sách ExecutionPolicy của Windows PowerShell chặn script cục bộ | Chạy bằng lệnh `powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test` hoặc dùng PowerShell 7 (`pwsh`) |
| 2 | `A fully qualified local path is required` | Cung cấp đường dẫn tương đối, đường dẫn mạng UNC (`\\server\...`) hoặc ADS (`:stream`) | Chuyển tệp về ổ đĩa cục bộ (ví dụ `D:\DuLieuMau\file.txt`) và dùng đường dẫn tuyệt đối |
| 3 | Không bấm được nút **Tiếp tục** sau khi dừng hoặc gián đoạn | Lượt chạy đã bấm **Dừng** (trạng thái kết thúc) hoặc còn bản ghi ở trạng thái chờ đối chiếu (`Review`/`UNKNOWN`) | Nếu đã bấm **Dừng**, hãy bắt đầu lượt chạy mới; nếu còn bản ghi chờ đối chiếu, cần kiểm tra và xác nhận kết quả trước |
| 4 | *"Không thể ghi vì tác vụ khác đang giữ quyền điều khiển máy tính."* | Đang có lượt chạy lô hoặc phiên ghi khác nắm giữ `DesktopLease` | Hoàn tất hoặc dừng tác vụ đang chạy ở Tab 1 trước khi bắt đầu ghi ở Tab 2 |
| 5 | *"Hãy dừng lượt chạy trước khi đóng."* khi bấm nút `X` đóng cửa sổ | Lượt chạy đang thực thi dở dang | Nhấn **Dừng** (hoặc chờ lượt chạy hoàn tất) rồi mới đóng cửa sổ |
| 6 | Báo lỗi UTF-8 không hợp lệ khi đọc tệp `.txt` | Tệp văn bản lưu ở bảng mã ANSI/Windows-1258 hoặc bị hỏng byte | Mở tệp bằng Notepad, chọn **Save As** và chọn Encoding là **UTF-8**, sau đó chạy lại |
| 7 | Cảnh báo *"Backup integrity verification failed"* khi xác minh/phục hồi | Tệp trong thư mục sao lưu bị thiếu, bị chỉnh sửa ngoài ý muốn hoặc tệp `.db` hỏng cấu trúc | Không phục hồi từ bản hỏng; tạo bản sao lưu mới từ dữ liệu lành mạnh hoặc dùng bản sao lưu trước đó |
| 8 | Bị chặn khi gọi AI Online dù đã bật chế độ Online | Ngân sách API đang là `0` và nhà cung cấp yêu cầu trả phí hoặc không rõ đơn giá | Chỉ sử dụng nhà cung cấp miễn phí đã xác minh đơn giá `0`, hoặc chủ động cấu hình hạn mức ngân sách được phê duyệt |
| 9 | Tác vụ theo lịch không chạy khi khóa màn hình Windows | Tác vụ có thuộc tính `NeedsUi = true` cần tương tác giao diện | Hệ thống chủ động hoãn (`DeferredLocked`) để tránh gửi phím/chuột sai đích; tác vụ sẽ sẵn sàng chạy khi mở khóa màn hình |
| 10 | Không thể OCR trực tiếp tệp PDF scan trên máy hiện tại | Máy chưa cài đặt binary `tesseract.exe` và gói ngôn ngữ `vie`/`eng` | Cài đặt bổ sung Tesseract OCR (kèm `vie.traineddata`, `eng.traineddata`) hoặc dùng tệp văn bản/CSV/JSON/XLSX |

---

## PHỤ LỤC A · THUẬT NGỮ VÀ CHỮ VIẾT TẮT

| Thuật ngữ / Mã | Ý nghĩa |
|---|---|
| **SATW** | Smart Automation Task for Windows — Trợ lý tự động hóa máy tính trên Windows |
| **DesktopLease** | Cơ chế khóa độc quyền đảm bảo chỉ 1 tác vụ điều khiển máy tính tại một thời điểm |
| **OnlinePolicy / PolicyGrant** | Bộ chính sách kiểm soát chế độ Ngoại tuyến/Online và cấp quyền tạm thời theo từng loại dữ liệu |
| **SHA-256** | Thuật toán hàm băm mật mã dùng để kiểm tra tính toàn vẹn của gói quy trình, bản sao lưu và bản phát hành |
| **IN_FLIGHT / UNKNOWN** | Trạng thái bản ghi đang thực thi hoặc chưa rõ kết quả do gián đoạn, bắt buộc đối chiếu trước khi chạy lại |
| **SCR-01..SCR-12** | Mã màn hình giao diện theo Tài liệu Thiết kế Hệ thống (Báo cáo 4 — SDS) |
| **FR / BR / NFR / UC** | Yêu cầu chức năng / Quy tắc nghiệp vụ / Yêu cầu phi chức năng / Ca sử dụng (Báo cáo 3 — SRS) |
