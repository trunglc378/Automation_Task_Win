# SATW · Báo cáo 4 — Thiết kế phần mềm

**Phiên bản 2.0 · 15/12/2026 · Dự thảo sau tích hợp SACD**

Căn cứ [yêu cầu phần mềm](../Yeu%20cau%20phan%20mem.md) và [Báo cáo 1](../Bao%20cao%201/Report1_Gioi_thieu.md). Phạm vi mới dùng 12 mô-đun, 8 tình huống, 34 FR, 13 BR và 15 NFR. Các tiêu chí mô tả hành vi cần kiểm chứng.

SATW là ứng dụng desktop cá nhân cho Windows. Người dùng chuẩn bị đầu vào, thiết kế hoặc chọn quy trình, quan sát lần chạy và đối chiếu tác động trước khi tiếp tục. Mỗi cài đặt dùng hồ sơ Windows hiện hành. Nguồn nghiệp vụ dùng các trường và mẫu có thể cấu hình; SATW tiếp nhận các năng lực dùng chung của SACD trong cùng ứng dụng. Luồng trình ký, điều hành nhiều máy, phân quyền tổ chức và chuyển hồ sơ giữa hai máy nằm ngoài phạm vi. Kho kiến thức, OCR bằng CPU, báo cáo và lập lịch được thiết kế để hoạt động cục bộ. AI trực tuyến là tùy chọn theo cấu hình, quyền và hạn mức; môi trường cục bộ dùng mô hình nhận dạng ký tự Tesseract Việt/Anh.

Tài liệu này phục vụ triển khai, rà soát hợp đồng và thiết kế kiểm thử. Kiến trúc mục tiêu dựa trên [Ngữ cảnh dự án v2.0](../PROJECT_CONTEXT.md), [quy tắc phối hợp](../MULTI_AGENT.md), [SRS](../Bao%20cao%203/Report3_SRS_VIE.md) và [yêu cầu hợp nhất](../Yeu%20cau%20phan%20mem.md). Các mục 1–4 mô tả kiến trúc mục tiêu của lõi, mục 5 truy vết đến kiểm chứng và mục 6 mô tả chức năng bổ sung. Phần dưới ghi rõ phạm vi đang có trong mã.

## Hiện trạng bản thử TXT

| Thành phần | Hành vi đọc được từ mã | Phạm vi thiết kế còn cần triển khai hoặc kiểm chứng |
|---|---|---|
| WPF và cấu hình cục bộ | `Desktop` nạp `WorkflowsView.xaml`. Chọn nhiều TXT, lưu/mở điều kiện tìm kiếm dạng `.satw`, chọn thư mục kết quả mới, chạy liên tục, tạm dừng, tiếp tục hoặc dừng. Snapshot lên luồng UI và bị bỏ nếu khác mã phiên hoặc có số thứ tự cũ. | SCR-01–12 là giao diện mục tiêu. Bản thử dùng một cửa sổ. `.satw` hiện lưu chuỗi tìm kiếm, định dạng workflow OpenRPA và gói FR-18 thuộc thiết kế. |
| Xử lý TXT | `TextBatchAdapter` dùng quy trình cố định `local.text.check` phiên bản `1`, đọc UTF-8 mức tối đa 16 MiB/tệp, ghi một tệp kết quả đánh số cho mỗi đầu vào, kèm tên gốc và nhãn Đạt/Không đạt. | Giá trị `1` là định danh phiên bản của adapter mẫu. Xác minh băm nội dung cho định nghĩa OpenRPA, Excel/CSV/JSON và các kết nối khác cần adapter tương ứng. |
| Thực thi và SQLite | Điều phối kiểm workflow qua cổng, giữ khóa trong một instance, commit dấu trước ghi và ghi kết quả riêng. SQLite lưu phiên, bản ghi và event v1 tại thư mục kết quả đã chọn. Mở phiên cũ qua lõi chỉ trả snapshot. | Phục hồi có kiểm chứng qua lần khởi động, quyền độc quyền toàn desktop, hotkey và nhả đầu vào Windows thuộc thiết kế. Các tệp dữ liệu v2 và migration thuộc mục 6.3. |
| OCR và Online | Có `DocumentService`, cổng đọc/render và cổng OCR, cùng `OnlinePolicy` có kiểm quyền và thế hệ. Bản thử TXT ghép `TargetGuard` với probe rỗng và khởi tạo điều phối không có chính sách Online. | PDFium, PdfPig, Tesseract thực, nhận diện Windows, connector, nhà cung cấp AI, kho kiến thức, báo cáo, lịch và sao lưu cần triển khai/kiểm chứng theo P0–P4. |

Build hiện tại dùng `build.ps1` ở gốc để biên dịch C# 5, x64 trên .NET Framework 4.8, đóng gói tài nguyên XAML và DDL v1 vào ứng dụng thử. Phương án runtime cho OpenRPA và đóng gói offline vẫn chịu cổng P0. Mô tả này dựa trên rà soát mã; các minh chứng build, chạy thử và nghiệm thu thuộc báo cáo kiểm thử.

Trong bản thử hiện tại, một bước có `HasExternalEffect=true` phải là bước cuối của bản ghi. Bộ điều phối từ chối định nghĩa vi phạm trước khi tạo phiên. Lệnh gọi bước riêng và đối chiếu không được bỏ qua điều kiện này. Muốn hỗ trợ nhiều lần ghi phải bổ sung khóa theo từng bước và bằng chứng phục hồi độc lập. Xem [nhật ký triển khai và kiểm thử](../../work_log.md).

### Các lớp tham gia lượt chạy TXT

![Phụ thuộc trong bản thử TXT](diagrams/Runtime.svg)

Trang Runtime trong [nguồn draw.io sáu trang](diagrams/SDS.drawio) thể hiện cổng chính của luồng tệp. TextBatchAdapter thực hiện IWorkflowAdapter và cung cấp probe rỗng. LocalFilePath kiểm đường dẫn ổ cục bộ, thành phần chuyển hướng và tên thiết bị trước thao tác tệp. Đây là kiểm tra tại thời điểm truy cập, không bảo đảm chống được thay đổi đường dẫn đồng thời từ tiến trình khác.

![Các điểm xác nhận và đối chiếu](diagrams/Checkpoint.svg)

Trang Checkpoint mô tả bước cuối. Mỗi lần ghi trạng thái bản ghi và sự kiện dùng chung giao dịch. Nếu tiến trình dừng trước khi lưu ảnh chụp phiên, phải kiểm lại trạng thái bản ghi. Số thứ tự tệp trong lô không thay thế khóa nghiệp vụ liên phiên.

## Kiến trúc v2.0

Các sơ đồ và hợp đồng lõi mục 1–4 mô tả UC-01–04. Mục 6 mở rộng thiết kế cho UC-05–08. Mã M01–M12 chỉ trách nhiệm trong cùng ứng dụng, không yêu cầu 12 dịch vụ hoặc máy chủ. Cùng một người có thể thiết kế và vận hành trên hồ sơ Windows của mình.

| Mã | Thành phần | Trách nhiệm |
|---|---|---|
| M01 | Ghi thao tác | Ghi trong cửa sổ đã chọn. Sửa, xóa, chèn, nhóm, đổi thứ tự và tham số hóa thao tác. Không ghi mật khẩu. |
| M02 | Thiết kế quy trình | Quản lý phiên bản, biến, điều kiện, vòng lặp, quy trình con, mẫu và gói xuất nhập. |
| M03 | Bộ thực thi | Điều phối hàng đợi, từng bước, chạy thử, kiểm tra đích, thử lại, tiếp quản và phục hồi. Đây là đầu mối duy nhất cấp quyền điều khiển giao diện. |
| M04 | Computer Use | Quan sát cửa sổ và trình duyệt, tìm phần tử, điều khiển chuột, phím, trang và tệp đính kèm theo quyền. Trả trạng thái đã quan sát cho M03. |
| M05 | Kết nối dữ liệu | Đọc, ghi và ánh xạ Excel, CSV, JSON, TXT, SQLite, tệp, thư mục và clipboard. Email, website, API cần cấu hình riêng. Lọc, tách, ghép và tính toán. |
| M06 | Tài liệu và OCR | Đọc PDF, ảnh, DOCX và bảng. Trích trường theo mẫu hoặc Regex, sửa và đối chiếu. Đổi tên, phân loại, in, điền mẫu và xuất Word, Excel, PDF. |
| M07 | Kho kiến thức | Quản lý chủ đề, phiên bản, nguồn, câu hỏi, đáp án và trạng thái xác minh. Tìm kiếm toàn văn, gần đúng, lọc trùng và xuất nhập. |
| M08 | Nhà cung cấp AI | Quản lý từng dịch vụ, phương thức kết nối, hạn mức, chi phí, dữ liệu được gửi và lỗi. |
| M09 | AI Agent | Chuyển yêu cầu thành kế hoạch có thể xem và sửa. Đề xuất hành động qua M03, lưu quy trình sau kiểm tra. |
| M10 | Trợ lý học tập | Tiếp nhận câu hỏi, tìm và đối chiếu đáp án, điền hoặc đề xuất theo chế độ, chờ người dùng khi có ngoại lệ. |
| M11 | Công việc và lập lịch | Việc cá nhân, ưu tiên, hạn, nhắc việc, kích hoạt theo giờ hoặc tệp mới, theo dõi và thống kê tiến độ. |
| M12 | Hệ thống | Cấu hình cá nhân, phím tắt, bảo mật, Online, quyền kết nối, nhật ký, sao lưu, phục hồi, quản lý mở rộng và cập nhật ngoại tuyến. |

