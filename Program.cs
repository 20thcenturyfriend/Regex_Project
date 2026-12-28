using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using NPOI.XWPF.UserModel;
using NPOI.XWPF.Extractor;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

// Ask the user for a file, validate the path, read doc, display results, and handle retries

while (true)
{
    #region Input file
    // Ask for file input. Keep asking until a valid type is entered
    string filePath = "";
    while (true)
    {
        Console.Write("Enter the path to your .txt or .docx file (enter 'exit' to quit): ");
        filePath = Console.ReadLine() ?? "";
        filePath = filePath.Trim().Trim('"'); // In case its pasted with quotes

        // Allow the user to exit
        if (filePath.Equals("exit", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        // Check if the file exists
        if (!File.Exists(filePath))
        {
            Console.WriteLine("Error: Cannot find file x_x Try again");
            continue;
        }
        // Check file extension **.txt or .docx only**
        string extension = Path.GetExtension(filePath).ToLower();
        if (extension != ".txt" && extension != ".docx")
        {
            Console.WriteLine("Error: .txt or .docx files only please x_x");
            continue;
        }
        // Valid file found
        break;
    }

    // Read the file contents and stores it in the text variable
    string text;
    try
    {
        text = ReadDocumentText(filePath);
        text = text.Normalize(NormalizationForm.FormC);
    }
    catch (Exception ex)
    {
        Console.WriteLine("\nError reading doc: " + ex.Message);
        Console.WriteLine("Try another file");
        continue;
    }
    #endregion

    #region Content indicators
    // Define patterns. Find basic keywords for each data classification level
    string publicPattern = @"\b(thông cáo báo chí|thông báo công khai|báo cáo đã công bố|tài liệu giới thiệu sản phẩm|công bố rộng rãi|được phê duyệt công bố)\b";
    string internalPattern = @"\b(tài liệu nội bộ|thông báo nhân viên|quy trình nội bộ|biên bản họp|chỉ lưu hành nội bộ|dành cho cán bộ nhân viên|thông tin nội bộ)\b";
    string confidentialPattern = @"\b(thông tin lương|mức lương|chế độ đãi ngộ|thông tin khách hàng|dữ liệu khách hàng|thông tin liên hệ khách hàng|giá nhà cung cấp|dự báo tài chính|hợp đồng chưa công bố|hồ sơ nhân sự)\b";
    string restrictedPattern = @"\b(dữ liệu sinh trắc học|thông tin sinh trắc học|hồ sơ sức khỏe|bệnh án|hồ sơ bệnh án|dữ liệu y tế nhạy cảm|thông tin sức khỏe cá nhân)\b" + @"|\b(password|mật khẩu|mã truy cập|khóa riêng|khóa bí mật|khóa API|API key|API secret|access token|authentication token)\b\s*[:=]\s*[""']?[^""'\s]{6,}"; // First batch are detected by itself, second batch requires the following to match at least 6 characters, not including space or quotation marks, after a : or =
    string resIdPattern = @"\b(?:số\s*)?(?:CCCD|CMND|căn cước công dân)\s*[:#-]?\s*(?:\d{9}|\d{12})\b";

    // String of characters that are potentially passkeys or IDs, but not definitive and requires further inspection 
    string possibleIdPattern = @"(?<!\d)(?:\d{9}|\d{12})(?!\d)";
    string possiblePasswordPattern = @"(?<![\p{L}\p{N}_])(?=[^\s""']{6,}(?!\S))(?=[^\s""']*[A-Za-z])(?=[^\s""']*\d)[^\s""']{6,}";

    // Match text, whether upper or lowercase, in each sensitivity level
    MatchCollection publicMatches = Regex.Matches(text, publicPattern, RegexOptions.IgnoreCase);
    MatchCollection internalMatches = Regex.Matches(text, internalPattern, RegexOptions.IgnoreCase);
    MatchCollection confidentialMatches = Regex.Matches(text, confidentialPattern, RegexOptions.IgnoreCase);
    MatchCollection restrictedMatches = Regex.Matches(text, restrictedPattern, RegexOptions.IgnoreCase);
    MatchCollection resIdMatches = Regex.Matches(text, resIdPattern, RegexOptions.IgnoreCase);

    MatchCollection possibleIdMatches = Regex.Matches(text, possibleIdPattern, RegexOptions.IgnoreCase);
    MatchCollection possiblePasswordMatches = Regex.Matches(text, possiblePasswordPattern, RegexOptions.IgnoreCase);

    // Filter possible ID/password from solid leads to avoid overlap
    var filteredPossiblePasswordMatches = possiblePasswordMatches
        .Cast<Match>()
        .Where(possiblePassword => !restrictedMatches
            .Cast<Match>()
            .Any(restricted =>
                possiblePassword.Index < restricted.Index + restricted.Length &&
                possiblePassword.Index + possiblePassword.Length > restricted.Index))
        .ToList();

    var filteredPossibleIdMatches = possibleIdMatches
    .Cast<Match>()
    .Where(possibleId => !resIdMatches
        .Cast<Match>()
        .Any(id =>
            possibleId.Index < id.Index + id.Length &&
            possibleId.Index + possibleId.Length > id.Index))
    .ToList();
    #endregion

    #region Classification
    // Determine sensitivity level. Also ensures that once a higher level is found it doesn't select a lower one
    string level;
    if (restrictedMatches.Count > 0 || resIdMatches.Count > 0)
    {
        level = "**RESTRICTED - HẠN CHẾ**";
    }
    else if (confidentialMatches.Count > 0)
    {
        level = "**CONFIDENTIAL - BẢO MẬT**";
    }
    else if (internalMatches.Count > 0)
    {
        level = "**INTERNAL - NỘI BỘ**";
    }
    else if (publicMatches.Count > 0)
    {
        level = "**PUBLIC - CÔNG KHAI**";
    }
    else
    {
        level = "**UNCLASSIFIED - KHÔNG PHÂN LOẠI**";
    }

    // Display results and indicators
    Console.WriteLine("***CLASSIFICATION RESULTS***");
    Console.WriteLine("\nSuggested Sensitivity Level - Mức độ nhạy cảm được đề xuất: " + level);
    Console.WriteLine("\nDetected Content Indicators - Chỉ số phân loại:");
    static void PrintMatches(string category, IEnumerable<Match> matches)
    {
        var matchList = matches.ToList();

        Console.WriteLine("\n" + category + ":");

        if (matchList.Count == 0)
        {
            Console.WriteLine("- N/A");
        }
        else
        {
            foreach (Match match in matchList)
            {
                Console.WriteLine("- " + match.Value);
            }
        }
    }

    PrintMatches("*Public - Công khai", publicMatches);
    PrintMatches("*Internal - Nội bộ", internalMatches);
    PrintMatches("*Confidential - Bảo mật", confidentialMatches);
    PrintMatches("*Restricted - Hạn chế", restrictedMatches);
    PrintMatches("*Restricted Personal Identifiers", resIdMatches);

    PrintMatches("*Possible ID", filteredPossibleIdMatches);
    PrintMatches("*Possible Passwords", filteredPossiblePasswordMatches);

    Console.WriteLine("\nAll done");

    // Allows the user to try again
    Console.Write("\nAnalyze another file? (Y/N): ");
    string choice = Console.ReadLine() ?? "";
    if (!choice.Equals("Y", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("\nShutting down...");
        break;
    }
    #endregion
}

#region Handle reading docs
static string ReadDocumentText(string filePath)
{
    string extension = Path.GetExtension(filePath).ToLower();

    // .txt
    if (extension == ".txt")
    {
        return File.ReadAllText(filePath);
    }

    // .docx
    else if (extension == ".docx")
    {
        using FileStream stream = File.OpenRead(filePath);
        using XWPFDocument document = new XWPFDocument(stream);
        XWPFWordExtractor extractor = new XWPFWordExtractor(document);
        return extractor.Text;
    }

    else
    {
        throw new NotSupportedException("This file format is not supported");
    }
}
#endregion