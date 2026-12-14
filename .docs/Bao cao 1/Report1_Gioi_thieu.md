# SATW · Trợ lý tự động hóa máy tính

BÁO CÁO 1  /  GIỚI THIỆU DỰ ÁN  
Phần mềm tự động hóa công việc trên Windows · Software for Automating Tasks on Windows  
Phiên bản 2.0 · 15/12/2026 · Phạm vi đã thống nhất

## 1. Mục đích sản phẩm

SATW giúp một người dùng Windows biến thao tác lặp lại thành quy trình có thể sửa, chạy lại với dữ liệu mới và tiếp tục sau gián đoạn. Người dùng có thể theo dõi từng bước, tạm dừng để xử lý ngoại lệ và tiếp quản bất cứ lúc nào.

Ví dụ, người dùng chọn một thư mục hóa đơn, chỉ ra các trường cần lấy, xác nhận những giá trị khó đọc rồi cho SATW nhập từng dòng vào Excel. Lần sau, người dùng chỉ cần đổi thư mục nguồn và kiểm tra mẫu. Nếu ứng dụng đích mất phản hồi sau khi lưu dòng thứ 12, SATW đánh dấu dòng đó cần đối chiếu trước khi tiếp tục.

## 2. Phạm vi đã chốt

| Quyết định | Hệ quả triển khai |
|---|---|
| Một ứng dụng SATW | Tiếp tục dự án Automation_Task_Win. SACD kết thúc với tư cách dự án nghiệp vụ riêng. |
| Một máy, một người tại một thời điểm | Cài độc lập trên từng máy. Dùng hồ sơ Windows hiện hành, không cần tài khoản SATW, máy chủ hay quản trị tập trung. |
| Ngoại tuyến là mặc định | Ghi, sửa, chạy quy trình, OCR, kho kiến thức và báo cáo cá nhân hoạt động khi ngắt Internet. Tác vụ dùng website nội bộ cần mạng nội bộ tương ứng. |
| Không chạy trợ lý AI trên máy | Không cài Ollama, LLM, VLM hoặc mô hình tạo vector cục bộ. Giữ Tesseract và dữ liệu nhận dạng chữ Việt, Anh để đọc ảnh scan bằng CPU. |
| AI trực tuyến tùy chọn | Người dùng quyết định nhà cung cấp và nội dung được gửi. Chỉ máy được phép mới bật Online. Không yêu cầu gói AI trả phí. |
| Tái sử dụng nghiệp vụ | Số văn bản, ngày ký, số hóa đơn hay mã hồ sơ đều là trường do người dùng định nghĩa trong mẫu. |
| Quyền kiểm soát | Tách quyền gửi dữ liệu, quyền thực thi và quyền gửi kết quả cuối. Thay đổi trên ứng dụng đích phải được kiểm chứng. |

Ngoài phạm vi phiên bản này gồm ứng dụng di động, điều hành nhiều máy, phân quyền theo tổ chức, luân chuyển hồ sơ giữa hai máy qua USB, trình ký, giao nhận văn bản theo cấp và dịch vụ AI cục bộ. Xuất quy trình và sao lưu tệp cá nhân vẫn được hỗ trợ.

## 3. Người dùng và cách bắt đầu

Người vận hành cũng có thể tự thiết kế quy trình. Bốn cách bắt đầu cùng tạo ra một danh sách bước để bộ thực thi chung kiểm tra.

| Phương thức | Cách làm | Kết quả |
|---|---|---|
| Ghi thao tác | Chọn cửa sổ, làm mẫu, kết thúc ghi và thay dữ liệu cố định bằng biến | Macro chỉnh sửa được |
| Thiết kế | Kéo thả bước, thêm điều kiện, vòng lặp và xử lý lỗi | Quy trình có tham số |
| Dùng mẫu | Chọn mẫu, ánh xạ dữ liệu và chạy thử một bản ghi | Quy trình cá nhân |
| Nhờ AI | Trên máy được phép, mô tả yêu cầu và xem lại kế hoạch | Các bước đã kiểm tra quyền |

## 4. Tình huống sử dụng chính

