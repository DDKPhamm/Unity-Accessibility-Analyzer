using UnityEngine;
using System.Collections.Generic;

namespace AccessibilityAnalyzer.Core
{
    /// Analyzes the visual density / clutter of UI elements in a scene.
    /// High visual density can overwhelm players, especially those with
    /// cognitive disabilities or visual processing difficulties.
    /// 
    /// Thresholds are based on general HCI best practices:
    /// - Low density: 0-20 UI elements (clean, easy to parse)
    /// - Moderate density: 21-50 UI elements (typical game HUD)
    /// - High density: 51-80 UI elements (cluttered, may cause issues)
    /// - Excessive density: 80+ UI elements (overwhelming)
    public static class VisualDensityChecker
    {
        public const int MODERATE_THRESHOLD = 50;
        public const int HIGH_THRESHOLD = 80;
        public const int EXCESSIVE_THRESHOLD = 120;

        /// Checks the number of active UI elements in a scene against
        /// recommended thresholds. High element counts suggest visual clutter.

        public static AccessibilityIssue CheckElementDensity(
            int uiElementCount,
            string sceneName)
        {
            if (uiElementCount <= MODERATE_THRESHOLD)
            {
                return null; // Acceptable density
            }

            if (uiElementCount > EXCESSIVE_THRESHOLD)
            {
                return new AccessibilityIssue(
                    IssueSeverity.Critical,
                    IssueCategory.VisualDensity,
                    sceneName,
                    "Scene UI",
                    $"Scene contains {uiElementCount} active UI elements which is " +
                    $"excessively cluttered (threshold: {EXCESSIVE_THRESHOLD}). " +
                    $"This may overwhelm players with visual or cognitive disabilities.",
                    $"Reduce the number of simultaneously visible UI elements. " +
                    $"Consider grouping related elements, using progressive disclosure, " +
                    $"or allowing players to toggle HUD elements on/off.")
                {
                    Standard = "HCI Best Practices / Game Accessibility Guidelines",
                    MeasuredValue = uiElementCount,
                    RequiredValue = MODERATE_THRESHOLD
                };
            }

            if (uiElementCount > HIGH_THRESHOLD)
            {
                return new AccessibilityIssue(
                    IssueSeverity.Warning,
                    IssueCategory.VisualDensity,
                    sceneName,
                    "Scene UI",
                    $"Scene contains {uiElementCount} active UI elements which is " +
                    $"above the recommended threshold of {MODERATE_THRESHOLD}. " +
                    $"Players with visual processing difficulties may struggle.",
                    $"Consider reducing visible elements or providing a simplified " +
                    $"HUD option for accessibility.")
                {
                    Standard = "HCI Best Practices / Game Accessibility Guidelines",
                    MeasuredValue = uiElementCount,
                    RequiredValue = MODERATE_THRESHOLD
                };
            }

            // Moderate density - just info
            return new AccessibilityIssue(
                IssueSeverity.Info,
                IssueCategory.VisualDensity,
                sceneName,
                "Scene UI",
                $"Scene contains {uiElementCount} active UI elements. " +
                $"This is moderately dense. Consider if all elements need " +
                $"to be visible simultaneously.",
                $"Review whether any elements could be hidden by default " +
                $"or revealed on demand.")
            {
                Standard = "HCI Best Practices",
                MeasuredValue = uiElementCount,
                RequiredValue = MODERATE_THRESHOLD
            };
        }
    }
}
