using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

public class CourseRepository
{
    private readonly NpgsqlDataSource _dataSource;
    public CourseRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    // A course, the user who added it, and how many projects use it
    private const string SelectSql = @"
        SELECT c.course_id, c.code, c.name, c.semester, c.academic_year, c.description,
               c.user_id, u.full_name, u.username,
               (SELECT COUNT(*) FROM portfolio.project p WHERE p.course_id = c.course_id)
        FROM portfolio.course c
        LEFT JOIN portfolio.app_user u ON u.user_id = c.user_id";

    private static Course Read(NpgsqlDataReader r) => new()
    {
        CourseId = r.GetInt64(0),
        Code = r.GetString(1),
        Name = r.GetString(2),
        Semester = r.IsDBNull(3) ? null : r.GetString(3),
        AcademicYear = r.IsDBNull(4) ? null : r.GetString(4),
        Description = r.IsDBNull(5) ? null : r.GetString(5),
        UserId = r.IsDBNull(6) ? null : r.GetInt64(6),
        OwnerName = r.IsDBNull(7) ? null : r.GetString(7),
        OwnerUsername = r.IsDBNull(8) ? null : r.GetString(8),
        ProjectCount = (int)r.GetInt64(9)
    };

    private async Task<List<Course>> QueryAsync(long? userId, string orderBy, int? limit = null)
    {
        // orderBy is always one of the fixed strings below, never user input
        var sql = SelectSql
                  + (userId.HasValue ? " WHERE c.user_id = @uid" : "")
                  + " ORDER BY " + orderBy
                  + (limit.HasValue ? " LIMIT @limit" : "");

        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);

        if (userId.HasValue) cmd.Parameters.AddWithValue("uid", userId.Value);
        if (limit.HasValue) cmd.Parameters.AddWithValue("limit", limit.Value);

        await using var r = await cmd.ExecuteReaderAsync();
        var rows = new List<Course>();
        while (await r.ReadAsync()) rows.Add(Read(r));
        return rows;
    }

    // Every course, or only the courses a user added. Sorted by code.
    public Task<List<Course>> GetAllAsync(long? userId = null)
        => QueryAsync(userId, "c.code, u.full_name, c.course_id");

    // The newest courses (used on the viewer home page)
    public Task<List<Course>> GetLatestAsync(int count)
        => QueryAsync(null, "c.course_id DESC", count);

    public async Task<Course?> GetByIdAsync(long id)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(SelectSql + " WHERE c.course_id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Read(r) : null;
    }

    // The course always belongs to ownerId (the signed-in user)
    public async Task AddAsync(Course c, long ownerId)
    {
        const string sql = @"
            INSERT INTO portfolio.course(user_id, code, name, semester, academic_year, description)
            VALUES(@uid, @code, @name, @sem, @ay, @desc)";

        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        AddParameters(cmd, c);
        cmd.Parameters.AddWithValue("uid", ownerId);
        await cmd.ExecuteNonQueryAsync();
    }

    // Only the user who added the course can change it.
    // Returns false when the course does not exist or belongs to somebody else.
    public async Task<bool> UpdateAsync(Course c, long ownerId)
    {
        const string sql = @"
            UPDATE portfolio.course
            SET code = @code, name = @name, semester = @sem, academic_year = @ay, description = @desc
            WHERE course_id = @id AND user_id = @uid";

        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        AddParameters(cmd, c);
        cmd.Parameters.AddWithValue("id", c.CourseId);
        cmd.Parameters.AddWithValue("uid", ownerId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // Only the user who added the course can delete it.
    // Returns false when the course does not exist or belongs to somebody else.
    public async Task<bool> DeleteAsync(long id, long ownerId)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            "DELETE FROM portfolio.course WHERE course_id = @id AND user_id = @uid", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("uid", ownerId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static void AddParameters(NpgsqlCommand cmd, Course c)
    {
        cmd.Parameters.AddWithValue("code", c.Code.Trim());
        cmd.Parameters.AddWithValue("name", c.Name.Trim());
        cmd.Parameters.AddWithValue("sem", (object?)c.Semester ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ay", (object?)c.AcademicYear ?? DBNull.Value);
        cmd.Parameters.AddWithValue("desc", (object?)c.Description ?? DBNull.Value);
    }
}
