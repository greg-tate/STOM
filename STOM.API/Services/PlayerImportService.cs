using System.Text;
using CsvHelper;
using STOM.API.Data;
using STOM.API.Models;

namespace STOM.API.Services;

public class PlayerImportService
{
    private readonly ILogger<PlayerImportService> _logger;
    private readonly AuditService _auditService;
    private readonly StomDbContext _context;
    private const int MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB
    private const string AllowedMimeType = "text/csv";

    public PlayerImportService(
        ILogger<PlayerImportService> logger,
        AuditService auditService,
        StomDbContext context)
    {
        _logger = logger;
        _auditService = auditService;
        _context = context;
    }

    public async Task<ImportResult> ImportAsync(IFormFile file)
    {
        var result = new ImportResult();

        try
        {
            // Validate file
            var validationError = ValidateFile(file);
            if (validationError != null)
            {
                _logger.LogWarning("Player import validation failed: {Error}", validationError);
                result.Errors.Add(validationError);
                return result;
            }

            _logger.LogInformation("Starting player import from file: {FileName}", file.FileName);

            // Parse CSV
            var players = new List<Player>();
            var rowErrors = new List<(int RowNumber, string Error)>();

            using (var stream = file.OpenReadStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            using (var csvReader = new CsvReader(reader, System.Globalization.CultureInfo.InvariantCulture))
            {
                csvReader.Read();
                csvReader.ReadHeader();

                // Validate headers
                var expectedHeaders = new[] { "Name", "Email", "Role" };
                var headers = csvReader.HeaderRecord ?? Array.Empty<string>();

                if (!expectedHeaders.All(h => headers.Contains(h)))
                {
                    result.Errors.Add($"CSV must contain columns: {string.Join(", ", expectedHeaders)}");
                    return result;
                }

                // Parse rows
                int rowNumber = 2; // 1-indexed, +1 for header
                while (csvReader.Read())
                {
                    try
                    {
                        var name = csvReader.GetField("Name")?.Trim();
                        var email = csvReader.GetField("Email")?.Trim();
                        var role = csvReader.GetField("Role")?.Trim();

                        // Validate row
                        if (string.IsNullOrEmpty(name))
                        {
                            rowErrors.Add((rowNumber, "Name is required"));
                            result.FailedCount++;
                        }
                        else if (string.IsNullOrEmpty(email) || !IsValidEmail(email))
                        {
                            rowErrors.Add((rowNumber, $"Invalid email: {email}"));
                            result.FailedCount++;
                        }
                        else if (string.IsNullOrEmpty(role) || !IsValidRole(role))
                        {
                            rowErrors.Add((rowNumber, $"Invalid role: {role}. Must be Scorer, Admin, or SuperAdmin"));
                            result.FailedCount++;
                        }
                        else
                        {
                            players.Add(new Player
                            {
                                Name = name,
                                Email = email,
                                Role = role,
                                CreatedAt = DateTime.UtcNow
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        rowErrors.Add((rowNumber, ex.Message));
                        result.FailedCount++;
                    }

                    rowNumber++;
                }
            }

            // Save valid players in a transaction
            if (players.Count > 0)
            {
                using (var transaction = await _context.Database.BeginTransactionAsync())
                {
                    try
                    {
                        _context.Players.AddRange(players);
                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();

                        result.ImportedCount = players.Count;
                        _logger.LogInformation("Successfully imported {Count} players", players.Count);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        _logger.LogError(ex, "Error saving players to database");
                        result.Errors.Add($"Database save failed: {ex.Message}");
                        result.FailedCount += players.Count;
                        result.ImportedCount = 0;
                        return result;
                    }
                }
            }

            // Add detailed row-level errors
            foreach (var (row, error) in rowErrors)
            {
                result.Errors.Add($"Row {row}: {error}");
            }

            _logger.LogInformation("Player import completed: {ImportedCount} imported, {FailedCount} failed",
                result.ImportedCount, result.FailedCount);

            await _auditService.LogAsync(
                "Bulk player import",
                null,
                "Admin",
                $"Imported {result.ImportedCount} players, {result.FailedCount} failed from {file.FileName}");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during player import");
            result.Errors.Add($"Import error: {ex.Message}");
            return result;
        }
    }

    private string? ValidateFile(IFormFile? file)
    {
        if (file == null)
            return "File is required";

        if (file.Length == 0)
            return "File is empty";

        if (file.Length > MaxFileSizeBytes)
            return $"File exceeds maximum size of {MaxFileSizeBytes / (1024 * 1024)} MB";

        if (!file.ContentType.Equals(AllowedMimeType, StringComparison.OrdinalIgnoreCase) &&
            !file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return "File must be a CSV file (application/csv or .csv extension)";

        return null;
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsValidRole(string role)
    {
        return role.Equals("Scorer", StringComparison.OrdinalIgnoreCase) ||
               role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
               role.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
    }
}
