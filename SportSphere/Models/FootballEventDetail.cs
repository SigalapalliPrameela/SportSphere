using System.ComponentModel.DataAnnotations;
namespace SportSphere.Models
{
    public class FootballEventDetail
    {

        //One Football detail record per MatchEvent
        [Key]
        public int MatchEventId { get; set; }

        //Team associated with the event
        //For an own goal, this is the player's actual team.
        [Required]
        public int TeamId { get; set; }

        // Player who performed the event.
        // Used for goals, own goals and cards.
        public int? PlayerId { get; set; }

        // Used for own goals:
        // The opposing team that receives the goal.
        public int? BeneficiaryTeamId { get; set; }

        // Used for substitutions
        public int? OutgoingPlayerId { get; set; }

        public int? IncomingPlayerId { get; set; }

        // Optional assist for a normal goal
        public int? AssistPlayerId { get; set; }

        [Required]
        public FootballPeriod Period { get; set; }

        // Match minute, for example 23 or 45
        [Range(1, 45)]
        public int PeriodMinute { get; set; }

        // Added time, for example 45+2
        [Range(0, 30)]
        public int? AddedTimeMinute { get; set; }

        // Navigation properties
        public MatchEvent MatchEvent { get; set; } = null!;

        public Team Team { get; set; } = null!;

        public Player? Player { get; set; }

        public Team? BeneficiaryTeam { get; set; }

        public Player? OutgoingPlayer { get; set; }

        public Player? IncomingPlayer { get; set; }

        public Player? AssistPlayer { get; set; }
    }
}
