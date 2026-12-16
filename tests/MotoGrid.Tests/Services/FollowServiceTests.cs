using MotoGrid.Services.Follows;
using MotoGrid.Tests.Common;

namespace MotoGrid.Tests.Services;

public class FollowServiceTests
{
    [Fact]
    public async Task FollowAsync_NewFollow_IsSavedAndCounted()
    {
        await using var db = TestDb.Create();
        var me = await TestDb.AddUserAsync(db, "me");
        var rider = await TestDb.AddUserAsync(db, "rider");
        var service = new FollowService(db);

        Assert.True(await service.FollowAsync(me.Id, rider.Id));

        Assert.True(await service.IsFollowingAsync(me.Id, rider.Id));
        Assert.Equal(new FollowCounts(1, 0), await service.GetCountsAsync(rider.Id));
        Assert.Equal(new FollowCounts(0, 1), await service.GetCountsAsync(me.Id));
    }

    [Fact]
    public async Task FollowAsync_Twice_SecondTimeReturnsFalse()
    {
        await using var db = TestDb.Create();
        var me = await TestDb.AddUserAsync(db, "me");
        var rider = await TestDb.AddUserAsync(db, "rider");
        var service = new FollowService(db);

        await service.FollowAsync(me.Id, rider.Id);

        Assert.False(await service.FollowAsync(me.Id, rider.Id));
        Assert.Equal(1, (await service.GetCountsAsync(rider.Id)).Followers);
    }

    [Fact]
    public async Task FollowAsync_SelfOrMissingUser_ReturnsFalse()
    {
        await using var db = TestDb.Create();
        var me = await TestDb.AddUserAsync(db, "me");
        var service = new FollowService(db);

        Assert.False(await service.FollowAsync(me.Id, me.Id));
        Assert.False(await service.FollowAsync(me.Id, "missing"));
    }

    [Fact]
    public async Task UnfollowAsync_RemovesFollow_SecondTimeReturnsFalse()
    {
        await using var db = TestDb.Create();
        var me = await TestDb.AddUserAsync(db, "me");
        var rider = await TestDb.AddUserAsync(db, "rider");
        var service = new FollowService(db);
        await service.FollowAsync(me.Id, rider.Id);

        Assert.True(await service.UnfollowAsync(me.Id, rider.Id));
        Assert.False(await service.UnfollowAsync(me.Id, rider.Id));
        Assert.False(await service.IsFollowingAsync(me.Id, rider.Id));
    }
}
