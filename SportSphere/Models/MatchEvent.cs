
using System.ComponentModel.DataAnnotations;

namespace SportSphere.Models
{
    public class MatchEvent
    {
        public int Id { get; set; }

        [Required]
        public int MatchId { get; set; }

        [Required]
        public MatchEventType EventType { get; set; }

        // Who recorded this event?
        [Required]
        [StringLength(450)]
        public string RecordedByOfficialUserId { get; set; } = string.Empty;

        public DateTime RecordedAtUtc { get; set; }
            = DateTime.UtcNow;

        // Correction history:
        // A new event can reference the event it corrects.
        public int? CorrectsEventId { get; set; }

        [StringLength(500)]
        public string? CorrectionReason { get; set; }

        // Soft-void information.
        // We preserve the original record instead of deleting it.
        public bool IsVoided { get; set; } = false;

        public DateTime? VoidedAtUtc { get; set; }

        [StringLength(450)]
        public string? VoidedByOfficialUserId { get; set; }

        [StringLength(500)]
        public string? VoidReason { get; set; }

        // SQL Server concurrency protection.
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        // Navigation properties
        public Match Match { get; set; } = null!;

        public MatchEvent? CorrectsEvent { get; set; }
    }
}
