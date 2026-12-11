# Cài draw.io MCP trên Windows

Mở PowerShell tại gốc dự án. Chọn dòng phù hợp với nơi cần dùng sơ đồ. Script ghi cấu hình vào tài khoản Codex đang chạy lệnh. Với VS Code, mở dự án và dùng **MCP: List Servers** để khởi động máy chủ đã khai báo trong `.vscode/mcp.json`.

| Nhu cầu | Lệnh trong PowerShell | Cách kiểm tra |
| --- | --- | --- |
| Sơ đồ trong chat trên ứng dụng hỗ trợ MCP Apps | `.\tools\drawio\Cai-dat.ps1 Hosted` để đăng ký URL với Codex. Với ChatGPT, dùng chức năng tạo ứng dụng MCP tùy chỉnh của tài khoản có quyền và nhập `https://mcp.draw.io/mcp`. | Yêu cầu vẽ sơ đồ hai bước. Kiểm tra sơ đồ hiển thị trong khung chat trên client hỗ trợ. |
| Tệp .drawio trong dự án | `.\tools\drawio\Cai-dat.ps1 Plugin` | Mở phiên Codex mới, gọi `/drawio:drawio` và yêu cầu lưu sơ đồ ở đường dẫn cụ thể. Để xuất PNG, SVG hoặc PDF cục bộ, cần draw.io Desktop với CLI khả dụng. |
| Mở sơ đồ trong trình duyệt | `.\tools\drawio\Cai-dat.ps1 Browser` | Phiên mới cần Node.js, npx và mạng để tải gói ở lần đầu. Gọi công cụ mở sơ đồ rồi kiểm tra trình duyệt. |
| Chạy máy chủ riêng bằng Docker | Khởi động Docker Desktop rồi chạy `.\tools\drawio\Cai-dat.ps1 Docker` | Kiểm tra `docker compose -f tools/drawio/compose.yaml ps` rồi gọi công cụ qua `http://127.0.0.1:3001/mcp` trên client cùng máy. |

Dùng `codex mcp list` để xem đăng ký và `codex plugin list` để xem plugin. Danh sách này chỉ chứng minh cấu hình. Phép thử vẽ sơ đồ xác nhận kết nối và khả năng sử dụng thực tế. Dừng máy chủ riêng bằng `docker compose -f tools/drawio/compose.yaml down`.

Docker là phương án tự lưu trữ được chọn cho dự án. Địa chỉ loopback chỉ dùng từ máy đang chạy Docker. ChatGPT chạy trên đám mây cần endpoint HTTPS mà dịch vụ truy cập được. Nút mở trình chỉnh sửa mặc định dẫn đến trình chỉnh sửa online. Khi cần giữ quy trình trong mạng nội bộ, triển khai thêm trình chỉnh sửa riêng và đặt DRAWIO_BASE_URL cho máy chủ.

[Nguồn và các phương án Node.js, Cloudflare Workers](https://github.com/jgraph/drawio-mcp/tree/main/mcp-app-server) · [Plugin Codex](https://github.com/jgraph/drawio-mcp/tree/main/plugins/codex/drawio) · [Máy chủ công cụ](https://github.com/jgraph/drawio-mcp/tree/main/mcp-tool-server)
