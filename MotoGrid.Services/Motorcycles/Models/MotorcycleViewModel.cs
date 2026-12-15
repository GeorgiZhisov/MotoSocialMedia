using MotoGrid.Data.Models.Enums;

namespace MotoGrid.Services.Motorcycles.Models;

public class MotorcycleViewModel
{
    public int Id { get; set; }

    public string Make { get; set; } = null!;

    public string Model { get; set; } = null!;

    public int Year { get; set; }

    public int EngineCc { get; set; }

    public MotorcycleCategory Category { get; set; }

    public string? Nickname { get; set; }

    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    public string OwnerId { get; set; } = null!;

    public string OwnerName { get; set; } = null!;

    public string FullName => $"{this.Make} {this.Model}";
}
