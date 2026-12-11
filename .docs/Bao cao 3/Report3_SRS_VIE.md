# BÁO CÁO DỰ ÁN — REPORT 3

# ĐẶC TẢ YÊU CẦU PHẦN MỀM (SOFTWARE REQUIREMENTS SPECIFICATION — SRS)

**Phần mềm tự động hóa công việc trên Windows**  
Tên làm việc *Trợ lý tự động hóa máy tính*

| Thông tin | Nội dung |
| --- | --- |
| Mã dự án / đơn vị triển khai | Chờ xác nhận |
| Nền tảng | Desktop Windows, hướng tùy biến OpenRPA |
| Phiên bản | 0.1 — Dự thảo đặc tả |
| Ngày lập | 11/12/2026 |
| Người phụ trách / người duyệt | Chờ phân công |
| Trạng thái kiểm chứng | Các ca kiểm chứng trong báo cáo đang ở mức thiết kế. Chưa ghi nhận build hoặc kết quả kiểm thử. |

## Mục lục

- I. Lịch sử thay đổi
- II. Đặc tả yêu cầu phần mềm
  - 1. Yêu cầu tổng quan
  - 2. Đặc tả chi tiết Use Case
  - 3. Yêu cầu chức năng chi tiết
  - 4. Yêu cầu phi chức năng
  - 5. Phụ lục yêu cầu
- Tài liệu tham khảo

## Danh mục sơ đồ và hình ảnh giao diện demo

| Hình | Vị trí | Nội dung |
| --- | --- | --- |
| 1 | 1.1 | Ranh giới Windows desktop, dữ liệu local và dịch vụ online |
| 2 | 1.2 | Luồng nhập bản ghi, phản hồi tại ứng dụng đích và đối chiếu |
| 3 | 1.3.3 | Vai trò và tình huống sử dụng |
| 4 | 1.4.1 | Luồng màn hình |
| 5 | 1.5 | Mô hình dữ liệu logic |
| 6 | 2.2 | Luồng đọc PDF, OCR và soát trường |

Các sơ đồ mô tả thiết kế mục tiêu. Hình ảnh giao diện demo chờ bản dùng thử.

## I. Lịch sử thay đổi — Record of Changes

| Ngày | Phiên bản | Loại | Nội dung |
| --- | --- | --- | --- |
| 11/12/2026 | 0.1 | A | Đặc tả 20 FR, 9 BR và 11 NFR. Giữ mã UC và TC từ Báo cáo 1, bổ sung tiêu chí AC tương ứng. |

Quy ước **A** thêm, **M** sửa, **D** xóa.

## II. Đặc tả yêu cầu phần mềm — Software Requirements Specification

### 1. Yêu cầu tổng quan — Overall Requirements

#### 1.0. Cơ sở yêu cầu và trạng thái quyết định

Mục tiêu là cho phép người vận hành tạo, ghi, chỉnh sửa, lưu và chạy lại quy trình Windows với dữ liệu khác nhau. Phần mềm cung cấp khả năng quan sát, tạm dừng, tiếp quản và tiếp tục từ điểm đã xác nhận. Ưu tiên offline, xử lý tài liệu tại máy và mở rộng online theo quyền là các căn cứ của đặc tả. C#, WPF/XAML, SQLite, PDFium, PdfPig, Tesseract và ClosedXML là định hướng cần thử tương thích. Tài liệu yêu cầu ghi nhận `net462` ở bản OpenRPA đã tham khảo. Commit và runtime cuối cùng cần được chứng minh tại M3 theo Báo cáo 2.

| Đợt | Phạm vi |
| --- | --- |
| Kiểm chứng kỹ thuật | Build, chạy độc lập, recorder, selector, panel, OCR mẫu và cài offline. |
| Offline đầu tiên | FR-01–FR-09 và FR-13–FR-16, theo mức hỗ trợ được công bố sau PoC. |
| Mở rộng tài liệu | FR-10–FR-12. FR-07 có thể dùng OCR vùng màn hình theo phạm vi đã thử. |
| Hàng đợi và chia sẻ | FR-17–FR-18 chờ phân kỳ tại DEC-09. |
| Mở rộng online | FR-19–FR-20, phụ thuộc DEC-06 và DEC-07. |

#### 1.1. Sơ đồ ngữ cảnh hệ thống — Context Diagram

```mermaid
flowchart TD
    U["Người dùng"] -->|Thiết lập và điều khiển| S["Ứng dụng tự động hóa"]
    S -->|Tiến độ và yêu cầu đối chiếu| U
    D["Tệp dữ liệu local"] <-->|Đọc hoặc ghi theo quyền| S
    S <-->|Thao tác và xác minh| W["Ứng dụng Windows đích"]
    S <-->|Khi được phép| O["Dịch vụ online đã cấu hình"]
```

| Thực thể ngoài | Dữ liệu và trách nhiệm |
| --- | --- |
| Người dùng | Chọn đầu vào, định nghĩa hoặc chạy workflow, xử lý OCR, tiếp quản và xác nhận trạng thái đích khi cần. |
| Ứng dụng Windows đích | Tiếp nhận thao tác hoặc dữ liệu. Phản hồi của đích là căn cứ xác minh bước ghi. |
| Hệ thống tệp | Cung cấp bảng dữ liệu, PDF, ảnh, văn bản và gói chia sẻ. Phần mềm thao tác theo quyền truy cập được cấp. |
| Dịch vụ online | Nhận yêu cầu thuộc phạm vi quyền connector và quyền gửi dữ liệu. Phản hồi mạng có thể chưa xác định khi gián đoạn. |

#### 1.2. Các luồng nghiệp vụ chính — Main Workflows

Luồng nhập liệu dùng một dòng Excel/CSV hoặc một bộ trường đã soát từ tài liệu. Bộ thực thi xác định cửa sổ và mục tiêu trước khi phát thao tác. Kết quả tại đích quyết định việc xác nhận, thử lại có giới hạn hoặc chờ đối chiếu. Sau khi người dùng can thiệp, kiểm lại cửa sổ, dữ liệu và bước hiện hành.

