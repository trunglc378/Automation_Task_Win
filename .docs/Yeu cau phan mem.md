**DỰ ÁN**

**PHẦN MỀM TỰ ĐỘNG HOÁ CÔNG VIỆC TRÊN WINDOWS**

**I. Ý TƯỞNG**

**1. Định nghĩa ý tưởng**

Xây dựng **phần mềm tự động hóa công việc trên Windows**, cho phép người dùng tạo, ghi lại, chỉnh sửa, lưu và chạy lặp một hoặc nhiều quy trình.

Phần mềm kết hợp:

* Cách ghi và chỉnh sửa macro thuận tiện như Pulover’s Macro Creator.
* Khả năng tổ chức workflow, kết nối dữ liệu và tương tác ứng dụng như OpenRPA.
* OCR local để đọc tài liệu PDF scan, ảnh và vùng màn hình.
* Giao diện và cách tương tác theo hướng Computer Use: quan sát tiến độ, điều khiển, tạm dừng và tiếp quản.
* Khả năng AI hiểu yêu cầu và quyết định thao tác khi được phép sử dụng online.

**Tên làm việc đề xuất:** *Trợ lý tự động hóa máy tính*. Tên chính thức và tên viết tắt chưa chốt.

**2. Mục tiêu**

| **Mã** | **Mục tiêu** |
| --- | --- |
| OBJ-01 | Giảm thao tác thủ công trong các công việc lặp lại trên máy tính |
| OBJ-02 | Cho phép tạo nhiều loại công việc trong cùng một phần mềm |
| OBJ-03 | Tái sử dụng quy trình với số lần lặp và dữ liệu đầu vào khác nhau |
| OBJ-04 | Kết hợp xử lý tài liệu với nhập liệu và thao tác ứng dụng |
| OBJ-05 | Vận hành các chức năng cốt lõi hoàn toàn offline |
| OBJ-06 | Cho phép người dùng quan sát, can thiệp và kiểm soát việc thực thi |
| OBJ-07 | Mở rộng chức năng online và AI trên các máy được phép |

**3. Những quyết định đã thống nhất**

| **Nội dung** | **Quyết định** |
| --- | --- |
| Loại sản phẩm | Ứng dụng desktop Windows |
| Hướng phát triển | Phát triển sản phẩm riêng dựa trên việc tùy biến OpenRPA |
| Vai trò của Pulover | Tham khảo trải nghiệm macro; tích hợp AutoHotkey khi có nhu cầu đã kiểm chứng |
| Nguyên tắc vận hành | Offline là nền tảng; các chức năng cốt lõi không phụ thuộc Internet |
| OCR | Xử lý local; chuẩn bị đủ thư viện và mô hình để chạy offline |
| Computer Use offline | Giống về giao diện và cách tương tác; thực thi theo quy trình được thiết lập |
| AI tự quyết định thao tác | Chỉ sử dụng trên máy được phép kết nối, khi bật online và đã cấu hình dịch vụ |
| Công tắc online | Kiểm soát chức năng online của phần mềm; không bật/tắt mạng Windows |
| Trình tự phát triển | Hoàn thiện nền tảng offline trước, bổ sung AI online sau |

Việc **build, tùy biến giao diện và mở rộng OpenRPA** phải được kiểm chứng kỹ thuật trước khi chốt thiết kế chi tiết. Không mặc định toàn bộ mã nguồn có thể tái sử dụng nguyên trạng.

**4. Đối tượng và phạm vi sử dụng**

Người dùng chính là người cần tự động hóa các công việc lặp lại: nhập liệu, xử lý tài liệu, thao tác phần mềm, xử lý file và tổng hợp kết quả.

Một quy trình có thể:

* Thực hiện một chuỗi thao tác nhiều lần.
* Lặp theo từng dòng Excel/CSV hoặc từng file trong thư mục.
* Kết hợp nhiều ứng dụng trong một công việc.
* Gọi các quy trình con để tái sử dụng.
* Chạy nhiều công việc theo thứ tự đã thiết lập.

**Quy tắc đề xuất:** trên cùng một desktop, chỉ một tác vụ được quyền phát thao tác chuột và bàn phím tại một thời điểm. Công việc xử lý file/OCR có thể chạy nền theo giới hạn tài nguyên.

