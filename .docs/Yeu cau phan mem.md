# SATW · Yêu cầu phần mềm hợp nhất

ĐẶC TẢ PHẠM VI  /  12 MÔ-ĐUN  
Phiên bản 2.0 · 15/12/2026 · Dùng làm đầu vào cho SRS, SDS và kiểm thử

## 1. Phân bổ trách nhiệm

| Mã | Mô-đun | Trách nhiệm và đầu ra |
|---|---|---|
| M01 | Ghi thao tác | Ghi trong cửa sổ đã chọn. Sửa, xóa, chèn, nhóm, đổi thứ tự và tham số hóa thao tác. Không ghi mật khẩu. |
| M02 | Thiết kế quy trình | Quản lý phiên bản, biến, điều kiện, vòng lặp, quy trình con, mẫu và gói xuất nhập. |
| M03 | Bộ thực thi | Điều phối hàng đợi, từng bước, chạy thử, kiểm tra đích, thử lại, tiếp quản và phục hồi. Đây là đầu mối duy nhất cấp quyền điều khiển giao diện. |
| M04 | Computer Use | Quan sát cửa sổ và trình duyệt, tìm phần tử, điều khiển chuột, phím, trang và tệp đính kèm theo quyền. Trả trạng thái đã quan sát cho M03. |
| M05 | Kết nối dữ liệu | Đọc, ghi và ánh xạ Excel, CSV, JSON, TXT, SQLite, tệp, thư mục và clipboard. Email, website, API cần cấu hình riêng. Lọc, tách, ghép và tính toán. |
| M06 | Tài liệu và OCR | Đọc PDF, ảnh, DOCX và bảng. Trích trường theo mẫu hoặc Regex, sửa và đối chiếu. Đổi tên, phân loại, in, điền mẫu và xuất Word, Excel, PDF. |
| M07 | Kho kiến thức | Quản lý chủ đề, phiên bản, nguồn, câu hỏi, đáp án và trạng thái xác minh. Tìm kiếm toàn văn, gần đúng, lọc trùng và xuất nhập. |
| M08 | Nhà cung cấp AI | Quản lý từng dịch vụ, phương thức kết nối, hạn mức, chi phí, dữ liệu được gửi và lỗi. |
| M09 | AI Agent | Chuyển yêu cầu thành kế hoạch có thể xem và sửa. Đề xuất hành động qua M03, lưu quy trình sau kiểm tra. |
| M10 | Trợ lý học tập | Tiếp nhận câu hỏi, tìm và đối chiếu đáp án, điền hoặc đề xuất theo chế độ, chờ người dùng khi có ngoại lệ. |
| M11 | Công việc và lập lịch | Việc cá nhân, ưu tiên, hạn, nhắc việc, kích hoạt theo giờ hoặc tệp mới, theo dõi và thống kê tiến độ. |
| M12 | Hệ thống | Cấu hình cá nhân, phím tắt, bảo mật, Online, quyền kết nối, nhật ký, sao lưu, phục hồi, quản lý mở rộng và cập nhật ngoại tuyến. |

## 2. Yêu cầu nền tảng và cách nghiệm thu

Giữ mã SATW gốc. Cột mô-đun dùng mã M01–M12. TC là ca kiểm tra dự kiến, chưa phải kết quả kiểm thử.

