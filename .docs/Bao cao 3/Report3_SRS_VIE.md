# BÁO CÁO DỰ ÁN — REPORT 3

# ĐẶC TẢ YÊU CẦU PHẦN MỀM (SOFTWARE REQUIREMENTS SPECIFICATION — SRS)

**Phần mềm tự động hóa công việc trên Windows**  
Tên làm việc: *Trợ lý tự động hóa máy tính* (tên tiếng Anh tham chiếu ở Báo cáo 1: *Software for Automating Tasks on Windows — SATW*; tên chính thức và tên viết tắt thuộc **DEC-01**).

| Thông tin | Nội dung |
| --- | --- |
| Mã dự án / đơn vị triển khai | Chờ xác nhận |
| Loại sản phẩm | Ứng dụng desktop Windows, phát triển theo hướng tùy biến OpenRPA |
| Phiên bản | 1.0 (dự thảo, chờ duyệt) — Đặc tả chi tiết FR-01–FR-20, chính sách I.8 và bộ 4 sơ đồ UML |
| Ngày lập / cập nhật | 11/12/2026 |
| Người phụ trách / người duyệt | Chờ phân công |
| Trạng thái kiểm chứng | Dự án đang ở bước xác định yêu cầu và chuẩn bị kiểm chứng kỹ thuật. Chưa ghi nhận lần build OpenRPA, phép đo OCR/hiệu năng hoặc kết quả chạy TC/AC nào. |

---

## Mục lục

