using UnityEngine;
using System.Collections.Generic;

namespace AccessibilityAnalyzer.Core
{
    /// Type of colour vision deficiency to simulate.
    public enum ColorblindType
    {
        Protanopia,     // No red cones (~1% of males)
        Deuteranopia,   // No green cones (~1% of males)
        Tritanopia      // No blue cones (~0.003% of population)
    }

    /// Simulates colour vision deficiency using the Brettel et al. (1997) algorithm.
    /// This code transforms RGB colours into the reduced gamut
    /// perceived by people with dichromatic vision, allowing developers
    /// to see their game as colourblind players would
    public static class ColorblindSimulator
    {
        // Transformation matrices for each type of colour vision deficiency.
        // Based on Brettel et al. (1997) simulation model.
        // Each matrix transforms linear RGB to simulated dichromatic RGB.

        // Protanopia matrices (no red cones - red-green colourblindness)
        private static readonly float[,] ProtanopiaMatrix = new float[,]
        {
            { 0.152286f, 1.052583f, -0.204868f },
            { 0.114503f, 0.786281f,  0.099216f },
            { -0.003882f, -0.048116f, 1.051998f }
        };

        // Deuteranopia matrices (no green cones - red-green colourblindness)
        private static readonly float[,] DeuteranopiaMatrix = new float[,]
        {
            { 0.367322f, 0.860646f, -0.227968f },
            { 0.280085f, 0.672501f,  0.047413f },
            { -0.011820f, 0.042940f, 0.968881f }
        };

        // Tritanopia matrices (no blue cones - blue-yellow colourblindness)
        private static readonly float[,] TritanopiaMatrix = new float[,]
        {
            { 1.255528f, -0.076749f, -0.178779f },
            { -0.078411f, 0.930809f,  0.147602f },
            { 0.004733f, 0.691367f,   0.303900f }
        };

        /// Simulates how a colour appears to someone with the specified
        /// colour vision deficiency.
        public static Color SimulateColorblindness(Color original, ColorblindType type)
        {
            float[,] matrix = type switch
            {
                ColorblindType.Protanopia => ProtanopiaMatrix,
                ColorblindType.Deuteranopia => DeuteranopiaMatrix,
                ColorblindType.Tritanopia => TritanopiaMatrix,
                _ => ProtanopiaMatrix
            };

            // Convert sRGB to linear RGB for accurate simulation
            float linR = SRGBToLinear(original.r);
            float linG = SRGBToLinear(original.g);
            float linB = SRGBToLinear(original.b);

            // Apply transformation matrix
            float simR = matrix[0, 0] * linR + matrix[0, 1] * linG + matrix[0, 2] * linB;
            float simG = matrix[1, 0] * linR + matrix[1, 1] * linG + matrix[1, 2] * linB;
            float simB = matrix[2, 0] * linR + matrix[2, 1] * linG + matrix[2, 2] * linB;

            // Convert back to sRGB and clamp
            return new Color(
                Mathf.Clamp01(LinearToSRGB(simR)),
                Mathf.Clamp01(LinearToSRGB(simG)),
                Mathf.Clamp01(LinearToSRGB(simB)),
                original.a // Preserve alpha
            );
        }

        /// Calculates how different two colours appear under a specific CVD type.
        /// Returns a value between 0 (identical) and 1 (maximally different).
        /// Used to detect if two distinct colours become indistinguishable.
        public static float CalculateColorDifference(Color color1, Color color2, ColorblindType type)
        {
            Color sim1 = SimulateColorblindness(color1, type);
            Color sim2 = SimulateColorblindness(color2, type);

            // Calculate Euclidean distance in RGB space
            float dr = sim1.r - sim2.r;
            float dg = sim1.g - sim2.g;
            float db = sim1.b - sim2.b;

            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }

        /// Checks whether two colours that should be distinguishable become
        /// too similar under colour vision deficiency simulation.
        /// Threshold of 0.1 based on perceptual difference studies.
        public static AccessibilityIssue CheckColorblindSafety(
            Color color1,
            Color color2,
            string color1Label,
            string color2Label,
            string sceneName,
            string elementName,
            float threshold = 0.1f)
        {
            // Check all three types of CVD
            foreach (ColorblindType type in System.Enum.GetValues(typeof(ColorblindType)))
            {
                float difference = CalculateColorDifference(color1, color2, type);

                if (difference < threshold)
                {
                    float originalDifference = CalculateColorDifference(
                        color1, color2, ColorblindType.Protanopia);

                    // Calculate how distinguishable the original colours are
                    float origDr = color1.r - color2.r;
                    float origDg = color1.g - color2.g;
                    float origDb = color1.b - color2.b;
                    float origDist = Mathf.Sqrt(origDr * origDr + origDg * origDg + origDb * origDb);

                    IssueSeverity severity = difference < 0.05f
                        ? IssueSeverity.Critical
                        : IssueSeverity.Warning;

                    string description =
                        $"'{color1Label}' ({ColorContrastChecker.ColorToHex(color1)}) and " +
                        $"'{color2Label}' ({ColorContrastChecker.ColorToHex(color2)}) become " +
                        $"nearly indistinguishable under {type} simulation " +
                        $"(colour difference: {difference:F3}, threshold: {threshold:F3}).";

                    string recommendation =
                        $"Do not rely solely on colour to distinguish these elements. " +
                        $"Add shape, pattern, or text labels as secondary identifiers. " +
                        $"Consider adjusting colours to maintain distinction under {type}.";

                    var issue = new AccessibilityIssue(
                        severity,
                        IssueCategory.ColorblindSafety,
                        sceneName,
                        elementName,
                        description,
                        recommendation)
                    {
                        Standard = "WCAG 2.1 SC 1.4.1 (Use of Color)",
                        MeasuredValue = difference,
                        RequiredValue = threshold,
                        ForegroundColor = color1,
                        BackgroundColor = color2
                    };

                    return issue;
                }
            }

            return null; // Passes all CVD checks
        }

        /// Converts an sRGB channel value to linear RGB.
        private static float SRGBToLinear(float channel)
        {
            if (channel <= 0.04045f)
                return channel / 12.92f;
            return Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }

        /// Converts a linear RGB channel value back to sRGB.
        private static float LinearToSRGB(float channel)
        {
            if (channel <= 0.0031308f)
                return channel * 12.92f;
            return 1.055f * Mathf.Pow(channel, 1f / 2.4f) - 0.055f;
        }
    }
}
