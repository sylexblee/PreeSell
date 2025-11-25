using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace Application.Web.Authentication;

public class UserAuthenticationProvider
    : ServerAuthenticationStateProvider
{
    public override async Task<AuthenticationState>
        GetAuthenticationStateAsync()
    {
        var authState = await base.GetAuthenticationStateAsync();
        return authState;
    }
}