**5. Yêu cầu chức năng**

| **Mã** | **Nhóm chức năng** | **Yêu cầu** |
| --- | --- | --- |
| FR-01 | Quản lý quy trình | Tạo, đặt tên, mô tả, lưu, mở, sửa, sao chép và xóa quy trình |
| FR-02 | Ghi thao tác | Ghi các thao tác được hỗ trợ và chuyển thành bước có thể chỉnh sửa |
| FR-03 | Thiết kế quy trình | Thêm, xóa, sắp xếp, bật/tắt bước; sửa tham số; nhóm bước và tạo quy trình con |
| FR-04 | Chuột | Di chuyển, click trái/phải, click đúp, kéo thả và cuộn |
| FR-05 | Bàn phím | Nhập văn bản tiếng Việt, nhấn/thả phím và tổ hợp phím |
| FR-06 | Ứng dụng và cửa sổ | Mở ứng dụng, tìm/kích hoạt cửa sổ, chờ trạng thái và kiểm tra ứng dụng đích |
| FR-07 | Nhận diện mục tiêu | Tìm đối tượng qua selector; hỗ trợ ảnh, OCR vùng màn hình hoặc tọa độ khi cần |
| FR-08 | Dữ liệu và biến | Sử dụng biến, tham số đầu vào/đầu ra; đọc/ghi Excel, CSV, JSON và file văn bản |
| FR-09 | Luồng xử lý | Điều kiện, vòng lặp, chờ, thời hạn chờ, thử lại có giới hạn và xử lý lỗi |
| FR-10 | PDF/ảnh | Trích văn bản có sẵn trong PDF; OCR trang scan/ảnh; hỗ trợ tài liệu nhiều trang |
| FR-11 | Kết quả OCR | Hiển thị văn bản cùng trang/vùng nguồn; cho phép sửa trước khi sử dụng |
| FR-12 | Trích thông tin | Áp dụng mẫu/quy tắc để chuyển nội dung tài liệu thành trường dữ liệu |
| FR-13 | Thực thi | Chạy từng bước, chạy toàn bộ, tạm dừng, tiếp tục, hủy và dừng khẩn cấp |
| FR-14 | Giám sát | Hiển thị bước hiện tại, tiến độ, dữ liệu đang xử lý, kết quả và lỗi |
| FR-15 | Tiếp quản | Cho người dùng tạm dừng, thao tác thủ công, kiểm tra lại trạng thái rồi tiếp tục |
| FR-16 | Nhật ký và phục hồi | Lưu kết quả từng bước/bản ghi; hỗ trợ tiếp tục từ điểm đã xác nhận |
| FR-17 | Nhiều công việc | Xếp hàng, chạy tuần tự và gọi quy trình con |
| FR-18 | Chia sẻ quy trình | Xuất/nhập gói quy trình cùng mô tả phụ thuộc; kiểm tra trước khi chạy |
| FR-19 | Chế độ online | Bật/tắt connector online và hiển thị rõ trạng thái được phép sử dụng |
| FR-20 | AI online | Nhận yêu cầu tự nhiên, đề xuất/thực hiện bước qua bộ thực thi chung trong phạm vi được cấp |

**Chức năng mở rộng đề xuất:** lập lịch, kích hoạt khi có file mới, kết nối cơ sở dữ liệu, API và trình duyệt. Danh sách connector cụ thể cần chốt theo công việc thực tế.

**6. Yêu cầu giao diện và cách tương tác**

Giao diện gồm các khu vực:

| **Khu vực** | **Nội dung** |
| --- | --- |
| Công việc | Danh sách quy trình, tìm kiếm, trạng thái và lịch sử |
| Thiết kế | Các bước, điều kiện, vòng lặp và tham số |
| Quan sát | Xem tài liệu/OCR, tô sáng mục tiêu thao tác và theo dõi bước |
| Điều khiển | Ghi, chạy, tạm dừng, tiếp tục, hủy và dừng |
| Kết quả | Tiến độ, lỗi, dữ liệu đã xử lý và báo cáo |
| Trợ lý online | Nhập yêu cầu, xem kế hoạch và trạng thái AI khi được phép |

