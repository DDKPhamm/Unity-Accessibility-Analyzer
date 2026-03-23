using UnityEngine;
using System.Collections.Generic;

namespace AccessibilityAnalyzer.Core
{
    /// Analyzes text elements for readability issues.
    /// 
    /// Based on recommendations from:
    /// - Xbox Accessibility Guidelines (XAGs): 28pt minimum for 10-foot displays
    /// - WCAG 2.1 SC 1.4.4: Text can be resized up to 200%
    /// - Game Accessibility Guidelines: recommend minimum 28px for body text
    /// 
    /// For standard monitor gaming (2-3 feet), minimum recommendations:
    /// - Body text: 16pt minimum, 18pt+ recommended
    /// - UI labels: 14pt minimum
    /// - Headings: 24pt+ recommended
    public static class TextReadabilityAnalyzer
    {
        // Minimum font sizes in points
        public const float MIN_BODY_TEXT_PT = 16f;
        public const float RECOMMENDED_BODY_TEXT_PT = 18f;
        public const float MIN_UI_LABEL_PT = 14f;
        public const float RECOMMENDED_HEADING_PT = 24f;

        // Minimum recommended line spacing (as multiplier of font size)
        public const float MIN_LINE_SPACING_MULTIPLIER = 1.2f;
        public const float RECOMMENDED_LINE_SPACING_MULTIPLIER = 1.5f;

        /// Checks if text font size meets minimum accessibility recommendations.
        public static AccessibilityIssue CheckFontSize(
            float fontSizePt,
            string sceneName,
            string elementName,
            string elementPath = "",
            bool isHeading = false)
        {
            float minimumSize = isHeading ? RECOMMENDED_HEADING_PT : MIN_BODY_TEXT_PT;
            float recommendedSize = isHeading ? RECOMMENDED_HEADING_PT : RECOMMENDED_BODY_TEXT_PT;

            if (fontSizePt >= recommendedSize)
            {
                return null; // Passes recommendation
            }

            IssueSeverity severity;
            string description;
            string recommendation;

            if (fontSizePt < MIN_UI_LABEL_PT)
            {
                // Below absolute minimum
                severity = IssueSeverity.Critical;
                description = $"Font size is {fontSizePt:F0}pt which is below the minimum " +
                              $"readable size of {MIN_UI_LABEL_PT:F0}pt.";
                recommendation = $"Increase font size to at least {MIN_BODY_TEXT_PT:F0}pt " +
                                 $"for body text, or {RECOMMENDED_BODY_TEXT_PT:F0}pt+ for " +
                                 $"optimal readability.";
            }
            else if (fontSizePt < minimumSize)
            {
                // Below minimum for text type
                severity = IssueSeverity.Warning;
                description = $"Font size is {fontSizePt:F0}pt which is below the minimum " +
                              $"recommended size of {minimumSize:F0}pt for " +
                              $"{(isHeading ? "headings" : "body text")}.";
                recommendation = $"Increase font size to at least {minimumSize:F0}pt. " +
                                 $"Consider {recommendedSize:F0}pt+ for better readability.";
            }
            else
            {
                // Below recommended but above minimum
                severity = IssueSeverity.Info;
                description = $"Font size is {fontSizePt:F0}pt. Recommended size is " +
                              $"{recommendedSize:F0}pt+ for optimal readability.";
                recommendation = $"Consider increasing to {recommendedSize:F0}pt for " +
                                 $"improved readability across different screen sizes.";
            }

            var issue = new AccessibilityIssue(
                severity,
                IssueCategory.TextReadability,
                sceneName,
                elementName,
                description,
                recommendation)
            {
                ElementPath = elementPath,
                Standard = "Game Accessibility Guidelines / XAG Text Size",
                MeasuredValue = fontSizePt,
                RequiredValue = minimumSize
            };

            return issue;
        }

        /// Checks line spacing (leading) for readability.
        /// WCAG 2.1 SC 1.4.12 recommends line spacing of at least 1.5x font size.
        public static AccessibilityIssue CheckLineSpacing(
            float lineSpacing,
            float fontSize,
            string sceneName,
            string elementName,
            string elementPath = "")
        {
            // lineSpacing in Unity TextMeshPro is typically a multiplier or absolute value
            float spacingRatio = lineSpacing;

            if (spacingRatio >= RECOMMENDED_LINE_SPACING_MULTIPLIER)
            {
                return null; // Good spacing
            }

            if (spacingRatio < MIN_LINE_SPACING_MULTIPLIER)
            {
                return new AccessibilityIssue(
                    IssueSeverity.Warning,
                    IssueCategory.TextReadability,
                    sceneName,
                    elementName,
                    $"Line spacing is {spacingRatio:F2}x which is below the minimum " +
                    $"of {MIN_LINE_SPACING_MULTIPLIER:F1}x. Text may be difficult to read.",
                    $"Increase line spacing to at least {RECOMMENDED_LINE_SPACING_MULTIPLIER:F1}x " +
                    $"for comfortable reading.")
                {
                    ElementPath = elementPath,
                    Standard = "WCAG 2.1 SC 1.4.12 (Text Spacing)",
                    MeasuredValue = spacingRatio,
                    RequiredValue = RECOMMENDED_LINE_SPACING_MULTIPLIER
                };
            }

            return new AccessibilityIssue(
                IssueSeverity.Info,
                IssueCategory.TextReadability,
                sceneName,
                elementName,
                $"Line spacing is {spacingRatio:F2}x. Recommended: " +
                $"{RECOMMENDED_LINE_SPACING_MULTIPLIER:F1}x for optimal readability.",
                $"Consider increasing line spacing to {RECOMMENDED_LINE_SPACING_MULTIPLIER:F1}x.")
            {
                ElementPath = elementPath,
                Standard = "WCAG 2.1 SC 1.4.12 (Text Spacing)",
                MeasuredValue = spacingRatio,
                RequiredValue = RECOMMENDED_LINE_SPACING_MULTIPLIER
            };
        }
    }
}
