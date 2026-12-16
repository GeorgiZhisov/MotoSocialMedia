using Microsoft.EntityFrameworkCore;
using MotoGrid.Data;
using MotoGrid.Data.Models;

namespace MotoGrid.Services.Follows;

public class FollowService : IFollowService
{
    private readonly ApplicationDbContext db;

    public FollowService(ApplicationDbContext db)
    {
        this.db = db;
    }

    public async Task<bool> FollowAsync(string followerId, string followeeId)
    {
        if (followerId == followeeId ||
            !await this.db.Users.AnyAsync(u => u.Id == followeeId && !u.IsDeleted) ||
            await this.IsFollowingAsync(followerId, followeeId))
        {
            return false;
        }

        this.db.Follows.Add(new Follow { FollowerId = followerId, FolloweeId = followeeId, CreatedOn = DateTime.UtcNow });
        await this.db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UnfollowAsync(string followerId, string followeeId)
    {
        var follow = await this.db.Follows.FindAsync(followerId, followeeId);
        if (follow is null)
        {
            return false;
        }

        this.db.Follows.Remove(follow);
        await this.db.SaveChangesAsync();
        return true;
    }

    public Task<bool> IsFollowingAsync(string followerId, string followeeId) =>
        this.db.Follows.AnyAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId);

    public async Task<FollowCounts> GetCountsAsync(string userId)
    {
        var followers = await this.db.Follows.CountAsync(f => f.FolloweeId == userId && !f.Follower.IsDeleted);
        var following = await this.db.Follows.CountAsync(f => f.FollowerId == userId && !f.Followee.IsDeleted);
        return new FollowCounts(followers, following);
    }
}