**Giao diện tiếng Việt là yêu cầu đề xuất.** Bảng điều khiển phải bố trí để không che hoặc làm sai vị trí mục tiêu automation; có thể thu gọn hoặc chuyển vị trí.

Ô nhập yêu cầu dạng hội thoại không được tạo ấn tượng rằng AI hoạt động khi đang offline. Chế độ offline phải hướng người dùng tới quy trình, tham số và chức năng đã có.

**7. Quy tắc thực thi và an toàn dữ liệu**

| **Mã** | **Quy tắc** |
| --- | --- |
| BR-01 | Ưu tiên tương tác dữ liệu/API được cho phép hoặc đối tượng giao diện; dùng ảnh/OCR/tọa độ khi phù hợp |
| BR-02 | Phải xác định đúng ứng dụng và cửa sổ trước khi phát thao tác |
| BR-03 | Chờ theo trạng thái thực tế khi có thể, thay vì chỉ dùng khoảng nghỉ cố định |
| BR-04 | Bước ghi dữ liệu quan trọng phải có kiểm tra kết quả |
| BR-05 | Không tự thử lại vô hạn; quy định số lần và cách xử lý khi vượt giới hạn |
| BR-06 | Khi kết quả lần chạy trước chưa rõ, kiểm tra trước khi chạy lại để hạn chế tạo bản ghi trùng |
| BR-07 | Kết quả OCR/trích xuất có thể sai; trường không đạt quy tắc kiểm tra được chuyển cho người dùng xem xét |
| BR-08 | Tiếp tục sau can thiệp thủ công phải kiểm tra lại cửa sổ, dữ liệu và vị trí thực thi |
| BR-09 | Dừng tác vụ không đồng nghĩa hoàn tác những thay đổi đã thực hiện trên ứng dụng khác |

**8. Quy tắc offline và online**

| **Trạng thái** | **Hành vi bắt buộc** |
| --- | --- |
| Offline | Chức năng local hoạt động; không khởi tạo yêu cầu Internet từ các thành phần thuộc phạm vi kiểm soát |
| Online bật | Chỉ sử dụng connector, dịch vụ và dữ liệu được phép |
| Tắt online khi đang chạy | Chặn yêu cầu mới; hủy kết nối đang chạy khi có thể; tạm dừng tác vụ phụ thuộc online |
| Mất Internet | Báo rõ trạng thái; không báo thành công giả; không tự gửi lại dữ liệu khi kết quả chưa xác định |
| Bật lại online | Không tự phát lại yêu cầu gửi dữ liệu đang tồn đọng nếu chưa có quy tắc cho phép |

Quyền AI thực thi và quyền gửi ảnh màn hình/tài liệu phải được xác định riêng. **Máy có Internet hoặc công tắc online bật không tự động cho phép gửi mọi dữ liệu ra ngoài.**

Cần xác định phạm vi kiểm soát đối với script, plugin, trình duyệt và tiến trình con. Một công tắc trong giao diện không tự bảo đảm các thành phần này tuân thủ nếu cho phép chạy tùy ý.

**9. Yêu cầu phi chức năng**

| **Mã** | **Nhóm** | **Yêu cầu** |
| --- | --- | --- |
| NFR-01 | Offline | Cài đặt và chạy chức năng cốt lõi bằng bộ cài đã chuẩn bị đủ phụ thuộc; không cần đăng nhập cloud |
| NFR-02 | Bảo mật | Kiểm soát quyền truy cập file, connector và thông tin xác thực; không ghi bí mật vào nhật ký |
| NFR-03 | Riêng tư | Quy định việc lưu, xóa và thời hạn giữ ảnh màn hình, dữ liệu OCR và lịch sử |
| NFR-04 | Tin cậy | Báo lỗi rõ ràng, lưu trạng thái cần thiết và hỗ trợ phục hồi có kiểm soát |
| NFR-05 | Dễ sử dụng | Tạo được quy trình cơ bản bằng ghi thao tác và chỉnh sửa trực quan |
| NFR-06 | Hiệu năng | Giao diện vẫn phản hồi khi xử lý; OCR theo trang/lô có giới hạn tài nguyên |
| NFR-07 | Tương thích | Kiểm thử trên phiên bản Windows, ứng dụng, DPI và số màn hình được công bố hỗ trợ |
| NFR-08 | Bảo trì | Tách recorder, workflow, OCR, connector và AI để có thể sửa/thay thế |
| NFR-09 | Triển khai | Có phiên bản, danh sách phụ thuộc, hướng dẫn cài và phương án cập nhật offline |
| NFR-10 | Kiểm toán | Ghi nhận đủ thông tin xác định quy trình nào chạy, thời điểm, kết quả và chế độ online |
| NFR-11 | Phụ thuộc nguồn mở | Lưu nguồn gốc, phiên bản và thông tin giấy phép của các thành phần sử dụng |

