using System.ComponentModel.DataAnnotations;

namespace Backend.Models;

public sealed class AgentRequest
{
    [Required]
    [StringLength(4000)]
    public string Query { get; set; } = string.Empty;
}