| Mã | Mô-đun | Yêu cầu | Kiểm tra |
|---|---|---|---|
| FR-01 | M02 | Tạo, đặt tên, mô tả, lưu, mở, sửa, sao chép và xóa quy trình. | UC-01 / TC-01. Lưu, mở lại và so sánh bước/tham số. Sửa bản sao độc lập, xóa bản mẫu thử và kiểm danh sách. |
| FR-02 | M01 | Ghi thao tác được hỗ trợ thành bước chỉnh sửa được. | UC-01 / TC-02. Ghi một lần mở ô và nhập, kiểm tra thứ tự bước rồi đổi giá trị trước khi phát lại. |
| FR-03 | M01, M02 | Thêm, xóa, đổi thứ tự, bật/tắt và nhóm bước, sửa tham số, tạo quy trình con. | UC-01 / TC-03. Sắp xếp lại hai bước, tắt một bước và gọi nhóm đã tách. Nhật ký phản ánh đúng các bước thực hiện. |
| FR-04 | M01, M04 | Di chuyển, click trái/phải, click đúp, kéo thả và cuộn. | UC-01 / TC-04. Chạy trên cửa sổ mẫu có tín hiệu quan sát cho từng thao tác, kiểm vị trí hoặc trạng thái sau thao tác. |
| FR-05 | M01, M04 | Nhập tiếng Việt, nhấn/thả phím và tổ hợp phím. | UC-01 / TC-05. Nhập `Hồ sơ thử` và phát tổ hợp đã cấu hình. Ô đích giữ đúng dấu, ứng dụng nhận đúng tổ hợp. |
| FR-06 | M03, M04 | Mở ứng dụng, tìm/kích hoạt cửa sổ, chờ và kiểm tra ứng dụng đích. | UC-01, UC-03 / TC-06. Mở thêm cửa sổ tương tự và đóng cửa sổ đích. Bước báo lỗi hoặc chờ tới hạn, cửa sổ còn lại không nhận phím. |
| FR-07 | M04 | Xác định mục tiêu bằng selector, ảnh, OCR vùng màn hình hoặc tọa độ khi cần. | UC-01 / TC-07. Kiểm từng cách tìm với mục tiêu mẫu, thử mục tiêu biến mất và kiểm kết quả tìm hoặc lỗi có giải thích. |
| FR-08 | M02, M05 | Truyền biến và tham số, đọc/ghi Excel, CSV, JSON và tệp văn bản. | UC-01 / TC-08. Đọc, ánh xạ, ghi lại dữ liệu mẫu có tiếng Việt và trường rỗng, so sánh nội dung đầu ra theo định dạng. |
| FR-09 | M02 | Điều kiện, vòng lặp, chờ, thời hạn, thử lại có giới hạn và xử lý lỗi. | UC-01 / TC-09. Chạy ba lần cố định và ba dòng khác nhau, tạo lỗi quá hạn và đối chiếu nhánh xử lý cùng số lần thử. |
| FR-10 | M06 | Trích lớp chữ và OCR scan/ảnh trên tài liệu nhiều trang. | UC-02 / TC-10. Tắt Internet, xử lý PDF mẫu có trang chữ và trang scan, đối chiếu thứ tự trang và nội dung với bản gốc. |
| FR-11 | M06 | Hiện văn bản OCR cùng trang/vùng nguồn và cho phép sửa. | UC-02 / TC-11. Mở vùng chứa mã mẫu, sửa ký tự và kiểm dữ liệu chuyển sang bước sau. |
| FR-12 | M06 | Trích trường theo mẫu/quy tắc. | UC-02 / TC-12. Đưa một giá trị hợp lệ và một giá trị sai mẫu. Giá trị lỗi được đưa vào trạng thái chờ xem xét. |
| FR-13 | M03 | Chạy từng bước/toàn bộ, tạm dừng, tiếp tục, hủy và dừng khẩn cấp. | UC-01, UC-03 / TC-13. Kiểm từng lệnh với workflow mẫu, quan sát bước kế tiếp, trạng thái cuối và kết quả đã ghi. |
| FR-14 | M03, M12 | Hiện bước, tiến độ, dữ liệu, kết quả và lỗi. | UC-01–UC-03 / TC-14. Chạy một lô có bản ghi thành công và bản ghi lỗi, so tiến độ trên UI với trạng thái từng bản ghi. |
| FR-15 | M03, M04 | Cho phép tiếp quản và kiểm tra lại trước khi tiếp tục. | UC-03 / TC-15. Đổi cửa sổ và vị trí bản ghi lúc tạm dừng. Ứng dụng phát hiện sai lệch trước lần thao tác tiếp. |
| FR-16 | M03, M12 | Lưu kết quả từng bước/bản ghi, phục hồi từ điểm xác nhận. | UC-03 / TC-16. Ngắt sau khi ứng dụng đích nhận dữ liệu nhưng trước khi nhật ký xác nhận. Khi mở lại, bắt buộc đối chiếu trước lần ghi tiếp theo. |
| FR-17 | M02, M03 | Xếp hàng, chạy tuần tự và gọi quy trình con. | UC-01 / TC-17. Xếp hai công việc, một công việc gọi quy trình con. Thứ tự chạy và quan hệ cha/con hiện trong kết quả. |
| FR-18 | M02, M12 | Xuất/nhập gói có mô tả phụ thuộc và kiểm tra trước khi chạy. | UC-01 / TC-18. Nhập gói mẫu thiếu phụ thuộc rồi nhập lại với đủ phụ thuộc. Bản thiếu bị báo lỗi kiểm tra trước khi phát thao tác. |
| FR-19 | M08, M12 | Bật/tắt connector, hiển thị trạng thái được phép. | UC-04 / TC-19. Quan sát connector mẫu khi tắt giữa yêu cầu, mất mạng và bật lại. Không có yêu cầu mới trong chế độ offline hoặc gửi lại ngoài quy tắc. |
| FR-20 | M08, M09 | Nhận yêu cầu tự nhiên và đề xuất/thực thi bước qua bộ thực thi chung theo quyền. | UC-04 / TC-20. Quyền thực thi được cấp nhưng quyền gửi tài liệu bị từ chối. Kế hoạch hợp lệ đi qua bộ thực thi chung, tài liệu không được gửi. |

