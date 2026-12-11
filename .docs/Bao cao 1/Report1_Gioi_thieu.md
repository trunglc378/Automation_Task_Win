# Báo cáo 1 — Giới thiệu phần mềm tự động hóa công việc trên Windows

**Tên làm việc** *phần mềm tự động hóa công việc trên Windows* 

**Tên Tiếng Anh** *Software for Automating Tasks on Windows*

**Tên viết tắt** *SATW*

**Căn cứ** Tài liệu dự án cập nhật ngày 10/12/2026.  
**Trạng thái** Báo cáo ở bước xác định yêu cầu và chuẩn bị kiểm chứng kỹ thuật.

## 1. Nhu cầu và mục tiêu

Khi xử lý một lô hồ sơ scan, người dùng phải đọc từng trang, kiểm tra các trường cần nhập, chuyển sang ứng dụng đích và kiểm tra kết quả sau khi lưu. Công việc lặp lại với mỗi hồ sơ. Khi bị gián đoạn, người dùng còn phải xác định bản ghi nào đã được lưu trước khi tiếp tục.

Phần mềm cho phép ghi lại thao tác thành các bước có thể chỉnh sửa, thay dữ liệu cố định bằng tham số, lưu quy trình và chạy lại với dữ liệu mới. Trong lúc chạy, người dùng có thể xem bước hiện tại, tạm dừng để thao tác thủ công và cho chạy tiếp sau khi đối chiếu trạng thái. Phần mềm ưu tiên xử lý tại máy. Máy được phép kết nối có thể dùng thêm connector và AI theo quyền đã cấu hình.

| Mục tiêu nguồn | Kết quả hướng tới |
| --- | --- |
| OBJ-01–OBJ-03 | Giảm thao tác lặp. Người dùng thiết kế nhiều quy trình và tái sử dụng quy trình theo số lần cố định, từng dòng dữ liệu hoặc từng tệp. |
| OBJ-04 | Kết hợp đọc tài liệu, đối chiếu dữ liệu và nhập liệu vào một hoặc nhiều ứng dụng. |
| OBJ-05–OBJ-06 | Vận hành cốt lõi offline. Người vận hành quan sát được bước đang chạy, kết quả và các điểm cần can thiệp. |
| OBJ-07 | Mở rộng chức năng online trên máy được phép, với quyền gửi dữ liệu và quyền AI thực thi được xét riêng. |

Người dùng chính là người thường xuyên nhập liệu, xử lý PDF/ảnh, thao tác ứng dụng Windows, làm việc với tệp và tổng hợp kết quả. Một người có thể vừa thiết kế quy trình vừa vận hành. Vai trò quản trị, người duyệt dữ liệu và quyền cụ thể cần xác nhận theo đơn vị sử dụng.

## 2. Phạm vi phát triển và trải nghiệm sử dụng

| Giai đoạn | Đầu ra cần chứng minh |
| --- | --- |
| Kiểm chứng kỹ thuật | Chọn commit OpenRPA, ghi runtime và phụ thuộc, build và chạy độc lập. Thử ghi/phát trên ứng dụng mẫu, tùy biến giao diện và OCR mẫu. |
| Bản offline đầu tiên | Quản lý và chỉnh sửa quy trình, ghi macro, selector, đọc dữ liệu, lặp theo dòng, thực thi, giám sát, tiếp quản và nhật ký. Phạm vi giao diện tiếng Việt cần xác nhận theo yêu cầu đề xuất. |
| Mở rộng tài liệu | Đọc PDF có lớp chữ, OCR PDF scan/ảnh theo trang, trích trường, soát và sửa dữ liệu rồi nhập hàng loạt. |
| Mở rộng online | Connector, công tắc online, quyền gửi dữ liệu và AI sử dụng bộ thực thi chung. Kiểm chứng tắt online, mất mạng và bật lại. |

Lập lịch, kích hoạt khi có tệp mới và các connector bổ sung thuộc hướng mở rộng. Khả năng chạy khi khóa máy, chạy vắng người, hỗ trợ chữ viết tay và danh sách ứng dụng đích cần căn cứ riêng. Giới hạn đề xuất là mỗi desktop chỉ có một tác vụ phát chuột/phím tại một thời điểm. OCR và xử lý tệp có thể chạy nền theo giới hạn tài nguyên cần đo.

