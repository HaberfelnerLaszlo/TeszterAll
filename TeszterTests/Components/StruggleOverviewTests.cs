using System.Net;
using System.Reflection;

using Bunit;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Extensions;
using TeszterLibrary.Services;

using TeszterTests.Helpers;

using TeszterWeb.Components.Pages.Teacher;

namespace TeszterTests.Components
{
	/// <summary>Az „Elakadt tanulók” oldal: név és álnév együtt, érthető jelzésnevek, álnév feloldása.</summary>
	public class StruggleOverviewTests : BunitContext
	{
		private readonly StubHttpHandler _http = new();

		public StruggleOverviewTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
			Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ApiUrl"] = "https://api.test",
				["TeszterApi:BaseUrl"] = "api://abc",
				["TeszterApi:Scopes:0"] = "access_as_user",
			}).Build());
			Services.AddTeszterApiClients();
			Services.AddHttpClient(TeszterApiService.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => _http);
			Services.AddScoped(_ => FakeAuthorizationHeaderProvider.Create("tok"));
			Services.AddScoped<MathService>();
			Services.AddSingleton(ToastRecorder.Create(out _));

			_http.Respond = request => request.RequestUri!.AbsolutePath switch
			{
				"/Math/Leaderboard" => StubHttpHandler.Json(HttpStatusCode.OK, """[{"id":"7a","name":"7.a"}]"""),
				"/Struggle" => StubHttpHandler.Json(HttpStatusCode.OK, """
					{"from":"2026-11-15T10:00:00","to":"2026-11-29T10:00:00","classes":[
					 {"classId":"7a","className":"7.a","studentCount":24,"students":[
					  {"studentId":"a5000000-0000-0000-0000-0000000000a5","name":"Anna","pseudonym":"T-ABC234","severity":2,"signals":[
					   {"kind":"RepeatedBack","severity":2,"topic":"Törtek összeadása","detail":"3 visszaesés ebből a témából.","taskId":7},
					   {"kind":"LowPracticeTest","severity":1,"topic":"Törtek gyakorló","detail":"Legjobb eredmény 42% (2 próbálkozás).","testId":3}]}]},
					 {"classId":"7b","className":"7.b nyugodt","studentCount":20,"students":[]},
					 {"classId":"8a","className":"8.a nyugodt","studentCount":22,"students":[]}]}
					"""),
				"/Struggle/Resolve/T-ABC234" => StubHttpHandler.Json(HttpStatusCode.OK,
					"""{"studentId":"a5000000-0000-0000-0000-0000000000a5","name":"Anna","pseudonym":"T-ABC234","severity":0,"signals":[]}"""),
				_ => StubHttpHandler.Json(HttpStatusCode.NotFound, null),
			};
		}

		[Fact]
		public async Task Shows_names_pseudonyms_and_readable_signals()
		{
			var cut = Render<StruggleOverview>();
			await cut.WaitForAssertionAsync(() => Assert.Contains("T-ABC234", cut.Markup), TimeSpan.FromSeconds(5));
			Assert.Contains("Anna", cut.Markup);
			Assert.Contains("Kritikus", cut.Markup);
			Assert.Contains("Ismételt visszaesés", cut.Markup);
			Assert.Contains("Gyenge gyakorló teszt", cut.Markup);
			Assert.Contains(_http.Requests, r => r.Uri.Contains("/Struggle?days=14"));

			// Összes csoport nézetben a jelzés nélküli csoportok nem foglalnak helyet, csak egy összesítő sor.
			Assert.DoesNotContain("7.b nyugodt", cut.Markup);
			Assert.DoesNotContain("8.a nyugodt", cut.Markup);
			Assert.Contains("További 2 csoportban nincs elakadt tanuló.", cut.Markup);
		}

		[Fact]
		public async Task Resolves_a_pseudonym_from_the_ai_report()
		{
			var cut = Render<StruggleOverview>();
			typeof(StruggleOverview).GetField("pseudonym", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(cut.Instance, "T-ABC234");
			await cut.InvokeAsync(() => (Task)typeof(StruggleOverview).GetMethod("Resolve", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(cut.Instance, null)!);
			cut.Render();
			Assert.Contains("= Anna", cut.Markup);
		}
	}
}
