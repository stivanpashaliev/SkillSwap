using SkillSwap.Web.ViewModels.Admin;

namespace SkillSwap.Services.Interfaces
{
    public interface IAdminModerationService
    {
        Task<IEnumerable<CategoryManagementViewModel>>
            GetCategoriesAsync();

        Task<CategoryFormModel?> GetCategoryForEditAsync(int id);

        Task<int> CreateCategoryAsync(CategoryFormModel model);

        Task<bool> EditCategoryAsync(
            int id, CategoryFormModel model);

        Task<IEnumerable<SkillManagementViewModel>>
            GetSkillsAsync();

        Task<bool> SetSkillStatusAsync(
            int id, bool isActive);
    }
}