Màn hình **Công việc** quản lý quy trình và lịch sử. **Thiết kế** cho phép sửa bước, tham số và vòng lặp. **Quan sát** hiển thị trang/vùng nguồn và mục tiêu thao tác. **Điều khiển** cung cấp các nút ghi, chạy, tạm dừng, tiếp tục, hủy và dừng khẩn cấp. **Kết quả** trình bày dữ liệu đã xử lý, tiến độ và lỗi. Khu vực **Trợ lý online** hiển thị khả năng sử dụng AI theo quyền. Khi offline, giao diện dẫn người dùng tới quy trình và tham số sẵn có. Bảng điều khiển cần thu gọn hoặc đổi vị trí để bảo toàn cửa sổ đích, focus và tọa độ.

## 3. Quy trình nghiệp vụ minh họa

Các tình huống dưới đây mô tả quy trình mục tiêu từ yêu cầu hiện hành. Cách vận hành hiện tại tại đơn vị, người duyệt chính thức và thời hạn nghiệp vụ chưa được cung cấp.

### UC-01 — Ghi và tái sử dụng quy trình nhập theo dòng

**Tác nhân:** Người thiết kế và người vận hành. **Đầu vào:** cửa sổ ứng dụng đích đã xác định, dữ liệu mẫu, thông tin dùng đối chiếu bản ghi. **Bắt đầu:** người thiết kế chọn công việc cần lặp. **Kết thúc:** từng dòng có trạng thái và bằng chứng quan sát được từ ứng dụng đích.

1. Người thiết kế ghi một lần nhập mẫu, sửa bước thừa, chọn selector và thay giá trị mẫu bằng tham số.
2. Người thiết kế cấu hình vòng lặp, điều kiện chờ và phép kiểm sau bước lưu. Người vận hành mở lại quy trình, chọn tệp đầu vào và chạy từng bước với một dòng thử.
3. Bộ thực thi kiểm tra cửa sổ và mục tiêu trước khi phát thao tác. Khi ứng dụng phản hồi, bộ thực thi kiểm tra kết quả và ghi trạng thái từng bản ghi.
4. Người vận hành xem số dòng hoàn thành, dòng có lỗi và dòng đang chờ đối chiếu. Khi gặp cửa sổ sai hoặc quá hạn chờ, quy trình báo bước lỗi và thực hiện nhánh xử lý đã cấu hình.

### UC-02 — Đọc hồ sơ PDF/ảnh và nhập vào ứng dụng đích

**Tác nhân:** Người vận hành hoặc người soát dữ liệu được phân công. **Đầu vào:** PDF/ảnh nhiều trang, mẫu trích trường và quy tắc kiểm tra. **Kết thúc:** từng bản ghi có giá trị đã xác nhận hoặc tình trạng chờ xử lý.

1. Phần mềm đọc lớp chữ PDF khi có thể và render các trang scan để OCR local. Kết quả giữ tham chiếu trang và vùng nguồn.
2. Mẫu trích xuất chuyển văn bản thành các trường dữ liệu. Trường thiếu hoặc sai quy tắc được đưa ra cùng vùng nguồn để người vận hành soát.
3. Người vận hành mở vùng nguồn, điền hoặc sửa giá trị. Giá trị đã sửa và qua kiểm tra được chuyển sang quy trình nhập. Bản ghi còn vướng quy tắc giữ trạng thái chờ xem xét.
4. Bộ thực thi nhập dữ liệu vào cửa sổ đích theo UC-01, kiểm tra phản hồi sau lưu và cập nhật trạng thái từng bản ghi.

Ví dụ giả lập, trang 2 của hồ sơ mẫu có mã `HS-001`, còn OCR đọc thành `HS-OO1`. Sau khi người vận hành xác nhận `HS-001` theo ảnh gốc, bước nhập nhận mã đã sửa và nhật ký liên kết tới đúng trang nguồn.

### UC-03 — Tiếp quản, đối chiếu và phục hồi

**Kích hoạt:** Người dùng tạm dừng, mất cửa sổ đích hoặc có gián đoạn quanh bước lưu. **Đảm bảo tối thiểu:** hiển thị bước và bản ghi hiện tại cùng kết quả đã quan sát, giữ phần chưa rõ ở trạng thái cần đối chiếu.

