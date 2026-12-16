# SATW · Ghi và phát nhiều cửa sổ

## Desktop 2.2.3

Nếu Chrome trả sai vị trí khi tìm toàn trang, SATW tìm lại trong từng đoạn và xác minh vùng chọn. Bản ghi Chọn chữ 2.2.2 vẫn dùng được.

Để tránh kéo nhầm ảnh khi trang thay đổi vị trí, sửa bước Kéo chọn thành Chrome · Chọn văn bản. Nhập đúng cụm chữ, giữ Ctrl+C phía sau. SATW chọn lần xuất hiện đầu tiên qua UI Automation và kiểm tra vùng chọn. Nếu Chrome không cung cấp văn bản, bước sẽ dừng.

## Desktop 2.2.1

Khi Ctrl+C chưa cập nhật clipboard, SATW chờ tối đa 6 giây trên Chrome theo mức Chờ. Nếu bật tự phục hồi, SATW có thể gửi lại Ctrl+C một lần sau 2 giây khi đích vẫn khớp. Nếu vẫn dừng, bôi đen lại đoạn văn trên trang rồi quay về bấm Thử lại. Không bỏ qua nếu còn bước dán.

Đóng bản cũ trước khi mở `Chay-SATW.cmd`. Hai phiên dùng chung danh mục. Build từ gốc dự án với `.\build.ps1 -OutputDir bin/Desktop223 -Test`.

Trong SCR-02, chọn Tự động để SATW chờ Chrome, thử lấy lại tiêu điểm và tìm tab khớp duy nhất theo tiêu đề. Mặc định có 5 lượt thử và 20 giây chờ phục hồi. Có giám sát tắt lượt tự tìm tab, vẫn kích hoạt đích ban đầu. Gỡ lỗi hiện lý do chờ. Ctrl+Shift+F11 dừng phát.

Khi không khớp, SATW hiện bảng xử lý ngay trong SCR-02. Chọn đúng tab rồi bấm Tiếp tục. Dùng tab hiện tại cần bấm hai lần để xác nhận tiêu đề. Nếu thao tác có thể đã gửi, kiểm tra kết quả trước khi Thử lại. Bỏ qua bước có hiệu lực ngay.

### Thử Chrome với dữ liệu mẫu

1. Đóng các tab trùng tên. Bật Ghi liên kết Chrome nếu đồng ý lưu tên hoặc URL liên kết trong quy trình. Không ghi trên trang riêng tư.
2. Ghi một lần chuyển tab và mở liên kết bài báo. Kiểm tra bước Mở liên kết trước khi phát. Nếu Chrome chưa cung cấp dữ liệu lúc nhả chuột, bước vẫn là Nhấp chuột.
3. Với bản ghi 44 bước, kiểm tra bước 33. Nếu đúng là liên kết CafeF, có thể sửa loại thành Link và nhập tên chính xác hoặc URL đầy đủ nếu Chrome cung cấp. Không suy ra URL từ tọa độ. Chạy từ đầu để Ctrl+C cập nhật clipboard trước Ctrl+V.
4. Phát một lượt, kiểm tra đúng bài và đúng tab. Nếu liên kết trùng, bị ẩn hoặc đã đổi, cuộn đến liên kết và kiểm tra lại. SATW không tự nhấp tọa độ thay thế khi bước Link thất bại.

## Thử có kiểm soát

