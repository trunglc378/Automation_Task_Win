# SATW · Báo cáo 3 — Đặc tả yêu cầu phần mềm

**Phiên bản 2.0 · 15/12/2026 · Dự thảo sau tích hợp SACD**

Căn cứ [yêu cầu phần mềm](../Yeu%20cau%20phan%20mem.md) và [Báo cáo 1](../Bao%20cao%201/Report1_Gioi_thieu.md). Phạm vi mới dùng 12 mô-đun, 8 tình huống, 34 FR, 13 BR và 15 NFR. Các tiêu chí mô tả hành vi cần kiểm chứng.

## 1. Phạm vi và tác nhân

Người dùng Windows hiện hành có thể vừa thiết kế vừa vận hành. Quyền thao tác gắn với phiên, ứng dụng đích, dữ liệu và lựa chọn người dùng, không có RBAC tổ chức. Dịch vụ AI và ứng dụng đích là hệ thống ngoài. Mẫu nghiệp vụ chỉ quy định trường và quy tắc kiểm, không cấp quyền.

| Mã | Tình huống | Kết quả quan sát |
|---|---|---|
| UC-01 | Ghi thao tác nhập một dòng, thay giá trị bằng cột Excel rồi chạy theo lô | Mỗi dòng có trạng thái riêng và khóa đối chiếu. |
| UC-02 | Đọc PDF có lớp chữ, PDF scan và ảnh | Người dùng xem được trường trích, trang gốc và giá trị đã sửa. |
| UC-03 | Tiếp quản khi cửa sổ thay đổi hoặc mất phản hồi | Xác minh đúng đích và bản ghi trước khi tiếp tục. |
| UC-04 | Yêu cầu AI lập kế hoạch | Chỉ thao tác được cấp quyền mới được chuyển sang bộ thực thi. |
| UC-05 | Xử lý văn bản cá nhân | Trích số, ngày, trích yếu và hạn. Người dùng xác nhận rồi xuất sổ, in hoặc tạo nhắc việc. |
| UC-06 | Chuẩn bị báo cáo | Lọc trùng, kiểm tra kỳ, đơn vị và nguồn, điền mẫu rồi xuất bản nháp để kiểm tra. |
| UC-07 | Luyện tập | Nhận câu hỏi được phép sử dụng, đối chiếu đáp án, dừng nếu không xác định được. |
| UC-08 | Lập lịch | Khi đến giờ, chỉ chạy tác vụ có đủ điều kiện. Việc cần giao diện chờ nếu máy khóa. |

Các hình gốc dưới đây mô tả UC-01 đến UC-04 trong phạm vi ban đầu. Bảng tác nhân và sơ đồ Mermaid v2 áp dụng cho phạm vi hợp nhất, kể cả UC-05 đến UC-08. Chính sách tại yêu cầu hợp nhất v2 được dùng khi sơ đồ gốc còn mô tả phạm vi cũ.

```mermaid
flowchart TD
    U["Người dùng Windows"] --> T{"Chọn công việc"}
    T --> W["Quy trình và tài liệu (UC-01, UC-02)"]
    T --> P["Văn bản cá nhân và báo cáo (UC-05, UC-06)"]
    T --> L["Luyện tập và lịch (UC-07, UC-08)"]
    T --> A["AI trực tuyến tùy chọn (UC-04)"]
    A --> Q{"Đủ quyền và ngân sách?"}
    Q -->|Có| B["Bộ thực thi chung"]
    Q -->|Chưa| H["Dừng hoặc chuyển thao tác thủ công"]
    W --> B
    P --> B
    L --> B
    B -->|Tác động chưa rõ| R["Chờ đối chiếu (UC-03)"]
```

![Hình 3. Sơ đồ Use Case — Trợ lý tự động hóa máy tính (SATW)](diagrams/use-case.svg)

![Hình 5. Sơ đồ Lớp Miền Nghiệp Vụ — SATW](diagrams/class.svg)



```mermaid
flowchart TD
    A["UC-05 · Nhập tài liệu"] --> B{"Đủ trường đã xác nhận?"}
    B -->|Chưa| C["Soát vùng nguồn"]
    C --> B
    B -->|Đủ| D["UC-06 · Lập báo cáo"]
    B -->|Có hạn| E["UC-08 · Tạo việc"]
    E --> F{"Cần desktop?"}
    F -->|Có| G["M03 · Chờ quyền và kiểm đích"]
    F -->|Không| H["Xử lý tệp nền"]
    I["UC-07 · Luyện tập"] --> J{"Đủ căn cứ và quyền?"}
    J -->|Có thao tác| G
    J -->|Không| K["Chờ người dùng"]
```

### 2. Đặc tả chi tiết Use Case — Use Case Specifications

#### 2.1. UC-01 — Quản lý, ghi, cấu hình và chạy quy trình nhập theo dòng

- **Tác nhân:** Người thiết kế (chính), Người vận hành (chính), Ứng dụng Windows đích (phụ).
- **Kích hoạt:** Người thiết kế chọn tạo/ghi mới quy trình, hoặc Người vận hành mở quy trình đã lưu để chạy lô dữ liệu.
- **Tiền điều kiện:** Phần mềm chạy ổn định ở chế độ offline; ứng dụng đích và dữ liệu đầu vào hợp lệ (Excel/CSV/JSON hoặc dữ liệu mẫu giả lập) sẵn sàng; đã định nghĩa tiêu chí xác minh bước ghi (BR-04).
- **Luồng chính:**
  1. Người thiết kế tạo quy trình mới (FR-01) và bật chế độ ghi thao tác mẫu trên ứng dụng đích (FR-02).
  2. Hệ thống chuyển chuỗi thao tác chuột/bàn phím/cửa sổ thành danh sách bước chỉnh sửa được; người thiết kế xóa bước thừa, sửa tham số, thiết lập selector/nhận diện mục tiêu (FR-03, FR-07), thay giá trị cứng bằng biến/tham số đầu vào (FR-08) và cấu hình vòng lặp, timeout, giới hạn thử lại, phép kiểm sau ghi (FR-09).
  3. Người vận hành mở lại quy trình, nạp tệp dữ liệu đầu vào, chạy thử từng bước rồi chạy toàn bộ lô (FR-13).
  4. Với mỗi dòng dữ liệu, bộ thực thi xác định đúng ứng dụng/cửa sổ (BR-02), phát thao tác chuột/phím tiếng Việt (FR-04–FR-06), chờ theo trạng thái thực tế (BR-03), kiểm kết quả ghi tại đích (BR-04) và ghi nhận tiến độ/lịch sử (FR-14, FR-16).
- **Luồng thay thế:**
  - *A1:* Lặp theo số lần cố định không cần bảng dữ liệu ngoài.
  - *A2:* Khi hỗ trợ FR-17–FR-18 (theo DEC-09), xếp nhiều quy trình vào hàng đợi tuần tự, gọi quy trình con hoặc mở quy trình từ gói chia sẻ đã qua kiểm tra phụ thuộc.
- **Luồng ngoại lệ:**
  - *E1 (Thiếu dữ liệu / sai định dạng):* Báo lỗi ngay tại bước đọc/ánh xạ nguồn, không ghi dở bản ghi (FR-08).
  - *E2 (Sai/mất cửa sổ, không tìm thấy mục tiêu, quá hạn chờ):* Dừng phát thao tác, thử lại trong giới hạn cấu hình (BR-05); hết lượt chuyển nhánh lỗi hoặc tạm dừng chuyển sang **UC-03** (tiếp quản).
  - *E3 (Kết quả ghi chưa rõ):* Chuyển sang **UC-03** giữ trạng thái Chờ đối chiếu (BR-06).
- **Hậu điều kiện:** Quy trình được lưu đúng cấu trúc (mở lại khớp 100%); mỗi bản ghi trong phiên chạy có trạng thái rõ ràng (**Đã xác nhận**, **Lỗi** hoặc **Chờ đối chiếu**).

#### 2.2. UC-02 — Đọc PDF/ảnh, OCR local, soát trường và chuyển sang bước nhập

![Hình 6. Sơ đồ Hoạt động — Thực thi OCR, Đối chiếu, Tiếp quản & Kiểm soát Online](diagrams/activity.svg)

*Hình 6. Sơ đồ Hoạt động UML dạng Swimlane cho luồng đọc PDF/OCR, soát trường, kiểm soát online và tiếp quản (tệp nguồn: [UML.drawio](diagrams/UML.drawio) — trang `Activity`, bản xuất: [activity.svg](diagrams/activity.svg)).*

- **Tác nhân:** Người vận hành (chính).
- **Kích hoạt:** Người vận hành nạp tệp PDF (có lớp chữ, scan hoặc hỗn hợp) / thư mục ảnh và chọn mẫu trích xuất trường.
- **Tiền điều kiện:** Đủ quyền đọc tệp đầu vào; bộ thư viện đọc lớp chữ và mô hình OCR local (tiếng Việt/tiếng Anh) đã cài sẵn offline.
- **Luồng chính:**
  1. Hệ thống duyệt từng tệp/trang theo đúng thứ tự (FR-10): nếu trang có lớp chữ đọc được thì trích văn bản trực tiếp (tránh OCR không cần thiết); nếu là trang scan hoặc tệp ảnh thì render ảnh và chạy OCR local hoàn toàn tại máy.
  2. Mô-đun trích xuất áp dụng mẫu/quy tắc để tách các trường dữ liệu mục tiêu, đồng thời gắn chặt mỗi trường với **tham chiếu tệp, số trang và tọa độ vùng nguồn** (FR-12).
  3. Hệ thống kiểm tra từng trường theo quy tắc hợp lệ (định dạng, giá trị bắt buộc...).
  4. Với các trường không đạt quy tắc hoặc thiếu giá trị (BR-07), hệ thống mở màn hình `SCR-03 Quan sát`, hiển thị đồng thời ảnh trang/vùng nguồn được khoanh vùng và giá trị OCR để người vận hành đối chiếu và sửa trực tiếp (FR-11).
  5. Sau khi người vận hành sửa và xác nhận, hệ thống kiểm lại quy tắc; trường hợp lệ được chuyển tiếp sang biến đầu vào của quy trình nhập liệu (**UC-01**).
