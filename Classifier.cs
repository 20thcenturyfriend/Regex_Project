using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RegexTest
{
    // Stores the classification result and all detected indicators
    public class ClassificationResult
    {
        public string Level { get; set; } = "";
        public List<string> PublicMatches { get; set; } = new();
        public List<string> PublicContextMatches { get; set; } = new();
        public List<string> LegalDocMatches { get; set; } = new();
        public List<string> InternalMatches { get; set; } = new();
        public List<string> InternalTopicMatches { get; set; } = new();
        public List<string> ConfidentialMatches { get; set; } = new();
        public List<string> ConfidentialTopicMatches { get; set; } = new(); // Topic matches are terms that require context instead of auto triggering a classification
        public List<string> RestrictedMatches { get; set; } = new();
        public List<string> RestrictedIdMatches { get; set; } = new();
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
        private readonly Regex internalPattern;
        private readonly Regex internalMarkingPattern;
        private readonly Regex confidentialPattern;
        private readonly Regex confidentialDataPattern; // Labeled info

        // Restricted info check
        private readonly Regex credentialPattern;
        private readonly Regex privateKeyPattern;
        private readonly Regex resIdPattern;
        private readonly Regex healthRecordPattern;

        private readonly Regex possibleIdPattern;
        private readonly Regex possiblePasswordPattern;

        public Classifier()
        {
            // Public được đăng tải công khai
            publicPattern = new Regex(@"\b(thông cáo báo chí|thông báo công khai|báo cáo đã công bố|tài liệu giới thiệu sản phẩm|công bố rộng rãi|đăng tải rộng rãi|được phê duyệt công bố|phát hành công khai)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            publicContextPattern = new Regex(@"\b(?:Cổng\s+(?:TTĐT|thông\s+tin\s+điện\s+tử|dịch vụ công)|Công\s+báo|TTXVN|Báo\s+Nhân\s+Dân|Báo\s+điện\s+tử|Website\s+chính\s+thức)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            
            legalDocPattern = new Regex(@"(?im)^\s*(?:NGHỊ\s+ĐỊNH|QUYẾT\s+ĐỊNH|THÔNG\s+TƯ|NGHỊ\s+QUYẾT|CHỈ\s+THỊ|LUẬT)\b[^\r\n]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // For the next two: A keyword mentioning a sensitive topic is a weak indicator
            // A field containing an actual sensitive value is a strong indicator

            // Internal
            internalPattern = new Regex(@"\b(tài liệu nội bộ|phạm vi nội bộ|quy trình nội bộ|chỉ lưu hành nội bộ|thông báo nhân viên|biên bản họp|dành cho cán bộ nhân viên|thông tin nội bộ)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            internalMarkingPattern = new Regex(@"(?im)^\s*(?:TÀI\s+LIỆU\s+NỘI\s+BỘ|LƯU\s+HÀNH\s+NỘI\s+BỘ|CHỈ\s+LƯU\s+HÀNH\s+NỘI\s+BỘ)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Confidential
            confidentialPattern = new Regex(@"\b(thông tin lương|mức lương|chế độ đãi ngộ|thông tin khách hàng|thông tin nhân viên|dữ liệu khách hàng|thông tin liên hệ khách hàng|thông tin giao dịch|chi phí hoạt động|giá nhà cung cấp|dự báo tài chính|hợp đồng chưa công bố|hồ sơ nhân sự|danh sách nhân sự)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            confidentialDataPattern = new Regex(@"\b(?:" + @"(?:mức\s+lương|lương\s+cơ\s+bản|lương\s+tháng|thu\s+nhập|salary)" + @"(?:\s+của\s+[^:\r\n]{1,60})?" + @"\s*[:=]\s*(?:VND\s*)?[\d.,]+" + @"|(?:email|số\s+điện\s+thoại|địa\s+chỉ)" + @"\s+khách\s+hàng\s*[:=]\s*\S+" + @"|(?:giá\s+nhà\s+cung\s+cấp|giá\s+cả\s+nhà\s+cung\s+cấp|đơn\s+giá\s+nhà\s+cung\s+cấp)" +  @"\s*[:=]\s*(?:VND\s*)?[\d.,]+" + @"|(?:dự\s+báo\s+tài\s+chính|dự\s+báo\s+doanh\s+thu)" + @"\s*[:=]\s*\S+" + @")\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect restricted credentials followed by an actual value + allows some variations
            credentialPattern = new Regex(@"\b(?:mật\s+khẩu|password|passwd|pwd" + @"|kh(?:óa|oá)\s+(?:riêng(?:\s+tư)?|bí\s+mật)" + @"|api[\s_-]?(?:key|secret)" + @"|(?:access|auth(?:entication)?|bearer)[\s_-]?token|token" + @"|mã\s+(?:truy\s+cập|xác\s+thực|đăng\s+nhập|định\s+danh\s+cá\s+nhân|OTP|PIN))\b" + @"[^\r\n:=]{0,20}?" + @"[:=]\s*[""']?" + @"(?![.…*•_\-]{3,})" + @"[^\s""']{6,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect private-key file headers
            privateKeyPattern = new Regex(@"-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect labelled VN IDs under different formats
            resIdPattern = new Regex(@"(?<![\p{L}\p{N}])" + @"(?:(?:số\s+)?(?:CCCD|CMND|(?:thẻ\s+)?căn\s+cước(?:\s+công\s+dân)?)(?:\s+số)?|số\s+định\s+danh\s+cá\s+nhân)" + @"\s*[:#-]?\s*" + @"(?:0\d{2}\s?\d{3}\s?\d{3}\s?\d{3}|\d{9})(?!\d)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Detect a patient record containing both an identified patient and a populated medical detail.
            healthRecordPattern = new Regex(@"\b(?:bệnh\s+nhân|họ\s+tên\s+bệnh\s+nhân)\s*[:：]?\s*" + @"(?![.…*_\-])[^ \r\n][^\r\n]{0,80}?" + @"[\s\S]{0,300}?" + @"\b(?:chẩn\s+đoán|tiền\s+sử\s+bệnh|kết\s+quả\s+xét\s+nghiệm|phác\s+đồ\s+điều\s+trị)\s*[:：]\s*" + @"(?![.…*_\-])\S[^\r\n]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Possible IDs and passwords that require manual inspection
            possibleIdPattern = new Regex(@"(?<!\d)(?:\d{9}|\d{12})(?!\d)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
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
            var internalTopics = internalPattern.Matches(text);
            var confidentialTopics = confidentialPattern.Matches(text);

            // Detect stronger indicators
            var confidentialMatches = confidentialDataPattern.Matches(text);
            var internalMarkings = internalMarkingPattern.Matches(text);

            // Detect restriceted indicators
            var credentialMatches = credentialPattern.Matches(text);
            var privateKeyMatches = privateKeyPattern.Matches(text);
            var resIdMatches = resIdPattern.Matches(text);
            var healthRecordMatches = healthRecordPattern.Matches(text);

            var possibleIdMatches = possibleIdPattern.Matches(text);
            var possiblePasswordMatches = possiblePasswordPattern.Matches(text);

            // Combine confirmed Restricted indicators for classification.
            var restrictedMatches = credentialMatches.Cast<Match>().Concat(privateKeyMatches.Cast<Match>()).Concat(healthRecordMatches.Cast<Match>()).ToList();

            // Store other indicators
            result.PublicMatches = publicMatches.Cast<Match>().Select(m => m.Value).ToList();

            // Store weak indicators for review
            result.InternalTopicMatches = internalTopics.Cast<Match>().Select(m => m.Value).ToList();
            result.ConfidentialTopicMatches = confidentialTopics.Cast<Match>().Select(m => m.Value).ToList();

            // Store confirmed Confidential indicators
            result.ConfidentialMatches = confidentialMatches.Cast<Match>().Select(m => m.Value).ToList();

            // Do NOT print actual credentials
            result.RestrictedMatches = credentialMatches.Cast<Match>().Select(m => "[Credential detected - value classified]").Concat(privateKeyMatches.Cast<Match>().Select(m => "[Private key header detected]")).Concat(healthRecordMatches.Cast<Match>().Select(m => "[Possible health record detected]")).ToList();

            // Do NOT expose actual IDs
            result.RestrictedIdMatches = resIdMatches.Cast<Match>().Select(m => "[Personal ID detected - value classified]").ToList();

            // Filter possible passwords that overlap confirmed info + hide value
            result.PossiblePasswordMatches = possiblePasswordMatches.Cast<Match>().Where(m => !IsUrlOrDocReference(m.Value)).Where(possible => !credentialMatches.Cast<Match>().Any(confirmed => possible.Index < confirmed.Index + confirmed.Length && possible.Index + possible.Length > confirmed.Index)).Select(m => m.Value).ToList();

            // Filter possible IDs that overlap confirmed ID matches + hide value
            result.PossibleIdMatches = possibleIdMatches.Cast<Match>().Where(possible => !resIdMatches.Cast<Match>().Any(confirmed => possible.Index < confirmed.Index + confirmed.Length && possible.Index + possible.Length > confirmed.Index)).Select(m => "[Possible ID - value hidden]").ToList();

            // Determine sensitivity level
            if (restrictedMatches.Count > 0 || resIdMatches.Count > 0)
            {
                result.Level = "**RESTRICTED - HẠN CHẾ**";
            }
            else if (confidentialMatches.Count > 0)
            {
                result.Level = "**CONFIDENTIAL - BẢO MẬT**";
            }
            else if (internalMarkings.Count > 0)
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