1. Người vận hành tạm dừng và xử lý cửa sổ hoặc dữ liệu bằng tay. Phần mềm chỉ tiếp tục sau khi kiểm tra lại ứng dụng, cửa sổ, dữ liệu và vị trí thực thi.
2. Nếu ứng dụng đích có thể đã nhận bản ghi trong khi nhật ký chưa xác nhận, người vận hành hoặc bộ thực thi đối chiếu theo khóa và tiêu chí đã chốt cho ứng dụng đích.
3. Nếu xác nhận đã lưu, ghi nhận kết quả rồi chuyển sang bản ghi kế tiếp. Nếu xác nhận chưa lưu, áp dụng quy tắc thử lại có giới hạn. Nếu vẫn chưa rõ, giữ bản ghi chờ đối chiếu.
4. Khi hủy hoặc dừng khẩn cấp, hiển thị thao tác đã xác nhận tại đích và phần còn chưa rõ. Thay đổi đã ghi tại ứng dụng đích cần xử lý theo quy trình của ứng dụng đó.

### UC-04 — Thực hiện tác vụ online có kiểm soát

**Tiền điều kiện:** máy được phép kết nối, online đã bật, dịch vụ đã cấu hình và các quyền cần thiết đã được cấp. AI có thể đề xuất kế hoạch và gọi bộ thực thi chung trong phạm vi được phép. Quyền gửi ảnh/tài liệu được kiểm tra riêng trước khi gửi. Khi tắt online, ứng dụng chặn yêu cầu mới, hủy kết nối đang chạy nếu có thể và tạm dừng bước phụ thuộc. Khi mất mạng hoặc chưa rõ kết quả bên dịch vụ, bước giữ trạng thái cần xử lý. Bật lại online chỉ cho phép gửi lại theo quy tắc đã xác nhận.

## 4. Yêu cầu chức năng và tiêu chí kiểm chứng

Mã FR giữ nguyên theo mục I.5 của tài liệu yêu cầu. Các phép thử TC là đề xuất kiểm chứng, trạng thái chung **chưa chạy**.

