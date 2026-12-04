using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Skill;
using static SkillSwap.Common.EntityValidationConstants.Skill;

namespace SkillSwap.Services.Implementations
{
    public class SkillService : ISkillService
    {
        private readonly ApplicationDbContext dbContext;

        public SkillService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        private static readonly Expression<Func<Skill, SkillViewModel>>
            SkillProjection = s => new SkillViewModel
            {
                Id = s.Id,
                Title = s.Title,
                Description = s.Description,
                Level = s.Level.ToString(),
                CreditCost = s.CreditCost,
                DurationMinutes = s.DurationMinutes,
                CategoryName = s.Category.Name,
                OwnerId = s.OwnerId,
                OwnerName = s.Owner.FullName,
                IsActive = s.IsActive,
                CreatedAt = s.CreatedAt
            };

        public async Task<SkillQueryModel> GetAllAsync(
            SkillQueryModel model)
        {
            Validator.ValidateObject(
                model,
                new ValidationContext(model),
                validateAllProperties: true);

            IQueryable<Skill> query = dbContext.Skills
                .AsNoTracking()
                .Where(s => s.IsActive);

            if (!string.IsNullOrWhiteSpace(model.SearchTerm))
            {
                string searchTerm = model.SearchTerm.Trim();

                query = query.Where(s =>
                    s.Title.Contains(searchTerm) ||
                    s.Description.Contains(searchTerm));
            }

            if (model.CategoryId.HasValue)
            {
                query = query.Where(s =>
                    s.CategoryId == model.CategoryId.Value);
            }

            if (model.Level.HasValue &&
                Enum.IsDefined(
                    typeof(SkillLevel), model.Level.Value))
            {
                SkillLevel level = (SkillLevel)model.Level.Value;

                query = query.Where(s => s.Level == level);
            }

            model.SkillsPerPage = Math.Clamp(
                model.SkillsPerPage, 1, MaxSkillsPerPage);

            model.TotalSkillsCount = await query.CountAsync();

            int totalPages = Math.Max(1, (int)Math.Ceiling(
                model.TotalSkillsCount /
                (double)model.SkillsPerPage));

            model.CurrentPage = Math.Clamp(
                model.CurrentPage, 1, totalPages);

            model.Skills = await query
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Skip((model.CurrentPage - 1) *
                    model.SkillsPerPage)
                .Take(model.SkillsPerPage)
                .Select(SkillProjection)
                .ToListAsync();

            model.Categories = await GetCategoriesAsync();

            return model;
        }

        public async Task<SkillViewModel?> GetByIdAsync(int id)
        {
            return await dbContext.Skills
                .AsNoTracking()
                .Where(s => s.Id == id && s.IsActive)
                .Select(SkillProjection)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<SkillViewModel>>
            GetMySkillsAsync(string userId)
        {
            return await dbContext.Skills
                .AsNoTracking()
                .Where(s => s.OwnerId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(SkillProjection)
                .ToListAsync();
        }

        public async Task<IEnumerable<CategoryViewModel>>
            GetCategoriesAsync()
        {
            return await dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();
        }

        public async Task<SkillFormModel?> GetForEditAsync(
            int id, string userId)
        {
            SkillFormModel? model = await dbContext.Skills
                .AsNoTracking()
                .Where(s => s.Id == id &&
                            s.OwnerId == userId &&
                            s.IsActive)
                .Select(s => new SkillFormModel
                {
                    Title = s.Title,
                    Description = s.Description,
                    Level = (int)s.Level,
                    CreditCost = s.CreditCost,
                    DurationMinutes = s.DurationMinutes,
                    CategoryId = s.CategoryId
                })
                .FirstOrDefaultAsync();

            if (model != null)
            {
                model.Categories = await GetCategoriesAsync();
            }

            return model;
        }

        public async Task<int> CreateAsync(
            SkillFormModel model, string userId)
        {
            await ValidateModelAsync(model);

            bool userExists = await dbContext.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
            {
                throw new InvalidOperationException(
                    "The specified user does not exist.");
            }

            Skill skill = new Skill
            {
                Title = model.Title,
                Description = model.Description,
                Level = (SkillLevel)model.Level,
                CreditCost = model.CreditCost,
                DurationMinutes = model.DurationMinutes,
                CategoryId = model.CategoryId,
                OwnerId = userId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.Skills.AddAsync(skill);
            await dbContext.SaveChangesAsync();

            return skill.Id;
        }

        public async Task<bool> EditAsync(
            int id, SkillFormModel model, string userId)
        {
            Skill? skill = await dbContext.Skills
                .FirstOrDefaultAsync(s =>
                    s.Id == id &&
                    s.OwnerId == userId &&
                    s.IsActive);

            if (skill == null)
            {
                return false;
            }

            await ValidateModelAsync(model);

            skill.Title = model.Title;
            skill.Description = model.Description;
            skill.Level = (SkillLevel)model.Level;
            skill.CreditCost = model.CreditCost;
            skill.DurationMinutes = model.DurationMinutes;
            skill.CategoryId = model.CategoryId;

            await dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeactivateAsync(
            int id, string userId)
        {
            Skill? skill = await dbContext.Skills
                .FirstOrDefaultAsync(s =>
                    s.Id == id &&
                    s.OwnerId == userId &&
                    s.IsActive);

            if (skill == null)
            {
                return false;
            }

            skill.IsActive = false;

            await dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await dbContext.Skills
                .AnyAsync(s => s.Id == id && s.IsActive);
        }

        public async Task<bool> IsOwnerAsync(
            int id, string userId)
        {
            return await dbContext.Skills
                .AnyAsync(s =>
                    s.Id == id &&
                    s.OwnerId == userId);
        }

        private async Task ValidateModelAsync(
            SkillFormModel model)
        {
            model.Title = model.Title?.Trim() ?? string.Empty;

            model.Description =
                model.Description?.Trim() ?? string.Empty;

            Validator.ValidateObject(
                model,
                new ValidationContext(model),
                validateAllProperties: true);

            if (!Enum.IsDefined(
                typeof(SkillLevel), model.Level))
            {
                throw new ValidationException(
                    "Invalid skill level.");
            }

            bool categoryExists = await dbContext.Categories
                .AnyAsync(c => c.Id == model.CategoryId);

            if (!categoryExists)
            {
                throw new ValidationException(
                    "The selected category does not exist.");
            }
        }
    }
}