- **Luồng thay thế:**
  - *A1:* Nếu toàn bộ trường của trang/hồ sơ đạt quy tắc kiểm tra tự động và cấu hình cho phép đi thẳng, hệ thống chuyển trực tiếp sang bước nhập mà không buộc dừng soát tay.
- **Luồng ngoại lệ:**
  - *E1 (Tệp hỏng, mật khẩu hoặc không đọc được):* Báo lỗi rõ tệp/trang gặp sự cố, ghi nhật ký và giữ nguyên trạng thái an toàn.
  - *E2 (Người vận hành chưa thể xác nhận giá trị ngay):* Giữ bản ghi cùng tham chiếu vùng nguồn ở trạng thái chờ xem xét, không đưa dữ liệu chưa kiểm tra vào bước ghi đích. Quy tắc cho phép chạy tiếp các trang/hồ sơ khác khi một hồ sơ vướng lỗi sẽ chốt theo **DEC-04**.
- **Hậu điều kiện:** Mọi trường chuyển sang bước nhập đều đã qua kiểm tra/xác nhận kèm liên kết truy vết về đúng trang/vùng nguồn gốc; các trường lỗi chưa sửa được giữ lại ở hàng chờ xem xét.

#### 2.3. UC-03 — Tiếp quản thủ công, đối chiếu bản ghi và phục hồi

![Hình 7. Sơ đồ Trình tự — Tương tác xử lý, đối chiếu & phục hồi](diagrams/sequence.svg)

*Hình 7. Sơ đồ Trình tự UML mô tả phối hợp giữa 7 thành phần khi xử lý OCR, gọi AI Online, tiếp quản và đối chiếu bản ghi chưa rõ (tệp nguồn: [UML.drawio](diagrams/UML.drawio) — trang `Sequence`, bản xuất: [sequence.svg](diagrams/sequence.svg)).*

- **Tác nhân:** Người vận hành (chính), Ứng dụng Windows đích (phụ).
- **Kích hoạt:** Người vận hành nhấn **Tạm dừng**, hoặc hệ thống tự tạm dừng do sai/mất cửa sổ, quá hạn chờ, gián đoạn ứng dụng hoặc mất kết nối quanh bước ghi.
- **Tiền điều kiện:** Hệ thống nhận diện được `PhienChay`, bước hiện hành và `BanGhiXuLy` đang xử lý từ nhật ký SQLite.
- **Luồng chính:**
  1. Hệ thống tạm ngừng phát chuột/phím, giữ nguyên vị trí bước và hiển thị cho người vận hành: bước hiện tại, dữ liệu bản ghi đang chạy và trạng thái quan sát được (`SCR-03` / `SCR-04`).
  2. Người vận hành thao tác thủ công trực tiếp trên desktop/ứng dụng đích (ví dụ: mở lại đúng cửa sổ, xử lý hộp thoại bất ngờ, kiểm tra bản ghi đã lưu trên màn hình đích hay chưa) (FR-15).
  3. Khi người vận hành bấm **Tiếp tục**, bộ thực thi **bắt buộc kiểm tra lại**: đúng ứng dụng và cửa sổ đích, đúng dữ liệu bản ghi và đúng vị trí bước thực thi trước khi phát bất kỳ thao tác mới nào (BR-08).
  4. Đối với bản ghi bị gián đoạn quanh bước ghi quan trọng (trạng thái **Chờ đối chiếu**):
     - Nếu đối chiếu (bằng phép kiểm của ứng dụng đích hoặc người vận hành xác nhận) chứng minh **đã lưu thành công** -> ghi nhận bằng chứng vào SQLite, đánh dấu **Đã xác nhận** và chuyển sang bản ghi kế tiếp (tránh ghi trùng theo BR-06).
     - Nếu xác minh **chưa lưu** -> áp dụng quy tắc thử lại có giới hạn (BR-05).
     - Nếu **chưa rõ kết quả** -> giữ nguyên trạng thái **Chờ đối chiếu**, chặn ghi lại tự động bản ghi đó.
- **Luồng thay thế:**
  - *A1 (Hủy hoặc Dừng khẩn cấp — FR-13):* Chấm dứt phát thao tác mới ngay khi lệnh có hiệu lực; hiển thị danh sách bản ghi đã xác nhận thay đổi tại đích và bản ghi còn chưa rõ (BR-09). Việc hoàn tác dữ liệu đã ghi trên ứng dụng đích tuân theo quy trình nghiệp vụ của ứng dụng đích (phần mềm không tự ý xóa/hoàn tác ngầm).
- **Luồng ngoại lệ:**
  - *E1 (Kiểm lại sau tiếp quản phát hiện vẫn sai cửa sổ hoặc sai bản ghi đích):* Chặn tiếp tục, giữ trạng thái **Tạm dừng** và yêu cầu người vận hành chỉnh lại đúng ngữ cảnh (MSG-01).
- **Hậu điều kiện:** Không phát sinh bản ghi trùng do phục hồi khi chưa đối chiếu; phiên chạy tiếp tục đúng điểm xác nhận hoặc kết thúc có báo cáo minh bạch phần đã ghi và phần chờ đối chiếu.

#### 2.4. UC-04 — Thực hiện tác vụ online và AI có kiểm soát

- **Tác nhân:** Người vận hành (chính), Quản trị môi trường/dữ liệu (cấu hình quyền), Dịch vụ AI / Connector Online (phụ).
- **Kích hoạt:** Người vận hành bật công tắc Online của ứng dụng và gửi yêu cầu ngôn ngữ tự nhiên tại `SCR-06` hoặc chạy bước sử dụng connector online.
- **Tiền điều kiện:** Máy nằm trong phạm vi được phép kết nối; công tắc Online của ứng dụng đang **Bật**; dịch vụ đã cấu hình; quyền AI thực thi và quyền gửi dữ liệu/ảnh được cấp hợp lệ và tách riêng.
- **Luồng chính:**
  1. Hệ thống kiểm tra tại thời điểm yêu cầu: trạng thái công tắc Online, quyền sử dụng connector tương ứng, quyền AI thực thi và quyền gửi từng loại dữ liệu/ảnh màn hình/tài liệu (FR-19, FR-20).
  2. Nếu hợp lệ, mô-đun AI Online gửi ngữ cảnh được phép qua HTTPS để nhận kế hoạch hoặc danh sách bước đề xuất.
  3. Mọi bước hành động do AI đề xuất được thực thi **chỉ thông qua bộ thực thi chung** (tuân thủ đầy đủ BR-01–BR-09), không tự ý chèn thao tác ngoài luồng kiểm soát.
  4. Connector online chỉ gửi dữ liệu thuộc danh mục được phép và cập nhật kết quả vào nhật ký (bảo đảm không ghi bí mật xác thực).
- **Luồng thay thế:**
  - *A1 (Chỉ cấp quyền đề xuất kế hoạch, không cấp quyền thực thi):* AI trả kế hoạch bước lên `SCR-06` để người dùng xem xét/chỉnh sửa; hệ thống không phát thao tác tự động.
- **Luồng ngoại lệ:**
  - *E1 (Tắt công tắc Online giữa lúc đang chạy):* Chặn ngay yêu cầu mới, hủy kết nối đang chạy nếu có thể và tạm dừng các bước phụ thuộc online; các bước local độc lập tiếp tục theo quy tắc đã thiết lập (mục 3.8).
  - *E2 (Mất Internet hoặc lỗi mạng giữa yêu cầu gửi dữ liệu):* Hiển thị rõ trạng thái mất kết nối, không báo thành công giả, chuyển yêu cầu chưa rõ kết quả sang trạng thái cần đối chiếu.
  - *E3 (Bật lại Online):* Không tự động phát lại các yêu cầu gửi dữ liệu đang tồn đọng nếu chưa có quy tắc cho phép hoặc chưa qua đối chiếu.
- **Hậu điều kiện:** Mọi tương tác online tuân thủ ranh giới quyền; nhật ký phản ánh chính xác chế độ online/offline và kết quả từng yêu cầu.

---

#### 2.5. UC-05 — Văn bản cá nhân

**Trước khi chạy.** Chọn bản gốc và mẫu đã duyệt. Người dùng đăng nhập nếu nguồn là email.

**Luồng chính.** Sao chép, đối chiếu dấu vết nguồn, phân loại, trích số, ngày, trích yếu và hạn. Xem vùng nguồn, sửa rồi xác nhận trước khi xuất sổ, in hoặc tạo nhắc việc.

**Ngoại lệ và kết quả.** Trùng tên tạo tên khác. Thiếu hạn thì để trống. Phiên hết hạn dừng và chờ đăng nhập. Bản gốc giữ nguyên.

#### 2.6. UC-06 — Báo cáo có nguồn

**Trước khi chạy.** Chọn kỳ, đơn vị, chỉ tiêu, quy tắc loại trùng và mẫu.

**Luồng chính.** Lọc đúng kỳ và phạm vi, đối chiếu từng nguồn. Tổng hợp số phát sinh, lấy tồn cuối kỳ, tính lại tỷ lệ từ tổng tử và mẫu. Xuất bản nháp có danh sách bản ghi đóng góp.

**Ngoại lệ và kết quả.** Khác đơn vị thì tách nhóm. Mẫu số bằng 0 hiện chưa tính được. Không tự phát hành bản nháp.

#### 2.7. UC-07 — Luyện tập

**Trước khi chạy.** Nền tảng cho phép, người dùng chọn chiến lược tra cứu và chế độ thao tác.

