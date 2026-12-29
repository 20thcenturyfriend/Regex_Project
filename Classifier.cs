using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using static Microsoft.IO.RecyclableMemoryStreamManager;
using static NPOI.SS.Format.CellNumberFormatter;

namespace RegexTest
{
    // Things to be done:
    // - Combine the restricted indicators if possible
    // - Explanation for Public matches/context/legal matches
    // - Group duplicate matches
    // - Test datasets
    // - Readme update

    // Stores the classification result and all detected indicators
    public class ClassificationResult
    {
        public string Level { get; set; } = "";
        public List<string> PublicMatches { get; set; } = new();
        public List<string> PublicContextMatches { get; set; } = new();
        public List<string> LegalDocMatches { get; set; } = new();
        public List<string> InternalMatches { get; set; } = new();
        public List<string> InternalTopicMatches { get; set; } = new(); // 'Topic matches' are for terms that require review. Will NOT trigger a classification
        public List<string> ConfidentialMatches { get; set; } = new();
        public List<string> ConfidentialTopicMatches { get; set; } = new();
        public List<string> RestrictedMatches { get; set; } = new();
        public List<string> RestrictedTopicMatches { get; set; } = new();
        public List<string> RestrictedIdMatches { get; set; } = new();
        public List<string> PaymentCardMatches { get; set; } = new();
        public List<string> PassportMatches { get; set; } = new();
        public List<string> StampMatches { get; set; } = new();
        public List<string> PossibleIdMatches { get; set; } = new();
        public List<string> PossiblePasswordMatches { get; set; } = new();
    }

    // Regex detection and sensitivity classification
    internal class Classifier
    {
        // Regex patterns
        private readonly Regex publicPattern;
        private readonly Regex publicContextPattern;
        private readonly Regex legalDocPattern;
        private readonly Regex internalTopicPattern;
        private readonly Regex internalPattern;
        private readonly Regex confidentialTopicPattern;
        private readonly Regex confidentialPattern;

        // Restricted info check
        private readonly Regex credentialPattern;
        private readonly Regex privateKeyPattern;
        private readonly Regex resIdPattern;
        private readonly Regex healthRecordPattern;
        private readonly Regex restrictedTopicPattern;
        private readonly Regex paymentCardPattern;
        private readonly Regex passportPattern;
        private readonly Regex stampPattern;

        private readonly Regex possibleIdPattern;
        private readonly Regex possiblePasswordPattern;