```mermaid
flowchart TD
    A["Nạp dòng hoặc trường đã soát"] --> B["Xác minh cửa sổ và mục tiêu"]
    B --> C{"Đủ điều kiện?"}
    C -->|Có| D["Thao tác và kiểm kết quả tại đích"]
    C -->|Chưa| E["Tạm dừng hoặc xử lý lỗi"]
    E -->|Đã xử lý| B
    D --> F{"Kết quả ghi"}
    F -->|Đã lưu| G["Xác nhận và chuyển bản ghi"]
    F -->|Chưa lưu| H["Áp dụng giới hạn thử lại"]
    F -->|Chưa rõ| I["Chờ đối chiếu"]
    H -->|Còn lượt| B
    H -->|Hết lượt| E
    I -->|Có bằng chứng| F
```

#### 1.3. Yêu cầu người dùng — User Requirements

##### 1.3.1. Vai trò người dùng và thành phần dịch vụ nội bộ

| Vai trò logic | Nhu cầu |
| --- | --- |
| Người thiết kế | Ghi, sửa, lưu và chạy thử quy trình, xác định điều kiện, khóa đối chiếu và mẫu nhập liệu. |
| Người vận hành | Chọn quy trình, nạp dữ liệu, chạy, theo dõi, soát tài liệu, tiếp quản và xử lý lỗi. |
| Đầu mối quản trị môi trường/dữ liệu | Xác nhận điều kiện cài, dữ liệu được phép và chính sách connector. |
| Bộ thực thi, OCR và connector | Thành phần nội bộ. Bộ thực thi áp dụng điều kiện và điều khiển tác vụ. OCR xử lý local, connector làm việc qua đường kết nối được công bố. |

Một người có thể kiêm vai trò. Cơ chế tài khoản, quyền hệ thống và thẩm quyền phê duyệt còn thuộc DEC-07.

##### 1.3.2. Danh sách Use Case

| Mã | Tên | FR chính |
| --- | --- | --- |
| UC-01 | Ghi, cấu hình và chạy quy trình nhập theo dòng | FR-01–FR-09, FR-13–FR-14, FR-17–FR-18 |
| UC-02 | Soát tài liệu PDF/ảnh và chuyển trường sang bước nhập | FR-10–FR-12, FR-14 |
| UC-03 | Tiếp quản, đối chiếu và phục hồi | FR-06, FR-13–FR-16 |
| UC-04 | Thực hiện tác vụ online có kiểm soát | FR-19–FR-20 |

##### 1.3.3. Sơ đồ Use Case tổng thể

```mermaid
flowchart TD
    A["Người thiết kế"] --> U1["UC-01 Ghi và chạy theo dòng"]
    B["Người vận hành"] --> U1
    B --> U2["UC-02 Soát tài liệu"]
    B --> U3["UC-03 Tiếp quản và phục hồi"]
    B --> U4["UC-04 Tác vụ online"]
    C["Đầu mối quản trị dữ liệu"] -->|Cấu hình quyền| U4
    U2 -->|Chuyển trường đã duyệt| U1
    U1 -->|Gián đoạn quanh bước ghi| U3
```

#### 1.4. Chức năng hệ thống — System Functionalities

##### 1.4.1. Luồng màn hình ứng dụng (Screens Flow)

```mermaid
flowchart TD
    W["SCR-01 Công việc"] --> D["SCR-02 Thiết kế"]
    W --> C["SCR-04 Điều khiển"]
    D -->|Chạy thử| C
    C --> O["SCR-03 Quan sát"]
    O -->|Xác nhận hoặc tiếp quản| C
    C --> R["SCR-05 Kết quả"]
    W -->|Online được phép| A["SCR-06 Trợ lý online"]
    A -->|Kế hoạch được phép| C
```

##### 1.4.2. Ma trận phân quyền màn hình (Screen Authorization)

Ma trận thể hiện điều kiện nghiệp vụ dự kiến. DEC-07 quyết định cách ánh xạ vào quyền hệ thống.

| Màn hình | Người dùng / điều kiện | Thao tác và kết quả |
| --- | --- | --- |
| SCR-01 Công việc | Thiết kế hoặc vận hành | Tìm, chọn và xem lịch sử. Thay đổi workflow yêu cầu quyền sửa theo chính sách triển khai. |
| SCR-02 Thiết kế | Thiết kế, với quyền sửa workflow | Ghi, sửa tham số, bước, nhóm và quy trình con. |
| SCR-03 Quan sát | Vận hành có quyền xem dữ liệu đầu vào | Xem trang/vùng nguồn, soát hoặc sửa giá trị và xem mục tiêu hiện hành. |
| SCR-04 Điều khiển | Vận hành có quyền chạy | Chạy từng bước/toàn bộ, tạm dừng, tiếp tục, hủy, dừng khẩn cấp. Cho thu gọn/di chuyển panel. |
| SCR-05 Kết quả | Người dùng có quyền đối với phiên chạy | Xem bước, tiến độ, lỗi, bản ghi đã xác nhận và mục chờ xử lý. |
| SCR-06 Trợ lý online | Máy được phép, dịch vụ cấu hình và quyền phù hợp | Hiển thị trạng thái, tiếp nhận yêu cầu và kế hoạch. Khi offline hướng tới workflow và tham số có sẵn. |

##### 1.4.3. Các chức năng phi giao diện (Non-UI Functions)

Recorder lưu bước có thể sửa. Bộ thực thi đánh giá biến, điều kiện, vòng lặp, chờ và giới hạn thử lại. Trình đọc lấy lớp chữ hoặc chuyển trang scan cho OCR local. Mô-đun nhật ký ghi tiến độ và bằng chứng đã xác nhận. Gói nhập được kiểm phụ thuộc trước khi chạy. Connector đánh giá quyền và trạng thái online tại mỗi lần gửi.

#### 1.5. Sơ đồ thực thể liên kết — Entity Relationship Diagram (ERD)

Mô hình logic mô tả dữ liệu cần để kiểm chứng. Tên bảng, cột và quyết định lưu trữ vật lý thuộc thiết kế chi tiết.

```mermaid
erDiagram
    WORKFLOW ||--o{ STEP : defines
    WORKFLOW ||--o{ RUN : starts
    RUN ||--o{ RECORD : processes
    RUN ||--o{ EVENT : logs
    RECORD ||--o{ FIELD : contains
    DOCUMENT |o--o{ FIELD : supports
```

##### Bảng 1.2. Danh mục thực thể dữ liệu

