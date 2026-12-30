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

Console.WriteLine("Choose (1/2):");
Console.WriteLine("1 - Analyze single document");
Console.WriteLine("2 - Run auto evaluation");
Console.WriteLine("Anything else - Exit");

string mode = Console.ReadLine() ?? "";

if (mode == "2")
{
    RunEvaluation(classifier);
    return;
}

else if (mode != "1")
{
    Console.WriteLine("Shutting down...");
    return;
}

// Analyze single doc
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

    PrintMatches("*Public - Công khai", result.PublicMatches);

    PrintMatches("*Internal - Nội bộ", result.InternalMatches);
    PrintMatches("!! Internal Topic Mentions - Chủ đề có thể nội bộ", result.InternalTopicMatches);

    PrintMatches("*Confidential - Bảo mật", result.ConfidentialMatches);
    PrintMatches("!! Confidential Topic Mentions - Chủ đề có thể bảo mật", result.ConfidentialTopicMatches);

    PrintMatches("*Restricted - Hạn chế", result.RestrictedMatches);
    PrintMatches("*Confidentiality Stamp - Dấu độ mật", result.StampMatches);
    PrintMatches("!! Restricted Topic Mentions - Chủ đề có thể hạn chế", result.RestrictedTopicMatches);

    PrintMatches(">> Possible ID - Có thể có mã định danh", result.PossibleIdMatches);
    PrintMatches(">> Possible Passwords - Có thể có mật khẩu", result.PossiblePasswordMatches);

    Console.WriteLine("\nAll done");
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

// Auto eval:
// Read labels.csv. Gets each document's filename and expected classification
// Read and classify the document. Use the same reader and classifier as manual mode
// Compare expected and predicted outcome labels

static void RunEvaluation(Classifier classifier)
{
    string csvPath;
    while (true)
    {
        Console.Write("\nEnter the path to labels.csv (in TestDatasets folder) (or 'exit' to quit): ");
        csvPath = (Console.ReadLine() ?? "").Trim().Trim('"');

        if (csvPath.Equals("exit", StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(csvPath))
            break;

        Console.WriteLine("Error: Cannot find file x_x Try again");
    }

    string datasetFolder = Path.GetDirectoryName(Path.GetFullPath(csvPath))!;

    string[] labels =
    {
        "PUBLIC",
        "INTERNAL",
        "CONFIDENTIAL",
        "RESTRICTED",
        "UNCLASSIFIED"
    };

    int correct = 0;
    int total = 0;

    // Rows = expected labels, columns = predicted labels
    int[,] confusionMatrix = new int[labels.Length, labels.Length];

    foreach (string line in File.ReadLines(csvPath).Skip(1))
    {
        if (string.IsNullOrWhiteSpace(line))
            continue;

        string[] parts = line.Split(',', 3);

        if (parts.Length < 3)
        {
            Console.WriteLine("Invalid CSV row: " + line);
            continue;
        }

        string file = parts[0].Trim().Trim('"');
        string expected = parts[1].Trim().Trim('"').ToUpperInvariant();
        string reason = parts[2].Trim().Trim('"');

        if (!labels.Contains(expected))
        {
            Console.WriteLine($"Invalid expected label for {file}: {expected}");
            continue;
        }
        string filePath = Path.Combine(datasetFolder, file);
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"File not found x_x: {file}");
            continue;
        }
        try
        {
            string documentText = ReadDocumentText(filePath);
            documentText = documentText.Normalize(NormalizationForm.FormC);

            ClassificationResult result = classifier.Classify(documentText);
            string actual = NormalizeLevel(result.Level);

            int expectedIndex = Array.IndexOf(labels, expected);
            int actualIndex = Array.IndexOf(labels, actual);

            if (actualIndex < 0)
            {
                Console.WriteLine($"Invalid prediction for {file}: {result.Level}");
                continue;
            }
            bool ok = actual == expected;
            if (ok)
                correct++;
            total++;
            confusionMatrix[expectedIndex, actualIndex]++;

            Console.WriteLine(
                $"{(ok ? "✓" : "✗")} {file}: mong {expected}, ra {actual}");

            if (!ok)
                Console.WriteLine($"  Reason: {reason}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing {file}: {ex.Message}");
        }
    }

    Console.WriteLine("\n** KẾT QUẢ **");

    if (total == 0)
    {
        Console.WriteLine("Không có tài liệu ┐(´ー｀)┌");
        return;
    }

    Console.WriteLine($"Đúng {correct}/{total} = {100.0 * correct / total:F0}%");
    Console.Write("Nhãn đúng / Dự đoán".PadRight(20));

    foreach (string label in labels)
        Console.Write(label.PadRight(15));

    Console.WriteLine();

    for (int row = 0; row < labels.Length; row++)
    {
        Console.Write(labels[row].PadRight(20));
        for (int col = 0; col < labels.Length; col++)
        {
            Console.Write(confusionMatrix[row, col].ToString().PadRight(15));
        }
        Console.WriteLine();
    }
}

static string NormalizeLevel(string level)
{
    string cleaned = level.Replace("*", "").Trim();

    return cleaned.Split(' ')[0].ToUpperInvariant();
}