using System;
using System.Collections.Generic;
using System.Linq;

namespace AccessibilityAnalyzer.Core
{
    /// Holds all results from an accessibility analysis run.
    /// Tracks issues found, scenes analyzed, and timing information.
    public class AccessibilityReport
    {
        public string ProjectName { get; set; }
        public DateTime AnalysisDate { get; set; }
        public List<string> ScenesAnalyzed { get; set; }
        public List<AccessibilityIssue> Issues { get; set; }
        public TimeSpan AnalysisDuration { get; set; }

        public AccessibilityReport()
        {
            ProjectName = "";
            AnalysisDate = DateTime.Now;
            ScenesAnalyzed = new List<string>();
            Issues = new List<AccessibilityIssue>();
            AnalysisDuration = TimeSpan.Zero;
        }

        /// Add an issue to the report.
        public void AddIssue(AccessibilityIssue issue)
        {
            Issues.Add(issue);
        }

        /// Get all issues filtered by severity.
        public List<AccessibilityIssue> GetIssuesBySeverity(IssueSeverity severity)
        {
            return Issues.Where(i => i.Severity == severity).ToList();
        }

        /// Get all issues filtered by category.
        public List<AccessibilityIssue> GetIssuesByCategory(IssueCategory category)
        {
            return Issues.Where(i => i.Category == category).ToList();
        }

        /// Get all issues for a specific scene.
        public List<AccessibilityIssue> GetIssuesByScene(string sceneName)
        {
            return Issues.Where(i => i.SceneName == sceneName).ToList();
        }

        // Summary counts
        public int TotalIssues => Issues.Count;
        public int CriticalCount => Issues.Count(i => i.Severity == IssueSeverity.Critical);
        public int WarningCount => Issues.Count(i => i.Severity == IssueSeverity.Warning);
        public int InfoCount => Issues.Count(i => i.Severity == IssueSeverity.Info);

        /// Returns a formatted summary of the report.
        public string GetSummary()
        {
            return $"Accessibility Report - {ProjectName}\n" +
                   $"Date: {AnalysisDate:yyyy-MM-dd HH:mm}\n" +
                   $"Scenes Analyzed: {ScenesAnalyzed.Count}\n" +
                   $"Analysis Time: {AnalysisDuration.TotalSeconds:F1}s\n" +
                   $"---\n" +
                   $"Total Issues: {TotalIssues}\n" +
                   $"  Critical: {CriticalCount}\n" +
                   $"  Warnings: {WarningCount}\n" +
                   $"  Info: {InfoCount}";
        }
    }
}
