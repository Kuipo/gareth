using Gareth.Application.Operations;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AdminAccountEditorEndpoints
{
    public static IEndpointRouteBuilder MapAccountEditorAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet(AdminRoutes.AccountEditor, GetAsync).WithName("AdminAccountEditor");
        admin.MapPut(AdminRoutes.AccountEditor, UpdateAsync).WithName("AdminUpdateAccount");

        return admin;
    }

    private static async Task<IResult> GetAsync(string userId, IAccountEditorService accountEditorService)
    {
        var account = await accountEditorService.GetAsync(userId);

        return TypedResults.Ok(account.ToDetails());
    }

    private static async Task<IResult> UpdateAsync(string userId, AccountUpdate update, IAccountEditorService accountEditorService)
    {
        var account = await accountEditorService.UpdateAsync(userId, update.ToEdit());

        return TypedResults.Ok(account.ToDetails());
    }
}
