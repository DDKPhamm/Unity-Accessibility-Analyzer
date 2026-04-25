using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using AccessibilityAnalyzer.Core;
using AccessibilityAnalyzer.Analysis;

namespace AccessibilityAnalyzer.UI
{
    /// Main Editor window for the Accessibility Analyzer plugin.
    /// Provides buttons to run analysis and displays results.
    /// 
    /// Access via: Window > Accessibility Analyzer
    public class AccessibilityAnalyzerWindow : EditorWindow
    {
        // Current report data
        private AccessibilityReport currentReport;

        // UI State
        private Vector2 scrollPosition;
        private int selectedTab = 0;
        private readonly string[] tabNames = { "Overview", "Issues", "Colourblind Preview" };

        // Filter state
        private bool showCritical = true;
        private bool showWarnings = true;
        private bool showInfo = true;
        private IssueCategory? filterCategory = null;
        private string filterScene = "All Scenes";

        // Colourblind preview state
        private ColorblindType selectedCVDType = ColorblindType.Protanopia;
        private Color previewColor1 = Color.red;
        private Color previewColor2 = Color.green;

        // Styles (initialized on first use)
        private bool stylesInitialized = false;
        private GUIStyle headerStyle;
        private GUIStyle subHeaderStyle;
        private GUIStyle cardStyle;
        private GUIStyle criticalStyle;
        private GUIStyle warningStyle;
        private GUIStyle infoStyle;

        /// Menu item to open the Accessibility Analyzer window.
        [MenuItem("Window/Accessibility Analyzer")]
        public static void ShowWindow()
        {
            var window = GetWindow<AccessibilityAnalyzerWindow>();
            window.titleContent = new GUIContent("Accessibility Analyzer");
            window.minSize = new Vector2(500, 400);
            window.Show();
        }

        private void InitStyles()
        {
            if (stylesInitialized) return;

            headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 18,
                padding = new RectOffset(4, 4, 8, 8)
            };

            subHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                padding = new RectOffset(4, 4, 4, 4)
            };

