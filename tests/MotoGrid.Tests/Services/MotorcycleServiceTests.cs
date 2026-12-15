using System.ComponentModel.DataAnnotations;
using Moq;
using MotoGrid.Data.Models.Enums;
using MotoGrid.Services.Motorcycles;
using MotoGrid.Services.Motorcycles.Models;
using MotoGrid.Services.Storage;
using MotoGrid.Tests.Common;

namespace MotoGrid.Tests.Services;

public class MotorcycleServiceTests
{
    private readonly Mock<IFileStorage> fileStorage = new();

    public MotorcycleServiceTests()
    {
        this.fileStorage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("/uploads/motorcycles/new.jpg");
    }

    private static MotorcycleFormModel ValidForm() => new()
    {
        Make = " Yamaha ",
        Model = "MT-07",
        Year = 2021,
        EngineCc = 689,
        Category = MotorcycleCategory.Naked,
        Nickname = "  ",
    };

    [Fact]
    public async Task CreateAsync_ValidModel_AddsMotorcycleToGarage()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var service = new MotorcycleService(db, this.fileStorage.Object);

        var id = await service.CreateAsync(ValidForm(), user.Id);

        var garage = await service.GetGarageAsync(user.Id);
        var motorcycle = Assert.Single(garage);
        Assert.Equal(id, motorcycle.Id);
        Assert.Equal("Yamaha", motorcycle.Make); // trimmed
        Assert.Null(motorcycle.Nickname);       // blank becomes null
        Assert.Equal("Yamaha MT-07", motorcycle.FullName);
    }

    [Fact]
    public async Task CreateAsync_WithImage_SavesImageThroughFileStorage()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var service = new MotorcycleService(db, this.fileStorage.Object);
        var form = ValidForm();
        form.Image = TestFiles.Create("bike.jpg");

        var id = await service.CreateAsync(form, user.Id);

        var motorcycle = await service.GetByIdAsync(id);
        Assert.Equal("/uploads/motorcycles/new.jpg", motorcycle!.ImageUrl);
        this.fileStorage.Verify(
            s => s.SaveAsync(It.IsAny<Stream>(), "bike.jpg", "motorcycles", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ByOwner_ChangesDataAndReplacesImage()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var service = new MotorcycleService(db, this.fileStorage.Object);
        var form = ValidForm();
        form.Image = TestFiles.Create("old.jpg");
        var id = await service.CreateAsync(form, user.Id);

        var edit = (await service.GetForEditAsync(id, user.Id))!;
        edit.EngineCc = 700;
        edit.Image = TestFiles.Create("new.png");
        var result = await service.UpdateAsync(id, edit, user.Id);

        Assert.True(result);
        Assert.Equal(700, (await service.GetByIdAsync(id))!.EngineCc);
        this.fileStorage.Verify(s => s.DeleteAsync("/uploads/motorcycles/new.jpg", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ByAnotherUser_ReturnsFalseAndChangesNothing()
    {
        await using var db = TestDb.Create();
        var owner = await TestDb.AddUserAsync(db, "owner");
        var other = await TestDb.AddUserAsync(db, "other");
        var service = new MotorcycleService(db, this.fileStorage.Object);
        var id = await service.CreateAsync(ValidForm(), owner.Id);

        var form = ValidForm();
        form.Model = "Hacked";
        var result = await service.UpdateAsync(id, form, other.Id);

        Assert.False(result);
        Assert.Equal("MT-07", (await service.GetByIdAsync(id))!.Model);
    }

    [Fact]
    public async Task GetForEditAsync_ByAnotherUser_ReturnsNull()
    {
        await using var db = TestDb.Create();
        var owner = await TestDb.AddUserAsync(db, "owner");
        var other = await TestDb.AddUserAsync(db, "other");
        var service = new MotorcycleService(db, this.fileStorage.Object);
        var id = await service.CreateAsync(ValidForm(), owner.Id);

        Assert.Null(await service.GetForEditAsync(id, other.Id));
        Assert.NotNull(await service.GetForEditAsync(id, owner.Id));
    }

    [Fact]
    public async Task DeleteAsync_ByOwner_SoftDeletesAndHidesFromGarage()
    {
        await using var db = TestDb.Create();
        var user = await TestDb.AddUserAsync(db);
        var service = new MotorcycleService(db, this.fileStorage.Object);
        var id = await service.CreateAsync(ValidForm(), user.Id);

        var result = await service.DeleteAsync(id, user.Id);

        Assert.True(result);
        Assert.Empty(await service.GetGarageAsync(user.Id));
        Assert.Null(await service.GetByIdAsync(id));
        var entity = await db.Motorcycles.FindAsync(id);
        Assert.True(entity!.IsDeleted);       // still in the database
        Assert.NotNull(entity.DeletedOn);
    }

    [Fact]
    public async Task DeleteAsync_ByAnotherUser_ReturnsFalse()
    {
        await using var db = TestDb.Create();
        var owner = await TestDb.AddUserAsync(db, "owner");
        var other = await TestDb.AddUserAsync(db, "other");
        var service = new MotorcycleService(db, this.fileStorage.Object);
        var id = await service.CreateAsync(ValidForm(), owner.Id);

        Assert.False(await service.DeleteAsync(id, other.Id));
        Assert.Single(await service.GetGarageAsync(owner.Id));
    }

    [Theory]
    [InlineData(1899)]
    [InlineData(3000)]
    public void Validate_YearOutOfRange_ReturnsError(int year)
    {
        var form = ValidForm();
        form.Year = year;

        var errors = form.Validate(new ValidationContext(form)).ToList();

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(MotorcycleFormModel.Year)));
    }

    [Fact]
    public void Validate_NonImageFile_ReturnsError()
    {
        var form = ValidForm();
        form.Image = TestFiles.Create("virus.exe");

        var errors = form.Validate(new ValidationContext(form)).ToList();

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(MotorcycleFormModel.Image)));
    }

    [Fact]
    public void Validate_ValidForm_ReturnsNoErrors()
    {
        var form = ValidForm();

        Assert.Empty(form.Validate(new ValidationContext(form)));
    }
}