```mermaid
flowchart TD
    A["M01 · Ghi"] --> B["M02 · Thiết kế"]
    C["M11 · Lịch"] --> D["M03 · Điều phối"]
    B --> D
    H["M08 · Nhà cung cấp"] --> I["M09 · Kế hoạch"]
    I --> B
    K["M07 · Kho"] --> L["M10 · Luyện tập"]
    L --> D
    J["M12 · Quyền và nhật ký"] --> D
    J --> H
    D --> E["M04 · Desktop"]
    D --> F["M05 · Dữ liệu"]
    F --> G["M06 · Tài liệu"]
```

### 1. Thiết kế tổng thể

#### 1.1. Kiến trúc phần mềm

Trong kiến trúc mục tiêu, ứng dụng desktop chạy trên Windows. Người thiết kế ghi và sửa quy trình OpenRPA. Người vận hành chọn bộ dữ liệu, chạy, theo dõi, tiếp quản hoặc đối chiếu kết quả. Mỗi desktop có tối đa một phiên sở hữu quyền phát thao tác tại một thời điểm. PDF/OCR và bộ dữ liệu bảng chạy tại máy. Connector và AI nằm sau cổng kiểm quyền online.

```mermaid
flowchart TB
    UI["Giao diện WPF"] --> APP["Điều phối thực thi"]
    APP --> AD["Adapter OpenRPA"]
    AD --> WIN["Ứng dụng đích Windows"]
    APP --> DB["SQLite và tệp nội bộ"]
    APP --> DOC["Đọc PDF, OCR và soát trường"]
    DOC --> DB
    APP --> NET["Cổng connector và AI"]
    NET --> POL["Chính sách online"]
    NET --> REM["Dịch vụ HTTPS đã cấu hình"]
```

| Thành phần | Trách nhiệm và biên tích hợp |
| --- | --- |
| WPF/XAML và ViewModel | Nhận lệnh, trình bày tiến độ, OCR và lỗi. Chuyển thao tác dài sang tác vụ nền, nhận ảnh chụp trạng thái trên luồng UI. |
| Điều phối ứng dụng | Kiểm quyền, nạp đúng phiên bản, giữ quyền điều khiển desktop, quản lý từng bước, trạng thái bản ghi và điều kiện phục hồi. |
| Adapter Windows/OpenRPA | Tái sử dụng workflow, recorder và bộ thực thi OpenRPA. Cung cấp ranh giới để điều phối kiểm mục tiêu và phân loại tác động trước khi chạy. PoC phải chứng minh ranh giới này bao phủ bước ghi thực tế. |
| Tài liệu và dữ liệu | Đọc lớp chữ PDF, render/OCR cục bộ theo trang, đọc dữ liệu bảng, giữ tham chiếu nguồn và cung cấp trường hợp lệ cho bước nhập. |
| Dữ liệu cục bộ | SQLite giữ tiến độ và cấu hình. Workflow, tài liệu và ảnh nằm ở vùng tệp cục bộ với tham chiếu được kiểm tra quyền. |
| Cổng online | Duyệt dịch vụ, chế độ và phạm vi dữ liệu, quản lý vòng đời yêu cầu và hủy. AI trả kế hoạch qua cùng ranh giới này. |

Ưu tiên PoC build đúng commit OpenRPA và target framework thực tế trước. SRS ghi nhận bản tham khảo dùng `net462` và `System.Activities`. Phương án .NET Framework 4.8 hoặc tách tiến trình phụ thuộc kết quả build, ghi/phát lại, tùy biến WPF và đóng gói native. Ghi phiên bản, giấy phép, kiến trúc CPU và tài nguyên kèm theo cho OpenRPA, SQLite provider, PdfPig, PDFium, Tesseract `vie`/`eng`, ClosedXML và trình cài đặt dự kiến Inno Setup.

#### 1.2. Sơ đồ gói và quy ước

Tên dưới đây mô tả ranh giới mã mục tiêu để ánh xạ vào cấu trúc OpenRPA đã kiểm chứng. Tên lớp và phương thức dùng PascalCase, tác vụ bất đồng bộ có hậu tố `Async`. Trạng thái lưu bền dùng mã tiếng Anh cố định, còn nhãn UI dùng tiếng Việt.

```mermaid
flowchart TB
    U["Presentation"] --> A["Application"]
    A --> D["Domain"]
    A --> P["Application.Ports"]
    P --> D
    I["Infrastructure"] -. implements .-> P
    B["Bootstrap"] --> U
    B --> I
```

| Gói mục tiêu | Nội dung và phụ thuộc cho phép |
| --- | --- |
| `Presentation` | WPF/XAML, `RunViewModel` và ViewModel từng màn hình. Gọi lệnh ứng dụng và nhận DTO. |
| `Application` | `ExecutionCoordinator`, `OnlinePolicy`, `TargetGuard`, `DocumentService` và điều phối hàng đợi/gói. Phụ thuộc các hợp đồng nội bộ và miền. |
| `Domain` | Trạng thái phiên, bản ghi, trường OCR, yêu cầu và kiểu kết quả có mã lỗi. Kiểu dữ liệu thuần C#. |
| `Application.Ports` | Hợp đồng đọc/ghi tiến độ, dò mục tiêu, xử lý tài liệu và gửi yêu cầu. |
| `Infrastructure` | Hiện thực `RunRepository`, `WorkflowAdapter`, `ConnectorGateway`, các adapter Windows và codec tệp. `ConnectorGateway` gọi hợp đồng của `OnlinePolicy` ngay tại ranh giới gửi. |
| `Bootstrap` | Ghép cấu hình, triển khai các cổng, lịch trình tác vụ nền và bảo đảm các kết nối SQLite bật khóa ngoại. |

#### 1.3. Thiết kế cơ sở dữ liệu và tệp

![ERD SQLite và quan hệ giữa tám bảng](diagrams/erd.svg)

*Hình 1. ERD SQLite. Nguồn sửa sơ đồ tại [SDS.drawio](diagrams/SDS.drawio).*

| Bảng | Vai trò | Ràng buộc chính |
| --- | --- | --- |
| `workflow` | Chỉ mục đến tệp quy trình OpenRPA | `id` dạng TEXT, duy nhất theo `definition_path` và `version_hash`. |
| `run` | Một phiên đã được tạo và bản workflow được ghim khi chạy | FK đến workflow; `ended_at` có giá trị ở trạng thái kết thúc; `started_at` được cấp khi tạo phiên, sự kiện khởi chạy phản ánh lúc chuyển `RUNNING`. |
| `record` | Tiến độ bản ghi đầu vào và bằng chứng | `item_key` duy nhất trong phiên; `CONFIRMED` có bằng chứng khác rỗng. |
| `event` | Lịch sử sự kiện phiên hoặc bản ghi | Có thời điểm UTC, bước nếu có và cờ online tại thời điểm ghi; FK ghép nếu gắn bản ghi. |
| `document` | Định danh tệp nguồn trong phiên | Có băm SHA-256; tham chiếu tệp thuộc vùng dữ liệu được phép. |
| `field` | Trường lấy từ nguồn hoặc cần soát | Tên trường duy nhất theo bản ghi; tham chiếu bản ghi và tài liệu cùng phiên; trang đánh số từ 1 nếu có. |
| `request` | Vòng đời yêu cầu connector/AI | Duy nhất theo `connector` và `operation_key`; FK ghép nếu có bản ghi. |
| `setting` | Giá trị cấu hình theo khóa | Dùng cho cấu hình được phép lưu cục bộ, thông tin xác thực nằm trong kho bí mật riêng. |

[Từ điển](database/Dictionary.md) mô tả tên cột, kiểu, PK, FK, UN và NN. [DDL](database/schema.sql) mô tả schema khởi tạo SQLite phiên bản 1. Repo dùng câu lệnh tham số hóa, kiểm phiên bản schema trước ghi và bật khóa ngoại trên từng kết nối. Mốc thời gian lưu theo UTC; UI chuyển sang múi giờ hiển thị. `field.region` giữ tọa độ theo hệ trang nguồn thống nhất với bộ render; UI biến đổi theo độ xoay và zoom. `field.value` là giá trị hiện hành, `CORRECTED` đánh dấu giá trị đã được sửa và kiểm lại. Việc giữ giá trị OCR thô ngoài trường hiện hành và quyền xem dựa vào DEC-07.

