using System.Security.Claims;
using DbAccess.Classifieds.Context;
using Interactions.Classifieds.Users.Commands;
using Interactions.Classifieds.Users.Queries;
using Interactions.Classifieds.Users.Queries.Dto;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Application.Web.Authentication;

public class UserProfileService : IDisposable
{
    private PrivateUserProfileDto? profile;

    private readonly AuthenticationStateProvider authenticationStateProvider;
    private readonly IDbContextFactory<ClassifiedsContext> dbContextFactory;


    public UserProfileService(IDbContextFactory<ClassifiedsContext> factory,
                              AuthenticationStateProvider auth)
    {
        dbContextFactory = factory;
        authenticationStateProvider = auth;
        authenticationStateProvider.AuthenticationStateChanged
            += this.AuthStateChanged;
    }

    public async Task SyncUserProfile(ClaimsIdentity? identity)
    {
        if (identity == null) return;
        await using var context = await dbContextFactory.CreateDbContextAsync();
        var command = new SynchronizeUserProfileCommand(context);
        await command.Execute(PrepareUserProfileArgs(identity));
    }

    private SynchronizeUserProfileArgs PrepareUserProfileArgs(
        ClaimsIdentity identity)
    {
        bool.TryParse(
            identity.FindFirst("admin")
                   ?.Value
         ?? "false",
            out var isAdmin);

        return new SynchronizeUserProfileArgs(
            identity.FindFirst("preferred_username")
                   ?.Value
         ?? "",
            identity.FindFirst("given_name")
                   ?.Value
         ?? "",
            identity.FindFirst("family_name")
                   ?.Value
         ?? "",
            identity.FindFirst("email")
                   ?.Value
         ?? "",
            isAdmin,
            identity.FindFirst("sub")
                   ?.Value
         ?? "",
            "PreeSell");
    }

    public async ValueTask<PrivateUserProfileDto?> FetchPrivateUserProfile()
    {
        if (profile == null)
        {
            await FetchPrivateUserProfile(
                await authenticationStateProvider
                   .GetAuthenticationStateAsync());
        }

        return profile;
    }


    private async ValueTask FetchPrivateUserProfile(AuthenticationState state)
    {
        if (state.User.Identity is not ClaimsIdentity
                                       {
                                           IsAuthenticated: true
                                       } identity) return;

        var providerId = identity.FindFirst("sub")
                                ?.Value;

        if (string.IsNullOrWhiteSpace(providerId)) return;

        await using var context = await dbContextFactory.CreateDbContextAsync();
        var query = new FetchPrivateUserProfileByIdQuery(context);
        profile = await query.Execute(
                      new FetchPrivateUserProfileByIdArgs(providerId));
    }

    private async void AuthStateChanged(Task<AuthenticationState> task)
        => await FetchPrivateUserProfile(await task);

    public void Dispose()
        => authenticationStateProvider.AuthenticationStateChanged
               -= this.AuthStateChanged;
}