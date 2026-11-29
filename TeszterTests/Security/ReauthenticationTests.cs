using System.Net;
using System.Security.Claims;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;

using TeszterLibrary.Services;

using TeszterTests.Helpers;

using TeszterWeb.Services;

namespace TeszterTests.Security
{
    /// <summary>
    /// Ha nincs token az API-híváshoz (pl. újraindítás után üres a gyorsítótár), a felhasználót EGY helyen küldjük újra
    /// bejelentkezni. Régen az ApiClientBase általános catch-ága elnyelte a kivételt: az oldal üres maradt, és a
    /// felhasználónak magának kellett ki- és bejelentkeznie.
    /// </summary>
    public class ReauthenticationTests
    {
        private static MicrosoftIdentityWebChallengeUserException EmptyTokenCache()
            => new(new MsalUiRequiredException(MsalError.UserNullError, "No account or login hint was passed to the AcquireTokenSilent call."),
                   ["api://abc/access_as_user"]);

        private sealed class RecordingChallenge(Exception? throwOnChallenge = null) : IApiAuthenticationChallenge
        {
            public List<Exception> Challenged { get; } = [];

            public bool TryChallenge(Exception exception)
            {
                Challenged.Add(exception);
                if (throwOnChallenge is not null) throw throwOnChallenge;
                return true;
            }
        }

        private static (TeszterApiService Api, ApiTestHost Host) ApiWithoutToken(ApiTestHost host, IApiAuthenticationChallenge? challenge)
        {
            var args = challenge is null
                ? new object[] { FakeAuthorizationHeaderProvider.Failing(EmptyTokenCache()) }
                : [FakeAuthorizationHeaderProvider.Failing(EmptyTokenCache()), challenge];
            return (ActivatorUtilities.CreateInstance<TeszterApiService>(host.Services, args), host);
        }

        [Fact]
        public async Task A_missing_token_starts_sign_in_instead_of_calling_the_api()
        {
            using var host = new ApiTestHost();
            var challenge = new RecordingChallenge();
            var (api, _) = ApiWithoutToken(host, challenge);

            var result = await api.Get<List<int>>("Question");

            Assert.Null(result);
            Assert.IsType<MicrosoftIdentityWebChallengeUserException>(Assert.Single(challenge.Challenged));
            Assert.Equal(ApiClientBase.SignInRequiredMessage, api.ErrorMessage);
            Assert.Empty(host.Handler.Requests);
        }

        [Fact]
        public async Task Without_a_challenge_service_the_page_gets_a_clear_message()
        {
            using var host = new ApiTestHost();
            var (api, _) = ApiWithoutToken(host, challenge: null);

            Assert.Null(await api.Get<List<int>>("Question"));
            Assert.Equal(ApiClientBase.SignInRequiredMessage, api.ErrorMessage);
        }

        [Fact]
        public async Task The_redirect_thrown_during_prerendering_is_not_swallowed()
        {
            using var host = new ApiTestHost();
            var redirect = new NavigationException("https://web.test/MicrosoftIdentity/Account/Challenge");
            var (api, _) = ApiWithoutToken(host, new RecordingChallenge(throwOnChallenge: redirect));

            var thrown = await Assert.ThrowsAsync<NavigationException>(() => api.Get<List<int>>("Question"));
            Assert.Same(redirect, thrown);
        }

        [Fact]
        public async Task Anonymous_endpoints_and_other_errors_are_unaffected()
        {
            using var host = new ApiTestHost();
            var challenge = new RecordingChallenge();
            var (api, _) = ApiWithoutToken(host, challenge);
            host.Handler.RespondWith(HttpStatusCode.InternalServerError, "hiba");

            await api.Get<List<int>>("Math/Groups");   // névtelen: tokent sem kér

            Assert.Empty(challenge.Challenged);
            Assert.StartsWith("500", api.ErrorMessage);
        }

        [Fact]
        public async Task The_registered_challenge_service_is_injected_into_the_api_client()
        {
            var challenge = new RecordingChallenge();
            using var host = new ApiTestHost(services: s =>
            {
                s.AddScoped(_ => FakeAuthorizationHeaderProvider.Failing(EmptyTokenCache()));
                s.AddScoped<IApiAuthenticationChallenge>(_ => challenge);
            });

            await host.Api.Get<List<int>>("Question");   // a valódi DI-regisztráció (AddTeszterApiClients)

            Assert.Single(challenge.Challenged);
        }

