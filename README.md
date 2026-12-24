# Regex_Project

Overview:
- Nhập đường dẫn đến văn bản hay tài liệu .txt hay .docx
- Chương trình kiểm tra định dạng và khả năng truy cập của file
- Nội dung tài liệu được trích xuất
- Regex Pattern được áp dụng để tìm kiếm các chỉ báo theo nội dung được định nghĩa trước
- Xác định mức độ nhạy cảm được đề xuất
- Hiển thị kết quả, có thể tiếp tục phân tích tài liệu khác hay thoát chương trình

Chương trình cho phép người dùng nhập đường dẫn đến file cần kiểm tra. Định dạng file được hỗ trợ gồm .txt và .docx
Nội dung tài liệu sẽ được trích xuất, phân tích bằng Regex Pattern và đưa ra mức độ nhạy cảm được đề xuất, dựa trên  mức độ phân loại dữ liệu:
- Public: Dữ liệu công khai.
- Internal: Dữ liệu nội bộ.
- Confidential: Dữ liệu mật.
- Restricted: Dữ liệu hạn chế truy cập.
- Nếu không phát hiện được các chỉ báo phù hợp, chương trình sẽ trả về kết quả Unclassified - Không phân loại

Trong chương trình Regex được dùng để xác định sự xuất hiện của các từ khóa và cụm từ liên quan đến mức độ nhạy cảm của dữ liệu
> VD: string pattern = @"\b(thông tin khách hàng|thông tin lương)\b";
Tìm 2 cụm 'thông tin khách hàng' và 'thông tin lương'
Thành phần Regex:
- \b: Xác định ranh giới từ
- (x|y|z): Tìm x, y hay z
- \s*: Cho phép có hoặc không có khoảng trống
- \d: Đại diện cho chữ số
- {9,12}: Số lượng ký tự (9 đến 12)
- [:=]: Tìm ký tự (: hoặc =)

Chương trình dùng thư viện System.Text.RegularExpressions
> VD: MatchCollection matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
Trong đó:
- text: Văn bản cần phân tích
- pattern: Regex Pattern được dùng để tìm
- RegexOptions.IgnoreCase: Để nhận diện từ khóa không phân biệt chữ hoa chữ thường
- MatchCollection: Lưu trữ các kết quả tìm
- matches.Count: Số lượng kết quả tìm thấy

Regex pattern: Các từ khóa tìm được cho từng cấp độ
** Public:
- Thông cáo báo chí
- Thông báo công khai
- Báo cáo đã công bố
- Tài liệu giới thiệu sản phẩm
- Công bố rộng rãi
- Được phê duyệt công bố

** Internal:
- Tài liệu nội bộ
- Thông báo nhân viên
- Quy trình nội bộ
- Biên bản họp
- Chỉ lưu hành nội bộ
- Dành cho cán bộ nhân viên
- Thông tin nội bộ

** Confidential:
- Thông tin lương
- Mức lương
- Chế độ đãi ngộ
- Thông tin khách hàng
- Dữ liệu khách hàng
- Thông tin liên hệ khách hàng
- Giá nhà cung cấp
- Dự báo tài chính
- Hợp đồng chưa công bố
- Hồ sơ nhân sự

** Restricted:
- Dữ liệu sinh trắc học
- Thông tin sinh trắc học
- Hồ sơ sức khỏe
- Bệnh án
- Hồ sơ bệnh án
- Dữ liệu y tế nhạy cảm
- Thông tin sức khỏe cá nhân

(Những từ khóa sau cần có dấu ':' hay '=' và một lượng ký tự/chữ số nhất định tiếp nối mới phân loại thành Restricted:)
- Mật khẩu
- Mã truy cập
- Khóa riêng
- Khóa bí mật
- Khóa API
- API Key
- Password
- API Secret
- Access Token
- Authentication Token
- Số CCCD
- Số CMND

Nếu trong văn bản hiện dãy ký tự/chữ số phù hợp số lượng nhưng không theo sau những từ khóa trên, chương trình sẽ phân loại thành 'possible matches' được coi là một nhận dạng có khả năng cần xem xét (không tự động phân loại thành Restricted)

Chương trình lựa chọn mức độ nhạy cảm cao nhất được phát hiện
> VD: Nếu văn bản chứa cả từ khóa 'thông tin lương' và thông tin mật khẩu có giá trị theo sau như 'Mật khẩu: Ab!123456' cùng lúc, chương trình sẽ đề xuất mức Restricted thay vì Confidential