**Chưa chốt các chỉ tiêu định lượng** về RAM, tốc độ OCR, tỷ lệ nhận dạng, thời gian dừng và số bản ghi. Các chỉ tiêu này cần đo trên máy cùng tài liệu mẫu trước khi đưa thành cam kết nghiệm thu.

**10. Phạm vi phát hành**

| **Giai đoạn** | **Phạm vi** |
| --- | --- |
| Kiểm chứng kỹ thuật | Build OpenRPA, chạy standalone, ghi/chạy trên ứng dụng đích, OCR mẫu, kiểm tra khả năng tùy biến |
| Bản offline đầu tiên | Quản lý quy trình, macro, selector, dữ liệu, vòng lặp, điều khiển thực thi, nhật ký và giao diện tiếng Việt |
| Mở rộng tài liệu | PDF/ảnh, OCR, trích trường theo mẫu, đối chiếu và nhập liệu hàng loạt |
| Mở rộng online | Connector, công tắc online, AI và kiểm soát dữ liệu gửi đi |

Trong bản đầu chưa cam kết: tự động hóa mọi ứng dụng, đọc chính xác mọi tài liệu/chữ viết tay, hoạt động khi Windows bị khóa, nhiều robot cùng điều khiển một desktop hoặc AI hoàn thành mọi yêu cầu tự do.

**11. Tiêu chí nghiệm thu nền tảng**

* Cài và khởi động được trên máy không Internet bằng bộ cài đầy đủ.
* Ghi, sửa, lưu, mở lại và chạy được một quy trình mẫu.
* Lặp được với nội dung cố định và với dữ liệu từng dòng.
* Đọc được PDF có chữ và OCR được tài liệu scan mẫu; người dùng đối chiếu, sửa kết quả.
* Phát hiện được lỗi mục tiêu/cửa sổ và thời hạn chờ.
* Tạm dừng, tiếp quản và tiếp tục có kiểm tra trạng thái.
* Ghi nhận bản ghi đã hoàn thành; không tự nhập lại khi trạng thái chưa được xác minh.
* Công tắc online kiểm soát đúng các đường kết nối đã công bố.
* Việc mất mạng, hủy yêu cầu và bật lại online không gây gửi lại ngoài ý muốn.

**12. Những thông tin cần xác định trước khi hoàn thiện SRS**

1. Phiên bản Windows, cấu hình máy và quyền cài đặt.
2. Danh sách ứng dụng đích ưu tiên.
3. Hai hoặc ba quy trình thực tế dùng làm bài kiểm chứng.
4. Mẫu PDF/ảnh và trường dữ liệu cần trích.
5. Nhu cầu chạy theo lịch, chạy khi khóa máy và chạy không có người giám sát.
6. Danh sách chức năng online, nhà cung cấp AI và loại dữ liệu được phép gửi.
7. Cơ chế người dùng/phân quyền, lưu nhật ký và bảo vệ dữ liệu.
8. Các chỉ tiêu hiệu năng, độ chính xác và quy mô xử lý sau khi đo thử.

**II. CÔNG NGHỆ SỬ DỤNG**

**Tôi đề xuất chọn C# làm ngôn ngữ chính, WPF làm giao diện và OpenRPA làm nền tảng thực thi.** OCR, xử lý tài liệu, dữ liệu và AI online được tổ chức thành các mô-đun bổ sung.

