using MotoGrid.Services.Users.Models;

namespace MotoGrid.Services.Users;

public interface IUserService
{
    /// <summary>Public profile of a user with their garage. Null if the user does not exist.</summary>
    Task<ProfileViewModel?> GetProfileAsync(string userId);

    Task<ProfileFormModel?> GetForEditAsync(string userId);

    /// <returns>False if the user does not exist.</returns>
    Task<bool> UpdateProfileAsync(string userId, ProfileFormModel model);
}
