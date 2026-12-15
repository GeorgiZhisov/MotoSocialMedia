using Microsoft.EntityFrameworkCore;
using MotoGrid.Data;
using MotoGrid.Data.Models;
using MotoGrid.Services.Motorcycles.Models;
using MotoGrid.Services.Storage;

namespace MotoGrid.Services.Motorcycles;

public class MotorcycleService : IMotorcycleService
{
    private const string ImagesFolder = "motorcycles";

    private readonly ApplicationDbContext db;
    private readonly IFileStorage fileStorage;

    public MotorcycleService(ApplicationDbContext db, IFileStorage fileStorage)
    {
        this.db = db;
        this.fileStorage = fileStorage;
    }

    public async Task<IReadOnlyList<MotorcycleViewModel>> GetGarageAsync(string ownerId) =>
        await this.db.Motorcycles
            .AsNoTracking()
            .Where(m => m.OwnerId == ownerId && !m.IsDeleted)
            .OrderByDescending(m => m.CreatedOn)
            .Select(ToViewModel())
            .ToListAsync();

    public async Task<MotorcycleViewModel?> GetByIdAsync(int id) =>
        await this.db.Motorcycles
            .AsNoTracking()
            .Where(m => m.Id == id && !m.IsDeleted)
            .Select(ToViewModel())
            .FirstOrDefaultAsync();

    public async Task<MotorcycleFormModel?> GetForEditAsync(int id, string ownerId) =>
        await this.db.Motorcycles
            .AsNoTracking()
            .Where(m => m.Id == id && m.OwnerId == ownerId && !m.IsDeleted)
            .Select(m => new MotorcycleFormModel
            {
                Make = m.Make,
                Model = m.Model,
                Year = m.Year,
                EngineCc = m.EngineCc,
                Category = m.Category,
                Nickname = m.Nickname,
                Description = m.Description,
                ImageUrl = m.ImageUrl,
            })
            .FirstOrDefaultAsync();

    public async Task<int> CreateAsync(MotorcycleFormModel model, string ownerId)
    {
        var motorcycle = new Motorcycle { OwnerId = ownerId };
        Map(model, motorcycle);

        if (model.Image is not null)
        {
            motorcycle.ImageUrl = await this.SaveImageAsync(model);
        }

        this.db.Motorcycles.Add(motorcycle);
        await this.db.SaveChangesAsync();

        return motorcycle.Id;
    }

    public async Task<bool> UpdateAsync(int id, MotorcycleFormModel model, string ownerId)
    {
        var motorcycle = await this.FindOwnedAsync(id, ownerId);
        if (motorcycle is null)
        {
            return false;
        }

        Map(model, motorcycle);

        if (model.Image is not null)
        {
            var oldImage = motorcycle.ImageUrl;
            motorcycle.ImageUrl = await this.SaveImageAsync(model);

            if (oldImage is not null)
            {
                await this.fileStorage.DeleteAsync(oldImage);
            }
        }

        await this.db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id, string ownerId)
    {
        var motorcycle = await this.FindOwnedAsync(id, ownerId);
        if (motorcycle is null)
        {
            return false;
        }

        // Soft delete - the record stays, because old posts may refer to it
        motorcycle.IsDeleted = true;
        motorcycle.DeletedOn = DateTime.UtcNow;

        await this.db.SaveChangesAsync();
        return true;
    }

    private static System.Linq.Expressions.Expression<Func<Motorcycle, MotorcycleViewModel>> ToViewModel() =>
        m => new MotorcycleViewModel
        {
            Id = m.Id,
            Make = m.Make,
            Model = m.Model,
            Year = m.Year,
            EngineCc = m.EngineCc,
            Category = m.Category,
            Nickname = m.Nickname,
            Description = m.Description,
            ImageUrl = m.ImageUrl,
            OwnerId = m.OwnerId,
            OwnerName = m.Owner.DisplayName,
        };

    private static void Map(MotorcycleFormModel model, Motorcycle motorcycle)
    {
        motorcycle.Make = model.Make.Trim();
        motorcycle.Model = model.Model.Trim();
        motorcycle.Year = model.Year;
        motorcycle.EngineCc = model.EngineCc;
        motorcycle.Category = model.Category;
        motorcycle.Nickname = string.IsNullOrWhiteSpace(model.Nickname) ? null : model.Nickname.Trim();
        motorcycle.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
    }

    private Task<Motorcycle?> FindOwnedAsync(int id, string ownerId) =>
        this.db.Motorcycles.FirstOrDefaultAsync(m => m.Id == id && m.OwnerId == ownerId && !m.IsDeleted);

    private async Task<string> SaveImageAsync(MotorcycleFormModel model)
    {
        await using var stream = model.Image!.OpenReadStream();
        return await this.fileStorage.SaveAsync(stream, model.Image.FileName, ImagesFolder);
    }
}
