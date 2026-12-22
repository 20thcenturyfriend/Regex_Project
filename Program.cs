using System;
using System.IO;
using System.Text.RegularExpressions;
using NPOI.XWPF.UserModel;
using NPOI.XWPF.Extractor;

while (true)
{
    // Ask for file input. Keep asking until a valid type is entered
    string filePath = "";
    while (true)
    {
        Console.Write("\nEnter the path to your .txt file (or type 'exit' to quit): ");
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
            Console.WriteLine("Error: Cannot find file x_x Please try again:");
            continue;
        }
        // Check file extension
        if (!Path.GetExtension(filePath).Equals(".txt", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Error: Only .txt files are supported x_x Please try again:");
            continue;
        }
        // Valid file found
        break;
    }

    // Check file extension **.txt or .docx only**
    string extension = Path.GetExtension(filePath).ToLower();
    if (extension != ".txt" && extension != ".docx")
    {
        Console.WriteLine("Error: .txt or .docx files only please x_x");
        continue;
    }

    // Read the file contents and stores it in the text variable
    string text;
    try
    {
        text = ReadDocumentText(filePath);
    }
    catch (Exception ex)
    {
        Console.WriteLine("\nError reading document: " + ex.Message);
        Console.WriteLine("Try another file");
        continue;
    }

    // Define patterns. Find basic keywords for each data classification level. For restricted, terms that are possibly email or phone numbers are also considered
    string publicPattern = @"\b(press release|public announcement|published report|product brochure)\b";
    string internalPattern = @"\b(internal memo|staff notice|internal procedure|meeting notes)\b";
    string confidentialPattern = @"\b(salary|customer records|supplier pricing|financial forecasts|non-public contracts)\b";
    string restrictedPattern = @"\b(password|passcode|biometric data|biometric identifiers|health records|government-issued ID|national ID number|API[_ -]?key|API secret|access token|authentication token|private key)\b\s*[:=]\s*[""']?[A-Za-z0-9_./+=-]{6,}";
    
    // Some extra indicators. But since these don't necessarily prove the input file is Confidential, these'll be treated as supporting indicators
    string emailPattern = @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b";
    string phonePattern = @"(?<!\w)(?:\+?\d{1,3}[-.\s]?)?(?:\(?\d{2,4}\)?[-.\s]?)?\d{3,4}[-.\s]?\d{3,4}(?!\w)";

    // Match text, whether upper or lowercase, in each sensitivity level
    MatchCollection publicMatches = Regex.Matches(text, publicPattern, RegexOptions.IgnoreCase);
    MatchCollection internalMatches = Regex.Matches(text, internalPattern, RegexOptions.IgnoreCase);
    MatchCollection confidentialMatches = Regex.Matches(text, confidentialPattern, RegexOptions.IgnoreCase);
    MatchCollection restrictedMatches = Regex.Matches(text, restrictedPattern, RegexOptions.IgnoreCase);

    MatchCollection emailMatches = Regex.Matches(text, emailPattern);
    MatchCollection phoneMatches = Regex.Matches(text, phonePattern);

    // Determine sensitivity level. Also ensures that once a higher level is found, it doesn't select a lower one
    string level;
    if (restrictedMatches.Count > 0)
    {
        level = "**RESTRICTED**";
    }
    else if (confidentialMatches.Count > 0)
    {
        level = "**CONFIDENTIAL**";
    }
    else if (internalMatches.Count > 0)
    {
        level = "**INTERNAL**";
    }
    else if (publicMatches.Count > 0)
    {
        level = "**PUBLIC**";
    }
    else
    {
        level = "**UNCLASSIFIED**";
    }

    // Display results and indicators
    Console.WriteLine("***CLASSIFICATION RESULTS***");
    Console.WriteLine("\nSuggested Sensitivity Level: " + level);
    Console.WriteLine("\nDetected Content Indicators:");
    void PrintMatches(string category, MatchCollection matches)
    {
        Console.WriteLine("\n" + category + ":");

        if (matches.Count == 0)
        {
            Console.WriteLine("- N/A");
        }
        else
        {
            foreach (Match match in matches)
            {
                Console.WriteLine("- " + match.Value);
            }
        }
    }
    PrintMatches("Public", publicMatches);
    PrintMatches("Internal", internalMatches);
    PrintMatches("Confidential", confidentialMatches);
    PrintMatches("Restricted", restrictedMatches);

    PrintMatches("Possible Email Addresses", emailMatches);
    PrintMatches("Possible Phone Numbers", phoneMatches);

    Console.WriteLine("\nAll done");

    // Allows the user to try again
    Console.Write("\nAnalyze another file? (Y/N): ");
    string choice = Console.ReadLine() ?? "";
    if (!choice.Equals("Y", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("\nShutting down...");
        break;
    }
}


static string ReadDocumentText(string filePath)
{
    string extension = Path.GetExtension(filePath).ToLower();

    // .txt
    if (extension == ".txt")
    {
        return File.ReadAllText(filePath);
    }

    // Modern Word document (.docx)
    else if (extension == ".docx")
    {
        using FileStream stream = File.OpenRead(filePath);
        using XWPFDocument document = new XWPFDocument(stream);
        XWPFWordExtractor extractor = new XWPFWordExtractor(document);
        return extractor.Text;
    }

    else
    {
        throw new NotSupportedException("This file format is not supported.");
    }
}