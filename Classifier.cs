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
        public List<string> InternalMatches { get; set; } = new();
        public List<string> ConfidentialMatches { get; set; } = new();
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
        private readonly Regex internalPattern;
        private readonly Regex confidentialPattern;
        private readonly Regex restrictedPattern;
        private readonly Regex resIdPattern;

        private readonly Regex possibleIdPattern;
        private readonly Regex possiblePasswordPattern;

        public Classifier()
        {
            // Public 
            publicPattern = new Regex(@"\b(thông cáo báo chí|thông báo công khai|báo cáo đã công bố|tài liệu giới thiệu sản phẩm|công bố rộng rãi|được phê duyệt công bố)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Internal
            internalPattern = new Regex(@"\b(tài liệu nội bộ|thông báo nhân viên|quy trình nội bộ|biên bản họp|chỉ lưu hành nội bộ|dành cho cán bộ nhân viên|thông tin nội bộ)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Confidential
            confidentialPattern = new Regex(@"\b(thông tin lương|mức lương|chế độ đãi ngộ|thông tin khách hàng|dữ liệu khách hàng|thông tin liên hệ khách hàng|giá nhà cung cấp|dự báo tài chính|hợp đồng chưa công bố|hồ sơ nhân sự)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Restricted
            restrictedPattern = new Regex(@"\b(password|mật khẩu|mã truy cập|khóa riêng|khóa bí mật|khóa API|API key|API secret|access token|authentication token)\b\s*[:=]\s*[""']?[^""'\s]{6,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Clearly labelled IDs
            resIdPattern = new Regex(@"\b(?:số\s*)?(?:CCCD|CMND|căn cước công dân)\s*[:#-]?\s*(?:\d{9}|\d{12})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // Possible IDs and passwords that require manual inspection
            possibleIdPattern = new Regex(@"(?<!\d)(?:\d{9}|\d{12})(?!\d)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            possiblePasswordPattern = new Regex(@"(?<![\p{L}\p{N}_])(?=[^\s""']{6,}(?!\S))(?=[^\s""']*[A-Za-z])(?=[^\s""']*\d)[^\s""']{6,}", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

            // 2s timeout to help prevent problematic patterns from running indefinitely
        }

        // Main classification method
        public ClassificationResult Classify(string text)
        {
            var result = new ClassificationResult();

            // Detect matches
            var publicMatches = publicPattern.Matches(text);
            var internalMatches = internalPattern.Matches(text);
            var confidentialMatches = confidentialPattern.Matches(text);
            var restrictedMatches = restrictedPattern.Matches(text);
            var resIdMatches = resIdPattern.Matches(text);

            var possibleIdMatches = possibleIdPattern.Matches(text);
            var possiblePasswordMatches = possiblePasswordPattern.Matches(text);

            // Store confirmed matches
            result.PublicMatches = publicMatches.Cast<Match>().Select(m => m.Value).ToList();

            result.InternalMatches = internalMatches.Cast<Match>().Select(m => m.Value).ToList();

            result.ConfidentialMatches = confidentialMatches.Cast<Match>().Select(m => m.Value).ToList();

            result.RestrictedMatches = restrictedMatches.Cast<Match>().Select(m => m.Value).ToList();

            result.RestrictedIdMatches = resIdMatches.Cast<Match>().Select(m => m.Value).ToList();

            // Remove possible password matches that overlap confirmed findings
            result.PossiblePasswordMatches = possiblePasswordMatches.Cast<Match>().Where(possible => !restrictedMatches.Cast<Match>().Any(confirmed =>possible.Index < confirmed.Index + confirmed.Length && possible.Index + possible.Length > confirmed.Index)).Select(m => m.Value).ToList();

            // Remove possible IDs that overlap confirmed ID matches
            result.PossibleIdMatches = possibleIdMatches.Cast<Match>().Where(possible => !resIdMatches.Cast<Match>().Any(confirmed => possible.Index < confirmed.Index + confirmed.Length && possible.Index + possible.Length > confirmed.Index)).Select(m => m.Value).ToList();

            // Determine sensitivity level
            if (restrictedMatches.Count > 0 || resIdMatches.Count > 0)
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
            else if (publicMatches.Count > 0)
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