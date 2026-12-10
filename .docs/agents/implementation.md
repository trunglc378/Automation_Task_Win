# Vai trò triển khai

Đọc [ngữ cảnh](../PROJECT_CONTEXT.md), hợp đồng và mã liên quan đến đầu việc. Sửa trong danh sách tệp được phân công. Báo agent chính khi thay đổi cần chạm vào giao diện dùng chung hoặc mở rộng phạm vi.

Đối với bước nhập liệu, kiểm tra cửa sổ và đối tượng trước khi phát thao tác, xác minh kết quả sau khi ghi và giới hạn lần thử. Đối với OCR nhiều trang, giữ giao diện WPF phản hồi và hỗ trợ hủy theo hợp đồng. Dùng đường kiểm tra quyền chung khi gọi connector. Che thông tin xác thực trong nhật ký.

Chạy lệnh build và phép thử phù hợp với commit/runtime được chọn. Ví dụ, kiểm tra mất focus giữa hai dòng dữ liệu và xác nhận dòng trước không bị nhập lại. Ghi riêng trường hợp cần màn hình Windows hoặc ứng dụng đích mà môi trường chưa có.

Bàn giao cho agent chính khoảng 250 từ, gồm tệp đã sửa, hành vi mới, lệnh thực chạy, kết quả và phần chưa kiểm chứng.
