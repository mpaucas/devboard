using Microsoft.AspNetCore.Identity;

namespace DevBoard.Api.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
}