**Luồng chính.** Nhận câu hỏi, so bằng nội dung, hiển thị nguồn và trạng thái xác minh. Áp dụng mục 3.9. Kiểm lại câu hỏi và quyền ngay trước khi điền hoặc nộp.

**Ngoại lệ và kết quả.** Khi xung đột, thiếu đáp án hoặc mất phiên, dừng để tiếp quản. Không tự nộp lại nếu chưa rõ kết quả.

#### 2.8. UC-08 — Công việc và lịch

**Trước khi chạy.** Chọn công việc, quy trình, hạn cá nhân và điều kiện theo giờ hoặc tệp.

**Luồng chính.** Kiểm điều kiện, loại kích hoạt lặp, xếp hàng. Kiểm khóa màn hình và quyền desktop trước khi chạy. Lưu liên kết công việc với mỗi lượt chạy.

**Ngoại lệ và kết quả.** Khi máy khóa, việc cần giao diện chờ. Tệp chưa ghi xong chưa được nhập. Khi mở khóa kiểm lại đích trước khi tiếp tục.

### 3. Đặc tả chức năng và truy vết FR-01–FR-34

Mỗi yêu cầu chức năng dưới đây được đặc tả đầy đủ 7 thành phần: **Tác nhân**, **Tiền điều kiện**, **Luồng chính**, **Luồng ngoại lệ / Phục hồi**, **Hậu điều kiện**, **Dữ liệu vào / ra**, và **Tiêu chí kiểm chứng quan sát được**.

#### 3.1. Nhóm 1 — Quản lý, ghi và thiết kế quy trình (FR-01–FR-03)

| Thuộc tính | FR-01 — Quản lý quy trình | FR-02 — Ghi thao tác (Recorder) | FR-03 — Thiết kế quy trình |
| --- | --- | --- | --- |
| **Tác nhân** | Người thiết kế, Người vận hành | Người thiết kế | Người thiết kế |
| **Tiền điều kiện** | Phần mềm khởi động offline; người dùng có quyền thao tác thư mục lưu quy trình theo DEC-07. | `SCR-02 Thiết kế` đang mở một quy trình; cửa sổ ứng dụng mẫu đã mở trên desktop. | Quy trình đã tạo hoặc đã có bước từ recorder/nhập tay. |
| **Luồng chính** | Tạo mới với tên và mô tả; lưu về định dạng OpenRPA (bản đầu); mở lại; sửa thuộc tính; nhân bản (sao chép độc lập); xóa quy trình. | Bật chế độ ghi -> thực hiện thao tác chuột/bàn phím/chuyển cửa sổ được hỗ trợ trên ứng dụng mẫu -> tắt ghi -> sinh danh sách bước tuần tự có thể mở sửa ngay trên `SCR-02`. | Thêm bước mới, xóa bước, kéo/đổi thứ tự, bật/tắt từng bước, sửa tham số bước, gom nhóm bước và tách/gọi quy trình con. |
| **Ngoại lệ / Phục hồi** | Thiếu quyền ghi tệp, tên trùng hoặc tệp quy trình hỏng/sai định dạng -> hiển thị thông báo lỗi cụ thể, giữ nguyên bản đang lưu trước đó, không làm mất dữ liệu gốc. | Gặp thao tác chưa được recorder hỗ trợ hoặc cửa sổ mất focus đột ngột -> ghi nhận bước ở dạng cảnh báo/tọa độ fallback hoặc thông báo rõ cho người thiết kế chỉnh tay. | Tham chiếu quy trình con bị xóa hoặc vòng lặp gọi đệ quy vô hạn -> báo lỗi kiểm tra hợp lệ trước khi chạy, chặn lưu trạng thái lỗi logic nếu cấu hình vi phạm. |
| **Hậu điều kiện** | Danh sách quy trình ở `SCR-01` phản ánh đúng thao tác; quy trình mở lại khớp hoàn toàn bước và tham số đã lưu. | Danh sách bước có thứ tự khớp hành động mẫu và mở chỉnh sửa được giá trị/mục tiêu từng bước. | Cấu trúc bước, trạng thái bật/tắt và liên kết quy trình con được lưu và phản ánh đúng khi chạy. |
| **Dữ liệu vào / ra** | **Vào:** Tên, mô tả, nội dung bước, lệnh sao chép/xóa. **Ra:** Tệp quy trình chuẩn OpenRPA, danh sách cập nhật trên `SCR-01`. | **Vào:** Sự kiện chuột, phím, cửa sổ mục tiêu. **Ra:** Chuỗi `BuocThaoTac` có thứ tự, selector/tọa độ, tham số mẫu. | **Vào:** Lệnh cấu trúc bước, tham số mới, tên nhóm/quy trình con. **Ra:** Cấu trúc `QuyTrinh` đã cập nhật. |
| **Kiểm chứng quan sát được** | Tạo quy trình 2 bước + 1 tham số, lưu, mở lại, sao chép, sửa bản sao, xóa bản sao -> bản gốc nguyên vẹn, danh sách cập nhật đúng (AC-01/TC-01). | Ghi mở ô và nhập `A`, sửa bước thành `B`, phát lại -> thứ tự bước đúng và ô đích nhận `B` (AC-02/TC-02). | Với 3 bước: đổi thứ tự, thêm/xóa 1 bước, tắt 1 bước, gọi nhóm đã tách -> nhật ký chạy đúng thứ tự và bỏ qua bước tắt (AC-03/TC-03). |

#### 3.2. Nhóm 2 — Thao tác và nhận diện mục tiêu Windows (FR-04–FR-07)

| Thuộc tính | FR-04 — Thao tác chuột | FR-05 — Thao tác bàn phím | FR-06 — Ứng dụng & cửa sổ | FR-07 — Nhận diện mục tiêu |
| --- | --- | --- | --- | --- |
| **Tác nhân** | Bộ thực thi, Ứng dụng đích | Bộ thực thi, Ứng dụng đích | Bộ thực thi, Ứng dụng đích | Người thiết kế, Bộ thực thi |
| **Tiền điều kiện** | Đã qua bước kiểm đúng ứng dụng và cửa sổ đích (BR-02); xác định được mục tiêu hợp lệ. | Cửa sổ đích và ô nhập đã xác minh đúng và đang giữ focus hợp lệ (BR-02). | Đường dẫn ứng dụng hoặc tiêu chí nhận diện cửa sổ đã được cấu hình. | Đã cấu hình phương thức ưu tiên (BR-01): selector UI Automation trước, sau đó mới tới ảnh/OCR vùng/tọa độ. |
| **Luồng chính** | Thực hiện di chuyển trỏ, click trái, click phải, click đúp, kéo thả giữa 2 điểm/mục tiêu và cuộn theo hướng/mức cấu hình. | Nhập văn bản Unicode tiếng Việt đầy đủ dấu; nhấn phím đơn, giữ/nhả phím và phát tổ hợp phím (Ctrl/Alt/Shift + phím). | Mở ứng dụng từ đường dẫn; tìm và kích hoạt đưa cửa sổ đích lên đúng trạng thái thao tác; chờ cửa sổ/điều khiển đạt trạng thái sẵn sàng có thời hạn (BR-03). | Tìm đối tượng giao diện bằng selector; khi điều khiển không hỗ trợ selector chuẩn thì dùng tìm theo ảnh mẫu, OCR vùng màn hình (theo phạm vi công bố) hoặc tọa độ tương đối. |
| **Ngoại lệ / Phục hồi** | Cửa sổ đích bị che khuất bởi panel điều khiển hoặc mất mục tiêu -> chặn phát click nhầm, chuyển xử lý lỗi/tạm dừng tiếp quản (BR-02, FR-15). | Cửa sổ đích mất focus hoặc sai cửa sổ -> dừng gửi phím ngay lập tức, không gõ sang cửa sổ khác; bảo đảm phím bổ trợ (Ctrl/Alt/Shift) được nhả sạch khi kết thúc hoặc lỗi. | Ứng dụng không mở được, sai ứng dụng, nhiều cửa sổ trùng tiêu đề không phân biệt được hoặc quá thời hạn chờ -> báo lỗi chi tiết (MSG-01/MSG-02) và chuyển nhánh lỗi hoặc tiếp quản. | Không tìm thấy mục tiêu hoặc thấy nhiều hơn 1 mục tiêu mơ hồ -> không đoán mò phát thao tác; báo lỗi ngay tại bước kèm thông tin phương thức tìm thất bại. |
| **Hậu điều kiện** | Sự kiện chuột tác động đúng mục tiêu trên ứng dụng đích. | Chuỗi ký tự tiếng Việt đúng dấu và tổ hợp phím được đích tiếp nhận; không kẹt phím. | Cửa sổ đích hoạt động ở trạng thái sẵn sàng cho bước kế tiếp hoặc đã báo lỗi an toàn. | Trả về tọa độ/đối tượng mục tiêu duy nhất đã xác minh cho FR-04/FR-05. |
| **Dữ liệu vào / ra** | **Vào:** Loại thao tác chuột, mục tiêu/tọa độ, đích kéo thả, hướng cuộn. **Ra:** Trạng thái phát thành công hoặc mã lỗi. | **Vào:** Chuỗi Unicode UTF-8, mã phím/tổ hợp phím. **Ra:** Trạng thái nhập hoặc lỗi focus/cửa sổ. | **Vào:** Định danh app/process/tiêu đề cửa sổ, timeout. **Ra:** Handle/trạng thái cửa sổ sẵn sàng hoặc lỗi quá hạn. | **Vào:** Selector UIA, ảnh mẫu, vùng OCR hoặc tọa độ, cấu hình fallback. **Ra:** Đối tượng mục tiêu xác định hoặc lỗi không tìm thấy. |
| **Kiểm chứng quan sát được** | Thử trên app mẫu có chỉ báo cho từng loại thao tác chuột -> mọi tín hiệu đổi đúng tương ứng trên đúng mục tiêu (AC-04/TC-04). | Nhập `Hồ sơ thử` + tổ hợp phím thử -> ô đích nhận đủ dấu tiếng Việt, không còn phím bị giữ sau bước (AC-05/TC-05). | Mở 2 cửa sổ giống nhau rồi đóng cửa sổ đích trước khi nhập -> báo lỗi/chờ hết hạn, cửa sổ còn lại nhận 0 phím (AC-06/TC-06). | Thử selector và từng phương thức bổ sung công bố; thử dời/xóa mục tiêu -> ca âm báo lỗi đúng bước, không click bừa (AC-07/TC-07). |

