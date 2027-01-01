# Quản lý Thư viện | C# WPF & SQL Server

Ứng dụng desktop hỗ trợ quản lý hoạt động thư viện: tra cứu sách, quản lý kho, độc giả và thẻ thư viện, xử lý mượn – trả, khoản phạt và báo cáo. Hệ thống có giao diện cho khách, độc giả, nhân viên và quản trị viên với phạm vi sử dụng theo quyền được cấp.

Đây là **đồ án cá nhân do Nguyễn Đức Thắng tự thực hiện toàn bộ**, từ thiết kế cơ sở dữ liệu, xây dựng giao diện đến xử lý nghiệp vụ và tích hợp các thành phần của ứng dụng.

**Công nghệ chính:** C# · WPF/XAML · .NET Framework 4.7.2 · SQL Server · ADO.NET

> 📷 **Ảnh tổng quan:** Thêm ảnh màn hình chính tại đây.

<!-- Khi đã thêm ảnh docs/screenshots/tong-quan.png, xóa dòng thông báo phía trên
và bỏ hai dấu chú thích bao quanh dòng Markdown dưới đây để hiển thị ảnh.

![Giao diện tổng quan ứng dụng Quản lý Thư viện](docs/screenshots/tong-quan.png)

-->

## Vai trò và phạm vi thực hiện

**Người thực hiện:** Nguyễn Đức Thắng — phát triển toàn bộ ứng dụng.

- Thiết kế cơ sở dữ liệu SQL Server và các lớp dữ liệu dùng chung.
- Tổ chức mã nguồn theo các tầng ET, DAL, BUS và GUI.
- Xây dựng giao diện WPF, ViewModel, data binding và điều hướng giữa các màn hình.
- Phát triển nghiệp vụ quản lý sách, nhập kho, độc giả, thẻ, mượn – trả và khoản phạt.
- Xây dựng quản lý tài khoản, vai trò và kiểm tra quyền nghiệp vụ.
- Tích hợp nhập/xuất Excel, báo cáo và trợ lý tra cứu sử dụng dịch vụ AI.
- Chuẩn bị cơ chế khởi tạo, nâng cấp database và cấu hình đóng gói ứng dụng bằng Inno Setup.

## Chức năng chính

| Nhóm chức năng | Nội dung |
| --- | --- |
| Tra cứu sách | Tìm đầu sách, xem thông tin, vị trí và khả năng mượn về hoặc đọc tại chỗ. |
| Sách và kho | Quản lý đầu sách, từng bản sách, mã vạch, vị trí, trạng thái và các danh mục liên quan. |
| Nhập sách | Quản lý phiếu nhập, nhà cung cấp, bản sách và giá nhập. |
| Độc giả và thẻ thư viện | Quản lý hồ sơ, cấp thẻ, gia hạn và theo dõi lịch sử thẻ. |
| Mượn – trả | Lập phiếu mượn, trả từng cuốn, gia hạn và theo dõi hạn trả, lịch sử giao dịch. |
| Khoản phạt | Theo dõi phạt quá hạn, hư hỏng, mất sách và thanh toán. |
| Báo cáo | Tổng hợp dữ liệu độc giả, mượn – trả, khoản phạt, nhập sách và tình trạng kho. |
| Quản trị | Quản lý tài khoản, vai trò, quyền truy cập, quy định thư viện và lịch sử khóa tài khoản. |
| Excel | Nhập dữ liệu từ tệp `.xlsx` và xuất dữ liệu. Các tệp thử nhập nằm trong thư mục `Ex/`. |
| Trợ lý AI | Tra cứu thông tin thư viện theo quyền của phiên đăng nhập; hỗ trợ diễn đạt kết quả sách công khai qua API tương thích OpenAI. |

## Hình ảnh giao diện

### Tra cứu sách

Tìm kiếm và xem thông tin sách, vị trí cùng khả năng mượn.

> 📷 Thêm ảnh vào `docs/screenshots/tra-cuu-sach.png`.

<!-- ![Màn hình tra cứu sách](docs/screenshots/tra-cuu-sach.png) -->

### Quản lý mượn – trả

Lập phiếu mượn, theo dõi hạn trả và xử lý trả sách.

> 📷 Thêm ảnh vào `docs/screenshots/muon-tra.png`.

<!-- ![Màn hình quản lý mượn trả](docs/screenshots/muon-tra.png) -->

### Quản lý sách và kho

Quản lý đầu sách, các bản sách và thông tin lưu trữ.

> 📷 Thêm ảnh vào `docs/screenshots/quan-ly-sach.png`.

<!-- ![Màn hình quản lý sách và kho](docs/screenshots/quan-ly-sach.png) -->

### Báo cáo

Xem và tổng hợp dữ liệu hoạt động thư viện.

> 📷 Thêm ảnh vào `docs/screenshots/bao-cao.png`.

<!-- ![Màn hình báo cáo thư viện](docs/screenshots/bao-cao.png) -->

### Trợ lý AI

Tra cứu sách và thông tin thư viện bằng câu hỏi, theo phạm vi quyền của tài khoản.

> 📷 Thêm ảnh vào `docs/screenshots/tro-ly-ai.png`.

<!-- ![Màn hình trợ lý AI](docs/screenshots/tro-ly-ai.png) -->

## Công nghệ và kiến trúc

