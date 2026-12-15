# SATW · Nhật ký triển khai

## 15/12/2026 · Bản thử kiểm tra văn bản trên Windows x64

**Mốc đối chiếu** — tài liệu v2.0 tại b147aeab. Mục tiêu đợt này là xử lý TXT cục bộ và bảo toàn trạng thái khi gián đoạn. Không phát hành bộ cài.

| Yêu cầu liên quan | Thay đổi | Cách xác minh |
|---|---|---|
| FR-08, FR-14, NFR-13 | WPF chọn nhiều TXT UTF-8, điều kiện tìm kiếm .satw, tệp kết quả riêng và tiến độ | Nhập chuỗi có dấu, thử dữ liệu sai UTF-8 và va chạm tên |
| BR-04, BR-06, FR-13–16 | SQLite v1 lưu dấu trước ghi, kết quả và sự kiện. Chặn tiếp tục khi chờ đối chiếu hoặc đã dừng | Mở lại kho, kiểm trạng thái và số lần adapter được gọi khi mất phản hồi |
| BR-11 | Rà soát phát hiện nguy cơ đưa bước ghi trung gian về PENDING. Chặn định nghĩa có tác động ngoài trước bước cuối và kiểm lại ở API riêng | Bốn phép thử chặn tác động giữa chuỗi, kiểm điểm lưu còn nguyên |
| FR-10–12 | Kiểm hợp đồng xử lý trang và soát trường qua cổng mô phỏng | Chỉ trang thiếu chữ đi qua bộ OCR giả. Trường chưa soát không được dùng |
| FR-19, FR-27 | Chính sách offline mặc định, quyền riêng và vô hiệu quyền cũ | Dùng delegate đếm lần gọi, không truy cập dịch vụ thật |
| NFR-02 | Kiểm đường dẫn cục bộ, tạo tệp tạm riêng rồi chuyển tên, giới hạn tệp cấu hình | Từ chối đường dẫn tương đối, UNC và ADS. Kiểm tra trước thao tác không loại bỏ hoàn toàn việc đổi đường dẫn đồng thời |

### Tái kiểm

Từ gốc dự án, dùng PowerShell 7 để chạy `.\build.ps1 -Test` trên Windows x64 có .NET Framework 4.8 và winsqlite3.dll. Mở `bin\Automation.exe` để thử thủ công theo mục 3.12 của SRS. Không dùng dữ liệu thật.

Windows PowerShell báo AuthorizationManager check failed khi gọi script. Không thay đổi chính sách máy. Trên PowerShell 7.6.9, build thành công, 24 phép kiểm tự động đạt. WPF chỉ kiểm nạp tài nguyên và tìm điều khiển. Hai phép ngắt dùng đích giả sau khi nhận tác động, trước khi xác nhận. Kết quả không thay đổi 88 ca NotRun trong Báo cáo 5. Không suy ra đã nghiệm thu OCR thật, OpenRPA, thao tác desktop, lịch, AI, phục hồi sau thoát hoặc sao lưu.

### Lược đồ và bàn giao

Lược đồ mới trong [Báo cáo 4](.docs/Bao%20cao%204/Report4_SDS_VIE.md) là đề xuất cho bản sao thử. Không áp dụng upgrade-v2.sql lên kho đang vận hành. Bản TXT chỉ đọc user_version = 1. Trước khi cho phép nhiều lần ghi mỗi bản ghi, cần lưu bằng chứng theo từng bước, kiểm tra đối chiếu sau khởi động lại và thử ngắt ở mọi biên giao dịch.

## 15/12/2026 · Triển khai lõi SATW 2.0 (P0–P4)
- **Người thực hiện**: Agent chính (Antigravity)
- **Phạm vi**: P0 (kiểm chứng SQLite v2 trên bản sao, lập tài liệu tiến độ), P1 (M01–M04, M05 cơ bản, M12), P2 (M05–M07, M11, sao lưu), P3 (M08–M10), P4 (kịch bản đóng gói offline `tools/package-offline.ps1`).
- **Lệnh kiểm tra**: `.\build.ps1 -Test` → **60/60 PASS** (0 lỗi biên dịch).
- **Giới hạn**: Chưa có binary `tesseract.exe`, `.NET SDK`, `iscc` trên máy hiện tại để tạo bộ cài Inno Setup và chạy nghiệm thu máy sạch.
