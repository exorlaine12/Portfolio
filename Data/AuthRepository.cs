
using Npgsql;
using portfolio.Models;
using NpgsqlTypes;
namespace portfolio.Data;

public class AuthRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public AuthRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<AppUser?> GetByLoginAsync(string login)
    {
        const string sql = @"
            SELECT user_id, username, password_hash,
                   full_name, email, bio,
                   profile_image_url, created_at
            FROM portfolio.app_user
            WHERE LOWER(username) = LOWER(@login)
               OR LOWER(email) = LOWER(@login)
            LIMIT 1";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("login", login.Trim());

        await using var reader =
            await cmd.ExecuteReaderAsync();

        return await reader.ReadAsync()
            ? ReadUser(reader)
            : null;
    }

    public async Task<AppUser?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT user_id, username, password_hash,
                   full_name, email, bio,
                   profile_image_url, created_at
            FROM portfolio.app_user
            WHERE user_id = @id";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("id", id);

        await using var reader =
            await cmd.ExecuteReaderAsync();

        return await reader.ReadAsync()
            ? ReadUser(reader)
            : null;
    }

    public async Task<bool> UsernameExistsAsync(string username)
    {
        const string sql = @"
            SELECT EXISTS(
                SELECT 1
                FROM portfolio.app_user
                WHERE LOWER(username) = LOWER(@username)
            )";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue(
            "username", username.Trim());

        return (bool)(await cmd.ExecuteScalarAsync() ?? false);
    }


    public async Task<bool> EmailExistsAsync(
        string email,
        long? excludeUserId = null)
    {
        const string sql = @"
        SELECT EXISTS (
            SELECT 1
            FROM portfolio.app_user
            WHERE LOWER(email) = LOWER(@email)
            AND (@id IS NULL OR user_id <> @id)
        );
    ";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("email", email.Trim());

        // Explicitly specify the parameter type.
        var idParameter = cmd.Parameters.Add(
            "id",
            NpgsqlDbType.Bigint
        );

        idParameter.Value =
            (object?)excludeUserId ?? DBNull.Value;

        return (bool)(await cmd.ExecuteScalarAsync() ?? false);
    }


    public async Task<long> CreateAsync(AppUser user)
    {
        const string sql = @"
    INSERT INTO portfolio.app_user
        (username, password_hash, full_name, email)
    VALUES
        (@username, @password, @fullname, @email)
    RETURNING user_id";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue(
            "username", user.Username.Trim());

        cmd.Parameters.AddWithValue(
            "password", user.PasswordHash);

        cmd.Parameters.AddWithValue(
            "fullname", user.FullName.Trim());

        cmd.Parameters.AddWithValue(
            "email", user.Email!.Trim());

        return Convert.ToInt64(
            await cmd.ExecuteScalarAsync());
    }

    public async Task UpdateProfileAsync(AppUser user)
    {
        const string sql = @"
            UPDATE portfolio.app_user
            SET full_name = @fullname,
                email = @email,
                bio = @bio,
                profile_image_url = @image
            WHERE user_id = @id";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue(
            "fullname", user.FullName.Trim());

        cmd.Parameters.AddWithValue(
            "email", user.Email!.Trim());

        cmd.Parameters.AddWithValue(
            "bio", (object?)user.Bio ?? DBNull.Value);

        cmd.Parameters.AddWithValue(
            "image",
            (object?)user.ProfileImageUrl ?? DBNull.Value);

        cmd.Parameters.AddWithValue("id", user.UserId);

        await cmd.ExecuteNonQueryAsync();
    }

    private static AppUser ReadUser(NpgsqlDataReader reader)
    {
        return new AppUser
        {
            UserId = reader.GetInt64(0),
            Username = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            FullName = reader.GetString(3),

            Email = reader.IsDBNull(4)
                ? null
                : reader.GetString(4),

            Bio = reader.IsDBNull(5)
                ? null
                : reader.GetString(5),

            ProfileImageUrl = reader.IsDBNull(6)
                ? null
                : reader.GetString(6),

            CreatedAt = reader.GetDateTime(7)
        };
    }
}
