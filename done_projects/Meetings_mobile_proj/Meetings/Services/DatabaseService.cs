
using Meetings.Models;
using Meetings.Services.Interfaces;
using SQLite;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Meetings.Services
{
    public class DatabaseService : IDatabaseService
    {
        private SQLiteAsyncConnection _database;

        public DatabaseService()
        {
            // Инициализация позже
        }

        public async Task Init()
        {
            if (_database != null)
                return;

            string databasePath = Path.Combine(FileSystem.AppDataDirectory, "database.db3");
            _database = new SQLiteAsyncConnection(databasePath);

            Console.WriteLine($"📌 Database path: {databasePath}");

            // Создаём все таблицы
            await _database.CreateTableAsync<User>();
            await _database.CreateTableAsync<UserProfile>();
            await _database.CreateTableAsync<ProfileChangeRequest>();
            await _database.CreateTableAsync<Like>();
            await _database.CreateTableAsync<Dislike>();
            await _database.CreateTableAsync<Message>();
            await _database.CreateTableAsync<Complaint>();

            Console.WriteLine("✅ All tables created successfully!");
        }

        // ===== USER METHODS =====
        public async Task<int> AddUserAsync(User user)
        {
            await Init();
            return await _database.InsertAsync(user);
        }

        public async Task<User> GetUserByLoginAsync(string login)
        {
            await Init();
            return await _database.Table<User>()
                .Where(u => u.Email == login || u.Phone == login)
                .FirstOrDefaultAsync();
        }

        public async Task<User> GetUserByIdAsync(int userId)
        {
            await Init();
            return await _database.Table<User>()
                .Where(u => u.ID == userId)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> UserExistsAsync(string login)
        {
            var user = await GetUserByLoginAsync(login);
            return user != null;
        }

        public async Task<int> UpdateUserAsync(User user)
        {
            await Init();
            return await _database.UpdateAsync(user);
        }

        public async Task<int> DeleteUserAsync(User user)
        {
            await Init();
            return await _database.DeleteAsync(user);
        }

        public async Task<List<User>> GetUsersAsync()
        {
            await Init();
            return await _database.Table<User>().ToListAsync();
        }

        public async Task<List<User>> GetAllUsersExceptAsync(int userId)
        {
            await Init();
            return await _database.Table<User>()
                .Where(u => u.ID != userId && !u.IsBlocked)
                .ToListAsync();
        }

        // ===== USER PROFILE METHODS =====
        public async Task<int> AddUserProfileAsync(UserProfile profile)
        {
            await Init();
            return await _database.InsertAsync(profile);
        }

        public async Task<UserProfile> GetUserProfileAsync(int userId)
        {
            await Init();
            return await _database.Table<UserProfile>()
                .Where(p => p.UserID == userId)
                .FirstOrDefaultAsync();
        }

        public async Task<int> UpdateUserProfileAsync(UserProfile profile)
        {
            await Init();
            return await _database.UpdateAsync(profile);
        }

        // ===== PROFILE CHANGE REQUEST METHODS =====
        public async Task<int> AddProfileChangeRequestAsync(ProfileChangeRequest request)
        {
            await Init();
            return await _database.InsertAsync(request);
        }

        public async Task<List<ProfileChangeRequest>> GetPendingRequestsAsync()
        {
            await Init();
            return await _database.Table<ProfileChangeRequest>()
                .Where(r => r.Status == "Pending")
                .ToListAsync();
        }

        public async Task<int> ApproveChangeRequestAsync(int requestId, int moderatorId)
        {
            await Init();
            var request = await _database.Table<ProfileChangeRequest>()
                .Where(r => r.ID == requestId)
                .FirstOrDefaultAsync();

            if (request != null)
            {
                request.Status = "Approved";
                request.ResolvedAt = DateTime.Now;
                request.ModeratorID = moderatorId;

                // Применяем изменение к пользователю
                var user = await GetUserByIdAsync(request.UserID);
                if (user != null)
                {
                    switch (request.FieldName)
                    {
                        case "Name":
                            user.Name = request.NewValue;
                            break;
                        case "Age":
                            if (int.TryParse(request.NewValue, out int age))
                                user.Age = age;
                            break;
                        case "Gender":
                            user.Gender = request.NewValue;
                            break;
                    }
                    await UpdateUserAsync(user);
                }

                return await _database.UpdateAsync(request);
            }

            return 0;
        }

        public async Task<int> RejectChangeRequestAsync(int requestId, int moderatorId)
        {
            await Init();
            var request = await _database.Table<ProfileChangeRequest>()
                .Where(r => r.ID == requestId)
                .FirstOrDefaultAsync();

            if (request != null)
            {
                request.Status = "Rejected";
                request.ResolvedAt = DateTime.Now;
                request.ModeratorID = moderatorId;
                return await _database.UpdateAsync(request);
            }

            return 0;
        }

        public async Task<List<ProfileChangeRequest>> GetUserChangeRequestsAsync(int userId)
        {
            await Init();
            return await _database.Table<ProfileChangeRequest>()
                .Where(r => r.UserID == userId)
                .ToListAsync();
        }

        // ===== LIKE/DISLIKE METHODS =====
        public async Task<int> AddLikeAsync(Like like)
        {
            await Init();

            // Проверяем, есть ли взаимный лайк
            var reciprocalLike = await GetLikeAsync(like.ToUserID, like.FromUserID);
            if (reciprocalLike != null)
            {
                like.IsMatch = true;
                reciprocalLike.IsMatch = true;
                await _database.UpdateAsync(reciprocalLike);
            }

            return await _database.InsertAsync(like);
        }

        public async Task<Like> GetLikeAsync(int fromUserId, int toUserId)
        {
            await Init();
            return await _database.Table<Like>()
                .Where(l => l.FromUserID == fromUserId && l.ToUserID == toUserId)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Like>> GetUserLikesAsync(int userId)
        {
            try
            {
                return await _database.Table<Like>()
                    .Where(l => l.FromUserID == userId)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ GetUserLikesAsync ошибка: {ex.Message}");
                return new List<Like>();
            }
        }

        public async Task<List<Like>> GetLikesToUserAsync(int userId)
        {
            try
            {
                return await _database.Table<Like>()
                    .Where(l => l.ToUserID == userId)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ GetLikesToUserAsync ошибка: {ex.Message}");
                return new List<Like>();
            }
        }

        public async Task<bool> UpdateLikeAsync(Like like)
        {
            try
            {
                await _database.UpdateAsync(like);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ UpdateLikeAsync ошибка: {ex.Message}");
                return false;
            }
        }

        public async Task<List<Like>> GetMatchesAsync(int userId)
        {
            await Init();
            return await _database.Table<Like>()
                .Where(l => (l.FromUserID == userId || l.ToUserID == userId) && l.IsMatch)
                .ToListAsync();
        }

        public async Task<int> AddDislikeAsync(Dislike dislike)
        {
            await Init();
            return await _database.InsertAsync(dislike);
        }

        public async Task<Dislike> GetDislikeAsync(int fromUserId, int toUserId)
        {
            await Init();
            return await _database.Table<Dislike>()
                .Where(d => d.FromUserID == fromUserId && d.ToUserID == toUserId)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> IsDislikedAsync(int fromUserId, int toUserId)
        {
            var dislike = await GetDislikeAsync(fromUserId, toUserId);
            return dislike != null;
        }

        public async Task<bool> IsLikedAsync(int fromUserId, int toUserId)
        {
            try
            {
                var like = await _database.Table<Like>()
                    .FirstOrDefaultAsync(l => l.FromUserID == fromUserId && l.ToUserID == toUserId);
                return like != null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ IsLikedAsync ошибка: {ex.Message}");
                return false;
            }
        }

        public async Task<List<Like>> GetMutualLikesAsync(int userId)
        {
            try
            {
                // Получаем лайки где пользователь либо отправитель, либо получатель И есть взаимность
                var mutualLikes = await _database.Table<Like>()
                    .Where(l =>
                        (l.FromUserID == userId || l.ToUserID == userId) &&
                        l.IsMatch == true)
                    .ToListAsync();

                return mutualLikes;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ GetMutualLikesAsync ошибка: {ex.Message}");
                return new List<Like>();
            }
        }

        public async Task<bool> HasDislikeAsync(int fromUserId, int toUserId)
        {
            try
            {
                var dislike = await _database.Table<Dislike>()
                    .FirstOrDefaultAsync(d =>
                        d.FromUserID == fromUserId &&
                        d.ToUserID == toUserId);

                return dislike != null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ HasDislikeAsync ошибка: {ex.Message}");
                return false;
            }
        }

        

        public async Task<List<Like>> GetAllLikesAsync()
        {
            try
            {
                return await _database.Table<Like>().ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ GetAllLikesAsync ошибка: {ex.Message}");
                return new List<Like>();
            }
        }

        // ===== MESSAGE METHODS =====
        public async Task<bool> AddMessageAsync(Message message)
        {
            try
            {
                Debug.WriteLine($"💾 Добавление сообщения в БД: От {message.FromUserID} → К {message.ToUserID}");
                Debug.WriteLine($"💬 Текст: {message.MessageText}");

                // Убедимся, что время установлено
                if (message.SentAt == default)
                    message.SentAt = DateTime.Now;

                // Убедимся, что ID не установлен (будет AutoIncrement)
                message.ID = 0;

                var result = await _database.InsertAsync(message);
                Debug.WriteLine($"✅ Сообщение добавлено с ID: {result}");

                // Получаем добавленное сообщение для проверки
                var addedMessage = await _database.Table<Message>()
                    .OrderByDescending(m => m.SentAt)
                    .FirstOrDefaultAsync();

                if (addedMessage != null)
                {
                    Debug.WriteLine($"📋 Проверка: Сообщение ID={addedMessage.ID} сохранено в БД");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Ошибка AddMessageAsync: {ex.Message}");
                Debug.WriteLine($"❌ StackTrace: {ex.StackTrace}");
                return false;
            }
        }

        public async Task<List<Message>> GetAllUserMessagesAsync(int userId)
        {
            await Init();
            return await _database.Table<Message>()
                .Where(m => m.FromUserID == userId || m.ToUserID == userId)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();
        }

        public async Task<List<Message>> GetChatMessagesAsync(int userId1, int userId2)
        {
            await Init();
            return await _database.Table<Message>()
                .Where(m => (m.FromUserID == userId1 && m.ToUserID == userId2) ||
                            (m.FromUserID == userId2 && m.ToUserID == userId1))
                .OrderBy(m => m.SentAt)
                .ToListAsync();
        }

        public async Task<bool> DeleteChatAsync(int userId1, int userId2)
        {
            try
            {
                // Удаляем все сообщения между двумя пользователями
                await _database.ExecuteAsync(
                    "DELETE FROM Messages WHERE (FromUserID = ? AND ToUserID = ?) OR (FromUserID = ? AND ToUserID = ?)",
                    userId1, userId2, userId2, userId1);

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ DeleteChatAsync ошибка: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> MarkMessageAsReadAsync(int messageId)
        {
            try
            {
                var message = await _database.Table<Message>().FirstOrDefaultAsync(m => m.ID == messageId);
                if (message != null)
                {
                    message.IsRead = true;
                    await _database.UpdateAsync(message);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ MarkMessageAsReadAsync ошибка: {ex.Message}");
                return false;
            }
        }

        public async Task<List<Message>> GetUnreadMessagesAsync(int userId)
        {
            await Init();
            return await _database.Table<Message>()
                .Where(m => m.ToUserID == userId && !m.IsRead)
                .ToListAsync();
        }

        // ===== COMPLAINT METHODS =====
        public async Task<int> AddComplaintAsync(int fromUserId, int aboutUserId, string reason)
        {
            await Init();

            var complaint = new Complaint
            {
                ComplaintFromUserID = fromUserId,
                ComplaintAboutUserID = aboutUserId,
                Reason = reason,
                Status = "Open",
                CreatedAt = DateTime.Now
            };

            return await _database.InsertAsync(complaint);
        }

        public async Task<(User fromUser, User aboutUser)> GetComplaintUsersAsync(int complaintId)
        {
            await Init();

            var complaint = await _database.Table<Complaint>()
                .Where(c => c.ID == complaintId)
                .FirstOrDefaultAsync();

            if (complaint == null)
                return (null, null);

            var fromUser = await GetUserByIdAsync(complaint.ComplaintFromUserID);
            var aboutUser = await GetUserByIdAsync(complaint.ComplaintAboutUserID);

            return (fromUser, aboutUser);
        }

        // Метод для получения жалоб с информацией о пользователях
        public async Task<List<ComplaintWithUsers>> GetOpenComplaintsWithUsersAsync()
        {
            await Init();

            var complaints = await GetOpenComplaintsAsync();
            var result = new List<ComplaintWithUsers>();

            foreach (var complaint in complaints)
            {
                var fromUser = await GetUserByIdAsync(complaint.ComplaintFromUserID);
                var aboutUser = await GetUserByIdAsync(complaint.ComplaintAboutUserID);

                result.Add(new ComplaintWithUsers
                {
                    Complaint = complaint,
                    FromUserName = fromUser?.Name ?? "Неизвестно",
                    AboutUserName = aboutUser?.Name ?? "Неизвестно",
                    AboutUserEmail = aboutUser?.Email ?? "Неизвестно"
                });
            }

            return result;
        }

        // Класс для хранения жалобы с информацией о пользователях
        public class ComplaintWithUsers
        {
            public Complaint Complaint { get; set; }
            public string FromUserName { get; set; }
            public string AboutUserName { get; set; }
            public string AboutUserEmail { get; set; }
        }
        public async Task<List<Complaint>> GetOpenComplaintsAsync()
        {
            await Init();
            return await _database.Table<Complaint>()
                .Where(c => c.Status == "Open")
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<int> UpdateComplaintAsync(Complaint complaint)
        {
            await Init();
            return await _database.UpdateAsync(complaint);
        }

        public async Task<List<Complaint>> GetComplaintsAboutUserAsync(int userId)
        {
            await Init();
            return await _database.Table<Complaint>()
                .Where(c => c.ComplaintAboutUserID == userId)
                .ToListAsync();
        }

        public async Task<bool> ResolveComplaintAsync(int complaintId, int moderatorId, string resolution, string status)
        {
            await Init();

            var complaint = await _database.Table<Complaint>()
                .Where(c => c.ID == complaintId)
                .FirstOrDefaultAsync();

            if (complaint == null)
                return false;

            complaint.Status = status;
            complaint.Resolution = resolution;
            complaint.ModeratorID = moderatorId;
            complaint.ResolvedAt = DateTime.Now;

            var result = await _database.UpdateAsync(complaint);
            return result > 0;
        }

        
        // ===== ADMIN METHODS =====
        public async Task<string> GetDatabaseInfoAsync()
        {
            await Init();

            var usersCount = await _database.Table<User>().CountAsync();
            var moderatorsCount = await _database.Table<User>().Where(u => u.Role == "Moderator").CountAsync();
            var complaintsCount = await _database.Table<Complaint>().CountAsync();
            var openComplaintsCount = await _database.Table<Complaint>().Where(c => c.Status == "Open").CountAsync();
            var matchesCount = await _database.Table<Like>().Where(l => l.IsMatch).CountAsync();

            return $"👥 Пользователей: {usersCount}\n" +
                   $"👨‍💼 Модераторов: {moderatorsCount}\n" +
                   $"⚠️ Жалоб: {complaintsCount} (открыто: {openComplaintsCount})\n" +
                   $"💞 Матчей: {matchesCount}\n" +
                   $"📅 Дата: {DateTime.Now:dd.MM.yyyy HH:mm}";
        }

        public async Task<bool> ClearDatabaseAsync()
        {
            await Init();

            try
            {
                await _database.DeleteAllAsync<User>();
                await _database.DeleteAllAsync<UserProfile>();
                await _database.DeleteAllAsync<ProfileChangeRequest>();
                await _database.DeleteAllAsync<Like>();
                await _database.DeleteAllAsync<Dislike>();
                await _database.DeleteAllAsync<Message>();
                await _database.DeleteAllAsync<Complaint>();

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error clearing database: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> BackupDatabaseAsync(string backupFolderPath)
        {
            await Init();

            try
            {
                var sourcePath = Path.Combine(FileSystem.AppDataDirectory, "database.db3");

                // 1. Проверяем, существует ли исходный файл
                if (!File.Exists(sourcePath))
                {
                    Debug.WriteLine($"❌ Source database file not found: {sourcePath}");
                    return false;
                }

                

                // 3. Убедимся, что это путь к ПАПКЕ, а не к файлу
                // Если путь содержит "database.db3", уберем его
                if (backupFolderPath.EndsWith("database.db3", StringComparison.OrdinalIgnoreCase))
                {
                    backupFolderPath = Path.GetDirectoryName(backupFolderPath);
                }

                

                // 5. Создаем папку, если она не существует
                if (!Directory.Exists(backupFolderPath))
                {
                    try
                    {
                        Directory.CreateDirectory(backupFolderPath);
                        Debug.WriteLine($"📁 Created backup directory: {backupFolderPath}");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"❌ Cannot create backup directory: {ex.Message}");

                        // Попробуем создать в папке документов
                        
                    }
                }

                // 6. Проверяем возможность записи
                string testFile = Path.Combine(backupFolderPath, "test_write.tmp");
                try
                {
                    await File.WriteAllTextAsync(testFile, "test");
                    File.Delete(testFile);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"❌ No write permission to backup folder: {ex.Message}");
                    return false;
                }

                // 7. Создаем имя файла для бэкапа
                var backupFileName = $"meetings_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db3";
                var backupFilePath = Path.Combine(backupFolderPath, backupFileName);

                // 8. Копируем файл
                File.Copy(sourcePath, backupFilePath, true);

                // 9. Проверяем результат
                var fileInfo = new FileInfo(backupFilePath);
                if (fileInfo.Exists && fileInfo.Length > 0)
                {
                    Debug.WriteLine($"✅ Backup created: {backupFilePath} ({fileInfo.Length} bytes)");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error backing up database: {ex.Message}");
                return false;
            }
        }
        public async Task<bool> MakeModeratorAsync(int userId)
        {
            await Init();

            var user = await GetUserByIdAsync(userId);
            if (user == null) return false;

            user.Role = "Moderator";
            var result = await UpdateUserAsync(user);
            return result > 0;
        }

        public async Task<bool> RemoveModeratorAsync(int userId)
        {
            await Init();

            var user = await GetUserByIdAsync(userId);
            if (user == null) return false;

            user.Role = "User";
            var result = await UpdateUserAsync(user);
            return result > 0;
        }

        public async Task<List<User>> GetModeratorsAsync()
        {
            await Init();
            return await _database.Table<User>()
                .Where(u => u.Role == "Moderator")
                .ToListAsync();
        }


        public async Task<List<User>> GetRegularUsersAsync()
        {
            await Init();
            return await _database.Table<User>()
                .Where(u => u.Role == "User" && !u.IsBlocked)
                .ToListAsync();
        }

        // ===== MODERATION METHODS =====

        public async Task<List<ProfileChangeRequest>> GetPendingProfileChangeRequestsAsync()
        {
            await Init();

            return await _database.Table<ProfileChangeRequest>()
                .Where(r => r.Status == "Pending")
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();
        }

        // Метод одобрения заявки
        public async Task<bool> ApproveProfileChangeRequestAsync(int requestId)
        {
            await Init();

            try
            {
                var request = await _database.Table<ProfileChangeRequest>()
                    .Where(r => r.ID == requestId)
                    .FirstOrDefaultAsync();

                if (request == null)
                    return false;

                // Получаем пользователя
                var user = await GetUserByIdAsync(request.UserID);
                if (user == null)
                    return false;

                // Применяем изменения к пользователю
                switch (request.FieldName)
                {
                    case "Name":
                        user.Name = request.NewValue;
                        break;
                    case "Age":
                        if (int.TryParse(request.NewValue, out int age))
                            user.Age = age;
                        break;
                    case "Gender":
                        user.Gender = request.NewValue;
                        break;
                }

                // Обновляем пользователя
                await UpdateUserAsync(user);

                // Обновляем статус заявки
                request.Status = "Approved";
                request.ResolvedAt = DateTime.Now;
                request.ModeratorID = 0; // Здесь должен быть ID модератора

                await _database.UpdateAsync(request);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при одобрении заявки: {ex.Message}");
                return false;
            }
        }

        // Метод отклонения заявки
        public async Task<bool> RejectProfileChangeRequestAsync(int requestId)
        {
            await Init();

            try
            {
                var request = await _database.Table<ProfileChangeRequest>()
                    .Where(r => r.ID == requestId)
                    .FirstOrDefaultAsync();

                if (request == null)
                    return false;

                // Обновляем статус заявки
                request.Status = "Rejected";
                request.ResolvedAt = DateTime.Now;
                request.ModeratorID = 0; // Здесь должен быть ID модератора

                await _database.UpdateAsync(request);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при отклонении заявки: {ex.Message}");
                return false;
            }
        }
        public async Task<bool> BlockUserAsync(int userId, int moderatorId, DateTime? blockedUntil = null, string reason = "")
        {
            await Init();

            var user = await GetUserByIdAsync(userId);
            if (user == null) return false;

            user.IsBlocked = true;
            user.BlockedUntil = blockedUntil;
            user.Warnings += 1;

            // Логируем блокировку
            var complaint = new Complaint
            {
                ComplaintFromUserID = moderatorId,
                ComplaintAboutUserID = userId,
                Reason = "Блокировка администратором",
                Status = "Resolved",
                Resolution = $"Пользователь заблокирован до {blockedUntil?.ToString("dd.MM.yyyy") ?? "бессрочно"}",
                ModeratorID = moderatorId,
                ResolvedAt = DateTime.Now
            };

            await _database.InsertAsync(complaint);
            var result = await UpdateUserAsync(user);
            return result > 0;
        }

        public async Task<bool> UnblockUserAsync(int userId, int moderatorId)
        {
            await Init();

            var user = await GetUserByIdAsync(userId);
            if (user == null) return false;

            user.IsBlocked = false;
            user.BlockedUntil = null;

            // Логируем разблокировку
            var complaint = new Complaint
            {
                ComplaintFromUserID = moderatorId,
                ComplaintAboutUserID = userId,
                Reason = "Разблокировка",
                Status = "Resolved",
                Resolution = "Разблокирован модератором",
                ModeratorID = moderatorId,
                ResolvedAt = DateTime.Now
            };

            await _database.InsertAsync(complaint);
            var result = await UpdateUserAsync(user);
            return result > 0;
        }

        public async Task<bool> GiveWarningAsync(int userId, int moderatorId, string reason)
        {
            await Init();

            var user = await GetUserByIdAsync(userId);
            if (user == null) return false;

            user.Warnings += 1;

            // Если 3+ предупреждения - автоматическая блокировка
            if (user.Warnings >= 3)
            {
                user.IsBlocked = true;
                user.BlockedUntil = DateTime.Now.AddDays(7); // Блокировка на 7 дней
            }

            // Логируем предупреждение
            var complaint = new Complaint
            {
                ComplaintFromUserID = moderatorId,
                ComplaintAboutUserID = userId,
                Reason = "Предупреждение",
                Status = "Resolved",
                Resolution = $"Выдано предупреждение (всего: {user.Warnings}/3)",
                ModeratorID = moderatorId,
                ResolvedAt = DateTime.Now
            };

            await _database.InsertAsync(complaint);
            var result = await UpdateUserAsync(user);
            return result > 0;
        }



        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                return await _database.Table<User>()
                    .OrderBy(u => u.Name)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting all users: {ex.Message}");
                throw;
            }
        }
    }
}