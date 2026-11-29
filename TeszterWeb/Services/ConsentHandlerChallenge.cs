using Microsoft.Identity.Web;

using TeszterLibrary.Services;

namespace TeszterWeb.Services
{
    /// <summary>
    /// Az API-kliensek (ApiClientBase) újrabejelentkeztetője: a Microsoft.Identity.Web ConsentHandlerét hívja, ami
    /// a /MicrosoftIdentity/Account/Challenge oldalra irányít (teljes oldalbetöltéssel), onnan pedig az Entra ID
    /// – meglévő munkamenetnél általában kérdés nélkül – visszaküld ugyanarra az oldalra, friss tokennel.
    /// Így az oldalaknak nem kell egyenként elkapniuk a MicrosoftIdentityWebChallengeUserException-t.
    /// </summary>
    public sealed class ConsentHandlerChallenge(
        MicrosoftIdentityConsentAndConditionalAccessHandler consentHandler,
        ILogger<ConsentHandlerChallenge> logger) : IApiAuthenticationChallenge
    {
        public bool TryChallenge(Exception exception)
        {
            var challenge = Find(exception);
            if (challenge is null)
            {
                return false;
            }

            try
            {
                consentHandler.HandleException(challenge);
                return true;
            }
            catch (Exception e) when (ReferenceEquals(e, challenge))
            {
                // A ConsentHandler a kapott kivételt dobja vissza, ha újrabejelentkezéssel nem oldható meg
                // (pl. hiányzó rendszergazdai engedély). Ilyenkor marad a hibaüzenet; minden más (pl. a
                // NavigationException előrenderelésnél) továbbmegy, mert az maga az átirányítás.
                logger.LogWarning(e, "A tokenhiba újrabejelentkezéssel nem oldható meg.");
                return false;
            }
        }

        private static MicrosoftIdentityWebChallengeUserException? Find(Exception? exception)
        {
            for (var e = exception; e is not null; e = e.InnerException)
            {
                if (e is MicrosoftIdentityWebChallengeUserException challenge)
                {
                    return challenge;
                }
            }
            return null;
        }
    }
}
