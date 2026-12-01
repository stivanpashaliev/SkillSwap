using SkillSwap.Web.ViewModels.Skill;

namespace SkillSwap.Services.Interfaces
{
    public interface IFavoriteService
    {
        Task<IEnumerable<SkillViewModel>>
            GetMyFavoritesAsync(string userId);

        Task<bool> AddAsync(int skillId, string userId);

        Task<bool> RemoveAsync(int skillId, string userId);

        Task<bool> IsFavoriteAsync(int skillId, string userId);

        Task<int> GetCountAsync(string userId);
    }
}