# Kho Gốc Cài nhanh

Ứng dụng Windows nhỏ giúp cài phần mềm cho laptop, máy tính mới bằng một lần bấm. Bạn chọn phần mềm trên [khogoc.com](https://khogoc.com/cong-cu/cai-may-moi/) hoặc trong ứng dụng, ứng dụng gọi **winget**, trình cài phần mềm có sẵn trong Windows của Microsoft, để tải bộ cài từ máy chủ của chính nhà phát hành và cài vào máy.

Mã nguồn để công khai ở đây để bất kỳ ai cũng đọc được ứng dụng làm gì và không làm gì.

## Ứng dụng làm gì

- Lần đầu chạy, tự cài cho tài khoản Windows hiện tại vào `%LOCALAPPDATA%\Programs\KhoGoc`, không xin quyền quản trị.
- Đăng ký link `khogoc://` để nút "Cài bằng ứng dụng Kho Gốc" trên khogoc.com mở được ứng dụng.
- Tải danh mục phần mềm công khai tại https://khogoc.com/wp-json/kg/v1/winget-catalog. Chỉ cài gói có trong danh mục này.
- Trước khi cài, luôn hiện cửa sổ xác nhận: tên phần mềm, máy chủ tải bộ cài, thư mục cài và **nguyên văn lệnh winget sẽ chạy**. Bạn bấm Cài đặt thì mới chạy.
- Với phần mềm có bộ cài cho phép, bạn chọn được thư mục cài (ví dụ ổ D). Phần mềm không cho phép thì ghi rõ "luôn cài vào thư mục mặc định".

## Ứng dụng không làm

- Không tải hay chạy tệp nào từ máy chủ Kho Gốc. Bộ cài đi thẳng từ máy chủ nhà phát hành; winget kiểm mã băm SHA-256 của bộ cài trước khi chạy.
- Không nhận lệnh từ link. Link `khogoc://cai/<mã gói>` chỉ được đọc phần mã gói; mã nào không có trong danh mục thì bị từ chối và báo cho bạn. Tham số, ký tự lạ, đường dẫn có ký tự đặc biệt đều bị chặn (xem `Program.ParseLink`, `Winget.InstallArgs`).
- Không thu thập dữ liệu, không gửi thông tin máy hay danh sách phần mềm của bạn đi đâu. Kết nối mạng duy nhất của ứng dụng là tải danh mục từ khogoc.com (một yêu cầu GET, không kèm dữ liệu của bạn); còn lại là winget tải bộ cài từ nhà phát hành khi bạn bấm Cài đặt.
- Không chạy ngầm, không tự khởi động cùng Windows, không quảng cáo.

## Link từ website

```
khogoc://cai/VNGCorp.Zalo
khogoc://cai/VNGCorp.Zalo,UniKey.UniKey
```

Trình duyệt sẽ hỏi "Mở Kho Gốc Cài nhanh?" trước khi mở ứng dụng.

## Màn hình cảnh báo của Windows

Ứng dụng mới nên lần đầu chạy Windows SmartScreen có thể hiện "Windows đã bảo vệ máy tính của bạn". Đây là cách Windows đối xử với mọi chương trình chưa có nhiều người tải, không phải dấu hiệu mã độc. Trước khi bấm "Thông tin thêm → Vẫn chạy", bạn có thể tự kiểm:

1. **Mã băm:** trang [Releases](https://github.com/khogoc/cai-nhanh/releases) ghi SHA-256 của `KhoGocCaiNhanh.exe`. Trong PowerShell chạy `Get-FileHash .\KhoGocCaiNhanh.exe` và so.
2. **Nguồn gốc bản build:** mỗi bản phát hành được build tự động trên máy của GitHub từ đúng mã nguồn trong repo này và có chứng thực nguồn gốc. Kiểm bằng `gh attestation verify KhoGocCaiNhanh.exe --repo khogoc/cai-nhanh`.
3. **Mã nguồn:** đọc thư mục `src/`, khoảng 900 dòng C#.

## Build từ mã nguồn

Cần Windows và .NET SDK 8 trở lên.

```
dotnet build src/KhoGocCaiNhanh.csproj -c Release -o out
```

Ứng dụng nhắm .NET Framework 4.8, có sẵn trên Windows 10 (bản 1903 trở lên) và Windows 11, nên tệp chỉ khoảng 100 KB và không cần cài thêm gì. winget cần Windows 10 bản 1809 trở lên.

## Gỡ ứng dụng

Cài đặt → Ứng dụng → Kho Gốc Cài nhanh → Gỡ cài đặt. Phần mềm đã cài bằng ứng dụng vẫn giữ nguyên.

## Chính sách ký mã

Xem [CODE_SIGNING.md](CODE_SIGNING.md).

## Giấy phép

[MIT](LICENSE).

---

**English summary.** Kho Gốc Cài nhanh is a small open-source Windows helper for [khogoc.com](https://khogoc.com). It installs software from a curated public catalog by calling Microsoft's `winget`, always showing the exact command and asking for confirmation first. Installers are downloaded from each publisher's own servers and hash-checked by winget. The app accepts only catalog package IDs from `khogoc://` links, collects no data, and runs without admin rights.