## 3. Yêu cầu bổ sung sau tích hợp

| Mã | Mô-đun | Yêu cầu | Kiểm tra |
|---|---|---|---|
| FR-21 | M12 | Dùng độc lập theo hồ sơ Windows. Không yêu cầu tài khoản SATW, RBAC hay máy thứ hai. | TC-30. Khởi động trên máy sạch không Internet, tạo và mở lại quy trình. |
| FR-22 | M05, M06 | Giữ bản gốc, phân loại và đổi tên bản làm việc theo mẫu. | TC-31. Nhập hai tệp cùng tên. Không ghi đè và truy được nguồn của từng bản. |
| FR-23 | M05, M06 | Trích trường tùy chỉnh và tạo tài liệu theo mẫu. | TC-32. Dùng hai mẫu văn bản và hóa đơn. Trường thiếu được đánh dấu, không tự đặt hạn. |
| FR-24 | M05, M06 | Tổng hợp có căn cứ theo kỳ, phạm vi và đơn vị. Lưu danh sách bản ghi đóng góp. | TC-33. Loại trùng, không cộng số tồn nhiều kỳ, tính tỷ lệ từ tử số và mẫu số. Mẫu số bằng 0 phải báo chưa tính được. |
| FR-25 | M07 | Nhập, sửa, tìm, xuất và quản lý nguồn kiến thức. | TC-34. Nhập hai đáp án trái nhau. Giữ cả nguồn và yêu cầu xác minh. |
| FR-26 | M08 | Hỗ trợ Web AI có người dùng chuyển nội dung, API miễn phí khi đủ điều kiện và API trả phí tự chọn. | TC-35. Hết hạn mức miễn phí thì dừng hoặc chuyển thủ công. Không phát sinh yêu cầu trả phí. |
| FR-27 | M08, M09 | Tách quyền gửi văn bản, ảnh, tệp, quyền thực thi và quyền gửi kết quả cuối. | TC-36. Cho phép thực thi nhưng cấm ảnh. Không có ảnh trong yêu cầu đi. |
| FR-28 | M09, M02 | Cho xem, sửa và lưu kế hoạch AI. Kiểm tra phụ thuộc trước khi chạy offline. | TC-37. Kế hoạch còn bước gọi dịch vụ phải chỉ rõ bước bị chặn. |
| FR-29 | M10 | Hỗ trợ AI First, AI Verify và Knowledge Only. | TC-38. Kiểm tra thiếu đáp án, xung đột nguồn và đảo thứ tự lựa chọn. |
| FR-30 | M10, M03 | Hỗ trợ Suggest, Manual và Auto trên nền tảng cho phép. | TC-39. Manual dừng trước nộp. Auto dừng nếu thiếu quyền, thiếu đáp án hoặc kết quả lần nộp trước chưa rõ. |
| FR-31 | M11 | Quản lý hạn, lịch lặp và kích hoạt khi có tệp mới. | TC-40. Máy khóa thì việc cần giao diện chờ. Tác vụ xử lý tệp đủ điều kiện có thể chạy nền. |
| FR-32 | M03, M12 | Chỉ một tác vụ điều khiển desktop tại một thời điểm. | TC-41. Xếp hai lịch trùng nhau. Tác vụ sau chờ và không giành chuột. |
| FR-33 | M12 | Sao lưu, kiểm tra toàn vẹn và phục hồi dữ liệu cá nhân. | TC-42. Từ chối gói lỗi, giữ nguyên dữ liệu hiện hành. Thử phục hồi gói hợp lệ vào kho thử. |
| FR-34 | M04, M05 | Hỗ trợ email và website được phép qua bộ kết nối hoặc giao diện. | TC-43. Người dùng tự đăng nhập, tải một tệp mẫu. Khi phiên hết hạn, chuyển sang chờ người dùng. |

