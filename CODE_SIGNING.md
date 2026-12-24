# Chính sách ký mã / Code signing policy

## Trạng thái

Kho Gốc Cài nhanh đang chuẩn bị nộp đơn vào chương trình ký mã miễn phí cho phần mềm mã nguồn mở của SignPath Foundation. Khi được duyệt, các tệp phát hành cho Windows sẽ được ký với dòng ghi công:

> Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

Trước khi được duyệt, tệp phát hành chưa có chữ ký số. Mỗi tệp vẫn kèm mã SHA-256 và chứng thực nguồn gốc bản build của GitHub (xem README).

## Phạm vi

Chỉ ký tệp `KhoGocCaiNhanh.exe` được build bởi quy trình `.github/workflows/build.yml` của repo `khogoc/cai-nhanh` trên máy build do GitHub cung cấp. Không ký tệp build trên máy cá nhân, không ký tệp của bên thứ ba. Bộ cài của các phần mềm được cài qua ứng dụng do chính nhà phát hành của chúng ký, không thuộc phạm vi này.

## Vai trò / Team roles

| Vai trò | Người | Quyền |
|---|---|---|
| Committers, reviewers | Thành viên tài khoản [khogoc](https://github.com/khogoc) | Gửi và duyệt thay đổi |
| Approvers | Chủ tài khoản [khogoc](https://github.com/khogoc) | Duyệt từng yêu cầu ký bản phát hành |

Mọi thành viên bật xác thực hai lớp cho GitHub và SignPath.

## Quyền riêng tư / Privacy policy

Chương trình này không chuyển thông tin nào sang hệ thống mạng khác, trừ khi người dùng hoặc người cài đặt yêu cầu cụ thể. Cụ thể, ứng dụng chỉ:

- tải danh mục phần mềm công khai từ `https://khogoc.com/wp-json/kg/v1/winget-catalog` (không gửi kèm dữ liệu của người dùng);
- khi người dùng bấm Cài đặt, gọi winget của Microsoft để tải bộ cài từ máy chủ của nhà phát hành phần mềm đó.

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. It only downloads the public software catalog from khogoc.com and, when the user clicks Install, asks Microsoft's winget to download the chosen installer from its publisher.