#### 3.3. Nhóm 3 — Dữ liệu, biến và luồng xử lý (FR-08–FR-09)

| Thuộc tính | FR-08 — Dữ liệu, biến và đọc/ghi tệp | FR-09 — Điều khiển luồng xử lý |
| --- | --- | --- |
| **Tác nhân** | Người thiết kế, Người vận hành, Bộ thực thi | Người thiết kế, Bộ thực thi |
| **Tiền điều kiện** | Tệp nguồn (`.xlsx`/`.xlsm` qua ClosedXML, CSV, JSON, văn bản) tồn tại và người dùng có quyền truy cập (NFR-02). | Quy trình có cấu trúc nhánh điều kiện, vòng lặp, bước chờ, timeout và giới hạn thử lại. |
| **Luồng chính** | Đọc bảng/tệp đầu vào theo dòng/khóa; gán và truyền giá trị qua biến, tham số đầu vào/đầu ra giữa các bước và quy trình con; ghi kết quả xử lý ra tệp đích đúng encoding/định dạng công bố. | Thực thi rẽ nhánh `If/Else`; lặp số lần cố định hoặc lặp theo từng dòng/tệp (`ForEach`); chờ theo điều kiện trạng thái thực tế có giới hạn timeout (BR-03); tự động thử lại tối đa *N* lần khi gặp lỗi tạm thời (BR-05). |
| **Ngoại lệ / Phục hồi** | Tệp đang bị khóa, sai định dạng, lỗi encoding hoặc thiếu cột/trường bắt buộc -> báo lỗi rõ tại điểm đọc/ánh xạ nguồn, không ghi dở hoặc làm hỏng tệp đầu vào. | Bước chờ vượt quá timeout -> tính là 1 lần thất bại; nếu số lần thử vượt quá *N* -> dừng thử lại (cấm lặp vô hạn theo BR-05) và chuyển sang nhánh xử lý lỗi (`Catch`/Error Branch) hoặc tạm dừng. |
| **Hậu điều kiện** | Biến được truyền chính xác; tệp xuất bảo toàn tiếng Việt có dấu và quy ước ô rỗng. | Luồng đi đúng nhánh cấu hình; bộ đếm vòng lặp và số lần thử được ghi vào lịch sử chạy. |
| **Dữ liệu vào / ra** | **Vào:** Đường dẫn tệp, sheet/delimiter/schema, bảng biến/tham số. **Ra:** Tập bản ghi đầu vào, tệp đầu ra hoặc lỗi nguồn. | **Vào:** Biểu thức điều kiện, tập lặp, giá trị timeout, số lần thử tối đa `N`, nhánh lỗi. **Ra:** Lộ trình bước đã chạy, mã lỗi nếu vượt giới hạn. |
| **Kiểm chứng quan sát được** | Đọc/ánh xạ/ghi từng định dạng có chữ tiếng Việt, ô rỗng và 1 tệp lỗi -> đầu ra đúng dấu/rỗng; tệp lỗi báo ngay tại nguồn, không tạo bản ghi ghi dở (AC-08/TC-08). | Chạy lặp 3 lần cố định, lặp 3 dòng, rẽ 2 nhánh và 1 bước cố ý quá hạn đặt `maxRetry = 2` -> chạy 1 lần đầu + tối đa 2 lần thử lại rồi rẽ nhánh lỗi (AC-09/TC-09). |

#### 3.4. Nhóm 4 — Xử lý PDF/ảnh, OCR local và trích xuất trường (FR-10–FR-12)

Đây là nhóm nghiệp vụ trọng tâm xử lý tài liệu scan, đòi hỏi gắn chặt **BR-07** và mô tả tường minh luồng xem lại vùng nguồn của [business.md](../agents/business.md).

| Thuộc tính | FR-10 — Đọc PDF có chữ & OCR local | FR-11 — Hiển thị & sửa kết quả OCR | FR-12 — Trích xuất trường theo mẫu/quy tắc |
| --- | --- | --- | --- |
| **Tác nhân** | Mô-đun Tài liệu/OCR Local, Người vận hành | Người vận hành, UI WPF (`SCR-03 Quan sát`) | Mô-đun Tài liệu/OCR Local, Người vận hành |
| **Tiền điều kiện** | Ngắt hoặc bật mạng đều chạy được tại máy; bộ PdfPig, bộ render PDFium và mô hình Tesseract Việt/Anh đóng gói sẵn. | FR-10 và FR-12 đã hoàn tất trích xuất và lưu tham chiếu trang/tọa độ vùng nguồn. | Đã cấu hình mẫu/quy tắc trích xuất (vùng, từ khóa neo, regex/định dạng hợp lệ) theo bộ mẫu **DEC-04**. |
| **Luồng chính** | Tiếp nhận PDF nhiều trang hoặc tập ảnh -> kiểm tra từng trang: trang có lớp chữ đọc trực tiếp bằng PdfPig; trang scan/ảnh render và nhận dạng tại máy bằng Tesseract -> giữ đúng thứ tự trang và lưu kết quả văn bản kèm metadata trang/tọa độ. | Khi có trường cần đối chiếu hoặc người dùng chọn xem, `SCR-03` hiển thị **song song** ảnh cắt vùng nguồn/trang tài liệu gốc (tô sáng khung vùng) và văn bản OCR -> người vận hành sửa trực tiếp giá trị sai và bấm xác nhận -> hệ thống cập nhật `giaTriDaSoat` trước khi chuyển sang biến của bước nhập liệu. | Áp dụng mẫu/quy tắc lên văn bản từ FR-10 để tạo tập `TruongDuLieu` kèm tham chiếu tệp/trang/vùng -> kiểm tra quy tắc hợp lệ (bắt buộc, kiểu, mẫu ký tự) -> trường đạt chuẩn chuyển sang quy trình nhập; trường thiếu/sai quy tắc gắn cờ **Cần xem xét** (BR-07). |
| **Ngoại lệ / Phục hồi** | Tệp PDF hỏng, mã hóa mật khẩu, trang ảnh lỗi hoặc tràn giới hạn lô -> ghi nhận rõ tệp và số trang lỗi, không làm sập cả lô; giải phóng tài nguyên render theo trang/lô (NFR-06). | Giá trị sau khi người dùng sửa vẫn vi phạm quy tắc kiểm tra -> cảnh báo ngay trên `SCR-03`, giữ lại chưa cho chuyển sang bước nhập cho đến khi sửa đạt quy tắc và xác nhận. | Thiếu trường bắt buộc hoặc giá trị trích không khớp mẫu (ví dụ đọc `HS-OO1` thay vì `HS-001`) -> tự động chuyển sang hàng chờ soát tại **FR-11**, cấm đẩy thẳng vào ứng dụng đích (BR-07). |
| **Hậu điều kiện** | Toàn bộ trang hợp lệ có văn bản phân biệt rõ nguồn (lớp chữ vs. OCR) và giữ trạng thái tệp/trang. | Giá trị đã sửa được kiểm lại quy tắc và sẵn sàng truyền vào bước nhập liệu tiếp theo với liên kết truy vết gốc. | Tập `TruongDuLieu` hoàn chỉnh, phân tách dứt khoát trường hợp lệ và trường chờ soát. |
| **Dữ liệu vào / ra** | **Vào:** Tệp PDF/ảnh đơn/nhiều trang, cấu hình ngôn ngữ OCR. **Ra:** Văn bản theo trang, tọa độ khung chữ/vùng, trạng thái trang. | **Vào:** Ảnh trang/vùng nguồn, văn bản OCR, thao tác sửa của người dùng. **Ra:** `giaTriDaSoat`, dấu thời gian/người xác nhận. | **Vào:** Văn bản + tọa độ từ FR-10, bộ mẫu & quy tắc kiểm. **Ra:** Danh sách `TruongDuLieu` (hợp lệ hoặc chờ xem xét). |
| **Kiểm chứng quan sát được** | Ngắt Internet, xử lý PDF gồm 1 trang lớp chữ + 1 trang scan + 1 ảnh đơn -> đúng thứ tự trang, đọc lớp chữ không OCR thừa, ảnh/scan OCR tại máy khớp mẫu gốc (AC-10/TC-10). | Trang 2 OCR ra `HS-OO1`, ảnh vùng nguồn ghi `HS-001` -> `SCR-03` mở đúng trang/vùng; người dùng sửa thành `HS-001` và xác nhận -> bước nhập kế tiếp nhận đúng `HS-001` (AC-11/TC-11). | Mẫu yêu cầu `HS-` + 3 chữ số; đưa 1 trường hợp lệ, 1 sai mẫu, 1 thiếu -> trường hợp lệ đi tiếp, 2 trường còn lại dừng ở trạng thái xem xét kèm nguồn (AC-12/TC-12). |

#### 3.5. Nhóm 5 — Thực thi, giám sát, tiếp quản và phục hồi (FR-13–FR-16)

Nhóm này hiện thực hóa trải nghiệm kiểu Computer Use offline và đảm bảo tính toàn vẹn dữ liệu chống ghi trùng (**BR-04, BR-06, BR-08, BR-09**).