| Mã | Hành vi cần có | UC / Ca thử và kết quả mong đợi |
| --- | --- | --- |
| FR-01 | Tạo, đặt tên, mô tả, lưu, mở, sửa, sao chép và xóa quy trình. | UC-01 / TC-01. Lưu, mở lại và so sánh bước/tham số. Sửa bản sao độc lập, xóa bản mẫu thử và kiểm danh sách. |
| FR-02 | Ghi thao tác được hỗ trợ thành bước chỉnh sửa được. | UC-01 / TC-02. Ghi một lần mở ô và nhập, kiểm tra thứ tự bước rồi đổi giá trị trước khi phát lại. |
| FR-03 | Thêm, xóa, đổi thứ tự, bật/tắt và nhóm bước, sửa tham số, tạo quy trình con. | UC-01 / TC-03. Sắp xếp lại hai bước, tắt một bước và gọi nhóm đã tách. Nhật ký phản ánh đúng các bước thực hiện. |
| FR-04 | Di chuyển, click trái/phải, click đúp, kéo thả và cuộn. | UC-01 / TC-04. Chạy trên cửa sổ mẫu có tín hiệu quan sát cho từng thao tác, kiểm vị trí hoặc trạng thái sau thao tác. |
| FR-05 | Nhập tiếng Việt, nhấn/thả phím và tổ hợp phím. | UC-01 / TC-05. Nhập `Hồ sơ thử` và phát tổ hợp đã cấu hình. Ô đích giữ đúng dấu, ứng dụng nhận đúng tổ hợp. |
| FR-06 | Mở ứng dụng, tìm/kích hoạt cửa sổ, chờ và kiểm tra ứng dụng đích. | UC-01, UC-03 / TC-06. Mở thêm cửa sổ tương tự và đóng cửa sổ đích. Bước báo lỗi hoặc chờ tới hạn, cửa sổ còn lại không nhận phím. |
| FR-07 | Xác định mục tiêu bằng selector, ảnh, OCR vùng màn hình hoặc tọa độ khi cần. | UC-01 / TC-07. Kiểm từng cách tìm với mục tiêu mẫu, thử mục tiêu biến mất và kiểm kết quả tìm hoặc lỗi có giải thích. |
| FR-08 | Truyền biến và tham số, đọc/ghi Excel, CSV, JSON và tệp văn bản. | UC-01 / TC-08. Đọc, ánh xạ, ghi lại dữ liệu mẫu có tiếng Việt và trường rỗng, so sánh nội dung đầu ra theo định dạng. |
| FR-09 | Điều kiện, vòng lặp, chờ, thời hạn, thử lại có giới hạn và xử lý lỗi. | UC-01 / TC-09. Chạy ba lần cố định và ba dòng khác nhau, tạo lỗi quá hạn và đối chiếu nhánh xử lý cùng số lần thử. |
| FR-10 | Trích lớp chữ và OCR scan/ảnh trên tài liệu nhiều trang. | UC-02 / TC-10. Tắt Internet, xử lý PDF mẫu có trang chữ và trang scan, đối chiếu thứ tự trang và nội dung với bản gốc. |
| FR-11 | Hiện văn bản OCR cùng trang/vùng nguồn và cho phép sửa. | UC-02 / TC-11. Mở vùng chứa mã mẫu, sửa ký tự và kiểm dữ liệu chuyển sang bước sau. |
| FR-12 | Trích trường theo mẫu/quy tắc. | UC-02 / TC-12. Đưa một giá trị hợp lệ và một giá trị sai mẫu. Giá trị lỗi được đưa vào trạng thái chờ xem xét. |
| FR-13 | Chạy từng bước/toàn bộ, tạm dừng, tiếp tục, hủy và dừng khẩn cấp. | UC-01, UC-03 / TC-13. Kiểm từng lệnh với workflow mẫu, quan sát bước kế tiếp, trạng thái cuối và kết quả đã ghi. |
| FR-14 | Hiện bước, tiến độ, dữ liệu, kết quả và lỗi. | UC-01–UC-03 / TC-14. Chạy một lô có bản ghi thành công và bản ghi lỗi, so tiến độ trên UI với trạng thái từng bản ghi. |
| FR-15 | Cho phép tiếp quản và kiểm tra lại trước khi tiếp tục. | UC-03 / TC-15. Đổi cửa sổ và vị trí bản ghi lúc tạm dừng. Ứng dụng phát hiện sai lệch trước lần thao tác tiếp. |
| FR-16 | Lưu kết quả từng bước/bản ghi, phục hồi từ điểm xác nhận. | UC-03 / TC-16. Ngắt sau khi ứng dụng đích nhận dữ liệu nhưng trước khi nhật ký xác nhận. Khi mở lại, bắt buộc đối chiếu trước lần ghi tiếp theo. |
| FR-17 | Xếp hàng, chạy tuần tự và gọi quy trình con. | UC-01 / TC-17. Xếp hai công việc, một công việc gọi quy trình con. Thứ tự chạy và quan hệ cha/con hiện trong kết quả. |
| FR-18 | Xuất/nhập gói có mô tả phụ thuộc và kiểm tra trước khi chạy. | UC-01 / TC-18. Nhập gói mẫu thiếu phụ thuộc rồi nhập lại với đủ phụ thuộc. Bản thiếu bị báo lỗi kiểm tra trước khi phát thao tác. |
| FR-19 | Bật/tắt connector, hiển thị trạng thái được phép. | UC-04 / TC-19. Quan sát connector mẫu khi tắt giữa yêu cầu, mất mạng và bật lại. Không có yêu cầu mới trong chế độ offline hoặc gửi lại ngoài quy tắc. |
| FR-20 | Nhận yêu cầu tự nhiên và đề xuất/thực thi bước qua bộ thực thi chung theo quyền. | UC-04 / TC-20. Quyền thực thi được cấp nhưng quyền gửi tài liệu bị từ chối. Kế hoạch hợp lệ đi qua bộ thực thi chung, tài liệu không được gửi. |

## 5. Quy tắc thực thi

| Mã | Điều kiện và kết quả quan sát | Phép thử |
| --- | --- | --- |
| BR-01 | Dùng dữ liệu/API được cho phép hoặc đối tượng giao diện khi khả dụng. Dùng ảnh, OCR hoặc tọa độ khi phù hợp. | TC-07 |
| BR-02 | Kiểm đúng ứng dụng và cửa sổ trước khi phát thao tác. | TC-06 |
| BR-03 | Chờ theo trạng thái thực tế khi có thể và xử lý khi quá hạn. | TC-06, TC-09 |
| BR-04 | Kiểm phản hồi đích sau bước ghi quan trọng trước khi ghi nhận thành công. | TC-14, TC-16 |
| BR-05 | Thử lại trong giới hạn cấu hình, sau đó chuyển nhánh lỗi. | TC-09 |
| BR-06 | Đối chiếu kết quả chưa rõ trước khi ghi lại. | TC-16 |
| BR-07 | Chuyển trường OCR/trích xuất sai quy tắc cho người dùng xem xét. | TC-11, TC-12 |
| BR-08 | Sau tiếp quản, kiểm lại cửa sổ, dữ liệu và vị trí thực thi. | TC-15 |
| BR-09 | Khi dừng, hiển thị các thay đổi đã xác nhận ở đích và phần chưa rõ. | TC-13, TC-16 |

