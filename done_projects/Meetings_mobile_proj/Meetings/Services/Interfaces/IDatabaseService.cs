
using Meetings.Models;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace Meetings.Services.Interfaces
{
    public interface IDatabaseService
    {
        Task Init();

        // ===== USER METHODS =====
        Task<int> AddUserAsync(User user);
        Task<User> GetUserByLoginAsync(string login);
        Task<User> GetUserByIdAsync(int userId);
        Task<bool> UserExistsAsync(string login);
        Task<int> UpdateUserAsync(User user);
        Task<int> DeleteUserAsync(User user);
        Task<List<User>> GetUsersAsync();
        Task<List<User>> GetAllUsersExceptAsync(int userId);

        // ===== USER PROFILE METHODS =====
        Task<int> AddUserProfileAsync(UserProfile profile);
        Task<UserProfile> GetUserProfileAsync(int userId);
        Task<int> UpdateUserProfileAsync(UserProfile profile);

        // ===== PROFILE CHANGE REQUEST METHODS =====
        Task<int> AddProfileChangeRequestAsync(ProfileChangeRequest request);
        Task<List<ProfileChangeRequest>> GetPendingRequestsAsync();
        Task<int> ApproveChangeRequestAsync(int requestId, int moderatorId);
        Task<int> RejectChangeRequestAsync(int requestId, int moderatorId);
        Task<List<ProfileChangeRequest>> GetUserChangeRequestsAsync(int userId);

        // ===== LIKE/DISLIKE METHODS =====
        Task<int> AddLikeAsync(Like like);
        Task<List<Like>> GetAllLikesAsync();
        Task<Like> GetLikeAsync(int fromUserId, int toUserId);
        Task<List<Like>> GetUserLikesAsync(int userId);

        Task<List<Like>> GetLikesToUserAsync(int userId);
        Task<List<Like>> GetMatchesAsync(int userId);
        Task<int> AddDislikeAsync(Dislike dislike);
        Task<Dislike> GetDislikeAsync(int fromUserId, int toUserId);
        Task<bool> IsDislikedAsync(int fromUserId, int toUserId);

        Task<bool> UpdateLikeAsync(Like like);
        Task<List<Like>> GetMutualLikesAsync(int userId);

        // Проверить наличие дизлайка
        Task<bool> HasDislikeAsync(int fromUserId, int toUserId);

        // Получить все лайки (для отладки)
        
        Task<bool> IsLikedAsync(int fromUserId, int toUserId);

        // ===== MESSAGE METHODS =====
        Task<bool> AddMessageAsync(Message message);
        Task<List<Message>> GetChatMessagesAsync(int userId1, int userId2);
        Task<bool> MarkMessageAsReadAsync(int messageId);
        Task<List<Message>> GetUnreadMessagesAsync(int userId);
        Task<List<Message>> GetAllUserMessagesAsync(int userId);

        Task<bool> DeleteChatAsync(int userId1, int userId2);
        

        // ===== COMPLAINT METHODS =====
        Task<int> AddComplaintAsync(int fromUserId, int aboutUserId, string reason);
        Task<List<Complaint>> GetOpenComplaintsAsync();
        Task<int> UpdateComplaintAsync(Complaint complaint);
        Task<List<Complaint>> GetComplaintsAboutUserAsync(int userId);

        Task<bool> ResolveComplaintAsync(int complaintId, int moderatorId, string resolution, string status);

        // ===== ADMIN METHODS =====

        Task<string> GetDatabaseInfoAsync();
        Task<bool> ClearDatabaseAsync();
        Task<bool> BackupDatabaseAsync(string backupPath);
        Task<bool> MakeModeratorAsync(int userId);

        Task<bool> RemoveModeratorAsync(int userId);
        Task<List<User>> GetModeratorsAsync();
        Task<List<User>> GetRegularUsersAsync();

        // ===== MODERATION METHODS =====


        Task<bool> BlockUserAsync(int userId, int moderatorId, DateTime? blockedUntil = null, string reason = "");
        Task<bool> UnblockUserAsync(int userId, int moderatorId);
        Task<bool> GiveWarningAsync(int userId, int moderatorId, string reason);

        Task<List<ProfileChangeRequest>> GetPendingProfileChangeRequestsAsync();
        Task<bool> ApproveProfileChangeRequestAsync(int requestId);
        Task<bool> RejectProfileChangeRequestAsync(int requestId);
        Task<List<User>> GetAllUsersAsync();


        
        
    }
}
