using ApexCharts;

using Blazored.TextEditor;

using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.EntityFrameworkCore;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;

using Plk.Blazor.DragDrop;

using Microsoft.Extensions.DependencyInjection.Extensions;
using TeszterLibrary;
using TeszterLibrary.Extensions;
using TeszterLibrary.Services;
using TeszterLibrary.Services.Feladat;
using TeszterLibrary.Services.Images;

using TeszterWeb.Components;
using TeszterWeb.Data;
using TeszterWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// Bejelentkezés (Entra ID) + tokenszerzés. A Graph scope-jait a bejelentkezéskor engedélyeztetjük; a TeszterApi
// tokenjét a TeszterApiService kéri kérésenként (IAuthorizationHeaderProvider). Lásd AuthSetup.InitialScopes.
builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"))
    .EnableTokenAcquisitionToCallDownstreamApi(AuthSetup.InitialScopes(builder.Configuration))
    .AddMicrosoftGraph(builder.Configuration.GetSection("MicrosoftGraph"))
    .AddDistributedTokenCaches();
// A token-gyorsítótár fájlban, titkosítva (App_Data/tokencache): a web újraindítása után is megvan a bejelentkezett
// felhasználó tokenje. Régen memóriában volt, így újraindításkor a süti élt, de minden API-hívás "user_null"-lal elhasalt.
builder.Services.AddFileTokenCacheStore(builder.Configuration, builder.Environment);
// Ha mégsincs token (lejárt, törölték a gyorsítótárat), az API-kliensek egy helyen indítják az újrabejelentkezést.
builder.Services.AddScoped<IApiAuthenticationChallenge, ConsentHandlerChallenge>();
builder.Services.AddExceptionHandler<MsalUiRequiredExceptionHandler>();   // az UseExceptionHandler előbb ezt kérdezi, utána az /Error jön
// FIGYELEM: NE kapcsold be a FallbackPolicy-t (options.FallbackPolicy = options.DefaultPolicy)!
// Akkor a Blazor-infrastruktúra (_framework/blazor.web.js, _blazor hub) is belépést kérne, és a
// nyilvános Index oldal nem lenne interaktív. A védelem helyette oldalszinten van:
// Components/Pages/_Imports.razor ([Authorize]) + mappánként szerepkör (Teacher/, Student/, Feladat/),
// a nyilvános oldalak pedig [AllowAnonymous]-t kapnak (Index, Error).
// A helyi nyilvántartás (a kezdőlap csoportlistájának nevei) SQLite-fájlban (App_Data/localdb, Dockerben kötet). Régen
// memóriában volt: a web újraindítása után a bejelentkezés nélküli kezdőlapon nem volt választható csoport, amíg egy
// tanár meg nem nyitotta az "Osztálynak" oldalt. Gyártó: Blazor Serveren műveletenként új DbContext (lásd GroupsService).
var localDbPath = builder.Configuration["LocalDb:Path"] is { Length: > 0 } configuredLocalDb
    ? configuredLocalDb
    : Path.Combine(builder.Environment.ContentRootPath, "App_Data", "localdb", "teszter-local.db");
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(localDbPath))!);
builder.Services.AddDbContextFactory<TeszterLocalDB>(opt => opt.UseSqlite($"Data Source={localDbPath}"));
builder.Services.AddControllersWithViews()
    .AddMicrosoftIdentityUI();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddMicrosoftIdentityConsentHandler()
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 4 * 1024 * 1024);   // a szerkesztő a base64 képekkel együtt küldi a HTML-t; a képkorlát: Uploads:MaxImageBytes (2 MB)
builder.Services.AddHttpClient();
builder.Services.AddBlazorDragDrop();
builder.Services.AddFluentUIComponents(config =>
{
    // v4 → v5: a FluentStack alapértelmezett 10px-es térköze és a FluentGrid 3-as Spacing-je megszűnt; a régi kinézetért visszaállítjuk.
    config.DefaultValues.For<FluentStack>().Set(p => p.HorizontalGap, "10px");
    config.DefaultValues.For<FluentStack>().Set(p => p.VerticalGap, "10px");
    config.DefaultValues.For<FluentGrid>().Set(p => p.Spacing, 3);
    config.Toast.MaxToastCount = 10;
    config.Toast.Position = ToastPosition.BottomEnd;
});
builder.Services.AddScoped<IToastService, FluentToastService>();   // v5-ben nincs IToastService: saját adapter az INotificationService fölé
builder.Services.AddApexCharts();
builder.Services.TryAddSingleton(TimeProvider.System);   // az órai nézet idejét tesztben lecserélhetjük
builder.Services.AddImageStorage(builder.Configuration);   // képfeltöltés: ellenőrzés + tárolás (App_Data/uploads)
builder.Services.AddTeszterApiClients();   // TeszterApiService + FeladatApiService + nevesített HttpClient-ek
builder.Services.AddScoped<TanuloService>();
builder.Services.AddScoped<EduUserServices>();
builder.Services.AddScoped<TestServices>();
builder.Services.AddScoped<QuestionServices>();
builder.Services.AddScoped<SubjectServices>();
builder.Services.AddScoped<SectionServices>();
builder.Services.AddScoped<TestUserServices>();
builder.Services.AddScoped<TestQuestionServices>();
builder.Services.AddScoped<TestQuestionUserServices>();
builder.Services.AddScoped<MathService>();
builder.Services.AddScoped<FeedbackService>();   // visszajelzések a fejlécből (TeszterData: Feedback); áramkörönként az olvasatlan válaszok száma
builder.Services.AddScoped<ClientSignalsTracker>();   // kliensoldali jelek a gyakorláshoz (csak számok; TeszterLibrary/wwwroot/JS/clientSignals.js)
builder.Services.AddScoped<PontServices>();
builder.Services.AddScoped<GroupsService>();
builder.Services.AddScoped<TestLoader>();   // a tesztoldalak az URL-beli azonosító alapján töltenek (nem GlobalData-ból)
builder.Services.AddScoped<TestPublishService>();   // közzététel: a varázsló és a piszkozat-közzététel közös útja
builder.Services.AddScoped<PageHistoryState>();
builder.Services.AddScoped<TeszterWeb.Services.ClassResultState>();   // a /ClassResult lap választásai visszalépés után is megmaradnak
builder.Services.AddScoped<GraphService>();
builder.Services.AddScoped<GlobalData>();
builder.Services.AddScoped<FolderData>();

var app = builder.Build();
// A helyi SQLite-adatbázis táblái (egy egyszerű gyorsítótár-tábla: migráció helyett elég a létrehozás, ha hiányzik).
using (var localDb = app.Services.GetRequiredService<IDbContextFactory<TeszterLocalDB>>().CreateDbContext())
{
    localDb.Database.EnsureCreated();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);   // MSAL-interakció: MsalUiRequiredExceptionHandler
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();
app.UseStaticFiles();
app.MapImageUploads();   // GET /uploads/{fájl} – csak bejelentkezett felhasználónak
app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();