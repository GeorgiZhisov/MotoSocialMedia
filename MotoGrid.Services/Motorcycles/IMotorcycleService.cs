using MotoGrid.Services.Motorcycles.Models;

namespace MotoGrid.Services.Motorcycles;

/// <summary>
/// Business logic for the user's garage (the motorcycles a user owns).
/// </summary>
public interface IMotorcycleService
{
    Task<IReadOnlyList<MotorcycleViewModel>> GetGarageAsync(string ownerId);

    Task<MotorcycleViewModel?> GetByIdAsync(int id);

    /// <summary>Returns the form data for editing, or null if the motorcycle does not belong to the user.</summary>
    Task<MotorcycleFormModel?> GetForEditAsync(int id, string ownerId);

    Task<int> CreateAsync(MotorcycleFormModel model, string ownerId);

    /// <returns>False if the motorcycle does not exist or does not belong to the user.</returns>
    Task<bool> UpdateAsync(int id, MotorcycleFormModel model, string ownerId);

    /// <returns>False if the motorcycle does not exist or does not belong to the user.</returns>
    Task<bool> DeleteAsync(int id, string ownerId);
}
