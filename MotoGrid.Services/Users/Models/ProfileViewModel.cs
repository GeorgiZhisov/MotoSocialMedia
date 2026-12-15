using MotoGrid.Services.Motorcycles.Models;

namespace MotoGrid.Services.Users.Models;

public class ProfileViewModel
{
    public string Id { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string? Bio { get; set; }

    public string? City { get; set; }

    public string? AvatarUrl { get; set; }

    public DateTime MemberSince { get; set; }

    public IReadOnlyList<MotorcycleViewModel> Motorcycles { get; set; } = [];
}
