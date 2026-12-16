# Prompt tiếp tục SATW khi hạn mức được cấp lại

Tiếp tục trực tiếp tại E:\Project\Automation_Task_Win. Trả lời tiếng Việt, tiết kiệm token. Đọc phần liên quan trong .docs/PROJECT_CONTEXT.md, .docs/MULTI_AGENT.md, .docs/MASTER_PROMPT.md, cuối work_log.md và .docs/REPLAY_GUIDE.md. Kiểm tra git status, cả tệp mới chưa theo dõi. Giữ thay đổi hiện có, không reset hay ghi đè quy trình của người dùng. Chỉ đọc phần mã cần thiết. Tiếp tục thực hiện và kiểm thử từ trạng thái thật, không viết lại từ đầu.

Mục tiêu SCR-02 là ghi linh hoạt trên toàn màn hình kể từ khi bấm ghi, qua nhiều ứng dụng và tab Chrome, có xác nhận cho cửa sổ mới. Giữ chế độ một và nhiều cửa sổ, chỉ báo ghi rõ ràng, phím dừng khẩn, loại trừ trường nhạy cảm, không thu clipboard, không tự cấp quyền cho ứng dụng ngoài phạm vi. Hiện con trỏ đen viền trắng và tọa độ X/Y khi ghi và phát, không chiếm tiêu điểm hay cản chuột. Phân biệt lớp hiển thị với chuột độc lập, phân biệt ghi thao tác với quay video. Người dùng đã chốt chỉ ghi các bước, không quay video.

Kiểm tra các phần chưa hoàn thiện, nhất là chuyển cửa sổ, nhận diện đúng tab, thử lại và tạm dừng ở bước 58/66 Chrome sau nhấp liên kết bước 57. Giữ CRUD bước, chạy từ bước chọn, số lượt và kiểm tra an toàn. Không tự phát quy trình thật của người dùng. Thử bằng dữ liệu mẫu Chrome → Word → Excel → Chrome, DPI và nhiều màn hình, cửa sổ bị từ chối, dừng khẩn. Dự án WPF .NET Framework C# 5, chạy .\build.ps1 -Test hoặc dùng -OutputDir được hỗ trợ nếu DLL bị khóa. Cập nhật work_log.md, hướng dẫn, nêu đúng bản EXE, kết quả kiểm thử và giới hạn thực tế. Không tự push nếu chưa có yêu cầu.

Mốc mới nhất 16/12/2026. Đã biên dịch bin/Flexible/Automation.exe với 200 kiểm tra đạt. Đọc src/Bootstrap/FlexibleCapture.cs và cuối work_log.md trước tiên. Ưu tiên kiểm tra thực tế bằng dữ liệu mẫu, đặc biệt xác nhận cửa sổ mới, tọa độ khi đổi màn hình, thao tác khi chuyển tab và bước 58. Đừng tự ghi hoặc phát trên tài liệu thật. Các bản bin, Replay và Recovery cũ hơn.

Cập nhật mới hơn mốc Flexible. Dùng bin/Tabs/Automation.exe, 206 kiểm tra. Đọc src/Bootstrap/TabPlan.cs và cuối work_log.md. Kiểm thử tiếp các thao tác mở, chuyển và đóng tab trên dữ liệu mẫu.

Bản mới hơn Tabs là bin/Desktop/Automation.exe (212 kiểm tra). Xem cuối work_log.md về bước 34–35 và thử tình huống SATW che màn hình nền trên dữ liệu mô phỏng.

Bản mới nhất bin/Desktop2/Automation.exe. Xem cuối nhật ký. Đã kiểm tra nhận diện đích màn hình nền, chưa phát bản ghi thật.

Bản Desktop 2.1 mở bằng Chay-SATW.cmd, 217 kiểm tra. Trước khi thử bước 34, chọn Kiểm tra điểm. Kiểm tra dòng lý do còn lưu sau khi dừng.
