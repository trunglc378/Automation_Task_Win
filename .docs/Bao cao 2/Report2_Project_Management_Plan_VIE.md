# BÁO CÁO DỰ ÁN — REPORT 2

# KẾ HOẠCH QUẢN LÝ DỰ ÁN (PROJECT MANAGEMENT PLAN)

**Phần mềm tự động hóa công việc trên Windows**  
Tên làm việc *Trợ lý tự động hóa máy tính*

| Thông tin | Nội dung |
| --- | --- |
| Mã dự án | Chờ xác nhận |
| Loại sản phẩm | Ứng dụng desktop Windows. Chức năng cốt lõi chạy offline, chức năng online bổ sung theo quyền. |
| Phạm vi triển khai ban đầu | Máy Windows và ứng dụng đích được chọn để kiểm chứng. Danh sách đang chờ xác nhận. |
| Người thực hiện / phụ trách dự án | Chờ phân công |
| Người hướng dẫn / đầu mối rà soát | Chờ phân công |
| Đại diện tham vấn nghiệp vụ | Người vận hành các quy trình được chọn. Chờ xác nhận danh sách. |
| Phiên bản tài liệu | 0.1 — dự thảo lập kế hoạch |
| Ngày lập | 11/12/2026 |

## Mục lục

- I. Lịch sử thay đổi
- II. Kế hoạch quản lý dự án
  - 1. Tổng quan
    - 1.1. Ước lượng công sức và tiến độ
    - 1.2. Mục tiêu dự án và chỉ số đo lường
    - 1.3. Quản lý rủi ro dự án
  - 2. Phương pháp quản lý
    - 2.1. Quản lý chất lượng
    - 2.2. Kế hoạch đào tạo và tự nghiên cứu
  - 3. Phân công trách nhiệm
    - 3.1. Cơ cấu tổ chức dự án
    - 3.2. Vai trò và trách nhiệm chi tiết
    - 3.3. Ma trận trách nhiệm RACI
  - 4. Quản lý truyền thông dự án
  - 5. Quản lý cấu hình
    - 5.1. Quản lý tài liệu
    - 5.2. Quản lý mã nguồn và phát hành
    - 5.3. Công cụ và hạ tầng
  - 6. Cổng kiểm soát các điểm nghiệp vụ còn mở
  - 7. Quản lý yêu cầu bổ sung
- Tài liệu tham khảo

## I. Lịch sử thay đổi — Record of Changes

| Ngày | Phiên bản | Loại | Người phụ trách | Nội dung thay đổi |
| --- | --- | --- | --- | --- |
| 11/12/2026 | 0.1 | A | Chờ phân công chính thức | Lập WBS, tiến độ tương đối, nguồn lực, rủi ro, kiểm soát chất lượng, RACI, truyền thông, cấu hình và cổng quyết định cho dự án Windows. |

Quy ước **A** thêm mới, **M** sửa đổi, **D** xóa.

## II. Kế hoạch quản lý dự án — Project Management Plan

### 1. Tổng quan — Overview

Người dùng thường phải lặp lại việc đọc hồ sơ, sao chép trường dữ liệu, mở đúng cửa sổ và lưu từng bản ghi. Sau khi công việc bị gián đoạn, họ cần biết hồ sơ nào đã được lưu để tránh nhập hai lần. Phần mềm cho phép ghi thao tác thành quy trình, chỉnh bước và tham số, chạy với dữ liệu mới, theo dõi tiến độ và tiếp quản khi cần.

Sản phẩm dự kiến phát triển bằng C# và WPF/XAML, theo hướng tùy biến OpenRPA. Đợt kiểm chứng kỹ thuật xác lập commit, runtime và khả năng build độc lập. Sau đó nhóm triển khai nền tảng offline, mở rộng đọc PDF/ảnh và OCR tại máy, rồi bổ sung connector và AI online theo quyền. Kế hoạch quản lý dùng FR-01–FR-20, BR-01–BR-09, NFR-01–NFR-11 và các ca thử trong Báo cáo 1 để truy vết.

#### Quy trình nghiệp vụ mục tiêu

| Bước | Người hoặc thành phần thực hiện | Dữ liệu, hành động và kết quả |
| --- | --- | --- |
| 1. Chuẩn bị | Người thiết kế và người vận hành | Chọn ứng dụng/cửa sổ đích, ghi và sửa thao tác mẫu, định nghĩa tham số, nguồn tệp, điều kiện chờ và cách xác minh lần ghi. Bàn giao workflow đã thử với một dòng dữ liệu. |
| 2. Nạp và soát dữ liệu | Người vận hành và mô-đun đọc tệp/OCR | Nạp Excel/CSV hoặc hồ sơ PDF/ảnh theo công việc. Với hồ sơ scan, mở đúng trang/vùng nguồn để soát trường thiếu hoặc sai quy tắc. Chuyển bản ghi đã xác nhận sang bộ thực thi. |
| 3. Nhập và kiểm tra | Bộ thực thi | Xác minh ứng dụng, cửa sổ và mục tiêu trước thao tác. Nhập bản ghi, chờ phản hồi của đích và cập nhật trạng thái sau phép kiểm đã cấu hình. |
| 4. Tiếp quản | Người vận hành và bộ thực thi | Khi sai cửa sổ, quá hạn hoặc gián đoạn quanh bước lưu, hiển thị bước và dữ liệu hiện tại. Người vận hành xử lý và đối chiếu đích. Bộ thực thi kiểm lại cửa sổ, dữ liệu và vị trí trước khi tiếp tục. |
| 5. Bàn giao | Người vận hành | Tổng hợp bản ghi hoàn thành, bản ghi lỗi và bản ghi chờ đối chiếu. Các thay đổi đã ghi tại đích được xử lý theo nghiệp vụ của ứng dụng đích. |