1. Mở tài liệu Word trống và một cửa sổ Chrome có trang thử chứa văn bản công khai. Để cửa sổ ở kích thước, độ phóng và DPI sẽ dùng khi phát. Tránh dữ liệu nhạy cảm vì văn bản gõ được lưu trong quy trình cục bộ.
2. Tại SCR-02 nhập `Word; Chrome`. Mỗi tên phải khớp một cửa sổ riêng. Nếu có nhiều cửa sổ Chrome, chỉ để một cửa sổ dùng thử hoặc nhập phần tiêu đề duy nhất của tab khởi đầu. Tên dùng để tìm cửa sổ ban đầu. Sau đó ứng dụng theo dõi handle và PID của cửa sổ đó.
3. Bắt đầu ghi. Nhập một dòng trong Word. Dùng Alt+Tab chuyển sang Chrome, cuộn, kéo chọn một đoạn ngắn rồi Ctrl+C. Quay lại Word, Ctrl+V, Enter. Chọn Dừng ghi & Lưu. Khi phát, đích được chuyển theo bước, không phát lại Alt+Tab một cách mù quáng.
4. Xem cột Các bước. Kiểm tra đúng đích và đủ Cuộn, Kéo chọn, Ctrl+C, Ctrl+V. Văn bản gõ được ẩn ở cột này. Nếu thiếu, ghi lại trước khi chạy. Bản cũ không đủ thông tin đích và phím tắt nên cần ghi lại. Không cần xóa bản cũ.
5. Khôi phục đúng tab, vị trí cuộn và con trỏ ban đầu. Nhập 1 để chạy thử. Khi muốn lặp, dùng quy trình tự quay về trạng thái ban đầu sau mỗi lượt. Ví dụ gõ một dòng và Enter trong Word, không nhấp lại vào dòng đầu. Chọn 3 và kiểm tra có đúng ba dòng mới. Dừng phát bằng Ctrl+Shift+F11 hoặc Dừng phát. Ctrl+Shift+F12 dùng khi đang ghi và không lưu lượt ghi bị hủy.

## Thử Chrome

Với trang thử đã được phép, ưu tiên Ctrl+T để tạo tab, Ctrl+L để chọn thanh địa chỉ. Sau mỗi lần chuyển trang, chờ tiêu đề và nội dung ổn định trước khi làm bước tiếp. Dùng Ctrl+C trên vùng chọn rồi Ctrl+T, Ctrl+L và Ctrl+V. Lần đầu dừng trước Enter để xác minh nội dung. Enter có thể gửi dữ liệu tới dịch vụ tìm kiếm hoặc mở URL. Chỉ dùng dữ liệu công khai. Khi thử tìm kiếm trên Google, kiểm tra công cụ tìm kiếm mặc định hoặc mở google.com và dùng ô tìm kiếm.

## Giới hạn

- Hỗ trợ Ctrl+A/C/V/L/T, Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+1 đến Ctrl+9, cuộn dọc, nhấp trái và kéo thẳng. Không dùng menu chuột phải thay cho Ctrl+C/V. Không thu nội dung clipboard. Lệnh dán yêu cầu clipboard được cập nhật sau Ctrl+C trong cùng lượt và không đổi tiếp trước khi dán. Đây là kiểm tra số phiên bản, không xác minh nội dung.
- Thời gian chờ giữa bước theo bản ghi, tối đa 30 giây. Nếu Windows không đưa cửa sổ lên trước, chuyển thủ công tới đúng đích trong khoảng chờ. Khi không khớp đích, ứng dụng chờ phục hồi rồi tạm dừng. Mỗi lượt đều bắt đầu từ bước đầu, không tự phục hồi trang hoặc đóng tab.
- Dấu nhận dạng tính từ tên tiến trình và tiêu đề. Hai tab có cùng tiêu đề vẫn có thể bị nhầm. Giao diện động, quảng cáo, đổi thứ tự tab hoặc bố cục có thể làm nhấp sai. Bước nhấp theo tọa độ không xác minh DOM hoặc URL. Không dùng với thao tác gửi, thanh toán hoặc xóa dữ liệu quan trọng.
- Chưa kiểm thử trực tiếp Word và Chrome thật. Bộ kiểm tự động chỉ xác minh thành phần và cấu trúc bản ghi.
 
## Chỉnh từng bước trong SCR-02

Chọn quy trình ở cột trái. Cột phải hiện số thứ tự, cửa sổ, thao tác, thời gian chờ trước bước và sáu ký tự đầu của mã đích. Mã này giúp so sánh tiêu đề giữa các bước, không xác định duy nhất một tab. Bật **Hiện chữ đã gõ** rồi chọn một ký tự để xem chuỗi gõ liên tiếp cùng đích. Khi đổi quy trình, chữ tự ẩn lại. Chuỗi này không gồm dữ liệu trong clipboard, gợi ý của Chrome hay kết quả sau khi nhấn Backspace.