Khi lưu workflow, chuẩn bị tệp mới tại vùng cục bộ, xác minh nội dung đọc lại và băm, đưa tệp vào đường dẫn phiên bản rồi cập nhật chỉ mục trong SQLite. Nếu DB rollback, tệp đã xuất hiện có thể là tệp mồ côi, được đối soát trước khi dọn theo chính sách. Khi mở hoặc phục hồi phiên, so `run.version_hash` với nội dung thực tế, giữ phiên ở trạng thái cần xử lý nếu mất hoặc sai bản. Thao tác xóa từ danh sách phải bảo toàn lịch sử phiên đã tham chiếu theo FK và chính sách lưu giữ. Hàng đợi, manifest gói và tài liệu trên đĩa là hợp đồng riêng, schema v1 lưu lịch sử và bằng chứng liên quan.

#### 1.4. Trạng thái và biên giao dịch

**Chế độ của phiên (NFR-10).** Khi tạo phiên, ghi sự kiện RUN_CREATED với cờ event.online trong cùng giao dịch với run. Khi đổi chế độ, ghi MODE_CHANGED cho từng phiên còn hoạt động, kể cả phiên đang tạm dừng. Trước khi kết thúc, ghi RUN_ENDED cùng giao dịch với trạng thái cuối. RunRepository dùng thứ tự (at, id) với id sự kiện tăng theo thứ tự ghi khi trùng thời điểm. Chế độ tại một bước lấy từ chính sự kiện của bước đó. Nếu thiếu dấu mở phiên hoặc có khoảng trống nhật ký, báo thiếu bằng chứng. Việc chặn gửi khi tắt online có hiệu lực ngay cả khi ghi nhật ký gặp lỗi.

![Hai giao dịch bao quanh bước ghi vào ứng dụng đích](diagrams/transactions.svg)

*Luồng ghi một bản ghi, trang Transactions trong [SDS.drawio](diagrams/SDS.drawio). Nếu kiểm tra đích hoặc quyền thất bại trước khi phát, dừng bước, ghi sự kiện chưa phát và yêu cầu xác minh lại. Nếu giao dịch kết quả thất bại, phục hồi từ dấu IN_FLIGHT như mô tả bên dưới.*

| Đối tượng | Mã lưu bền | Điều kiện chuyển và hiển thị |
| --- | --- | --- |
| Phiên | `READY`, `RUNNING`, `PAUSED`, `REVIEW`, `COMPLETED`, `FAILED`, `CANCELLED`, `STOPPED` | Nạp xong sang Chờ, có quyền desktop mới Đang chạy. Tạm dừng giữ vị trí. REVIEW là Chờ đối chiếu khi có tác động chưa rõ. COMPLETED chỉ khi các bản ghi bắt buộc có kết quả xác nhận. FAILED là lỗi kết thúc phiên; Hủy và Dừng khẩn cấp kết thúc theo lệnh tương ứng. |
| Bản ghi | `PENDING`, `IN_FLIGHT`, `UNKNOWN`, `CONFIRMED`, `FAILED` | Dấu trước ghi là IN_FLIGHT. ACID cục bộ xác nhận CONFIRMED kèm bằng chứng, hoặc giữ UNKNOWN khi thiếu bằng chứng. FAILED dùng khi đã biết thất bại và hết đường phục hồi đã cấu hình. |
| Yêu cầu | `PREPARED`, `SENDING`, `UNKNOWN`, `SUCCEEDED`, `FAILED`, `CANCELLED` | PREPARED là đã chuẩn bị; SENDING được lưu trước lúc gửi. FAILED cần kết quả lỗi xác định, CANCELLED cần bằng chứng hủy trước điểm gửi hoặc bằng chứng hủy có hiệu lực tại đích. Nếu yêu cầu có thể đã tới dịch vụ, dùng UNKNOWN. |
| Trường | `RAW`, `REVIEW`, `VALID`, `CORRECTED` | RAW đợi áp quy tắc. REVIEW cần soát. VALID hoặc CORRECTED mới cấp giá trị cho bước nhập. |

1. **Giao dịch trước tác động** kiểm trạng thái kỳ vọng, đặt bản ghi `IN_FLIGHT` hoặc yêu cầu `SENDING`, lưu khóa nghiệp vụ đã lọc và sự kiện. Bước có tác động bên ngoài chỉ phát sau khi commit thành công.
2. **Tác động bên ngoài** chạy ngoài giao dịch SQLite. Điều phối giữ khóa điều khiển desktop ở phía ứng dụng. Ngay trước phát thao tác phải xác nhận lại mục tiêu, chế độ và hiệu lực lệnh để xử lý thay đổi sau lần kiểm trước.
3. **Giao dịch kết quả** nhận bằng chứng từ đích, kiểm lại trạng thái kỳ vọng rồi ghi kết quả, mốc bước, lỗi đã lọc và sự kiện. Nếu chưa xác định được tác động, giữ `UNKNOWN` và điều phối sang đối chiếu. Nếu DB gián đoạn ngay sau tác động, dấu `IN_FLIGHT` hoặc `SENDING` được coi là chưa rõ khi mở lại. Sự kiện đánh dấu bước đã xác minh giúp phục hồi từng điểm ghi. Bản ghi chỉ sang `CONFIRMED` khi hoàn tất các bước bắt buộc.
4. **Phục hồi** tải phiên và điểm xác nhận gần nhất. Dùng bằng chứng đích theo khóa đối chiếu từ DEC-03 hoặc theo hợp đồng connector DEC-06. Đã ghi thì xác nhận và đi tiếp. Chứng minh chưa ghi thì dùng lượt thử lại còn trong giới hạn. Chưa rõ thì giữ `UNKNOWN` và chặn ghi đè. Phiên Hủy/Dừng mở qua luồng phục hồi hoặc tạo lượt mới có đối chiếu bản ghi liên quan, giữ nguyên trạng thái lịch sử của phiên cũ.

Khóa duy nhất `(run_id, item_key)` khử trùng hàng tiến độ trong một phiên. Chống ghi trùng tại đích và giữa hai phiên dựa vào khóa nghiệp vụ và bằng chứng ở đích. Bộ thực thi lưu từng điểm xác nhận quan trọng vào lịch sử, khôi phục ngân sách retry từ dấu vết thuộc đúng phiên, bản ghi và bước. Khi thiếu bằng chứng về số lượt hoặc kết quả, yêu cầu đối chiếu thủ công trước lần phát kế tiếp.

### 2. Thiết kế chi tiết theo chức năng

Các trình tự UC-01–04 ở mục này đặc tả thiết kế mục tiêu. Bản thử TXT hiện thực một nhánh đọc tệp và ghi kết quả cục bộ qua cổng thực thi.

#### 2.1. Sơ đồ lớp cốt lõi

![Các lớp thực thi, tài liệu, lưu trữ và online](diagrams/classes.svg)

*Hình 2. Sơ đồ lớp thực thi dùng chung cho UC-01–UC-04. Nguồn sửa sơ đồ tại [SDS.drawio](diagrams/SDS.drawio).*

`RunViewModel` gọi `ExecutionCoordinator`. Điều phối sử dụng `WorkflowAdapter`, `TargetGuard`, `RunRepository`, `DocumentService`, `OnlinePolicy` và `ConnectorGateway`; gateway kiểm `OnlinePolicy` ở sát biên gửi. Các tên `QuyTrinh`, `BuocThaoTac`, `PhienChay`, `BanGhiXuLy`, `SuKienNhatKy`, `TaiLieuNguon`, `TruongDuLieu`, `GoiChiaSe`, `ChinhSachOnline` trong mô hình miền SRS được thể hiện bằng tệp workflow, tham số JSON, DTO và các bảng mục 1.3.

#### 2.2. UC-01 Quản lý và chạy quy trình theo dòng

Người thiết kế tạo hoặc nạp workflow, dùng recorder trên cửa sổ mẫu, dừng ghi để nhận chuỗi bước có thể sửa, đổi thứ tự, gán tham số hoặc gom thành quy trình con. Recorder lưu kiểu thao tác, mục tiêu và giá trị mẫu trong phạm vi quyền. Với trường nhạy cảm, người thiết kế dùng tham chiếu tham số hoặc kho bí mật đã cấu hình. Khi lưu, kiểm trình tự bước, tham chiếu quy trình con, bảo toàn định dạng OpenRPA và nạp lại để so khớp.

Người vận hành chọn tệp và ánh xạ cột/biến. Bước đọc chuẩn hóa kiểu, chuỗi Unicode và ô rỗng theo cấu hình; định dạng lỗi báo tại nguồn. Mỗi lần lặp tạo một bản ghi tiến độ. Workflow đợi trạng thái có timeout, giới hạn retry, tách nhánh lỗi. Thứ tự chọn mục tiêu theo BR-01: giao diện dữ liệu/API được cấp quyền, selector UIA, rồi nhận dạng ảnh/OCR vùng hoặc tọa độ khi cấu hình cho phép. Một ứng viên duy nhất và kiểm focus hợp lệ là điều kiện gần thời điểm phát chuột/phím. Sai, mất hoặc nhiều ứng viên trả MSG-01; timeout/hết lượt trả MSG-02.