## 4. Quy tắc thực thi

| Mã | Quy tắc | Kiểm tra |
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

## 5. Chính sách Internet và AI

| Trạng thái | Hành vi |
|---|---|
| Offline mặc định | Không khởi tạo yêu cầu Internet từ thành phần do SATW kiểm soát. Website nội bộ chỉ được dùng theo cấu hình. Không thay đổi mạng Windows. |
| Bật Online | Chỉ mở dịch vụ đã chọn trên máy được phép. Không mặc nhiên cấp quyền gửi tài liệu hoặc ảnh. |
| Tắt Online khi đang chạy | Chặn yêu cầu mới, hủy kết nối khi có thể, dừng bước phụ thuộc mạng. Không thể thu hồi dữ liệu đã gửi thành công. |
| Mất mạng hoặc hết hạn mức | Lưu trạng thái, hiển thị lỗi, cho tiếp quản. Không tự gửi lại khi kết quả chưa rõ. |
| Bật lại | Kiểm tra quyền và trạng thái trước khi tiếp tục. Không tự phát lại hàng đợi gửi dữ liệu. |
| Đổi nhà cung cấp | Mặc định tắt chuyển tự động. Chỉ chuyển khi dịch vụ mới được phép nhận đúng loại dữ liệu và đáp ứng giới hạn chi phí. |

Web AI hỗ trợ người dùng tự đăng nhập và trao đổi nội dung với ChatGPT, Gemini hoặc Claude. Tài khoản trò chuyện không thay thế khóa API. Khi dùng API, chỉ kết nối dịch vụ có khả năng phù hợp và cấu hình hợp lệ. Mặc định chi phí cho phép bằng 0. Nếu không xác định được khả năng phát sinh phí thì không gọi API ở chế độ chỉ miễn phí.

## 6. Quy tắc trợ lý học tập

Nhận câu hỏi từ văn bản, tệp, ảnh hoặc vùng màn hình được phép. Hỗ trợ một lựa chọn, nhiều lựa chọn, đúng/sai, điền khuyết và tự luận. Đối chiếu bằng nội dung đáp án thay vì chỉ lưu vị trí A/B/C/D.

| Chiến lược | Cách xử lý |
|---|---|
| AI First | AI trả lời trước. Khi thiếu căn cứ, tra cứu kho đã xác minh. |
| AI Verify | So sánh kết quả AI với kho. Nếu mâu thuẫn, hiển thị hai nguồn và chờ người dùng. Nếu kho không có dữ liệu, ghi rõ chưa đối chiếu và chờ xác nhận trước khi điền. |
| Knowledge Only | Chỉ tìm trong kho cục bộ. Không gọi AI. |

Khi cả AI và kho đều không có câu trả lời, hiển thị “AI không thể trả lời được. Vui lòng kiểm tra và tiếp quản.” Với Knowledge Only, hiển thị “Không tìm thấy đáp án trong kho.” Sau tiếp quản, kiểm tra lại câu hỏi và trạng thái đã điền.

