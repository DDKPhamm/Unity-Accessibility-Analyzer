using UnityEngine;

namespace AccessibilityAnalyzer.Core
{
    /// Severity levels for accessibility issues.
    public enum IssueSeverity
    {
        Critical,   // Fails WCAG criteria - must fix
        Warning,    // Below recommendation - should fix
        Info        // Suggestion for improvement
    }

    /// Categories of accessibility issues the tool can detect.
    public enum IssueCategory
    {
        ColorContrast,
        ColorblindSafety,
        TextReadability,
        VisualDensity
    }

    /// Represents a single accessibility issue found during analysis.
    public class AccessibilityIssue
    {
        public IssueSeverity Severity { get; set; }
        public IssueCategory Category { get; set; }
        public string SceneName { get; set; }
        public string ElementName { get; set; }
        public string ElementPath { get; set; }
        public string Description { get; set; }
        public string Recommendation { get; set; }
        public string Standard { get; set; } // e.g. "WCAG 2.1 SC 1.4.3"

        // Optional detail fields
        public float? MeasuredValue { get; set; }    // e.g. contrast ratio 2.8
        public float? RequiredValue { get; set; }     // e.g. required ratio 4.5
        public Color? ForegroundColor { get; set; }
        public Color? BackgroundColor { get; set; }

        public AccessibilityIssue(
            IssueSeverity severity,
            IssueCategory category,
            string sceneName,
            string elementName,
            string description,
            string recommendation)
        {
            Severity = severity;
            Category = category;
            SceneName = sceneName;
            ElementName = elementName;
            Description = description;
            Recommendation = recommendation;
            ElementPath = "";
            Standard = "";
        }

        /// Returns a formatted string for display in the Editor UI.
        public string ToDisplayString()
        {
            string severityIcon = Severity switch
            {
                IssueSeverity.Critical => "[CRITICAL]",
                IssueSeverity.Warning => "[WARNING]",
                IssueSeverity.Info => "[INFO]",
                _ => "[UNKNOWN]"
            };

            string details = "";
            if (MeasuredValue.HasValue && RequiredValue.HasValue)
            {
                details = $" (Measured: {MeasuredValue.Value:F1}, Required: {RequiredValue.Value:F1})";
            }

            return $"{severityIcon} {Category} - {ElementName}: {Description}{details}";
        }
    }
}
