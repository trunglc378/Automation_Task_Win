# Phối hợp agent khi phát triển phần mềm tự động hóa Windows

## Khi nào cần chia việc

Agent chính đọc [ngữ cảnh dự án](PROJECT_CONTEXT.md) và mục liên quan trong [yêu cầu phần mềm](<Yeu cau phan mem.md>), xác định đầu ra rồi chọn vai trò. Một thay đổi nhỏ như sửa nhãn nút có thể xử lý trực tiếp. Với thay đổi liên quan đến ghi dữ liệu, phục hồi hoặc kết nối online, nên giao rà soát độc lập khi nhiệm vụ cho phép phân công.

Các tệp trong `agents/` là hướng dẫn giao việc cho trợ lý phát triển. Chúng không tự khởi chạy tiến trình và không cấp quyền cho AI trong sản phẩm. Quy ước điều phối theo mẫu là mặc định 0–1 agent phụ, tối đa hai agent phụ đồng thời khi được phép. Mỗi tệp tại một thời điểm có một người sửa. Agent phụ bàn giao lại cho agent chính. Nếu phiên làm việc chỉ có một agent, lần lượt thực hiện các bước và ghi rõ người thực hiện khi báo kết quả.

| Vai trò | Khi giao | Đầu ra |
| --- | --- | --- |
| Agent chính | Mọi nhiệm vụ | Chọn nguồn và phạm vi, xử lý giao điểm giữa các mô-đun, tích hợp và xác minh kết quả cuối. |
| [Nghiệp vụ](agents/business.md) | Cần làm rõ hành vi người dùng hoặc ngoại lệ | Luồng chính, ngoại lệ, mã FR/BR/NFR, tiêu chí quan sát được và câu hỏi còn mở. |
| [Kiến trúc](agents/architecture.md) | Cần thống nhất giao diện giữa workflow, OCR, nhật ký hoặc connector | Hợp đồng đầu vào/ra, trạng thái, phụ thuộc, cách xử lý lỗi và phép thử tương thích. |
| [Triển khai](agents/implementation.md) | Đầu ra và hợp đồng đã đủ rõ | Thay đổi trong tệp được giao, kết quả build/test thực chạy và giới hạn còn lại. |
| [Kiểm thử](agents/test.md) | Khi lập kế hoạch trước triển khai hoặc đã có bản dựng cần kiểm tra | Đối chiếu [sơ đồ mã dự kiến](<Bao cao 5/Code_Map.md>) với yêu cầu, thiết kế ca, ghi bằng chứng và kiểm tra lại lỗi theo [Báo cáo 5](<Bao cao 5/Report5.0_Test_Documentation.md>). |
| [Rà soát](agents/review.md) | Có thay đổi cần đối chiếu độc lập | Phát hiện gắn với vị trí, tác động, cách kiểm chứng và phạm vi đã đọc. |

## Ví dụ phân công

Với yêu cầu **tiếp tục nhập Excel sau khi mất cửa sổ đích**, nghiệp vụ xác định cách phân biệt dòng đã xác nhận với dòng chưa rõ kết quả (FR-15–FR-16, BR-06, BR-08). Kiến trúc đặc tả dữ liệu lưu sau bước ghi và điều kiện cho phép chạy tiếp. Sau khi thống nhất hợp đồng, triển khai sửa bộ thực thi và nhật ký trong phạm vi được giao. Rà soát dùng tình huống ứng dụng đích đã ghi nhưng người dùng tạm dừng trước khi nhật ký xác nhận. Kỳ vọng là dòng đó được đối chiếu trước lần ghi kế tiếp.

## Mẫu giao việc

```text
Vai trò và mục tiêu: <tệp hướng dẫn vai trò, một kết quả cụ thể>
Nguồn: .docs/PROJECT_CONTEXT.md và <mục yêu cầu, mã FR/BR/NFR, tệp liên quan>
Được sửa: <danh sách tệp hoặc chỉ đọc>
Phụ thuộc: <hợp đồng/quyết định cần dùng, điều còn mở>
Hoàn thành khi: <hành vi hoặc đầu ra có thể kiểm tra>
Bàn giao: kết quả, tệp/vị trí, bằng chứng, giới hạn; khoảng 250 từ.
```

Agent chính gửi đường dẫn và phần cần đọc. Khi tách ngữ cảnh được, chỉ chuyển phần cần thiết cho nhiệm vụ. Nếu phải thay đổi một hợp đồng dùng chung, báo lại agent chính để thống nhất người sửa và các bên chịu ảnh hưởng. Cuối nhiệm vụ, đối chiếu thay đổi với mã yêu cầu và nêu ca chưa chạy.

## Công cụ và MCP

| Nhu cầu | Cách thực hiện |
| --- | --- |
| Đọc, sửa, quản lý phiên bản | Dùng tệp dự án, Git và kết nối GitHub sẵn có. Khi cập nhật từ xa, kiểm tra nhánh và commit thực tế. |
| Build OpenRPA và WPF | Dùng công cụ build phù hợp với commit và target framework đã chọn. Ghi lệnh, môi trường, kết quả và lỗi phụ thuộc. |
| Thử workflow và OCR | Dùng cửa sổ đích và dữ liệu mẫu. Đối chiếu trang/vùng nguồn, bản ghi đã xử lý và trạng thái UI. Thử cài lại với đủ phụ thuộc trên máy offline. |
| Đánh giá connector | Dùng yêu cầu mẫu có thể theo dõi. Kiểm tra lần gửi mới, hủy giữa chừng và số lần gửi khi bật lại online. |

Chưa có nhu cầu xây MCP riêng cho các bước trên. Chỉ cân nhắc bổ sung khi có công việc lặp lại mà công cụ hiện có chưa đáp ứng. MCP dùng trong phát triển nằm ngoài bộ phụ thuộc chạy offline của sản phẩm.

## Theo dõi hiệu quả

Với các nhiệm vụ tương đương, ghi thời gian đến khi có đầu ra đã kiểm tra, số agent phụ, số lần phải đọc lại nguồn và lỗi phải sửa sau bàn giao. Chỉ ghi token khi môi trường cung cấp số liệu. So sánh với một nhiệm vụ do một agent thực hiện trước khi giữ hoặc thay đổi cách phân công.