```mermaid
sequenceDiagram
    actor U as Người vận hành
    participant C as Điều phối
    participant T as Kiểm mục tiêu
    participant R as Kho tiến độ
    participant W as OpenRPA
    U->>C: Chạy phiên và dữ liệu đã chọn
    C->>W: Nạp và kiểm phiên bản
    C->>T: Kiểm ứng dụng, cửa sổ, mục tiêu
    alt Mục tiêu hợp lệ
        C->>R: Commit dấu trước thao tác ghi
        C->>T: Kiểm focus ngay trước phát
        alt Focus vẫn hợp lệ
            C->>W: Thực thi và yêu cầu xác minh
            W-->>C: Kết quả và bằng chứng
            C->>R: Commit trạng thái và sự kiện
        else Focus đã đổi trước khi phát
            C->>R: Lưu chưa phát và tạm dừng
        end
    else Mục tiêu sai hoặc mất
        C->>R: Lưu tạm dừng và lý do
    end
    C-->>U: Trạng thái và thao tác khả dụng
```

#### 2.3. UC-02 PDF/OCR và soát trường

Người vận hành cung cấp PDF/ảnh có quyền đọc và mẫu trích theo DEC-04. `DocumentService` đọc theo trang, ưu tiên lớp chữ đạt điều kiện của mẫu. Trang scan được render qua PDFium rồi chuyển Tesseract `vie`/`eng`. Giữ thứ tự trang và định vị vùng bằng tọa độ theo trang nguồn. Trường rỗng hoặc sai kiểu/mẫu chuyển REVIEW và hiển thị MSG-03. Giá trị sửa được kiểm lại trước khi cấp vào biến workflow. PDF mã hóa, tệp hỏng hoặc trang lỗi sinh chẩn đoán ở mức tệp/trang; việc tiếp tục lô theo DEC-04.

```mermaid
sequenceDiagram
    actor U as Người vận hành
    participant C as Điều phối
    participant D as Xử lý tài liệu
    participant R as Kho tiến độ
    U->>C: Chọn PDF hoặc ảnh và mẫu trích
    C->>D: Đọc nguồn và trích theo trang
    loop Từng trang
        alt Có lớp chữ dùng được
            D->>D: Đọc chữ và vị trí
        else Trang scan hoặc ảnh
            D->>D: Render và OCR cục bộ
        end
    end
    D-->>C: Trường, trạng thái và tham chiếu vùng
    C->>R: Lưu nguồn và trường
    alt Có trường cần soát
        C-->>U: Hiện đúng trang, vùng và lý do
        U->>C: Sửa giá trị và xác nhận
        C->>D: Kiểm lại giá trị sửa
        D-->>C: Kết quả kiểm hợp lệ
        C->>R: Lưu kết quả soát
    end
    C-->>U: Giá trị sẵn sàng hoặc tiếp tục chờ soát
```

#### 2.4. UC-03 Tiếp quản, đối chiếu và phục hồi

Tạm dừng đóng quyền phát mới và hiển thị bước cùng bản ghi hiện hành. Người vận hành tiếp quản cửa sổ đích. Khi chọn Tiếp tục, điều phối kiểm lại cửa sổ/focus, bản ghi nghiệp vụ và vị trí bước. Nếu đích có thể đã nhận ghi, mở luồng đối chiếu cùng khóa và bằng chứng đã có. Người vận hành bàn giao bằng chứng theo DEC-03, sau đó điều phối lưu quyết định trước khi phát thêm thao tác. Hủy/Dừng khẩn cấp giữ phần đã xác nhận và phần chưa rõ, thực hiện bảo toàn bàn phím/chuột ở trạng thái an toàn và tuân theo BR-09.

```mermaid
sequenceDiagram
    actor U as Người vận hành
    participant C as Điều phối
    participant R as Kho tiến độ
    participant T as Kiểm mục tiêu
    U->>C: Tiếp tục hoặc mở luồng phục hồi
    C->>R: Đọc phiên, bước và dấu ghi gần nhất
    C->>T: Kiểm cửa sổ, bản ghi và vị trí bước
    alt Ngữ cảnh sai
        C-->>U: Tạm dừng và hiển thị sai lệch
    else Kết quả ghi còn chưa rõ
        C-->>U: Yêu cầu đối chiếu tại đích
        U->>C: Cung cấp bằng chứng đã ghi hoặc chưa ghi
        C->>R: Lưu quyết định đối chiếu
        C-->>U: Chuyển tiếp, cấp lượt thử còn lại hoặc giữ chờ
    else Có điểm xác nhận phù hợp
        C-->>U: Tiếp tục từ đúng bước
    end
```

#### 2.5. UC-04 Connector và AI có kiểm soát

Điều kiện gửi gồm máy được phép, Online đang bật, operation và endpoint được cấp, quyền cho từng loại dữ liệu, chứng thực khả dụng. Trợ lý có quyền đề xuất thì kế hoạch chỉ hiển thị để người dùng duyệt. Kế hoạch đủ quyền thực thi được phân tích thành các bước đã công bố, xác nhận quyền và đưa vào bộ thực thi chung. Tắt Online làm đổi thế hệ chính sách đang có hiệu lực, chặn yêu cầu mới và hủy yêu cầu đang gửi nếu khả thi. Mất mạng hoặc hủy sau điểm gửi có thể tạo trạng thái UNKNOWN. Bật lại chỉ mở quyền tạo yêu cầu đủ điều kiện; gửi lại cần kết quả đối chiếu hoặc hợp đồng idempotency đã xác nhận cho cùng operation.

```mermaid
sequenceDiagram
    actor U as Người vận hành
    participant C as Điều phối
    participant P as Chính sách online
    participant G as Cổng kết nối
    participant S as Dịch vụ được phép
    U->>C: Bắt đầu bước online hoặc yêu cầu AI
    C->>P: Kiểm chế độ và quyền
    alt Đủ quyền gửi
        C->>G: Gửi thao tác đã ghi dấu
        G->>P: Kiểm hiệu lực sát biên gửi
        G->>S: Gửi HTTPS đã được phép
        alt Phản hồi đủ bằng chứng
            S-->>G: Kết quả xác định
            G-->>C: Kết quả hoặc kế hoạch
        else Tắt online hoặc mất mạng sau điểm gửi
            G-->>C: Yêu cầu chưa rõ kết quả
        end
    else Thiếu chế độ hoặc quyền
        C-->>U: MSG-06 và hướng xử lý
    end
```

### 3. Đặc tả lớp và hợp đồng

Bảng giữ ánh xạ kiến trúc mục tiêu. Xem chữ ký thực tế, các cổng đã có và các lớp còn dự kiến trong [phụ lục hợp đồng lớp](classes.md).

Các chữ ký mô tả thiết kế mục tiêu. Kết quả đặt trong DTO bất biến có mã kết quả và thông tin đã lọc. `CancellationToken` truyền qua tác vụ dài. Lệnh hủy ngăn việc mới. Đối với bước có thể đã phát, lưu kết quả theo bằng chứng với thời hạn ghi nhật ký riêng. [Chữ ký và kiểu dữ liệu](classes.md).