| Thuộc tính | FR-13 — Điều khiển thực thi | FR-14 — Giám sát tiến độ & lỗi | FR-15 — Tiếp quản thủ công | FR-16 — Nhật ký & phục hồi có đối chiếu |
| --- | --- | --- | --- | --- |
| **Tác nhân** | Người vận hành, Bộ thực thi | Người vận hành, UI WPF (`SCR-05`) | Người vận hành, Bộ thực thi | Bộ thực thi, SQLite Nhật ký, Người vận hành |
| **Tiền điều kiện** | Quy trình đã mở hợp lệ; không có tác vụ phát chuột/phím khác đang chạy trên cùng desktop. | Một phiên chạy đang hoạt động hoặc đã kết thúc. | Phiên đang ở trạng thái **Tạm dừng** (do người dùng bấm hoặc hệ thống tự dừng khi lỗi). | CSDL SQLite khả dụng; bước ghi quan trọng đã khai báo khóa đối chiếu theo **DEC-03**. |
| **Luồng chính** | Hỗ trợ 6 lệnh điều khiển trên `SCR-04`: **Chạy từng bước**, **Chạy toàn bộ**, **Tạm dừng**, **Tiếp tục**, **Hủy** và **Dừng khẩn cấp** (hotkey/nút ưu tiên cao ngắt ngay lượt phát thao tác). Hiển thị trạng thái nút theo đúng trạng thái phiên. | Cập nhật thời gian thực trên `SCR-04`/`SCR-05`: bước hiện tại, dữ liệu bản ghi đang xử lý, bộ đếm tiến độ phân tách rõ **Hoàn thành / Lỗi / Chờ đối chiếu**, thông báo lỗi cụ thể. | Khi tạm dừng, người vận hành tự thao tác trên ứng dụng đích để sửa cửa sổ, xử lý hộp thoại hoặc chỉnh dữ liệu. Khi bấm **Tiếp tục**, bộ thực thi **kiểm tra lại** ứng dụng/cửa sổ đích, dữ liệu bản ghi hiện hành và vị trí bước trước khi phát bước tiếp (BR-08). | Ghi nhận nhật ký theo từng bước và từng bản ghi (ghi dấu trước và sau bước ghi quan trọng). Khi mở lại phiên bị gián đoạn: khôi phục từ điểm xác nhận gần nhất; với bản ghi đang ở trạng thái **Chờ đối chiếu** (nghi ngờ đích đã nhận nhưng log chưa kịp xác nhận), bắt buộc kiểm tra đối chiếu bằng chứng đích trước khi cho phép ghi lại (BR-06). |
| **Ngoại lệ / Phục hồi** | Dừng khẩn cấp hoặc Hủy giữa lô đang chạy -> chặn 0 thao tác mới ngay lập tức; giữ nguyên tác dụng phụ đã xảy ra tại đích và hiển thị danh sách bản ghi đã xác nhận lưu vs. bản ghi chưa rõ (BR-09). | UI không được treo khi xử lý tác vụ nền/OCR (NFR-06); nếu ghi log lỗi, cảnh báo ngay thay vì nuốt lỗi. | Kiểm tra lại phát hiện cửa sổ vẫn sai hoặc người dùng chọn nhầm bản ghi trên đích -> từ chối chạy tiếp, báo sai lệch (MSG-01) và giữ nguyên trạng thái **Tạm dừng**. | Mất điện/tắt app đột ngột đúng khe hở giữa lúc đích lưu xong và trước khi SQLite commit -> lần mở lại khóa bản ghi đó ở **Chờ đối chiếu**: xác nhận đã lưu thì đánh dấu xong và nhảy bản ghi tiếp; xác nhận chưa lưu thì thử lại trong giới hạn BR-05; vẫn chưa rõ thì giữ chờ, tuyệt đối không ghi đè/ghi trùng. |
| **Hậu điều kiện** | Phiên chuyển đúng trạng thái kết thúc (**Đã dừng**, **Đã hủy**, **Hoàn thành**), không phát sinh thao tác sau lệnh dừng. | Số liệu trên giao diện khớp 100% với nhật ký trạng thái từng bản ghi. | Mọi phiên tiếp tục sau tiếp quản đều chạy trên đúng cửa sổ, dữ liệu và bước đã kiểm chứng. | Số bản ghi trùng phát sinh do phục hồi bằng 0; truy vết đầy đủ lịch sử phiên. |
| **Dữ liệu vào / ra** | **Vào:** Lệnh điều khiển từ UI/hotkey. **Ra:** Trạng thái `PhienChay`, báo cáo thay đổi đã quan sát. | **Vào:** Sự kiện bước/bản ghi từ Bộ thực thi. **Ra:** Bảng tiến độ, danh sách lỗi, chi tiết bản ghi. | **Vào:** Trạng thái desktop sau chỉnh tay, lệnh Tiếp tục. **Ra:** Kết quả kiểm tra lại (Đạt / Sai lệch). | **Vào:** `PhienChay`, `BanGhiXuLy`, `khoaDoiChieu`, phản hồi đích. **Ra:** Bản ghi nhật ký SQLite, danh sách phục hồi. |
| **Kiểm chứng quan sát được** | Thử từng bước, toàn bộ, tạm dừng -> đổi cửa sổ trước khi tiếp tục -> phải báo kiểm lại; thử Hủy và Dừng khẩn cấp -> kết thúc ở Đã hủy/Đã dừng, 0 thao tác mới sau lệnh, hiện bản ghi đã lưu và chưa rõ (AC-13/TC-13). | Chạy lô 3 dòng (1 thành công, 1 lỗi, 1 chưa rõ) -> UI hiển thị đúng từng bước/dữ liệu và tổng đếm khớp 3 trạng thái (AC-14/TC-14). | Tạm dừng ở dòng 2, cố ý đổi cửa sổ và chọn sai bản ghi đích rồi bấm Tiếp tục -> phát hiện sai lệch trước khi thao tác; chỉnh đúng thì chạy tiếp đúng vị trí (AC-15/TC-15). | Ngắt ngay sau khi đích nhận dữ liệu nhưng trước khi log xác nhận; thử 3 kịch bản bằng chứng (đã lưu, chưa lưu, chưa rõ) -> đã lưu đi tiếp, chưa lưu thử lại, chưa rõ giữ chờ với 0 bản ghi trùng (AC-16/TC-16). |

#### 3.6. Nhóm 6 — Nhiều công việc và chia sẻ gói quy trình (FR-17–FR-18)

*(Lưu ý: Thời điểm phát hành FR-17 và FR-18 chờ xác nhận phân kỳ tại **DEC-09**).*

| Thuộc tính | FR-17 — Hàng đợi nhiều công việc & quy trình con | FR-18 — Xuất/nhập gói quy trình có kiểm phụ thuộc |
| --- | --- | --- |
| **Tác nhân** | Người vận hành, Người thiết kế, Bộ thực thi | Người thiết kế, Người vận hành, Quản trị môi trường |
| **Tiền điều kiện** | Có tối thiểu 2 quy trình độc lập hoặc quy trình cha gọi quy trình con hợp lệ. | Đã có quy trình hoàn chỉnh và danh sách phụ thuộc kỹ thuật (ứng dụng, gói OCR, plugin/connector). |
| **Luồng chính** | Cho phép xếp nhiều công việc vào hàng đợi trên `SCR-01` để chạy **tuần tự** (bảo đảm quy tắc 1 tác vụ phát chuột/phím/desktop tại một thời điểm); hỗ trợ một quy trình gọi quy trình con (tái sử dụng) kèm truyền tham số vào/ra; ghi rõ quan hệ cha/con và thứ tự chạy trong nhật ký. | **Xuất:** đóng gói tệp quy trình kèm tệp mô tả phụ thuộc (JSON manifest nêu phiên bản app, ứng dụng đích, mô hình OCR, connector yêu cầu; **không đóng gói kèm bí mật xác thực** theo NFR-02). **Nhập:** kiểm tra tương thích và điều kiện phụ thuộc trên máy đích trước khi cho phép chạy. |
| **Ngoại lệ / Phục hồi** | Công việc trước trong hàng đợi thất bại hoặc bị Dừng khẩn cấp -> áp dụng cấu hình dừng hàng đợi hay chuyển việc tiếp theo (mặc định an toàn: dừng hàng đợi khi lỗi nghiêm trọng nếu chưa cấu hình bỏ qua). | Máy nhập thiếu thư viện, thiếu mô hình OCR tiếng Việt hoặc thiếu ứng dụng đích khai báo -> chặn chạy, hiển thị danh sách mục còn thiếu cụ thể (MSG-05). |
| **Hậu điều kiện** | Hàng đợi thực thi tuần tự không xung đột chuột/phím; nhật ký phản ánh cây gọi cha/con. | Gói hợp lệ chạy được trên máy khác; gói thiếu phụ thuộc bị chặn an toàn trước khi phát thao tác. |
| **Dữ liệu vào / ra** | **Vào:** Danh sách công việc xếp hàng, tham số gọi quy trình con. **Ra:** Chuỗi `PhienChay` tuần tự, log quan hệ cha/con. | **Vào:** Quy trình + danh sách phụ thuộc; tệp gói `.zip`/gói chia sẻ khi nhập. **Ra:** Gói xuất sạch bí mật; báo cáo kiểm tra phụ thuộc. |
| **Kiểm chứng quan sát được** | Xếp công việc A trước B, trong đó A gọi quy trình con -> nhật ký ghi đúng thứ tự A -> quy trình con -> B (AC-17/TC-17). | Xuất gói có mô tả phụ thuộc; nhập trên máy thiếu phụ thuộc -> bị chặn và liệt kê đúng mục thiếu; bổ sung đủ -> qua kiểm và chạy được (AC-18/TC-18). |

#### 3.7. Nhóm 7 — Chế độ Online và AI Online có kiểm soát (FR-19–FR-20)

