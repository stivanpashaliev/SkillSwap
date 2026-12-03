
using SkillSwap.Web.ViewModels.Admin;

namespace SkillSwap.Services.Interfaces
{
    public interface IAdminService
    {
        Task<DashboardViewModel> GetDashboardAsync();
    }
}
