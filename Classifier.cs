using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace RegexTest
{   // Store Regex patterns, detect indicators, evaluate classification levels, and return the classification result
    internal class Classifier
    {
        // Regex patterns
        private readonly Regex publicPattern;
        private readonly Regex internalPattern;
        private readonly Regex confidentialPattern;
        private readonly Regex restrictedPattern;

        // Constructor: initialise Regex patterns
        public Classifier()
        {
            publicPattern = new Regex(@"your pub pattern here", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            internalPattern = new Regex(@"your int pattern here", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            confidentialPattern = new Regex(@"your conf pattern here", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            restrictedPattern = new Regex(@"your res pattern here", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
        }
        // Main classification method
        public string Classify(string text)
        {
            
            return "Unclassified";
        }
    }
}