# Hướng dẫn đóng gói ứng dụng Quản lý Thư viện

## Bước 1. Build bản Release

- Mở file `QuanLyThuVien.sln` bằng Visual Studio.
- Trên thanh công cụ, chuyển từ **Debug** sang **Release**.
- Chọn **Build → Rebuild Solution** và chờ build thành công.
- Kiểm tra file `QLThuVien.GUI.exe` trong thư mục `QLThuVien.GUI\bin\Release`.

## Bước 2. Mở file cấu hình đóng gói

- Mở **Inno Setup Compiler**.
- Chọn **File → Open**, rồi mở file `QuanLyThuVien.iss` đã chuẩn bị trong project.

## Bước 3. Tạo bộ cài

- Chọn **Build → Compile**.
- Chờ quá trình đóng gói hoàn tất thành công.
- Mở thư mục `App` để lấy file `Setup_QuanLyThuVien_x64.exe`.

## Bước 4. Cài đặt và kiểm tra

- Chạy file bộ cài `.exe` vừa tạo.
- Làm theo hướng dẫn để hoàn tất cài đặt.
- Mở ứng dụng và kiểm tra hoạt động.

**Khi sửa code, cần Rebuild bản Release rồi Compile lại file `.iss` để cập nhật bộ cài.**
