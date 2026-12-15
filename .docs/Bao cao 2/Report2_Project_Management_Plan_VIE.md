# SATW · Báo cáo 2 — Kế hoạch quản lý dự án

**Phiên bản 2.0 · 15/12/2026 · Dự thảo sau tích hợp SACD**

Căn cứ [yêu cầu phần mềm](../Yeu%20cau%20phan%20mem.md) và [Báo cáo 1](../Bao%20cao%201/Report1_Gioi_thieu.md). Phạm vi mới dùng 12 mô-đun, 8 tình huống, 34 FR, 13 BR và 15 NFR. Các tiêu chí mô tả hành vi cần kiểm chứng.

## 1. Phạm vi, kế hoạch và nguồn lực

Một sản phẩm cá nhân trên Windows. Người dùng vừa thiết kế vừa vận hành. PM điều phối tiến độ, BA xác nhận mẫu và ngoại lệ, kiến trúc kiểm chứng phụ thuộc, triển khai viết mã, QA kiểm tra độc lập. Đại diện người dùng xác nhận kết quả trên máy thử. Những vai trò này có thể kiêm nhiệm, cần ghi người thực hiện và người rà soát riêng trong biên bản.

Lịch M1–M6 và 54 ngày công của v1 chỉ có giá trị lịch sử. Chưa có số đo P0 để cam kết ngày bàn giao. Sau P0, tách từng gói thành thiết kế, lập trình, kiểm thử và sửa lỗi. Người phụ trách ước lượng ngày công lạc quan O, thường gặp M và bi quan P. PM tổng hợp (O + 4M + P) / 6 theo gói, chia cho năng lực thực tế, kiểm tra đường phụ thuộc trước khi khóa lịch.

| Giai đoạn | Sản phẩm cần có | Điều kiện chuyển giai đoạn |
|---|---|---|
| P0 | Kiểm chứng OpenRPA độc lập, phiên bản .NET, OCR và ứng dụng đích | Ghi lại bản nguồn, cấu hình máy, kết quả build, chạy thử và số đo. Nếu không tương thích, thử tách tiến trình hoặc thay bộ kết nối. |
| P1 | Lõi ngoại tuyến, bảng điều khiển, ghi và phát lại | Nhập đúng dữ liệu mẫu, dừng an toàn và phục hồi không trùng. |
| P2 | Tài liệu, kho kiến thức, báo cáo và lịch | Hoàn tất UC-02, UC-05, UC-06, UC-08 không cần AI. |
| P3 | AI Online và trợ lý học tập | Kiểm tra giới hạn dữ liệu, chi phí và chuyển sang thao tác thủ công. |
| P4 | Đóng gói và nghiệm thu | Cài thử trên máy sạch, khôi phục bản sao, kiểm tra phụ thuộc, tài liệu vận hành và các ca nghiệm thu. |

### 1.1. Gói công việc và phụ thuộc

| Gói | Chủ trì | Phạm vi và đầu ra | Tiền đề |
|---|---|---|---|
| P0 | Kiến trúc | Build thử độc lập, soát mạng, quyền cài, DPI, giấy phép, mẫu OCR và khóa đối chiếu | Có máy thử và dữ liệu tổng hợp |
| P1 | Triển khai | M01–M04, M05 đọc dòng, M12 cấu hình và lịch sử. UC-01, UC-03, FR-21, FR-32 | Có kết quả P0 và ứng dụng đích mẫu |
| P2 | BA và triển khai | M05–M07, M11, sao lưu M12. UC-02, UC-05, UC-06, UC-08. Email và web dùng phiên được phép | P1 đã kiểm phục hồi. Có bộ mẫu và số liệu chuẩn |
| P3 | Kiến trúc và triển khai | M08–M10, UC-04 và UC-07. Kiểm bằng dịch vụ giả trước khi dùng dịch vụ thật | Có chính sách dữ liệu, hạn mức và kho thử P2 |
| P4 | QA | Kiểm hồi quy toàn bộ, cài sạch, cập nhật, phục hồi, bàn giao và ghi giới hạn | P1–P3 có bằng chứng theo phạm vi phát hành |

### 1.2. Theo dõi và xử lý sai lệch

Mỗi tuần PM đối chiếu ngày công thực tế, số FR có bằng chứng, lỗi theo mức độ và các phụ thuộc bị chặn. Báo riêng số ca chưa chạy. Không tính ca bị chặn vào số đạt. Đo thời gian một lô thủ công và tự động trên cùng dữ liệu. Báo cả thời gian sửa OCR và đối chiếu. Nếu có ghi trùng, lộ bí mật, nộp sai quyền hoặc phát sinh phí ngoài hạn mức, dừng phát hành và kiểm lại sau sửa.

