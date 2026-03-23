using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AccessibilityAnalyzer.Core;
using Debug = UnityEngine.Debug;

#if UNITY_2018_1_OR_NEWER
using TMPro;
#endif

namespace AccessibilityAnalyzer.Analysis
{
    /// Main analysis engine. Scans Unity scenes for accessibility issues
    /// by finding UI elements and running each checker against them.
    /// 
    /// Supports two modes:
    /// 1. Analyze current scene for quick check during development
    /// 2. Analyze all scenes in build settings 
    public static class SceneAnalyzer
    {
        /// Analyzes the currently open scene for accessibility issues.
        public static AccessibilityReport AnalyzeCurrentScene()
        {
            var report = new AccessibilityReport
            {
                ProjectName = Application.productName,
                AnalysisDate = System.DateTime.Now
            };

            var stopwatch = Stopwatch.StartNew();

            string sceneName = SceneManager.GetActiveScene().name;
            report.ScenesAnalyzed.Add(sceneName);

            AnalyzeScene(sceneName, report);

            stopwatch.Stop();
            report.AnalysisDuration = stopwatch.Elapsed;

            Debug.Log($"[Accessibility Analyzer] Analysis complete. " +
                      $"Found {report.TotalIssues} issues in {report.AnalysisDuration.TotalSeconds:F1}s");

            return report;
        }
        /// Analyzes all scenes included in the Build Settings.
        /// Opens each scene, runs analysis, then restores the original scene.
        public static AccessibilityReport AnalyzeAllBuildScenes()
        {
            var report = new AccessibilityReport
            {
                ProjectName = Application.productName,
                AnalysisDate = System.DateTime.Now
            };

            var stopwatch = Stopwatch.StartNew();

            // Save the current scene path to restore later
            string originalScenePath = SceneManager.GetActiveScene().path;

            // Get all scenes from Build Settings
            var buildScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .ToList();

            if (buildScenes.Count == 0)
            {
                Debug.LogWarning("[Accessibility Analyzer] No scenes found in Build Settings. " +
                                 "Add scenes to File > Build Settings to analyze all scenes.");
                // Fall back to current scene
                return AnalyzeCurrentScene();
            }

            foreach (var buildScene in buildScenes)
            {
                string scenePath = buildScene.path;
                string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);

                Debug.Log($"[Accessibility Analyzer] Analyzing scene: {sceneName}");

                // Open the scene
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                report.ScenesAnalyzed.Add(sceneName);

                AnalyzeScene(sceneName, report);
            }

