# Từ điển dữ liệu vận hành

[Quay về SDS](../Report4_SDS_VIE.md) · [DDL SQLite](schema.sql)

Định danh dùng TEXT do ứng dụng sinh. Thời điểm lưu UTC theo ISO 8601 với độ chính xác cố định đến mili giây. Cột NN bắt buộc có giá trị. U1, U2 là các nhóm duy nhất trong từng bảng, các cột cùng nhóm tạo một khóa ghép. PK đã có tính duy nhất. FK ghép kiểm tra cả mã phiên để tránh lấy dữ liệu phiên khác.

## workflow — Định nghĩa quy trình

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| id | TEXT | Có | – | – | Có | Mã phiên bản quy trình |
| name | TEXT | – | – | – | Có | Tên hiển thị |
| definition_path | TEXT | – | – | U1 | Có | Đường dẫn tương đối tới định nghĩa OpenRPA |
| version_hash | TEXT | – | – | U1 | Có | Mã băm nội dung đã lưu |

## run — Lần thực thi

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| id | TEXT | Có | – | – | Có | Mã lần chạy |
| workflow_id | TEXT | – | workflow.id | – | Có | Phiên bản quy trình được chọn |
| version_hash | TEXT | – | – | – | Có | Mã băm tại lúc bắt đầu, dùng để kiểm tra trước phục hồi |
| state | TEXT | – | – | – | Có | Trạng thái lần chạy |
| started_at | TEXT | – | – | – | Có | Thời điểm tạo phiên |
| ended_at | TEXT | – | – | – | – | Thời điểm kết thúc, bắt buộc ở trạng thái cuối |

## record — Bản ghi đầu vào

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| id | TEXT | Có | – | U2 | Có | Mã bản ghi |
| run_id | TEXT | – | run.id | U1, U2 | Có | Phiên xử lý |
| item_key | TEXT | – | – | U1 | Có | Khóa ổn định từ nguồn và định danh dòng hoặc tệp |
| state | TEXT | – | – | – | Có | Trạng thái xác minh |
| step_key | TEXT | – | – | – | Có | Bước đang xử lý hoặc điểm đối chiếu |
| proof | TEXT | – | – | – | – | Tham chiếu bằng chứng đã che dữ liệu nhạy cảm |
| updated_at | TEXT | – | – | – | Có | Lần đổi trạng thái cuối |

## event — Sự kiện kiểm toán

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| id | TEXT | Có | – | – | Có | Mã sự kiện |
| run_id | TEXT | – | run.id | – | Có | Phiên phát sinh |
| record_id | TEXT | – | record.id | – | – | Bỏ trống nếu sự kiện ở cấp phiên |
| step_key | TEXT | – | – | – | – | Bước liên quan nếu có |
| kind | TEXT | – | – | – | Có | Mã sự kiện hoặc mã lỗi |
| online | INTEGER | – | – | – | Có | Chế độ ứng dụng khi phát sinh, 0 là offline và 1 là online |
| at | TEXT | – | – | – | Có | Thời điểm sự kiện |

## document — Nguồn tài liệu

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| id | TEXT | Có | – | U1 | Có | Mã tài liệu |
| run_id | TEXT | – | run.id | U1 | Có | Phiên đọc tài liệu |
| path_ref | TEXT | – | – | – | Có | Tham chiếu tệp trong vùng được phép |
| sha256 | TEXT | – | – | – | Có | SHA-256 dạng hex chữ thường để phát hiện tệp bị thay |

## field — Giá trị trích xuất

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| id | TEXT | Có | – | – | Có | Mã trường |
| run_id | TEXT | – | record.run_id, document.run_id | – | Có | Phiên chung của bản ghi và tài liệu |
| record_id | TEXT | – | record.id | U1 | Có | Bản ghi nhận giá trị |
| document_id | TEXT | – | document.id | – | – | Tài liệu gốc nếu có |
| page_no | INTEGER | – | – | – | – | Số trang từ 1 |
| region | TEXT | – | – | – | – | Vùng nguồn dạng JSON [x,y,w,h] theo tỷ lệ trang từ góc trên trái |
| name | TEXT | – | – | U1 | Có | Tên trường trong mẫu |
| value | TEXT | – | – | – | – | Giá trị làm việc theo chính sách lưu trữ |
| state | TEXT | – | – | – | Có | Trạng thái kiểm tra giá trị |

## request — Thao tác qua dịch vụ

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| id | TEXT | Có | – | – | Có | Mã yêu cầu |
| run_id | TEXT | – | run.id | – | Có | Phiên yêu cầu |
| record_id | TEXT | – | record.id | – | – | Bản ghi liên quan nếu có |
| connector | TEXT | – | – | U1 | Có | Định danh dịch vụ |
| operation_key | TEXT | – | – | U1 | Có | Khóa nghiệp vụ giữ nguyên khi đối chiếu lại |
| state | TEXT | – | – | – | Có | Trạng thái gửi và phản hồi |
| updated_at | TEXT | – | – | – | Có | Thời điểm cập nhật |

## setting — Cấu hình cục bộ

| Trường | Kiểu | PK | FK đến | UN | NN | Ý nghĩa |
|---|---|---|---|---|---|---|
| key | TEXT | Có | – | – | Có | Tên tùy chọn thuộc danh sách cho phép |
| value | TEXT | – | – | – | Có | Giá trị tuần tự hóa, chỉ lưu tham chiếu nếu liên quan bí mật |