- Chọn bước rồi bấm **+ Thêm** để chèn ngay sau. Nếu chưa chọn bước, ứng dụng thêm vào cuối. Có thể thêm vào quy trình trống.
- Nhấp đúp hoặc bấm **Sửa** để xem giá trị, đổi thao tác, đích và độ trễ. Bấm **Lưu bước** để ghi vào danh mục. **Hủy** giữ nguyên dữ liệu.
- **↑** và **↓** đổi thứ tự và lưu ngay. **Xóa bước** cần xác nhận. Xóa bước cuối vẫn giữ quy trình.
- Bước mới mặc định dùng mã đích của bước trước. Nếu bước trước vừa mở tab, hãy mở đúng tab dự kiến cho bước mới và chọn **Gắn với tab/cửa sổ đang mở khi lưu**. Trong mỗi bước, chọn đích cần có ngay trước khi phát thao tác đó.
- Với chuột, năm số lần lượt là X, Y tính từ góc trái trên vùng nội dung cửa sổ, chiều rộng, chiều cao và DPI. Cuộn có thêm độ cuộn sau dấu hai chấm. Kéo có hai điểm. Ctrl + nhấp trái và nhấp giữa có thể mở liên kết trong tab nền. Kiểm tra bước chuyển tab tiếp theo.

Ví dụ tìm kiếm cố định trong Chrome. Thêm Ctrl+T, sau đó trên tab mới lần lượt thêm Ctrl+L, Gõ văn bản với nội dung sneaker và Enter. Với tìm kiếm theo vùng chọn, dùng Kéo chọn rồi Ctrl+C tại bài báo trước Ctrl+T và thay bước gõ bằng Ctrl+V. Không dùng lại tọa độ của một liên kết nếu trang đã đổi. Khi biết URL, có thể dùng Ctrl+L, gõ URL đầy đủ rồi Enter để tránh nhấp nhầm.

Bản ghi cũ thiếu thao tác không thể tự khôi phục. Hãy chèn bước hoặc ghi lại, thử một lượt trước khi tăng số lượt.

## Khi không chạy được từ đầu

**Chạy từ đầu** đối chiếu tiêu đề cửa sổ đầu tiên với bản ghi. Nếu chưa khớp, ứng dụng chờ phục hồi. Khi tạm dừng ở bước đầu, hộp thoại có thể gợi ý bước sau có tiêu đề phù hợp. Hãy xem lại các bước sẽ bỏ qua. Tiêu đề trùng chưa đảm bảo cùng trang hoặc cùng bố cục.

- Muốn phát đủ, mở lại tab ban đầu, trở về SATW và bấm **Chạy từ đầu**.
- Muốn phát một phần, chọn dòng cần bắt đầu ở bên phải, đặt số lượt là 1 rồi bấm **Chạy từ bước chọn**. Số thứ tự hiển thị vẫn là số gốc. Mỗi lượt chạy từ dòng đã chọn tới hết. Không tự khôi phục trạng thái do các bước bị bỏ qua tạo ra.
- Nếu có Ctrl+V, phải chạy cả bước chọn văn bản và Ctrl+C trước đó trong cùng lượt. Nếu dòng ghi “Bản cũ”, cần ghi lại hoặc gắn lại đích cho những bước thiếu thông tin.
- Ctrl+Shift+F11 dừng phát. Không dùng khi trang đã đổi bố cục hoặc có thao tác quan trọng.

## Phục hồi khi chuyển tab hoặc mất tiêu điểm

Ở SCR-02, đặt **Thử lại** từ 0 đến 9 và **Chờ (giây)** từ 1 đến 60. Mặc định ứng dụng thử phục hồi 3 lần trong tổng cộng 10 giây cho mỗi bước gặp lỗi, sau thời gian chờ đã ghi. Đặt 0 để chỉ chờ người dùng đưa đích về đúng trạng thái sau lần kích hoạt ban đầu. Cấu hình áp dụng trong phiên hiện tại.

