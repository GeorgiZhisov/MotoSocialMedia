namespace MotoGrid.Services.Follows;

public interface IFollowService
{
    /// <returns>False if the user tries to follow themselves, the user does not exist or is already followed.</returns>
    Task<bool> FollowAsync(string followerId, string followeeId);

    /// <returns>False if the user was not followed.</returns>
    Task<bool> UnfollowAsync(string followerId, string followeeId);

    Task<bool> IsFollowingAsync(string followerId, string followeeId);

    Task<FollowCounts> GetCountsAsync(string userId);
}

public record FollowCounts(int Followers, int Following);