| Mã | Tình huống | Kết quả cần đạt |
|---|---|---|
| UC-01 | Ghi thao tác nhập một dòng, thay giá trị bằng cột Excel rồi chạy theo lô | Mỗi dòng có trạng thái riêng và khóa đối chiếu. |
| UC-02 | Đọc PDF có lớp chữ, PDF scan và ảnh | Người dùng xem được trường trích, trang gốc và giá trị đã sửa. |
| UC-03 | Tiếp quản khi cửa sổ thay đổi hoặc mất phản hồi | Xác minh đúng đích và bản ghi trước khi tiếp tục. |
| UC-04 | Yêu cầu AI lập kế hoạch | Chỉ thao tác được cấp quyền mới được chuyển sang bộ thực thi. |
| UC-05 | Xử lý văn bản cá nhân | Trích số, ngày, trích yếu và hạn. Người dùng xác nhận rồi xuất sổ, in hoặc tạo nhắc việc. |
| UC-06 | Chuẩn bị báo cáo | Lọc trùng, kiểm tra kỳ, đơn vị và nguồn, điền mẫu rồi xuất bản nháp để kiểm tra. |
| UC-07 | Luyện tập | Nhận câu hỏi được phép sử dụng, đối chiếu đáp án, dừng nếu không xác định được. |
| UC-08 | Lập lịch | Khi đến giờ, chỉ chạy tác vụ có đủ điều kiện. Việc cần giao diện chờ nếu máy khóa. |

## 5. Trải nghiệm sử dụng

Tám mục điều hướng gồm Trang chủ, Ghi thao tác, Quy trình, Computer Use, Dữ liệu và tài liệu, Kho kiến thức, Công việc, Cài đặt. Trợ lý học tập nằm trong Kho kiến thức. Báo cáo gắn với dữ liệu hoặc lần chạy tương ứng.

Bảng điều khiển nổi hiển thị tên quy trình, cửa sổ đích, bước hiện tại, tiến độ, chế độ mạng và lỗi. Người dùng có thể di chuyển, thu gọn, chạy từng bước, tạm dừng, tiếp tục, tiếp quản và dừng khẩn cấp. Trước khi chạy lại, SATW hiển thị phần đã hoàn thành, phần chưa xác định và phần chưa chạy.

## 6. Phương án kỹ thuật và lộ trình

Định hướng C#, WPF/XAML, MVVM và SQLite. Tổ chức thành các mô-đun trong một ứng dụng Windows. Dùng giao diện kết nối riêng cho OpenRPA, trình duyệt, OCR và từng nhà cung cấp AI. Chỉ đưa phụ thuộc vào bộ cài sau khi kiểm chứng tương thích và giấy phép.

| Mốc | Nội dung | Điều kiện chuyển mốc |
|---|---|---|
| P0 | Kiểm chứng OpenRPA độc lập, phiên bản .NET, OCR và ứng dụng đích | Ghi lại bản nguồn, cấu hình máy, kết quả build, chạy thử và số đo. Nếu không tương thích, thử tách tiến trình hoặc thay bộ kết nối. |
| P1 | Lõi ngoại tuyến, bảng điều khiển, ghi và phát lại | Nhập đúng dữ liệu mẫu, dừng an toàn và phục hồi không trùng. |
| P2 | Tài liệu, kho kiến thức, báo cáo và lịch | Hoàn tất UC-02, UC-05, UC-06, UC-08 không cần AI. |
| P3 | AI Online và trợ lý học tập | Kiểm tra giới hạn dữ liệu, chi phí và chuyển sang thao tác thủ công. |
| P4 | Đóng gói và nghiệm thu | Cài thử trên máy sạch, khôi phục bản sao, kiểm tra phụ thuộc, tài liệu vận hành và các ca nghiệm thu. |

## 7. Căn cứ và trạng thái

Nguồn đối chiếu gồm Yeu cau phan mem.md, Report1_Gioi_thieu.md, SACD_Report1_Gioi_thieu_du_an_v1.0(1).md và SACD_Phieu_dang_ky_de_tai_v1.0(1).md. Quyết định mới nhất về một máy, một người dùng và loại bỏ AI Local thay thế nội dung cũ có xung đột. Số phiên bản 2.0 dùng để phân biệt với tài liệu trước tích hợp.

Đây là phạm vi sản phẩm đã thống nhất. Các mốc trên là kế hoạch phát triển. Danh mục yêu cầu, quy tắc và tiêu chí kiểm tra nằm trong SATW_Yeu_cau_v2.0.md.
