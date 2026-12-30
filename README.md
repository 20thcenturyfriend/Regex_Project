# Regex_Project
Overview:
Chương trình có 2 mode:
> 1 – Analyse a single document
Nhập đường dẫn đến tài liệu .txt hoặc .docx. Chương trình sẽ phân tích nội dung và hiển thị mức độ nhạy cảm được đề xuất cùng các kết quả được phát hiện

> 2 – Run automated evaluation
Nhập đường dẫn đến labels.csv trong folder TestDataset. Chương trình sẽ tự động kiểm thử các file bên trong, so sánh kết quả phân loại với label có sẵn và hiển thị độ chính 
Định dạng file được hỗ trợ gồm .txt và .docx

Nội dung tài liệu sẽ được trích xuất, phân tích bằng Regex Pattern và đưa ra mức độ nhạy cảm được đề xuất, dựa trên  mức độ phân loại dữ liệu:
- Public - Dữ liệu công khai: Các cụm từ liên quan đến hay chỉ báo về nguồn của thông tin đã được công bố, phân phối công khai
- Internal - Dữ liệu nội bộ: Các dấu hiệu cho thấy tài liệu chỉ được lưu hành trong phạm vi tổ chức
- Confidential - Dữ liệu mật: Các trường thông tin thực tế như mức lương, dữ liệu liên hệ khách hàng và giá nhà cung cấo
- Restricted - Dữ liệu hạn chế truy cập: Thông tin xác thực, private keys, số định danh cá nhân, số hộ chiếu, số thẻ thanh toán và hồ sơ sức khỏe có thông tin bệnh nhân
- Nếu không phát hiện được các chỉ báo phù hợp, chương trình sẽ trả về kết quả Unclassified - Không phân loại

Chương trình phân biệt giữa việc đề cập đến một chủ đề nhạy cảm và nếu file chứa dữ liệu nhạy cảm thực tế
- Dương tính: Tài liệu thực sự chứa thông tin nhạy cảm như thông tin lương cá nhân, số CCCD, mật khẩu hoặc hồ sơ sức khỏe đã điền
- Âm tính: Tài liệu chỉ đề cập đến chủ đề nhạy cảm nhưng không chứa dữ liệu nhạy cảm thực tế như văn bản pháp luật, hướng dẫn bảo mật hoặc biểu mẫu chưa điền

Một số 'topic indicators' chỉ được hiển thị để chú ý và không tự động quyết định mức phân loại
Khi phát hiện nhiều mức độ nhạy cảm, mức cao nhất được ưu tiên

Chương trình hỗ trợ kiểm thử bằng dataset đã gán nhãn. File labels.csv lưu trữ nhãn phân loại được xác định trước khi chạy chương trình và ý do tài liệu được gán nhãn tương ứng
- Đọc danh sách file, nội dung bên trong và nhãn đúng từ labels.csv
- Sử dụng Regex Classifier để xác định mức độ nhạy cảm
- So sánh nhãn dự đoán với nhãn đúng
- Ghi nhận kết quả đúng hoặc sai
- Tính tỷ lệ % phân loại chính xác 

**Vấn đề còn gặp:
- Dấu độ mật không được hiển thị một cách đều đặn. Có lần thử hiện, nhiều lần không
> stampPattern = new Regex(@"(?m)^[ \t]*(?:TUYỆT[ \t]+MẬT|TỐI[ \t]+MẬT|MẬT)[ \t]*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