            // Restore original scene
            if (!string.IsNullOrEmpty(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            stopwatch.Stop();
            report.AnalysisDuration = stopwatch.Elapsed;

            Debug.Log($"[Accessibility Analyzer] Full analysis complete. " +
                      $"Analyzed {report.ScenesAnalyzed.Count} scenes. " +
                      $"Found {report.TotalIssues} issues in {report.AnalysisDuration.TotalSeconds:F1}s");

            return report;
        }

        /// Runs all accessibility checks on the currently loaded scene.
        private static void AnalyzeScene(string sceneName, AccessibilityReport report)
        {
            // 1. Analyze legacy UI Text components
            AnalyzeLegacyText(sceneName, report);

            // 2. Analyze TextMeshPro components
            AnalyzeTextMeshPro(sceneName, report);

            // 3. Check visual density
            AnalyzeVisualDensity(sceneName, report);

            // 4. Check for colour-dependent UI (Image components)
            AnalyzeColorUsage(sceneName, report);
        }

        /// Analyzes all legacy Unity UI Text components in the scene.
        private static void AnalyzeLegacyText(string sceneName, AccessibilityReport report)
        {
            var textComponents = Object.FindObjectsOfType<Text>(true);

            foreach (var text in textComponents)
            {
                string elementName = text.gameObject.name;
                string elementPath = GetGameObjectPath(text.gameObject);

                // Skip empty text
                if (string.IsNullOrWhiteSpace(text.text))
                    continue;

                // Font Size Check
                float fontSizePt = text.fontSize;
                var sizeIssue = TextReadabilityAnalyzer.CheckFontSize(
                    fontSizePt, sceneName, elementName, elementPath);
                if (sizeIssue != null)
                    report.AddIssue(sizeIssue);

                // Contrast Check 
                Color textColor = text.color;
                Color bgColor = GetBackgroundColor(text.gameObject);

                bool isBold = text.fontStyle == FontStyle.Bold ||
                              text.fontStyle == FontStyle.BoldAndItalic;

                var contrastIssue = ColorContrastChecker.CheckContrast(
                    textColor, bgColor, fontSizePt, isBold,
                    sceneName, elementName, elementPath);
                if (contrastIssue != null)
                    report.AddIssue(contrastIssue);

                // Line Spacing Check
                float lineSpacing = 1.0f + (text.lineSpacing / 100f);
                var spacingIssue = TextReadabilityAnalyzer.CheckLineSpacing(
                    lineSpacing, fontSizePt, sceneName, elementName, elementPath);
                if (spacingIssue != null)
                    report.AddIssue(spacingIssue);
            }
        }

        /// Analyzes all TextMeshPro text components in the scene.
        /// Wrapped in preprocessor directive for compatibility.
        private static void AnalyzeTextMeshPro(string sceneName, AccessibilityReport report)
        {
#if UNITY_2018_1_OR_NEWER
            // TextMeshPro UI components (Canvas-based)
            var tmpComponents = Object.FindObjectsOfType<TextMeshProUGUI>(true);

            foreach (var tmp in tmpComponents)
            {
                string elementName = tmp.gameObject.name;
                string elementPath = GetGameObjectPath(tmp.gameObject);

                if (string.IsNullOrWhiteSpace(tmp.text))
                    continue;

                // Font Size Check
                float fontSizePt = tmp.fontSize;
                var sizeIssue = TextReadabilityAnalyzer.CheckFontSize(
                    fontSizePt, sceneName, elementName, elementPath);
                if (sizeIssue != null)
                    report.AddIssue(sizeIssue);

                // Contrast Check
                Color textColor = tmp.color;
                Color bgColor = GetBackgroundColor(tmp.gameObject);

                bool isBold = (tmp.fontStyle & FontStyles.Bold) != 0;

                var contrastIssue = ColorContrastChecker.CheckContrast(
                    textColor, bgColor, fontSizePt, isBold,
                    sceneName, elementName, elementPath);
                if (contrastIssue != null)
                    report.AddIssue(contrastIssue);

                //  Line Spacing Check
                float lineSpacing = 1.0f + (tmp.lineSpacing / 100f);
                var spacingIssue = TextReadabilityAnalyzer.CheckLineSpacing(
                    lineSpacing, fontSizePt, sceneName, elementName, elementPath);
                if (spacingIssue != null)
                    report.AddIssue(spacingIssue);
            }
#endif
        }
        /// Checks visual element density in the current scene.
        /// Counts all active UI elements (Canvas children).
        private static void AnalyzeVisualDensity(string sceneName, AccessibilityReport report)
        {
            // Count all active Graphic components (Image, Text, RawImage, etc.)
            var allGraphics = Object.FindObjectsOfType<Graphic>(true);
            int activeCount = allGraphics.Count(g => g.gameObject.activeInHierarchy);

            var densityIssue = VisualDensityChecker.CheckElementDensity(activeCount, sceneName);
            if (densityIssue != null)
                report.AddIssue(densityIssue);
        }

        /// Analyzes Image components for potential colour-dependency issues.
        /// Checks if similarly-coloured UI elements might be confused by
        /// colourblind players.
        private static void AnalyzeColorUsage(string sceneName, AccessibilityReport report)
        {
            var images = Object.FindObjectsOfType<Image>(true)
                .Where(img => img.gameObject.activeInHierarchy && img.color.a > 0.1f)
                .ToList();

            // Compare pairs of interactive elements for colourblind safety
            var interactiveImages = images
                .Where(img => img.GetComponent<Button>() != null ||
                              img.GetComponent<Toggle>() != null ||
                              img.GetComponent<Slider>() != null)
                .ToList();

            for (int i = 0; i < interactiveImages.Count; i++)
            {
                for (int j = i + 1; j < interactiveImages.Count; j++)
                {
                    var img1 = interactiveImages[i];
                    var img2 = interactiveImages[j];

                    // Only check elements that use different colours
                    float origDiff = ColorDistance(img1.color, img2.color);
                    if (origDiff < 0.05f || origDiff > 0.8f)
                        continue; // Too similar or too different to be meaningful

                    var cbIssue = ColorblindSimulator.CheckColorblindSafety(
                        img1.color,
                        img2.color,
                        img1.gameObject.name,
                        img2.gameObject.name,
                        sceneName,
                        $"{img1.gameObject.name} vs {img2.gameObject.name}");

                    if (cbIssue != null)
                        report.AddIssue(cbIssue);
                }
            }
        }

        /// Tries to find the background colour behind a UI element.
        /// Walks up the hierarchy looking for Image components with colour.
        /// Falls back to Camera background colour or white.
        private static Color GetBackgroundColor(GameObject uiElement)
        {
            // Walk up parent hierarchy looking for an Image component
            Transform current = uiElement.transform.parent;

            while (current != null)
            {
                var image = current.GetComponent<Image>();
                if (image != null && image.color.a > 0.5f)
                {
                    return image.color;
                }
                current = current.parent;
            }

            // Fall back to main camera background
            if (Camera.main != null)
            {
                return Camera.main.backgroundColor;
            }

            // Default fallback: assume white background
            return Color.white;
        }

        /// Gets the full hierarchy path of a GameObject for identification.
        /// Example: "Canvas/Panel/HealthBar/Text"
        private static string GetGameObjectPath(GameObject obj)
        {
            string path = obj.name;
            Transform parent = obj.transform.parent;

            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }

        /// Simple RGB distance between two colours.

        private static float ColorDistance(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }
    }
}