```mermaid
flowchart TD
    A["Chọn quy trình và dữ liệu"] --> B["Kiểm dữ liệu và cửa sổ đích"]
    B --> C{"Đủ điều kiện thực thi?"}
    C -->|Có| D["Nhập và đối chiếu kết quả tại đích"]
    C -->|Chưa| E["Soát trường OCR hoặc xử lý cửa sổ"]
    E --> B
    D --> F{"Kết quả ghi xác định?"}
    F -->|Đã lưu| G["Xác nhận bản ghi và chuyển dòng"]
    F -->|Chưa lưu| H["Áp dụng giới hạn thử lại"]
    F -->|Chưa rõ| I["Tạm dừng để đối chiếu bản ghi"]
    H --> B
    I --> F
```

Khi hết giới hạn thử lại, workflow chuyển nhánh lỗi. Nếu vẫn thiếu bằng chứng sau đối chiếu, người vận hành giữ trạng thái chờ. Với công việc online, kiểm quyền AI thực thi và quyền gửi ảnh hoặc tài liệu tại các điểm liên quan. Tắt online chặn yêu cầu mới và tạm dừng bước phụ thuộc, đồng thời hủy kết nối hiện tại khi có thể. Trạng thái chưa rõ tiếp tục được giữ khi bật lại để tránh gửi lặp.

