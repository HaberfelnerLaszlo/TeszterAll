using Microsoft.Identity.Client;

namespace TeszterLibrary.Services
{
    /// <summary>
    /// Ha egy API-híváshoz nem kapunk tokent, mert a felhasználónak újra be kell jelentkeznie (pl. a web újraindítása
    /// után üres a token-gyorsítótár: MSAL "user_null"), ez indítja az újrabejelentkezést. A webprojekt adja
    /// (TeszterWeb: ConsentHandlerChallenge); nélküle a hívás csak hibaüzenetet ad, mint régen.
    /// </summary>
    public interface IApiAuthenticationChallenge
    {
        /// <summary>
        /// Elindítja az újrabejelentkezést; igaz, ha sikerült. Szándékosan dobhat (statikus előrenderelésnél a
        /// NavigationManager így irányít át) – a hívó ezt nem nyelheti el.
        /// </summary>
        bool TryChallenge(Exception exception);
    }

    public static class AuthenticationChallenge
    {
        /// <summary>Igaz, ha a kivétel (vagy a belső kivételei) szerint a felhasználónak újra be kell jelentkeznie.</summary>
        public static bool IsRequired(Exception? exception)
        {
            for (var e = exception; e is not null; e = e.InnerException)
            {
                if (e is MsalUiRequiredException)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
