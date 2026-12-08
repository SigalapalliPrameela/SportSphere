
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.Services;
using SportSphere.ViewModels;

namespace SportSphere.Tests.Services;

[TestFixture]
public class FootballEventValidationServiceTests
{
    private SqliteConnection _connection = null!;
    private SportSphereContext _context = null!;
    private FootballEventValidationService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<SportSphereContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new SportSphereContext(options);

        await _context.Database.EnsureCreatedAsync();

        _service = new FootballEventValidationService(_context);

        await SeedDataAsync();
    }

    private async Task SeedDataAsync()
    {
        var sport = await _context.Sports
            .FirstAsync(s => s.NormalizedName == "FOOTBALL");

        var clubA = new Club
        {
            Name = "Test Club A",
            City = "Hyderabad",
            FoundedYear = 2020
        };

        var clubB = new Club
        {
            Name = "Test Club B",
            City = "Delhi",
            FoundedYear = 2020
        };

        _context.Clubs.AddRange(clubA, clubB);
        await _context.SaveChangesAsync();

        var clubSportA = new ClubSport
        {
            ClubId = clubA.Id,
            SportId = sport.Id
        };

        var clubSportB = new ClubSport
        {
            ClubId = clubB.Id,
            SportId = sport.Id
        };

        _context.ClubSports.AddRange(clubSportA, clubSportB);
        await _context.SaveChangesAsync();

        var teamA = new Team
        {
            Name = "Team A",
            ClubId = clubA.Id,
            SportId = sport.Id
        };

        var teamB = new Team
        {
            Name = "Team B",
            ClubId = clubB.Id,
            SportId = sport.Id
        };

        _context.Teams.AddRange(teamA, teamB);
        await _context.SaveChangesAsync();

        var player = new Player
        {
            Name = "Test Player",
            Age = 22,
            SportId = sport.Id,
            ClubId = clubA.Id,
            City = "Hyderabad"
        };

        _context.Players.Add(player);
        await _context.SaveChangesAsync();

        _context.TeamPlayers.Add(new TeamPlayer
        {
            TeamId = teamA.Id,
            PlayerId = player.Id,
            JoinedOn = DateTime.UtcNow.Date,
            LeftOn = null
        });

        var tournament = new Tournament
        {
            Name = "Test Football Tournament",
            SportId = sport.Id,
            Location = "Hyderabad",
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(10),
            RegistrationDeadline = DateTime.UtcNow.Date,
            MinPlayers = 1,
            MaxPlayers = 20
        };

        _context.Tournaments.Add(tournament);
        await _context.SaveChangesAsync();

        var match = new Match
        {
            TournamentId = tournament.Id,
            TeamAId = teamA.Id,
            TeamBId = teamB.Id,
            StartDateTime = DateTime.UtcNow,
            EndDateTime = DateTime.UtcNow.AddHours(2),
            Venue = "Test Stadium",
            Status = MatchStatus.InProgress
        };

        _context.Matches.Add(match);
        await _context.SaveChangesAsync();

        TestMatchId = match.Id;
        TestTeamAId = teamA.Id;
        TestTeamBId = teamB.Id;
        TestPlayerId = player.Id;
    }

    private int TestMatchId { get; set; }
    private int TestTeamAId { get; set; }
    private int TestTeamBId { get; set; }
    private int TestPlayerId { get; set; }

    [Test]
    public async Task ValidateAsync_ValidGoal_ReturnsNoErrors()
    {
        var model = CreateGoalModel();

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public async Task ValidateAsync_GoalWithoutScorer_ReturnsError()
    {
        var model = CreateGoalModel();
        model.PlayerId = null;

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    [Test]
    public async Task ValidateAsync_PlayerWithInactiveMembership_ReturnsError()
    {
        var membership = await _context.TeamPlayers
            .FirstAsync(tp => tp.PlayerId == TestPlayerId);

        membership.LeftOn = DateTime.UtcNow.Date;
        await _context.SaveChangesAsync();

        var model = CreateGoalModel();

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    [Test]
    public async Task ValidateAsync_ScheduledMatch_ReturnsError()
    {
        var match = await _context.Matches
            .FirstAsync(m => m.Id == TestMatchId);

        match.Status = MatchStatus.Scheduled;
        await _context.SaveChangesAsync();

        var model = CreateGoalModel();

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    [Test]
    public async Task ValidateAsync_PenaltyShootout_ReturnsError()
    {
        var model = CreateGoalModel();
        model.Period = FootballPeriod.PenaltyShootout;

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }


    [Test]
    public async Task ValidateAsync_FirstYellowCard_ReturnsNoErrors()
    {
        var model = CreateCardModel(MatchEventType.YellowCard);

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public async Task ValidateAsync_SecondYellowCard_ReturnsNoErrors()
    {
        await RecordCardAsync(MatchEventType.YellowCard);
        var model = CreateCardModel(MatchEventType.YellowCard);

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Empty,
            "The second yellow must be recorded; it causes dismissal after being saved.");
    }

    [Test]
    public async Task ValidateAsync_ThirdYellowCard_ReturnsError()
    {
        await RecordCardAsync(MatchEventType.YellowCard);
        await RecordCardAsync(MatchEventType.YellowCard);
        var model = CreateCardModel(MatchEventType.YellowCard);

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    [Test]
    public async Task ValidateAsync_PlayerDismissedBySecondYellowCannotScoreGoal()
    {
        await RecordCardAsync(MatchEventType.YellowCard);
        await RecordCardAsync(MatchEventType.YellowCard);
        var model = CreateGoalModel();

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    [Test]
    public async Task ValidateAsync_DirectRedCard_ReturnsNoErrors()
    {
        var model = CreateCardModel(MatchEventType.RedCard);

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public async Task ValidateAsync_RedCardAfterOneYellow_ReturnsNoErrors()
    {
        await RecordCardAsync(MatchEventType.YellowCard);
        var model = CreateCardModel(MatchEventType.RedCard);

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public async Task ValidateAsync_RedCardAfterTwoYellows_ReturnsError()
    {
        await RecordCardAsync(MatchEventType.YellowCard);
        await RecordCardAsync(MatchEventType.YellowCard);
        var model = CreateCardModel(MatchEventType.RedCard);

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    [Test]
    public async Task ValidateAsync_DismissedPlayerCannotScoreGoal()
    {
        await RecordCardAsync(MatchEventType.RedCard);
        var model = CreateGoalModel();

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    [Test]
    public async Task ValidateAsync_VoidedRedCardDoesNotDismissPlayer()
    {
        await RecordCardAsync(MatchEventType.RedCard, isVoided: true);
        var model = CreateGoalModel();

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Empty);
    }

    [Test]
    public async Task ValidateAsync_DismissedPlayerCannotBeSubstituted()
    {
        var secondPlayer = new Player
        {
            Name = "Substitute Player",
            Age = 21,
            SportId = await _context.Sports
                .Where(s => s.NormalizedName == "FOOTBALL")
                .Select(s => s.Id)
                .FirstAsync(),
            ClubId = (await _context.Teams
                .Where(t => t.Id == TestTeamAId)
                .Select(t => t.ClubId)
                .FirstAsync()),
            City = "Hyderabad"
        };
        _context.Players.Add(secondPlayer);
        await _context.SaveChangesAsync();
        _context.TeamPlayers.Add(new TeamPlayer
        {
            TeamId = TestTeamAId,
            PlayerId = secondPlayer.Id,
            JoinedOn = DateTime.UtcNow.Date
        });
        await _context.SaveChangesAsync();

        await RecordCardAsync(MatchEventType.RedCard);

        var model = new FootballEventInputModel
        {
            MatchId = TestMatchId,
            EventType = MatchEventType.Substitution,
            TeamId = TestTeamAId,
            OutgoingPlayerId = TestPlayerId,
            IncomingPlayerId = secondPlayer.Id,
            Period = FootballPeriod.SecondHalf,
            PeriodMinute = 10
        };

        var errors = await _service.ValidateAsync(model);

        Assert.That(errors, Is.Not.Empty);
    }

    private FootballEventInputModel CreateCardModel(MatchEventType eventType)
    {
        return new FootballEventInputModel
        {
            MatchId = TestMatchId,
            EventType = eventType,
            TeamId = TestTeamAId,
            PlayerId = TestPlayerId,
            Period = FootballPeriod.FirstHalf,
            PeriodMinute = 20
        };
    }

    private async Task RecordCardAsync(
        MatchEventType eventType,
        bool isVoided = false)
    {
        var matchEvent = new MatchEvent
        {
            MatchId = TestMatchId,
            EventType = eventType,
            RecordedByOfficialUserId = "test-official",
            IsVoided = isVoided
        };

        _context.MatchEvents.Add(matchEvent);
        await _context.SaveChangesAsync();

        _context.FootballEventDetails.Add(new FootballEventDetail
        {
            MatchEventId = matchEvent.Id,
            TeamId = TestTeamAId,
            PlayerId = TestPlayerId,
            Period = FootballPeriod.FirstHalf,
            PeriodMinute = 10
        });
        await _context.SaveChangesAsync();
    }

    private FootballEventInputModel CreateGoalModel()
    {
        return new FootballEventInputModel
        {
            MatchId = TestMatchId,
            EventType = MatchEventType.Goal,
            TeamId = TestTeamAId,
            PlayerId = TestPlayerId,
            Period = FootballPeriod.FirstHalf,
            PeriodMinute = 20
        };
    }

    [TearDown]
    public async Task TearDown()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