| Gói / lớp | Dữ liệu và phụ thuộc | Phương thức | Hợp đồng kết quả và lỗi |
| --- | --- | --- | --- |
| `Presentation.RunViewModel` | Mã phiên, ảnh chụp trạng thái, bước hiện hành, quyền thao tác; `ExecutionCoordinator` | `StartAsync(runSpec, mode, ct)`, `PauseAsync(runId)`, `ResumeAsync(runId, ct)`, `CancelAsync(runId)`, `EmergencyStopAsync(runId)` | Lệnh dành cho đúng trạng thái phiên. Dùng bản cập nhật có phiên và phiên bản trạng thái để bỏ bản tin cũ. Lỗi trình bày theo MSG-01–06 và cập nhật sau khi điều phối xác nhận. |
| `Application.ExecutionCoordinator` | Phiên, bản ghi, bản workflow đã ghim, quyền phát desktop, ngân sách retry; phụ thuộc 6 lớp bên dưới | `StartAsync(runSpec, mode, ct)`, `ResumeAsync(runId, ct)`, `ExecuteStepAsync(context, step, ct)`, `ReconcileAsync(context, evidence, ct)`, `PauseAsync(runId)`, `CancelAsync(runId)`, `EmergencyStopAsync(runId)` | Trả tiến độ hoặc yêu cầu tạm dừng/đối chiếu. Luồng bước kiểm quyền, chuẩn bị trạng thái, gọi adapter, xác minh và commit. Bước chỉ đọc có thể thử lại theo giới hạn; thao tác có tác động mơ hồ chuyển REVIEW. Khi có lệnh dừng, thu hồi quyền phát và hủy công việc hợp tác. |
| `Infrastructure.WorkflowAdapter` | Tệp OpenRPA, tham số và lớp tích hợp runtime | `LoadAsync(pathRef, versionHash, ct)`, `ValidateAsync(definition, dependencies, ct)`, `ExecuteAsync(boundStep, verifiedTarget, ct)` | Trả workflow hợp lệ hoặc lỗi định dạng/phụ thuộc; kết quả thực thi phân biệt chưa phát, đã phát và tác động chưa rõ. Nhận định danh offline/online từ ngữ cảnh đã kiểm tại ứng dụng. |
| `Application.TargetGuard` | Mô tả đích, ứng dụng, cửa sổ, selector, DPI, focus và bản ghi dự kiến | `ResolveAsync(targetSpec, timeout, ct)`, `VerifyContextAsync(windowRef, recordKey, stepKey, ct)` | Chỉ cấp mục tiêu khi xác định duy nhất đúng cửa sổ và ngữ cảnh. Nếu đổi cửa sổ hoặc dữ liệu sau tiếp quản thì hủy lần cấp trước. Thời hạn chờ có cấu hình. |
| `Infrastructure.RunRepository` | Kết nối SQLite và đối tượng bản ghi, yêu cầu, sự kiện | `MarkInFlightAsync(runId, recordId, stepKey, expectedState, ct)`, `RecordOutcomeAsync(context, outcome, expectedState, ct)`, `LoadRecoveryAsync(runId, ct)` | Mỗi cập nhật đi cùng event trong một transaction, đối soát số hàng sửa để phát hiện xung đột. Trả snapshot hoặc lỗi dữ liệu/tranh chấp. Recovery đọc các dấu ghi dang dở cùng nhật ký liên quan. |
| `Application.DocumentService` | Tệp có quyền đọc, mẫu và quy tắc, ảnh vùng nguồn, bộ đọc lớp chữ và OCR local | `ExtractAsync(documentRef, extractionSpec, ct)`, `ReviewAsync(fieldKey, correctedValue, ct)` | Trả kết quả từng trang và trường có nguồn. Dữ liệu sửa lại phải đúng quy tắc. Chẩn đoán trang giúp người dùng rà soát; tài nguyên render được giải phóng theo trang. |
| `Application.OnlinePolicy` | Chế độ, máy, danh sách dịch vụ được cấp, quyền thực thi AI và quyền gửi theo loại dữ liệu | `Evaluate(operation, dataClasses, machineScope)`, `SetModeAsync(mode, ct)` | Trả cho phép/từ chối và thế hệ chính sách để gateway tái kiểm. Quyền thay đổi trong lúc chuẩn bị làm lần cấp cũ hết hiệu lực. Offline mặc định từ chối đường gửi khi chính sách thiếu hoặc chưa nạp. |
| `Infrastructure.ConnectorGateway` | Chính sách online, cấu hình HTTPS, quyền bí mật và khóa thao tác | `SendAsync(request, policyGrant, ct)`, `ReconcileAsync(connector, operationKey, ct)` | Gửi qua endpoint được cấp sau lần kiểm cuối. Trả đã xác định hoặc UNKNOWN. Đối chiếu online cũng đi qua chính sách. Khóa thao tác ổn định qua các lần đối chiếu; retry giữ khóa theo khả năng dịch vụ đã được xác minh. |

#### 3.1. Kiểm soát tại các ranh giới

| Ranh giới | Bất biến |
| --- | --- |
| UI → Ứng dụng | Quyền thực thi được kiểm tại service. Giao diện dùng quyền và trạng thái để bật/tắt nút và hiển thị lý do. |
| Điều phối → Desktop | Chỉ một quyền sở hữu trên desktop, kể cả bước đến từ quy trình con hoặc kế hoạch AI đã được cấp. Kiểm mục tiêu, focus và hủy lệnh gần lần phát. |
| Điều phối → SQLite | Trạng thái và vết sự kiện đổi cùng commit. Điều kiện trạng thái kỳ vọng ngăn kết quả muộn ghi đè trạng thái đã đổi. |
| OCR → Nhập liệu | Trường VALID/CORRECTED mới xuất vào biến nhập, tọa độ nguồn giữ ổn định qua sửa. |
| Ứng dụng → Internet | Gateway là điểm gửi được kiểm soát. Đồng bộ lần cấp phát gửi và thay đổi chế độ để chặn bắt đầu sau khi chuyển Offline. Phạm vi plugin/script/trình duyệt/tiến trình con phụ thuộc DEC-06. |
| Nhật ký → Người xem | Tách chứng cứ tối thiểu đã lọc khỏi dữ liệu thô và bí mật. Định dạng/projection hiển thị áp dụng chính sách DEC-07. |

### 4. Đặc tả giao diện và thiết kế khác

Mã SCR và hình minh họa mô tả thiết kế mục tiêu. Một cửa sổ WPF hiện gộp thao tác chọn TXT, cấu hình tìm kiếm, điều khiển và trạng thái phiên.

