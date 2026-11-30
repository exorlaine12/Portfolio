
using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectRepository(NpgsqlDataSource dataSource)
        => _dataSource = dataSource;

    // READ PROJECT
    private static Project ReadProject(NpgsqlDataReader r) => new()
    {
        ProjectId = r.GetInt64(0),
        CourseId = r.GetInt64(1),
        Title = r.GetString(2),
        Description = r.IsDBNull(3) ? null : r.GetString(3),
        CompletedDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
        VideoUrl = r.IsDBNull(5) ? null : r.GetString(5),
        CourseCode = r.GetString(6),
        CourseName = r.GetString(7),
        UserId = r.IsDBNull(8) ? null : r.GetInt64(8),
        OwnerName = r.IsDBNull(9) ? null : r.GetString(9),
        OwnerUsername = r.IsDBNull(10) ? null : r.GetString(10)
    };

    // READ IMAGE
    private static Image ReadImage(NpgsqlDataReader r) => new()
    {
        ImageId = r.GetInt64(0),
        ProjectId = r.GetInt64(1),
        PublicUrl = r.GetString(2),
        Caption = r.IsDBNull(3) ? null : r.GetString(3)
    };

    // PROJECT SQL QUERY
    // (the course, and the user who added the project)
    private const string SelectSql = @"
        SELECT
            p.project_id,
            p.course_id,
            p.title,
            p.description,
            p.completed_date,
            p.video_url,
            c.code,
            c.name,
            p.user_id,
            u.full_name,
            u.username
        FROM portfolio.project p
        JOIN portfolio.course c
            ON c.course_id = p.course_id
        LEFT JOIN portfolio.app_user u
            ON u.user_id = p.user_id";

    // GET PROJECTS (optionally only one user's, or only one course's)
    private async Task<List<Project>> QueryAsync(
        long? userId,
        long? courseId,
        string orderBy,
        int? limit = null)
    {
        var where = new List<string>();
        if (userId.HasValue) where.Add("p.user_id = @uid");
        if (courseId.HasValue) where.Add("p.course_id = @cid");

        // orderBy is always one of the fixed strings below, never user input
        var sql = SelectSql
                  + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "")
                  + " ORDER BY " + orderBy
                  + (limit.HasValue ? " LIMIT @limit" : "");

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        var items = new List<Project>();

        await using (var cmd = new NpgsqlCommand(sql, conn))
        {
            if (userId.HasValue)
                cmd.Parameters.AddWithValue("uid", userId.Value);

            if (courseId.HasValue)
                cmd.Parameters.AddWithValue("cid", courseId.Value);

            if (limit.HasValue)
                cmd.Parameters.AddWithValue("limit", limit.Value);

            await using var r = await cmd.ExecuteReaderAsync();

            while (await r.ReadAsync())
            {
                items.Add(ReadProject(r));
            }
        }

        await LoadImagesAndLinksAsync(conn, items);

        return items;
    }

    // GET ALL PROJECTS WITH IMAGES
    // Sorted by course code and title, or newest first.
    public Task<List<Project>> GetAllAsync(
        long? userId = null,
        long? courseId = null,
        bool newestFirst = false)
        => QueryAsync(
            userId,
            courseId,
            newestFirst
                ? "p.project_id DESC"
                : "c.code, p.title, p.project_id");

    // GET THE NEWEST PROJECTS (viewer home page)
    public Task<List<Project>> GetLatestAsync(int count)
        => QueryAsync(null, null, "p.project_id DESC", count);

    // GET PROJECT BY ID
    public async Task<Project?> GetByIdAsync(long id)
    {
        await using var conn =
            await _dataSource.OpenConnectionAsync();

        Project? project;

        await using (var cmd = new NpgsqlCommand(
            SelectSql + " WHERE p.project_id = @id", conn))
        {
            cmd.Parameters.AddWithValue("id", id);

            await using var r = await cmd.ExecuteReaderAsync();

            project = await r.ReadAsync()
                ? ReadProject(r)
                : null;
        }

        if (project is not null)
        {
            await LoadImagesAndLinksAsync(
                conn,
                new List<Project> { project });
        }

        return project;
    }

    // Loads the photos and the links of all the given projects
    // with two queries (instead of two queries per project).
    private static async Task LoadImagesAndLinksAsync(
        NpgsqlConnection conn,
        List<Project> items)
    {
        if (items.Count == 0)
            return;

        var byId = items.ToDictionary(p => p.ProjectId);
        var ids = byId.Keys.ToArray();

        // PROJECT IMAGES
        await using (var cmd = new NpgsqlCommand(@"
            SELECT
                image_id,
                project_id,
                public_url,
                caption
            FROM portfolio.image
            WHERE project_id = ANY(@ids)
            ORDER BY image_id", conn))
        {
            cmd.Parameters.AddWithValue("ids", ids);

            await using var r = await cmd.ExecuteReaderAsync();

            while (await r.ReadAsync())
            {
                var image = ReadImage(r);

                if (byId.TryGetValue(image.ProjectId, out var owner))
                    owner.Images.Add(image);
            }
        }

        // PROJECT LINKS
        await using (var cmd = new NpgsqlCommand(@"
            SELECT link_id, project_id, url, label
            FROM portfolio.project_link
            WHERE project_id = ANY(@ids)
            ORDER BY link_id", conn))
        {
            cmd.Parameters.AddWithValue("ids", ids);

            await using var r = await cmd.ExecuteReaderAsync();

            while (await r.ReadAsync())
            {
                var link = new ProjectLink
                {
                    LinkId = r.GetInt64(0),
                    ProjectId = r.GetInt64(1),
                    Url = r.GetString(2),
                    Label = r.IsDBNull(3) ? null : r.GetString(3)
                };

                if (byId.TryGetValue(link.ProjectId, out var owner))
                    owner.Links.Add(link);
            }
        }

        // PROJECT DOCUMENTS (PDF, DOC, DOCX)
        await using (var cmd = new NpgsqlCommand(@"
            SELECT document_id, project_id, file_name, public_url, file_type, file_size
            FROM portfolio.project_document
            WHERE project_id = ANY(@ids)
            ORDER BY document_id", conn))
        {
            cmd.Parameters.AddWithValue("ids", ids);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var document = new ProjectDocument
                {
                    DocumentId = r.GetInt64(0),
                    ProjectId = r.GetInt64(1),
                    FileName = r.GetString(2),
                    PublicUrl = r.GetString(3),
                    FileType = r.GetString(4),
                    FileSize = r.GetInt64(5)
                };
                if (byId.TryGetValue(document.ProjectId, out var owner))
                    owner.Documents.Add(document);
            }
        }
    }

    // ADD NEW PROJECT (it belongs to ownerId, the signed-in user)
    public async Task<long> AddAsync(
        Project p,
        long ownerId,
        List<string> newImageUrls,
        List<string> linkUrls)
    {
        await SaveAsync(p, ownerId, newImageUrls, new List<long>(), linkUrls, false);
        return p.ProjectId;
    }

    // UPDATE EXISTING PROJECT (only its owner can do it)
    // Returns the URLs of images that were removed (so their files can be deleted)
    public Task<List<string>> UpdateAsync(
        Project p,
        long ownerId,
        List<string> newImageUrls,
        List<long> removeImageIds,
        List<string> linkUrls)
        => SaveAsync(p, ownerId, newImageUrls, removeImageIds, linkUrls, true);

    private static bool IsValidImageUrl(string x)
    {
        // Files uploaded through the site
        if (x.StartsWith("/uploads/", StringComparison.Ordinal) &&
            x.Length > "/uploads/".Length &&
            !x.Contains("..") && !x.Contains('\\'))
        {
            return true;
        }

        return Uri.TryCreate(x, UriKind.Absolute, out var u) &&
               (u.Scheme == Uri.UriSchemeHttp ||
                u.Scheme == Uri.UriSchemeHttps);
    }

    // SAVE PROJECT, IMAGES AND LINKS
    private async Task<List<string>> SaveAsync(
        Project p,
        long ownerId,
        List<string> newImageUrls,
        List<long> removeImageIds,
        List<string> linkUrls,
        bool update)
    {
        var cleanUrls = newImageUrls
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .ToList();

        // Validate image URLs
        if (cleanUrls.Any(x => !IsValidImageUrl(x)))
        {
            throw new ArgumentException(
                "Every image URL must start with http:// or https://.");
        }

        // Prevent duplicate image URLs
        if (cleanUrls.Distinct(
            StringComparer.OrdinalIgnoreCase).Count()
            != cleanUrls.Count)
        {
            throw new ArgumentException(
                "Duplicate image URLs are not allowed.");
        }

        var removedUrls = new List<string>();

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var tx =
            await conn.BeginTransactionAsync();

        try
        {
            // A project can only be filed under one of the user's own courses
            await using (var own = new NpgsqlCommand(@"
                SELECT 1
                FROM portfolio.course
                WHERE course_id = @cid
                  AND user_id = @uid", conn, tx))
            {
                own.Parameters.AddWithValue("cid", p.CourseId);
                own.Parameters.AddWithValue("uid", ownerId);

                if (await own.ExecuteScalarAsync() is null)
                {
                    throw new ArgumentException(
                        "Please choose one of your own courses.");
                }
            }

            long id = p.ProjectId;

            string sql = update
                ? @"
                    UPDATE portfolio.project
                    SET
                        course_id = @cid,
                        title = @title,
                        description = @desc,
                        completed_date = @completed,
                        video_url = @video
                    WHERE project_id = @id
                      AND user_id = @uid"
                : @"
                    INSERT INTO portfolio.project
                    (
                        user_id,
                        course_id,
                        title,
                        description,
                        completed_date,
                        video_url
                    )
                    VALUES
                    (
                        @uid,
                        @cid,
                        @title,
                        @desc,
                        @completed,
                        @video
                    )
                    RETURNING project_id";

            await using (var cmd =
                new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue(
                    "uid", ownerId);

                cmd.Parameters.AddWithValue(
                    "cid", p.CourseId);

                cmd.Parameters.AddWithValue(
                    "title", p.Title.Trim());

                cmd.Parameters.AddWithValue(
                    "desc",
                    (object?)p.Description ?? DBNull.Value);

                cmd.Parameters.AddWithValue(
                    "completed",
                    (object?)p.CompletedDate ?? DBNull.Value);

                cmd.Parameters.AddWithValue(
                    "video",
                    (object?)p.VideoUrl ?? DBNull.Value);

                if (update)
                {
                    cmd.Parameters.AddWithValue(
                        "id", p.ProjectId);

                    if (await cmd.ExecuteNonQueryAsync() == 0)
                    {
                        throw new InvalidOperationException(
                            "Project not found.");
                    }
                }
                else
                {
                    id = Convert.ToInt64(
                        await cmd.ExecuteScalarAsync());
                    p.ProjectId = id;
                }
            }

            // Remove only the images the user ticked "Remove" on
            if (update && removeImageIds.Count > 0)
            {
                await using var delete =
                    new NpgsqlCommand(@"
                        DELETE FROM portfolio.image
                        WHERE project_id = @id
                          AND image_id = ANY(@ids)
                        RETURNING public_url", conn, tx);

                delete.Parameters.AddWithValue("id", id);
                delete.Parameters.AddWithValue("ids", removeImageIds.ToArray());

                await using var rd = await delete.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    removedUrls.Add(rd.GetString(0));
                }
            }

            // Insert new project images
            foreach (var url in cleanUrls)
            {
                await using var image =
                    new NpgsqlCommand(@"
                        INSERT INTO portfolio.image
                        (project_id, public_url)
                        VALUES (@id, @url)", conn, tx);

                image.Parameters.AddWithValue("id", id);
                image.Parameters.AddWithValue("url", url);

                await image.ExecuteNonQueryAsync();
            }

            // Replace the project's links with the submitted list
            if (update)
            {
                await using var clear =
                    new NpgsqlCommand(@"
                        DELETE FROM portfolio.project_link
                        WHERE project_id = @id", conn, tx);

                clear.Parameters.AddWithValue("id", id);
                await clear.ExecuteNonQueryAsync();
            }

            foreach (var url in linkUrls)
            {
                await using var link =
                    new NpgsqlCommand(@"
                        INSERT INTO portfolio.project_link
                        (project_id, url, label)
                        VALUES (@id, @url, @label)", conn, tx);

                link.Parameters.AddWithValue("id", id);
                link.Parameters.AddWithValue("url", url);
                link.Parameters.AddWithValue(
                    "label", LinkHelper.Platform(url));

                await link.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            await tx.RollbackAsync();
            throw new ArgumentException(
                "One of those images is already used by a project.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }

        return removedUrls;
    }

    // Add and remove document records only when the signed-in user owns the project.
    public async Task<List<string>> SaveDocumentsAsync(
        long projectId, long ownerId,
        List<ProjectDocument> newDocuments,
        List<long>? removeDocumentIds = null)
    {
        var removedUrls = new List<string>();
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await using (var own = new NpgsqlCommand(@"
                SELECT 1 FROM portfolio.project
                WHERE project_id = @pid AND user_id = @uid", conn, tx))
            {
                own.Parameters.AddWithValue("pid", projectId);
                own.Parameters.AddWithValue("uid", ownerId);
                if (await own.ExecuteScalarAsync() is null)
                    throw new InvalidOperationException("Project not found or you do not own it.");
            }

            if (removeDocumentIds is { Count: > 0 })
            {
                await using var delete = new NpgsqlCommand(@"
                    DELETE FROM portfolio.project_document
                    WHERE project_id = @pid AND document_id = ANY(@ids)
                    RETURNING public_url", conn, tx);
                delete.Parameters.AddWithValue("pid", projectId);
                delete.Parameters.AddWithValue("ids", removeDocumentIds.ToArray());
                await using var reader = await delete.ExecuteReaderAsync();
                while (await reader.ReadAsync()) removedUrls.Add(reader.GetString(0));
            }

            foreach (var doc in newDocuments)
            {
                await using var insert = new NpgsqlCommand(@"
                    INSERT INTO portfolio.project_document
                    (project_id, file_name, public_url, file_type, file_size)
                    VALUES (@pid, @name, @url, @type, @size)", conn, tx);
                insert.Parameters.AddWithValue("pid", projectId);
                insert.Parameters.AddWithValue("name", doc.FileName);
                insert.Parameters.AddWithValue("url", doc.PublicUrl);
                insert.Parameters.AddWithValue("type", doc.FileType);
                insert.Parameters.AddWithValue("size", doc.FileSize);
                await insert.ExecuteNonQueryAsync();
            }
            await tx.CommitAsync();
            return removedUrls;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // DELETE PROJECT (only its owner can do it)
    // Returns false when the project does not exist or belongs to somebody else.
    public async Task<bool> DeleteAsync(long id, long ownerId)
    {
        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd = new NpgsqlCommand(@"
            DELETE FROM portfolio.project
            WHERE project_id = @id
              AND user_id = @uid", conn);

        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("uid", ownerId);

        return await cmd.ExecuteNonQueryAsync() > 0;
    }
}