## 6. Yêu cầu phi chức năng

| Mã | Yêu cầu | Ca kiểm chứng dự kiến, chưa chạy |
| --- | --- | --- |
| NFR-01 | Cài và chạy chức năng cốt lõi offline bằng bộ cài đủ phụ thuộc, không cần tài khoản cloud. | TC-21. Ngắt Internet trước cài, khởi động và chạy workflow mẫu. |
| NFR-02 | Kiểm soát truy cập tệp, connector, thông tin xác thực. Nhật ký không chứa bí mật. | TC-22. Dùng tệp bị từ chối và bí mật giả, kiểm chặn truy cập và dò bí mật trong nhật ký. |
| NFR-03 | Có quy tắc lưu, xóa và thời hạn giữ ảnh màn hình, dữ liệu OCR, lịch sử. | TC-23. Áp chính sách thử đã chốt, kiểm kết quả xóa hoặc hết hạn với từng loại dữ liệu. |
| NFR-04 | Báo lỗi cụ thể, lưu trạng thái và phục hồi có kiểm soát. | TC-16. Kiểm trạng thái bản ghi và bằng chứng đối chiếu sau gián đoạn. |
| NFR-05 | Cho phép tạo quy trình cơ bản bằng ghi và chỉnh sửa trực quan. | TC-02, TC-03. Người dùng đại diện hoàn tất công việc mẫu và mở lại quy trình. |
| NFR-06 | Giao diện phản hồi khi xử lý, OCR theo trang/lô có giới hạn tài nguyên. | TC-24. Đo RAM đỉnh, trang/phút, độ trễ phản hồi và thời gian dừng trên máy cùng bộ mẫu đã chọn. |
| NFR-07 | Kiểm trên Windows, ứng dụng, DPI và số màn hình công bố. | TC-25. Chạy lại workflow mẫu trong ma trận hỗ trợ, kiểm focus, vùng phủ và vị trí thao tác. |
| NFR-08 | Tách recorder, workflow, OCR, connector và AI để bảo trì. | TC-26. Rà soát giao diện mô-đun và kiểm thay OCR/connector mẫu qua hợp đồng đã thiết kế. |
| NFR-09 | Có phiên bản, danh sách phụ thuộc, hướng dẫn cài và phương án cập nhật offline. | TC-27. Đối chiếu manifest, cài mới và cập nhật offline, mở lại workflow mẫu đã lưu trước cập nhật. |
| NFR-10 | Nhật ký cho biết quy trình, thời điểm, kết quả, chế độ online. | TC-28. Đối chiếu lịch sử của phiên offline, online và phiên mất kết nối với diễn biến thử. |
| NFR-11 | Ghi nguồn gốc, phiên bản và giấy phép thành phần nguồn mở. | TC-29. So tập thành phần đóng gói với danh mục phụ thuộc và thông tin giấy phép. |

Ngưỡng RAM, tốc độ OCR, độ chính xác, thời gian dừng và quy mô lô sẽ dựa trên kết quả đo trên máy đích. Đề xuất đo tỷ lệ trường OCR trùng bản đối chiếu trước khi sửa, thời gian xử lý lô tính từ lúc nạp tới khi hoàn tất đối chiếu, và số bản ghi trùng sau các lần thử phục hồi. Bộ mẫu, cách tính và ngưỡng đạt cần được thống nhất trước nghiệm thu.

## 7. Hướng công nghệ

Sản phẩm là ứng dụng desktop Windows riêng theo hướng tùy biến OpenRPA. Pulover’s Macro Creator là tham chiếu cách ghi và chỉnh sửa macro. Việc bổ sung AutoHotkey phụ thuộc nhu cầu đã kiểm chứng.

