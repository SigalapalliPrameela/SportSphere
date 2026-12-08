using Microsoft.EntityFrameworkCore;
using SportSphere.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;



namespace SportSphere.Data
{
    public class SportSphereContext : IdentityDbContext<IdentityUser,IdentityRole,string>
    {
        public SportSphereContext(DbContextOptions<SportSphereContext> options) : base(options)
        { }

        public DbSet<Club> Clubs { get; set; } = null!;

        public DbSet<Player> Players { get; set; } = null!;

        public DbSet<Tournament> Tournaments { get; set; } = null!;

        public DbSet<Match> Matches { get; set; } = null!;

        public DbSet<MatchOfficialAssignment> MatchOfficialAssignments { get; set; } = null!;

        public DbSet<MatchScore> MatchScores { get; set; }
        public DbSet<Sport> Sports { get; set; } = null!;

        public DbSet<ClubSport> ClubSports { get; set; } = null!;

        public DbSet<Team> Teams { get; set; } = null!;

        public DbSet<TeamPlayer> TeamPlayers { get; set; } = null!;

        public DbSet<TournamentTeam> TournamentTeams { get; set; } = null!;

        public DbSet<ClubManagerApplication> ClubManagerApplications { get; set; } = null!;

        public DbSet<ClubManager> ClubManagers { get; set; } = null!;

        public DbSet<ClubManagerApplicationSport> ClubManagerApplicationSports { get; set; } = null!;

        public DbSet<TournamentTeamApplication> TournamentTeamApplications
        { get; set; } = null!;

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<MatchEvent> MatchEvents { get; set; } = null!;

        public DbSet<FootballEventDetail> FootballEventDetails { get; set; } = null!;

        public DbSet<MatchPlayerParticipation> MatchPlayerParticipations{  get;  set;}

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            //Identity table configuration
            //By default, Identity expects tables named AspNetUsers, AspNetRoles so we wre explicitly telling table names
            modelBuilder.Entity<IdentityUser>().ToTable("SportSphere_Users");

            modelBuilder.Entity<IdentityRole>().ToTable("SportSphere_Roles");

            modelBuilder.Entity<IdentityUserRole<string>>().ToTable("SportSphere_UserRoles");

            modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("SportSphere_UserClaims");

            modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("SportSphere_RoleClaims");

            modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("SportSphere_UserLogins");

            modelBuilder.Entity<IdentityUserToken<string>>().ToTable("SportSphere_UserTokens");

            //SportSphere tables naming configuration
            // SportSphere tables naming configuration
            modelBuilder.Entity<Club>(entity =>
            {
                entity.ToTable("SportSphere_Clubs");

                if (!Database.IsSqlite())
                {
                    entity.Property(c => c.PublicId)
                          .HasDefaultValueSql("NEWID()");
                }
                entity.HasIndex(c => c.PublicId)
                      .IsUnique();
            }); // explicitly naming our table
            modelBuilder.Entity<Player>(entity =>
            {
                entity.ToTable("SportSphere_Players");

                if (!Database.IsSqlite())
                {
                    entity.Property(p => p.PublicId)
                            .HasDefaultValueSql("NEWID()");
                }
                entity.HasIndex(p => p.PublicId)
                    .IsUnique();
            });
                modelBuilder.Entity<Tournament>(entity =>
            {
                entity.ToTable("SportSphere_Tournaments");

                if (!Database.IsSqlite())
                {
                    entity.Property(t => t.PublicId)
                        .HasDefaultValueSql("NEWID()");
                }
                entity.HasIndex(t => t.PublicId)
                    .IsUnique();
            });
            modelBuilder.Entity<Match>(entity =>
            {
                entity.ToTable("SportSphere_Matches");

                if (!Database.IsSqlite())
                {
                    entity.Property(m => m.PublicId)
                    .HasDefaultValueSql("NEWID()");
                }
                entity.HasIndex(m => m.PublicId)
                    .IsUnique();
            });
                modelBuilder.Entity<Sport>().ToTable("SportSphere_Sports");
            // Prevent duplicate sports at database level.
            modelBuilder.Entity<Sport>()
                .HasIndex(s => s.NormalizedName)
                .IsUnique();


            modelBuilder.Entity<Player>()
    .HasOne(p => p.Sport)
    .WithMany()
    .HasForeignKey(p => p.SportId)
    .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<Player>().HasOne(p => p.Club)
                .WithMany()
                .HasForeignKey(p => p.ClubId)
                .OnDelete(DeleteBehavior.Restrict);

            

