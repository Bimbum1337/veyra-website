using Dapper;
using Microsoft.Extensions.Logging;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Infrastructure.Repositories;

/// <summary>
/// Queries Vanguard_Events vw_PVP_* views gracefully — returns empty snapshots cleanly if views/tables are empty or absent.
/// </summary>
public sealed class TournamentRepository : ITournamentRepository
{
    private readonly ISqlConnectionFactory _db;
    private readonly ILogger<TournamentRepository> _logger;

    public TournamentRepository(ISqlConnectionFactory db, ILogger<TournamentRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<TournamentSnapshot> GetActiveSnapshotAsync(CancellationToken ct = default)
    {
        try
        {
            const string sql = """
                SELECT TOP 1 TournamentID, MatchSize, StatusLabel, IntBracketSize, StrBracketSize,
                             CurrentRoundINT, CurrentRoundSTR, StartedAt, CreatedAt, ActivePlayers, RunningMatches
                FROM vw_PVP_ActiveTournament WITH (NOLOCK)
                ORDER BY CreatedAt DESC;

                SELECT TOP 50 CharID, CharName, TotalMatches, TotalKills, TotalDeaths, MatchWins, BestPlacement
                FROM vw_PVP_Leaderboard WITH (NOLOCK)
                ORDER BY MatchWins DESC, TotalKills DESC;

                SELECT TOP 20 TournamentID, MatchSize, Status, IntBracketSize, StrBracketSize,
                              StartedAt, EndedAt, DurationMinutes, TotalMatches, TotalPlayers, IntChampion, StrChampion
                FROM vw_PVP_TournamentHistory WITH (NOLOCK)
                ORDER BY TournamentID DESC;
                """;

            using var conn = _db.CreateEventsConnection();
            using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, cancellationToken: ct));
            var active = await multi.ReadFirstOrDefaultAsync<TournamentSummary>();
            var leaderboard = (await multi.ReadAsync<TournamentLeaderboardRow>()).ToList();
            var history = (await multi.ReadAsync<TournamentHistoryRow>()).ToList();

            IReadOnlyList<TournamentBracketMatch> bracket = [];
            if (active is not null)
            {
                bracket = (await conn.QueryAsync<TournamentBracketMatch>(new CommandDefinition("""
                    SELECT MatchID AS MatchId, TournamentID AS TournamentId, BracketClass, Round, MatchPosition,
                           IsBye, TeamALeader, TeamBLeader, WinnerLeader, MatchStatus, DrawAttempt, StartedAt, EndedAt
                    FROM vw_PVP_Bracket WITH (NOLOCK)
                    WHERE TournamentID = @TournamentId
                    ORDER BY BracketClass, Round, MatchPosition
                    """, new { TournamentId = active.TournamentId }, cancellationToken: ct))).ToList();
            }

            return new TournamentSnapshot(active, bracket, leaderboard, history);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "vw_PVP_* snapshot unavailable; returning empty snapshot.");
            return new TournamentSnapshot(null, [], [], []);
        }
    }

    public async Task<TournamentSnapshot> GetTournamentDetailAsync(int tournamentId, CancellationToken ct = default)
    {
        try
        {
            const string sql = """
                SELECT TOP 1 TournamentID, MatchSize, Status AS StatusLabel, IntBracketSize, StrBracketSize,
                             0 AS CurrentRoundInt, 0 AS CurrentRoundStr, 0 AS ActivePlayers, 0 AS RunningMatches,
                             StartedAt, StartedAt AS CreatedAt
                FROM vw_PVP_TournamentHistory WITH (NOLOCK)
                WHERE TournamentID = @TournamentId;

                SELECT MatchID AS MatchId, TournamentID AS TournamentId, BracketClass, Round, MatchPosition,
                       IsBye, TeamALeader, TeamBLeader, WinnerLeader, MatchStatus, DrawAttempt, StartedAt, EndedAt
                FROM vw_PVP_Bracket WITH (NOLOCK)
                WHERE TournamentID = @TournamentId
                ORDER BY BracketClass, Round, MatchPosition;
                """;

            using var conn = _db.CreateEventsConnection();
            using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, new { TournamentId = tournamentId }, cancellationToken: ct));
            var summary = await multi.ReadFirstOrDefaultAsync<TournamentSummary>();
            var bracket = (await multi.ReadAsync<TournamentBracketMatch>()).ToList();

            return new TournamentSnapshot(summary, bracket, [], []);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "vw_PVP_Bracket detail unavailable for tournament {TournamentId}.", tournamentId);
            return new TournamentSnapshot(null, [], [], []);
        }
    }

    public async Task<IReadOnlyList<TournamentLeaderboardRow>> GetLeaderboardAsync(int limit = 50, CancellationToken ct = default)
    {
        try
        {
            const string sql = """
                SELECT TOP (@Limit) CharID AS CharId, CharName, TotalMatches, TotalKills, TotalDeaths, MatchWins, BestPlacement
                FROM vw_PVP_Leaderboard WITH (NOLOCK)
                ORDER BY MatchWins DESC, TotalKills DESC
                """;
            using var conn = _db.CreateEventsConnection();
            return (await conn.QueryAsync<TournamentLeaderboardRow>(
                new CommandDefinition(sql, new { Limit = Math.Clamp(limit, 1, 200) }, cancellationToken: ct))).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "vw_PVP_Leaderboard unavailable.");
            return [];
        }
    }

    public async Task<IReadOnlyList<TournamentHistoryRow>> GetHistoryAsync(int limit = 30, CancellationToken ct = default)
    {
        try
        {
            const string sql = """
                SELECT TOP (@Limit) TournamentID AS TournamentId, MatchSize, Status, IntBracketSize, StrBracketSize,
                                    StartedAt, EndedAt, DurationMinutes, TotalMatches, TotalPlayers, IntChampion, StrChampion
                FROM vw_PVP_TournamentHistory WITH (NOLOCK)
                ORDER BY TournamentID DESC
                """;
            using var conn = _db.CreateEventsConnection();
            return (await conn.QueryAsync<TournamentHistoryRow>(
                new CommandDefinition(sql, new { Limit = Math.Clamp(limit, 1, 100) }, cancellationToken: ct))).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "vw_PVP_TournamentHistory unavailable.");
            return [];
        }
    }
}