- [Danh mục sơ đồ UML và hình minh họa](#danh-mục-sơ-đồ-uml-và-hình-minh-họa)
- [I. Lịch sử thay đổi — Record of Changes](#i-lịch-sử-thay-đổi--record-of-changes)
- [II. Đặc tả yêu cầu phần mềm — Software Requirements Specification](#ii-đặc-tả-yêu-cầu-phần-mềm--software-requirements-specification)
  - [1. Yêu cầu tổng quan — Overall Requirements](#1-yêu-cầu-tổng-quan--overall-requirements)
    - [1.0. Cơ sở yêu cầu và phân loại trạng thái quyết định](#10-cơ-sở-yêu-cầu-và-phân-loại-trạng-thái-quyết-định)
    - [1.1. Sơ đồ ngữ cảnh hệ thống — Context Diagram](#11-sơ-đồ-ngữ-cảnh-hệ-thống--context-diagram)
    - [1.2. Các luồng nghiệp vụ chính — Main Workflows](#12-các-luồng-nghiệp-vụ-chính--main-workflows)
    - [1.3. Yêu cầu người dùng và sơ đồ Use Case — User Requirements](#13-yêu-cầu-người-dùng-và-sơ-đồ-use-case--user-requirements)
    - [1.4. Chức năng hệ thống và phân quyền màn hình — System Functionalities](#14-chức-năng-hệ-thống-và-phân-quyền-màn-hình--system-functionalities)
    - [1.5. Mô hình dữ liệu khái niệm (Domain Class Diagram) và phạm vi ERD](#15-mô-hình-dữ-liệu-khái-niệm-domain-class-diagram-và-phạm-vi-erd)
  - [2. Đặc tả chi tiết Use Case — Use Case Specifications](#2-đặc-tả-chi-tiết-use-case--use-case-specifications)
  - [3. Yêu cầu chức năng chi tiết — Functional Requirements (FR-01–FR-20)](#3-yêu-cầu-chức-năng-chi-tiết--functional-requirements-fr-01fr-20)
    - [3.1. Nhóm 1 — Quản lý, ghi và thiết kế quy trình (FR-01–FR-03)](#31-nhóm-1--quản-lý-ghi-và-thiết-kế-quy-trình-fr-01fr-03)
    - [3.2. Nhóm 2 — Thao tác và nhận diện mục tiêu Windows (FR-04–FR-07)](#32-nhóm-2--thao-tác-và-nhận-diện-mục-tiêu-windows-fr-04fr-07)
    - [3.3. Nhóm 3 — Dữ liệu, biến và luồng xử lý (FR-08–FR-09)](#33-nhóm-3--dữ-liệu-biến-và-luồng-xử-lý-fr-08fr-09)
    - [3.4. Nhóm 4 — Xử lý PDF/ảnh, OCR local và trích xuất trường (FR-10–FR-12)](#34-nhóm-4--xử-lý-pdfảnh-ocr-local-và-trích-xuất-trường-fr-10fr-12)
    - [3.5. Nhóm 5 — Thực thi, giám sát, tiếp quản và phục hồi (FR-13–FR-16)](#35-nhóm-5--thực-thi-giám-sát-tiếp-quản-và-phục-hồi-fr-13fr-16)
    - [3.6. Nhóm 6 — Nhiều công việc và chia sẻ gói quy trình (FR-17–FR-18)](#36-nhóm-6--nhiều-công-việc-và-chia-sẻ-gói-quy-trình-fr-17fr-18)
    - [3.7. Nhóm 7 — Chế độ Online và AI Online có kiểm soát (FR-19–FR-20)](#37-nhóm-7--chế-độ-online-và-ai-online-có-kiểm-soát-fr-19fr-20)
    - [3.8. Chính sách bắt buộc về Offline / Online (Mục I.8) và hợp đồng trạng thái phiên/bản ghi](#38-chính-sách-bắt-buộc-về-offline--online-mục-i8-và-hợp-đồng-trạng-thái-phiênbản-ghi)
    - [3.9. Chức năng ngoài phạm vi bản đầu và ma trận truy vết FR–UC–BR–AC](#39-chức-năng-ngoài-phạm-vi-bản-đầu-và-ma-trận-truy-vết-frucbrac)
  - [4. Yêu cầu phi chức năng — Non-Functional Requirements (NFR-01–NFR-11)](#4-yêu-cầu-phi-chức-năng--non-functional-requirements-nfr-01nfr-11)
  - [5. Phụ lục yêu cầu — Requirement Appendix](#5-phụ-lục-yêu-cầu--requirement-appendix)
    - [5.1. Danh mục quy tắc nghiệp vụ — Business Rules (BR-01–BR-09)](#51-danh-mục-quy-tắc-nghiệp-vụ--business-rules-br-01br-09)
    - [5.2. Danh mục thông báo hệ thống đề xuất — System Messages (MSG-01–MSG-06)](#52-danh-mục-thông-báo-hệ-thống-đề-xuất--system-messages-msg-01msg-06)
    - [5.3. Điểm mở cần chốt trước khi khóa thiết kế (DEC-01–DEC-09)](#53-điểm-mở-cần-chốt-trước-khi-khóa-thiết-kế-dec-01dec-09)
    - [5.4. Tiêu chí nghiệm thu nền tảng (Mục I.11) và bộ ca kiểm chứng AC/TC-01–20](#54-tiêu-chí-nghiệm-thu-nền-tảng-mục-i11-và-bộ-ca-kiểm-chứng-actc-0120)
- [Tài liệu tham khảo](#tài-liệu-tham-khảo)

---

## Danh mục sơ đồ UML và hình minh họa

Tệp nguồn draw.io đa trang [UML.drawio](diagrams/UML.drawio) chứa đầy đủ 4 sơ đồ UML chuẩn tiếng Việt (**Use Case**, **Activity**, **Sequence**, **Class**) được khởi tạo và chuẩn hóa cấu trúc từ Draw.io MCP; các tệp `.svg` trong [diagrams/](diagrams/) là bản xuất trực tiếp để hiển thị trong báo cáo.

| Hình | Mục | Loại sơ đồ | Nội dung và tệp nguồn |
| --- | --- | --- | --- |
| Hình 1 | 1.1 | Ngữ cảnh (Mermaid) | Ranh giới desktop Windows, tệp local, ứng dụng đích và dịch vụ online |
| Hình 2 | 1.2 | Luồng nghiệp vụ (Mermaid) | Chu trình nạp bản ghi, xác minh cửa sổ, kiểm kết quả đích và đối chiếu |
| Hình 3 | 1.3.3 | **UML Use Case** | [use-case.svg](diagrams/use-case.svg) — Tác nhân, ranh giới hệ thống SATW, UC-01–UC-04, `«include»` / `«extend»` |
| Hình 4 | 1.4.1 | Luồng màn hình (Mermaid) | Điều hướng SCR-01–SCR-06 và điều kiện mở trợ lý online |
| Hình 5 | 1.5 | **UML Class (Miền)** | [class.svg](diagrams/class.svg) — 9 lớp miền nghiệp vụ cốt lõi và bội số (không thay cho ERD vật lý ở SDS) |
| Hình 6 | 2.2 | **UML Activity (Swimlane)** | [activity.svg](diagrams/activity.svg) — Luồng thực thi 4 làn có OCR local, soát trường, tiếp quản và tắt online |
| Hình 7 | 2.3 | **UML Sequence** | [sequence.svg](diagrams/sequence.svg) — Tương tác 7 thành phần (Người dùng, UI WPF, Bộ thực thi, OCR/Tài liệu, Ứng dụng đích, SQLite Nhật ký, AI Online) |

> **Lưu ý về tình trạng trực quan:** Các sơ đồ phản ánh đặc tả mục tiêu từ nguồn yêu cầu hiện hành. Ảnh chụp màn hình giao diện demo chưa có vì chưa thực hiện PoC/build giao diện WPF.

---

## I. Lịch sử thay đổi — Record of Changes

| Ngày | Phiên bản | Loại | Nội dung |
| --- | --- | --- | --- |
| 11/12/2026 | 0.1 | A | Đặc tả 20 FR, 9 BR và 11 NFR; kế thừa mã UC và TC từ Báo cáo 1, bổ sung AC tương ứng. |
| 11/12/2026 | 0.2 | M | Bổ sung 4 sơ đồ UML cơ bản và làm rõ ranh giới ERD khái niệm với SDS. |
| 11/12/2026 | 1.0 | M | Nâng cấp toàn diện đặc tả chi tiết FR-01–FR-20 (7 thuộc tính chuẩn cho từng yêu cầu), chuẩn hóa chính sách Offline/Online (Mục I.8), tách rạch ròi Quyết định đã chốt / Đề xuất kỹ thuật / Điểm mở (DEC-01–09), và hoàn thiện bộ 4 sơ đồ UML chuẩn tiếng Việt trong `UML.drawio` cùng 4 tệp `.svg`. |

Quy ước: **A** thêm mới, **M** sửa đổi, **D** xóa.

---

## II. Đặc tả yêu cầu phần mềm — Software Requirements Specification

### 1. Yêu cầu tổng quan — Overall Requirements

#### 1.0. Cơ sở yêu cầu và phân loại trạng thái quyết định

Phần mềm hướng tới giải quyết nhu cầu giảm thao tác thủ công lặp lại trên Windows (OBJ-01–OBJ-07): người dùng ghi lại thao tác mẫu, chỉnh sửa thành quy trình có tham số và vòng lặp, đọc văn bản từ PDF/ảnh scan tại máy, đối chiếu trường dữ liệu trước khi nhập vào ứng dụng đích, và quan sát/tạm dừng/tiếp quản an toàn khi có gián đoạn.

Để tránh nhầm lẫn giữa phần đã khóa, phương án đề xuất và phần còn phụ thuộc khảo sát/PoC, tài liệu phân tách rõ 3 trạng thái căn cứ theo [Yêu cầu phần mềm](../Yeu%20cau%20phan%20mem.md) và [Ngữ cảnh dự án](../PROJECT_CONTEXT.md):

| Phân loại | Nội dung cụ thể từ nguồn sự thật | Ràng buộc áp dụng trong SRS |
| --- | --- | --- |
| **Quyết định đã chốt** | (1) Ứng dụng desktop Windows riêng, phát triển theo hướng tùy biến OpenRPA (Pulover là tham chiếu trải nghiệm macro); (2) Offline là nền tảng, chức năng cốt lõi không phụ thuộc Internet; (3) OCR xử lý local với đầy đủ thư viện và mô hình đóng gói sẵn; (4) Giao diện kiểu Computer Use offline vận hành theo quy trình đã thiết lập; (5) AI tự quyết định thao tác chỉ chạy trên máy được phép, khi bật công tắc online và đã cấu hình dịch vụ; (6) Công tắc online thuộc ứng dụng, không bật/tắt mạng Windows; (7) Hoàn thiện nền tảng offline trước, bổ sung AI online sau. | Không thiết kế luồng cốt lõi phụ thuộc cloud/đăng nhập; mọi bước AI thực thi đều đi qua bộ thực thi chung và kiểm quyền độc lập. |
| **Đề xuất kỹ thuật** | (1) Ngôn ngữ **C#**, giao diện **WPF + XAML** theo **MVVM** (giao diện tiếng Việt, panel thu gọn/di chuyển được); (2) Kế thừa **OpenRPA** (nguồn ghi nhận bản tham khảo dùng `net462` — .NET Framework 4.6.2 và `System.Activities`; đánh giá `.NET Framework 4.8` hoặc tách tiến trình sau kiểm chứng); (3) **PdfPig** (đọc lớp chữ PDF), **PDFium** (render trang scan), **Tesseract** (mô hình `vie`/`eng`), **ClosedXML** (`.xlsx`/`.xlsm`), **SQLite** (lịch sử, tiến độ, cấu hình), **JSON** (tham số, gói trao đổi), **HTTPS** (AI/connector online), **Inno Setup** (đóng gói offline); (4) Giới hạn 1 tác vụ phát chuột/phím tại một thời điểm trên một desktop; (5) Bổ sung AutoHotkey hoặc Python chỉ khi có nhu cầu đã kiểm chứng. | Chỉ coi là định hướng triển khai cần xác nhận qua PoC M3; không khóa cứng phiên bản NuGet/wrapper trong SRS. |
| **Điểm mở cần chốt** | Tên chính thức & viết tắt (**DEC-01**); ma trận Windows, cấu hình, quyền cài, DPI/đa màn hình (**DEC-02**); 2–3 quy trình & ứng dụng đích thực tế kèm khóa đối chiếu (**DEC-03**); bộ PDF/ảnh mẫu và trường trích (**DEC-04**); nhu cầu lập lịch/khóa máy/vắng người (**DEC-05**); danh sách connector, nhà cung cấp AI, quyền gửi dữ liệu và phạm vi kiểm soát plugin/script/trình duyệt/tiến trình con (**DEC-06**); phân quyền, lưu/xóa ảnh/OCR và nhật ký (**DEC-07**); ngưỡng RAM, tốc độ OCR, độ chính xác, thời gian dừng và quy mô lô (**DEC-08**); phân kỳ phát hành FR-17–FR-18 (**DEC-09**). | Không bịa đặt ngưỡng số liệu chưa đo; giữ tham chiếu DEC tại các tiêu chí kiểm chứng phụ thuộc. |

Phân kỳ phạm vi theo mục I.10 nguồn và Báo cáo 2:

| Đợt phát triển | Phạm vi yêu cầu | Điều kiện cổng kiểm soát |
| --- | --- | --- |
| **Đợt 0 — Kiểm chứng kỹ thuật (M3)** | Build đúng commit OpenRPA, chạy độc lập, ghi/phát trên cửa sổ mẫu, thử panel/focus/DPI, đọc lớp chữ & OCR bộ mẫu nhỏ, thử cài offline. | Xác định commit, runtime, wrapper PDFium/Tesseract và khả năng tùy biến UI. |
| **Đợt 1 — Bản offline đầu tiên (M4–M6)** | FR-01–FR-09 và FR-13–FR-16, BR-01–BR-06, BR-08–BR-09, NFR-01–NFR-11 (phạm vi offline). | Chốt DEC-02, DEC-03 và phần lưu nhật ký/quyền tại DEC-07. |
| **Đợt 2 — Mở rộng tài liệu** | FR-10–FR-12, BR-07 và phần OCR vùng màn hình của FR-07. | Chốt DEC-04 và ngưỡng OCR/hiệu năng tại DEC-08. |
| **Hàng đợi & gói chia sẻ** | FR-17 và FR-18. | Chốt phân kỳ tại DEC-09 (có thể vào Đợt 1 hoặc Đợt 2/riêng). |
| **Đợt 3 — Mở rộng online** | FR-19–FR-20 và toàn bộ chính sách Mục I.8. | Chốt DEC-06 và phần quyền/dữ liệu gửi đi tại DEC-07. |

#### 1.1. Sơ đồ ngữ cảnh hệ thống — Context Diagram

```mermaid
flowchart TD
    U["Người dùng (Thiết kế / Vận hành / Quản trị)"] -->|Thiết lập, điều khiển, soát OCR, tiếp quản| S["Hệ thống Trợ lý tự động hóa máy tính (SATW)"]
    S -->|Tiến độ, trạng thái, vùng nguồn OCR, cảnh báo đối chiếu| U
    D["Hệ thống tệp & SQLite cục bộ"] <-->|Đọc/ghi Excel, CSV, JSON, PDF/ảnh, gói & nhật ký theo quyền| S
    S <-->|Kiểm tra cửa sổ, phát chuột/phím, xác minh phản hồi| W["Ứng dụng Windows đích"]
    S <-->|Chỉ qua HTTPS khi bật công tắc & đủ quyền| O["Dịch vụ AI / Connector Online"]
```

*Hình 1. Ranh giới hệ thống trên Windows desktop, kho dữ liệu cục bộ và dịch vụ online.*

| Thực thể ngoài | Dữ liệu trao đổi và trách nhiệm biên |
| --- | --- |
| **Người dùng** | Cung cấp quy trình, tham số, dữ liệu nguồn; xác nhận/sửa trường OCR sai quy tắc; thực hiện tiếp quản thủ công và đối chiếu trạng thái đích khi có gián đoạn. |
| **Hệ thống tệp & SQLite cục bộ** | Cung cấp tệp bảng tính (`.xlsx`, `.xlsm`, CSV), JSON, văn bản, PDF/ảnh và gói chia sẻ; lưu trữ workflow, ảnh/tài liệu tham chiếu, lịch sử chạy và trạng thái bản ghi theo quyền truy cập được cấp. |
| **Ứng dụng Windows đích** | Nhận thao tác UI Automation/Win32/chuột/phím hoặc dữ liệu hợp lệ; trả về trạng thái cửa sổ, điều khiển hoặc giá trị phản hồi để làm căn cứ kiểm tra bước ghi (BR-04). |
| **Dịch vụ AI / Connector Online** | Chỉ tiếp nhận yêu cầu ngôn ngữ tự nhiên hoặc dữ liệu nghiệp vụ được phép khi công tắc online bật và đúng quyền (Mục I.8); phản hồi từ mạng có thể rơi vào trạng thái chưa xác định khi đứt kết nối. |

#### 1.2. Các luồng nghiệp vụ chính — Main Workflows

Luồng nghiệp vụ cốt lõi xử lý theo từng bản ghi (một dòng Excel/CSV hoặc một bộ trường đã soát từ tài liệu PDF/ảnh). Trước khi phát bất kỳ thao tác nào lên giao diện đích, hệ thống phải xác minh đúng ứng dụng, cửa sổ và mục tiêu (BR-02). Sau thao tác ghi quan trọng, hệ thống kiểm tra phản hồi tại đích (BR-04) để phân loại dứt khoát bản ghi sang **Đã xác nhận**, **Thử lại có giới hạn** (BR-05) hoặc **Chờ đối chiếu** (BR-06).

```mermaid
flowchart TD
    A["Nạp dòng dữ liệu hoặc bộ trường đã soát"] --> B["Xác minh ứng dụng, cửa sổ & mục tiêu (BR-02)"]
    B --> C{"Đủ điều kiện?"}
    C -->|Có| D["Phát thao tác & chờ theo trạng thái (BR-03)"]
    C -->|Chưa| E["Tạm dừng / Tiếp quản thủ công (FR-15)"]
    E -->|Kiểm lại cửa sổ, dữ liệu, bước (BR-08)| B
    D --> F{"Kết quả ghi tại đích (BR-04)"}
    F -->|Đã lưu| G["Ghi xác nhận SQLite & qua bản ghi kế"]
    F -->|Chưa lưu| H["Áp dụng giới hạn thử lại (BR-05)"]
    F -->|Chưa rõ| I["Giữ Chờ đối chiếu & lưu bằng chứng (BR-06)"]
    H -->|Còn lượt| B
    H -->|Hết lượt| J["Chuyển nhánh lỗi & báo cáo"]
    I -->|Người dùng đối chiếu đích| F
```

*Hình 2. Chu trình nghiệp vụ xử lý bản ghi, kiểm tra kết quả tại đích và tiếp quản.*

#### 1.3. Yêu cầu người dùng và sơ đồ Use Case — User Requirements

##### 1.3.1. Vai trò người dùng và thành phần nội bộ

| Vai trò / Tác nhân | Trách nhiệm nghiệp vụ và giới hạn |
| --- | --- |
| **Người thiết kế** | Ghi thao tác mẫu, chỉnh sửa bước, thay giá trị cố định bằng tham số, cấu hình selector/nhận diện, điều kiện chờ, vòng lặp, phép kiểm sau ghi, quy trình con và xuất gói chia sẻ (FR-01–FR-03, FR-07–FR-09, FR-18). |
| **Người vận hành** | Mở quy trình, nạp tệp đầu vào hoặc hồ sơ PDF/ảnh, chạy từng bước hoặc hàng loạt, soát/sửa trường OCR sai quy tắc, theo dõi tiến độ, tạm dừng/tiếp quản, đối chiếu bản ghi chưa rõ và gọi trợ lý AI khi được phép (FR-10–FR-17, FR-19–FR-20). |
| **Quản trị môi trường / dữ liệu** | Xác định máy Windows hỗ trợ, quyền đọc/ghi tệp, chính sách lưu/xóa ảnh và nhật ký, danh sách connector được phép, nhà cung cấp AI và loại dữ liệu được phép gửi ra ngoài (DEC-02, DEC-06, DEC-07). |
| **Ứng dụng Windows đích** *(Tác nhân phụ)* | Hệ thống bên ngoài tiếp nhận thao tác và phản hồi trạng thái. |
| **Dịch vụ AI / Connector Online** *(Tác nhân phụ)* | Hệ thống bên ngoài xử lý yêu cầu tự nhiên hoặc tích hợp qua HTTPS khi công tắc bật và đủ quyền. |

> Một người dùng có thể kiêm nhiệm **Người thiết kế** và **Người vận hành**. Cơ chế tài khoản, đăng nhập nội bộ hay phân quyền chi tiết cấp hệ điều hành/ứng dụng chờ chốt tại **DEC-07**.

##### 1.3.2. Danh sách Use Case tổng hợp

| Mã UC | Tên Use Case | Tác nhân chính | FR liên quan | BR / Chính sách trọng tâm |
| --- | --- | --- | --- | --- |
| **UC-01** | Quản lý, ghi, cấu hình và chạy quy trình theo dòng | Người thiết kế, Người vận hành | FR-01–FR-09, FR-13–FR-14, FR-17–FR-18 | BR-01–BR-05 |
| **UC-02** | Đọc PDF/ảnh, OCR local, soát trường và chuyển sang bước nhập | Người vận hành | FR-10–FR-12, FR-14 | BR-07 |
| **UC-03** | Tiếp quản thủ công, đối chiếu bản ghi và phục hồi sau gián đoạn | Người vận hành | FR-06, FR-13–FR-16 | BR-02, BR-04, BR-06, BR-08, BR-09 |
| **UC-04** | Thực hiện tác vụ online và AI có kiểm soát | Người vận hành, Quản trị môi trường/dữ liệu | FR-19–FR-20 | Mục I.8, BR-01, BR-02, BR-06 |

##### 1.3.3. Sơ đồ Use Case (UML)

![Hình 3. Sơ đồ Use Case — Trợ lý tự động hóa máy tính (SATW)](diagrams/use-case.svg)

*Hình 3. Sơ đồ Use Case UML (tệp nguồn: [UML.drawio](diagrams/UML.drawio) — trang `Use Case`, bản xuất: [use-case.svg](diagrams/use-case.svg)).*

Mô tả quan hệ trong sơ đồ:
- **«include» từ UC-01 và UC-03 tới *Xác minh cửa sổ & đối chiếu đích***: Mọi lượt phát thao tác và phục hồi đều bắt buộc qua bước kiểm tra đúng ứng dụng/cửa sổ (BR-02) và đối chiếu phản hồi sau ghi (BR-04, BR-06).
- **«extend» từ *Sửa trường OCR theo vùng nguồn* vào UC-02**: Chỉ kích hoạt mở rộng khi có trường OCR/trích xuất bị thiếu hoặc không đạt quy tắc kiểm tra (FR-11, BR-07).
- **«include» từ UC-04 tới *Kiểm tra công tắc & quyền gửi***: Mọi yêu cầu tới Dịch vụ AI hoặc Connector Online đều bắt buộc qua bước kiểm công tắc ứng dụng, quyền thực thi và quyền gửi dữ liệu tách biệt (FR-19, Mục I.8).

#### 1.4. Chức năng hệ thống và phân quyền màn hình — System Functionalities

##### 1.4.1. Luồng màn hình ứng dụng (Screens Flow)

```mermaid
flowchart TD
    W["SCR-01 Công việc<br/>(Danh sách quy trình, hàng đợi, gói, lịch sử)"] --> D["SCR-02 Thiết kế<br/>(Ghi, sửa bước, tham số, vòng lặp, nhánh lỗi)"]
    W --> C["SCR-04 Điều khiển<br/>(Chạy từng bước/lô, Tạm dừng, Tiếp tục, Hủy, Dừng khẩn cấp)"]
    D -->|Chạy thử| C
    C --> O["SCR-03 Quan sát<br/>(Xem trang/vùng OCR, sửa trường, tô sáng mục tiêu)"]
    O -->|Xác nhận trường / Tiếp quản xong| C
    C --> R["SCR-05 Kết quả<br/>(Tiến độ, lỗi, bản ghi đã xác nhận / chờ đối chiếu)"]
    W -->|Công tắc Online bật & được phép| A["SCR-06 Trợ lý online<br/>(Yêu cầu tự nhiên, kế hoạch, quyền gửi dữ liệu)"]
    A -->|Đẩy bước qua bộ thực thi chung| C
```

*Hình 4. Luồng chuyển đổi giữa 6 khu vực màn hình SCR-01–SCR-06.*

##### 1.4.2. Ma trận phân quyền và hành vi màn hình (Screen Authorization)

Giao diện đề xuất bằng tiếng Việt (WPF/XAML theo MVVM). Bảng điều khiển (`SCR-04 Điều khiển`) phải hỗ trợ thu gọn hoặc di chuyển vị trí để không che khuất vùng thao tác, không làm sai lệch tọa độ hay cướp focus của cửa sổ đích.

| Mã màn hình | Đối tượng & điều kiện truy cập | Chức năng & ràng buộc hiển thị |
| --- | --- | --- |
| **SCR-01 Công việc** | Người thiết kế hoặc Người vận hành | Tìm kiếm, mở, sao chép, xóa quy trình; quản lý hàng đợi (FR-17) và xuất/nhập gói (FR-18); xem lịch sử phiên chạy. Sửa/xóa workflow phụ thuộc chính sách phân quyền tại **DEC-07**. |
| **SCR-02 Thiết kế** | Người thiết kế (có quyền chỉnh sửa workflow) | Bật/tắt chế độ ghi thao tác (FR-02); thêm, xóa, sắp xếp, nhóm bước, tạo quy trình con; cấu hình selector/ảnh/OCR/tọa độ, biến/tham số, vòng lặp, timeout và nhánh lỗi (FR-03–FR-09). |
| **SCR-03 Quan sát** | Người vận hành (có quyền xem tài liệu đầu vào) | Hiển thị song song trang PDF/ảnh gốc, vùng nguồn được khoanh vùng và giá trị OCR trích được để sửa trước khi nhập (FR-11, BR-07); hiển thị lớp phủ tô sáng mục tiêu đang thao tác trên desktop. |
| **SCR-04 Điều khiển** | Người vận hành (có quyền thực thi) | Chạy từng bước, chạy toàn bộ, tạm dừng, tiếp tục, hủy, dừng khẩn cấp (FR-13); cho phép thu gọn/kéo vị trí panel; kích hoạt kiểm tra lại trạng thái khi tiếp tục sau tiếp quản (FR-15, BR-08). |
| **SCR-05 Kết quả** | Người dùng có quyền theo dõi phiên chạy | Hiển thị bước hiện tại, dữ liệu đang chạy, tổng hợp tiến độ theo 3 trạng thái (**Hoàn thành**, **Lỗi**, **Chờ đối chiếu**), log sự kiện đã lọc bí mật (NFR-02) và tác động đã quan sát tại đích (BR-09). |
| **SCR-06 Trợ lý online** | Máy được phép + Công tắc Online bật + Có quyền AI/gửi dữ liệu | Hiển thị rõ trạng thái công tắc và quyền hiện hành. Khi **Offline**, không được phép tạo cảm giác AI đang hoạt động mà phải dẫn hướng người dùng về quy trình, tham số và công cụ offline sẵn có (Mục I.6 nguồn). |

##### 1.4.3. Các chức năng phi giao diện (Non-UI Functions)

- **Bộ ghi (Recorder):** Chuyển thao tác chuột/bàn phím/cửa sổ được hỗ trợ thành chuỗi bước có cấu trúc chỉnh sửa được.
- **Bộ thực thi Workflow (Workflow Engine):** Đánh giá biến, điều kiện, vòng lặp, chờ trạng thái có thời hạn, giới hạn thử lại, chuyển nhánh lỗi; khóa độc quyền phát chuột/phím (đề xuất 1 tác vụ/desktop tại một thời điểm).
- **Mô-đun Tài liệu & OCR Local:** Tự phân loại trang PDF có lớp chữ (đọc trực tiếp) và trang scan/ảnh (render + OCR local bằng gói ngôn ngữ tích hợp), bảo toàn tham chiếu tệp, số trang và tọa độ vùng nguồn.
- **Mô-đun Nhật ký & Phục hồi:** Ghi trạng thái trước và sau thao tác ghi quan trọng, lưu bằng chứng phản hồi đích, che/loại bỏ bí mật xác thực trước khi ghi log.
- **Bộ kiểm tra Gói & Phụ thuộc:** Xác thực cấu trúc, phiên bản và danh sách thư viện/mô hình/ứng dụng phụ thuộc của gói nhập trước khi cho phép chạy.
- **Cổng kiểm soát Online (Policy Gate & Connectors):** Đánh giá độc lập 3 điều kiện tại thời điểm gọi: (1) công tắc ứng dụng bật, (2) quyền AI thực thi, (3) quyền gửi từng loại dữ liệu/ảnh; hỗ trợ hủy kết nối khi tắt công tắc giữa chừng.

#### 1.5. Mô hình dữ liệu khái niệm (Domain Class Diagram) và phạm vi ERD

> **Quyết định ranh giới tài liệu (SRS vs. SDS):** Trong **Báo cáo 3 (SRS)** chỉ trình bày **Mô hình lớp miền nghiệp vụ / thực thể khái niệm (Domain Class Diagram)** và danh mục thực thể logic nhằm đặc tả hệ thống cần lưu giữ và xử lý *những thông tin nghiệp vụ gì* (**What**). **Sơ đồ ERD chi tiết** (thiết kế bảng vật lý SQLite, khóa chính PK, khóa ngoại FK, kiểu dữ liệu cụ thể, ràng buộc toàn vẹn, chỉ mục truy vấn, giao dịch và kịch bản nâng cấp lược đồ) phải được đặt ở **Báo cáo 4 — Đặc tả thiết kế phần mềm (SDS)** (**How**) để tránh trộn lẫn đặc tả yêu cầu với thiết kế cài đặt, đồng thời giữ linh hoạt cho đến khi khóa công nghệ lưu trữ sau kiểm chứng M3.

![Hình 5. Sơ đồ Lớp Miền Nghiệp Vụ — SATW](diagrams/class.svg)

*Hình 5. Sơ đồ Lớp miền nghiệp vụ cốt lõi (tệp nguồn: [UML.drawio](diagrams/UML.drawio) — trang `Class`, bản xuất: [class.svg](diagrams/class.svg)).*

##### Bảng 1.5. Danh mục 9 lớp miền nghiệp vụ và quy tắc dữ liệu

| Lớp miền (Domain Class) | Thuộc tính & hành vi nghiệp vụ chính | Ràng buộc và quy tắc dữ liệu nguồn |
| --- | --- | --- |
| **QuyTrinh (`Workflow`)** | `maQuyTrinh`, `ten`, `moTa`, `dinhDangNguon`; `luu()`, `xuatGoi()` | Giữ nguyên định dạng và cơ chế lưu OpenRPA ở bản đầu; mở lại phải khớp nội dung đã lưu (FR-01). |
| **BuocThaoTac (`Step`)** | `thuTu`, `loaiBuoc`, `thamSo` (JSON), `trangThaiBat`, `mucTieuNhanDien`; `kiemTraDieuKien()` | Thuộc đúng 1 `QuyTrinh` (quan hệ thành phần `1..*`); bước tắt không được thực thi (FR-03). |
| **GoiChiaSe (`Package`)** | `phienBan`, `danhSachPhuThuoc`, `dinhDang`; `kiemTraPhuThuoc()` | Đóng gói từ `QuyTrinh`; kiểm tra đủ phụ thuộc trước khi cho phép chạy trên máy đích (FR-18). |
| **PhienChay (`Run`)** | `maPhien`, `thoiDiemBatDau`, `cheDoOnline`, `trangThai`, `buocHienTai`; `tamDung()`, `tiepTucSauKiemTra()` | Tham chiếu `QuyTrinh` (`1` -> `0..*`); lưu trạng thái phục vụ giám sát và phục hồi (FR-13, FR-16, NFR-10). |
| **BanGhiXuLy (`Record`)** | `maBanGhi`, `khoaDoiChieu`, `trangThaiGhi`, `soLanThu`, `bangChungDich`; `xacNhanKetQua()` | Thuộc 1 `PhienChay`; giữ `khoaDoiChieu` (chốt theo **DEC-03**) và `bangChungDich` để xử lý trạng thái chưa rõ (BR-04, BR-06). |
| **SuKienNhatKy (`AuditEvent`)** | `thoiDiem`, `maThongBao`, `ketQua`, `daCheBiMat`; `ghiSuKien()` | Thuộc 1 `PhienChay`; bắt buộc loại bỏ bí mật xác thực (`daCheBiMat = true`) trước khi ghi (NFR-02, NFR-10). |
| **TaiLieuNguon (`Document`)** | `maTaiLieu`, `duongDanTep`, `soTrang`, `coLopChu`; `docHoacOCR()` | Tệp PDF/ảnh lưu dạng file cục bộ, hệ thống chỉ giữ tham chiếu đường dẫn và thời hạn bảo lưu theo **DEC-07** (NFR-03). |
| **TruongDuLieu (`Field`)** | `tenTruong`, `trangNguon`, `vungNguon`, `giaTriTrich`, `giaTriDaSoat`, `datQuyTac`; `capNhatSauSoat()` | Thuộc `BanGhiXuLy` (`1` -> `0..*`); tham chiếu tối đa 1 `TaiLieuNguon` (`0..1` -> `0..*`); bắt buộc giữ `trangNguon` và `vungNguon` nếu xuất phát từ PDF/ảnh (FR-11, FR-12, BR-07). |
| **ChinhSachOnline (`Policy`)** | `congTacOnline`, `quyenThucThiAI`, `quyenGuiTaiLieu`, `danhSachConnector`; `choPhepGui()` | Tách riêng quyền thực thi AI và quyền gửi ảnh/tài liệu; `PhienChay` kiểm tra chính sách tại mỗi yêu cầu online (FR-19, FR-20, Mục I.8). |

---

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
  - *E1 (Tắt công tắc Online giữa lúc đang chạy):* Chặn ngay yêu cầu mới, hủy kết nối đang chạy nếu có thể và tạm dừng các bước phụ thuộc online; các bước local độc lập tiếp tục theo quy tắc đã thiết lập (Mục I.8).
  - *E2 (Mất Internet hoặc lỗi mạng giữa yêu cầu gửi dữ liệu):* Hiển thị rõ trạng thái mất kết nối, không báo thành công giả, chuyển yêu cầu chưa rõ kết quả sang trạng thái cần đối chiếu.
  - *E3 (Bật lại Online):* Không tự động phát lại các yêu cầu gửi dữ liệu đang tồn đọng nếu chưa có quy tắc cho phép hoặc chưa qua đối chiếu.
- **Hậu điều kiện:** Mọi tương tác online tuân thủ ranh giới quyền; nhật ký phản ánh chính xác chế độ online/offline và kết quả từng yêu cầu.

---

### 3. Yêu cầu chức năng chi tiết — Functional Requirements (FR-01–FR-20)

Mỗi yêu cầu chức năng dưới đây được đặc tả đầy đủ 7 thành phần: **Tác nhân**, **Tiền điều kiện**, **Luồng chính**, **Luồng ngoại lệ / Phục hồi**, **Hậu điều kiện**, **Dữ liệu vào / ra**, và **Tiêu chí kiểm chứng quan sát được** (bám sát mục I.5, I.7–I.8, I.11 nguồn).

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
| **Ngoại lệ / Phục hồi** | Tuân thủ nghiêm ngặt 5 trạng thái của Mục I.8 (xem mục 3.8 bên dưới): tắt online giữa chừng -> chặn mới, hủy kết nối đang chạy nếu có thể, tạm dừng bước phụ thuộc; mất mạng -> không báo thành công giả; bật lại -> không tự gửi lại yêu cầu tồn đọng chưa được phép. | AI trả kế hoạch vi phạm quyền hoặc yêu cầu gửi ảnh màn hình/tài liệu khi quyền gửi bị từ chối -> chặn gửi dữ liệu bị cấm, thông báo rõ quyền thiếu (MSG-06); nếu bị tắt quyền thực thi thì chỉ hiển thị kế hoạch dạng tham khảo. |
| **Hậu điều kiện** | Không có lưu lượng mạng trái phép từ thành phần kiểm soát khi Offline; mọi trạng thái gửi dở được giữ để đối chiếu. | AI không thể thao tác trực tiếp Windows ngoài bộ thực thi chung; dữ liệu cấm gửi không rời khỏi máy. |
| **Dữ liệu vào / ra** | **Vào:** Trạng thái công tắc, cấu hình connector, chứng chỉ/token (lưu bảo mật riêng). **Ra:** Trạng thái kết nối hiển thị, log chế độ online/offline. | **Vào:** Câu lệnh tự nhiên, ngữ cảnh được phép. **Ra:** Kế hoạch bước đề xuất, lệnh gọi bộ thực thi chung. |
| **Kiểm chứng quan sát được** | Theo dõi connector mẫu qua 4 pha (offline, tắt giữa chừng, mất mạng, bật lại) -> 0 yêu cầu mới khi offline, hủy kết nối khi tắt, tạm dừng bước phụ thuộc và 0 lần tự gửi lại ngoài quy tắc (AC-19/TC-19). | Cấp quyền thực thi nhưng từ chối quyền gửi tài liệu, sau đó thử ca chỉ cho đề xuất kế hoạch -> bước hợp lệ đi qua bộ thực thi chung, tài liệu bị từ chối không gửi đi, ca chỉ đề xuất không phát thao tác (AC-20/TC-20). |

#### 3.8. Chính sách bắt buộc về Offline / Online (Mục I.8) và hợp đồng trạng thái phiên/bản ghi

##### 3.8.1. Bảng quy tắc vận hành theo trạng thái kết nối (Mục I.8 nguồn)

| Trạng thái kết nối | Hành vi bắt buộc của hệ thống |
| --- | --- |
| **Offline** | Toàn bộ chức năng local (FR-01–FR-18, OCR local) hoạt động bình thường; các thành phần thuộc phạm vi kiểm soát **không khởi tạo bất kỳ yêu cầu Internet nào**; `SCR-06` không tạo ấn tượng AI đang hoạt động. |
| **Online bật** | Chỉ cho phép dùng connector, dịch vụ và loại dữ liệu đã được cấu hình và cấp quyền. Việc máy có Internet hay công tắc bật **không tự động cho phép gửi mọi dữ liệu ra ngoài**. |
| **Tắt online khi đang chạy** | Chặn ngay mọi yêu cầu online mới; hủy các kết nối/request đang thực thi khi có thể; tạm dừng các bước phụ thuộc online và giữ trạng thái an toàn. Các bước local độc lập không bị ảnh hưởng nếu không phụ thuộc bước dừng. |
| **Mất Internet** | Thông báo rõ trạng thái mất mạng (MSG-06); **tuyệt đối không báo thành công giả**; **không tự động gửi lại dữ liệu** khi kết quả của yêu cầu trước chưa được xác định. |
| **Bật lại online** | **Không tự phát lại** các yêu cầu gửi dữ liệu đang tồn đọng nếu chưa có quy tắc cho phép cụ thể hoặc chưa qua bước đối chiếu kết quả (BR-06). |

> **Giới hạn kiểm soát cần chốt tại DEC-06:** Cần xác định ranh giới kiểm soát đối với plugin bên thứ ba, script tùy biến, trình duyệt nhúng hoặc tiến trình con do quy trình khởi chạy; một công tắc trên UI không tự bảo đảm các tiến trình ngoài phạm vi kiểm soát tuân thủ nếu cho phép chạy tự do.

##### 3.8.2. Hợp đồng máy trạng thái của Phiên chạy và Bản ghi

| Trạng thái quan sát | Điều kiện vào và hành vi cho phép |
| --- | --- |
| **Chờ** | Đã nạp quy trình và đầu vào, đang đợi lệnh chạy hoặc đến lượt trong hàng đợi; chưa phát thao tác nào. |
| **Đang chạy** | Đang thực thi bước hiện hành; mọi thao tác UI bắt buộc qua bước kiểm cửa sổ, mục tiêu và quyền. |
| **Tạm dừng** | Người dùng bấm Tạm dừng, hoặc bước gặp sai/mất cửa sổ, thiếu quyền, tắt online giữa chừng. Lưu vị trí bước hiện tại; khi Tiếp tục phải kiểm lại cửa sổ, dữ liệu và vị trí (BR-08). |
| **Chờ đối chiếu** | Bản ghi có bước ghi quan trọng hoặc giao dịch online chưa rõ kết quả (do mất mạng, ngắt đột ngột). Lưu lại mọi bằng chứng quan sát được: nếu xác nhận đã lưu -> sang **Đã xác nhận**; xác nhận chưa lưu -> dùng lượt thử lại còn lại (BR-05); vẫn chưa rõ -> tiếp tục giữ chờ. |
| **Đã xác nhận** | Phản hồi từ ứng dụng đích thỏa phép kiểm (BR-04); ghi dấu hoàn thành vào SQLite và chuyển sang bản ghi tiếp theo. |
| **Lỗi** | Bước thất bại khi không có nhánh phục hồi hoặc đã hết giới hạn thử lại; ghi nguyên nhân chi tiết và kích hoạt nhánh xử lý lỗi cấu hình. |
| **Đã dừng** | Kết quả của lệnh **Dừng khẩn cấp**: ngắt ngay thao tác mới, hiển thị phần thay đổi đã xác nhận tại đích và phần còn chưa rõ (BR-09). |
| **Đã hủy** | Kết quả của lệnh **Hủy**: kết thúc lượt hiện tại, bỏ phần việc còn lại, hiển thị thay đổi đã ghi và giữ trạng thái bản ghi chưa rõ. |

*(Lệnh **Tiếp tục** chỉ áp dụng cho trạng thái **Tạm dừng**. Phiên ở trạng thái **Đã dừng** hoặc **Đã hủy** muốn chạy tiếp phải khởi tạo lượt mới hoặc đi qua luồng phục hồi/đối chiếu rõ ràng.)*

#### 3.9. Chức năng ngoài phạm vi bản đầu và ma trận truy vết FR–UC–BR–AC

##### 3.9.1. Phạm vi ngoài cam kết của phiên bản đầu (Mục I.10 nguồn)

Trong bản đầu tiên **chưa cam kết**: (1) tự động hóa mọi ứng dụng bất kỳ trên Windows; (2) đọc chính xác mọi loại tài liệu phức tạp hoặc chữ viết tay; (3) chạy tự động khi Windows đang bị khóa màn hình hoặc không có người giám sát; (4) nhiều robot cùng điều khiển chuột/bàn phím song song trên một desktop; (5) AI tự do hoàn thành mọi yêu cầu ngoài quy trình/quyền cấp. Các chức năng lập lịch, kích hoạt khi có file mới, kết nối CSDL/API/trình duyệt mở rộng thuộc nhóm đề xuất đánh giá theo **DEC-05** và nhu cầu thực tế.

##### 3.9.2. Ma trận truy vết FR – UC – BR – Màn hình/Dữ liệu – AC/TC

| FR | UC | BR & Chính sách liên quan | Màn hình / Lớp dữ liệu | AC / TC |
| --- | --- | --- | --- | --- |
| FR-01 | UC-01 | — | SCR-01 / `QuyTrinh` | AC-01 / TC-01 |
| FR-02 | UC-01 | — | SCR-02 / `BuocThaoTac` | AC-02 / TC-02 |
| FR-03 | UC-01 | — | SCR-02 / `BuocThaoTac`, `QuyTrinh` | AC-03 / TC-03 |
| FR-04 | UC-01 | BR-01, BR-02 | SCR-04 / `BuocThaoTac` | AC-04 / TC-04 |
| FR-05 | UC-01 | BR-02 | SCR-04 / `BuocThaoTac` | AC-05 / TC-05 |
| FR-06 | UC-01, UC-03 | BR-02, BR-03 | SCR-04 / `PhienChay` | AC-06 / TC-06 |
| FR-07 | UC-01 | BR-01, BR-02 | SCR-02, SCR-03 / `BuocThaoTac` | AC-07 / TC-07 |
| FR-08 | UC-01 | — | SCR-02 / `BanGhiXuLy` | AC-08 / TC-08 |
| FR-09 | UC-01 | BR-03, BR-05 | SCR-02, SCR-04 / `BuocThaoTac` | AC-09 / TC-09 |
| FR-10 | UC-02 | BR-07 | SCR-03 / `TaiLieuNguon` | AC-10 / TC-10 |
| FR-11 | UC-02 | BR-07 | SCR-03 / `TruongDuLieu` | AC-11 / TC-11 |
| FR-12 | UC-02 | BR-07 | SCR-03 / `TruongDuLieu` | AC-12 / TC-12 |
| FR-13 | UC-01, UC-03 | BR-08, BR-09 | SCR-04 / `PhienChay` | AC-13 / TC-13 |
| FR-14 | UC-01–UC-03 | BR-04, BR-09 | SCR-05 / `SuKienNhatKy` | AC-14 / TC-14 |
| FR-15 | UC-03 | BR-08 | SCR-03, SCR-04 / `PhienChay` | AC-15 / TC-15 |
| FR-16 | UC-03 | BR-04, BR-06, BR-08 | SCR-05 / `BanGhiXuLy`, `SuKienNhatKy` | AC-16 / TC-16 |
| FR-17 | UC-01 | Quy tắc 1 tác vụ/desktop | SCR-01 / `QuyTrinh`, `PhienChay` | AC-17 / TC-17 |
| FR-18 | UC-01 | NFR-02 (sạch bí mật) | SCR-01 / `GoiChiaSe` | AC-18 / TC-18 |
| FR-19 | UC-04 | BR-06, Mục I.8 | SCR-06 / `ChinhSachOnline` | AC-19 / TC-19 |
| FR-20 | UC-04 | BR-01, BR-02, Mục I.8 | SCR-06 / `ChinhSachOnline`, `PhienChay` | AC-20 / TC-20 |

---

### 4. Yêu cầu phi chức năng — Non-Functional Requirements (NFR-01–NFR-11)

#### 4.1. Giao diện bên ngoài — External Interfaces

| Loại giao diện | Đặc tả giao tiếp và ràng buộc kiểm chứng |
| --- | --- |
| **Giao diện người dùng (UI)** | WPF/XAML theo mô hình MVVM, ngôn ngữ tiếng Việt (đề xuất), bố cục 6 khu vực SCR-01–SCR-06. Bảng điều khiển `SCR-04` thu gọn/di chuyển được; trạng thái công tắc Online/Offline hiển thị rõ ràng; vùng OCR hiển thị song song ảnh gốc và giá trị trích. Phải kiểm chứng tác động lên focus, tọa độ và lớp phủ tô sáng khi thay đổi DPI/đa màn hình. |
| **Giao diện phần mềm** | Tương tác hệ điều hành qua thành phần Windows của OpenRPA (UI Automation / Win32); đọc lớp chữ PDF qua PdfPig, render ảnh qua PDFium, OCR local qua Tesseract (mô hình `vie`/`eng`), xử lý `.xlsx`/`.xlsm` qua ClosedXML, lưu vận hành qua SQLite. Hợp đồng lớp/interface chi tiết chốt trong SDS sau kết quả PoC M3. |
| **Giao diện truyền thông** | Mô-đun AI Online và connector giao tiếp qua **HTTPS** với các endpoint được cấu hình và cấp phép. Khi Offline, 0 yêu cầu mạng được phát đi từ các thành phần trong phạm vi kiểm soát (ranh giới kiểm soát plugin/script/trình duyệt/tiến trình con chốt tại **DEC-06**). |
| **Giao diện phần cứng & dữ liệu** | Chạy trên PC/laptop Windows desktop (chuột, bàn phím, một hoặc nhiều màn hình theo ma trận **DEC-02**). Đầu vào gồm `.xlsx`, `.xlsm`, CSV, JSON, văn bản, PDF và ảnh theo định dạng công bố (encoding, delimiter, giới hạn dung lượng chốt theo mẫu thực tế). |

#### 4.2. Thuộc tính chất lượng và ma trận kiểm chứng (NFR-01–NFR-11)

> **Lưu ý về chỉ tiêu định lượng:** Toàn bộ ngưỡng về RAM đỉnh, tốc độ OCR (trang/phút), độ chính xác OCR trước sửa, độ trễ phản hồi UI, thời gian dừng khẩn cấp và quy mô lô **chưa chốt con số cam kết**. Các chỉ tiêu này chỉ được đưa thành ngưỡng nghiệm thu sau khi đo trên máy đích và bộ tài liệu mẫu tại **DEC-08**.

| Mã NFR | Nhóm | Đặc tả yêu cầu chi tiết | Ca kiểm chứng (TC) & Bằng chứng dự kiến *(Chưa chạy)* |
| --- | --- | --- | --- |
| **NFR-01** | Offline | Cài đặt và vận hành đầy đủ các chức năng cốt lõi trên máy Windows ngắt Internet từ bộ cài đóng gói đủ phụ thuộc và mô hình OCR; không yêu cầu đăng nhập tài khoản cloud. | **TC-21:** Cài đặt trên máy Windows sạch đã ngắt Internet, chạy workflow mẫu end-to-end; lưu log môi trường và manifest bộ cài. |
| **NFR-02** | Bảo mật | Kiểm soát quyền đọc/ghi tệp, quyền dùng connector và quản lý tách biệt thông tin xác thực (token/mật khẩu). Tuyệt đối không ghi bí mật xác thực vào nhật ký chạy, ảnh chụp hay gói chia sẻ. | **TC-22:** Thử 3 nhánh: (1) tệp bị từ chối quyền không được đọc; (2) connector bị từ chối phát sinh 0 yêu cầu trên bộ đếm dịch vụ mẫu; (3) cấu hình bí mật giả chạy tác vụ và rà soát toàn bộ log xác nhận bí mật vắng mặt. |
| **NFR-03** | Riêng tư | Áp dụng chính sách lưu giữ, mã hóa/bảo vệ (nếu có) và tự động xóa hoặc hết hạn đối với ảnh chụp màn hình, vùng ảnh OCR, dữ liệu trích xuất và lịch sử chạy (theo **DEC-07**). | **TC-23:** Cấu hình thời hạn bảo lưu mẫu, kích hoạt kiểm tra hết hạn/xóa theo quyền cho từng loại dữ liệu và đối chiếu tệp/bản ghi còn lại. |
| **NFR-04** | Tin cậy | Báo lỗi cụ thể nguyên nhân/bước/mã thông báo; lưu trạng thái tiến độ trước và sau thao tác ghi; hỗ trợ phục hồi có kiểm soát và đối chiếu bản ghi chưa rõ. | **TC-16:** Mô phỏng ngắt đột ngột quanh bước ghi đích, kiểm trạng thái `Chờ đối chiếu`, bằng chứng đích và xác nhận 0 bản ghi trùng khi phục hồi. |
| **NFR-05** | Dễ sử dụng | Người dùng đại diện tạo được quy trình cơ bản bằng cách ghi thao tác và chỉnh sửa trực quan trên UI mà không cần viết mã nguồn phức tạp. | **TC-02, TC-03:** Quan sát phiên người dùng đại diện tự ghi, sửa tham số/bước, lưu và mở lại chạy quy trình mẫu. |
| **NFR-06** | Hiệu năng | Giao diện WPF duy trì độ phản hồi (không đơ nút Tạm dừng/Dừng khẩn cấp) khi chạy OCR hoặc xử lý lô; OCR theo trang/lô phải giải phóng bộ nhớ và có giới hạn tài nguyên. | **TC-24:** Đo thực nghiệm RAM đỉnh, tốc độ trang/phút, độ trễ bấm nút Dừng và độ phản hồi UI trên cấu hình máy + corpus mẫu theo **DEC-08**. |
| **NFR-07** | Tương thích | Hoạt động đúng trên các phiên bản Windows, danh sách ứng dụng đích, tỷ lệ scale DPI và cấu hình nhiều màn hình được công bố hỗ trợ. | **TC-25:** Chạy bộ workflow mẫu trên ma trận Windows/ứng dụng/DPI/đa màn hình đã chốt tại **DEC-02**, kiểm tra focus, lớp phủ tô sáng và tọa độ thao tác. |
| **NFR-08** | Bảo trì | Kiến trúc tách mô-đun rõ ràng giữa Recorder, Bộ thực thi Workflow, Mô-đun Tài liệu/OCR, Connector và AI Online qua hợp đồng giao tiếp rõ để dễ sửa/thay thế độc lập. | **TC-26:** Rà soát kiến trúc mô-đun theo SDS và thử nghiệm thay thế mô-đun OCR hoặc connector mẫu qua interface mà không sửa lõi thực thi. |
| **NFR-09** | Triển khai | Bộ cài offline (đề xuất Inno Setup sau kiểm chứng) có số phiên bản rõ ràng, danh sách phụ thuộc, hướng dẫn cài đặt và phương án cập nhật offline bảo toàn workflow/lịch sử cũ. | **TC-27:** Kiểm tra manifest, thử cài mới và nâng cấp offline từ bản cũ, xác nhận mở lại và chạy được workflow đã lưu trước cập nhật. |
| **NFR-10** | Kiểm toán | Nhật ký truy vết đầy đủ: quy trình nào chạy, thời điểm bắt đầu/kết thúc, người/máy chạy (nếu bật theo DEC-07), kết quả từng bản ghi và trạng thái chế độ Online/Offline của phiên. | **TC-28:** Đối chiếu nhật ký SQLite qua 3 phiên mẫu (offline, online và mất mạng giữa chừng) với diễn biến thực tế. |
| **NFR-11** | Phụ thuộc nguồn mở | Quản lý tập trung nguồn gốc, phiên bản, commit tham chiếu và thông tin giấy phép (license) của OpenRPA và mọi thư viện/mô hình đi kèm bộ cài. | **TC-29:** Đối chiếu danh mục phụ thuộc trong bộ cài thực tế với bảng kê nguồn gốc, phiên bản và giấy phép hợp lệ. |

---

### 5. Phụ lục yêu cầu — Requirement Appendix

#### 5.1. Danh mục quy tắc nghiệp vụ — Business Rules (BR-01–BR-09)

| Mã | Nội dung quy tắc bắt buộc | Cơ chế áp dụng trong SRS | Ca kiểm chứng |
| --- | --- | --- | --- |
| **BR-01** | Ưu tiên tương tác dữ liệu/API được cho phép hoặc đối tượng giao diện (selector UIA); chỉ dùng nhận diện ảnh, OCR vùng màn hình hoặc tọa độ khi phù hợp. | FR-04, FR-07, FR-20 | TC-07 |
| **BR-02** | Bắt buộc xác định đúng ứng dụng và cửa sổ đích (cùng trạng thái focus hợp lệ) trước khi phát bất kỳ thao tác chuột/bàn phím nào. | FR-04, FR-05, FR-06, FR-07, FR-20 | TC-06 |
| **BR-03** | Chờ theo trạng thái thực tế của ứng dụng/điều khiển khi có thể và luôn đặt thời hạn chờ (timeout), thay vì chỉ chèn khoảng nghỉ cứng (`Sleep`). | FR-06, FR-09 | TC-06, TC-09 |
| **BR-04** | Mọi bước ghi dữ liệu quan trọng vào ứng dụng đích phải có bước kiểm tra phản hồi/kết quả trước khi xác nhận thành công. | FR-14, FR-16, UC-01, UC-03 | TC-14, TC-16 |
| **BR-05** | Không tự thử lại vô hạn; phải quy định số lần thử lại tối đa (`N`) và hành vi chuyển nhánh lỗi hoặc tạm dừng khi vượt giới hạn. | FR-09, FR-16 | TC-09 |
| **BR-06** | Khi kết quả lần chạy trước chưa rõ (đặc biệt quanh bước ghi hoặc mất mạng online), phải đối chiếu bản ghi tại đích trước khi chạy lại để hạn chế tạo bản ghi trùng. | FR-16, FR-19, UC-03, UC-04 | TC-16 |
| **BR-07** | Kết quả OCR/trích xuất có thể sai; mọi trường bị thiếu hoặc không đạt quy tắc kiểm tra phải chuyển cho người dùng xem xét cùng trang/vùng nguồn trước khi nhập. | FR-10, FR-11, FR-12, UC-02 | TC-11, TC-12 |
| **BR-08** | Tiếp tục chạy sau khi người dùng can thiệp thủ công (tiếp quản) bắt buộc phải kiểm tra lại đúng cửa sổ, đúng dữ liệu bản ghi và đúng vị trí bước thực thi. | FR-13, FR-15, FR-16, UC-03 | TC-15 |
| **BR-09** | Dừng/Hủy tác vụ không đồng nghĩa tự động hoàn tác các thay đổi đã thực hiện trên ứng dụng khác; phải hiển thị rõ phần thay đổi đã xác nhận và phần còn chưa rõ. | FR-13, FR-14, UC-03 | TC-13, TC-16 |

#### 5.2. Danh mục thông báo hệ thống đề xuất — System Messages (MSG-01–MSG-06)

Các mã thông báo dưới đây là **đề xuất chuẩn hóa** phục vụ thiết kế UX tiếng Việt và kịch bản kiểm thử tự động/UAT:

| Mã | Tình huống kích hoạt | Nội dung thông tin & hành động điều hướng bắt buộc |
| --- | --- | --- |
| **MSG-01** | Sai, mất cửa sổ đích hoặc sai lệch sau tiếp quản (BR-02, BR-08) | Nêu rõ tên ứng dụng/cửa sổ kỳ vọng, bước đang dừng và lý do sai lệch; hướng dẫn người vận hành đưa đúng cửa sổ/bản ghi lên trước khi bấm Tiếp tục. |
| **MSG-02** | Quá thời hạn chờ hoặc hết số lần thử lại (BR-03, BR-05) | Nêu điều kiện chờ không thỏa, số bước, số lần đã thử tối đa và trạng thái chuyển sang nhánh lỗi hoặc tạm dừng. |
| **MSG-03** | Trường OCR thiếu hoặc sai quy tắc (BR-07) | Nêu tên trường, mã lỗi quy tắc, số trang/tệp nguồn và mở thẳng `SCR-03 Quan sát` tại đúng vùng nguồn để soát sửa. |
| **MSG-04** | Chưa rõ kết quả ghi tại đích hoặc mất mạng quanh bước gửi (BR-06) | Hiển thị mã bản ghi, khóa đối chiếu, bằng chứng đã thu thập được; chặn chạy đè tự động và yêu cầu người vận hành đối chiếu tại đích trước khi xác nhận. |
| **MSG-05** | Gói chia sẻ thiếu phụ thuộc hoặc sai phiên bản (FR-18) | Liệt kê chính xác tên ứng dụng, mô hình OCR, thư viện hoặc phiên bản còn thiếu và khóa nút chạy cho đến khi đủ điều kiện. |
| **MSG-06** | Tắt Online, mất Internet hoặc thiếu quyền AI/gửi dữ liệu (Mục I.8, FR-19–20) | Nêu rõ trạng thái kết nối hiện tại, quyền còn thiếu (quyền thực thi vs. quyền gửi ảnh/tài liệu) và các bước đang tạm dừng; không hiển thị trạng thái thành công giả. |

#### 5.3. Điểm mở cần chốt trước khi khóa thiết kế (DEC-01–DEC-09)

Tất cả 9 điểm mở từ mục I.12 của [Yêu cầu phần mềm](../Yeu%20cau%20phan%20mem.md) và Báo cáo 1–2 được giữ nguyên trạng thái **Chưa chốt** trong SRS này:

| Mã | Nội dung còn mở cần xác nhận | Mục SRS chịu ảnh hưởng | Cổng mốc dự kiến |
| --- | --- | --- | --- |
| **DEC-01** | Tên sản phẩm chính thức và tên viết tắt | Tiêu đề giao diện, bộ cài, tài liệu bàn giao | M1 |
| **DEC-02** | Phiên bản Windows, cấu hình phần cứng máy đích, quyền cài đặt, tỷ lệ DPI và số màn hình hỗ trợ | NFR-01, NFR-07, TC-21, TC-25, TC-27 | M2 |
| **DEC-03** | Danh sách ứng dụng đích ưu tiên, 2–3 quy trình thực tế làm bài kiểm chứng và khóa đối chiếu bản ghi | UC-01, UC-03, FR-06, FR-07, FR-16, TC-06/15/16 | M2 |
| **DEC-04** | Bộ PDF/ảnh mẫu (corpus), danh mục trường cần trích, quy tắc kiểm hợp lệ và cách xử lý trang lỗi trong lô | UC-02, FR-10–FR-12, TC-10–TC-12 | Trước mở rộng tài liệu |
| **DEC-05** | Nhu cầu lập lịch chạy tự động, kích hoạt theo tệp mới, chạy khi khóa máy hoặc không người giám sát | Mục 3.9.1 (mở rộng phạm vi bản đầu) | Chốt trước thiết kế phần mở rộng |
| **DEC-06** | Danh sách connector online, nhà cung cấp AI, loại dữ liệu được phép gửi và phạm vi kiểm soát plugin/script/trình duyệt/tiến trình con | UC-04, FR-19–FR-20, Mục 3.8.1, TC-19/20 | Trước mở rộng online |
| **DEC-07** | Cơ chế người dùng/phân quyền màn hình, chính sách lưu/xóa ảnh chụp, dữ liệu OCR và thời hạn lưu nhật ký | SCR-01–06, NFR-02, NFR-03, NFR-10, TC-22/23/28 | Phần offline tại M2; phần online trước đợt online |
| **DEC-08** | Ngưỡng định lượng về RAM đỉnh, tốc độ OCR (trang/phút), tỷ lệ nhận dạng trước sửa, thời gian dừng khẩn cấp và quy mô lô | NFR-06, TC-24 | Đo trên máy/corpus tại M3 & trước nghiệm thu đợt liên quan |
| **DEC-09** | Phân kỳ phát hành chính thức cho hàng đợi (FR-17) và gói chia sẻ (FR-18) | Mục 1.0, FR-17–FR-18 | M3 (Báo cáo 2) |

#### 5.4. Tiêu chí nghiệm thu nền tảng (Mục I.11) và bộ ca kiểm chứng AC/TC-01–20

##### 5.4.1. Chín tiêu chí nghiệm thu nền tảng bắt buộc (theo Mục I.11 nguồn)

1. Cài đặt và khởi động được trên máy Windows sạch không có Internet bằng bộ cài đầy đủ phụ thuộc.
2. Ghi, sửa, lưu, mở lại và chạy được một quy trình mẫu hoàn chỉnh.
3. Lặp được theo số lần cố định và theo từng dòng dữ liệu bảng tính.
4. Đọc được PDF có lớp chữ và OCR được tài liệu scan mẫu tại máy; người dùng đối chiếu vùng nguồn và sửa được kết quả trước khi nhập.
5. Phát hiện được lỗi sai/mất mục tiêu, sai cửa sổ và quá thời hạn chờ (timeout).
6. Cho phép tạm dừng, tiếp quản thủ công và tiếp tục sau khi kiểm tra lại đầy đủ trạng thái (cửa sổ, dữ liệu, bước).
7. Ghi nhận chính xác bản ghi đã hoàn thành; tuyệt đối không tự nhập lại bản ghi khi trạng thái ghi chưa được xác minh.
8. Công tắc Online trên ứng dụng kiểm soát đúng các đường kết nối đã công bố.
9. Việc tắt online, mất mạng, hủy yêu cầu và bật lại online không gây gửi lại dữ liệu ngoài ý muốn.

##### 5.4.2. Chi tiết 20 ca kiểm chứng chức năng AC / TC (Trạng thái hiện tại: **Chưa chạy**)

Toàn bộ các ca dưới đây sử dụng dữ liệu giả và cửa sổ ứng dụng thử theo đúng quy ước an toàn dữ liệu.

| AC / TC | Tiền đề và hành động thử nghiệm | Kết quả quan sát mong đợi |
| --- | --- | --- |
| **AC-01 / TC-01** | Tạo quy trình có tên, mô tả, 2 bước và 1 tham số; lưu, mở lại, đổi tên, sao chép và xóa bản sao. | Bản gốc giữ nguyên 2 bước và tham số; danh sách `SCR-01` phản ánh đúng bản đã lưu và bản sao đã xóa. |
| **AC-02 / TC-02** | Bật ghi thao tác mở ô và nhập `A`; sửa bước nhập từ `A` thành `B` rồi phát lại. | Danh sách bước thể hiện đúng thứ tự thao tác và ô đích nhận chính xác giá trị `B`. |
| **AC-03 / TC-03** | Với 3 bước sẵn có: đổi thứ tự 2 bước, thêm/xóa 1 bước, tắt 1 bước và gọi một nhóm bước đã tách làm quy trình con. | Lịch sử chạy thể hiện đúng thứ tự mới, bỏ qua bước đã tắt và ghi nhận thực thi các bước trong quy trình con. |
| **AC-04 / TC-04** | Chạy trên app mẫu có chỉ báo phản hồi cho di chuyển, click trái/phải, click đúp, kéo thả và cuộn. | Mọi chỉ báo phản hồi thay đổi chính xác theo hành động cấu hình và trên đúng điều khiển mục tiêu. |
| **AC-05 / TC-05** | Nhập chuỗi `Hồ sơ thử`, phát tổ hợp phím thử và kiểm tra sự kiện nhấn/nhả phím. | Ô đích nhận đủ dấu tiếng Việt; ứng dụng nhận đúng tổ hợp; 0 phím bổ trợ bị kẹt sau bước. |
| **AC-06 / TC-06** | Mở song song ứng dụng đích và 1 cửa sổ tương tự; đóng/làm mất cửa sổ đích ngay trước lần nhập liệu. | Tìm đúng cửa sổ khi tồn tại; khi mất cửa sổ đích, báo lỗi hoặc chờ tới hạn, cửa sổ còn lại nhận 0 phím. |
| **AC-07 / TC-07** | Thử selector và từng phương thức bổ sung (ảnh, OCR vùng, tọa độ) trong phạm vi công bố; dời hoặc ẩn mục tiêu ở ca âm. | Nhận diện đúng ở ca dương; khi mục tiêu mất/mơ hồ ở ca âm, báo lỗi ngay tại bước thay vì phát thao tác nhầm. |
| **AC-08 / TC-08** | Chuẩn bị các tệp `.xlsx`, CSV, JSON, văn bản có chữ tiếng Việt, ô rỗng và 1 tệp cố ý sai định dạng; chạy ánh xạ và xuất kết quả. | Giá trị đầu ra bảo toàn tiếng Việt và quy ước ô rỗng; tệp sai định dạng báo lỗi tại nguồn, không tạo bản ghi ghi dở. |
| **AC-09 / TC-09** | Chạy lặp 3 lần cố định, lặp 3 dòng dữ liệu, rẽ 2 nhánh điều kiện và 1 bước cố ý quá hạn chờ đặt tối đa 2 lượt thử lại. | Đúng số vòng và nhánh rẽ; bước quá hạn chạy 1 lần đầu + tối đa 2 lần thử lại rồi chuyển nhánh lỗi. |
| **AC-10 / TC-10** | Ngắt hoàn toàn Internet; nạp PDF gồm 1 trang lớp chữ + 1 trang scan cùng 1 ảnh đơn. | Đúng thứ tự trang, phân biệt đúng luồng lớp chữ vs. OCR local, kết quả khớp bản gốc. |
| **AC-11 / TC-11** | Trang 2 OCR ra giá trị `HS-OO1` trong khi ảnh vùng nguồn là `HS-001`; người dùng mở `SCR-03`, sửa thành `HS-001` và xác nhận. | Giao diện mở đúng trang 2 và khoanh đúng vùng nguồn; bước nhập kế tiếp nhận đúng giá trị `HS-001`. |
| **AC-12 / TC-12** | Mẫu trích yêu cầu định dạng `HS-` + 3 chữ số; nạp 1 trường hợp lệ, 1 sai mẫu và 1 thiếu trường. | Giá trị hợp lệ chuyển tiếp; 2 trường hợp lỗi dừng ở trạng thái chờ xem xét kèm tham chiếu trang/vùng nguồn. |
| **AC-13 / TC-13** | Thử chạy từng bước, toàn bộ và tạm dừng giữa 2 bước; đổi cửa sổ trước khi bấm Tiếp tục; thử Hủy và Dừng khẩn cấp ở 2 lượt có sẵn 1 bản ghi đã lưu. | Chỉ tiếp tục khi kiểm lại đủ cửa sổ, dữ liệu và bước; 2 lượt kết thúc ở `Đã hủy` và `Đã dừng` với 0 thao tác mới sau lệnh; hiển thị bản ghi đã lưu và bản ghi chưa rõ. |
| **AC-14 / TC-14** | Chạy lô 3 dòng gồm 1 dòng thành công, 1 dòng lỗi và 1 dòng chưa rõ kết quả. | `SCR-05` hiển thị đúng bước, dữ liệu và trạng thái từng dòng; bộ đếm tiến độ khớp 3 trạng thái quan sát. |
| **AC-15 / TC-15** | Tạm dừng ở dòng 2, cố ý chuyển sang cửa sổ khác và chọn sai bản ghi trên đích, rồi bấm Tiếp tục. | Sai lệch được phát hiện trước khi phát thao tác; sau khi người dùng chỉnh lại đúng cửa sổ/bản ghi, quy trình chạy tiếp đúng vị trí. |
| **AC-16 / TC-16** | Ngắt ứng dụng ngay sau khi đích đã nhận bản ghi nhưng trước khi nhật ký xác nhận; thử phục hồi với 3 loại bằng chứng (đã lưu, chưa lưu, chưa rõ) và mở lượt mới sau dừng/hủy. | Nạp lại đúng điểm xác nhận và kiểm lại ngữ cảnh; đã lưu thì đánh dấu xong và đi tiếp; chưa lưu thì dùng lượt thử lại còn lại; chưa rõ thì giữ `Chờ đối chiếu` với 0 lần ghi đè; số bản ghi trùng = 0. |
| **AC-17 / TC-17** | Xếp công việc A trước B trong hàng đợi, trong đó A gọi 1 quy trình con. | Nhật ký ghi nhận thứ tự thực thi A -> quy trình con -> B đúng tuần tự, không chồng chéo chuột/phím. |
| **AC-18 / TC-18** | Xuất gói quy trình kèm mô tả phụ thuộc; nhập lần lượt lên máy thiếu phụ thuộc và máy đủ phụ thuộc. | Máy thiếu phụ thuộc bị chặn chạy và hiển thị đúng mục thiếu; máy đủ phụ thuộc vượt qua kiểm tra và chạy bình thường. |
| **AC-19 / TC-19** | Theo dõi connector mẫu qua 4 tình huống: offline, tắt công tắc giữa yêu cầu, mất Internet và bật lại công tắc. | 0 yêu cầu mới khi offline; hủy kết nối khi tắt giữa chừng và tạm dừng bước phụ thuộc; mất mạng không báo thành công giả; bật lại không tự gửi lại ngoài quy tắc. |
| **AC-20 / TC-20** | Cấp quyền AI thực thi nhưng từ chối quyền gửi tài liệu, sau đó thử ca chỉ cấp quyền đề xuất kế hoạch. | Bước hợp lệ đi qua bộ thực thi chung; tài liệu bị từ chối không rời khỏi máy; ca chỉ đề xuất hiển thị kế hoạch và không phát thao tác. |

---

## Tài liệu tham khảo

1. [Yêu cầu phần mềm](../Yeu%20cau%20phan%20mem.md) — nguồn sự thật cho OBJ-01–07, FR-01–20, BR-01–09, Mục I.8 (Offline/Online), NFR-01–11, Mục I.10–I.12 và Mục II (Công nghệ sử dụng).
2. [Ngữ cảnh dự án](../PROJECT_CONTEXT.md) — trạng thái hiện hành, giới hạn thiết kế và thứ tự phát triển.
3. [Báo cáo 1 — Giới thiệu phần mềm](../Bao%20cao%201/Report1_Gioi_thieu.md) — tổng quan giải pháp, UC-01–04, TC-01–29 và DEC-01–09.
4. [Báo cáo 2 — Kế hoạch quản lý dự án](../Bao%20cao%202/Report2_Project_Management_Plan_VIE.md) — WBS, mốc M1–M6, cổng kiểm soát quyết định mở và kế hoạch kiểm thử.
5. [Phối hợp các vai trò](../MULTI_AGENT.md) và [Vai trò nghiệp vụ](../agents/business.md) — quy chuẩn đặc tả luồng OCR, tiếp quản, đối chiếu bản ghi và tách biệt quyết định/đề xuất/điểm mở.
6. [Tệp nguồn sơ đồ UML (Draw.io)](diagrams/UML.drawio) — gồm 4 trang **Use Case**, **Activity**, **Sequence** và **Class** cùng các bản xuất `.svg` trong [diagrams/](diagrams/).