| Thực thể logic | Thông tin cần có | Quy tắc |
| --- | --- | --- |
| Workflow / Bước | Định danh quy trình, tên, mô tả, thứ tự bước, tham số, bật/tắt, nhóm và tham chiếu quy trình con | Mở lại được nội dung đã lưu. Định dạng OpenRPA là hướng dùng cho bản đầu. |
| Phiên chạy | Quy trình tham chiếu, thời điểm, chế độ online, trạng thái và vị trí hiện hành | Dùng để theo dõi và truy vết. |
| Bản ghi | Vị trí đầu vào, khóa đối chiếu tùy ứng dụng đích, kết quả và bằng chứng đề xuất | Giữ bản ghi chưa rõ để đối chiếu. Cách định danh chính thức theo DEC-03. |
| Sự kiện | Thời điểm, bước/bản ghi, kết quả, lỗi, lý do chuyển trạng thái | Loại bỏ bí mật xác thực. Chi tiết lưu giữ theo DEC-07. |
| Tài liệu / Trường | Tham chiếu tệp, số trang, vùng nguồn, giá trị trích và giá trị đã soát khi có | Trường vi phạm quy tắc giữ để xem xét. Chỉ dùng giá trị đã qua kiểm tra theo workflow. |
| Gói / Cấu hình | Nội dung workflow, mô tả phụ thuộc, tham số và cấu hình phạm vi | Kiểm trước khi chạy, quản lý thông tin xác thực riêng theo quyền. |

Một trường tham chiếu tối đa một tài liệu nguồn. Trường từ OCR hoặc trích lớp chữ phải giữ tham chiếu tệp và vị trí nguồn. Trường từ Excel, CSV hoặc tham số có thể không có tham chiếu tài liệu PDF/ảnh.

### 2. Đặc tả chi tiết Use Case — Use Case Specifications

#### 2.1. UC-01 — Ghi, cấu hình và chạy quy trình nhập theo dòng

**Tác nhân** Người thiết kế, người vận hành. **Kích hoạt** Chọn ghi công việc mẫu hoặc chạy workflow đã lưu. **Tiền điều kiện** Có ứng dụng đích, dữ liệu giả phù hợp và cách xác minh kết quả ghi. **Hậu điều kiện** Quy trình đã lưu hoặc phiên chạy có kết quả từng bản ghi.

1. Người thiết kế ghi thao tác mẫu, sửa bước, chọn cách nhận diện mục tiêu và thay dữ liệu cố định bằng tham số.
2. Người thiết kế đặt điều kiện, vòng lặp và kiểm tra sau lưu. Người vận hành mở lại workflow, nạp dữ liệu, thử từng bước rồi chạy lô.
3. Hệ thống xác minh cửa sổ và mục tiêu, phát thao tác, chờ theo trạng thái và đối chiếu kết quả.
4. Người vận hành xem kết quả từng dòng và lịch sử.

**Luồng thay thế** Lặp số lần cố định. Khi hỗ trợ FR-17–FR-18, có thể xếp hàng tuần tự hoặc mở workflow từ gói đã qua kiểm tra. **Ngoại lệ** Dữ liệu thiếu, mục tiêu sai, quá hạn, vượt số lần thử hoặc thiếu phụ thuộc. Hiển thị lỗi theo bước, chuyển nhánh lỗi hoặc chờ xử lý. Kết quả ghi chưa rõ chuyển UC-03.

#### 2.2. UC-02 — Soát tài liệu PDF/ảnh và chuyển trường sang bước nhập

**Tác nhân** Người vận hành hoặc người soát được phân công. **Kích hoạt** Nạp PDF/ảnh và chọn mẫu. **Tiền điều kiện** Có quyền đọc và bộ OCR local phù hợp. **Hậu điều kiện** Trường hợp lệ được chuyển sang UC-01, trường còn vướng giữ nguồn tham chiếu và trạng thái chờ.

1. Hệ thống đọc lớp chữ ở trang có chữ và OCR trang scan/ảnh.
2. Mẫu trích tạo trường và giữ tham chiếu tài liệu, trang, vùng tương ứng.
3. Người vận hành xem vùng nguồn và sửa giá trị cần đối chiếu.
4. Hệ thống kiểm lại quy tắc và dùng giá trị đã sửa cho bước kế tiếp.

**Luồng thay thế** Dùng trực tiếp trường trích hợp lệ theo cấu hình. **Ngoại lệ** Tệp hỏng/không đọc được, trang lỗi, trường thiếu hoặc sai mẫu. Hiển thị tệp/trang/trường gặp lỗi và giữ dữ liệu cần soát. Điều kiện cho phép tiếp tục các trang còn lại và tiêu chí trường theo DEC-04.

```mermaid
flowchart TD
    A["Nạp PDF hoặc ảnh"] --> B{"Có lớp chữ đọc được?"}
    B -->|Có| C["Đọc lớp chữ"]
    B -->|Không| D["Render trang nếu cần và OCR local"]
    C --> E["Trích trường và giữ tham chiếu nguồn"]
    D --> E
    E --> F{"Đạt quy tắc?"}
    F -->|Có| G["Chuyển trường sang workflow nhập"]
    F -->|Chưa| H["Mở trang và vùng nguồn để soát"]
    H -->|Xác nhận giá trị sửa| F
```

#### 2.3. UC-03 — Tiếp quản, đối chiếu và phục hồi

**Tác nhân** Người vận hành. **Kích hoạt** Tạm dừng, mất mục tiêu hoặc gián đoạn gần lần ghi. **Tiền điều kiện** Nhận diện được phiên và bước hiện hành. **Hậu điều kiện** Tiếp tục từ điểm xác nhận, hoặc giữ bản ghi chưa rõ và hiển thị việc đã thực hiện.

1. Hệ thống hiển thị bước và dữ liệu hiện tại. Người vận hành chỉnh cửa sổ hoặc đối chiếu phản hồi ở đích.
2. Nếu xác nhận đã lưu, ghi bằng chứng và tiếp tục bản ghi kế tiếp. Nếu xác nhận chưa lưu, áp dụng giới hạn thử lại.
3. Trước thao tác mới, kiểm lại cửa sổ, bản ghi và vị trí bước.

**Luồng thay thế** Hủy hoặc dừng khẩn cấp theo điều khiển, hiển thị phần đã thay đổi ở đích. **Ngoại lệ** Kết quả chưa rõ thì giữ chờ đối chiếu. Kết quả giữa ứng dụng đích và nhật ký phải được làm rõ trước lần ghi tiếp. Việc xử lý thay đổi tại ứng dụng đích theo nghiệp vụ của ứng dụng đó.

