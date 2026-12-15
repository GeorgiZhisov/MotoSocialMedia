using Microsoft.EntityFrameworkCore;
using MotoGrid.Data;
using MotoGrid.Services.Motorcycles;
using MotoGrid.Services.Users.Models;
using MotoGrid.Services.Storage;

namespace MotoGrid.Services.Users;

public class UserService : IUserService
{
    private const string AvatarsFolder = "avatars";

    private readonly ApplicationDbContext db;
    private readonly IMotorcycleService motorcycles;
    private readonly IFileStorage fileStorage;

    public UserService(ApplicationDbContext db, IMotorcycleService motorcycles, IFileStorage fileStorage)
    {
        this.db = db;
        this.motorcycles = motorcycles;
        this.fileStorage = fileStorage;
    }

    public async Task<ProfileViewModel?> GetProfileAsync(string userId)
    {
        var profile = await this.db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .Select(u => new ProfileViewModel
            {
                Id = u.Id,
                DisplayName = u.DisplayName,
                Bio = u.Bio,
                City = u.City,
                AvatarUrl = u.AvatarUrl,
                MemberSince = u.CreatedOn,
            })
            .FirstOrDefaultAsync();

        if (profile is not null)
        {
            profile.Motorcycles = await this.motorcycles.GetGarageAsync(userId);
        }

        return profile;
    }

    public async Task<ProfileFormModel?> GetForEditAsync(string userId) =>
        await this.db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .Select(u => new ProfileFormModel
            {
                DisplayName = u.DisplayName,
                City = u.City,
                Bio = u.Bio,
                AvatarUrl = u.AvatarUrl,
            })
            .FirstOrDefaultAsync();

    public async Task<bool> UpdateProfileAsync(string userId, ProfileFormModel model)
    {
        var user = await this.db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted);
        if (user is null)
        {
            return false;
        }

        user.DisplayName = model.DisplayName.Trim();
        user.City = string.IsNullOrWhiteSpace(model.City) ? null : model.City.Trim();
        user.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();

        if (model.Avatar is not null)
        {
            var oldAvatar = user.AvatarUrl;

            await using (var stream = model.Avatar.OpenReadStream())
            {
                user.AvatarUrl = await this.fileStorage.SaveAsync(stream, model.Avatar.FileName, AvatarsFolder);
            }

            if (oldAvatar is not null)
            {
                await this.fileStorage.DeleteAsync(oldAvatar);
            }
        }

        await this.db.SaveChangesAsync();
        return true;
    }
}
