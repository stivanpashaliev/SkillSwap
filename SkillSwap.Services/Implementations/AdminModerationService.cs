
using System.ComponentModel.DataAnnotations;
using System.Data;

using Microsoft.EntityFrameworkCore;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Admin;

namespace SkillSwap.Services.Implementations
{
    public class AdminModerationService
        : IAdminModerationService
    {
        private readonly ApplicationDbContext dbContext;

        public AdminModerationService(
            ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<IEnumerable<CategoryManagementViewModel>>
            GetCategoriesAsync()
        {
            return await dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryManagementViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    TotalSkills = c.Skills.Count(),
                    ActiveSkills = c.Skills.Count(s => s.IsActive)
                })
                .ToListAsync();
        }

        public async Task<CategoryFormModel?>
            GetCategoryForEditAsync(int id)
        {
            return await dbContext.Categories
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new CategoryFormModel
                {
                    Name = c.Name,
                    Description = c.Description
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> CreateCategoryAsync(
            CategoryFormModel model)
        {
            NormalizeAndValidate(model);

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            bool exists = await dbContext.Categories
                .AnyAsync(c => c.Name.ToUpper() ==
                               model.Name.ToUpper());

            if (exists)
            {
                throw new ValidationException(
                    "A category with this name already exists.");
            }

            var category = new Category
            {
                Name = model.Name,
                Description = model.Description
            };

            await dbContext.Categories.AddAsync(category);

            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            return category.Id;
        }

        public async Task<bool> EditCategoryAsync(
            int id, CategoryFormModel model)
        {
            NormalizeAndValidate(model);

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var category = await dbContext.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return false;
            }

            bool exists = await dbContext.Categories
                .AnyAsync(c => c.Id != id &&
                               c.Name.ToUpper() ==
                               model.Name.ToUpper());

            if (exists)
            {
                throw new ValidationException(
                    "A category with this name already exists.");
            }

            category.Name = model.Name;
            category.Description = model.Description;

            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            return true;
        }

        public async Task<IEnumerable<SkillManagementViewModel>>
            GetSkillsAsync()
        {
            return await dbContext.Skills
                .AsNoTracking()
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(s => new SkillManagementViewModel
                {
                    Id = s.Id,
                    Title = s.Title,
                    OwnerName = s.Owner.FullName,
                    CategoryName = s.Category.Name,
                    CreditCost = s.CreditCost,
                    IsActive = s.IsActive,
                    TotalBookings = s.Bookings.Count(),
                    CreatedAt = s.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> SetSkillStatusAsync(
            int id, bool isActive)
        {
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var skill = await dbContext.Skills
                .FirstOrDefaultAsync(s => s.Id == id);

            if (skill == null)
            {
                return false;
            }

            if (skill.IsActive == isActive)
            {
                await transaction.CommitAsync();

                return true;
            }

            if (!isActive)
            {
                bool hasUnfinishedBookings =
                    await dbContext.Bookings.AnyAsync(b =>
                        b.SkillId == id &&
                        (b.Status == BookingStatus.Pending ||
                         b.Status == BookingStatus.Confirmed));

                if (hasUnfinishedBookings)
                {
                    throw new ValidationException(
                        "This skill has unfinished bookings. " +
                        "Resolve them before deactivation.");
                }
            }

            skill.IsActive = isActive;

            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            return true;
        }

        private static void NormalizeAndValidate(
            CategoryFormModel model)
        {
            model.Name = model.Name?.Trim() ?? string.Empty;

            model.Description =
                string.IsNullOrWhiteSpace(model.Description)
                    ? null
                    : model.Description.Trim();

            Validator.ValidateObject(
                model,
                new ValidationContext(model),
                validateAllProperties: true);
        }
    }
}
