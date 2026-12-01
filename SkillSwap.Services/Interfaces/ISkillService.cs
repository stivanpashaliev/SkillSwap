using SkillSwap.Web.ViewModels.Skill;

namespace SkillSwap.Services.Interfaces
{
    public interface ISkillService
    {
        Task<SkillQueryModel> GetAllAsync(SkillQueryModel model);

        Task<SkillViewModel?> GetByIdAsync(int id);

        Task<IEnumerable<SkillViewModel>> GetMySkillsAsync(
            string userId);

        Task<IEnumerable<CategoryViewModel>> GetCategoriesAsync();

        Task<SkillFormModel?> GetForEditAsync(
            int id, string userId);

        Task<int> CreateAsync(
            SkillFormModel model, string userId);

        Task<bool> EditAsync(
            int id, SkillFormModel model, string userId);

        Task<bool> DeactivateAsync(
            int id, string userId);

        Task<bool> ExistsAsync(int id);

        Task<bool> IsOwnerAsync(int id, string userId);
    }
}