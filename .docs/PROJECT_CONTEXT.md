# SATW · Ngữ cảnh dự án

**Phiên bản 2.0 · 15/12/2026**

Đọc [yêu cầu hợp nhất](Yeu%20cau%20phan%20mem.md) và [Báo cáo 1](Bao%20cao%201/Report1_Gioi_thieu.md) trước khi thay đổi phạm vi. Khi có xung đột với tài liệu v1, dùng quyết định v2.0. [Quy tắc phối hợp](MULTI_AGENT.md) áp dụng cho người và agent phát triển. Các vai trò dự án không tạo ra tài khoản trong sản phẩm.

## Phạm vi & Định hướng 2.1 (Cập nhật 16/12/2026)

| Quyết định | Hệ quả triển khai |
|---|---|
| Một ứng dụng SATW (lõi Quan sát → AI → Thực thi) | Tiếp tục dự án Automation_Task_Win với lõi chính chuyển sang vòng lặp **Quan sát (Clipboard / Chụp màn hình / Đọc DOM) → AI xử lý (Text + Ảnh → JSON) → Tự điền / Thực thi (Chrome Extension + UIA)**. Macro tọa độ (SCR-02) giữ lại ở vai trò công cụ phụ trợ cho tác vụ lặp cố định. |
| Một máy, một người tại một thời điểm | Cài độc lập trên từng máy. Dùng hồ sơ Windows hiện hành, không cần tài khoản SATW, máy chủ hay quản trị tập trung. |
| Ngoại tuyến là mặc định | Ghi, sửa, chạy quy trình, OCR, kho kiến thức và báo cáo cá nhân hoạt động khi ngắt Internet. Tác vụ dùng website nội bộ cần mạng nội bộ tương ứng. |
| Không chạy trợ lý AI trên máy | Không cài Ollama, LLM, VLM hoặc mô hình tạo vector cục bộ. Giữ Tesseract và dữ liệu nhận dạng chữ Việt, Anh để đọc ảnh scan bằng CPU. |
| AI trực tuyến đa phương thức linh hoạt | Ưu tiên **API trực tiếp** (Gemini API + chuẩn OpenAI-compatible tự nhập Base URL, API Key, Model; hỗ trợ gửi chữ + ảnh và trả JSON cấu trúc), kèm tùy chọn **Web AI** dự phòng. Người dùng quyết định nhà cung cấp và nội dung được gửi. |
| Cơ chế thực thi 2 tầng | Tầng 1 (Web Chrome/Edge): **Chrome Extension cục bộ (Manifest V3)** nối `localhost` với SATW để đọc câu hỏi và điền đáp án chính xác theo DOM ngay trên trình duyệt đang đăng nhập sẵn. Tầng 2 (App Desktop): **Windows UI Automation** + phím/chuột. |
| Quyền kiểm soát & 3 chế độ | Tách quyền gửi văn bản/ảnh, quyền thực thi và quyền nộp bài cuối. Giữ đủ 3 chế độ **Suggest** (chỉ gợi ý), **Manual** (tự điền rồi dừng chờ kiểm tra & tự nộp) và **Auto** (chỉ tự nộp trên nền tảng cho phép khi mọi câu rõ ràng không xung đột và tự dừng khi gặp ngoại lệ). |

Ngoài phạm vi phiên bản này gồm ứng dụng di động, điều hành nhiều máy, phân quyền theo tổ chức, luân chuyển hồ sơ giữa hai máy qua USB, trình ký, giao nhận văn bản theo cấp và dịch vụ AI cục bộ. Xuất quy trình và sao lưu tệp cá nhân vẫn được hỗ trợ.

## Các ranh giới cần giữ

- M03 cấp quyền điều khiển desktop duy nhất. Trước thao tác phải kiểm cửa sổ, focus và khóa bản ghi. Khi dừng khẩn, chặn bước mới và nhả phím, nút chuột do ứng dụng giữ.
- Lưu điểm kiểm soát trước ghi. Nếu thiếu bằng chứng đích, chuyển sang đối chiếu. Không tự chạy lại sau gián đoạn, đổi dịch vụ hay bật mạng.
- Chỉ dùng dữ liệu thử đã loại thông tin nhạy cảm. Không commit khóa, ảnh màn hình, kho cá nhân hoặc dữ liệu OCR thực.
- Dùng C#, WPF/XAML, MVVM và SQLite làm hướng thiết kế. P0 cần kiểm chứng bản OpenRPA, runtime, thư viện và giấy phép. Không coi bản thử TXT là bằng chứng cho OCR hoặc tự động hóa desktop.
- Không gắn lại phân quyền tổ chức, chuyển USB hai máy hay AI Local vào các mẫu tài liệu. Online mặc định tắt, ngân sách API mặc định bằng 0.

## Lộ trình

| Giai đoạn | Sản phẩm cần có | Điều kiện chuyển giai đoạn |
|---|---|---|
| P0 | Kiểm chứng OpenRPA độc lập, phiên bản .NET, OCR và ứng dụng đích | Ghi lại bản nguồn, cấu hình máy, kết quả build, chạy thử và số đo. Nếu không tương thích, thử tách tiến trình hoặc thay bộ kết nối. |
| P1 | Lõi ngoại tuyến, bảng điều khiển, ghi và phát lại | Nhập đúng dữ liệu mẫu, dừng an toàn và phục hồi không trùng. |
| P2 | Tài liệu, kho kiến thức, báo cáo và lịch | Hoàn tất UC-02, UC-05, UC-06, UC-08 không cần AI. |
| P3 | AI Online và trợ lý học tập | Kiểm tra giới hạn dữ liệu, chi phí và chuyển sang thao tác thủ công. |
| P4 | Đóng gói và nghiệm thu | Cài thử trên máy sạch, khôi phục bản sao, kiểm tra phụ thuộc, tài liệu vận hành và các ca nghiệm thu. |

## Bàn giao

Đọc [kế hoạch](Bao%20cao%202/Report2_Project_Management_Plan_VIE.md), [SRS](Bao%20cao%203/Report3_SRS_VIE.md), [SDS](Bao%20cao%204/Report4_SDS_VIE.md) và [kiểm thử](Bao%20cao%205/Report5.0_Test_Documentation.md). Ghi thay đổi vào work_log.md cùng mã yêu cầu, tệp sửa, lệnh kiểm tra, kết quả và phần chưa kiểm chứng. Mọi thay đổi phải truy được tới tiêu chí và bằng chứng. Không gán Pass từ thiết kế.