## Chỉ mục và điều kiện ghi

Khi có document_id, phải có cả số trang và vùng nguồn khác rỗng. Với ảnh đơn, dùng trang 1. Nếu nguồn là cả trang, dùng [0,0,1,1]. Nếu không có tài liệu, cả hai cột phải để NULL. DocumentService kiểm tra vùng có đúng bốn số hữu hạn, x và y không âm, w và h dương, x + w ≤ 1 và y + h ≤ 1 trước khi lưu.

| Chỉ mục | Cột theo thứ tự | Truy vấn cần hỗ trợ |
|---|---|---|
| ix_run_history | workflow_id, started_at DESC | Lịch sử mới nhất của quy trình |
| ix_record_recovery | run_id, state, updated_at | Lấy bản ghi chưa rõ theo phiên và trạng thái |
| ix_event_trace | run_id, at, id | Phân trang nhật ký với thứ tự ổn định |
| ix_field_source | run_id, document_id, page_no | Đối chiếu các trường của một trang |
| ix_request_review | run_id, state | Liệt kê yêu cầu chờ đối chiếu |

Mỗi kết nối bật `PRAGMA foreign_keys=ON`. Các khóa ngoại dùng hành vi mặc định NO ACTION, riêng lịch sử tham chiếu quy trình dùng RESTRICT. Khi xóa quy trình đã có lịch sử, bỏ khỏi danh sách đang dùng và giữ phiên bản đã tham chiếu theo chính sách lưu giữ. Phiên bản đã chạy cần lưu bất biến. Khi tạo phiên, dịch vụ so sánh mã băm với định nghĩa trước khi ghi. Các trạng thái hợp lệ nằm trong CHECK của DDL. Bộ điều phối kiểm soát thứ tự chuyển trạng thái.

### Ví dụ giành quyền xử lý một dòng

```sql
BEGIN IMMEDIATE;
UPDATE record SET state='IN_FLIGHT', updated_at=:now
WHERE run_id=:run AND id=:row AND state='PENDING';
-- Ứng dụng kiểm tra số dòng thay đổi. Nếu khác 1 thì ROLLBACK và dừng.
INSERT INTO event(id, run_id, record_id, step_key, kind, online, at)
SELECT :eid, run_id, id, step_key, 'WRITE_STARTED', :online, :now
FROM record WHERE id=:row AND run_id=:run;
COMMIT;
```

Sau commit mới thao tác với cửa sổ đích. Giao dịch kế tiếp ghi bằng chứng và sự kiện xác nhận cùng nhau. Nếu bất kỳ câu lệnh nào lỗi, rollback toàn bộ giao dịch hiện tại. Sau sự cố, IN_FLIGHT và SENDING cần đối chiếu như UNKNOWN trước mọi quyết định gửi hoặc ghi tiếp. Khóa duy nhất theo phiên chưa đủ để loại trùng ở ứng dụng ngoài qua nhiều lần chạy. Cần đối chiếu khóa nghiệp vụ theo DEC-03.

Chỉ lưu dữ liệu OCR khi chính sách cho phép. Nếu không được phép lưu giá trị, giữ trong bộ nhớ và yêu cầu đọc lại nguồn sau gián đoạn. Với setting, ứng dụng kiểm tra kiểu và miền giá trị từng khóa khi nạp. Quyền gửi được đánh giá lại cho mỗi lần gọi.

## Phụ lục v2.0

[Đề xuất nâng cấp](upgrade-v2.sql) bổ sung sáu bảng. Cột có dấu ? cho phép NULL. Số sau PK là thứ tự trong khóa. Mỗi kết nối phải bật foreign_keys trước giao dịch.

| Bảng | Kiểu và khóa | FK | Chỉ mục và khóa duy nhất |
|---|---|---|---|
| personal_task | id TEXT PK1, workflow_id TEXT?, title TEXT, due_at TEXT?, trigger_kind TEXT, trigger_value TEXT?, needs_ui INTEGER | workflow_id → workflow.id | ix_task_due (due_at) |
| task_run | task_id TEXT PK1, occurrence TEXT PK2, run_id TEXT | run_id → run.id, task_id → personal_task.id | UNIQUE (run_id) |
| knowledge_entry | question_key TEXT PK1, source_ref TEXT PK2, revision INTEGER PK3, answer TEXT, verified INTEGER | — | — |
| report_draft | id TEXT PK1, period_key TEXT, unit TEXT, template_version TEXT | — | — |
| report_source | draft_id TEXT PK1, source_key TEXT PK3, record_id TEXT, metric TEXT PK2 | record_id → record.id, draft_id → report_draft.id | ix_report_record (record_id) |
| review_hold | record_id TEXT PK1, reason TEXT, created_at TEXT | record_id → record.id | — |

Công việc có tên khác rỗng. Kích hoạt TIME hoặc FILE phải có giá trị. needs_ui và verified chỉ nhận 0 hoặc 1. revision dương. Trong một giao dịch tạo phiên theo lịch, chèn run, task_run rồi các record. Nếu trùng occurrence của cùng việc, rollback toàn bộ và tra lại lần chạy cũ. Đối chiếu workflow_id của công việc và phiên ở tầng dịch vụ vì hai FK riêng không đảm bảo chúng khớp nhau.

Khi khôi phục, kiểm tra phiên bản, integrity_check và foreign_key_check trên kho tạm. Đóng mọi kết nối rồi mới hoán đổi kho. Không mở kho v2 bằng bản TXT v1.