        public Classifier()
        {
            // Public
            publicPattern = new Regex(@"\b(?:thông\s+cáo\s+báo\s+chí|thông\s+báo\s+công\s+khai|báo\s+cáo\s+(?:đã\s+công\s+bố|công\s+khai)|tài\s+liệu\s+giới\s+thiệu\s+sản\s+phẩm|công\s+bố\s+rộng\s+rãi|đăng\s+tải\s+rộng\s+rãi|được\s+phê\s+duyệt\s+công\s+bố|phát\s+hành\s+công\s+khai)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            publicContextPattern = new Regex(@"\b(?:Cổng\s+(?:TTĐT|thông\s+tin\s+điện\s+tử|dịch vụ công)|Công\s+báo|TTXVN|Báo\s+Nhân\s+Dân|Báo\s+điện\s+tử|Website\s+chính\s+thức)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            legalDocPattern = new Regex(@"(?im)^[ \t]*(?:[-•][ \t]*)?(?:NGHỊ[ \t]+ĐỊNH|QUYẾT[ \t]+ĐỊNH|THÔNG[ \t]+TƯ|NGHỊ[ \t]+QUYẾT|CHỈ[ \t]+THỊ|LUẬT)\b[^\r\n]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // For the others: A keyword mentioning a sensitive topic is a weak indicator need further review
            // A field containing a confirmed sensitive value is a strong indicator

            // Internal
            internalTopicPattern = new Regex(@"\b(?:tài\s+liệu\s+nội\s+bộ|tài\s+liệu\s+lưu\s+hành\s+nội\s+bộ|phạm\s+vi\s+nội\s+bộ|quy\s+trình\s+nội\s+bộ|chỉ\s+lưu\s+hành\s+nội\s+bộ|thông\s+báo\s+(?:cho\s+)?nhân\s+viên|biên\s+bản\s+(?:cuộc\s+)?họp|dành\s+cho\s+cán\s+bộ\s+nhân\s+viên|thông\s+tin\s+nội\s+bộ)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            internalPattern = new Regex(@"(?im)^[ \t]*(?:TÀI\s+LIỆU\s+NỘI\s+BỘ|LƯU\s+HÀNH\s+NỘI\s+BỘ|CHỈ\s+LƯU\s+HÀNH\s+NỘI\s+BỘ)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Confidential
            confidentialTopicPattern = new Regex(@"\b(?:thông\s+tin\s+lương|mức\s+lương|lương\s+và\s+phúc\s+lợi|chế\s+độ\s+đãi\s+ngộ|thông\s+tin\s+khách\s+hàng|thông\s+tin\s+nhân\s+viên|dữ\s+liệu\s+khách\s+hàng|thông\s+tin\s+liên\s+hệ\s+khách\s+hàng|thông\s+tin\s+giao\s+dịch|chi\s+phí\s+hoạt\s+động|giá\s+nhà\s+cung\s+cấp|giá\s+cả\s+nhà\s+cung\s+cấp|dự\s+báo\s+tài\s+chính|hợp\s+đồng\s+(?:chưa\s+công\s+bố|không\s+công\s+khai)|hồ\s+sơ\s+nhân\s+sự|danh\s+sách\s+nhân\s+sự)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            confidentialPattern = new Regex(@"\b(?:" + @"(?:mức\s+lương|lương\s+cơ\s+bản|lương\s+tháng|thu\s+nhập|salary)" + @"(?:\s+của\s+[^:\r\n]{1,60})?" + @"\s*[:=]\s*(?:VND\s*)?[\d.,]+" + @"|(?:email|số\s+điện\s+thoại|địa\s+chỉ)" + @"\s+khách\s+hàng\s*[:=]\s*\S+" + @"|(?:giá\s+nhà\s+cung\s+cấp|giá\s+cả\s+nhà\s+cung\s+cấp|đơn\s+giá\s+nhà\s+cung\s+cấp)" +  @"\s*[:=]\s*(?:VND\s*)?[\d.,]+" + @"|(?:dự\s+báo\s+tài\s+chính|dự\s+báo\s+doanh\s+thu)" + @"\s*[:=]\s*\S+" + @")\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect restricted credentials followed by an actual value + allows some variations. Explicit passwords, keys, etc goes here
            credentialPattern = new Regex(@"\b(?:mật\s+khẩu|password|passwd|pwd" + @"|kh(?:óa|oá)\s+(?:riêng(?:\s+tư)?|bí\s+mật)" + @"|api[\s_-]?(?:key|secret)" + @"|(?:access|auth(?:entication)?|bearer)[\s_-]?token|token" + @"|mã\s+(?:truy\s+cập|xác\s+thực|đăng\s+nhập|định\s+danh\s+cá\s+nhân|OTP|PIN))\b" + @"[^\r\n:=]{0,20}?" + @"[:=]\s*[""']?" + @"(?![.…*•_\-]{3,})" + @"[^\s""']{6,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect private key file headers
            privateKeyPattern = new Regex(@"-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect labelled VN IDs under different formats
            resIdPattern = new Regex(@"(?<![\p{L}\p{N}])" + @"(?:(?:số\s+)?(?:CCCD|CMND|(?:thẻ\s+)?căn\s+cước(?:\s+công\s+dân)?)(?:\s+số)?|số\s+định\s+danh\s+cá\s+nhân)" + @"\s*[:#-]?\s*" + @"(?:0\d{2}\s?\d{3}\s?\d{3}\s?\d{3}|\d{9})(?!\d)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect 16-digit payment cards
            paymentCardPattern = new Regex(@"(?<![\p{L}\p{N}])(?:\d{16}|\d{4}(?:[ -]\d{4}){3})(?![\p{L}\p{N}])", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect passport label and number
            passportPattern = new Regex(@"\b(?:số\s+hộ\s+chiếu|hộ\s+chiếu|passport)\s*[:#-]?\s*([A-Z]\d{7})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect a patient record
            healthRecordPattern = new Regex(@"\b(?:bệnh\s+nhân|họ\s+tên\s+bệnh\s+nhân)\s*[:：]?\s*" + @"(?![.…*_\-])[^ \r\n][^\r\n]{0,80}?" + @"[\s\S]{0,300}?" + @"\b(?:chẩn\s+đoán|tiền\s+sử\s+bệnh|kết\s+quả\s+xét\s+nghiệm|phác\s+đồ\s+điều\s+trị)\s*[:：]\s*" + @"(?![.…*_\-])\S[^\r\n]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect official confidentiality stamps. Uppercase only
            stampPattern = new Regex(@"(?m)^[ \t]*(?:TUYỆT[ \t]+MẬT|TỐI[ \t]+MẬT|MẬT)[ \t]*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            restrictedTopicPattern = new Regex(@"\b(?:hồ\s+sơ\s+sức\s+kh(?:ỏe|oẻ)|hồ\s+sơ\s+bệnh\s+án|dữ\s+liệu\s+y\s+tế|dữ\s+liệu\s+(?:sinh\s+học|nhận\s+dạng\s+sinh\s+trắc\s+học)|thông\s+tin\s+sinh\s+trắc\s+học|kh(?:óa|oá)\s+mã\s+hóa\s+riêng\s+tư)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Possible IDs and passwords that require further review
            possibleIdPattern = new Regex(@"(?<!\d)(?:\d{9}|\d{12})(?!\d)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            // Requires at least 8 characters, including a letter, a digit and one accepted special character. Excludes / . - and _
            possiblePasswordPattern = new Regex(@"(?<![\p{L}\p{N}_/.-])" + @"(?=[A-Za-z0-9!@#$%^&*+=?~]{8,}(?![\p{L}\p{N}_/.-]))" + @"(?=[A-Za-z0-9!@#$%^&*+=?~]*[A-Za-z])" + @"(?=[A-Za-z0-9!@#$%^&*+=?~]*\d)" + @"(?=[A-Za-z0-9!@#$%^&*+=?~]*[!@#$%^&*+=?~])" + @"[A-Za-z0-9!@#$%^&*+=?~]{8,}", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            
            // 2s timeout to help prevent problematic patterns from running indefinitely
        }

        private bool IsUrlOrDocReference(string value)
        {
            string cleaned = value.TrimEnd('.', ',', ';', ':', ')', ']', '}');
            bool isUrl = cleaned.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || cleaned.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || cleaned.StartsWith("www.", StringComparison.OrdinalIgnoreCase) || cleaned.Contains("://");
            bool isDocReference = Regex.IsMatch(cleaned, @"^\d+(?:/\d{4})?[-/][A-ZĐ][A-Za-zĐđ&]*(?:[-/][A-ZĐ][A-Za-zĐđ&]*)*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return isUrl || isDocReference;
        }

        // Remove spaces and hyphens. Check that the number contains exactly 16 digits. Apply the Luhn algorithm calc and return true only if valid
        private bool IsLuhnValid(string cardNumber)
        {
            string digits = Regex.Replace(cardNumber, @"\D", "");
            if (digits.Length != 16)
                return false;
            int sum = 0;
            bool doubleDigit = false;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int digit = digits[i] - '0';
                if (doubleDigit)
                {
                    digit *= 2;
                    if (digit > 9)
                        digit -= 9;
                }
                sum += digit;
                doubleDigit = !doubleDigit;
            }
            return sum % 10 == 0;
        }

        // Main classification method
        public ClassificationResult Classify(string text)
        {
            var result = new ClassificationResult();

            // Detect public doc context
            var publicContext = publicContextPattern.Matches(text);
            var legalDoc = legalDocPattern.Matches(text);
            var publicMatches = publicPattern.Matches(text);

            result.PublicContextMatches = publicContext.Cast<Match>().Select(m => m.Value).ToList();
            result.LegalDocMatches = legalDoc.Cast<Match>().Select(m => m.Value).ToList();

            // Detect weak topic indicators
            var internalTopics = internalTopicPattern.Matches(text);
            var confidentialTopics = confidentialTopicPattern.Matches(text);
            var restrictedTopics = restrictedTopicPattern.Matches(text);

            // Detect stronger indicators
            var confidentialMatches = confidentialPattern.Matches(text);
            var internalMatches = internalPattern.Matches(text);

            // Detect restriceted indicators
            var credentialMatches = credentialPattern.Matches(text);
            var privateKeyMatches = privateKeyPattern.Matches(text);
            var resIdMatches = resIdPattern.Matches(text);
            var healthRecordMatches = healthRecordPattern.Matches(text);
            var paymentCardMatches = paymentCardPattern.Matches(text).Cast<Match>().Where(m => IsLuhnValid(m.Value)).ToList();
            var passportMatches = passportPattern.Matches(text);
            var stampMatches = stampPattern.Matches(text);
            
            var possibleIdMatches = possibleIdPattern.Matches(text);
            var possiblePasswordMatches = possiblePasswordPattern.Matches(text);

            // Combine restricted indicators
            var restrictedMatches = credentialMatches.Cast<Match>().Concat(privateKeyMatches.Cast<Match>()).Concat(healthRecordMatches.Cast<Match>()).Concat(resIdMatches.Cast<Match>()).Concat(paymentCardMatches.Cast<Match>()).Concat(passportMatches.Cast<Match>()).ToList();

            result.PublicMatches = publicMatches.Cast<Match>().Select(m => m.Value).ToList();

            result.InternalTopicMatches = internalTopics.Cast<Match>().Select(m => m.Value).ToList();
            result.ConfidentialTopicMatches = confidentialTopics.Cast<Match>().Select(m => m.Value).ToList();
            result.RestrictedTopicMatches = restrictedTopics.Cast<Match>().Select(m => m.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            
            result.InternalMatches = internalMatches.Cast<Match>().Select(m => m.Value).ToList();
            result.ConfidentialMatches = confidentialMatches.Cast<Match>().Select(m => m.Value).ToList();
            
            result.RestrictedMatches = credentialMatches.Cast<Match>().Select(m => "[Phát hiện thông tin đăng nhập bảo mật]").Concat(privateKeyMatches.Cast<Match>().Select(m => "[Phát hiện khóa riêng tư bảo mật]")).Concat(healthRecordMatches.Cast<Match>().Select(m => "[Phát hiện hồ sơ sức khỏe]")).Concat(resIdMatches.Cast<Match>().Select(m => "[Phát hiện định danh cá nhân bảo mật]")).Concat(paymentCardMatches.Select(_ => "[Phát hiện số thẻ thanh toán bảo mật]")).Concat(passportMatches.Cast<Match>().Select(_ => "[Phát hiện số hộ chiếu bảo mật]")).ToList();
            //result.RestrictedIdMatches = resIdMatches.Cast<Match>().Select(m => "[Phát hiện định danh cá nhân bảo mật]").ToList();
            //result.PaymentCardMatches = paymentCardMatches.Select(_ => "[Phát hiện số thẻ thanh toán bảo mật]").ToList();
            //result.PassportMatches = passportMatches.Cast<Match>().Select(_ => "[Phát hiện số hộ chiếu bảo mật]").ToList();
            result.StampMatches = stampMatches.Cast<Match>().Select(m => m.Value).Distinct(StringComparer.Ordinal).ToList();

            // Filter possible passwords/IDs that overlap confirmed info + hide value
            result.PossiblePasswordMatches = possiblePasswordMatches.Cast<Match>().Where(m => !IsUrlOrDocReference(m.Value)).Where(possible => !credentialMatches.Cast<Match>().Any(confirmed => possible.Index < confirmed.Index + confirmed.Length && possible.Index + possible.Length > confirmed.Index)).Select(m => "[Có khả năng xuất hiện mật khẩu bảo mật]").ToList();
            result.PossibleIdMatches = possibleIdMatches.Cast<Match>().Where(possible => !resIdMatches.Cast<Match>().Any(confirmed => possible.Index < confirmed.Index + confirmed.Length && possible.Index + possible.Length > confirmed.Index)).Select(m => "[Có khả năng xuất hiện mã định danh bảo mật]").ToList();

            // Determine sensitivity level
            if (restrictedMatches.Count > 0 || resIdMatches.Count > 0 || paymentCardMatches.Count > 0 || passportMatches.Cast<Match>().Any() || stampMatches.Count > 0)
            {
                result.Level = "**RESTRICTED - HẠN CHẾ**";
            }
            else if (confidentialMatches.Count > 0)
            {
                result.Level = "**CONFIDENTIAL - BẢO MẬT**";
            }
            else if (internalMatches.Count > 0)
            {
                result.Level = "**INTERNAL - NỘI BỘ**";
            }
            else if (publicMatches.Count > 0 || publicContext.Count > 0 && legalDoc.Count > 0)
            {
                result.Level = "**PUBLIC - CÔNG KHAI**";
            }
            else
            {
                result.Level = "**UNCLASSIFIED - KHÔNG PHÂN LOẠI**";
            }
            return result;
        }
    }
}