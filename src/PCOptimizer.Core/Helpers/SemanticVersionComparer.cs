using System;

namespace PCOptimizer.Core.Helpers
{
    public static class SemanticVersionComparer
    {
        public static bool TryParse(string versionText, out Version parsed)
        {
            parsed = null;
            if (string.IsNullOrWhiteSpace(versionText))
            {
                return false;
            }

            string cleaned = versionText.Trim();
            if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned.Substring(1);
            }

            int dashIndex = cleaned.IndexOf('-');
            if (dashIndex > 0)
            {
                cleaned = cleaned.Substring(0, dashIndex);
            }

            return Version.TryParse(cleaned, out parsed);
        }

        public static int Compare(string leftVersion, string rightVersion)
        {
            Version left, right;
            if (!TryParse(leftVersion, out left))
            {
                throw new ArgumentException("Invalid semantic version: " + leftVersion, "leftVersion");
            }
            if (!TryParse(rightVersion, out right))
            {
                throw new ArgumentException("Invalid semantic version: " + rightVersion, "rightVersion");
            }

            return Normalize(left).CompareTo(Normalize(right));
        }

        private static Version Normalize(Version v)
        {
            int build = v.Build >= 0 ? v.Build : 0;
            int rev = v.Revision >= 0 ? v.Revision : 0;
            return new Version(v.Major, v.Minor, build, rev);
        }
    }
}
