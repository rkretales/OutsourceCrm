using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Staff cost is margin information: only rates.view can see or change it.</summary>
internal static class StaffCost
{
    public static async Task<bool> CanSeeAsync(UserAccess access, CancellationToken ct) => (await access.GetAsync(ct)).Has(Permissions.RatesView);

    public static async Task EnsureCanSetAsync(UserAccess access, CancellationToken ct)
    {
        if (!await CanSeeAsync(access, ct))
        {
            throw new AccessDeniedException("Setting staff cost needs permission to see rates.");
        }
    }
}