| Thuộc tính | FR-19 — Công tắc chế độ Online & Connector | FR-20 — Trợ lý AI Online qua bộ thực thi chung |
| --- | --- | --- |
| **Tác nhân** | Người vận hành, Quản trị môi trường/dữ liệu, Dịch vụ Online | Người vận hành, AI Online, Bộ thực thi chung |
| **Tiền điều kiện** | Máy được phép kết nối theo chính sách đơn vị; connector/dịch vụ AI đã khai báo; phạm vi kiểm soát tiến trình con/plugin đã chốt tại **DEC-06**. | Công tắc Online **Bật**; dịch vụ AI đã cấu hình; đã xét tách riêng **quyền AI thực thi** và **quyền gửi tài liệu/ảnh**. |
| **Luồng chính** | Cung cấp công tắc Online ngay trên giao diện chính của ứng dụng (không can thiệp bật/tắt card mạng Windows). Hiển thị rõ trạng thái Online/Offline và quyền từng connector. Chỉ cho phép kết nối tới các dịch vụ đã cấu hình trên máy được phép qua HTTPS. | Tại `SCR-06`, người vận hành nhập yêu cầu ngôn ngữ tự nhiên -> hệ thống gửi ngữ cảnh được phép tới AI Online -> AI đề xuất kế hoạch/danh sách bước -> nếu chỉ có quyền đề xuất thì hiển thị để người dùng duyệt; nếu có quyền thực thi thì đẩy bước qua **bộ thực thi chung** (áp dụng đầy đủ BR-01–BR-09). |
| **Ngoại lệ / Phục hồi** | Áp dụng chính sách Internet và AI (xem mục 3.8 bên dưới): tắt online giữa chừng -> chặn mới, hủy kết nối đang chạy nếu có thể, tạm dừng bước phụ thuộc; mất mạng -> không báo thành công giả; bật lại -> không tự gửi lại yêu cầu tồn đọng chưa được phép. | AI trả kế hoạch vi phạm quyền hoặc yêu cầu gửi ảnh màn hình/tài liệu khi quyền gửi bị từ chối -> chặn gửi dữ liệu bị cấm, thông báo rõ quyền thiếu (MSG-06); nếu bị tắt quyền thực thi thì chỉ hiển thị kế hoạch dạng tham khảo. |
| **Hậu điều kiện** | Không có lưu lượng mạng trái phép từ thành phần kiểm soát khi Offline; mọi trạng thái gửi dở được giữ để đối chiếu. | AI không thể thao tác trực tiếp Windows ngoài bộ thực thi chung; dữ liệu cấm gửi không rời khỏi máy. |
| **Dữ liệu vào / ra** | **Vào:** Trạng thái công tắc, cấu hình connector, chứng chỉ/token (lưu bảo mật riêng). **Ra:** Trạng thái kết nối hiển thị, log chế độ online/offline. | **Vào:** Câu lệnh tự nhiên, ngữ cảnh được phép. **Ra:** Kế hoạch bước đề xuất, lệnh gọi bộ thực thi chung. |
| **Kiểm chứng quan sát được** | Theo dõi connector mẫu qua 4 pha (offline, tắt giữa chừng, mất mạng, bật lại) -> 0 yêu cầu mới khi offline, hủy kết nối khi tắt, tạm dừng bước phụ thuộc và 0 lần tự gửi lại ngoài quy tắc (AC-19/TC-19). | Cấp quyền thực thi nhưng từ chối quyền gửi tài liệu, sau đó thử ca chỉ cho đề xuất kế hoạch -> bước hợp lệ đi qua bộ thực thi chung, tài liệu bị từ chối không gửi đi, ca chỉ đề xuất không phát thao tác (AC-20/TC-20). |


#### 3.8. Chính sách Internet và AI

| Trạng thái | Hành vi |
|---|---|
| Offline mặc định | Không khởi tạo yêu cầu Internet từ thành phần do SATW kiểm soát. Website nội bộ chỉ được dùng theo cấu hình. Không thay đổi mạng Windows. |
| Bật Online | Chỉ mở dịch vụ đã chọn trên máy được phép. Không mặc nhiên cấp quyền gửi tài liệu hoặc ảnh. |
| Tắt Online khi đang chạy | Chặn yêu cầu mới, hủy kết nối khi có thể, dừng bước phụ thuộc mạng. Không thể thu hồi dữ liệu đã gửi thành công. |
| Mất mạng hoặc hết hạn mức | Lưu trạng thái, hiển thị lỗi, cho tiếp quản. Không tự gửi lại khi kết quả chưa rõ. |
| Bật lại | Kiểm tra quyền và trạng thái trước khi tiếp tục. Không tự phát lại hàng đợi gửi dữ liệu. |
| Đổi nhà cung cấp | Mặc định tắt chuyển tự động. Chỉ chuyển khi dịch vụ mới được phép nhận đúng loại dữ liệu và đáp ứng giới hạn chi phí. |

Web AI hỗ trợ người dùng tự đăng nhập và trao đổi nội dung với ChatGPT, Gemini hoặc Claude. Tài khoản trò chuyện không thay thế khóa API. Khi dùng API, chỉ kết nối dịch vụ có khả năng phù hợp và cấu hình hợp lệ. Mặc định chi phí cho phép bằng 0. Nếu không xác định được khả năng phát sinh phí thì không gọi API ở chế độ chỉ miễn phí.

#### 3.9. Luyện tập

Nhận câu hỏi từ văn bản, tệp, ảnh hoặc vùng màn hình được phép. Hỗ trợ một lựa chọn, nhiều lựa chọn, đúng/sai, điền khuyết và tự luận. Đối chiếu bằng nội dung đáp án thay vì chỉ lưu vị trí A/B/C/D.

| Chiến lược | Cách xử lý |
|---|---|
| AI First | AI trả lời trước. Khi thiếu căn cứ, tra cứu kho đã xác minh. |
| AI Verify | So sánh kết quả AI với kho. Nếu mâu thuẫn, hiển thị hai nguồn và chờ người dùng. Nếu kho không có dữ liệu, ghi rõ chưa đối chiếu và chờ xác nhận trước khi điền. |
| Knowledge Only | Chỉ tìm trong kho cục bộ. Không gọi AI. |

Khi cả AI và kho đều không có câu trả lời, hiển thị “AI không thể trả lời được. Vui lòng kiểm tra và tiếp quản.” Với Knowledge Only, hiển thị “Không tìm thấy đáp án trong kho.” Sau tiếp quản, kiểm tra lại câu hỏi và trạng thái đã điền.

Suggest chỉ hiển thị gợi ý. Manual điền và chờ người dùng nộp. Auto chỉ nộp khi nền tảng cho phép, người dùng đã bật quyền nộp, mọi câu đã được xử lý và không còn xung đột. Nếu trang hạn chế truy cập, dừng và thông báo. Không vượt hạn chế của hệ thống đích.

#### 3.10. Ma trận yêu cầu và điều kiện chấp nhận

Mỗi hàng quy định điều kiện cần kiểm tra. Liên kết UC của FR-21–34 là phân bổ của SRS. FR-21 áp dụng xuyên suốt các tình huống.

