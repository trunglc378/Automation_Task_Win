# SATW 2.1 · Chrome Bridge Extension (Tầng 1)

Extension cục bộ giúp SATW đọc câu hỏi trực tiếp từ DOM và tự động điền/nộp bài ngay trên trình duyệt Chrome bình thường đang đăng nhập sẵn.

## Cách nạp 1 lần vào Chrome
1. Mở Chrome và truy cập `chrome://extensions/`.
2. Bật **Chế độ dành cho nhà phát triển (Developer mode)** ở góc phải trên.
3. Bấm **Tải tiện ích đã giải nén (Load unpacked)** và chọn thư mục `extensions/satw-chrome-bridge`.

## Cách sử dụng
1. Mở SATW, vào tab **M10 · Trợ lý AI & Tự điền**, bấm **Bật cầu nối Chrome** và sao chép **Token phiên**.
2. Mở trang bài tập trên Chrome, bấm biểu tượng **SATW Chrome Bridge**, dán Token và bấm **Gửi câu hỏi sang SATW**.
3. Trong SATW, bấm **Giải bằng AI**, xem lại đáp án, rồi bấm **Gửi lệnh điền sang Chrome** (Manual sẽ chỉ điền và dừng chờ kiểm tra; Auto chỉ nộp khi đủ điều kiện an toàn).
4. Trên popup Extension, bấm **Nhận & Điền đáp án**.

## Sau khi cập nhật mã Extension
1. Vào `chrome://extensions/`, bấm **Tải lại (Reload)** ở thẻ SATW Chrome Bridge (nếu Chrome hỏi quyền truy cập trang, chấp nhận để đọc được cả iframe).
2. Tải lại trang bài tập rồi mới bấm **Gửi câu hỏi sang SATW**.
3. Extension đọc được câu hỏi trong iframe, open shadow DOM, input radio/checkbox bị ẩn bằng CSS, component `role="radio"/"checkbox"` và đáp án dạng `div/li` theo class. Phần điền luôn đối chiếu nội dung câu hỏi/đáp án, không dựa vào thứ tự A/B/C/D.
4. Extension chỉ chặn khi CAPTCHA thực sự hiển thị (reCAPTCHA v2/hCaptcha/Turnstile dạng tick chọn hoặc trang challenge); badge/invisible reCAPTCHA v3 gắn nền không bị coi là CAPTCHA cần dừng.
