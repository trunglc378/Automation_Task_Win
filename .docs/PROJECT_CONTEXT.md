# Phần mềm tự động hóa công việc trên Windows

Cập nhật ngày 10/12/2026. Tên làm việc là *Trợ lý tự động hóa máy tính*. Tên chính thức và tên viết tắt còn mở.

## Mục tiêu và trạng thái

Người dùng ghi thao tác, sửa thành các bước, lưu rồi chạy lại với dữ liệu khác. Ví dụ, với một thư mục hồ sơ scan, người dùng có thể đọc từng trang, đối chiếu trường OCR với ảnh gốc, sửa giá trị rồi cho quy trình nhập vào cửa sổ đích. Khi bị gián đoạn, người dùng cần biết hồ sơ nào đã ghi thành công để tiếp tục đúng chỗ.

Dự án đang ở bước xác định yêu cầu và chuẩn bị kiểm chứng kỹ thuật. Nguồn hiện hành là [Yêu cầu phần mềm](<Yeu cau phan mem.md>). Các tiêu chí ở mục I.11 là đầu ra cần chứng minh. Bộ tài liệu này chưa ghi nhận lần build OpenRPA, phép đo OCR hay kết quả nghiệm thu nào.

## Quyết định và giới hạn thiết kế

| Nội dung | Căn cứ làm việc |
| --- | --- |
| Nền tảng | Ứng dụng desktop Windows riêng, phát triển theo hướng tùy biến OpenRPA. Pulover là tham chiếu trải nghiệm ghi và sửa macro. Chỉ bổ sung AutoHotkey khi có nhu cầu đã kiểm chứng. |
| Offline | Bộ cài phải đủ phụ thuộc và mô hình OCR. Giao diện kiểu Computer Use cho phép quan sát, tạm dừng và tiếp quản. Khi offline, bộ thực thi chạy các bước đã thiết lập. |
| Online | Chỉ dùng dịch vụ đã cấu hình trên máy được phép. Công tắc thuộc ứng dụng. Quyền AI thực thi và quyền gửi tài liệu hoặc ảnh màn hình phải xét riêng. AI gọi bộ thực thi chung. |
| Giao diện | Đề xuất WPF/XAML theo MVVM và giao diện tiếng Việt. Bảng điều khiển cần thu gọn hoặc di chuyển để giữ đúng mục tiêu, focus và tọa độ thao tác. |
| Ngôn ngữ và runtime | Định hướng C#. Build đúng commit và target framework của OpenRPA trước. Nguồn ghi nhận net462 ở bản đã tham khảo. Đánh giá .NET Framework 4.8 hoặc tách tiến trình khi có bằng chứng về tương thích. |
| Quy trình và dữ liệu | Giữ định dạng workflow của OpenRPA ở bản đầu. Đề xuất SQLite cho lịch sử, tiến độ và cấu hình, JSON cho tham số và trao đổi mô-đun. Tài liệu và ảnh lưu thành tệp có tham chiếu. |
| Phụ thuộc đề xuất | PdfPig đọc lớp chữ, PDFium render trang scan, Tesseract với mô hình Việt/Anh thực hiện OCR, ClosedXML xử lý .xlsx. Chọn wrapper, phiên bản và phương án đóng gói Inno Setup sau thử nghiệm trên máy đích. |

## Phạm vi và thứ tự phát triển

| Giai đoạn theo mục I.10 | Đầu ra cần kiểm chứng |
| --- | --- |
| Kiểm chứng kỹ thuật | Ghi lại commit, runtime và phụ thuộc. Build, chạy độc lập, ghi và phát lại thao tác trên ứng dụng mẫu, thử tùy biến giao diện và OCR mẫu. |
| Bản offline đầu tiên | Tạo, ghi, sửa, lưu và mở lại workflow. Chạy từng bước hoặc cả quy trình, lặp theo dòng dữ liệu, theo dõi tiến độ và tiếp quản khi sai cửa sổ. |
| Mở rộng tài liệu | Đọc lớp chữ hoặc OCR theo trang, xem lại vùng nguồn, sửa trường rồi xử lý hàng loạt. Đối chiếu kết quả từng bản ghi trước khi ghi lại. |
| Mở rộng online | Kiểm tra quyền connector, quyền gửi dữ liệu và quyền AI. Thử tắt online giữa tác vụ, mất mạng và bật lại khi yêu cầu trước chưa rõ kết quả. |

Khi giao việc, dùng **FR-01–FR-03** cho quản lý, ghi và thiết kế workflow, **FR-04–FR-07** cho thao tác và nhận diện mục tiêu, **FR-08–FR-09** cho dữ liệu và luồng, **FR-10–FR-12** cho PDF/OCR và trích trường, **FR-13–FR-16** cho thực thi và phục hồi, **FR-17–FR-18** cho hàng đợi và gói chia sẻ, **FR-19–FR-20** cho online và AI. Lập lịch, kích hoạt theo tệp mới và danh sách connector bổ sung là các hướng mở rộng.

## Quy tắc cần giữ khi sửa thiết kế hoặc mã

- **BR-01–BR-05.** Ưu tiên dữ liệu hoặc đối tượng giao diện. Trước khi phát chuột/phím, xác định ứng dụng và cửa sổ. Chờ trạng thái với thời hạn, giới hạn số lần thử và xác minh kết quả bước ghi.
- **BR-06–BR-09.** Nếu ứng dụng đích có thể đã nhận dữ liệu, đối chiếu bản ghi trước khi chạy lại. Trường OCR sai quy tắc cần người dùng xem xét. Sau tiếp quản, kiểm lại cửa sổ, dữ liệu và bước hiện hành. Khi dừng, hiển thị phần thay đổi đã thực hiện ở ứng dụng đích.
- **Mục I.8.** Khi offline, các thành phần thuộc phạm vi kiểm soát không khởi tạo yêu cầu Internet. Tắt online phải chặn yêu cầu mới, hủy kết nối nếu có thể và tạm dừng bước phụ thuộc. Khi bật lại, chỉ gửi lại dữ liệu theo quy tắc cho phép. Phạm vi kiểm soát plugin, script và tiến trình con còn cần xác định.
- **NFR-01–NFR-11.** Kiểm tra cài đặt offline, quyền và bí mật trong log, thời hạn lưu ảnh/OCR, phục hồi, khả năng sử dụng, độ phản hồi UI, DPI và nhiều màn hình, tách mô-đun, cập nhật offline, kiểm toán và nguồn gốc phụ thuộc. Đề xuất mỗi desktop chỉ có một tác vụ phát chuột/phím tại một thời điểm.

## Điểm cần chốt trước SRS

Theo mục I.12, cần xác định Windows, cấu hình và quyền cài đặt, ứng dụng đích, hai hoặc ba quy trình thực tế, bộ PDF/ảnh cùng trường cần trích. Cần làm rõ nhu cầu lập lịch, chạy khi khóa máy hoặc vắng người, chính sách phân quyền, lưu nhật ký, nhà cung cấp AI và loại dữ liệu được phép gửi. Chốt ngưỡng RAM, tốc độ, độ chính xác OCR, thời gian dừng và quy mô sau khi đo trên máy và bộ mẫu đã chọn.

## Đọc tiếp

- [Yêu cầu phần mềm](<Yeu cau phan mem.md>) — mục I.5–I.11 cho chức năng, quy tắc và nghiệm thu, mục II cho phương án công nghệ.
- [Phối hợp các vai trò](MULTI_AGENT.md) — cách giao việc và kiểm tra bàn giao.
