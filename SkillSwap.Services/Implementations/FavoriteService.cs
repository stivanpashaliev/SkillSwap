using Microsoft.EntityFrameworkCore;
using System.Data;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Skill;

namespace SkillSwap.Services.Implementations
{
    public class FavoriteService : IFavoriteService
    {
        private readonly ApplicationDbContext dbContext;

        public FavoriteService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<IEnumerable<SkillViewModel>>
            GetMyFavoritesAsync(string userId)
        {
            return await dbContext.Favorites
                .AsNoTracking()
                .Where(f =>
                    f.UserId == userId &&
                    f.Skill.IsActive)
                .OrderByDescending(f => f.CreatedAt)
                .ThenByDescending(f => f.SkillId)
                .Select(f => new SkillViewModel
                {
                    Id = f.SkillId,
                    Title = f.Skill.Title,
                    Description = f.Skill.Description,
                    Level = f.Skill.Level.ToString(),
                    CreditCost = f.Skill.CreditCost,
                    DurationMinutes = f.Skill.DurationMinutes,
                    CategoryName = f.Skill.Category.Name,
                    OwnerId = f.Skill.OwnerId,
                    OwnerName = f.Skill.Owner.FullName,
                    IsActive = f.Skill.IsActive,
                    CreatedAt = f.Skill.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> AddAsync(
            int skillId, string userId)
        {
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                bool skillExists = await dbContext.Skills
                    .AnyAsync(s =>
                        s.Id == skillId &&
                        s.IsActive &&
                        s.OwnerId != userId);

                if (!skillExists)
                {
                    return false;
                }

                bool userExists = await dbContext.Users
                    .AnyAsync(u => u.Id == userId);

                if (!userExists)
                {
                    return false;
                }

                if (await IsFavoriteAsync(skillId, userId))
                {
                    return false;
                }

                Favorite favorite = new Favorite
                {
                    SkillId = skillId,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.Favorites.Add(favorite);

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();

                dbContext.ChangeTracker.Clear();

                throw;
            }
        }

        public async Task<bool> RemoveAsync(
            int skillId, string userId)
        {
            int affectedRows = await dbContext.Favorites
                .Where(f =>
                    f.SkillId == skillId &&
                    f.UserId == userId)
                .ExecuteDeleteAsync();

            return affectedRows > 0;
        }

        public async Task<bool> IsFavoriteAsync(
            int skillId, string userId)
        {
            return await dbContext.Favorites
                .AsNoTracking()
                .AnyAsync(f =>
                    f.SkillId == skillId &&
                    f.UserId == userId &&
                    f.Skill.IsActive);
        }

        public async Task<int> GetCountAsync(string userId)
        {
            return await dbContext.Favorites
                .AsNoTracking()
                .CountAsync(f =>
                    f.UserId == userId &&
                    f.Skill.IsActive);
        }
    }
}