[Sơ đồ FigJam — Tiếp quản và phục hồi sau gián đoạn](https://www.figma.com/board/YYzomxqSHbkXsA5c5iZYik)

#### 1.1. Ước lượng công sức và tiến độ — Cost & Time Estimations

Ước lượng dưới đây dùng phương pháp phân rã gói công việc và tách công sức khỏi thời gian chờ quyết định. Giả định lập kế hoạch là **một người thực hiện chính có 24 giờ/tuần**, tương đương **3 ngày công/tuần** theo quy ước **1 ngày công = 8 giờ**. Đại diện nghiệp vụ và người rà soát tham gia tại các mốc. Năng lực và phân công thực tế chờ xác nhận.

**Công sức đến mốc bàn giao offline M6:** 48 ngày công cơ sở và 6 ngày công dự phòng, tổng **54 ngày công / 432 giờ**, tương đương **18 tuần**. Dự phòng tương đương 12,5% công cơ sở, dùng cho tương thích OpenRPA, đóng gói hoặc sửa lỗi kiểm thử. **T0** là thời điểm thống nhất nguồn lực, máy kiểm chứng và công việc mẫu ban đầu. Nếu chậm cung cấp máy, mẫu hoặc quyết định, người phụ trách lập lại thời điểm dự kiến cho gói phụ thuộc. Chưa có cam kết ngân sách. Chi phí tiền mặt cần tính theo máy thử, thiết bị lưu trữ, quyền sử dụng công cụ/phụ thuộc và dịch vụ online nếu mở rộng.

Nếu bố trí 1,5–2 giờ mỗi ngày trong 5 ngày làm việc, năng lực thực hiện là 7,5–10 giờ/tuần. Với cùng 432 giờ công, thời gian tương ứng khoảng **44–58 tuần** khi làm tròn lên tuần trọn vẹn, chưa tính thời gian chờ máy, dữ liệu mẫu hoặc phê duyệt. Khi chọn kịch bản này, cần tính lại các mốc theo số giờ thực có từ T0.

##### Bảng 1.1. Phân rã công việc (WBS), ước lượng công sức và mốc bàn giao

| Gói | Phạm vi và căn cứ ước lượng | Ngày công | Giờ | Mốc dự kiến |
| --- | --- | ---: | ---: | --- |
| 1.1 | Khảo sát hai hoặc ba công việc đại diện, dữ liệu và cửa sổ đích | 2 | 16 | Tuần 1 |
| 1.2 | Đối chiếu phạm vi, giới hạn và cập nhật Báo cáo 1 | 1 | 8 | M1, cuối tuần 1 |
| 2.1 | Lập kế hoạch, lịch, ngân sách giả định và bảng rủi ro | 2 | 16 | Tuần 2 |
| 2.2 | Đặc tả quy trình, trạng thái bản ghi, tiêu chí offline và truy vết ca thử | 3 | 24 | Tuần 3 |
| 2.3 | Xác nhận máy, ứng dụng đích, dữ liệu mẫu và phép đối chiếu | 1 | 8 | M2, cuối tuần 3 |
| 3.1 | Build commit OpenRPA, kiểm runtime, chạy độc lập và ghi/phát ứng dụng mẫu | 4 | 32 | Tuần 4–5 |
| 3.2 | Thử tùy biến panel, focus/DPI, đọc lớp chữ và OCR một bộ mẫu nhỏ | 3 | 24 | Tuần 5–6 |
| 3.3 | Thử bộ cài đủ phụ thuộc trên máy offline, hoàn thiện thiết kế mô-đun và kế hoạch test | 2 | 16 | M3, cuối tuần 6 |
| 4.1 | Quản lý workflow, ghi, trình sửa và đầu vào tham số | 4 | 32 | Tuần 7–8 |
| 4.2 | Thao tác chuột/phím, điều khiển cửa sổ, nhận diện và chờ | 4 | 32 | Tuần 8–9 |
| 4.3 | Đọc/ghi dữ liệu, điều kiện, vòng lặp, xử lý lỗi | 3 | 24 | Tuần 9–10 |
| 4.4 | Điều khiển thực thi, giám sát, tiếp quản, nhật ký và đối chiếu quanh bước ghi | 6 | 48 | Tuần 10–12 |
| 4.5 | Tích hợp giao diện và kiểm hồi quy các nhóm offline | 1 | 8 | M4, cuối tuần 12 |
| 5.1 | Kiểm thử máy đích, dữ liệu mẫu, gián đoạn và phục hồi | 4 | 32 | Tuần 13–14 |
| 5.2 | Kiểm thử chấp nhận người dùng (UAT), sửa lỗi và chạy lại ca ảnh hưởng | 3 | 24 | Tuần 14–15 |
| 5.3 | Tổng hợp kết quả và giới hạn còn mở | 2 | 16 | M5, cuối tuần 15 |
| 6.1 | Đóng gói, kiểm cài sạch/cập nhật và ghi danh mục phụ thuộc | 2 | 16 | Tuần 16 |
| 6.2 | Hoàn thiện hướng dẫn vận hành, demo và biên bản bàn giao | 1 | 8 | M6 sớm nhất, cuối tuần 16 |
| DP | Dự phòng xử lý lỗi build, tương thích và hồi quy | 6 | 48 | Tuần 17–18 nếu cần |
| | **Tổng kế hoạch đến M6** | **54** | **432** | **T0 + 18 tuần** |

Đường phụ thuộc chính là xác nhận mẫu và máy → kiểm chứng OpenRPA/bộ cài → tích hợp workflow và phục hồi → UAT → bàn giao offline. Các gói độc lập như chuẩn bị bộ dữ liệu giả và soạn hướng dẫn có thể làm trong thời gian chờ. Yêu cầu nhận diện bằng biến thể ảnh/OCR ở FR-07 cần phân mức theo kết quả M3. FR-17–FR-18 chờ quyết định DEC-09.

##### Bảng 1.2. Độ phức tạp, phạm vi phát hành và tiêu chí kiểm chứng

Độ phức tạp cao khi phải xử lý tác dụng phụ tại ứng dụng đích, nhiều môi trường hoặc dữ liệu không đồng nhất. Độ phức tạp trung bình khi đầu vào và điều kiện kiểm chứng có thể cô lập bằng bộ mẫu.

| Nhóm yêu cầu | Độ phức tạp và căn cứ | Đợt dự kiến | Ca thử Báo cáo 1 |
| --- | --- | --- | --- |
| FR-01–FR-03 | Trung bình. Cần giữ tham số/bước khi lưu và mở lại. | Offline đầu tiên | TC-01–TC-03 |
| FR-04–FR-07 | Cao. Phụ thuộc selector, cửa sổ, focus và DPI. | Offline đầu tiên, mức hỗ trợ theo M3 | TC-04–TC-07 |
| FR-08–FR-09 | Trung bình. Cần kiểm định dạng, nhánh xử lý và số lần thử. | Offline đầu tiên | TC-08–TC-09 |
| FR-10–FR-12 | Cao. Phụ thuộc tài liệu, vùng nguồn và mẫu trích trường. | Mở rộng tài liệu | TC-10–TC-12 |
| FR-13–FR-16 | Cao. Phải phân biệt bản ghi đã lưu, chưa lưu và chưa rõ. | Offline đầu tiên | TC-13–TC-16 |
| FR-17–FR-18 | Trung bình đến cao. Có kiểm tra hàng đợi và phụ thuộc gói giữa môi trường. | Chờ DEC-09 | TC-17–TC-18 |
| FR-19–FR-20 | Cao. Phụ thuộc dịch vụ, quyền gửi, hủy và gửi lại. | Mở rộng online | TC-19–TC-20 |

Mở rộng tài liệu dự kiến **16–22 ngày công** cho đọc PDF/OCR, trích trường, đối chiếu và thử lô, tương ứng khoảng **6–8 tuần** ở năng lực giả định. Mở rộng online dự kiến **14–20 ngày công** cho connector mẫu, công tắc, quyền AI/gửi dữ liệu, thử mất mạng và rà soát, khoảng **5–7 tuần**. Hàng đợi và gói chia sẻ có ước lượng sơ bộ **5–8 ngày công**. Các đợt này cần phân rã lại khi có dữ liệu, dịch vụ, tiêu chí và giai đoạn phát hành được duyệt.

| Nguồn lực | Nhu cầu dự kiến | Điều kiện xác nhận |
| --- | --- | --- |
| Người thực hiện chính | 24 giờ/tuần trong 18 tuần tới M6 | Lịch và phạm vi do người phụ trách xác nhận trước T0. |
| Đại diện nghiệp vụ | 2–3 buổi khảo sát, 1 buổi duyệt mẫu và 1 buổi UAT, dự kiến 1–2 giờ/buổi | Có quyền xác nhận dữ liệu mẫu, cách đối chiếu và kết quả UAT theo phân công. |
| Người rà soát / quản trị máy thử | Dự kiến 8–16 giờ ở M2, M3, M5 và M6 | Có máy phù hợp và thời gian kiểm chứng tương thích, bộ cài, nhật ký. |
| Môi trường và dữ liệu | Máy phát triển, Windows sạch ngắt Internet, cửa sổ đích thử, PDF/ảnh và dữ liệu giả | Ma trận Windows/DPI và quyền cài do đầu mối môi trường xác nhận. |

Thời gian tham vấn và quản trị là nguồn lực hỗ trợ riêng, ngoài 432 giờ của người thực hiện chính. Theo dõi theo tuần với công kế hoạch, công đã dùng, công còn lại, mốc dự báo và vướng mắc. Nếu gói dự báo vượt sức chứa tuần hoặc cổng bị chậm, ghi tác động tới gói sau và cập nhật phạm vi/mốc cần quyết định.

#### 1.2. Mục tiêu dự án và chỉ số đo lường — Project Objectives

| Mục tiêu | Đơn vị / cách đo | Kế hoạch đề xuất | Thực tế / bằng chứng |
| --- | --- | --- | --- |
| Giảm thao tác lặp, OBJ-01–OBJ-03 | Thời gian hoàn tất một lô và số thao tác tay từ lúc nhận đầu vào tới xác nhận kết quả | Đo lần làm tay và lần dùng workflow trên cùng bộ mẫu ở M5. Chốt mức cải thiện sau khi có số nền. | Chưa đo, phiếu thử lô. |
| Truy vết phạm vi | Tỷ lệ yêu cầu trong đợt có ca thử và kết quả | 100% yêu cầu trong phạm vi đợt có ca thử. Ca chưa chạy ghi rõ. | Chưa chạy, ma trận FR/BR/NFR → UC → TC. |
| Vận hành offline, OBJ-05 | Số ca cài và chạy cốt lõi đạt trên ma trận đã duyệt | Toàn bộ ca bắt buộc của phạm vi offline. | Chưa chạy, biên bản TC-21 và log môi trường. |
| Điều khiển và phục hồi, OBJ-06 | Số ghi trùng do phát lại khi chưa đối chiếu | 0 trên tập ca gián đoạn tại mốc M5. | Chưa chạy, đối chiếu bảng đích và nhật ký TC-13–TC-16. |
| Đọc tài liệu, OBJ-04 | Tỷ lệ trường trùng bản đối chiếu, trang/phút, RAM đỉnh, thời gian dừng | Đo theo máy/corpus rồi xác nhận ngưỡng ở đợt tài liệu. | Chưa đo, TC-10–TC-12 và TC-24. |
| Online theo quyền, OBJ-07 | Số yêu cầu mới khi offline và số lần gửi lại vượt quyền | 0 trong các đường kết nối công bố của đợt online. | Chưa chạy, log connector giả và TC-19–TC-20. |
| Tiến độ | Ngày công dùng và mốc đạt so với lịch T0 đã duyệt | 54 ngày công kế hoạch đến M6. Báo riêng công dự phòng đã dùng. | Chưa có T0, bảng WBS theo tuần. |
| Lỗi ảnh hưởng bàn giao | Số lỗi mở làm ghi sai/trùng dữ liệu, mất khả năng kiểm soát hoặc gửi ngoài quyền | 0 lỗi thuộc nhóm này khi phát hành đợt liên quan. | Chưa kiểm, sổ lỗi và biên bản mốc. |

#### 1.3. Quản lý rủi ro dự án — Project Risks

| Mã | Rủi ro và dấu hiệu | Khả năng / ảnh hưởng dự kiến | Phòng ngừa và ứng phó | Đầu mối dự kiến |
| --- | --- | --- | --- | --- |
| R01 | OpenRPA build lỗi hoặc cần kết nối ngoài dự kiến để chạy độc lập. | Trung bình / cao | Ghi commit và phụ thuộc, build thử sớm, kiểm chạy ngắt mạng. Đưa bằng chứng và phương án điều chỉnh phạm vi tới M3. | Kiến trúc |
| R02 | Selector sai khi cửa sổ đổi, DPI hoặc panel lấy focus. | Cao / cao | Dùng đối tượng giao diện ưu tiên, kiểm lại cửa sổ trước input, thử đa màn hình. Tạm dừng và hiển thị mục tiêu khi sai. | Triển khai |
| R03 | Ứng dụng đích đã lưu nhưng nhật ký chưa xác nhận. | Trung bình / cao | Chốt khóa đối chiếu và mô phỏng mất kết nối quanh bước lưu. Giữ trạng thái chờ đối chiếu trước khi chạy lại. | Kiến trúc và QA |
| R04 | PDF scan khó đọc hoặc trường OCR sai. | Cao / cao | Dùng corpus đại diện và vùng nguồn, kiểm quy tắc trước chuyển dữ liệu. Giữ bản ghi lỗi ở hàng chờ soát. | Nghiệp vụ |
| R05 | Bộ cài thiếu runtime, DLL native, dữ liệu OCR hoặc gặp hạn chế quyền cài. | Trung bình / cao | Khóa manifest, thử cài sạch offline tại M3 và M6. Thay đổi phương án đóng gói theo bằng chứng. | Triển khai và quản trị máy |
| R06 | Thông tin xác thực hoặc dữ liệu nghiệp vụ xuất hiện trong log, ảnh, gói xuất. | Trung bình / cao | Dùng dữ liệu giả, rà trường nhật ký và quyền đọc/gửi. Khoanh vùng và sửa nguồn ghi khi có phát hiện. | QA và quản trị dữ liệu |
| R07 | Connector hoặc mô-đun ngoài phạm vi thực hiện kết nối khi offline hoặc gửi lại ngoài quyền. | Trung bình / cao | Kiểm từng đường kết nối được công bố, tắt giữa yêu cầu, dùng connector mẫu. Chặn phát hành đường chưa kiểm soát. | Kiến trúc |
| R08 | OCR hoặc xử lý lô làm UI trễ và thao tác dừng khó dùng. | Trung bình / cao | Đo trên corpus, giới hạn tải và chạy nền phù hợp. Điều chỉnh lô/mô-đun theo kết quả đo. | Triển khai |
| R09 | Chậm quyết định về dữ liệu, quyền hoặc năng lực nhân sự. | Cao / trung bình | Ghi chủ quyết định và hạn theo cổng. Ưu tiên gói độc lập, cập nhật mốc phần phụ thuộc. | Phụ trách dự án |
| R10 | Mở rộng sớm sang lập lịch, khóa máy, nhiều desktop hoặc AI tự do. | Trung bình / cao | Ghi yêu cầu vào backlog, đánh giá tác động và phê duyệt lại ước lượng theo mục 7. | Phụ trách dự án |
| R11 | Bản cập nhật làm workflow cũ không mở được hoặc mất lịch sử. | Trung bình / cao | Kiểm nâng cấp trên bản sao dữ liệu, giữ bộ cài trước và xác nhận đường phục hồi. | Triển khai và QA |

### 2. Phương pháp quản lý — Management Approach

#### 2.1. Quản lý chất lượng — Quality Management

QA kiểm soát chất lượng yêu cầu, thiết kế và phương pháp kiểm. QC chạy kiểm thử và ghi bằng chứng theo đợt. Mỗi ca có môi trường, đầu vào, kết quả mong đợi, kết quả quan sát, người thực hiện và tham chiếu build. Dùng dữ liệu giả hoặc dữ liệu mẫu được phép.

| Lớp kiểm | Nội dung và bằng chứng dự kiến |
| --- | --- |
| Rà soát thiết kế và mã | Đối chiếu yêu cầu, UC, trạng thái, nhật ký, quyền và thiết kế. Ưu tiên rà soát độc lập khi thay đổi ghi dữ liệu, phục hồi hoặc online theo quy ước dự án. |
| Kiểm thử đơn vị | Kiểm ánh xạ dòng, biến, điều kiện, giới hạn thử lại, chuyển trạng thái và kiểm dữ liệu OCR. Chốt công cụ sau M3. |
| Kiểm thử tích hợp | Chạy workflow với ứng dụng/thư mục thử. Mô phỏng lỗi giữa lần ghi tại đích và lần xác nhận lịch sử. Kiểm nâng cấp và mở lại dữ liệu lưu trước đó. |
| Kiểm thử bảo vệ dữ liệu | Kiểm quyền tệp và connector, thử bí mật giả trong log, tắt/bật online và mất mạng với connector mẫu khi tới đợt online. |
| Kiểm thử hệ thống và đóng gói | Cài sạch trên máy phù hợp, ngắt Internet trước khi cài, chạy lô dữ liệu có lỗi và kiểm điều khiển UI. Ghi DPI, số màn hình, cấu hình và phiên bản bộ cài. |
| UAT | Người dùng đại diện thực hiện ghi/sửa/lặp và tiếp quản bằng dữ liệu giả. Đợt tài liệu thêm đối chiếu PDF/OCR. Đợt online thêm kiểm quyền gửi và trạng thái sau gián đoạn. |

UAT offline gồm cài và mở ứng dụng, ghi và lưu quy trình, phát lại theo ba dòng mẫu, đưa cửa sổ sai, rồi ngắt sau khi đích nhận bản ghi. Bằng chứng đạt gồm bộ cài đã thử, ảnh hoặc log phù hợp, kết quả tại đích và lịch sử đối chiếu cùng bản ghi. Tập ca OCR và online theo mục I.11 của yêu cầu hiện hành được giữ cho đợt tương ứng. Lỗi còn mở được ghi mức độ, tác động, người xử lý và kết quả chạy lại. Mốc M5 cần kết quả của toàn bộ ca bắt buộc trong đợt cùng xác nhận UAT của vai trò được phân công.

#### 2.2. Kế hoạch đào tạo và tự nghiên cứu — Project Training Plan

| Chủ đề | Người tham gia dự kiến | Thời điểm / công sức trong WBS | Đầu ra |
| --- | --- | --- | --- |
| Khảo sát công việc và xác định phép đối chiếu | Nghiệp vụ, đại diện vận hành | Tuần 1–3, 1 ngày công | Hai hoặc ba phiếu luồng, dữ liệu giả và trường hợp gián đoạn. |
| C#, WPF/MVVM, OpenRPA và runtime | Kiến trúc, triển khai | Tuần 4–6, 2 ngày công | Build tái lập và mẫu ghi/phát trên cửa sổ thử. |
| Selector, focus, DPI và tiếp quản | Triển khai, QA | Tuần 5–6, 1 ngày công | Checklist cửa sổ và thí nghiệm DPI. |
| Phục hồi trạng thái, nhật ký và đóng gói offline | Kiến trúc, triển khai, QA | Tuần 7–16, 2 ngày công | Mẫu đối chiếu trạng thái và biên bản cài sạch. |
| Đọc PDF/OCR theo trang, trích và soát trường | Triển khai, nghiệp vụ | Tuần 5–6, 1 ngày công | Bộ PDF giả và kết quả có tham chiếu trang/vùng. |
| Quyền online, hủy yêu cầu và đối chiếu trước khi gửi lại | Kiến trúc, QA | Đợt online, 1 ngày công trong dự toán đợt | Thử với connector mẫu và ghi kết quả. |

### 3. Phân công trách nhiệm — Responsibility Assignments

#### 3.1. Cơ cấu tổ chức dự án — Project Organization

Mô hình đề xuất có một người phụ trách dự án điều phối các chức năng nghiệp vụ, kiến trúc, triển khai và QA. Một người có thể kiêm nhiệm các chức năng thực hiện. Đại diện nghiệp vụ, quản trị môi trường và người rà soát tham gia theo từng mốc. Vai trò trợ lý phát triển hỗ trợ tạo và rà tài liệu theo quy ước dự án. Thẩm quyền duyệt và danh sách người phụ trách cần xác nhận trước T0.

#### 3.2. Vai trò và trách nhiệm chi tiết — Roles & Responsibilities

| Vai trò | Trách nhiệm dự kiến |
| --- | --- |
| Phụ trách dự án (PM) | Quản lý WBS, phạm vi, nguồn lực, quyết định mở, cấu hình và mốc bàn giao. |
| Nghiệp vụ (BA) | Khảo sát và mô tả quy trình, ngoại lệ, quy tắc, tiêu chí và truy vết. |
| Đại diện người vận hành (NV) | Cung cấp ví dụ được phép, xác nhận kết quả nghiệp vụ và tham gia UAT. |
| Kiến trúc và triển khai (KT) | Build thử, thiết kế mô-đun, triển khai workflow, OCR, lưu trữ, online và đóng gói theo đợt. |
| Đảm bảo chất lượng (QA) | Rà soát và chạy ca thử, ghi lỗi, bằng chứng, kết quả chạy lại và giới hạn. |
| Quản trị môi trường/dữ liệu (QT) | Xác nhận máy, quyền cài, quyền truy cập, quy định lưu ảnh/OCR và dữ liệu được phép gửi. |

#### 3.3. Ma trận trách nhiệm RACI — RACI Chart

**R** thực hiện, **A** chịu trách nhiệm cuối, **C** được tham vấn, **I** được thông báo. Ma trận dự kiến, có thể kiêm nhiệm theo phân công thực tế.

| Công việc | PM | BA | NV | KT | QA | QT |
| --- | --- | --- | --- | --- | --- | --- |
| Báo cáo 1–2, kế hoạch và phạm vi | A | R | C | C | C | I |
| SRS, UC, mẫu và phép đối chiếu | A | R | C | C | C | C |
| Máy thử, bộ mẫu được phép và điều kiện cài | A | C | C | R | C | R |
| PoC, thiết kế và phát triển offline | A | C | I | R | C | C |
| Kiểm thử và đóng lỗi | A | C | I | R | R | C |
| Thực hiện UAT và ghi nhận phản hồi | A | C | R | C | R | I |
| Đóng gói và bàn giao | A | I | C | R | C | C |
| Đặc tả quyền dữ liệu và tiến trình online | A | R | C | C | C | R |

### 4. Quản lý truyền thông dự án — Project Communications

| Hạng mục | Thành phần | Thời điểm | Nội dung và hồ sơ |
| --- | --- | --- | --- |
| Cập nhật tiến độ | PM, người thực hiện | Hằng tuần | WBS, công dùng/còn lại, mốc dự báo, rủi ro, quyết định đến hạn. Ghi vào nhật ký dự án khi thiết lập. |
| Chốt đầu vào nghiệp vụ | BA, NV, QT, PM | Trước M2 và trước đợt phụ thuộc | Phiếu xác nhận ứng dụng, mẫu, khóa đối chiếu và ngoại lệ. |
| Rà soát thiết kế | KT, QA, PM | Trước M3 và khi đổi hợp đồng mô-đun | Bằng chứng build, tác động và quyết định kiến trúc có người chịu trách nhiệm. |
| Báo lỗi hoặc yêu cầu đổi phạm vi | Người phát hiện, PM, đầu mối liên quan | Khi phát sinh | Ghi mã yêu cầu, bước tái hiện, phiên bản, tác động và quyết định tiếp theo. |
| UAT và bàn giao | NV, QA, KT, PM, QT | M5 và M6 | Demo theo ca thử, biên bản, danh mục bộ cài/tài liệu và giới hạn. |

Kênh trao đổi và người nhận do dự án xác nhận. Sử dụng dữ liệu giả trong báo cáo, demo và kho mã. Hồ sơ thật, ảnh có dữ liệu nghiệp vụ và bí mật xác thực chỉ xử lý theo kênh và quyền được phê duyệt.

### 5. Quản lý cấu hình — Configuration Management

#### 5.1. Quản lý tài liệu — Document Management

Nguồn Markdown hiện hành đặt trong `.docs/`. Giữ Báo cáo 1, Báo cáo 2, yêu cầu, ngữ cảnh và tài liệu điều phối theo vị trí hiện có. SRS, SDS, ca kiểm thử, hướng dẫn vận hành và tài liệu tổng kết là đầu ra kế hoạch theo từng mốc. Mỗi bản ghi phiên bản, ngày, trạng thái, người duyệt nếu có và phạm vi thay đổi. Khi sửa một yêu cầu, cập nhật mã truy vết và tài liệu phụ thuộc trong cùng đợt. Sơ đồ Mermaid đi cùng tài liệu nguồn. Bản xuất bổ sung chỉ lập khi được giao.

#### 5.2. Quản lý mã nguồn và phát hành — Source Code Management

1. Ghi commit upstream, cấu hình build, runtime và phiên bản phụ thuộc tại M3. Đánh dấu cấu hình nào đã dựng được trên máy thử.
2. Đề xuất nhánh thay đổi theo FR hoặc lỗi, gộp sau rà soát và kiểm thử liên quan. Bản ứng viên phát hành tham chiếu commit, manifest bộ cài, tài liệu, dữ liệu mẫu được phép và kết quả thử.
3. Tách dữ liệu người dùng khỏi thư mục cài. Nếu thay lưu trữ hoặc định dạng, kiểm nâng cấp trên bản sao workflow/lịch sử cũ và ghi phương án phục hồi.
4. Cài lại bộ cài trên máy Windows sạch, ngắt Internet. Ghi phiên bản, mã SHA-256, ma trận đã thử, danh mục giấy phép/phụ thuộc và giới hạn. Xác nhận bản phát hành theo M6.

#### 5.3. Công cụ và hạ tầng — Tools & Infrastructures

| Hạng mục | Định hướng | Mục đích và điểm kiểm |
| --- | --- | --- |
| Runtime và giao diện | C#, WPF/XAML, MVVM | Xác nhận commit OpenRPA và target framework. Nguồn ghi nhận `net462` ở bản tham khảo. Đánh giá .NET Framework 4.8 hoặc tách tiến trình theo bằng chứng. |
| Workflow | OpenRPA, cơ chế Windows của OpenRPA | Kiểm recorder, selector, phát lại, lưu/mở và tùy biến. |
| PDF, OCR và Excel | PdfPig, PDFium, Tesseract Việt/Anh, ClosedXML | Lựa chọn đề xuất. Kiểm gói native, chất lượng mẫu và phiên bản tương thích. |
| Lưu trữ và trao đổi | Định dạng OpenRPA, SQLite, JSON, tài liệu/ảnh dạng tệp tham chiếu | Kiểm hợp đồng lưu lịch sử/trạng thái và khả năng mở dữ liệu đã lưu. |
| Đóng gói | Bộ cài Windows, đánh giá Inno Setup | Cài sạch, chạy offline, cập nhật và kiểm phụ thuộc. |
| Quản lý và thử | Git, Markdown, Mermaid, máy Windows sạch hoặc VM phù hợp, corpus giả | Ghi nhận commit, bằng chứng cài/test, phiên bản, Windows, DPI và số màn hình. |

### 6. Cổng kiểm soát các điểm nghiệp vụ còn mở — Open Points Gate

| Mốc | Điểm cần chốt và bằng chứng | Xử lý khi chưa đủ |
| --- | --- | --- |
| M1, tuần 1 | Mục tiêu, phạm vi đề xuất, người phụ trách, máy và công việc mẫu ban đầu. DEC-01 có thể theo dõi riêng. | Cập nhật điều kiện T0 và các gói chuẩn bị có thể triển khai. |
| M2, tuần 3 | DEC-02 và DEC-03 cho bản offline. Có ma trận máy, ứng dụng, hai hoặc ba luồng, khóa đối chiếu và ca thử biên. Chốt phần quyền/lưu lịch sử cần cho đợt tại DEC-07. | Giữ phần phụ thuộc ở trạng thái chờ và chỉ thử với đầu vào giả đã xác định. |
| M3, tuần 6 | Build chạy độc lập, ghi/phát cửa sổ mẫu, cài offline thử, thử OCR, hồ sơ runtime và phụ thuộc. DEC-09 cần quyết định trước khi bố trí FR-17–FR-18 vào đợt cụ thể. | Ghi lỗi và bằng chứng, thẩm định thay đổi runtime hoặc phạm vi. |
| M4, tuần 12 | Ứng viên offline tích hợp, chạy được quy trình mẫu, lưu trạng thái và bằng chứng hồi quy bước ghi. | Sửa lỗi tại phạm vi bị ảnh hưởng trước kiểm chứng UAT. |
| M5, tuần 15 | UAT offline, biên bản ca bắt buộc và xác nhận lỗi ảnh hưởng ghi dữ liệu/kiểm soát đã xử lý. | Cập nhật lịch phát hành, giữ lỗi và điều kiện chạy lại. |
| M6, tuần 16–18 | Bộ cài, mã băm, danh mục phụ thuộc, hướng dẫn, bằng chứng cài sạch và hồ sơ bàn giao. | Lập lại mốc theo phần còn thiếu và số dự phòng đã dùng. |
| Trước mở rộng tài liệu | DEC-04 và phần DEC-08 liên quan OCR, lô và giới hạn tài nguyên. Có corpus, bản chuẩn, mẫu trích và phép đo. | Giữ thử nghiệm với dữ liệu giả, chờ xác nhận trước nghiệm thu. |
| Trước mở rộng online | DEC-06, DEC-07 liên quan dịch vụ, quyền và phạm vi kiểm soát. DEC-05 chốt riêng nếu có lập lịch hoặc chạy vắng người. | Thử logic bằng connector mẫu. Chờ quyền trước khi kết nối dịch vụ và truyền dữ liệu. |

### 7. Quản lý yêu cầu bổ sung

| Nhóm ứng viên | Căn cứ và điều kiện đánh giá | Đầu ra trước khi đưa vào kế hoạch |
| --- | --- | --- |
| Hàng đợi và gói chia sẻ | FR-17–FR-18, DEC-09 | Giai đoạn phát hành, mô tả phụ thuộc gói, ca kiểm chạy tuần tự và nhập thiếu phụ thuộc. |
| Lập lịch và kích hoạt khi có tệp mới | Mở rộng đề xuất mục I.5, DEC-05 | Hành vi khi máy khóa, tệp chưa ghi xong, chạy lặp và xung đột điều khiển desktop. |
| Connector bổ sung và AI | FR-19–FR-20, DEC-06 và DEC-07 | Dịch vụ, quyền dữ liệu, ca mất mạng, hủy giữa yêu cầu và quy tắc gửi lại. |
| Mẫu PDF/ảnh hoặc ứng dụng mới | FR-07, FR-10–FR-12, DEC-03/04/08 | Cửa sổ/corpus đại diện, điều kiện biên, công sức và ảnh hưởng tương thích. |

Mỗi yêu cầu thay đổi (CR) ghi nguồn, mục tiêu, FR/BR/NFR bị ảnh hưởng, dữ liệu/quyền liên quan, gói WBS, ước lượng, ca kiểm thử và người quyết định. Khi được chấp nhận, cập nhật kế hoạch và phiên bản tài liệu cùng quyết định. Các ước lượng tại mục 1.1 dùng để lập kế hoạch dự thảo. Yêu cầu bổ sung chỉ vào công sức đã cam kết sau khi đánh giá và phê duyệt.

## Tài liệu tham khảo

1. [Yêu cầu phần mềm](<../Yeu cau phan mem.md>) — mục I về chức năng, quy tắc, phát hành và nghiệm thu, mục II về định hướng công nghệ.
2. [Ngữ cảnh dự án](../PROJECT_CONTEXT.md) — trạng thái và quyết định kỹ thuật hiện hành.
3. [Báo cáo 1 — Giới thiệu phần mềm](<../Bao cao 1/Report1_Gioi_thieu.md>) — quy trình, FR/BR/NFR, TC và DEC.
4. [Phối hợp các vai trò](../MULTI_AGENT.md) và [vai trò nghiệp vụ](../agents/business.md) — nguyên tắc giao việc, rà soát và bàn giao.
5. [Report2_Project Management Plan_VIE.md](https://chatgpt.com/library?file_id=libfile_b649a7d636908191b3f3aa6f8fb5ca96&account_id=personal) — mẫu bố cục kế hoạch quản lý dự án.
