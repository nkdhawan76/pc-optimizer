using System;
using System.Collections.Generic;

namespace PCOptimizer.Core.Models
{
    public enum HealthSeverity
    {
        Healthy = 0,
        Informational = 1,
        Recommendation = 2,
        Warning = 3,
        Critical = 4
    }

    public sealed class HealthFinding
    {
        public string Category { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public HealthSeverity Severity { get; set; }
        public string RecommendedAction { get; set; }
    }

    public sealed class HealthCheckReport
    {
        public DateTime ScannedAtUtc { get; set; }
        public int Score { get; set; }
        public string ScoreLabel { get; set; }
        public string ScoringCriteriaNote { get; set; }
        public IList<HealthFinding> Findings { get; set; }
    }
}