Đây là lựa chọn phù hợp với hướng **tùy biến OpenRPA trên Windows** mà anh đã thống nhất.

**1. Bộ công nghệ đề xuất**

| **Thành phần** | **Công nghệ lựa chọn** | **Mục đích** |
| --- | --- | --- |
| **Ngôn ngữ chính** | **C#** | Giao diện, điều khiển quy trình, xử lý dữ liệu và tích hợp |
| **Giao diện desktop** | **WPF + XAML**, tổ chức theo MVVM | Bảng điều khiển, trình sửa quy trình, xem tài liệu, tiến độ và giao diện hội thoại |
| **Automation/workflow** | **OpenRPA**, kế thừa bộ thực thi và plugin | Ghi thao tác, selector, điều kiện, vòng lặp và hoạt động tự động |
| **Điều khiển Windows** | Thành phần Windows của OpenRPA; bổ sung UI Automation/Win32 khi cần | Tìm cửa sổ, ô nhập, nút; thao tác chuột và bàn phím |
| **OCR offline** | **Tesseract**, mô hình tiếng Việt và tiếng Anh | Đọc chữ từ ảnh, PDF scan và vùng màn hình |
| **Đọc PDF có chữ** | **PdfPig** | Trích văn bản trực tiếp, tránh OCR không cần thiết |
| **Chuyển trang PDF thành ảnh** | Bộ render dựa trên **PDFium**, chọn wrapper sau kiểm thử | Chuẩn bị ảnh cho OCR |
| **Đọc/ghi Excel** | **ClosedXML** cho .xlsx; giữ tích hợp Office khi cần điều khiển Excel | Xử lý bảng dữ liệu đầu vào/đầu ra |
| **Lưu trữ dữ liệu mới** | **SQLite** | Lịch sử chạy, trạng thái bản ghi, cấu hình và kết quả xử lý |
| **Trao đổi dữ liệu** | **JSON** | Tham số, thông điệp giữa mô-đun, mô tả gói xuất/nhập |
| **AI online** | Mô-đun C# gọi API qua **HTTPS** | Nhận yêu cầu, lập kế hoạch và đề xuất thao tác |
| **Đóng gói** | Bộ cài Windows, ưu tiên **Inno Setup** sau khi kiểm chứng phụ thuộc | Cài đặt offline cùng thư viện và mô hình OCR |

PdfPig cung cấp khả năng đọc, trích văn bản PDF bằng C#. ClosedXML hỗ trợ đọc/ghi file Excel .xlsx, .xlsm; không nên mặc định thư viện này xử lý định dạng .xls cũ. [GitHub](https://github.com/UglyToad/PdfPig?utm_source=chatgpt.com)

