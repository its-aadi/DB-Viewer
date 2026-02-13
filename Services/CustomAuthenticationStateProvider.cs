using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace DatabaseViewer.Services;

public class CustomAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CustomAuthenticationStateProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        // Always return authenticated state - no authentication required
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, "Anonymous User")
        }, "anonymous");
        
        var user = new ClaimsPrincipal(identity);
        return Task.FromResult(new AuthenticationState(user));
    }
}