            cardStyle = new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(12, 12, 8, 8),
                margin = new RectOffset(4, 4, 4, 4)
            };

            criticalStyle = new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(12, 12, 8, 8),
                margin = new RectOffset(4, 4, 2, 2)
            };

            warningStyle = new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(12, 12, 8, 8),
                margin = new RectOffset(4, 4, 2, 2)
            };

            infoStyle = new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(12, 12, 8, 8),
                margin = new RectOffset(4, 4, 2, 2)
            };

            stylesInitialized = true;
        }

        private void OnGUI()
        {
            InitStyles();

            // Top toolbar
            DrawToolbar();

            // Tab selection
            selectedTab = GUILayout.Toolbar(selectedTab, tabNames);
            EditorGUILayout.Space(8);

            // Main content area
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            switch (selectedTab)
            {
                case 0:
                    DrawOverviewTab();
                    break;
                case 1:
                    DrawIssuesTab();
                    break;
                case 2:
                    DrawColourblindPreviewTab();
                    break;
            }

            EditorGUILayout.EndScrollView();
        }

        /// Draws the top toolbar with analysis buttons.
        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Analyze Current Scene", EditorStyles.toolbarButton, GUILayout.Width(160)))
            {
                currentReport = SceneAnalyzer.AnalyzeCurrentScene();
                filterScene = "All Scenes";
            }

            if (GUILayout.Button("Analyze All Scenes", EditorStyles.toolbarButton, GUILayout.Width(140)))
            {
                currentReport = SceneAnalyzer.AnalyzeAllBuildScenes();
                filterScene = "All Scenes";
            }

            GUILayout.FlexibleSpace();

            if (currentReport != null)
            {
                if (GUILayout.Button("Export HTML Report", EditorStyles.toolbarButton, GUILayout.Width(130)))
                {
                    string path = ReportGenerator.GenerateHTMLReport(currentReport);
                    EditorUtility.RevealInFinder(path);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        /// Overview tab: shows summary cards and high-level stats.
        private void DrawOverviewTab()
        {
            if (currentReport == null)
            {
                DrawWelcomeMessage();
                return;
            }

            // Summary header
            EditorGUILayout.LabelField("Analysis Summary", headerStyle);

            EditorGUILayout.BeginVertical(cardStyle);
            EditorGUILayout.LabelField($"Project: {currentReport.ProjectName}");
            EditorGUILayout.LabelField($"Date: {currentReport.AnalysisDate:dd MMM yyyy HH:mm}");
            EditorGUILayout.LabelField($"Scenes Analyzed: {currentReport.ScenesAnalyzed.Count}");
            EditorGUILayout.LabelField($"Analysis Time: {currentReport.AnalysisDuration.TotalSeconds:F1}s");
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(8);

            // Issue counts
            EditorGUILayout.BeginHorizontal();

            DrawCountCard("Total", currentReport.TotalIssues, Color.grey);
            DrawCountCard("Critical", currentReport.CriticalCount, new Color(0.91f, 0.3f, 0.24f));
            DrawCountCard("Warnings", currentReport.WarningCount, new Color(0.95f, 0.61f, 0.07f));
            DrawCountCard("Info", currentReport.InfoCount, new Color(0.2f, 0.6f, 0.86f));

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(12);

            // Per-scene breakdown
            EditorGUILayout.LabelField("Issues by Scene", subHeaderStyle);

            foreach (string scene in currentReport.ScenesAnalyzed)
            {
                var sceneIssues = currentReport.GetIssuesByScene(scene);
                int critical = sceneIssues.Count(i => i.Severity == IssueSeverity.Critical);
                int warnings = sceneIssues.Count(i => i.Severity == IssueSeverity.Warning);

                EditorGUILayout.BeginVertical(cardStyle);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(scene, EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();

                if (critical > 0)
                {
                    var prevColor = GUI.color;
                    GUI.color = new Color(0.91f, 0.3f, 0.24f);
                    EditorGUILayout.LabelField($"{critical} critical", GUILayout.Width(70));
                    GUI.color = prevColor;
                }
                if (warnings > 0)
                {
                    var prevColor = GUI.color;
                    GUI.color = new Color(0.95f, 0.61f, 0.07f);
                    EditorGUILayout.LabelField($"{warnings} warnings", GUILayout.Width(80));
                    GUI.color = prevColor;
                }

                EditorGUILayout.LabelField($"{sceneIssues.Count} total", GUILayout.Width(60));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            // Per-category breakdown
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Issues by Category", subHeaderStyle);

            foreach (IssueCategory category in System.Enum.GetValues(typeof(IssueCategory)))
            {
                var catIssues = currentReport.GetIssuesByCategory(category);
                if (catIssues.Count > 0)
                {
                    EditorGUILayout.BeginVertical(cardStyle);
                    EditorGUILayout.LabelField($"{category}: {catIssues.Count} issues");
                    EditorGUILayout.EndVertical();
                }
            }
        }

        /// Issues tab: detailed list of all issues with filtering.
        private void DrawIssuesTab()
        {
            if (currentReport == null)
            {
                EditorGUILayout.HelpBox("Run an analysis first to see issues.", MessageType.Info);
                return;
            }

            // Filters
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField("Filters:", EditorStyles.boldLabel, GUILayout.Width(50));
            showCritical = GUILayout.Toggle(showCritical, "Critical", GUILayout.Width(70));
            showWarnings = GUILayout.Toggle(showWarnings, "Warnings", GUILayout.Width(75));
            showInfo = GUILayout.Toggle(showInfo, "Info", GUILayout.Width(50));

            GUILayout.FlexibleSpace();

            // Scene filter dropdown
            var sceneOptions = new List<string> { "All Scenes" };
            sceneOptions.AddRange(currentReport.ScenesAnalyzed);
            int sceneIndex = sceneOptions.IndexOf(filterScene);
            if (sceneIndex < 0) sceneIndex = 0;
            sceneIndex = EditorGUILayout.Popup(sceneIndex, sceneOptions.ToArray(), GUILayout.Width(150));
            filterScene = sceneOptions[sceneIndex];

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);

            // Filter issues
            var filteredIssues = currentReport.Issues.Where(issue =>
            {
                if (!showCritical && issue.Severity == IssueSeverity.Critical) return false;
                if (!showWarnings && issue.Severity == IssueSeverity.Warning) return false;
                if (!showInfo && issue.Severity == IssueSeverity.Info) return false;
                if (filterScene != "All Scenes" && issue.SceneName != filterScene) return false;
                return true;
            }).ToList();

            EditorGUILayout.LabelField($"Showing {filteredIssues.Count} of {currentReport.TotalIssues} issues");
            EditorGUILayout.Space(4);

            // Display issues
            foreach (var issue in filteredIssues)
            {
                DrawIssueCard(issue);
            }
        }

        /// Colourblind preview tab: lets developers test colour combinations.
        private void DrawColourblindPreviewTab()
        {
            EditorGUILayout.LabelField("Colourblind Simulation Preview", headerStyle);
            EditorGUILayout.HelpBox(
                "Use this tool to check how colour combinations appear to players " +
                "with colour vision deficiency. Select two colours and see how they " +
                "appear under different types of colourblindness.",
                MessageType.Info);

            EditorGUILayout.Space(8);

            // Colour pickers
            EditorGUILayout.BeginHorizontal();
            previewColor1 = EditorGUILayout.ColorField("Colour 1", previewColor1);
            previewColor2 = EditorGUILayout.ColorField("Colour 2", previewColor2);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(12);

            // Show original and simulated colours
            EditorGUILayout.LabelField("Original Colours", subHeaderStyle);
            DrawColourComparisonBar(previewColor1, previewColor2, "Original");

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Simulated Vision", subHeaderStyle);

            foreach (ColorblindType type in System.Enum.GetValues(typeof(ColorblindType)))
            {
                Color sim1 = ColorblindSimulator.SimulateColorblindness(previewColor1, type);
                Color sim2 = ColorblindSimulator.SimulateColorblindness(previewColor2, type);
                float difference = ColorblindSimulator.CalculateColorDifference(previewColor1, previewColor2, type);

                DrawColourComparisonBar(sim1, sim2, type.ToString());

                // Show warning if colours become indistinguishable
                if (difference < 0.1f)
                {
                    EditorGUILayout.HelpBox(
                        $"These colours become nearly indistinguishable under {type} " +
                        $"(difference: {difference:F3}). Add non-colour indicators.",
                        MessageType.Warning);
                }
            }

            EditorGUILayout.Space(8);

            // Contrast check
            float contrastRatio = ColorContrastChecker.CalculateContrastRatio(previewColor1, previewColor2);
            EditorGUILayout.LabelField("Contrast Analysis", subHeaderStyle);
            EditorGUILayout.BeginVertical(cardStyle);
            EditorGUILayout.LabelField($"Contrast Ratio: {contrastRatio:F2}:1");

            bool passesAANormal = contrastRatio >= ColorContrastChecker.AA_NORMAL_TEXT_RATIO;
            bool passesAALarge = contrastRatio >= ColorContrastChecker.AA_LARGE_TEXT_RATIO;

            EditorGUILayout.LabelField(
                $"WCAG AA (Normal Text, 4.5:1): {(passesAANormal ? "PASS" : "FAIL")}");
            EditorGUILayout.LabelField(
                $"WCAG AA (Large Text, 3.0:1): {(passesAALarge ? "PASS" : "FAIL")}");
            EditorGUILayout.EndVertical();
        }

        /// Draws the welcome message shown before first analysis.
        private void DrawWelcomeMessage()
        {
            EditorGUILayout.Space(20);

            EditorGUILayout.LabelField("Accessibility Analyzer", headerStyle);
            EditorGUILayout.Space(4);

            EditorGUILayout.HelpBox(
                "Analyze your Unity game for visual accessibility issues.\n\n" +
                "This tool checks for:\n" +
                "  - Colour contrast violations (WCAG 2.1)\n" +
                "  - Colourblind-unfriendly colour combinations\n" +
                "  - Text readability issues (font size, spacing)\n" +
                "  - Visual clutter / element density\n\n" +
                "Click 'Analyze Current Scene' or 'Analyze All Scenes' to begin.",
                MessageType.Info);

            EditorGUILayout.Space(12);

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Analyze Current Scene", GUILayout.Width(200), GUILayout.Height(36)))
            {
                currentReport = SceneAnalyzer.AnalyzeCurrentScene();
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        /// Draws a summary count card (used in overview).
        private void DrawCountCard(string label, int count, Color accentColor)
        {
            EditorGUILayout.BeginVertical(cardStyle, GUILayout.MinWidth(80));

            var prevColor = GUI.color;
            GUI.color = accentColor;
            EditorGUILayout.LabelField(count.ToString(),
                new GUIStyle(EditorStyles.boldLabel) { fontSize = 24, alignment = TextAnchor.MiddleCenter });
            GUI.color = prevColor;

            EditorGUILayout.LabelField(label,
                new GUIStyle(EditorStyles.centeredGreyMiniLabel));

            EditorGUILayout.EndVertical();
        }

        /// Draws a single issue as an expandable card in the Issues tab.
        private void DrawIssueCard(AccessibilityIssue issue)
        {
            GUIStyle style = issue.Severity switch
            {
                IssueSeverity.Critical => criticalStyle,
                IssueSeverity.Warning => warningStyle,
                _ => infoStyle
            };

            EditorGUILayout.BeginVertical(style);

            // Header line: severity + category + element name
            EditorGUILayout.BeginHorizontal();

            string severityLabel = issue.Severity switch
            {
                IssueSeverity.Critical => "[CRITICAL]",
                IssueSeverity.Warning => "[WARNING]",
                _ => "[INFO]"
            };

            Color severityColor = issue.Severity switch
            {
                IssueSeverity.Critical => new Color(0.91f, 0.3f, 0.24f),
                IssueSeverity.Warning => new Color(0.95f, 0.61f, 0.07f),
                _ => new Color(0.2f, 0.6f, 0.86f)
            };

            var prevCol = GUI.color;
            GUI.color = severityColor;
            EditorGUILayout.LabelField(severityLabel, EditorStyles.boldLabel, GUILayout.Width(80));
            GUI.color = prevCol;

            EditorGUILayout.LabelField($"{issue.Category} | {issue.ElementName}", EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();

            // Scene and path
            EditorGUILayout.LabelField($"Scene: {issue.SceneName}", EditorStyles.miniLabel);
            if (!string.IsNullOrEmpty(issue.ElementPath))
                EditorGUILayout.LabelField($"Path: {issue.ElementPath}", EditorStyles.miniLabel);

            EditorGUILayout.Space(4);

            // Description
            EditorGUILayout.LabelField(issue.Description, EditorStyles.wordWrappedLabel);

            // Metrics
            if (issue.MeasuredValue.HasValue && issue.RequiredValue.HasValue)
            {
                EditorGUILayout.LabelField(
                    $"Measured: {issue.MeasuredValue.Value:F2} | Required: {issue.RequiredValue.Value:F2}",
                    EditorStyles.miniLabel);
            }

            // Colour swatches
            if (issue.ForegroundColor.HasValue && issue.BackgroundColor.HasValue)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Colours:", GUILayout.Width(55));
                EditorGUILayout.ColorField(GUIContent.none, issue.ForegroundColor.Value,
                    false, false, false, GUILayout.Width(40));
                EditorGUILayout.ColorField(GUIContent.none, issue.BackgroundColor.Value,
                    false, false, false, GUILayout.Width(40));
                EditorGUILayout.EndHorizontal();
            }

            // Standard reference
            if (!string.IsNullOrEmpty(issue.Standard))
                EditorGUILayout.LabelField($"Standard: {issue.Standard}", EditorStyles.miniLabel);

            // Suggested fix colour for contrast issues
            if (issue.Category == IssueCategory.ColorContrast &&
                issue.ForegroundColor.HasValue && issue.BackgroundColor.HasValue)
            {
                float target = issue.RequiredValue ?? ColorContrastChecker.AA_NORMAL_TEXT_RATIO;
                Color suggested = ColorContrastChecker.SuggestFixedForeground(
                    issue.ForegroundColor.Value, issue.BackgroundColor.Value, target);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Suggested fix:", GUILayout.Width(90));
                EditorGUILayout.ColorField(GUIContent.none, suggested,
                    false, false, false, GUILayout.Width(40));
                EditorGUILayout.LabelField(
                    $"{ColorContrastChecker.ColorToHex(suggested)}  " +
                    $"(ratio: {ColorContrastChecker.CalculateContrastRatio(suggested, issue.BackgroundColor.Value):F2}:1)",
                    EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(4);

            // Recommendation
            EditorGUILayout.LabelField("Recommendation:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(issue.Recommendation, EditorStyles.wordWrappedLabel);

            EditorGUILayout.Space(4);

            // Navigate to the flagged GameObject in the scene hierarchy
            if (!string.IsNullOrEmpty(issue.ElementPath))
            {
                if (GUILayout.Button("Select in Scene", GUILayout.Width(120)))
                {
                    var obj = GameObject.Find(issue.ElementPath);
                    if (obj != null)
                    {
                        Selection.activeGameObject = obj;
                        EditorGUIUtility.PingObject(obj);
                    }
                    else
                    {
                        EditorUtility.DisplayDialog(
                            "Object Not Found",
                            $"Could not locate '{issue.ElementPath}' in the current scene.\n\n" +
                            "Make sure the scene containing this issue is open.",
                            "OK");
                    }
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(2);
        }

        /// Draws a horizontal bar showing two colours side by side.
        /// Used in the colourblind preview tab.
        private void DrawColourComparisonBar(Color color1, Color color2, string label)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(120));

            // Draw colour rectangles
            Rect rect1 = GUILayoutUtility.GetRect(60, 24);
            EditorGUI.DrawRect(rect1, color1);

            Rect rect2 = GUILayoutUtility.GetRect(60, 24);
            EditorGUI.DrawRect(rect2, color2);

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }
    }
}