        // --- ConsentHandlerChallenge: a valódi Microsoft.Identity.Web ConsentHandlerrel ---

        private sealed class RecordingNavigationManager : NavigationManager
        {
            public RecordingNavigationManager() => Initialize("https://web.test/", "https://web.test/teacher/results?class=8a");
            public List<(string Uri, bool ForceLoad)> Navigations { get; } = [];
            protected override void NavigateToCore(string uri, NavigationOptions options) => Navigations.Add((uri, options.ForceLoad));
        }

        private static ClaimsPrincipal Teacher() => new(new ClaimsIdentity(
            [new Claim("preferred_username", "tanar@iskola.hu"), new Claim("tid", "t"), new Claim("oid", "o")], "test"));

        // A Program.cs regisztrációja (AddMicrosoftIdentityConsentHandler + ConsentHandlerChallenge), egy kérés hatókörében.
        private static IServiceProvider WebServices(HttpContext? httpContext = null, Action<IServiceCollection>? configure = null)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddRazorComponents().AddInteractiveServerComponents().AddMicrosoftIdentityConsentHandler();
            services.AddScoped<IApiAuthenticationChallenge, ConsentHandlerChallenge>();
            services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = httpContext });
            configure?.Invoke(services);
            return services.BuildServiceProvider().CreateScope().ServiceProvider;
        }

        private sealed class SignedIn(ClaimsPrincipal user) : AuthenticationStateProvider
        {
            public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(user));
        }

        [Fact]
        public async Task In_a_circuit_an_empty_token_cache_reloads_the_page_through_the_sign_in_challenge()
        {
            var navigation = new RecordingNavigationManager();
            var services = WebServices(configure: s =>
            {
                s.AddSingleton<NavigationManager>(navigation);
                s.AddSingleton<AuthenticationStateProvider>(new SignedIn(Teacher()));
            });
            // A circuit nyitásakor a Microsoft.Identity.Web CircuitHandlere tölti fel a ConsentHandlert (felhasználó, navigáció).
            foreach (var handler in services.GetServices<CircuitHandler>())
            {
                await handler.OnCircuitOpenedAsync(null!, CancellationToken.None);
            }

            Assert.True(services.GetRequiredService<IApiAuthenticationChallenge>().TryChallenge(new HttpRequestException("API", EmptyTokenCache())));

            var (uri, forceLoad) = Assert.Single(navigation.Navigations);
            Assert.True(forceLoad);   // teljes oldalbetöltés: kilép a circuitből, a szerver indítja az OIDC-t
            Assert.Contains("/MicrosoftIdentity/Account/Challenge", uri);
            Assert.Contains("redirectUri=https://web.test/teacher/results?class=8a&", uri);   // utána ugyanide tér vissza
            Assert.Contains("loginHint=tanar@iskola.hu", uri);   // fiókválasztás nélkül
        }

        [Fact]
        public void During_prerendering_an_empty_token_cache_redirects_the_response_to_the_sign_in_challenge()
        {
            var httpContext = new DefaultHttpContext { User = Teacher() };
            httpContext.Request.Scheme = "https";
            httpContext.Request.Host = new HostString("web.test");
            httpContext.Request.Path = "/teacher/results";
            var services = WebServices(httpContext);

            Assert.True(services.GetRequiredService<IApiAuthenticationChallenge>().TryChallenge(EmptyTokenCache()));

            Assert.Equal(StatusCodes.Status302Found, httpContext.Response.StatusCode);
            Assert.Contains("/MicrosoftIdentity/Account/Challenge", httpContext.Response.Headers.Location.ToString());
        }

        [Fact]
        public void Errors_that_sign_in_cannot_fix_are_left_to_the_caller()
        {
            var httpContext = new DefaultHttpContext { User = Teacher() };
            var challenge = WebServices(httpContext).GetRequiredService<IApiAuthenticationChallenge>();

            Assert.False(challenge.TryChallenge(new InvalidOperationException("más hiba")));
            Assert.False(challenge.TryChallenge(new MicrosoftIdentityWebChallengeUserException(
                new MsalUiRequiredException("consent_required", "rendszergazdai engedély kell"), ["api://abc/x"])));
            Assert.Equal(StatusCodes.Status200OK, httpContext.Response.StatusCode);
        }
    }
}
