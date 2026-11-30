using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

// Read-only queries for the public viewer pages.
//
// Nothing in this class changes data, and it never reads e-mail
// addresses or password hashes, so they can't leak onto a public page.
public class ViewerRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ViewerRepository(NpgsqlDataSource dataSource)
        => _dataSource = dataSource;

    // =====================================
    // SITE NUMBERS (viewer home page)
    // =====================================

    public async Task<SiteStats> GetStatsAsync()
    {
        const string sql = @"
            SELECT
                (SELECT COUNT(*) FROM portfolio.app_user),
                (SELECT COUNT(*) FROM portfolio.course),
                (SELECT COUNT(*) FROM portfolio.project)";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        await using var r =
            await cmd.ExecuteReaderAsync();

        await r.ReadAsync();

        return new SiteStats
        {
            Members = (int)r.GetInt64(0),
            Courses = (int)r.GetInt64(1),
            Projects = (int)r.GetInt64(2)
        };
    }

    // =====================================
    // PUBLIC PROFILES
    // =====================================

    // Only public information, plus how much each user has added
    private const string ProfileSql = @"
        SELECT
            u.user_id,
            u.username,
            u.full_name,
            u.bio,
            u.profile_image_url,
            u.created_at,
            (SELECT COUNT(*) FROM portfolio.course  c WHERE c.user_id = u.user_id),
            (SELECT COUNT(*) FROM portfolio.project p WHERE p.user_id = u.user_id)
        FROM portfolio.app_user u";

    private static PublicProfile ReadProfile(NpgsqlDataReader r) => new()
    {
        UserId = r.GetInt64(0),
        Username = r.GetString(1),
        FullName = r.GetString(2),
        Bio = r.IsDBNull(3) ? null : r.GetString(3),
        ProfileImageUrl = r.IsDBNull(4) ? null : r.GetString(4),
        CreatedAt = r.GetDateTime(5),
        CourseCount = (int)r.GetInt64(6),
        ProjectCount = (int)r.GetInt64(7)
    };

    private async Task<List<PublicProfile>> QueryProfilesAsync(
        string orderBy,
        int? limit = null)
    {
        // orderBy is always one of the fixed strings below, never user input
        var sql = ProfileSql
                  + " ORDER BY " + orderBy
                  + (limit.HasValue ? " LIMIT @limit" : "");

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        if (limit.HasValue)
            cmd.Parameters.AddWithValue("limit", limit.Value);

        await using var r =
            await cmd.ExecuteReaderAsync();

        var rows = new List<PublicProfile>();

        while (await r.ReadAsync())
        {
            rows.Add(ReadProfile(r));
        }

        return rows;
    }

    // EVERY USER (A-Z by name)
    public Task<List<PublicProfile>> GetProfilesAsync()
        => QueryProfilesAsync("LOWER(u.full_name), u.user_id");

    // THE NEWEST MEMBERS
    public Task<List<PublicProfile>> GetLatestProfilesAsync(int count)
        => QueryProfilesAsync("u.created_at DESC, u.user_id DESC", count);

    // ONE USER
    public async Task<PublicProfile?> GetProfileAsync(long id)
    {
        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd = new NpgsqlCommand(
            ProfileSql + " WHERE u.user_id = @id", conn);

        cmd.Parameters.AddWithValue("id", id);

        await using var r =
            await cmd.ExecuteReaderAsync();

        return await r.ReadAsync()
            ? ReadProfile(r)
            : null;
    }
}