| Thành phần | Định hướng và điều kiện kiểm chứng |
| --- | --- |
| Giao diện | C#, WPF/XAML theo MVVM. Thử bảng điều khiển, lớp tô sáng, focus, nhiều màn hình và DPI trên môi trường đích. |
| Thực thi | Kiểm chứng ghi, selector và phát lại trên OpenRPA. Ưu tiên commit đã chọn và runtime tương ứng. Tài liệu yêu cầu ghi nhận `net462` ở mã nguồn đã tham khảo. Đánh giá .NET Framework 4.8 hoặc tách tiến trình nếu có căn cứ tương thích. |
| PDF, OCR, Excel | PdfPig đọc lớp chữ, PDFium render, Tesseract dùng mô hình Việt/Anh, ClosedXML xử lý `.xlsx`. Wrapper, phiên bản và ma trận định dạng cần kiểm thử. |
| Lưu trữ | Giữ định dạng workflow OpenRPA cho bản đầu. Đề xuất SQLite cho lịch sử và tiến độ, JSON cho tham số và trao đổi, tài liệu/ảnh là tệp có tham chiếu. |
| Online và đóng gói | AI/connector là mô-đun qua HTTPS theo chính sách đã cấu hình. Bộ cài offline mang theo runtime, phụ thuộc và mô hình OCR. Inno Setup là phương án đề xuất sau thử nghiệm. |

Các lựa chọn thư viện, runtime cuối cùng và hợp đồng mô-đun sẽ được khóa sau kiểm chứng. Tài liệu hiện hành chưa ghi nhận kết quả build, phép đo OCR hoặc nghiệm thu.

## 8. Quyết định mở

| Mã | Nội dung cần xác nhận | Ảnh hưởng | Vai trò xác nhận dự kiến |
| --- | --- | --- | --- |
| DEC-01 | Tên chính thức và tên viết tắt. | Tên trên giao diện và bộ cài. | Chủ dự án |
| DEC-02 | Windows, cấu hình, quyền cài đặt, DPI và màn hình hỗ trợ. | Thử tương thích, chọn runtime và bộ cài. | Chủ dự án và quản trị máy |
| DEC-03 | Ứng dụng đích ưu tiên và hai hoặc ba quy trình thực tế. | Chọn selector, khóa đối chiếu và kịch bản phục hồi. | Chủ dự án và người vận hành |
| DEC-04 | Bộ PDF/ảnh, nhóm trường, mẫu hợp lệ và bản đối chiếu OCR. | Quy tắc trích trường, kiểm dữ liệu và đo độ chính xác. | Đại diện nghiệp vụ |
| DEC-05 | Lập lịch, chạy vắng người và điều kiện khi khóa máy. | Phạm vi phát hành và thiết kế điều khiển desktop. | Chủ dự án và quản trị máy |
| DEC-06 | Connector, nhà cung cấp AI, quyền thực thi/gửi dữ liệu và phạm vi kiểm soát plugin, script, trình duyệt, tiến trình con. | Chặn yêu cầu, hủy giữa chừng, kiểm tra gửi lại và quy tắc đối chiếu kết quả. | Chủ dự án và đầu mối quản trị dữ liệu |
| DEC-07 | Phân quyền, lưu/xóa lịch sử, ảnh/OCR và cơ chế xử lý dữ liệu. | Cấu hình, nhật ký, kiểm toán và mức truy cập. | Chủ dự án và đầu mối quản trị dữ liệu |
| DEC-08 | Ngưỡng tài nguyên, tốc độ, OCR, thời gian dừng và quy mô lô. | Tiêu chí nghiệm thu định lượng sau đo thử. | Chủ dự án và nhóm kỹ thuật |
| DEC-09 | Giai đoạn đưa hàng đợi và gói xuất/nhập vào phát hành. | Xác lập thứ tự phát triển cho FR-17 và FR-18. | Chủ dự án |

## 9. Căn cứ đối chiếu

| Nguồn | Nội dung sử dụng | Khoảng trống ảnh hưởng báo cáo |
| --- | --- | --- |
| [Yêu cầu phần mềm](<../Yeu cau phan mem.md>) | Mục I.1–I.12 cho mục tiêu, yêu cầu và tiêu chí nền tảng. Mục II cho đề xuất công nghệ. | Chưa có dữ liệu kiểm chứng, ứng dụng đích cụ thể và ngưỡng định lượng. |
| [Ngữ cảnh dự án](../PROJECT_CONTEXT.md) | Phạm vi phát hành, quyết định thiết kế và trạng thái kiểm chứng. | Chưa khóa commit, runtime và phụ thuộc. |
| [Phối hợp các vai trò](../MULTI_AGENT.md) và [Vai trò nghiệp vụ](../agents/business.md) | Cách truy vết yêu cầu, ngoại lệ, đối chiếu bản ghi và bàn giao. | Tài liệu mô tả vai trò phát triển. Phân quyền và người duyệt trong sản phẩm cần xác nhận theo nghiệp vụ. |