Tesseract có mô hình tiếng Việt vie.traineddata để đóng gói cùng ứng dụng. Chất lượng nhận dạng vẫn phải đánh giá bằng tài liệu thực tế. [GitHub](https://github.com/tesseract-ocr/tessdata_fast/blob/main/vie.traineddata?utm_source=chatgpt.com)

Các thư viện bổ sung trong bảng là **lựa chọn đề xuất**; phiên bản cụ thể cần kiểm tra tương thích trước khi khóa phụ thuộc.

**2. Điểm đặc biệt quan trọng: chọn phiên bản .NET**

Tôi đã kiểm tra file dự án OpenRPA: ứng dụng chính hiện khai báo **net462 — .NET Framework 4.6.2**, sử dụng WPF và các thư viện System.Activities của Windows Workflow Foundation. [GitHub](https://github.com/open-rpa/openrpa/blob/master/OpenRPA/OpenRPA.csproj?utm_source=chatgpt.com)

Vì vậy, **không nên ghi ngay “toàn bộ hệ thống dùng .NET mới nhất”** vào tài liệu. .NET Framework và .NET hiện đại là hai nền tảng khác nhau; việc chuyển OpenRPA sang nền tảng mới là một hạng mục kỹ thuật riêng.

Tôi đề xuất:

| **Giai đoạn** | **Cách lựa chọn** |
| --- | --- |
| **Kiểm chứng ban đầu** | Build đúng phiên bản và target framework của commit OpenRPA được chọn |
| **Phát triển bản đầu** | Giữ tương thích với nền tảng đã kiểm chứng; đánh giá nâng lên .NET Framework 4.8 nếu phù hợp máy đích và phụ thuộc |
| **Mô-đun cần nền tảng mới** | Khi cần, tách thành tiến trình riêng thay vì ép toàn bộ OpenRPA chuyển nền tảng |

Không cần tạo nhiều tiến trình ngay từ đầu. Chỉ tách khi có lý do như xung đột thư viện, yêu cầu runtime hoặc cần cách ly mô-đun.

**3. Cách lưu quy trình và dữ liệu**

Cần phân biệt rõ:

* **Workflow:** trước mắt giữ định dạng và cơ chế lưu của OpenRPA.
* **Dữ liệu bổ sung:** SQLite lưu lịch sử, tiến độ, kết quả từng bản ghi và cấu hình sản phẩm.
* **Thông điệp tích hợp:** JSON cho đầu vào/đầu ra của các mô-đun.
* **Tài liệu và ảnh:** lưu thành file, cơ sở dữ liệu giữ thông tin tham chiếu.

**Không nên đổi toàn bộ workflow sang JSON trong bản đầu.** Điều đó có thể làm phát sinh việc viết lại trình thiết kế, bộ đọc và cơ chế thực thi.

**4. Có cần Python, Java hoặc JavaScript không?**

| **Ngôn ngữ** | **Vai trò đề xuất** |
| --- | --- |
| **C#** | Bắt buộc, ngôn ngữ chủ đạo |
| **XAML** | Khai báo giao diện WPF |
| **SQL** | Truy vấn dữ liệu SQLite |
| **Python** | Tùy chọn, chỉ bổ sung khi thư viện OCR/xử lý tài liệu đem lại lợi ích đã kiểm chứng |
| **AutoHotkey** | Tùy chọn, tái sử dụng macro cần thiết |
| **Java/JavaFX** | Không chọn làm nền tảng chính của dự án này |
| **JavaScript/React** | Không cần cho giao diện WPF bản đầu |

Anh đã có nền tảng Java nên vẫn có thể chuyển sang học C# theo từng mô-đun. Chọn JavaFX sẽ khiến việc kế thừa OpenRPA phức tạp hơn vì phải tích hợp hai hệ sinh thái.

**5. Giao diện giống Computer Use thực hiện bằng gì?**

**WPF đủ để xây dựng giao diện này**, gồm:

* Thanh bên thu gọn/mở rộng.
* Danh sách công việc và các bước.
* Nút ghi, chạy, tạm dừng, tiếp tục và dừng.
* Hiển thị tiến độ, ảnh xem trước và kết quả OCR.
* Vùng hội thoại với AI khi online.
* Cửa sổ phủ để tô sáng đối tượng đang thao tác.

Không cần chọn Electron hoặc một giao diện web chỉ để có hình thức giống Computer Use. Phần cần kiểm thử là focus, DPI, nhiều màn hình và việc bảng điều khiển có cản thao tác automation hay không.

**6. Đoạn chốt có thể đưa vào tài liệu**

Hệ thống được phát triển bằng C#, sử dụng WPF/XAML cho giao diện desktop Windows và kế thừa OpenRPA làm nền tảng tự động hóa quy trình. Phiên bản runtime được xác định theo commit OpenRPA đã kiểm chứng; việc nâng cấp runtime được đánh giá riêng. Hệ thống tích hợp Tesseract cho OCR offline, PdfPig và bộ render PDF cho xử lý tài liệu, ClosedXML cho dữ liệu Excel, SQLite cho dữ liệu vận hành bổ sung. Chức năng AI online được triển khai dưới dạng mô-đun riêng, kết nối qua HTTPS và chịu sự kiểm soát của chính sách online. Các thư viện, mô hình và runtime cần thiết được đóng gói phục vụ cài đặt offline.

**Bộ công nghệ nên chốt ở mức này trước; phiên bản package, bộ render PDF và cấu hình runtime cuối cùng được khóa sau bản kiểm chứng kỹ thuật.**