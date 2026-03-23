using UnityEngine;
using System.Collections.Generic;

namespace AccessibilityAnalyzer.Core
{
    /// Checks colour contrast ratios against WCAG 2.1 standards.
    /// 
    /// WCAG 2.1 Success Criterion 1.4.3 (Level AA):
    ///   - Normal text: minimum contrast ratio of 4.5:1
    ///   - Large text (18pt+ or 14pt+ bold): minimum 3:1
    /// 
    /// WCAG 2.1 Success Criterion 1.4.6 (Level AAA):
    ///   - Normal text: minimum 7:1
    ///   - Large text: minimum 4.5:1
    public static class ColorContrastChecker
    {
        // WCAG AA thresholds
        public const float AA_NORMAL_TEXT_RATIO = 4.5f;
        public const float AA_LARGE_TEXT_RATIO = 3.0f;

        // WCAG AAA thresholds
        public const float AAA_NORMAL_TEXT_RATIO = 7.0f;
        public const float AAA_LARGE_TEXT_RATIO = 4.5f;

        // Large text is defined as 18pt (24px) or 14pt (18.66px) bold
        public const float LARGE_TEXT_SIZE_PT = 18f;
        public const float LARGE_TEXT_BOLD_SIZE_PT = 14f;

        /// Calculates the relative luminance of a colour according to WCAG 2.1.
        /// Formula from: https://www.w3.org/TR/WCAG21/#dfn-relative-luminance
        public static float GetRelativeLuminance(Color color)
        {
            // Convert sRGB to linear RGB
            float r = LinearizeChannel(color.r);
            float g = LinearizeChannel(color.g);
            float b = LinearizeChannel(color.b);

            // Apply luminance weights
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        /// Converts an sRGB channel value to linear RGB.
        /// WCAG specifies this conversion for accurate luminance calculation.
        private static float LinearizeChannel(float channel)
        {
            if (channel <= 0.03928f)
            {
                return channel / 12.92f;
            }
            return Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }

        /// Calculates the contrast ratio between two colours.
        /// Returns a value between 1:1 (no contrast) and 21:1 (max contrast).
        /// Formula: (L1 + 0.05) / (L2 + 0.05) where L1 is the lighter colour.
        public static float CalculateContrastRatio(Color foreground, Color background)
        {
            float lumFg = GetRelativeLuminance(foreground);
            float lumBg = GetRelativeLuminance(background);

            // Ensure L1 is the lighter luminance
            float lighter = Mathf.Max(lumFg, lumBg);
            float darker = Mathf.Min(lumFg, lumBg);

            return (lighter + 0.05f) / (darker + 0.05f);
        }

        /// Determines whether the text qualifies as "large text" under WCAG.
        /// Large text = 18pt+ regular, or 14pt+ bold.
        public static bool IsLargeText(float fontSizePt, bool isBold)
        {
            if (isBold)
            {
                return fontSizePt >= LARGE_TEXT_BOLD_SIZE_PT;
            }
            return fontSizePt >= LARGE_TEXT_SIZE_PT;
        }

        /// Checks a foreground/background colour pair against WCAG AA standards.
        /// Returns an AccessibilityIssue if the contrast is insufficient, or null if it passes.
        public static AccessibilityIssue CheckContrast(
            Color foreground,
            Color background,
            float fontSizePt,
            bool isBold,
            string sceneName,
            string elementName,
            string elementPath = "")
        {
            float ratio = CalculateContrastRatio(foreground, background);
            bool isLarge = IsLargeText(fontSizePt, isBold);
            float requiredRatio = isLarge ? AA_LARGE_TEXT_RATIO : AA_NORMAL_TEXT_RATIO;

            if (ratio >= requiredRatio)
            {
                return null; // Passes WCAG AA
            }

            // Determine severity
            IssueSeverity severity;
            if (ratio < 2.0f)
            {
                severity = IssueSeverity.Critical;
            }
            else if (ratio < requiredRatio)
            {
                severity = IssueSeverity.Warning;
            }
            else
            {
                severity = IssueSeverity.Info;
            }

            string textType = isLarge ? "large" : "normal";
            string description = $"Colour contrast ratio is {ratio:F2}:1 for {textType} text. " +
                                 $"WCAG 2.1 AA requires at least {requiredRatio:F1}:1.";

            string recommendation = $"Increase the contrast between the text colour " +
                                    $"({ColorToHex(foreground)}) and background colour " +
                                    $"({ColorToHex(background)}). " +
                                    $"Try darkening the background or lightening the text.";

            var issue = new AccessibilityIssue(
                severity,
                IssueCategory.ColorContrast,
                sceneName,
                elementName,
                description,
                recommendation)
            {
                ElementPath = elementPath,
                Standard = isLarge ? "WCAG 2.1 SC 1.4.3 (Large Text)" : "WCAG 2.1 SC 1.4.3",
                MeasuredValue = ratio,
                RequiredValue = requiredRatio,
                ForegroundColor = foreground,
                BackgroundColor = background
            };

            return issue;
        }

        /// Converts a Unity Color to a hex string for display.
        public static string ColorToHex(Color color)
        {
            return $"#{ColorUtility.ToHtmlStringRGB(color)}";
        }

        /// Suggests an adjusted foreground colour that would meet the required contrast ratio.
        /// Simple approach: darkens or lightens the foreground to meet the target.
        public static Color SuggestFixedForeground(Color foreground, Color background, float targetRatio)
        {
            float bgLuminance = GetRelativeLuminance(background);

            // Try making foreground lighter
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                Color lighter = Color.Lerp(foreground, Color.white, t);
                if (CalculateContrastRatio(lighter, background) >= targetRatio)
                {
                    return lighter;
                }
            }

            // Try making foreground darker
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                Color darker = Color.Lerp(foreground, Color.black, t);
                if (CalculateContrastRatio(darker, background) >= targetRatio)
                {
                    return darker;
                }
            }

            // Fallback: return black or white (whichever has better contrast)
            float blackRatio = CalculateContrastRatio(Color.black, background);
            float whiteRatio = CalculateContrastRatio(Color.white, background);
            return blackRatio > whiteRatio ? Color.black : Color.white;
        }
    }
}