Hình SCR minh họa bố cục mục tiêu. Các chức năng, trạng thái và quyền được xác định bằng đặc tả bên dưới và SRS §1.4. [Tệp thiết kế giao diện Figma](https://www.figma.com/design/swUcYW7eEZAldoN32k2zPw).

#### 4.1. SCR-01 Công việc

![SCR-01 Công việc](ui/SCR-01.svg)

Người thiết kế dùng Tạo mới, Mở, Sao chép hoặc Xóa theo quyền. Người vận hành chọn workflow, cấu hình đầu vào, xem phiên cũ hoặc vào Điều khiển. Danh sách hiển thị tên, trạng thái và phiên bản đang chọn. Với FR-17, hàng đợi thể hiện thứ tự, việc đang chạy và việc kế tiếp. Với FR-18, nhập hoặc xuất gói có báo cáo phụ thuộc. Thiếu ứng dụng, runtime, mô hình OCR hoặc kết nối theo manifest làm nút Chạy bị vô hiệu và hiện MSG-05. Phân kỳ FR-17/18 theo DEC-09.

#### 4.2. SCR-02 Thiết kế

![SCR-02 Thiết kế](ui/SCR-02.svg)

Người thiết kế bật/tắt ghi, xem danh sách theo thứ tự, chọn từng bước để sửa tham số, selector, kiểu thao tác, điều kiện, timeout và nhánh lỗi. Cho phép thêm, xóa, đổi thứ tự, bật/tắt bước và gom hoặc gọi quy trình con. Đổi tham số hiển thị lỗi ngay tại trường và thao tác Lưu kiểm tập hợp tham chiếu. Nếu giữ bản cũ đang được dùng trong phiên, lần lưu tạo nội dung phiên bản mới để lần chạy hiện tại giữ nguyên cấu hình. Khi rời màn hình trong lúc còn sửa, hiển thị lựa chọn lưu, bỏ thay đổi hoặc ở lại.

#### 4.3. SCR-03 Quan sát

![SCR-03 Quan sát](ui/SCR-03.svg)

Vùng tài liệu hiển thị trang/ảnh gốc với khung vùng và vị trí trang. Vùng trường hiển thị tên, giá trị hiện hành, trạng thái và lỗi kiểm tra. Chọn trường cuộn đến trang/vùng tương ứng. Nhập giá trị sửa rồi Xác nhận để chạy lại kiểm tra; nếu sai, giữ REVIEW và tập trung vào trường lỗi. Lớp phủ quan sát desktop đánh dấu mục tiêu đã xác định. Khi thay đổi tỷ lệ DPI, màn hình hoặc độ phóng đại tài liệu, phải biến đổi từ tọa độ gốc và kiểm lại vùng điều khiển đích trước khi phát thao tác.

#### 4.4. SCR-04 Điều khiển

![SCR-04 Điều khiển](ui/SCR-04.svg)

Bảng điều khiển hiển thị workflow, bản ghi, bước đang chạy và nhóm lệnh. Chạy từng bước/Chạy toàn bộ xuất hiện ở Chờ. Tạm dừng khả dụng khi đang chạy, Tiếp tục khả dụng ở Tạm dừng và yêu cầu tái kiểm ngữ cảnh, Hủy/Dừng khẩn cấp kết thúc lượt. Đối chiếu tại trạng thái REVIEW điều hướng sang kết quả hoặc nguồn liên quan. Panel thu gọn hoặc di chuyển được; khi mở rộng/thu gọn phải giữ vùng thao tác đích và kiểm focus sau khi người vận hành bấm lệnh. Hiển thị cả trạng thái chờ khi việc dừng đang được ghi bền.

#### 4.5. SCR-05 Kết quả

![SCR-05 Kết quả](ui/SCR-05.svg)

Hiển thị bảng tiến độ có mã bản ghi, bước, trạng thái và thời điểm. Nhóm tổng hợp Hoàn thành từ CONFIRMED, Lỗi từ FAILED, Chờ đối chiếu từ UNKNOWN hoặc dấu ghi dang dở cần đối chiếu. Bản ghi chưa đến lượt/đang thực hiện có nhãn riêng và không cộng vào các tổng kết quả. Chọn dòng để xem sự kiện đã lọc, bằng chứng đủ quyền và MSG-04 nếu chưa rõ tác động. Hủy/dừng vẫn cho xem phần thay đổi đã xác nhận và phần chưa rõ. Loại thông tin nhận diện người/máy, dữ liệu gốc và thời hạn xem theo DEC-07.

#### 4.6. SCR-06 Trợ lý online

![SCR-06 Trợ lý online](ui/SCR-06.svg)

Hiện công tắc và trạng thái Offline/Online, quyền đề xuất/thực thi AI và quyền gửi từng loại dữ liệu. Khi Offline, vùng nhập yêu cầu gửi bị vô hiệu, lối về workflow và công cụ local vẫn dùng được. Khi Online, hiển thị kế hoạch để người vận hành xem hoặc chỉnh theo quyền; hành động chạy phải tạo phiên hoặc bước trong bộ thực thi chung. Tắt online, mất mạng hoặc thiếu quyền hiển thị MSG-06 và trạng thái yêu cầu; với tác động chưa rõ, hiển thị đối chiếu thay cho lệnh gửi lại trực tiếp.

#### 4.7. Điều hướng, khả năng tiếp cận và thông báo

| Trạng thái / sự kiện | Phản hồi UI | Sau thao tác |
| --- | --- | --- |
| Sai cửa sổ, focus hoặc bản ghi sau tiếp quản | MSG-01 tại SCR-04, hiện đích kỳ vọng và bước | Giữ tạm dừng, tái kiểm khi người vận hành xác nhận đã chỉnh. |
| Hết timeout hoặc lượt thử | MSG-02 hiện bước, điều kiện chờ và số lượt đã dùng | Theo nhánh lỗi đã cấu hình hoặc tạm dừng. |
| Trường OCR thiếu/sai | MSG-03 tại SCR-03, hiện tệp, trang và vùng | Sửa giá trị và kiểm lại trước khi nhập. |
| Tác động ghi chưa rõ | MSG-04 tại SCR-05, hiện mã bản ghi và bằng chứng được phép xem | Đối chiếu ở đích; giữ chờ nếu thiếu bằng chứng. |
| Thiếu phụ thuộc | MSG-05 tại SCR-01, hiện danh sách còn thiếu | Kiểm lại khi môi trường đã được bổ sung. |
| Offline hoặc thiếu quyền online | MSG-06 tại SCR-06, hiện quyền thiếu và các bước liên quan | Giữ chế độ và thao tác local theo quyền; đối chiếu yêu cầu cũ nếu cần. |

Ưu tiên tên điều khiển tiếng Việt đọc được bằng công nghệ hỗ trợ, thứ tự Tab theo luồng thao tác và nhãn trạng thái bằng văn bản. Các cập nhật tiến độ nền không giành focus từ cửa sổ đích. Phím dừng khẩn cấp, hành vi focus, độ trễ và bố cục đa màn hình cần được thử trên ma trận DEC-02/08.

#### 4.8. Hàng đợi, gói chia sẻ và triển khai offline

FR-17 dùng thứ tự đã chọn trên SCR-01, chạy tuần tự theo quyền desktop. Quy trình con chạy dưới cùng phiên hoặc ngữ cảnh điều phối của cha, kế thừa quyền và ghi đường dẫn bước để truy vết. Chính sách xử lý việc kế tiếp khi việc trước tạm dừng/dừng và yêu cầu giữ hàng đợi qua khởi động cần thống nhất trong DEC-09 trước khi công bố.

FR-18 đóng gói workflow nguyên định dạng và manifest JSON có phiên bản ứng dụng, runtime, ứng dụng đích, mô hình OCR và connector phụ thuộc. Bộ nhập kiểm dung lượng, đường dẫn trong gói, định dạng, phiên bản và phụ thuộc trước khi đăng ký workflow. Thông tin xác thực được tham chiếu theo cấu hình máy đích và nằm ngoài gói. Phạm vi định dạng, giới hạn tệp và cách ánh xạ tệp tham chiếu là phần cần PoC.

Bộ cài offline cần đủ phụ thuộc, mô hình OCR và manifest phiên bản/giấy phép. Đường dẫn dữ liệu cục bộ tách biệt với tệp cài đặt. Nâng cấp kiểm phiên bản lược đồ, bảo toàn nghĩa của trạng thái và giữ khả năng đọc workflow lịch sử. Chiến lược migration cho bản tiếp theo cần kịch bản sao lưu/khôi phục có thử nghiệm. Việc đóng gói Inno Setup và các thư viện native chờ thử trên máy Windows đích.

### 5. Truy vết và kiểm chứng

#### 5.1. Ma trận yêu cầu chức năng

Mã UC, BR, AC và TC theo SRS. Ma trận mô tả kế hoạch kiểm chứng; xem [Báo cáo 5](../Bao%20cao%205/Report5.0_Test_Documentation.md) để đối chiếu kết quả đã ghi cho từng môi trường thử. Các phép thử TXT chỉ xác nhận hành vi trong phạm vi bản thử.

| FR | UC / quy tắc | Thành phần / dữ liệu | UI | AC / TC |
| --- | --- | --- | --- | --- |
| FR-01 Quản lý workflow | UC-01 | WorkflowAdapter, chỉ mục `workflow`, tệp định dạng OpenRPA | SCR-01 | AC-01 / TC-01 |
| FR-02 Ghi thao tác | UC-01 | Recorder OpenRPA qua adapter, bước trong tệp workflow | SCR-02 | AC-02 / TC-02 |
| FR-03 Sửa bước, nhóm và quy trình con | UC-01 | WorkflowAdapter, validation cấu trúc workflow | SCR-02 | AC-03 / TC-03 |
| FR-04 Thao tác chuột | UC-01; BR-01/02 | TargetGuard + WorkflowAdapter, `event` | SCR-04 | AC-04 / TC-04 |
| FR-05 Thao tác phím | UC-01; BR-02 | TargetGuard + WorkflowAdapter, `event` | SCR-04 | AC-05 / TC-05 |
| FR-06 Mục tiêu, cửa sổ và focus | UC-01/03; BR-02/03 | TargetGuard, `run`, `event` | SCR-04 | AC-06 / TC-06 |
| FR-07 Nhận diện mục tiêu | UC-01; BR-01/02 | TargetGuard, mô tả mục tiêu trong bước | SCR-02/03 | AC-07 / TC-07 |
| FR-08 Đọc và ánh xạ dữ liệu | UC-01 | Adapter tệp, `record.item_key`, ánh xạ tham số | SCR-02 | AC-08 / TC-08 |
| FR-09 Lặp, điều kiện và retry | UC-01; BR-03/05 | ExecutionCoordinator, workflow, `record`/`event` | SCR-02/04 | AC-09 / TC-09 |
| FR-10 Đọc PDF và OCR local | UC-02; BR-07 | DocumentService, `document` | SCR-03 | AC-10 / TC-10 |
| FR-11 Soát và sửa OCR | UC-02; BR-07 | DocumentService, `field` và vùng nguồn | SCR-03 | AC-11 / TC-11 |
| FR-12 Trích và kiểm trường | UC-02; BR-07 | DocumentService, mẫu trích, `field.state` | SCR-03 | AC-12 / TC-12 |
| FR-13 Điều khiển thực thi | UC-01/03; BR-08/09 | RunViewModel, ExecutionCoordinator, `run.state` | SCR-04 | AC-13 / TC-13 |
| FR-14 Tiến độ và nhật ký | UC-01–03; BR-04/09 | RunRepository, `record`/`event` | SCR-05 | AC-14 / TC-14 |
| FR-15 Tiếp quản thủ công | UC-03; BR-08 | ExecutionCoordinator, TargetGuard, `run`/`record.step_key` | SCR-03/04 | AC-15 / TC-15 |
| FR-16 Phục hồi và đối chiếu | UC-03; BR-04/06/08 | RunRepository, `record.proof`, `event` và khóa đối chiếu | SCR-05 | AC-16 / TC-16 |
| FR-17 Hàng đợi và quy trình con | UC-01; một tác vụ/desktop | ExecutionCoordinator, WorkflowAdapter, `run`/`event`; DEC-09 | SCR-01 | AC-17 / TC-17 |
| FR-18 Gói chia sẻ | UC-01; NFR-02 | WorkflowAdapter, manifest JSON, chỉ mục `workflow`; DEC-09 | SCR-01 | AC-18 / TC-18 |
| FR-19 Công tắc online và connector | UC-04; BR-06, SRS §3.8 | OnlinePolicy, ConnectorGateway, `setting`/`request`/`event` | SCR-06 | AC-19 / TC-19 |
| FR-20 AI đề xuất/thực thi qua quyền | UC-04; BR-01/02, SRS §3.8 | OnlinePolicy, ConnectorGateway, ExecutionCoordinator, `run`/`request` | SCR-06 | AC-20 / TC-20 |
| FR-21 | UC-01–UC-08 | ProfileStore | SCR-01 | TC-30 |
| FR-22 | UC-05 | DocumentIntake | SCR-07 | TC-31 |
| FR-23 | UC-05, UC-06 | TemplateRenderer | SCR-07 | TC-32 |
| FR-24 | UC-06 | ReportBuilder | SCR-08 | TC-33 |
| FR-25 | UC-07 | KnowledgeStore | SCR-09 | TC-34 |
| FR-26 | UC-04, UC-07 | ProviderRouter | SCR-06 | TC-35 |
| FR-27 | UC-04, UC-07 | ConsentPolicy | SCR-06 | TC-36 |
| FR-28 | UC-04 | PlanValidator | SCR-06 | TC-37 |
| FR-29 | UC-07 | AnswerResolver | SCR-10 | TC-38 |
| FR-30 | UC-07 | SubmissionGuard | SCR-10 | TC-39 |
| FR-31 | UC-08 | TaskSchedulerService | SCR-11 | TC-40 |
| FR-32 | UC-01, UC-08 | DesktopLease | SCR-04 | TC-41 |
| FR-33 | UC-05, UC-08 | BackupService | SCR-12 | TC-42 |
| FR-34 | UC-05 | SessionConnector | SCR-07 | TC-43 |

#### 5.2. Đối chiếu yêu cầu phi chức năng

| NFR | Ca theo SRS | Thiết kế cần kiểm chứng |
| --- | --- | --- |
| NFR-01 Offline | TC-21 | Cài sạch khi ngắt Internet, chạy workflow với OCR local, gói đủ phụ thuộc. |
| NFR-02 Bảo mật | TC-22 | Từ chối tệp/connector không có quyền và vắng bí mật trong nhật ký/gói. |
| NFR-03 Riêng tư | TC-23 | Kiểm lưu giữ/xóa ảnh, OCR và lịch sử theo DEC-07. |
| NFR-04 Tin cậy | TC-16 | Dừng/ngắt trước và sau tác động; đối soát kết quả và số bản ghi trùng. |
| NFR-05 Dễ sử dụng | TC-02/03 | Người dùng mẫu ghi, sửa và lưu workflow bằng UI. |
| NFR-06 Hiệu năng | TC-24 | Đo RAM, OCR, độ phản hồi UI và thời gian dừng theo DEC-08. |
| NFR-07 Tương thích | TC-25 | Ma trận Windows, ứng dụng đích, DPI/đa màn hình, tọa độ và focus. |
| NFR-08 Bảo trì | TC-26 | Thay adapter OCR/connector ở cổng đã định mà giữ lõi thực thi. |
| NFR-09 Triển khai | TC-27 | Cài mới và nâng cấp offline, mở workflow cũ, kiểm manifest. |
| NFR-10 Kiểm toán | TC-28 | So DB với ba phiên mẫu offline/online/mất mạng, kiểm chế độ theo sự kiện. |
| NFR-11 Nguồn mở | TC-29 | Đối chiếu phiên bản, giấy phép và commit đã đóng gói. |
| NFR-12 | QA-12 | Kiểm tra bộ cài và chạy OCR bằng CPU khi ngắt mạng. |
| NFR-13 | QA-13 | Đối chiếu dấu tiếng Việt, ngày, số và mã có số 0 đầu. |
| NFR-14 | QA-14 | Thay nhà cung cấp thử nghiệm, kiểm tra quyền và nhật ký không lộ khóa. |
| NFR-15 | QA-15 | Kiểm tra gói xuất, nhật ký và khôi phục trên kho thử. |

#### 5.3. Quyết định triển khai

| Mã | Quyết định hoặc việc cần chốt |
|---|---|
| DEC-01 | Dùng SATW · Trợ lý tự động hóa máy tính trong bộ tài liệu v2.0. |
| DEC-02 | Windows/CPU/quyền/DPI/đa màn hình. Ma trận đích cần chốt trước chạy TC-21/25/27. |
| DEC-03 | Ứng dụng đích, workflow đại diện, khóa đối chiếu và tiêu chí bằng chứng đã ghi/chưa ghi. Cần cho FR-06/07/16. |
| DEC-04 | Bộ PDF/ảnh, danh sách trường, quy tắc và cách xử lý trang lỗi trong lô. Cần cho FR-10–12. |
| DEC-05 | FR-31 thuộc P2. Khi khóa máy, tác vụ UI phải chờ. Cần chốt cách xử lý lịch bị lỡ và tệp chưa ghi xong. |
| DEC-06 | Danh sách connector/AI, quyền gửi loại dữ liệu, hành vi idempotency và phạm vi plugin/script/trình duyệt/tiến trình con. Cần cho FR-19/20. |
| DEC-07 | Quyền màn hình và dữ liệu, lưu, xóa và thời hạn lưu ảnh/OCR/log. Cần trước khi vận hành với dữ liệu thực. |
| DEC-08 | RAM đỉnh, tốc độ và độ chính xác OCR trước sửa, độ trễ UI/dừng và quy mô lô đo trên máy và bộ mẫu đã chọn. |
| DEC-09 | FR-17 và FR-18 thuộc phạm vi. Chốt phiên bản phát hành sau khi kiểm hàng đợi và gói thiếu phụ thuộc. |

## 6. Thiết kế bổ sung

Các lớp dịch vụ và màn hình ở mục này là hợp đồng mục tiêu. Việc có bảng trong DDL hoặc phép thử lược đồ chỉ xác nhận phần dữ liệu được kiểm.

### 6.1. Giao diện và hợp đồng

| Màn hình | Lệnh và dữ liệu | Phản hồi khi có ngoại lệ |
|---|---|---|
| SCR-07 Tiếp nhận | DocumentIntake tạo bản làm việc theo mã nguồn, TemplateRenderer nhận trường đã duyệt và phiên bản mẫu. SessionConnector chỉ dùng phiên đã đăng nhập. | Giữ nguyên bản gốc. Trùng tên sinh hậu tố. Phiên hết hạn yêu cầu người dùng đăng nhập lại. |
| SCR-08 Báo cáo | ReportBuilder nhận kỳ, đơn vị, chỉ tiêu và khóa nguồn, trả bản nháp cùng tập đóng góp. | Khác đơn vị tách nhóm. Bản trùng khác giá trị chờ soát. Tồn lấy cuối kỳ. Tỷ lệ tính từ tổng, mẫu 0 không tính. |
| SCR-09 Kho | KnowledgeStore ghi phiên bản theo câu hỏi chuẩn hóa và nguồn. Tìm theo văn bản và lọc trạng thái xác minh. | Hai nguồn trái nhau cùng hiển thị. Không ghi đè theo vị trí đáp án. |
| SCR-10 Luyện tập | AnswerResolver trả nội dung, căn cứ và xung đột. SubmissionGuard kiểm quyền nền tảng, chế độ và kết quả trước đó. | Suggest chỉ hiển thị, Manual dừng trước nộp. Auto còn thiếu điều kiện phải chờ. |
| SCR-11 Lịch | TaskSchedulerService sinh khóa lần kích hoạt từ lịch hoặc phiên bản tệp. DesktopLease xin quyền qua M03. | Khóa máy hoặc bận thì chờ. Tệp chưa ổn định chưa được xử lý. Hạn việc không tự phát sinh lượt chạy. |
| SCR-12 Sao lưu | BackupService tạo ảnh chụp nhất quán của kho và tệp, kèm phiên bản, kích thước và SHA-256. | Khôi phục vào vùng tạm. Kiểm đường dẫn, toàn vẹn và FK trước khi đổi kho. Giữ bản cũ để quay lại. |

SCR-01 nạp cấu hình từng hồ sơ bằng ProfileStore. SCR-06 cho chọn Web AI thủ công hoặc API. ProviderRouter mặc định ngân sách 0 và không tự chuyển nhà cung cấp. ConsentPolicy kiểm riêng văn bản, ảnh, tệp, thực thi và gửi cuối. Mỗi lần đổi quyền vô hiệu hóa giấy phép gửi cũ. Không truyền khóa hoặc kho cá nhân cho M09. PlanValidator chỉ nhận bước có trong danh mục, kiểm phụ thuộc và đánh dấu bước cần mạng trước khi lưu vào M02.

### 6.2. Trình tự kích hoạt và phục hồi

```mermaid
sequenceDiagram
    participant S as M11
    participant R as M03
    participant DB as SQLite
    participant W as M04
    S->>R: Mã việc và khóa kích hoạt
    R->>DB: Tạo run và task_run cùng giao dịch
    alt Trùng khóa
        DB-->>R: Rollback và trả phiên cũ
    else Cần giao diện
        R->>W: Kiểm khóa máy, quyền và đích
        alt Chưa sẵn sàng
            R->>DB: Lưu chờ và lý do
        else Đủ điều kiện
            R->>DB: Ghi IN_FLIGHT trước thao tác
            R->>W: Phát một lần
            W-->>R: Bằng chứng hoặc chưa rõ
            R->>DB: Ghi kết quả và sự kiện
        end
    else Chỉ xử lý tệp
        R->>R: Chạy nền theo quyền tệp
    end
```

Thiết kế mục tiêu của M03 dùng mutex có tên theo phiên desktop và hàng đợi nội bộ. Bản thử có khóa điều phối trong một instance và thực thi TXT nền. Khi mutex bị bỏ dở phải kiểm tra các lần ghi chưa xác nhận trước khi phát lại. Không giữ giao dịch SQLite trong lúc chờ giao diện hoặc gọi mạng. Khi dừng khẩn, khóa phát mới, nhả đầu vào do SATW giữ rồi ghi nhận tác động còn nghi vấn.

### 6.3. ERD bổ sung và đề xuất nâng lược đồ

```mermaid
erDiagram
    workflow o|--o{ personal_task : assigns
    personal_task ||--o{ task_run : schedules
    run ||--o| task_run : identifies
    run ||--o{ record : processes
    record ||--o| review_hold : pauses
    record ||--o{ report_source : contributes
    report_draft ||--o{ report_source : traces
    knowledge_entry {
        TEXT question_key PK
        TEXT source_ref PK
        INTEGER revision PK
        TEXT answer
        INTEGER verified
    }
```

![Bảng và khóa ngoại bổ sung](diagrams/Extension.svg)

Trang Extension dùng mũi tên từ khóa ngoại đến bảng cha. Quan hệ run → workflow được vẽ ở trang ERD lõi. Xem [từ điển và chỉ mục](database/Dictionary.md) và [SQL đề xuất](database/upgrade-v2.sql). SQL chỉ dành cho bản sao thử nghiệm. Trình đọc hiện tại từ chối user_version khác 1.

Giữ [DDL khởi tạo v1](database/schema.sql) cho bản thử hiện tại. Đoạn dưới là thiết kế nâng cấp, chưa bật trong ứng dụng. Chỉ chạy trên bản sao đã xác nhận user_version = 1. Bật FK mỗi kết nối. Nếu lỗi, rollback và giữ kho trước nâng cấp. Kiểm phiên bản trình đọc trước khi thay kho.

```sql
PRAGMA foreign_keys = ON;
BEGIN IMMEDIATE;
CREATE TABLE personal_task (
 id TEXT PRIMARY KEY NOT NULL, workflow_id TEXT REFERENCES workflow(id),
 title TEXT NOT NULL CHECK(length(trim(title))>0), due_at TEXT,
 trigger_kind TEXT NOT NULL CHECK(trigger_kind IN ('MANUAL','TIME','FILE')),
 trigger_value TEXT, needs_ui INTEGER NOT NULL CHECK(needs_ui IN (0,1)),
 CHECK(trigger_kind='MANUAL' OR length(trim(coalesce(trigger_value,'')))>0)
);
CREATE INDEX ix_task_due ON personal_task(due_at);
CREATE TABLE task_run (
 task_id TEXT NOT NULL REFERENCES personal_task(id),
 occurrence TEXT NOT NULL, run_id TEXT NOT NULL UNIQUE REFERENCES run(id),
 PRIMARY KEY(task_id,occurrence)
);
CREATE TABLE knowledge_entry (
 question_key TEXT NOT NULL, source_ref TEXT NOT NULL, revision INTEGER NOT NULL CHECK(revision>0),
 answer TEXT NOT NULL, verified INTEGER NOT NULL CHECK(verified IN (0,1)),
 PRIMARY KEY(question_key,source_ref,revision)
);
CREATE TABLE report_draft (
 id TEXT PRIMARY KEY NOT NULL, period_key TEXT NOT NULL, unit TEXT NOT NULL,
 template_version TEXT NOT NULL
);
CREATE TABLE report_source (
 draft_id TEXT NOT NULL REFERENCES report_draft(id), source_key TEXT NOT NULL,
 record_id TEXT NOT NULL REFERENCES record(id), metric TEXT NOT NULL,
 PRIMARY KEY(draft_id,metric,source_key)
);
CREATE INDEX ix_report_record ON report_source(record_id);
CREATE TABLE review_hold (
 record_id TEXT PRIMARY KEY NOT NULL REFERENCES record(id),
 reason TEXT NOT NULL, created_at TEXT NOT NULL
);
PRAGMA user_version = 2;
COMMIT;
```

Khóa nguồn báo cáo là định danh nghiệp vụ chuẩn hóa theo chỉ tiêu, không dùng tên tệp. Tạo bản nháp và toàn bộ dòng nguồn cùng một giao dịch. Với BR-11, review_hold là dấu chờ người dùng gắn với bản ghi. Khi có dấu chờ, UI vẫn hiển thị trạng thái ghi thực tế bên cạnh lý do. Xóa dấu chờ và ghi sự kiện sau khi xác minh. UNKNOWN không chuyển thành CONFIRMED chỉ vì người dùng đóng hộp thoại.

Đã kiểm DDL trên SQLite 3.55.0 trong bộ nhớ, không có lỗi toàn vẹn hay FK. Hai nguồn khác nhau cùng tồn tại. Thử chèn trùng phiên bản, tham chiếu lượt chạy không tồn tại và lịch thiếu điều kiện đều bị từ chối. Chưa thử nâng cấp kho người dùng thật.

### 6.4. Biên dữ liệu, giao dịch và ngoại lệ v2

| Luồng | Dữ liệu vào và xử lý | Kết quả lưu hoặc ngoại lệ | Truy vết |
|---|---|---|---|
| Tiếp nhận và điền mẫu | Lấy nguồn từ tệp/chế độ nhập được cấp. Ghim phiên bản mẫu, ghi tham chiếu nguồn và SHA-256 để đối soát. Sinh tên bản làm việc từ trường đã duyệt, cấp tên riêng khi trùng. | Tệp gốc giữ nguyên. Thiếu trường bắt buộc thì chờ soát và chỉ rõ tệp/trang/vùng; tác vụ xuất dùng mẫu đã ghim. Với website/email, phiên hết hạn thì chuyển chờ đăng nhập của người dùng. | FR-22/23/34 · TC-31/32/43 |
| Tổng hợp cá nhân | Input gồm kỳ, phạm vi, đơn vị, chỉ tiêu và khóa nguồn. Khử trùng theo khóa, tách đơn vị, chuyển xung đột giá trị sang soát. | Commit bản nháp và danh sách bản ghi đóng góp cùng nhau. Chọn số tồn ở cuối kỳ, tính tỷ lệ từ tổng tử/mẫu, hiển thị chưa tính khi mẫu 0. | FR-24 · TC-33 |
| Kho kiến thức | Chuẩn hóa câu hỏi để tìm, giữ đáp án theo nội dung, nguồn, phiên bản và trạng thái xác minh. | Hai nguồn đối nghịch được truy ra đồng thời. Chọn một nguồn để xác minh tạo mốc mới, bảo toàn bản cũ và căn cứ. | FR-25 · TC-34 |
| Dịch vụ và kế hoạch AI | M08 kiểm máy, chế độ, nhà cung cấp, quyền loại dữ liệu và ngân sách trước khi gửi. Web AI thủ công dùng phiên do người dùng mở. M09 nhận kế hoạch và kiểm bước, quyền, phụ thuộc, chế độ trước khi lưu/chạy. | Phí chưa rõ hoặc hạn mức 0 trong chế độ miễn phí thì dừng. Chuyển dịch vụ là quyết định có kiểm quyền mới. Kế hoạch offline nêu chính xác bước còn cần mạng. Nội dung đầu vào chỉ là dữ liệu, quyền luôn lấy từ cấu hình người dùng. | FR-26–28; BR-12 · TC-35–37 |
| Trợ lý học tập | Chọn AI First, AI Verify hoặc Knowledge Only. Tách lựa chọn trả lời với việc điền/nộp. M03 kiểm lại câu hỏi, trạng thái đã điền và đích trước bước tác động. | Suggest hiển thị gợi ý, Manual chờ người nộp. Auto chờ nếu nền tảng không cho phép, thiếu quyền nộp, còn xung đột hoặc lần nộp trước chưa rõ. Đối chiếu theo nội dung đáp án khi thứ tự thay đổi. | FR-29/30 · TC-38/39 |
| Lịch và tác vụ nền | Hạn việc độc lập với lịch kích hoạt. Dùng mã lần kích hoạt có tính lặp an toàn. Chờ tệp ổn định trước xử lý; bộ điều phối cấp quyền desktop sau kiểm máy và cửa sổ. | Một lần kích hoạt chỉ tạo một phiên. Khóa máy hoặc desktop bận thì tác vụ UI chờ. Tác vụ chỉ xử lý tệp đủ quyền có thể tiếp tục nền. | FR-31/32; BR-13 · TC-40/41 |
| Hồ sơ và sao lưu | Dùng vùng dữ liệu cục bộ của hồ sơ Windows. Sao lưu bao gồm ảnh chụp kho nhất quán, tệp được phép và manifest phiên bản/băm. | Kiểm tính toàn vẹn/khóa ngoại và đối chiếu toàn bộ tệp ở vùng tạm. Gói lỗi giữ kho đang dùng. Kho cũ để quay lại khi khôi phục gói hợp lệ thất bại. | FR-21/33; NFR-15 · TC-30/42 |

Kiểm chứng bổ sung NFR-12 cần kiểm manifest và chạy OCR bằng CPU ở chế độ offline. NFR-13 cần đối chiếu tên tiếng Việt, ngày, số và mã có số 0 đầu qua nguồn, UI và tệp xuất. NFR-14 cần thay nhà cung cấp mẫu, kiểm các quyền độc lập và dò khóa trong nhật ký. NFR-15 cần rà gói quy trình/sao lưu bằng dữ liệu giả và thử phục hồi vào kho thử.