| Rủi ro bổ sung | Dấu hiệu | Xử lý và người chịu trách nhiệm |
|---|---|---|
| Tổng hợp sai | Trùng hồ sơ hoặc cộng tồn nhiều kỳ | BA giữ bộ số chuẩn và kiểm danh sách nguồn |
| Mất dữ liệu cá nhân | Bản sao thiếu tệp hoặc sai mã kiểm | QA phục hồi vào kho tạm, không thay kho đang dùng |
| Xung đột lịch | Hai tác vụ cùng nhận desktop | Kiến trúc kiểm quyền độc quyền và thứ tự chờ |
| Hết hạn mức hoặc xung đột đáp án | Không rõ giá hoặc hai nguồn khác nhau | Triển khai dừng, cho tiếp quản, không tự chuyển dịch vụ |

#### 1.3. Quản lý rủi ro dự án — Project Risks

| Mã | Rủi ro và dấu hiệu | Khả năng / ảnh hưởng dự kiến | Phòng ngừa và ứng phó | Đầu mối dự kiến |
| --- | --- | --- | --- | --- |
| R01 | OpenRPA build lỗi hoặc cần kết nối ngoài dự kiến để chạy độc lập. | Trung bình / cao | Ghi commit và phụ thuộc, build thử sớm, kiểm chạy ngắt mạng. Đưa bằng chứng và phương án điều chỉnh phạm vi tới P0. | Kiến trúc |
| R02 | Selector sai khi cửa sổ đổi, DPI hoặc panel lấy focus. | Cao / cao | Dùng đối tượng giao diện ưu tiên, kiểm lại cửa sổ trước input, thử đa màn hình. Tạm dừng và hiển thị mục tiêu khi sai. | Triển khai |
| R03 | Ứng dụng đích đã lưu nhưng nhật ký chưa xác nhận. | Trung bình / cao | Chốt khóa đối chiếu và mô phỏng mất kết nối quanh bước lưu. Giữ trạng thái chờ đối chiếu trước khi chạy lại. | Kiến trúc và QA |
| R04 | PDF scan khó đọc hoặc trường OCR sai. | Cao / cao | Dùng corpus đại diện và vùng nguồn, kiểm quy tắc trước chuyển dữ liệu. Giữ bản ghi lỗi ở hàng chờ soát. | Nghiệp vụ |
| R05 | Bộ cài thiếu runtime, DLL native, dữ liệu OCR hoặc gặp hạn chế quyền cài. | Trung bình / cao | Khóa manifest, thử cài sạch offline tại P0 và P4. Thay đổi phương án đóng gói theo bằng chứng. | Triển khai và quản trị máy |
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
| Kiểm thử đơn vị | Kiểm ánh xạ dòng, biến, điều kiện, giới hạn thử lại, chuyển trạng thái và kiểm dữ liệu OCR. Chốt công cụ sau P0. |
| Kiểm thử tích hợp | Chạy workflow với ứng dụng/thư mục thử. Mô phỏng lỗi giữa lần ghi tại đích và lần xác nhận lịch sử. Kiểm nâng cấp và mở lại dữ liệu lưu trước đó. |
| Kiểm thử bảo vệ dữ liệu | Kiểm quyền tệp và connector, thử bí mật giả trong log, tắt/bật online và mất mạng với connector mẫu khi tới đợt online. |
| Kiểm thử hệ thống và đóng gói | Cài sạch trên máy phù hợp, ngắt Internet trước khi cài, chạy lô dữ liệu có lỗi và kiểm điều khiển UI. Ghi DPI, số màn hình, cấu hình và phiên bản bộ cài. |
| UAT | Người dùng đại diện thực hiện ghi/sửa/lặp và tiếp quản bằng dữ liệu giả. Đợt tài liệu thêm đối chiếu PDF/OCR. Đợt online thêm kiểm quyền gửi và trạng thái sau gián đoạn. |

UAT offline gồm cài và mở ứng dụng, ghi và lưu quy trình, phát lại theo ba dòng mẫu, đưa cửa sổ sai, rồi ngắt sau khi đích nhận bản ghi. Bằng chứng đạt gồm bộ cài đã thử, ảnh hoặc log phù hợp, kết quả tại đích và lịch sử đối chiếu cùng bản ghi. Tập ca OCR và online theo mục 9 của yêu cầu v2.0 được giữ cho đợt tương ứng. Lỗi còn mở được ghi mức độ, tác động, người xử lý và kết quả chạy lại. Mốc P4 cần kết quả của toàn bộ ca bắt buộc trong đợt cùng xác nhận UAT của vai trò được phân công.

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
| Chốt đầu vào nghiệp vụ | BA, NV, QT, PM | Trước P0 và trước đợt phụ thuộc | Phiếu xác nhận ứng dụng, mẫu, khóa đối chiếu và ngoại lệ. |
| Rà soát thiết kế | KT, QA, PM | Trước P0 và khi đổi hợp đồng mô-đun | Bằng chứng build, tác động và quyết định kiến trúc có người chịu trách nhiệm. |
| Báo lỗi hoặc yêu cầu đổi phạm vi | Người phát hiện, PM, đầu mối liên quan | Khi phát sinh | Ghi mã yêu cầu, bước tái hiện, phiên bản, tác động và quyết định tiếp theo. |
| UAT và bàn giao | NV, QA, KT, PM, QT | P3 và P4 | Demo theo ca thử, biên bản, danh mục bộ cài/tài liệu và giới hạn. |

