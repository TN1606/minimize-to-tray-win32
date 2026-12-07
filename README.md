# MinimizeToTray (Thu nhỏ cửa sổ xuống khay hệ thống)

**MinimizeToTray** là tiện ích nhẹ, chạy nền cho Windows giúp bạn ẩn bất kỳ cửa sổ đang mở nào xuống khay hệ thống (System Tray) chỉ với một tổ hợp phím tắt. Giúp thanh tác vụ (Taskbar) luôn gọn gàng và đảm bảo sự riêng tư nhanh chóng khi cần.

---

## 🚀 Tính năng nổi bật

- ⚡ **Siêu nhẹ & Chạy ngay lập tức:** Dung lượng file chỉ ~24 KB, không yêu cầu cài đặt thêm bất kỳ phần mềm hay runtime bên ngoài.
- ⌨️ **Phím tắt toàn cục (Global Hotkeys):**
  - **Ẩn cửa sổ đang chọn:** `Ctrl + Alt + Down` *(hoặc `Win + Alt + Z`)*
  - **Hiện lại cửa sổ vừa ẩn:** `Ctrl + Alt + Up` *(hoặc `Win + Alt + X`)*
  - **Hiện lại tất cả cửa sổ:** `Ctrl + Alt + A`
- 🖱️ **Thao tác chuột tiện lợi trên khay:**
  - **Click chuột trái vào icon:** Khôi phục ngay cửa sổ gần nhất vừa ẩn.
  - **Double click vào icon:** Khôi phục lại toàn bộ tất cả cửa sổ đang ẩn.
  - **Click chuột phải vào icon:** Mở menu hiển thị danh sách tất cả các cửa sổ đang ẩn (kèm icon và tiêu đề ứng dụng) để bạn chọn mở lại riêng từng cửa sổ theo ý muốn.
- 🛡️ **An toàn tuyệt đối:**
  - Khi thoát ứng dụng, tất cả các cửa sổ đang ẩn sẽ **tự động được khôi phục nguyên vẹn**, không lo bị mất hay kẹt cửa sổ.
  - Tự động bỏ qua màn hình Desktop, Taskbar để tránh ẩn nhầm các thành phần hệ thống.
  - Tự động dọn dẹp nếu tiến trình của cửa sổ bị đóng từ bên ngoài.
- ⚙️ **Khởi động cùng Windows:** Có thể bật/tắt trực tiếp chỉ với 1 click trong menu chuột phải.
- 🛠️ **Tùy chỉnh phím tắt dễ dàng:** Hỗ trợ đổi phím tắt theo ý thích qua file `config.ini`.

---

## 📂 Danh sách tệp trong thư mục

- `MinimizeToTray.exe` *(tạo ra sau khi chạy `build.bat` / `build.ps1`)*: Ứng dụng chạy trực tiếp (nhấp đúp để khởi chạy).
- [config.ini](./config.ini): File cấu hình phím tắt và thông báo.
- [Program.cs](./Program.cs): Toàn bộ mã nguồn C# (.NET WinForms & Win32 API).
- [build.bat](./build.bat): File lệnh batch tự động biên dịch lại mã nguồn bằng `csc.exe`.
- [build.ps1](./build.ps1): Script PowerShell để biên dịch lại mã nguồn.
- [app.ico](./app.ico): Biểu tượng ứng dụng.

---

## 🛠️ Hướng dẫn sử dụng

1. **Biên dịch & Khởi chạy ứng dụng:**
   - Chạy [build.bat](./build.bat) (hoặc [build.ps1](./build.ps1)) để tạo `MinimizeToTray.exe` bằng trình biên dịch `.NET Framework` (`csc.exe`) có sẵn trên Windows.
   - Nhấp đúp vào `MinimizeToTray.exe`.
   - Biểu tượng mũi tên xanh hướng xuống sẽ xuất hiện tại khay hệ thống (góc dưới bên phải màn hình).

2. **Cách ẩn cửa sổ:**
   - Bấm chuột vào bất kỳ cửa sổ nào bạn muốn ẩn (trình duyệt, game, tài liệu, thư mục...).
   - Nhấn tổ hợp phím **`Ctrl + Alt + Down`** (hoặc **`Win + Alt + Z`**).
   - Cửa sổ sẽ biến mất khỏi màn hình và thanh tác vụ, kèm theo thông báo nhỏ ở khay hệ thống.

3. **Cách hiện lại cửa sổ:**
   - **Cách 1:** Nhấn **`Ctrl + Alt + Up`** để hiện lại cửa sổ vừa ẩn.
   - **Cách 2:** Click chuột trái vào biểu tượng dưới khay hệ thống.
   - **Cách 3:** Click chuột phải vào biểu tượng khay, danh sách các cửa sổ đang ẩn sẽ hiện ra, nhấp vào tên cửa sổ bạn muốn mở lại.
   - **Cách 4:** Nhấn **`Ctrl + Alt + A`** hoặc double click icon khay để mở lại tất cả.

4. **Tùy chỉnh phím tắt:**
   - Mở file [config.ini](./config.ini) bằng Notepad hoặc bất kỳ trình soạn thảo nào.
   - Thay đổi các giá trị phím tắt (ví dụ: `HideHotkey=Ctrl+Shift+H`, `RestoreLastHotkey=Ctrl+Shift+U`).
   - Lưu file và khởi động lại ứng dụng.

5. **Biên dịch lại từ mã nguồn (nếu có chỉnh sửa code):**
   - Chỉ cần nhấp đúp vào file [build.bat](./build.bat) để tạo lại file `.exe` mới trong 2 giây!