            modelBuilder.Entity<Tournament>()
    .HasOne(t => t.Sport)
    .WithMany()
    .HasForeignKey(t => t.SportId)
    .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Sport>().HasData(
                new Sport
                {
                    Id = 1,
                    Name = "Football",
                    NormalizedName = "FOOTBALL",
                    Description = "Association football",
                    IsActive = true
                });

            // ClubSport many-to-many relationship configuration 
            modelBuilder.Entity<ClubSport>(entity =>
            {
                entity.ToTable("SportSphere_ClubSports");

                //Composite primary key
                entity.HasKey(cs => new { cs.ClubId, cs.SportId });

                //Club relationship
                entity.HasOne(cs => cs.Club).WithMany(c => c.ClubSports).HasForeignKey(cs => cs.ClubId).OnDelete(DeleteBehavior.Cascade);

                // Sport relationship
                entity.HasOne(cs => cs.Sport).WithMany(s => s.ClubSports).HasForeignKey(cs => cs.SportId).OnDelete(DeleteBehavior.Restrict);


            });

            modelBuilder.Entity<Team>(entity =>
            {
                entity.ToTable("SportSphere_Teams");

                entity.HasKey(t => t.Id);


                // Public GUID used in URLs.
                if (!Database.IsSqlite())
                {
                    entity.Property(t => t.PublicId)
                        .HasDefaultValueSql("NEWID()");
                }
                entity.HasIndex(t => t.PublicId)
                    .IsUnique();

                // Preserve the existing ClubSport relationship.
                entity.HasOne(t => t.ClubSport)
                      .WithMany(cs => cs.Teams)
                      .HasForeignKey(t => new
                      {
                          t.ClubId,
                          t.SportId

                      }).HasPrincipalKey(cs => new { cs.ClubId, cs.SportId }).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TeamPlayer>(entity =>
            {
                entity.ToTable("SportSphere_TeamPlayers");

                entity.HasKey(tp => tp.Id);

                entity.HasOne(tp => tp.Team)
                      .WithMany(t => t.TeamPlayers)
                      .HasForeignKey(tp => tp.TeamId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(tp => tp.Player)
                      .WithMany(p => p.TeamPlayers)
                      .HasForeignKey(tp => tp.PlayerId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Only one active team membership per player.
                entity.HasIndex(tp => tp.PlayerId)
                      .IsUnique()
                      .HasFilter("[LeftOn] IS NULL");
            });

            modelBuilder.Entity<TournamentTeam>(entity =>
            {
                entity.ToTable("SportSphere_TournamentTeams");

                entity.HasKey(tt => tt.Id);

                //Tournament relation
                entity.HasOne(tt => tt.Tournament).
                WithMany().
                HasForeignKey(tt => tt.TournamentId).
                OnDelete(DeleteBehavior.Restrict);

                //Team Relationship
                entity.HasOne(tt => tt.Team).
                WithMany().
                HasForeignKey(tt => tt.TeamId).
                OnDelete(DeleteBehavior.Restrict);

                //Prevent Duplicate team registration in same tournament
                entity.HasIndex(tt => new { tt.TournamentId, tt.TeamId }).IsUnique();

                //Club relationship
                entity.HasOne<Club>()
                .WithMany()
                .HasForeignKey(tt => tt.ClubId)
                .OnDelete(DeleteBehavior.Restrict);

                //Only one approvedteam registration per club per tournament
                entity.HasIndex(tt => new { tt.TournamentId, tt.ClubId }).IsUnique();
            });

            //ClubManagerApplication configuration
            modelBuilder.Entity<ClubManagerApplication>(entity =>
            {
                entity.ToTable("SportSphere_ClubManagerApplications");

                // Appication belongs to an Identity user.
                entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

                // Admin who reviewed the application.
                entity.HasOne(a => a.ReviewedByUser)
                      .WithMany()
                      .HasForeignKey(a => a.ReviewedByUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Club can be null for a proposed new club.
                entity.HasOne(a => a.Club)
                      .WithMany()
                      .HasForeignKey(a => a.ClubId)
                      .OnDelete(DeleteBehavior.Restrict);

            });

            // ClubManager assignment configuration
            modelBuilder.Entity<ClubManager>(entity =>
            {
                entity.ToTable("SportSphere_ClubManagers");

                entity.HasOne(cm => cm.User)
                      .WithMany()
                      .HasForeignKey(cm => cm.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cm => cm.Club)
                      .WithMany()
                      .HasForeignKey(cm => cm.ClubId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Only one active manager per club.
                entity.HasIndex(cm => cm.ClubId)
                      .IsUnique()
                      .HasFilter("[IsActive] = 1");

                // One active club per manager.
                entity.HasIndex(cm => cm.UserId)
                      .IsUnique()
                      .HasFilter("[IsActive] = 1");
            });

            modelBuilder.Entity<ClubManagerApplicationSport>(entity =>
            {
                entity.ToTable("SportSphere_ClubManagerApplicationSports");

                // Composite primary key
                entity.HasKey(x => new
                {
                    x.ClubManagerApplicationId,
                    x.SportId
                });

                // Relationship with ClubManagerApplication
                entity.HasOne(x => x.ClubManagerApplication)
                    .WithMany(a => a.ProposedSports)
                    .HasForeignKey(x => x.ClubManagerApplicationId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Relationship with Sport
                entity.HasOne(x => x.Sport)
                    .WithMany()
                    .HasForeignKey(x => x.SportId)
                    .OnDelete(DeleteBehavior.Restrict);
            });


            // Tournament Team Application configuration
            modelBuilder.Entity<TournamentTeamApplication>(entity =>
            {
                entity.ToTable("SportSphere_TournamentTeamApplications");

                entity.HasKey(a => a.Id);

                // Tournament relationship
                entity.HasOne(a => a.Tournament)
                      .WithMany()
                      .HasForeignKey(a => a.TournamentId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Team relationship
                entity.HasOne(a => a.Team)
                      .WithMany()
                      .HasForeignKey(a => a.TeamId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Applicant relationship
                entity.HasOne(a => a.AppliedByUser)
                      .WithMany()
                      .HasForeignKey(a => a.AppliedByUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Admin reviewer relationship
                entity.HasOne(a => a.ReviewedByUser)
                      .WithMany()
                      .HasForeignKey(a => a.ReviewedByUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Prevent duplicate pending applications for the same team in the same tournament.
                entity.HasIndex(a => new { a.TournamentId, a.TeamId })
                      .IsUnique()
                      .HasFilter("[Status] = 'Pending'");

                //Club relationship
                entity.HasOne<Club>()
                .WithMany()
                .HasForeignKey(a => a.ClubId)
                .OnDelete(DeleteBehavior.Restrict);

                // Only one pending application per club per tournamanet
                entity.HasIndex(a => new { a.TournamentId, a.ClubId })
                .IsUnique()
                .HasFilter("[Status] = 'Pending'");
            });

            // Match configuration
            modelBuilder.Entity<Match>(entity =>
            {
                entity.ToTable("SportSphere_Matches");

                entity.HasKey(m => m.Id);

                // Tournament relationship
                entity.HasOne(m => m.Tournament)
                      .WithMany()
                      .HasForeignKey(m => m.TournamentId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Team A relationship
                entity.HasOne(m => m.TeamA)
                      .WithMany()
                      .HasForeignKey(m => m.TeamAId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Team B relationship
                entity.HasOne(m => m.TeamB)
                      .WithMany()
                      .HasForeignKey(m => m.TeamBId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(m => m.Status)
                      .HasConversion<int>()
                      .HasDefaultValue(MatchStatus.Scheduled);

                // A team cannot play against itself.
                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_SportSphere_Matches_DifferentTeams",
                        "[TeamAId] <> [TeamBId]"
                    );

                    // Match must end after it starts.
                    t.HasCheckConstraint(
                        "CK_SportSphere_Matches_ValidSchedule",
                        "[EndDateTime] > [StartDateTime]"
                    );
                });


            });

            modelBuilder.Entity<MatchOfficialAssignment>(entity =>
            {
                entity.ToTable("SportSphere_MatchOfficialAssignments");

                entity.HasKey(a => a.Id);

                // Relationship with Match
                entity.HasOne(a => a.Match)
                    .WithMany()
                    .HasForeignKey(a => a.MatchId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Relationship with the assigned MatchOfficial account
                entity.HasOne(a => a.OfficialUser)
                    .WithMany()
                    .HasForeignKey(a => a.OfficialUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Relationship with the Admin who assigned the match
                entity.HasOne(a => a.AssignedByUser)
                    .WithMany()
                    .HasForeignKey(a => a.AssignedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Only one active official per match
                entity.HasIndex(a => a.MatchId)
                    .IsUnique()
                    .HasFilter("[DeactivatedOnUtc] IS NULL");

                // An official can have multiple active match assignments
                entity.HasIndex(a => a.OfficialUserId)
                    .HasFilter("[DeactivatedOnUtc] IS NULL");
            });

            //Notifications
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.ToTable("SportSphere_Notifications");

                entity.HasKey(n => n.Id);

                // Each notification belongs to one recipient.
                entity.HasOne(n => n.RecipientUser)
                    .WithMany()
                    .HasForeignKey(n => n.RecipientUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // A notification may optionally refer to an application.
                entity.HasOne(n => n.RelatedApplication)
                    .WithMany()
                    .HasForeignKey(n => n.RelatedApplicationId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Helps retrieve a user's unread notifications efficiently.
                entity.HasIndex(n => new
                {
                    n.RecipientUserId,
                    n.IsRead,
                    n.CreatedOnUtc
                });
            });

            modelBuilder.Entity<MatchScore>(entity =>
            {
                entity.ToTable("SportSphere_MatchScores");
                entity.HasKey(ms => ms.Id);

                entity.HasIndex(ms => ms.MatchId).IsUnique();

                entity.HasOne(ms => ms.Match)
                .WithOne(m => m.MatchScore)
                .HasForeignKey<MatchScore>(ms => ms.MatchId)
                .OnDelete(DeleteBehavior.Restrict);

                entity.Property(ms => ms.ResultType)
                .HasConversion<int>()
                .HasDefaultValue(MatchResultType.Pending);
            });

            modelBuilder.Entity<MatchEvent>(entity =>
            {
                entity.ToTable("SportSphere_MatchEvents");

                entity.HasKey(e => e.Id);

                //A Match can have multiple events
                entity.HasOne(e => e.Match)
                .WithMany()
                .HasForeignKey(e => e.MatchId)
                .OnDelete(DeleteBehavior.Restrict);

                // A correction refernces on earlier event
                entity.HasOne(e => e.CorrectsEvent)
        .WithMany()
        .HasForeignKey(e => e.CorrectsEventId)
        .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.EventType)
                    .HasConversion<int>();

                // SQL Server rowversion for concurrency.
                if (Database.IsSqlite())
                {
                    entity.Property(e => e.RowVersion)
                         .IsConcurrencyToken()
                         .ValueGeneratedNever();
                
            }
                else
                {
                    entity.Property(e => e.RowVersion)
                        .IsRowVersion();
                }

            });

            modelBuilder.Entity<FootballEventDetail>(entity =>
            {
                entity.ToTable("SportSphere_FootballEventDetails");

                entity.HasKey(e => e.MatchEventId);

                // One football detail record belongs to one match event.
                entity.HasOne(e => e.MatchEvent)
                    .WithOne()
                    .HasForeignKey<FootballEventDetail>(
                        e => e.MatchEventId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Team associated with the event.
                entity.HasOne(e => e.Team)
                    .WithMany()
                    .HasForeignKey(e => e.TeamId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Team awarded the goal in an own-goal situation.
                entity.HasOne(e => e.BeneficiaryTeam)
                    .WithMany()
                    .HasForeignKey(e => e.BeneficiaryTeamId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Player who performed the event.
                entity.HasOne(e => e.Player)
                    .WithMany()
                    .HasForeignKey(e => e.PlayerId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Player leaving during substitution.
                entity.HasOne(e => e.OutgoingPlayer)
                    .WithMany()
                    .HasForeignKey(e => e.OutgoingPlayerId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Player entering during substitution.
                entity.HasOne(e => e.IncomingPlayer)
                    .WithMany()
                    .HasForeignKey(e => e.IncomingPlayerId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Player credited with the assist.
                entity.HasOne(e => e.AssistPlayer)
                    .WithMany()
                    .HasForeignKey(e => e.AssistPlayerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.Period)
                    .HasConversion<int>();
            });


            modelBuilder.Entity<MatchPlayerParticipation>(entity =>
            {
                entity.ToTable("SportSphere_MatchPlayerParticipations");

                entity.HasKey(p => p.Id);

                // One match can have multiple participating players.
                entity.HasOne(p => p.Match)
                    .WithMany()
                    .HasForeignKey(p => p.MatchId)
                    .OnDelete(DeleteBehavior.Restrict);

                // One team can have multiple match participants.
                entity.HasOne(p => p.Team)
                    .WithMany()
                    .HasForeignKey(p => p.TeamId)
                    .OnDelete(DeleteBehavior.Restrict);

                // One player can participate in multiple matches.
                entity.HasOne(p => p.Player)
                    .WithMany()
                    .HasForeignKey(p => p.PlayerId)
                    .OnDelete(DeleteBehavior.Restrict);

                // A player can only have one participation record per match.
                entity.HasIndex(p => new { p.MatchId, p.PlayerId })
                    .IsUnique();
            });

        }


    }
}