| Thành phần | Công nghệ / cách triển khai |
| --- | --- |
| Giao diện | WPF, XAML, ViewModel và data binding |
| Nền tảng | C#, .NET Framework 4.7.2 |
| Cơ sở dữ liệu | SQL Server, ADO.NET, truy vấn có tham số và transaction |
| Xác thực và phân quyền | Tài khoản, vai trò, quyền nghiệp vụ; băm mật khẩu bằng PBKDF2 |
| Báo cáo | SAP Crystal Reports và các mẫu `.rpt` |
| Tích hợp AI | HTTP API tương thích OpenAI Chat Completions |
| Đóng gói | Inno Setup |

Luồng xử lý chính:

```text
GUI (giao diện WPF) → BUS (nghiệp vụ) → DAL (truy cập dữ liệu) → SQL Server

ET: các lớp dữ liệu dùng chung giữa các tầng.
```

| Project | Trách nhiệm |
| --- | --- |
| `QLThuVien.GUI` | Giao diện, ViewModel, điều hướng và tương tác với người dùng. |
| `QLThuVien.BUS` | Kiểm tra dữ liệu, điều kiện nghiệp vụ và quyền truy cập. |
| `QLThuVien.DAL` | Truy vấn, transaction, khởi tạo và nâng cấp database. |
| `QLThuVien.ET` | Các lớp dữ liệu, mô hình nghiệp vụ, phiên đăng nhập và kết quả xử lý. |

## Chạy thử từ mã nguồn

### 1. Chuẩn bị môi trường

- Windows 64-bit.
- Visual Studio 2022 với workload **.NET desktop development**.
- [.NET Framework 4.7.2 Developer Pack](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net472).
- SQL Server Express hoặc SQL Server Express LocalDB.
- SAP Crystal Reports runtime 64-bit nếu sử dụng trình xem báo cáo Crystal. Ứng dụng tham chiếu động các assembly phiên bản `13.0.4000.0`; khi không nạp được Crystal, màn hình báo cáo sử dụng phần xem trước của ứng dụng.

### 2. Tải và mở dự án

```powershell
git clone https://github.com/thangndt201/QuanLyThuVien.git
cd QuanLyThuVien
```

Mở `QuanLyThuVien.sln` trong Visual Studio và chọn **QLThuVien.GUI** làm **Startup Project**.

### 3. Cấu hình database

Mở `QLThuVien.GUI/App.config`. Cấu hình mặc định sử dụng cơ chế tự tìm kết nối với Windows Authentication:

```xml
<connectionStrings>
  <add name="QLThuVienDB"
       connectionString="AUTO"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

Trong phần `<appSettings>`, kiểm tra tên database và instance SQL Server:

```xml
<add key="DatabaseName" value="QuanLyThuVien_DB" />
<add key="DatabasePreferredServer" value=".\SQLEXPRESS" />
```

Đổi `DatabasePreferredServer` nếu máy sử dụng instance khác. Ứng dụng thử instance ưu tiên trước, sau đó tìm instance dự phòng phù hợp như `(localdb)\MSSQLLocalDB`.

Khi chạy lần đầu, ứng dụng tạo database, schema và dữ liệu khởi tạo nếu database chưa có hoặc còn trống. Với database đã có dữ liệu, ứng dụng áp dụng các migration còn thiếu. Tài khoản Windows chạy ứng dụng cần có quyền tạo database khi cài mới và cập nhật schema khi nâng cấp.

Các script database nằm tại `QLThuVien.DAL/CoSoDuLieu/`.

### 4. Build và chạy

1. Chọn cấu hình **Release**.
2. Chọn **Build → Rebuild Solution**.
3. Nhấn **F5** hoặc **Ctrl + F5** để chạy.

Tệp thực thi sau khi build nằm tại:

```text
QLThuVien.GUI/bin/Release/QLThuVien.GUI.exe
```

### 5. Tài khoản trải nghiệm

Với database mới được tạo từ dữ liệu khởi tạo trong repository:

| Tên đăng nhập | Mật khẩu khởi tạo | Vai trò |
| --- | --- | --- |
| `admin` | `Admin@123` | Quản trị viên |

Đây là tài khoản phục vụ chạy thử trên database mẫu. Database đã sử dụng có thể đã thay đổi mật khẩu; cần đổi mật khẩu quản trị khi dùng dữ liệu thực tế.

Có thể chọn **Tra cứu sách nhanh** tại màn hình đăng nhập để trải nghiệm chế độ khách.

## Cấu hình trợ lý AI — tùy chọn

Tại **Trợ lý AI → Cấu hình trợ lý AI**, người có quyền cấu hình nhập endpoint, tên mô hình và khóa API của dịch vụ tương thích OpenAI Chat Completions, sau đó kiểm tra kết nối.

- Trợ lý kiểm tra phiên đăng nhập và quyền trước khi tra cứu dữ liệu nghiệp vụ.
- Với dữ liệu sách công khai, ứng dụng có thể gửi danh mục sách đã chọn lọc đến dịch vụ AI để diễn đạt kết quả.
- Khi AI online tắt, chưa cấu hình hoặc kết nối thất bại, kết quả tra cứu sách được hiển thị trực tiếp từ dữ liệu thư viện.
- Trợ lý chỉ đọc dữ liệu. Các thao tác lập phiếu, thu phạt, gia hạn và cập nhật tài khoản được thực hiện tại màn hình nghiệp vụ.

Khóa API được cấu hình trên máy chạy ứng dụng và cần giữ riêng khi chia sẻ mã nguồn.

## Đóng gói ứng dụng

Dự án có cấu hình Inno Setup tại `QuanLyThuVien.iss`. Xem các bước tạo bộ cài và yêu cầu môi trường trong [hướng dẫn đóng gói](HuongDanDongGoi.md).

## Tác giả

**Nguyễn Đức Thắng**  
GitHub: [thangndt201](https://github.com/thangndt201)

