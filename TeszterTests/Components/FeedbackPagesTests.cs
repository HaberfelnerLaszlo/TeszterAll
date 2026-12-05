using System.Net;

using Bunit;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Extensions;
using TeszterLibrary.Services;
using TeszterLibrary.ViewModel;

using TeszterTests.Helpers;

using TeszterWeb.Components.Pages;
using TeszterWeb.Data;

namespace TeszterTests.Components
{
	/// <summary>
	/// Visszajelzések: a „Visszajelzéseim” oldal mutatja a választ és olvasottnak jelöli; a kezelőoldal nem adminnak
	/// nem kér le semmit; a túl sok beküldésre (429) érthető üzenet jön.
	/// </summary>
	public class FeedbackPagesTests : BunitContext
	{
		private readonly StubHttpHandler _http = new();
		private bool _admin;
		private int _unread = 1;

		private const string Mine = """
			[{"id":7,"userId":"a5000000-0000-0000-0000-0000000000a5","userName":"Anna","role":"Student","category":1,
			  "message":"Nem megy a mentés","screenshotUrl":"/uploads/0123456789abcdef0123456789abcdef.jpg","pageUrl":"https://x/home",
			  "pageTitle":"Kezdőlap","appVersion":"1.0.2","userAgent":"ua","viewport":"1280×720","createdAt":"2026-12-05T10:00:00",
			  "status":3,"reply":"Javítottuk, köszönjük!","repliedAt":"2026-12-05T12:00:00","replySeen":false}]
			""";

		public FeedbackPagesTests()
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
			Services.AddScoped<FeedbackService>();
			Services.AddScoped<GlobalData>();
			Services.AddSingleton(ToastRecorder.Create(out _));

			_http.Respond = request => (request.Method.Method, request.RequestUri!.PathAndQuery) switch
			{
				("GET", "/Feedback/Mine") => StubHttpHandler.Json(HttpStatusCode.OK, Mine),
				("GET", "/Feedback/Mine/Unread") => StubHttpHandler.Json(HttpStatusCode.OK, _unread.ToString()),
				("PUT", "/Feedback/Mine/Seen") => Seen(),
				("GET", "/Feedback/IsAdmin") => StubHttpHandler.Json(HttpStatusCode.OK, _admin ? "true" : "false"),
				("GET", "/Feedback?status=New") => StubHttpHandler.Json(HttpStatusCode.OK, Mine),
				("POST", "/Feedback") => StubHttpHandler.Json(HttpStatusCode.TooManyRequests, null),
				_ => StubHttpHandler.Json(HttpStatusCode.NotFound, null),
			};
		}

		private HttpResponseMessage Seen()
		{
			_unread = 0;
			return new HttpResponseMessage(HttpStatusCode.NoContent);
		}

		[Fact]
		public async Task My_feedback_shows_the_reply_and_marks_it_seen()
		{
			var service = Services.GetRequiredService<FeedbackService>();
			Assert.Equal(1, await service.RefreshUnreadAsync());

			var cut = Render<Visszajelzeseim>();

			await cut.WaitForAssertionAsync(() => Assert.Contains("Javítottuk, köszönjük!", cut.Markup), TimeSpan.FromSeconds(5));
			Assert.Contains("Nem megy a mentés", cut.Markup);
			Assert.Contains("Megoldva", cut.Markup);
			Assert.Contains("– új", cut.Markup);
			Assert.Contains("/uploads/0123456789abcdef0123456789abcdef.jpg", cut.Markup);
			Assert.Contains(_http.Requests, r => r.Method == "PUT" && r.Uri.EndsWith("/Feedback/Mine/Seen"));
			Assert.Equal(0, service.UnreadCount);
		}

		[Fact]
		public async Task The_admin_page_loads_nothing_for_non_admins()
		{
			var cut = Render<VisszajelzesKezelo>();

			await cut.WaitForAssertionAsync(() => Assert.Contains("nincs jogosultságod", cut.Markup), TimeSpan.FromSeconds(5));
			Assert.DoesNotContain(_http.Requests, r => r.Uri.Contains("/Feedback?") || r.Uri.EndsWith("/Feedback"));
		}

		[Fact]
		public async Task The_admin_page_lists_new_feedback_for_admins()
		{
			_admin = true;

			var cut = Render<VisszajelzesKezelo>();

			await cut.WaitForAssertionAsync(() => Assert.Contains("Nem megy a mentés", cut.Markup), TimeSpan.FromSeconds(5));
			Assert.Contains("Anna", cut.Markup);
			Assert.Contains("diák", cut.Markup);
			Assert.Contains("A beküldő még nem látta a választ.", cut.Markup);
		}

		[Fact]
		public async Task Too_many_submissions_give_a_readable_message()
		{
			var service = Services.GetRequiredService<FeedbackService>();

			var created = await service.SendAsync(new FeedbackCreateRequest { Message = "x" });

			Assert.Null(created);
			Assert.Contains("túl sok visszajelzés", service.ErrorMessage);
		}
	}
}