Kênh trao đổi và người nhận do dự án xác nhận. Sử dụng dữ liệu giả trong báo cáo, demo và kho mã. Hồ sơ thật, ảnh có dữ liệu nghiệp vụ và bí mật xác thực chỉ xử lý theo kênh và quyền được phê duyệt.

### 5. Quản lý cấu hình — Configuration Management

#### 5.1. Quản lý tài liệu — Document Management

Nguồn Markdown hiện hành đặt trong `.docs/`. Giữ Báo cáo 1, Báo cáo 2, yêu cầu, ngữ cảnh và tài liệu điều phối theo vị trí hiện có. SRS, SDS, ca kiểm thử, hướng dẫn vận hành và tài liệu tổng kết là đầu ra kế hoạch theo từng mốc. Mỗi bản ghi phiên bản, ngày, trạng thái, người duyệt nếu có và phạm vi thay đổi. Khi sửa một yêu cầu, cập nhật mã truy vết và tài liệu phụ thuộc trong cùng đợt. Sơ đồ Mermaid đi cùng tài liệu nguồn. Bản xuất bổ sung chỉ lập khi được giao.

#### 5.2. Quản lý mã nguồn và phát hành — Source Code Management

1. Ghi commit upstream, cấu hình build, runtime và phiên bản phụ thuộc tại P0. Đánh dấu cấu hình nào đã dựng được trên máy thử.
2. Đề xuất nhánh thay đổi theo FR hoặc lỗi, gộp sau rà soát và kiểm thử liên quan. Bản ứng viên phát hành tham chiếu commit, manifest bộ cài, tài liệu, dữ liệu mẫu được phép và kết quả thử.
3. Tách dữ liệu người dùng khỏi thư mục cài. Nếu thay lưu trữ hoặc định dạng, kiểm nâng cấp trên bản sao workflow/lịch sử cũ và ghi phương án phục hồi.
4. Cài lại bộ cài trên máy Windows sạch, ngắt Internet. Ghi phiên bản, mã SHA-256, ma trận đã thử, danh mục giấy phép/phụ thuộc và giới hạn. Xác nhận bản phát hành theo P4.

#### 5.3. Công cụ và hạ tầng — Tools & Infrastructures

| Hạng mục | Định hướng | Mục đích và điểm kiểm |
| --- | --- | --- |
| Runtime và giao diện | C#, WPF/XAML, MVVM | Xác nhận commit OpenRPA và target framework. Nguồn ghi nhận `net462` ở bản tham khảo. Đánh giá .NET Framework 4.8 hoặc tách tiến trình theo bằng chứng. |
| Workflow | OpenRPA, cơ chế Windows của OpenRPA | Kiểm recorder, selector, phát lại, lưu/mở và tùy biến. |
| PDF, OCR và Excel | PdfPig, PDFium, Tesseract Việt/Anh, ClosedXML | Lựa chọn đề xuất. Kiểm gói native, chất lượng mẫu và phiên bản tương thích. |
| Lưu trữ và trao đổi | Định dạng OpenRPA, SQLite, JSON, tài liệu/ảnh dạng tệp tham chiếu | Kiểm hợp đồng lưu lịch sử/trạng thái và khả năng mở dữ liệu đã lưu. |
| Đóng gói | Bộ cài Windows, đánh giá Inno Setup | Cài sạch, chạy offline, cập nhật và kiểm phụ thuộc. |
| Quản lý và thử | Git, Markdown, Mermaid, máy Windows sạch hoặc VM phù hợp, corpus giả | Ghi nhận commit, bằng chứng cài/test, phiên bản, Windows, DPI và số màn hình. |


### 6. Quản lý thay đổi

Mỗi đề nghị nêu lý do, FR/BR/NFR, mô-đun, dữ liệu, ca thử, tác động lịch và cách quay lui. Người phụ trách duyệt phạm vi trước khi cập nhật SRS, SDS và [kế hoạch kiểm thử](../Bao%20cao%205/Report5.0_Test_Documentation.md). P0 chốt ma trận Windows, ứng dụng đích và mẫu tài liệu. P2 chốt thời hạn lưu và cách xử lý lịch bị lỡ. P3 chốt nhà cung cấp và quyền dữ liệu. P4 chỉ công bố cấu hình có bằng chứng.
