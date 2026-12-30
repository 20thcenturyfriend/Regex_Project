using System;
using System.IO;
using System.Text;
using System.Linq;
using NPOI.XWPF.UserModel;
using NPOI.XWPF.Extractor;
using RegexTest;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

// Create the classifier once, then reuse for each doc
Classifier classifier = new Classifier();
while (true)
{
    #region Input file
    string filePath = "";
    // Ask for a valid file path
    while (true)
    {
        Console.Write("Enter the path to your .txt or .docx file (or 'exit' to quit): ");

        filePath = Console.ReadLine() ?? "";
        filePath = filePath.Trim().Trim('"');

        //Exit
        if (filePath.Equals("exit", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Check whether the file exists
        if (!File.Exists(filePath))
        {
            Console.WriteLine("Error: Cannot find file x_x Try again");
            continue;
        }

        // Check supported file extensions
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        if (extension != ".txt" && extension != ".docx")
        {
            Console.WriteLine("Error: .txt or .docx files only please x_x");
            continue;
        }
        break;
    }

    // Read the document
    string text;
    try
    {
        text = ReadDocumentText(filePath);
        text = text.Normalize(NormalizationForm.FormC);
    }
    catch (Exception ex)
    {
        Console.WriteLine("\nError reading document: " + ex.Message);
        Console.WriteLine("Try another file");
        continue;
    }
    #endregion

    #region Classification
    // Send document text to Classifier.cs
    ClassificationResult result = classifier.Classify(text);

    // Display classification results
    Console.WriteLine("\n*** CLASSIFICATION RESULTS ***");
    Console.WriteLine("\nSuggested Sensitivity Level - Mức độ nhạy cảm được đề xuất: " + result.Level);
    Console.WriteLine("\nDetected Content Indicators - Chỉ số phân loại:");

    PrintMatches("*Public Phrases - Công khai (nội dung)", result.PublicMatches);
    PrintMatches("*Public Context - Công khai (ngữ cảnh)", result.PublicContextMatches);
    PrintMatches("*Legal Document Indicators - Chỉ báo tài liệu pháp lý", result.LegalDocMatches);

    PrintMatches("*Internal - Nội bộ", result.InternalMatches);
    PrintMatches("*>> Internal Topic Mentions - Chủ đề có thể nội bộ", result.InternalTopicMatches);

    PrintMatches("*Confidential - Bảo mật", result.ConfidentialMatches);
    PrintMatches("*>> Confidential Topic Mentions - Chủ đề có thể bảo mật", result.ConfidentialTopicMatches);

    PrintMatches("*Restricted - Hạn chế", result.RestrictedMatches);
    //PrintMatches("*Restricted ID - Mã định danh bảo mật", result.RestrictedIdMatches);
    //PrintMatches("*Restricted Payment Card - Số thẻ thanh toán bảo mật", result.PaymentCardMatches);
    //PrintMatches("*Restricted Passport ID - Số hộ chiếu bảo mật", result.PassportMatches);
    PrintMatches("*Confidentiality Stamp - Dấu độ mật", result.StampMatches);
    PrintMatches("*>> Restricted Topic Mentions - Chủ đề có thể hạn chế", result.RestrictedTopicMatches);

    PrintMatches("*>> Possible ID - Có thể có mã định danh", result.PossibleIdMatches);
    PrintMatches("*>> Possible Passwords - Có thể có mật khẩu", result.PossiblePasswordMatches);

    Console.WriteLine("\nAll done!");
    #endregion

    // Ask whether the user wants to analyse another file
    Console.Write("\nAnalyze another file? (Y/N): ");
    string choice = Console.ReadLine() ?? "";
    if (!choice.Equals("Y", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("\nShutting down...");
        break;
    }
}

// Display detected matches
static void PrintMatches(string category, IEnumerable<string> matches)
{
    var groupedMatches = matches.GroupBy(m => m, StringComparer.OrdinalIgnoreCase).Select(g => new { Match = g.First(), Count = g.Count() }).OrderByDescending(g => g.Count).ThenBy(g => g.Match).ToList();
    Console.WriteLine("\n" + category + ":");
    if (groupedMatches.Count == 0)
    {
        Console.WriteLine("- N/A");
        return;
    }
    foreach (var group in groupedMatches)
    {
        Console.WriteLine($"- {group.Match} ({group.Count} kết quả)");
    }
    Console.WriteLine($">>> Tổng {groupedMatches.Sum(g => g.Count)} kết quả");
}

// Read supported document formats
static string ReadDocumentText(string filePath)
{
    string extension = Path.GetExtension(filePath).ToLowerInvariant();

    // Read .txt files
    if (extension == ".txt")
    {
        return File.ReadAllText(filePath);
    }
    // Read .docx files
    if (extension == ".docx")
    {
        using FileStream stream = File.OpenRead(filePath);
        using XWPFDocument document = new XWPFDocument(stream);
        XWPFWordExtractor extractor = new XWPFWordExtractor(document);
        return extractor.Text;
    }
    throw new NotSupportedException("File format not supported");
}