Suggest chỉ hiển thị gợi ý. Manual điền và chờ người dùng nộp. Auto chỉ nộp khi nền tảng cho phép, người dùng đã bật quyền nộp, mọi câu đã được xử lý và không còn xung đột. Nếu trang hạn chế truy cập, dừng và thông báo. Không vượt hạn chế của hệ thống đích.

## 7. Yêu cầu phi chức năng

| Mã | Yêu cầu | Cách kiểm tra |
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

## 8. Truy vết SACD

15 nhóm chuyển thành chức năng dùng chung. Sáu nhóm được loại khỏi phạm vi. Các mẫu nghiệp vụ cá nhân không tạo thêm phân hệ SACD.

| Mã cũ | Chức năng | Xử lý trong SATW |
|---|---|---|
| FE-01 | Không gian làm việc và quyền truy cập | M12 · Cấu hình cá nhân |
| FE-02 | Tiếp nhận văn bản từ email nội bộ | M04, M05 · Workflow email |
| FE-03 | Nhập tài liệu và bảo toàn bản gốc | M06 · Bản gốc |
| FE-04 | Đọc văn bản và OCR bản scan | M06 · OCR |
| FE-05 | Trích xuất và xác nhận thông tin văn bản | M06 · Mẫu trường |
| FE-06 | Phân loại nghiệp vụ và theo dõi thông tin mật | M06 · Phân loại tùy chỉnh, bỏ quy trình quản lý mật riêng |
| FE-07 | In văn bản và phiếu xử lý | M06 · In theo mẫu |
| FE-08 | Đóng gói và chuyển nhận qua USB được phép | Loại bỏ luân chuyển hai máy |
| FE-09 | Theo dõi công việc và cảnh báo thời hạn | M11 · Hạn cá nhân |
| FE-10 | Hỗ trợ nhập vào phần mềm quản lý văn bản hiện có | M03, M04 · Nhập ứng dụng đích |
| FE-11 | Lập đề xuất lãnh đạo và đội xử lý | Loại bỏ |
| FE-12 | Ghi nhận trình duyệt và kết quả chỉ đạo | Loại bỏ |
| FE-13 | Giao văn bản và theo dõi ký nhận | Loại bỏ |
| FE-14 | Tra cứu và quản lý lịch sử tài liệu | M06, M12 · Lịch sử |
| FE-15 | Quản lý số liệu và tổng hợp có kiểm chứng | M05 · Tổng hợp |
| FE-16 | Mẫu báo cáo và xuất tài liệu tổng hợp | M06 · Mẫu báo cáo |
| FE-17 | Ghi và biên tập thao tác chuột bàn phím | M01 · Ghi thao tác |
| FE-18 | Phát lại kịch bản và điểm người dùng can thiệp | M03 · Phát lại |
| FE-19 | Cấu hình nhật ký và sao lưu phục hồi | M12 · Cấu hình và phục hồi |
| FE-20 | Điểm tích hợp AI cục bộ tùy chọn | Loại bỏ AI Local |
| FE-21 | Danh mục tổ chức người xử lý và quy tắc ánh xạ | Loại bỏ danh mục tổ chức |

## 9. Điều kiện trước khi nghiệm thu

Chốt máy thử tối thiểu, bản Windows, quyền cài, DPI, số màn hình, ứng dụng đích, bộ mẫu tiếng Việt và đáp án chuẩn. Đo RAM cao nhất, thời gian mỗi trang, tỷ lệ đúng theo trường, thời gian dừng, số bản ghi trùng và số kết quả chưa xác định. Ghi số đo trước khi đặt ngưỡng cam kết.

Mỗi ca kiểm tra lưu phiên bản ứng dụng, dữ liệu thử, kết quả mong đợi, kết quả thực tế, bằng chứng và trạng thái. Chỉ công nhận hoàn tất sau khi chạy thử. Tài liệu này chưa xác nhận tương thích OpenRPA, hiệu năng hoặc kết quả nghiệm thu.
