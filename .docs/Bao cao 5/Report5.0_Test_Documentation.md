# SATW · Báo cáo 5 — Chiến lược và hồ sơ kiểm thử

**Phiên bản 2.0 · 15/12/2026 · Dự thảo sau tích hợp SACD**

Căn cứ [yêu cầu phần mềm](../Yeu%20cau%20phan%20mem.md) và [Báo cáo 1](../Bao%20cao%201/Report1_Gioi_thieu.md). Phạm vi mới dùng 12 mô-đun, 8 tình huống, 34 FR, 13 BR và 15 NFR. Các tiêu chí mô tả hành vi cần kiểm chứng.

## 1. Phạm vi và cách sử dụng

Bộ v2.0 xây dựng từ yêu cầu hợp nhất. TC-01–43 giữ định danh nguồn. QA-12–15 là mã bổ sung cho NFR-12–15 chưa có TC riêng. Mã có V2 thuộc bộ mới, không thay thế kết quả hay định danh của 93 ca v1 chưa có trên nhánh gốc. Chưa đo độ bao phủ mã nguồn. Tất cả ca khởi tạo NotRun.

| Tệp CSV UTF-8 | Số ca | Mục tiêu |
|---|---:|---|
| [Đơn vị](Report5.1_Unit.csv) | 18 | Phép tính, điều kiện dừng, dữ liệu biên và quyền |
| [Tích hợp](Report5.2_Integration.csv) | 15 | Qua ranh giới SQLite, ứng dụng đích, OCR, gateway và hàng đợi |
| [Hệ thống](Report5.3_System.csv) | 47 | 43 TC và 4 phép kiểm chất lượng. Cột truy vết chứa FR, BR và NFR |
| [Nghiệm thu](Report5.4_Acceptance.csv) | 8 | Một luồng người dùng cho mỗi UC. Chạy cùng dữ liệu của các TC được dẫn |

## 2. Môi trường và điều kiện vào

QA ghi mã build, Windows, CPU/RAM, DPI, số màn hình, phiên bản ứng dụng đích, runtime và bộ OCR. Chỉ dùng hồ sơ Windows thử, cơ sở dữ liệu dùng một lần, tài liệu tổng hợp và dịch vụ giả có bộ đếm. Tắt Internet trước cài. Kiểm riêng kết nối nội bộ được cho phép. Không dùng tài khoản, tài liệu, khóa thật hoặc nền tảng thi thật. Lưu đầu vào chuẩn trước mỗi ca và đặt lại kho, cấu hình, quyền sau ca.

- P0 kiểm phụ thuộc và xác lập số đo gốc. Ghi RAM đỉnh, thời gian/trang, độ chính xác trường trước sửa, độ trễ dừng, số ghi trùng và số chưa rõ. Không đặt ngưỡng tùy ý.
- P1 chạy ghi, sửa, dữ liệu, sai focus, dừng và đối chiếu. Với TC-16 ngắt trước phát, sau ghi đích và sau xác nhận. So số lần ghi với khóa 012 ở từng lần mở lại.
- P2 chạy mẫu scan, báo cáo, sao lưu, lịch, nguồn email và website. Kiểm cả bản sao hỏng và hợp lệ. Kiểm hạn cá nhân không đổi thời điểm kích hoạt.
- P3 dùng gateway giả, chuyển Offline giữa yêu cầu. Với UC-07 kết hợp ba chiến lược và ba chế độ. Knowledge Only có số lần gọi AI bằng 0. Suggest không điền, Manual không nộp. Kiểm Auto cả trường hợp đủ quyền và trường hợp trang từ chối.
- P4 cài trên máy sạch, chạy hồi quy đầy đủ, kiểm manifest và khôi phục. Đại diện người dùng thực hiện 8 UC, ghi lý do nếu chưa thể nghiệm thu.

## 3. Ghi nhận và quyết định

Ghi Pass khi so đúng kết quả và có bằng chứng. Fail phải có mã lỗi, bước tái hiện và tác động. Blocked cần lý do, phụ thuộc và người gỡ. Giữ NotRun nếu chưa chạy. Lưu lần chạy mới riêng theo build, không xóa lịch sử. Tỷ lệ đạt = Pass / (Pass + Fail). Nếu chưa chạy, không tính tỷ lệ. Báo riêng Blocked và NotRun.

Dừng phát hành khi có ghi sai đích, ghi trùng chưa đối chiếu, mất bản gốc, gửi dữ liệu hoặc nộp ngoài quyền, phát sinh phí trái phép. Sau sửa chạy lại ca lỗi, ca liên quan và luồng nghiệm thu tương ứng. Chỉ ký bàn giao khi ca bắt buộc có bằng chứng đạt và giới hạn được ghi nhận.

## 4. Truy vết

Xem [SRS](../Bao%20cao%203/Report3_SRS_VIE.md), [SDS](../Bao%20cao%204/Report4_SDS_VIE.md), [sơ đồ mã](Code_Map.md) và [bản đồ tệp](File_Map.md). Mỗi dòng hệ thống chứa mã yêu cầu tương ứng. Mốc kiểm thử là kế hoạch, không phải số liệu chạy thực tế.
