using System.ComponentModel.DataAnnotations;
using Moq;
using MotoGrid.Data.Models;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Motorcycles;
using MotoGrid.Services.Storage;
using MotoGrid.Services.Users;
using MotoGrid.Services.Users.Models;
using MotoGrid.Tests.Common;

namespace MotoGrid.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<IFileStorage> fileStorage = new();

    private UserService CreateService(MotoGrid.Data.ApplicationDbContext db) =>
        new(db, new MotorcycleService(db, this.fileStorage.Object), this.fileStorage.Object);

    [Fact]
    public async Task GetProfileAsync_ExistingUser_ReturnsProfileWithGarage()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db, "georgi");
        db.Motorcycles.Add(new Motorcycle
        {
            Make = "KTM", Model = "390 Duke", Year = 2022, EngineCc = 373,
            Category = MotorcycleCategory.Naked, OwnerId = user.Id,
        });
        await db.SaveChangesAsync();

        var profile = await this.CreateService(db).GetProfileAsync(user.Id);

        Assert.NotNull(profile);
        Assert.Equal("georgi", profile.DisplayName);
        Assert.Equal("KTM 390 Duke", Assert.Single(profile.Motorcycles).FullName);
    }

    [Fact]
    public async Task GetProfileAsync_MissingOrDeletedUser_ReturnsNull()
    {
        await using var db = TestDb.Create();
        var deleted = await TestDb.AddUserAsync(db, "deleted");
        deleted.IsDeleted = true;
        await db.SaveChangesAsync();
        var service = this.CreateService(db);

        Assert.Null(await service.GetProfileAsync("missing-id"));
        Assert.Null(await service.GetProfileAsync(deleted.Id));
    }

    [Fact]
    public async Task UpdateProfileAsync_ValidData_SavesTrimmedValues()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var service = this.CreateService(db);

        var result = await service.UpdateProfileAsync(user.Id, new ProfileFormModel
        {
            DisplayName = "  Жоро  ",
            City = " София ",
            Bio = "   ",
        });

        Assert.True(result);
        var form = (await service.GetForEditAsync(user.Id))!;
        Assert.Equal("Жоро", form.DisplayName);
        Assert.Equal("София", form.City);
        Assert.Null(form.Bio);
    }

    [Fact]
    public async Task UpdateProfileAsync_NewAvatar_SavesNewAndDeletesOld()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        user.AvatarUrl = "/uploads/avatars/old.jpg";
        await db.SaveChangesAsync();
        this.fileStorage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), "me.png", "avatars", It.IsAny<CancellationToken>()))
            .ReturnsAsync("/uploads/avatars/new.png");

        await this.CreateService(db).UpdateProfileAsync(user.Id, new ProfileFormModel
        {
            DisplayName = "Rider",
            Avatar = TestFiles.Create("me.png"),
        });

        Assert.Equal("/uploads/avatars/new.png", (await db.Users.FindAsync(user.Id))!.AvatarUrl);
        this.fileStorage.Verify(s => s.DeleteAsync("/uploads/avatars/old.jpg", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProfileAsync_MissingUser_ReturnsFalse()
    {
        await using var db = TestDb.Create();

        var result = await this.CreateService(db).UpdateProfileAsync("missing", new ProfileFormModel { DisplayName = "X" });

        Assert.False(result);
    }

    [Fact]
    public void Validate_AvatarNotImage_ReturnsError()
    {
        var form = new ProfileFormModel { DisplayName = "Rider", Avatar = TestFiles.Create("cv.pdf") };

        var errors = form.Validate(new ValidationContext(form));

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(ProfileFormModel.Avatar)));
    }
}