- Chrome có thể chuyển sang cửa sổ đang hoạt động cùng tiến trình nếu mã tiêu đề khớp. Nếu Chrome công bố danh sách tab qua UI Automation, SATW có thể chọn một tab duy nhất khớp chính xác. Không tự chuyển về từ ứng dụng ngoài quy trình. Khi cửa sổ đóng, mở lại đúng đích rồi chọn **Tiếp tục**.
- **Tiếp tục** kiểm tra lại đích ngay trước khi thực hiện bước chưa gửi. **Thử lại** thực hiện lại bước sau khoảng chờ đã ghi. Nếu thao tác có thể đã gửi, kiểm tra kết quả trước khi thử lại để tránh nhấp hoặc gõ hai lần.
- **Bỏ qua bước** yêu cầu xác nhận, chỉ bỏ trong lượt hiện tại. Nếu bỏ qua Ctrl+C, ứng dụng chặn việc dán từ bộ nhớ tạm cũ. **Dừng** hoặc Ctrl+Shift+F11 kết thúc phát.
- Với trang đổi bố cục, chọn bước nhấp liên kết, bấm **Sửa** rồi chọn **Chrome · Mở liên kết theo tên**. Thay tọa độ bằng tên chính xác của liên kết được Chrome cung cấp cho công cụ trợ năng. Chỉ mở khi có một liên kết khớp duy nhất, khả dụng và trong vùng nhìn thấy. Nếu Chrome không cung cấp thông tin cần thiết, bước sẽ tạm dừng. Không tự thay đổi bản ghi cũ.
- Cách này dùng cây trợ năng của Chrome, không đọc trực tiếp DOM hoặc xác minh URL. Tiêu đề khớp không bảo đảm toàn bộ trang đã tải xong. Các cú nhấp theo tọa độ vẫn phụ thuộc bố cục. Hãy thử với một lượt trên trang không chứa dữ liệu nhạy cảm.

## SCR-02 · Ghi linh hoạt và con trỏ

Dùng .\bin\Flexible\Automation.exe. Chọn **Linh hoạt · toàn màn hình**, bật **Con trỏ đen và tọa độ**, bấm **Bắt đầu ghi**. Chuyển sang cửa sổ cần dùng, đợi hộp xác nhận rồi chọn **Cho phép**. Chỉ bắt đầu thao tác sau khi đồng ý. Cửa sổ bị bỏ qua không được ghi trong phiên. Có thể quay lại cửa sổ đã duyệt mà không cần duyệt lại. Tránh gõ thông tin riêng tư. Phiên mới cần duyệt lại.

Bấm **Dừng ghi & Lưu** để lưu bước. Ctrl+Shift+F12 dừng khẩn ghi mà không lưu. Ctrl+Shift+F11 dừng phát. Ghi các thao tác được hỗ trợ, không lưu video hoặc đường đi liên tục của con trỏ. Khi phát, mở sẵn cửa sổ đích. Tên như @chrome#1 biểu thị tiến trình và thứ tự xác nhận. Nếu nhiều cửa sổ trùng tiêu đề, chỉ giữ một cửa sổ phù hợp. Chế độ một hoặc nhiều cửa sổ vẫn cho nhập tên trước khi ghi.

Con trỏ là lớp hiển thị theo vị trí chuột hệ thống và tọa độ màn hình. Chưa hỗ trợ điều khiển một chuột độc lập. Không dùng chuột làm việc khác trong lúc phát.

## Bản Tabs · Chuyển, mở và đóng tab Chrome

Chạy .\bin\Tabs\Automation.exe. Kiểm tra cột bước trước khi phát. Dấu mũi tên cho biết cách phát dự kiến. SATW giữ nguyên bản ghi trên đĩa.

