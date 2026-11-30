using System.ComponentModel.DataAnnotations;

namespace STOM.API.Models;

public class AddScoreRequest
{
    /// <summary>
    /// Score value must be between 0 and 1000 points.
    /// </summary>
    [Range(0, 1000, ErrorMessage = "Score must be between 0 and 1000 points")]
    public int Value { get; set; }
}

public class CompetitionRequest
{
    /// <summary>
    /// Competition name is required and cannot exceed 200 characters.
    /// </summary>
    [Required(ErrorMessage = "Competition name is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Competition name must be between 1 and 200 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Competition date must be in the future or today.
    /// </summary>
    [Required(ErrorMessage = "Competition date is required")]
    public DateTime Date { get; set; }
}

public class LoginRequest
{
    /// <summary>
    /// Username is required and must be between 3 and 50 characters.
    /// </summary>
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Password is required and must be at least 6 characters.
    /// </summary>
    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    public string Password { get; set; } = string.Empty;
}

public class ImportResult
{
    public int ImportedCount { get; set; }
    public int FailedCount { get; set; }
    public List<string> Errors { get; set; } = new();
}
