using System.ComponentModel.DataAnnotations;

namespace ChatServer.Infrastructure.Settings;

public sealed class ValkeySettings
{
    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; }

    [Required]
    public string User { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
