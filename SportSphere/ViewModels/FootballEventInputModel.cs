
using System.ComponentModel.DataAnnotations;
using SportSphere.Models;

namespace SportSphere.ViewModels
{
    public class FootballEventInputModel
    {
        [Range(1, int.MaxValue)]
        public int MatchId { get; set; }

        [EnumDataType(typeof(MatchEventType))]
        public MatchEventType EventType { get; set; }

        [Range(1, int.MaxValue)]
        public int TeamId { get; set; }

        [Range(1, int.MaxValue)]
        public int? PlayerId { get; set; }

        [Range(1, int.MaxValue)]
        public int? BeneficiaryTeamId { get; set; }

        [Range(1, int.MaxValue)]
        public int? OutgoingPlayerId { get; set; }

        [Range(1, int.MaxValue)]
        public int? IncomingPlayerId { get; set; }

        [Range(1, int.MaxValue)]
        public int? AssistPlayerId { get; set; }

        [EnumDataType(typeof(FootballPeriod))]
        public FootballPeriod Period { get; set; }

        // Normal halves: 1–45.
        // Extra-time halves: 1–15.
        // The service enforces the period-specific maximum.
        [Range(1, 45)]
        public int PeriodMinute { get; set; }

        // Null means no added time.
        [Range(1, 30)]
        public int? AddedTimeMinute { get; set; }
    }
}
