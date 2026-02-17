namespace PCCare.Services;

public interface IAdminService
{
    bool IsAdministrator();
    bool RelaunchAsAdministrator();
}