- Nếu một cú nhấp vùng thanh tab dẫn tới tiêu đề Thẻ mới, Tab mới hoặc New Tab rồi nhấp vùng địa chỉ, SATW dùng Ctrl+T và Ctrl+L. Đây là suy luận từ hai bước liên tiếp, có thể mở thêm tab nếu lúc ghi đã chọn một tab trống có sẵn.
- Khi nhận diện chuyển tab, SATW tìm tiêu đề đích qua UI Automation. Tab đã đóng không tự được khôi phục. Mở lại tab cần dùng rồi bấm Tiếp tục. Khi tiêu đề đổi, chọn đúng tab trong cửa sổ đang phát, bấm Dùng tab hiện tại và kiểm tra tiêu đề trước khi xác nhận. Lựa chọn chỉ áp dụng cho chuỗi bước liên tiếp cùng đích trong lượt đó. Không áp dụng cho lệnh đóng tab.
- Để đóng tab, ghi bằng Ctrl+W hoặc sửa bước thành Phím / tổ hợp phím rồi chọn Ctrl+W. Không suy ra lệnh đóng từ vị trí nút X. Kiểm tra đúng tab trước khi chạy. Các cú nhấp không nhận diện được vẫn dùng tọa độ.
- Cửa sổ được tìm khi đến bước cần dùng. Nếu thiếu, mở ứng dụng đúng trạng thái rồi chọn Tiếp tục. Không tự chạy tệp thực thi hay mở URL lạ.

## Bản Desktop · Xử lý điểm nhấp bị che

Chạy .\bin\Desktop\Automation.exe. Nếu SATW che điểm cần nhấp, ứng dụng tự thu nhỏ, đợi cửa sổ cập nhật rồi kiểm tra lại đích. Khi cần xác nhận hoặc kết thúc, SATW khôi phục trạng thái trước khi thu nhỏ. Có thể dừng phát bằng Ctrl+Shift+F11 khi cửa sổ đang thu nhỏ.

Nếu cửa sổ khác che điểm, di chuyển hoặc thu nhỏ cửa sổ đó rồi chọn Tiếp tục. Khi DPI hoặc kích thước đổi, so sánh số đo trong thông báo với bố cục gốc. Không tự co giãn tọa độ. Nếu biểu tượng trên màn hình nền đã di chuyển, kiểm tra và sửa tọa độ trước khi phát. Màn hình nền do explorer.exe quản lý khác với cửa sổ thư mục.

## Desktop 2 · Chuyển từ Chrome về màn hình nền

Đóng các phiên cũ và chạy .\bin\Desktop2\Automation.exe. Kiểm tra tiêu đề có Desktop 2. Khi tới bước chuột trên màn hình nền, SATW thu nhỏ trước khi kiểm tra tiêu điểm và xác minh lại điểm nhấp. Nếu vẫn bị che, chọn Hiện Desktop để thu nhỏ các cửa sổ có thể thu nhỏ và tiếp tục bước hiện tại. Các cửa sổ khác không tự mở lại. Nếu không muốn thu nhỏ hàng loạt, tự di chuyển cửa sổ che điểm rồi chọn Tiếp tục. Không bấm Bỏ qua nếu bước sau phụ thuộc vào cú nhấp này. Kiểm tra vị trí biểu tượng trước khi chạy. Dừng khẩn bằng Ctrl+Shift+F11.

## Desktop 2.1 · Mở bản đúng và kiểm tra bước 34

Đóng phiên SATW trước, mở Chay-SATW.cmd từ thư mục gốc. Kiểm tra tiêu đề Desktop 2.1. Chọn bước chuột trên màn hình nền và bấm Kiểm tra điểm. Ứng dụng chỉ thu nhỏ chính nó trong 600 ms, đối chiếu kích thước, DPI và cửa sổ ở điểm đã lưu rồi trở lại. Phép thử không gửi phím, không nhấp và không xác minh nội dung biểu tượng tại điểm đó. Khi dừng từ hộp thoại, dòng trạng thái giữ lại lý do lỗi.