| FR | Thành phần | UC | Hành vi | Kiểm chứng |
|---|---|---|---|---|
| FR-01 | M02 | UC-01 | Tạo, đặt tên, mô tả, lưu, mở, sửa, sao chép và xóa quy trình. | UC-01 / TC-01. Lưu, mở lại và so sánh bước/tham số. Sửa bản sao độc lập, xóa bản mẫu thử và kiểm danh sách. |
| FR-02 | M01 | UC-01 | Ghi thao tác được hỗ trợ thành bước chỉnh sửa được. | UC-01 / TC-02. Ghi một lần mở ô và nhập, kiểm tra thứ tự bước rồi đổi giá trị trước khi phát lại. |
| FR-03 | M01, M02 | UC-01 | Thêm, xóa, đổi thứ tự, bật/tắt và nhóm bước, sửa tham số, tạo quy trình con. | UC-01 / TC-03. Sắp xếp lại hai bước, tắt một bước và gọi nhóm đã tách. Nhật ký phản ánh đúng các bước thực hiện. |
| FR-04 | M01, M04 | UC-01 | Di chuyển, click trái/phải, click đúp, kéo thả và cuộn. | UC-01 / TC-04. Chạy trên cửa sổ mẫu có tín hiệu quan sát cho từng thao tác, kiểm vị trí hoặc trạng thái sau thao tác. |
| FR-05 | M01, M04 | UC-01 | Nhập tiếng Việt, nhấn/thả phím và tổ hợp phím. | UC-01 / TC-05. Nhập `Hồ sơ thử` và phát tổ hợp đã cấu hình. Ô đích giữ đúng dấu, ứng dụng nhận đúng tổ hợp. |
| FR-06 | M03, M04 | UC-01, UC-03 | Mở ứng dụng, tìm/kích hoạt cửa sổ, chờ và kiểm tra ứng dụng đích. | UC-01, UC-03 / TC-06. Mở thêm cửa sổ tương tự và đóng cửa sổ đích. Bước báo lỗi hoặc chờ tới hạn, cửa sổ còn lại không nhận phím. |
| FR-07 | M04 | UC-01 | Xác định mục tiêu bằng selector, ảnh, OCR vùng màn hình hoặc tọa độ khi cần. | UC-01 / TC-07. Kiểm từng cách tìm với mục tiêu mẫu, thử mục tiêu biến mất và kiểm kết quả tìm hoặc lỗi có giải thích. |
| FR-08 | M02, M05 | UC-01 | Truyền biến và tham số, đọc/ghi Excel, CSV, JSON và tệp văn bản. | UC-01 / TC-08. Đọc, ánh xạ, ghi lại dữ liệu mẫu có tiếng Việt và trường rỗng, so sánh nội dung đầu ra theo định dạng. |
| FR-09 | M02 | UC-01 | Điều kiện, vòng lặp, chờ, thời hạn, thử lại có giới hạn và xử lý lỗi. | UC-01 / TC-09. Chạy ba lần cố định và ba dòng khác nhau, tạo lỗi quá hạn và đối chiếu nhánh xử lý cùng số lần thử. |
| FR-10 | M06 | UC-02 | Trích lớp chữ và OCR scan/ảnh trên tài liệu nhiều trang. | UC-02 / TC-10. Tắt Internet, xử lý PDF mẫu có trang chữ và trang scan, đối chiếu thứ tự trang và nội dung với bản gốc. |
| FR-11 | M06 | UC-02 | Hiện văn bản OCR cùng trang/vùng nguồn và cho phép sửa. | UC-02 / TC-11. Mở vùng chứa mã mẫu, sửa ký tự và kiểm dữ liệu chuyển sang bước sau. |
| FR-12 | M06 | UC-02 | Trích trường theo mẫu/quy tắc. | UC-02 / TC-12. Đưa một giá trị hợp lệ và một giá trị sai mẫu. Giá trị lỗi được đưa vào trạng thái chờ xem xét. |
| FR-13 | M03 | UC-01, UC-03 | Chạy từng bước/toàn bộ, tạm dừng, tiếp tục, hủy và dừng khẩn cấp. | UC-01, UC-03 / TC-13. Kiểm từng lệnh với workflow mẫu, quan sát bước kế tiếp, trạng thái cuối và kết quả đã ghi. |
| FR-14 | M03, M12 | UC-01–UC-03 | Hiện bước, tiến độ, dữ liệu, kết quả và lỗi. | UC-01–UC-03 / TC-14. Chạy một lô có bản ghi thành công và bản ghi lỗi, so tiến độ trên UI với trạng thái từng bản ghi. |
| FR-15 | M03, M04 | UC-03 | Cho phép tiếp quản và kiểm tra lại trước khi tiếp tục. | UC-03 / TC-15. Đổi cửa sổ và vị trí bản ghi lúc tạm dừng. Ứng dụng phát hiện sai lệch trước lần thao tác tiếp. |
| FR-16 | M03, M12 | UC-03 | Lưu kết quả từng bước/bản ghi, phục hồi từ điểm xác nhận. | UC-03 / TC-16. Ngắt sau khi ứng dụng đích nhận dữ liệu nhưng trước khi nhật ký xác nhận. Khi mở lại, bắt buộc đối chiếu trước lần ghi tiếp theo. |
| FR-17 | M02, M03 | UC-01 | Xếp hàng, chạy tuần tự và gọi quy trình con. | UC-01 / TC-17. Xếp hai công việc, một công việc gọi quy trình con. Thứ tự chạy và quan hệ cha/con hiện trong kết quả. |
| FR-18 | M02, M12 | UC-01 | Xuất/nhập gói có mô tả phụ thuộc và kiểm tra trước khi chạy. | UC-01 / TC-18. Nhập gói mẫu thiếu phụ thuộc rồi nhập lại với đủ phụ thuộc. Bản thiếu bị báo lỗi kiểm tra trước khi phát thao tác. |
| FR-19 | M08, M12 | UC-04 | Bật/tắt connector, hiển thị trạng thái được phép. | UC-04 / TC-19. Quan sát connector mẫu khi tắt giữa yêu cầu, mất mạng và bật lại. Không có yêu cầu mới trong chế độ offline hoặc gửi lại ngoài quy tắc. |
| FR-20 | M08, M09 | UC-04 | Nhận yêu cầu tự nhiên và đề xuất/thực thi bước qua bộ thực thi chung theo quyền. | UC-04 / TC-20. Quyền thực thi được cấp nhưng quyền gửi tài liệu bị từ chối. Kế hoạch hợp lệ đi qua bộ thực thi chung, tài liệu không được gửi. |
| FR-21 | M12 | UC-01–UC-08 | Dùng độc lập theo hồ sơ Windows. Không yêu cầu tài khoản SATW, RBAC hay máy thứ hai. | TC-30. Khởi động trên máy sạch không Internet, tạo và mở lại quy trình. |
| FR-22 | M05, M06 | UC-05 | Giữ bản gốc, phân loại và đổi tên bản làm việc theo mẫu. | TC-31. Nhập hai tệp cùng tên. Không ghi đè và truy được nguồn của từng bản. |
| FR-23 | M05, M06 | UC-05, UC-06 | Trích trường tùy chỉnh và tạo tài liệu theo mẫu. | TC-32. Dùng hai mẫu văn bản và hóa đơn. Trường thiếu được đánh dấu, không tự đặt hạn. |
| FR-24 | M05, M06 | UC-06 | Tổng hợp có căn cứ theo kỳ, phạm vi và đơn vị. Lưu danh sách bản ghi đóng góp. | TC-33. Loại trùng, không cộng số tồn nhiều kỳ, tính tỷ lệ từ tử số và mẫu số. Mẫu số bằng 0 phải báo chưa tính được. |
| FR-25 | M07 | UC-07 | Nhập, sửa, tìm, xuất và quản lý nguồn kiến thức. | TC-34. Nhập hai đáp án trái nhau. Giữ cả nguồn và yêu cầu xác minh. |
| FR-26 | M08 | UC-04, UC-07 | Hỗ trợ Web AI có người dùng chuyển nội dung, API miễn phí khi đủ điều kiện và API trả phí tự chọn. | TC-35. Hết hạn mức miễn phí thì dừng hoặc chuyển thủ công. Không phát sinh yêu cầu trả phí. |
| FR-27 | M08, M09 | UC-04, UC-07 | Tách quyền gửi văn bản, ảnh, tệp, quyền thực thi và quyền gửi kết quả cuối. | TC-36. Cho phép thực thi nhưng cấm ảnh. Không có ảnh trong yêu cầu đi. |
| FR-28 | M09, M02 | UC-04 | Cho xem, sửa và lưu kế hoạch AI. Kiểm tra phụ thuộc trước khi chạy offline. | TC-37. Kế hoạch còn bước gọi dịch vụ phải chỉ rõ bước bị chặn. |
| FR-29 | M10 | UC-07 | Hỗ trợ AI First, AI Verify và Knowledge Only. | TC-38. Kiểm tra thiếu đáp án, xung đột nguồn và đảo thứ tự lựa chọn. |
| FR-30 | M10, M03 | UC-07 | Hỗ trợ Suggest, Manual và Auto trên nền tảng cho phép. | TC-39. Manual dừng trước nộp. Auto dừng nếu thiếu quyền, thiếu đáp án hoặc kết quả lần nộp trước chưa rõ. |
| FR-31 | M11 | UC-08 | Quản lý hạn, lịch lặp và kích hoạt khi có tệp mới. | TC-40. Máy khóa thì việc cần giao diện chờ. Tác vụ xử lý tệp đủ điều kiện có thể chạy nền. |
| FR-32 | M03, M12 | UC-01, UC-08 | Chỉ một tác vụ điều khiển desktop tại một thời điểm. | TC-41. Xếp hai lịch trùng nhau. Tác vụ sau chờ và không giành chuột. |
| FR-33 | M12 | UC-05, UC-08 | Sao lưu, kiểm tra toàn vẹn và phục hồi dữ liệu cá nhân. | TC-42. Từ chối gói lỗi, giữ nguyên dữ liệu hiện hành. Thử phục hồi gói hợp lệ vào kho thử. |
| FR-34 | M04, M05 | UC-05 | Hỗ trợ email và website được phép qua bộ kết nối hoặc giao diện. | TC-43. Người dùng tự đăng nhập, tải một tệp mẫu. Khi phiên hết hạn, chuyển sang chờ người dùng. |

### 3.11. Ngoại lệ tích hợp v2

| Luồng | Ngoại lệ | Kết quả cần quan sát |
| --- | --- | --- |
| UC-05, FR-22–FR-23 | Tệp trùng tên hoặc thiếu hạn | Giữ hai bản gốc, phân biệt bản làm việc và chờ xác nhận trước khi tạo nhắc việc. |
| UC-06, FR-24 | Trùng dữ liệu, sai kỳ hoặc mẫu số bằng 0 | Giữ dấu vết nguồn, tách dòng cần kiểm, hiện tỷ lệ chưa tính được nếu mẫu số bằng 0. |
| UC-04/07, FR-25–FR-30 | Nguồn mâu thuẫn, thiếu quyền, hết hạn mức hoặc chưa rõ kết quả nộp | Chờ xác minh hoặc chuyển thủ công. Không tự trả phí hay tự nộp lại. |
| UC-08, FR-31–FR-32 | Máy khóa hoặc desktop đã có tác vụ | Việc cần giao diện chờ. Công việc xử lý tệp đủ điều kiện có thể chạy nền. |
| FR-33–FR-34 | Bản sao lưu lỗi hoặc phiên website/email hết hạn | Giữ kho hiện tại hoặc chờ người dùng đăng nhập lại. Đối chiếu trước khi lặp thao tác chưa rõ kết quả. |

### 3.12. Vận hành bản thử TXT hiện có

Bản thử WPF **Kiểm tra văn bản** đọc TXT UTF-8 và tạo kết quả riêng cho từng tệp. OCR, ghi/phát thao tác Windows, kho kiến thức, lịch và AI thuộc các phần cần kiểm chứng riêng của v2.