#### 2.4. UC-04 — Thực hiện tác vụ online có kiểm soát

**Tác nhân** Người vận hành, bộ thực thi, dịch vụ đã cấu hình. **Kích hoạt** Bật online và gửi yêu cầu phù hợp. **Tiền điều kiện** Máy được phép, connector được duyệt, quyền thực thi và quyền gửi dữ liệu được kiểm riêng. **Hậu điều kiện** Có kết quả, lỗi hoặc trạng thái chờ đối chiếu.

1. Hệ thống kiểm trạng thái, dịch vụ và quyền của yêu cầu.
2. AI đề xuất hoặc yêu cầu thực thi bước trong phạm vi cấp. Mọi bước thực thi đi qua bộ thực thi chung.
3. Connector chỉ gửi nội dung được phép và ghi trạng thái kết quả.

**Luồng thay thế** Chỉ đề xuất kế hoạch khi quyền thực thi chưa cấp. **Ngoại lệ** Tắt online chặn yêu cầu mới, hủy kết nối hiện hành khi có thể và tạm dừng bước phụ thuộc. Mất mạng hiển thị lỗi hoặc trạng thái chưa xác định. Bật lại chỉ cho phép gửi lại theo quy tắc đã duyệt, sau đối chiếu khi cần.

[Sơ đồ FigJam — Luồng kiểm soát online](https://www.figma.com/board/56oD95gOscVWjUv3i13K8C)

### 3. Yêu cầu chức năng chi tiết — Functional Requirements

#### 3.1. Quản lý, ghi và thiết kế workflow

| Mã | Đặc tả hành vi |
| --- | --- |
| FR-01 | Người thiết kế tạo workflow với tên và mô tả, lưu, mở, sửa, sao chép và xóa theo quyền. Kết quả lưu/mở phản ánh nội dung đã lưu. Lỗi tệp hoặc quyền phải hiển thị rõ. |
| FR-02 | Khi bật ghi, recorder thu thao tác được hỗ trợ và tạo danh sách bước theo thứ tự. Khi kết thúc ghi, người thiết kế sửa được từng bước. |
| FR-03 | Từ danh sách bước, người thiết kế thêm, xóa, đổi thứ tự, bật/tắt, đổi tham số, nhóm bước và tạo quy trình con. Kết quả chạy phản ánh thứ tự và trạng thái cấu hình. |

#### 3.2. Thao tác và nhận diện mục tiêu

| Mã | Đặc tả hành vi |
| --- | --- |
| FR-04 | Phát di chuyển, click trái/phải, click đúp, kéo thả và cuộn lên đúng mục tiêu sau kiểm tra cửa sổ. |
| FR-05 | Nhập chuỗi Unicode tiếng Việt, nhấn/thả phím và tổ hợp phím. Nếu cửa sổ đích hoặc trạng thái focus sai, giữ thao tác theo nhánh xử lý lỗi. |
| FR-06 | Mở ứng dụng, tìm/kích hoạt cửa sổ, kiểm đúng ứng dụng và chờ trạng thái tới hạn. Báo mục tiêu mất, sai hoặc quá thời hạn. |
| FR-07 | Tìm mục tiêu bằng selector. Cho dùng ảnh, OCR vùng màn hình hoặc tọa độ theo phương thức được cấu hình và phạm vi hỗ trợ đã kiểm. Khi không xác định được mục tiêu, hiển thị lỗi ở bước liên quan. |

#### 3.3. Dữ liệu và luồng xử lý

| Mã | Đặc tả hành vi |
| --- | --- |
| FR-08 | Đọc và ghi Excel, CSV, JSON, tệp văn bản theo định dạng công bố. Truyền biến, tham số vào/ra và báo lỗi định dạng hoặc trường bắt buộc tại điểm sử dụng. |
| FR-09 | Thực thi điều kiện, lặp, chờ, thời hạn, số lần thử và nhánh xử lý lỗi. Khi hết giới hạn, chuyển nhánh lỗi đã cấu hình. |

#### 3.4. PDF, OCR và trích trường

| Mã | Đặc tả hành vi |
| --- | --- |
| FR-10 | Đọc lớp chữ hoặc OCR local đối với trang scan/ảnh, hỗ trợ nhiều trang theo thứ tự và giữ trạng thái tệp/trang khi xử lý. |
| FR-11 | Hiển thị văn bản OCR cùng trang và vùng nguồn, cho sửa giá trị trước khi chuyển sang bước sử dụng. |
| FR-12 | Áp mẫu/quy tắc để tạo trường dữ liệu có nguồn tham chiếu. Trường thiếu hoặc sai quy tắc chuyển người dùng xem xét. |

#### 3.5. Thực thi, quan sát và phục hồi

| Mã | Đặc tả hành vi |
| --- | --- |
| FR-13 | Chạy từng bước/toàn bộ, tạm dừng, tiếp tục, hủy hoặc dừng khẩn cấp. Hiển thị trạng thái điều khiển và phần ảnh hưởng đã quan sát ở đích. |
| FR-14 | Hiển thị bước hiện tại, dữ liệu đang xử lý, tiến độ, kết quả và lỗi. Phân biệt bản ghi hoàn thành, lỗi và chờ xác minh. |
| FR-15 | Cho người vận hành tiếp quản khi đã tạm dừng, rồi kiểm lại mục tiêu, dữ liệu và vị trí thực thi trước khi tiếp tục. |
| FR-16 | Lưu kết quả theo bước và bản ghi. Khi gián đoạn, phục hồi từ điểm xác nhận và yêu cầu đối chiếu đối với lần ghi chưa rõ. |

#### 3.6. Hàng đợi và chia sẻ

| Mã | Đặc tả hành vi |
| --- | --- |
| FR-17 | Xếp nhiều công việc, chạy tuần tự và gọi quy trình con. Nhật ký cho thấy thứ tự và quan hệ gọi. |
| FR-18 | Xuất và nhập workflow kèm mô tả phụ thuộc. Kiểm điều kiện trước khi chạy và hiển thị mục phụ thuộc còn thiếu. |

#### 3.7. Online và AI

| Mã | Đặc tả hành vi |
| --- | --- |
| FR-19 | Công tắc ứng dụng bật/tắt sử dụng connector đã cấu hình. Hiển thị rõ quyền và trạng thái. Khi tắt, chặn yêu cầu mới và tạm dừng bước cần online. Khi bật lại, áp dụng quy tắc gửi lại đã duyệt. |
| FR-20 | AI nhận yêu cầu tự nhiên và đề xuất bước. Khi có quyền, yêu cầu thực thi đi qua bộ thực thi chung. Quyền gửi từng loại dữ liệu được kiểm riêng với quyền thực thi. |

#### 3.8. Các chức năng ngoài phạm vi phiên bản đầu

Lập lịch, kích hoạt theo tệp mới, connector bổ sung, chạy khi Windows khóa/vắng người, nhiều robot phát chuột/phím cùng desktop, hỗ trợ mọi ứng dụng và mọi chữ viết tay thuộc hướng mở rộng hoặc điều kiện cần xác nhận. Phạm vi hỗ trợ của mỗi đợt được công bố theo kết quả kiểm chứng.

#### 3.9. Danh mục FR và truy vết FR–UC–BR–AC

| FR | UC | BR liên quan | Màn hình / dữ liệu | AC / TC |
| --- | --- | --- | --- | --- |
| FR-01 | UC-01 | — | SCR-01 / Workflow | AC-01 / TC-01 |
| FR-02 | UC-01 | — | SCR-02 / Bước | AC-02 / TC-02 |
| FR-03 | UC-01 | — | SCR-02 / Bước, Workflow | AC-03 / TC-03 |
| FR-04 | UC-01 | BR-01, BR-02 | SCR-04 / Bước | AC-04 / TC-04 |
| FR-05 | UC-01 | BR-02 | SCR-04 / Bước | AC-05 / TC-05 |
| FR-06 | UC-01, UC-03 | BR-02, BR-03 | SCR-04 / Phiên chạy | AC-06 / TC-06 |
| FR-07 | UC-01 | BR-01, BR-02 | SCR-02–03 / Bước | AC-07 / TC-07 |
| FR-08 | UC-01 | — | SCR-02 / Bản ghi | AC-08 / TC-08 |
| FR-09 | UC-01 | BR-03, BR-05 | SCR-02, SCR-04 / Bước | AC-09 / TC-09 |
| FR-10 | UC-02 | BR-07 | SCR-03 / Tài liệu | AC-10 / TC-10 |
| FR-11 | UC-02 | BR-07 | SCR-03 / Trường | AC-11 / TC-11 |
| FR-12 | UC-02 | BR-07 | SCR-03 / Trường | AC-12 / TC-12 |
| FR-13 | UC-01, UC-03 | BR-08, BR-09 | SCR-04 / Phiên chạy | AC-13 / TC-13 |
| FR-14 | UC-01–UC-03 | BR-04, BR-09 | SCR-05 / Sự kiện | AC-14 / TC-14 |
| FR-15 | UC-03 | BR-08 | SCR-03–04 / Phiên chạy | AC-15 / TC-15 |
| FR-16 | UC-03 | BR-04, BR-06, BR-08 | SCR-05 / Bản ghi, Sự kiện | AC-16 / TC-16 |
| FR-17 | UC-01 | — | SCR-01 / Workflow, Phiên chạy | AC-17 / TC-17 |
| FR-18 | UC-01 | — | SCR-01 / Gói | AC-18 / TC-18 |
| FR-19 | UC-04 | BR-06 và quy tắc I.8 nguồn | SCR-06 / Cấu hình | AC-19 / TC-19 |
| FR-20 | UC-04 | BR-01, BR-02 và quy tắc I.8 nguồn | SCR-06 / Cấu hình, Phiên chạy | AC-20 / TC-20 |

#### 3.10. Hợp đồng nghiệp vụ bổ sung cho luồng chính và ngoại lệ

| Trạng thái quan sát | Điều kiện và thao tác cho phép |
| --- | --- |
| Chờ | Đã nhận đầu vào, đang đợi lệnh chạy hoặc đến lượt. Chưa phát thao tác. |
| Đang chạy | Đang thực thi một bước. Chỉ phát thao tác sau khi kiểm cửa sổ, mục tiêu và quyền. |
| Tạm dừng | Đã nhận lệnh tạm dừng hoặc bước cần can thiệp. Lưu vị trí. Khi tiếp tục, kiểm cửa sổ, dữ liệu và vị trí thực thi trước bước kế tiếp. |
| Chờ đối chiếu | Trạng thái bản ghi có lần ghi chưa rõ kết quả. Lưu bằng chứng có được. Xác nhận đã lưu thì chuyển bản ghi. Xác nhận chưa lưu thì áp dụng giới hạn thử lại. Nếu chưa rõ, tiếp tục chờ. |
| Đã xác nhận | Phản hồi đích thỏa phép kiểm. Ghi dấu xác nhận và chuyển bản ghi. |
| Lỗi | Bước thất bại hoặc hết giới hạn thử lại. Ghi nguyên nhân và thực hiện nhánh lỗi đã cấu hình. |
| Đã dừng | Dừng khẩn cấp kết thúc lượt thực thi hiện tại và chặn phát thao tác mới. Hiển thị các thay đổi có bằng chứng và giữ trạng thái bản ghi chưa rõ. |
| Đã hủy | Lệnh hủy kết thúc lượt hiện tại và bỏ phần công việc còn lại của lượt đó. Hiển thị thay đổi đã ghi và giữ trạng thái bản ghi chưa rõ. |

Lệnh tiếp tục dùng cho phiên tạm dừng sau khi kiểm lại trạng thái. Phiên đã dừng hoặc đã hủy cần lệnh chạy mới hoặc luồng phục hồi rõ ràng. Lưu và đối chiếu lần ghi chưa rõ trước khi phát lại. Với bước đang thực hiện khi dừng hoặc hủy, ghi kết quả nếu xác định được và giữ chờ đối chiếu nếu chưa rõ. Các tác dụng phụ đã xảy ra tại đích được xử lý theo nghiệp vụ của ứng dụng đích.

Đề xuất ghi tiến độ trước và sau thao tác ghi quan trọng. Việc ghi tại ứng dụng đích và việc cập nhật nhật ký có thể tách rời. Sau lỗi giữa hai việc này, khôi phục căn cứ đối chiếu gồm phiên, bước, bản ghi, mục tiêu và phản hồi có được. DEC-03 xác định khóa và phép kiểm cho từng ứng dụng. DEC-07 xác định thông tin được phép lưu.

#### 3.11. Căn cứ và quy tắc áp dụng

Nguồn nghiệp vụ là mục I.5–I.11 của yêu cầu phần mềm. Quyền trên máy, chính sách dữ liệu, loại tệp hỗ trợ, cấu hình connector và quy định triển khai cần được xác nhận tại các cổng của Báo cáo 2.

#### 3.12. Yêu cầu bổ sung và quản lý thay đổi

Lập lịch, kích hoạt tệp mới và connector bổ sung được theo dõi theo mục 7 Báo cáo 2. Khi thay đổi được duyệt, ghi CR, cập nhật FR/BR/NFR, AC, TC và mốc ảnh hưởng. FR-17–FR-18 giữ yêu cầu hiện có và chờ phân kỳ. Đợt này chưa ghi nhận yêu cầu bổ sung đã phê duyệt.

### 4. Yêu cầu phi chức năng — Non-Functional Requirements

#### 4.1. Giao diện bên ngoài — External Interfaces

##### 4.1.1. Giao diện người dùng (UI)

Hiện nhóm chức năng theo SCR-01–SCR-06. Mục tiêu là giao diện tiếng Việt và thao tác trực quan. Tiến độ và quyền online cần đọc được ngay tại khu vực quan sát hoặc điều khiển. Có khả năng thu gọn/đổi vị trí panel. Kiểm tác động lên focus và tọa độ khi thay đổi màn hình/DPI.

##### 4.1.2. Giao diện phần mềm

Workflow dùng bộ thực thi chung cho thao tác Windows. Các mô-đun tài liệu trả trường và tham chiếu nguồn theo hợp đồng sẽ chốt ở SDS. Đọc/ghi tệp và ứng dụng đích dùng quyền được cấp. Hợp đồng selector, runtime, wrapper và phiên bản thư viện thuộc kiểm chứng M3.

##### 4.1.3. Giao diện truyền thông

Đường online dự kiến dùng HTTPS với dịch vụ được cấu hình. Công tắc điều khiển yêu cầu của ứng dụng. Khi offline, các thành phần thuộc phạm vi kiểm soát không khởi tạo yêu cầu Internet. Chốt phạm vi kiểm soát plugin, script, trình duyệt và tiến trình con tại DEC-06. Hành vi với yêu cầu gửi dở áp dụng mục I.8 nguồn và UC-04.

##### 4.1.4. Giao diện phần cứng và dữ liệu

Môi trường gồm Windows desktop, bàn phím, chuột và màn hình theo ma trận DEC-02. Đầu vào gồm `.xlsx`, CSV, JSON, tệp văn bản, PDF và ảnh trong định dạng được công bố. Encoding CSV/văn bản, delimiter, giới hạn dung lượng và ma trận định dạng ảnh/Excel chờ chốt trên bộ mẫu. Nội dung gói và định dạng lịch sử cần tương thích với bản ứng dụng công bố.

#### 4.2. Thuộc tính chất lượng — Quality Attributes

| Mã | Yêu cầu và phép đo hoặc điều kiện đạt |
| --- | --- |
| NFR-01 | Cài và chạy cốt lõi trên máy ngắt Internet bằng bộ cài đủ phụ thuộc, không cần đăng nhập cloud. |
| NFR-02 | Ràng buộc quyền tệp, connector và thông tin xác thực. Connector bị từ chối phải phát sinh 0 yêu cầu tới dịch vụ. Dùng bí mật giả riêng cho phép kiểm nhật ký. |
| NFR-03 | Có chính sách lưu, xóa và thời hạn bảo lưu ảnh màn hình, dữ liệu OCR, lịch sử. Thử theo chính sách được duyệt. |
| NFR-04 | Hiển thị lỗi cụ thể, lưu trạng thái và phục hồi có đối chiếu. |
| NFR-05 | Người dùng đại diện ghi, sửa, lưu và mở lại quy trình cơ bản qua giao diện. |
| NFR-06 | Giao diện phản hồi khi xử lý. Đo RAM đỉnh, trang/phút, độ trễ và thời gian dừng trên máy và corpus đã chọn. |
| NFR-07 | Kiểm phiên bản Windows, ứng dụng đích, DPI và số màn hình đã công bố. |
| NFR-08 | Recorder, workflow, OCR, connector, AI có hợp đồng mô-đun để sửa hoặc thay thế khi cần. |
| NFR-09 | Bộ cài có phiên bản, danh sách phụ thuộc, hướng dẫn cài và cập nhật offline. |
| NFR-10 | Nhật ký truy ra quy trình, thời điểm, kết quả và chế độ online của phiên. |
| NFR-11 | Theo dõi nguồn gốc, phiên bản và giấy phép của phụ thuộc đi kèm. |

#### 4.3. Ràng buộc hệ thống — Constraints

Ứng dụng desktop Windows vận hành cốt lõi tại máy. Đề xuất một tác vụ phát chuột/phím trên một desktop tại một thời điểm. Công việc local tiếp tục trong khả năng cho phép khi chức năng online bị tắt. Thời gian dừng, RAM, quy mô lô và chất lượng OCR chờ số đo. Phương án đóng gói phải mang đủ thư viện và mô hình cho các tính năng offline được công bố.

#### 4.4. Ma trận truy vết NFR và tiêu chí nghiệm thu

| NFR | TC của Báo cáo 1 | Bằng chứng cần có |
| --- | --- | --- |
| NFR-01 | TC-21 | Cài và chạy workflow trên máy sạch ngắt Internet, log môi trường. |
| NFR-02 | TC-22, mở rộng TC gốc | Thử riêng ba nhánh. Tệp bị từ chối không được đọc. Connector bị từ chối có 0 yêu cầu theo bộ đếm dịch vụ mẫu. Cấu hình một bí mật giả riêng, chạy tác vụ thử theo quyền và xác nhận bí mật vắng trong nhật ký. |
| NFR-03 | TC-23 | Kết quả theo từng loại dữ liệu khi đến hạn hoặc khi xóa theo quyền. |
| NFR-04 | TC-16 | Nhật ký và đối chiếu đích trước lần ghi tiếp sau gián đoạn. |
| NFR-05 | TC-02, TC-03 | Phiên người dùng đại diện ghi/sửa và mở lại quy trình. |
| NFR-06 | TC-24 | Kết quả RAM, trang/phút, độ trễ UI và thời gian dừng cùng cấu hình/corpus. |
| NFR-07 | TC-25 | Kết quả theo ma trận máy và ứng dụng, có kiểm focus, DPI và vùng phủ. |
| NFR-08 | TC-26 | Hợp đồng và phép kiểm thay mô-đun phù hợp với SDS. |
| NFR-09 | TC-27 | Manifest, kết quả cài sạch/cập nhật và mở workflow cũ. |
| NFR-10 | TC-28 | Nhật ký các phiên offline, online và mất mạng theo đợt liên quan. |
| NFR-11 | TC-29 | Đối chiếu bộ cài với danh mục nguồn gốc, phiên bản và giấy phép. |

### 5. Phụ lục yêu cầu — Requirement Appendix

#### 5.1. Danh mục quy tắc nghiệp vụ — Business Rules

| Mã | Quy tắc | TC |
| --- | --- | --- |
| BR-01 | Ưu tiên dữ liệu/API được phép hoặc đối tượng giao diện, dùng ảnh/OCR/tọa độ khi phù hợp. | TC-07 |
| BR-02 | Xác định đúng ứng dụng và cửa sổ trước khi phát thao tác. | TC-06 |
| BR-03 | Chờ theo trạng thái thực tế khi có thể và đặt thời hạn. | TC-06, TC-09 |
| BR-04 | Kiểm kết quả tại đích sau lần ghi quan trọng. | TC-14, TC-16 |
| BR-05 | Giới hạn số lần thử và quy định hành vi khi hết giới hạn. | TC-09 |
| BR-06 | Đối chiếu kết quả chưa rõ trước khi ghi lại. | TC-16 |
| BR-07 | Chuyển trường trích/OCR sai quy tắc cho người dùng xem xét. | TC-11, TC-12 |
| BR-08 | Sau tiếp quản kiểm lại cửa sổ, dữ liệu và vị trí thực thi. | TC-15 |
| BR-09 | Việc dừng giữ nguyên tác dụng phụ đã phát sinh ở đích. Hiển thị phần thay đổi đã xác nhận và phần còn chưa rõ. | TC-13, TC-16 |

#### 5.2. Danh mục thông báo hệ thống — System Messages

Mã là đề xuất cho thiết kế và kiểm thử giao diện.

| Mã | Khi xảy ra | Nội dung và hành động |
| --- | --- | --- |
| MSG-01 | Sai/mất cửa sổ đích | Nêu ứng dụng, bước và yêu cầu xác minh cửa sổ. |
| MSG-02 | Quá hạn chờ hoặc hết số lần thử | Nêu điều kiện, bước và số lần thử. Hiển thị trạng thái hoặc nhánh xử lý. |
| MSG-03 | Trường OCR cần xem xét | Nêu trường, trang, vùng nguồn và mở màn hình soát. |
| MSG-04 | Chưa rõ kết quả ghi | Hiện bản ghi, ghi nhận bằng chứng có được và yêu cầu kiểm tra tại đích trước khi chạy lại. |
| MSG-05 | Gói thiếu phụ thuộc | Nêu mục thiếu hoặc không tương thích trước khi chạy. |
| MSG-06 | Online bị tắt, mất mạng hoặc thiếu quyền | Nêu trạng thái và bước phụ thuộc. Hiện quyền cần được xác nhận hoặc trạng thái chờ đối chiếu khi có. |

#### 5.3. Điểm nghiệp vụ còn mở và câu hỏi cần xác nhận

| Mã | Nội dung | Ảnh hưởng và cổng dự kiến |
| --- | --- | --- |
| DEC-01 | Tên chính thức và tên viết tắt | Giao diện/bộ cài, theo dõi tại M1. |
| DEC-02 | Windows, máy, quyền cài, DPI và màn hình | Ma trận TC-21, TC-25, TC-27, M2. |
| DEC-03 | Ứng dụng đích, hai hoặc ba quy trình và khóa đối chiếu | UC-01, UC-03, TC-06/15/16, M2. |
| DEC-04 | Corpus, trường, vùng và mẫu đối chiếu | UC-02, TC-10–12, trước mở rộng tài liệu. |
| DEC-05 | Lập lịch, vắng người, khóa máy | Phạm vi đợt mở rộng, chốt trước thiết kế phần phụ thuộc. |
| DEC-06 | Connector, nhà cung cấp AI, quyền gửi và phạm vi kiểm soát | UC-04, TC-19/20, trước online. |
| DEC-07 | Phân quyền, lưu/xóa, quyền xem dữ liệu và nhật ký | Phần offline ở M2. Phần kết nối trước online. |
| DEC-08 | Ngưỡng hiệu năng, OCR, dừng và quy mô lô | Theo máy/corpus đã chốt, trước nghiệm thu đợt liên quan. |
| DEC-09 | Phân kỳ FR-17 và FR-18 | Chốt trước khi đưa vào đợt phát hành, theo M3 Báo cáo 2. |

#### 5.4. Tiêu chí nghiệm thu chi tiết AC

Mỗi AC tương ứng TC cùng số của Báo cáo 1. Toàn bộ ca dưới đây **chưa chạy**. Dùng dữ liệu giả và cửa sổ thử. Khóa và tín hiệu đối chiếu dùng trong ví dụ là dữ liệu thử.

| AC / TC | Tiền đề và hành động | Kết quả mong đợi |
| --- | --- | --- |
| AC-01 / TC-01 | Tạo quy trình có tên, mô tả, hai bước và một tham số. Lưu, mở, đổi tên, sao chép và xóa bản sao. | Bản gốc giữ hai bước/tham số. Danh sách phản ánh bản đã lưu và bản sao đã xóa. |
| AC-02 / TC-02 | Ghi thao tác mở ô và nhập `A`. Sửa bước nhập sang `B` rồi phát lại. | Danh sách thể hiện thứ tự và ô đích nhận `B`. |
| AC-03 / TC-03 | Với ba bước, đổi thứ tự, thêm/xóa một bước, tắt một bước và gọi nhóm đã tách. | Lịch sử có đúng thứ tự và chỉ có bước được bật, gồm bước trong quy trình con. |
| AC-04 / TC-04 | Dùng app mẫu có tín hiệu cho di chuyển, click trái/phải, đúp, kéo thả, cuộn. | Mỗi tín hiệu thay đổi đúng theo hành động đã cấu hình và trên đúng mục tiêu. |
| AC-05 / TC-05 | Nhập `Hồ sơ thử`, phát tổ hợp phím thử và kiểm sự kiện nhấn/thả. | Văn bản đúng dấu; ứng dụng đích nhận chuỗi phím đúng và không giữ phím sau thao tác hoàn tất. |
| AC-06 / TC-06 | Mở ứng dụng đích và cửa sổ tương tự. Làm mất cửa sổ đích trước lần nhập. | Tìm/kiểm đúng cửa sổ khi tồn tại. Khi mất, báo lỗi hoặc chờ tới hạn và cửa sổ còn lại không nhận phím. |
| AC-07 / TC-07 | Thử selector và từng phương thức bổ sung trong phạm vi công bố. Di chuyển hoặc bỏ mục tiêu ở ca âm. | Mục tiêu đúng được nhận diện. Mục tiêu không xác định thì báo lỗi tại bước thay vì phát thao tác. |
| AC-08 / TC-08 | Chuẩn bị tệp từng định dạng có chữ tiếng Việt, ô rỗng và một tệp sai định dạng. Chạy ánh xạ tham số và xuất kết quả. | Giá trị đúng và giữ dấu/rỗng theo quy ước. Tệp sai có lỗi tại nguồn, không tạo bản ghi ghi dở. |
| AC-09 / TC-09 | Chạy ba lần cố định, ba dòng, hai nhánh điều kiện và một bước cố ý quá hạn đặt tối đa hai lượt thử lại. | Đúng số vòng và nhánh. Trường hợp quá hạn có lần chạy đầu và tối đa hai lượt thử lại rồi chuyển lỗi. |
| AC-10 / TC-10 | Ngắt Internet, xử lý PDF gồm một trang chữ và một trang scan, thử thêm ảnh đơn. | Đúng thứ tự trang, phân biệt lớp chữ và OCR, kết quả so với bản gốc, ảnh được đọc tại máy. |
| AC-11 / TC-11 | Trang 2 hiện giá trị OCR `HS-OO1`, vùng nguồn chứa `HS-001`. Người dùng sửa và xác nhận. | Giao diện mở đúng trang/vùng. Bước tiếp theo nhận `HS-001`. |
| AC-12 / TC-12 | Mẫu trích yêu cầu `HS-` và ba chữ số. Dùng một trường hợp hợp lệ, một sai mẫu và một thiếu trường. | Giá trị hợp lệ được trích, hai trường hợp còn lại chờ xem xét và có thông tin nguồn. |
| AC-13 / TC-13 | Thử từng bước, toàn bộ và tạm dừng giữa hai bước. Đổi cửa sổ trước khi tiếp tục. Thử hủy và dừng khẩn cấp ở hai lượt riêng có một bản ghi đã lưu. | Chỉ tiếp tục khi đã kiểm lại cửa sổ, dữ liệu và bước. Hai lượt kết thúc lần lượt ở Đã hủy và Đã dừng, có 0 thao tác mới sau khi lệnh có hiệu lực. Bản ghi đã lưu được hiển thị và bản ghi chưa rõ giữ chờ đối chiếu. |
| AC-14 / TC-14 | Lô ba dòng gồm dòng thành công, lỗi và chưa rõ kết quả. | Màn hình hiện bước, dữ liệu và trạng thái theo từng bản ghi. Tổng tiến độ khớp ba trạng thái quan sát. |
| AC-15 / TC-15 | Tạm dừng ở dòng 2, đổi cửa sổ và chọn sai bản ghi đích, rồi tiếp tục. | Sai lệch được phát hiện trước thao tác. Khi chỉnh đúng, chạy tiếp đúng vị trí. |
| AC-16 / TC-16 | Ngắt sau lần lưu tại đích trước xác nhận nhật ký. Thử phục hồi sau gián đoạn và bắt đầu lượt mới sau dừng hoặc hủy. Tạo lần lượt bằng chứng đã lưu, chưa lưu và chưa xác định. | Tải lại điểm xác nhận và kiểm cửa sổ, dữ liệu, bước. Đã lưu thì ghi xác nhận và đi tiếp. Chưa lưu thì dùng giới hạn thử lại. Chưa rõ thì giữ chờ đối chiếu với 0 lần ghi lại. Số bản ghi trùng phát sinh do phục hồi bằng 0. |
| AC-17 / TC-17 | Xếp công việc A trước B. A gọi một quy trình con. | Nhật ký có A, lời gọi con và B theo thứ tự và quan hệ đã thiết lập. |
| AC-18 / TC-18 | Xuất gói có mô tả phụ thuộc. Nhập trên máy thử thiếu rồi đủ phụ thuộc. | Bản thiếu báo đúng phụ thuộc và chặn chạy. Bản đủ qua kiểm trước khi chạy. |
| AC-19 / TC-19 | Theo dõi connector mẫu khi offline, khi tắt giữa yêu cầu, khi mất mạng và khi bật lại. | Chặn yêu cầu mới khi offline, hủy khi có thể, giữ bước phụ thuộc tạm dừng và không gửi lại ngoài quy tắc. |
| AC-20 / TC-20 | Cấp quyền thực thi nhưng từ chối gửi tài liệu, rồi thử ca chỉ cho đề xuất kế hoạch. | Bước được phép đi qua bộ thực thi chung. Tài liệu bị từ chối không được gửi. Ca chỉ đề xuất không phát thao tác. |

## Tài liệu tham khảo

1. [Yêu cầu phần mềm](<../Yeu cau phan mem.md>) — nguồn FR/BR/NFR, phạm vi và định hướng kỹ thuật.
2. [Ngữ cảnh dự án](../PROJECT_CONTEXT.md) — trạng thái và thứ tự phát triển.
3. [Báo cáo 1 — Giới thiệu](<../Bao cao 1/Report1_Gioi_thieu.md>) — UC, TC và DEC dùng lại.
4. [Báo cáo 2 — Kế hoạch quản lý](<../Bao cao 2/Report2_Project_Management_Plan_VIE.md>) — WBS, mốc và cổng.
5. [Phối hợp các vai trò](../MULTI_AGENT.md) — giao việc, hợp đồng và rà soát.
6. [Mẫu Báo cáo 3](https://chatgpt.com/library?file_id=libfile_cdef7ee4cc708191bf7d3b1f77193ea5&account_id=personal) — bố cục SRS.