1. Trên Windows x64, kiểm quyền đọc tệp mẫu và quyền tạo thư mục kết quả. Từ gốc dự án mở PowerShell 7 và chạy `.\build.ps1 -Test` nếu cần dựng `bin\Automation.exe`. Script dùng trình biên dịch .NET Framework x64.
2. Mở `.\bin\Automation.exe`. Bấm **Chọn tệp TXT…**, chọn hai tệp giả UTF-8, mỗi tệp tối đa 16 MiB. Nhập cụm từ có trong một tệp, hoặc để trống để kiểm tra văn bản có nội dung. Tệp `.satw` lưu điều kiện tìm. Sau khi mở cấu hình, kiểm lại danh sách tệp hiện tại.
3. Bấm **Chạy và lưu…** và chọn tên thư mục kết quả mới. Trong lượt hiện tại có thể dùng **Tạm dừng**, **Tiếp tục** hoặc **Dừng**. Nếu tên đã tồn tại, chọn tên mới.
4. Kiểm `00001.txt`, `00002.txt` theo tên tệp gốc và trạng thái **Đạt** hoặc **Không đạt**. Giữ đầu ra và `progress.sqlite` để đối chiếu.
5. Nếu sai UTF-8, sửa mã hóa trên bản sao. Nếu lỗi quyền, kiểm quyền trên tệp và thư mục thử. Nếu ứng dụng yêu cầu đối chiếu trước khi chạy lại, kiểm các tệp đầu ra với danh sách nguồn rồi chỉ chạy lại phần cần xử lý trong thư mục mới. Khôi phục qua giao diện sau khi thoát ứng dụng cần kiểm chứng riêng.

Chỉ chọn tệp trên ổ cục bộ hoặc ổ tháo rời, tránh đường dẫn mạng và thư mục liên kết. Lưu cấu hình vào tệp .satw riêng. **Đã ghi** đếm kết quả được lưu, kể cả tệp có nhãn **Không đạt**. Khi hiện **Cần đối chiếu**, không thể tiếp tục. Chọn **Dừng**, kiểm tra đầu ra và chỉ tạo lượt mới cho những tệp xác minh chưa ghi. Nút **Dừng** không hoàn tác tệp đã lưu. Bản thử chỉ cho phép tác động ghi ở bước cuối mỗi bản ghi.

Hướng dẫn dựa trên `build.ps1`, `src/Bootstrap/App.xaml.cs`, `src/Presentation/Views/WorkflowsView.xaml` và `src/Infrastructure/TextBatchAdapter.cs`. Các bước đã được đối chiếu với mã nguồn.

## 4. Chất lượng và kiểm chứng

| Mã | Yêu cầu | Phép kiểm |
|---|---|---|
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
| NFR-12 | Không bắt buộc GPU, LLM, VLM, Embedding hoặc máy chủ AI cục bộ. | Kiểm tra bộ cài và chạy OCR bằng CPU khi ngắt mạng. |
| NFR-13 | Tiếng Việt Unicode xuyên suốt từ nguồn đến màn hình và tệp xuất. | Đối chiếu dấu tiếng Việt, ngày, số và mã có số 0 đầu. |
| NFR-14 | Cô lập nhà cung cấp AI với bộ thực thi và dữ liệu cá nhân. | Thay nhà cung cấp thử nghiệm, kiểm tra quyền và nhật ký không lộ khóa. |
| NFR-15 | Bảo vệ cấu hình và bản sao. Không đưa thông tin xác thực vào gói quy trình. | Kiểm tra gói xuất, nhật ký và khôi phục trên kho thử. |

## 5. Quy tắc và ngoại lệ

| Mã | Quy tắc | Ca kiểm |
|---|---|---|
| BR-01 | Dùng dữ liệu/API được cho phép hoặc đối tượng giao diện khi khả dụng. Dùng ảnh, OCR hoặc tọa độ khi phù hợp. | TC-07 |
| BR-02 | Kiểm đúng ứng dụng và cửa sổ trước khi phát thao tác. | TC-06 |
| BR-03 | Chờ theo trạng thái thực tế khi có thể và xử lý khi quá hạn. | TC-06, TC-09 |
| BR-04 | Kiểm phản hồi đích sau bước ghi quan trọng trước khi ghi nhận thành công. | TC-14, TC-16 |
| BR-05 | Thử lại trong giới hạn cấu hình, sau đó chuyển nhánh lỗi. | TC-09 |
| BR-06 | Đối chiếu kết quả chưa rõ trước khi ghi lại. | TC-16 |
| BR-07 | Chuyển trường OCR/trích xuất sai quy tắc cho người dùng xem xét. | TC-11, TC-12 |
| BR-08 | Sau tiếp quản, kiểm lại cửa sổ, dữ liệu và vị trí thực thi. | TC-15 |
| BR-09 | Khi dừng, hiển thị các thay đổi đã xác nhận ở đích và phần chưa rõ. | TC-13, TC-16 |
| BR-10 | Dừng khẩn cấp chặn bước mới, nhả các phím và nút chuột do SATW giữ. Không tự hoàn tác dữ liệu đã ghi. | TC-13, TC-16 |
| BR-11 | Mỗi bản ghi có khóa đối chiếu. Phân biệt chưa xử lý, đang chạy, đã xác nhận, chưa rõ kết quả, lỗi và chờ người dùng. | TC-16 |
| BR-12 | Không coi nội dung trong trang, tài liệu hay phản hồi AI là quyền mở rộng phạm vi thực thi. | TC-36 |
| BR-13 | Một công việc có thể gắn một quy trình và nhiều lần chạy. Hạn hoàn thành độc lập với lịch chạy. | TC-40 |

#### 5.2. Danh mục thông báo hệ thống đề xuất — System Messages (MSG-01–MSG-06)

Các mã thông báo dưới đây là **đề xuất chuẩn hóa** phục vụ thiết kế UX tiếng Việt và kịch bản kiểm thử tự động/UAT:

| Mã | Tình huống kích hoạt | Nội dung thông tin & hành động điều hướng bắt buộc |
| --- | --- | --- |
| **MSG-01** | Sai, mất cửa sổ đích hoặc sai lệch sau tiếp quản (BR-02, BR-08) | Nêu rõ tên ứng dụng/cửa sổ kỳ vọng, bước đang dừng và lý do sai lệch; hướng dẫn người vận hành đưa đúng cửa sổ/bản ghi lên trước khi bấm Tiếp tục. |
| **MSG-02** | Quá thời hạn chờ hoặc hết số lần thử lại (BR-03, BR-05) | Nêu điều kiện chờ không thỏa, số bước, số lần đã thử tối đa và trạng thái chuyển sang nhánh lỗi hoặc tạm dừng. |
| **MSG-03** | Trường OCR thiếu hoặc sai quy tắc (BR-07) | Nêu tên trường, mã lỗi quy tắc, số trang/tệp nguồn và mở thẳng `SCR-03 Quan sát` tại đúng vùng nguồn để soát sửa. |
| **MSG-04** | Chưa rõ kết quả ghi tại đích hoặc mất mạng quanh bước gửi (BR-06) | Hiển thị mã bản ghi, khóa đối chiếu, bằng chứng đã thu thập được; chặn chạy đè tự động và yêu cầu người vận hành đối chiếu tại đích trước khi xác nhận. |
| **MSG-05** | Gói chia sẻ thiếu phụ thuộc hoặc sai phiên bản (FR-18) | Liệt kê chính xác tên ứng dụng, mô hình OCR, thư viện hoặc phiên bản còn thiếu và khóa nút chạy cho đến khi đủ điều kiện. |
| **MSG-06** | Tắt Online, mất Internet hoặc thiếu quyền AI/gửi dữ liệu (mục 3.8, FR-19–20) | Nêu rõ trạng thái kết nối hiện tại, quyền còn thiếu (quyền thực thi vs. quyền gửi ảnh/tài liệu) và các bước đang tạm dừng; không hiển thị trạng thái thành công giả. |


### 5.3. Quyết định

| Mã | Quyết định hoặc việc cần chốt |
|---|---|
| DEC-01 | Dùng SATW · Trợ lý tự động hóa máy tính trong bộ tài liệu v2.0. |
| DEC-02 | Windows/CPU/quyền/DPI/đa màn hình. Ma trận đích cần chốt trước chạy TC-21/25/27. |
| DEC-03 | Ứng dụng đích, workflow đại diện, khóa đối chiếu và tiêu chí bằng chứng đã ghi/chưa ghi. Cần cho FR-06/07/16. |
| DEC-04 | Bộ PDF/ảnh, danh sách trường, quy tắc và cách xử lý trang lỗi trong lô. Cần cho FR-10–12. |
| DEC-05 | FR-31 thuộc P2. Khi khóa máy, tác vụ UI phải chờ. Cần chốt cách xử lý lịch bị lỡ và tệp chưa ghi xong. |
| DEC-06 | Danh sách connector/AI, quyền gửi loại dữ liệu, hành vi idempotency và phạm vi plugin/script/trình duyệt/tiến trình con. Cần cho FR-19/20. |
| DEC-07 | Quyền màn hình và dữ liệu, lưu, xóa và thời hạn lưu ảnh/OCR/log. Cần trước khi vận hành với dữ liệu thực. |
| DEC-08 | RAM đỉnh, tốc độ và độ chính xác OCR trước sửa, độ trễ UI/dừng và quy mô lô đo trên máy và bộ mẫu đã chọn. |
| DEC-09 | FR-17 và FR-18 thuộc phạm vi. Chốt phiên bản phát hành sau khi kiểm hàng đợi và gói thiếu phụ thuộc. |

Chốt máy thử tối thiểu, bản Windows, quyền cài, DPI, số màn hình, ứng dụng đích, bộ mẫu tiếng Việt và đáp án chuẩn. Đo RAM cao nhất, thời gian mỗi trang, tỷ lệ đúng theo trường, thời gian dừng, số bản ghi trùng và số kết quả chưa xác định. Ghi số đo trước khi đặt ngưỡng cam kết.

Mỗi ca kiểm tra lưu phiên bản ứng dụng, dữ liệu thử, kết quả mong đợi, kết quả thực tế, bằng chứng và trạng thái. Chỉ công nhận hoàn tất sau khi chạy thử. Tài liệu này chưa xác nhận tương thích OpenRPA, hiệu năng hoặc kết quả nghiệm thu.
