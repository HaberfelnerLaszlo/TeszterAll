using System.Net;
using System.Text.Json;

using Bunit;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.Teszt;
using TeszterLibrary.Extensions;
using TeszterLibrary.Model;
using TeszterLibrary.Services;
using TeszterLibrary.Services.Images;

using TeszterTests.Helpers;

namespace TeszterTests.Components
{
	/// <summary>
	/// Az AI által rajzolt ábrák (beágyazott data:image) jóváhagyáskor a képtárba kerülnek, a „képre vár” piszkozat nem
	/// hagyható jóvá, és a kérdésbank állapot szerint szűrhető.
	/// </summary>
	public sealed class DraftFigureTests : BunitContext
	{
		private readonly StubHttpHandler _http = new();
		private readonly TestStorage _storage = new();
		private static readonly Guid Id = Guid.NewGuid();
		private static readonly string Png = TestImages.DataUri("image/png", TestImages.Png());

		public DraftFigureTests()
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
			Services.AddSingleton<IImageStorage>(_storage.Storage);
			Services.AddScoped<QuestionServices>();
			Services.AddSingleton(ToastRecorder.Create(out _));
		}

		protected override void Dispose(bool disposing)
		{
			_storage.Dispose();
			base.Dispose(disposing);
		}

		private static string DraftJson(string text, string answer = "jó") => JsonSerializer.Serialize(new
		{
			id = Id, qType = "SC", subject = "Matematika", title = "Törtek", text, status = 1, origin = "ai",
			answers = new object[] { new { id = 11, text = answer, right = true, sequence = 1 }, new { id = 12, text = "rossz", sequence = 2 } },
			helpers = new object[] { new { id = 21, text = "Nézd meg az ábrát.", sequence = 1 } },
		});

		/// <summary>A szerver: a kérdés lekérése, a módosítás visszhangja és a jóváhagyás.</summary>
		private void Server(string draftJson)
		{
			_http.Respond = request => (request.Method.Method, request.RequestUri!.AbsolutePath) switch
			{
				("GET", var p) when p == $"/Question/{Id}" => StubHttpHandler.Json(HttpStatusCode.OK, draftJson),
				("PUT", var p) when p == $"/Question/{Id}" => StubHttpHandler.Json(HttpStatusCode.OK, request.Content!.ReadAsStringAsync().Result),
				("PUT", var p) when p == $"/Question/{Id}/Approve" => new HttpResponseMessage(HttpStatusCode.NoContent),
				_ => StubHttpHandler.Json(HttpStatusCode.NotFound, null),
			};
		}

		[Fact]
		public async Task Approval_stores_embedded_figures_and_updates_the_question()
		{
			Server(DraftJson($"<p>Hányad rész?</p><p><img src=\"{Png}\" alt=\"kör\"></p>", answer: $"<img src=\"{Png}\">"));
			var service = Services.GetRequiredService<QuestionServices>();

			var approved = await service.ApproveAsync(Id);

			Assert.NotNull(approved);
			Assert.Equal(QuestionStatus.Approved, approved!.Status);
			Assert.Equal(2, _storage.FileCount);
			Assert.Contains("/uploads/", approved.Text);
			Assert.DoesNotContain("data:image", approved.Text);
			var put = Assert.Single(_http.Requests, r => r.Method == "PUT" && r.Uri.EndsWith($"/Question/{Id}"));
			Assert.DoesNotContain("data:image", put.Body);
			Assert.Contains("\"id\":21", put.Body);   // a segítség változatlanul megmarad
			Assert.Single(_http.Requests, r => r.Method == "PUT" && r.Uri.EndsWith("/Approve"));
		}

		[Fact]
		public async Task Approval_without_embedded_images_does_not_rewrite_the_question()
		{
			Server(DraftJson("<p>Mennyi 1/2 + 1/4?</p>"));
			Assert.NotNull(await Services.GetRequiredService<QuestionServices>().ApproveAsync(Id));
			Assert.DoesNotContain(_http.Requests, r => r.Method == "PUT" && r.Uri.EndsWith($"/Question/{Id}"));
			Assert.Equal(0, _storage.FileCount);
		}

		[Fact]
		public async Task Question_waiting_for_an_image_is_not_approved()
		{
			Server(DraftJson("<p>Melyik város?</p><p>[KÉP: a Lánchíd fotója]</p>"));
			var service = Services.GetRequiredService<QuestionServices>();

			Assert.Null(await service.ApproveAsync(Id));
			Assert.Contains("képre vár", service.Error);
			Assert.DoesNotContain(_http.Requests, r => r.Method == "PUT");
		}

		[Fact]
		public async Task Invalid_embedded_image_blocks_the_approval()
		{
			Server(DraftJson($"<p><img src=\"{TestImages.DataUri("image/png", TestImages.Jpeg())}\"></p>"));   // a tartalom nem PNG
			var service = Services.GetRequiredService<QuestionServices>();

			Assert.Null(await service.ApproveAsync(Id));
			Assert.Contains("nem sikerült menteni", service.Error);
			Assert.DoesNotContain(_http.Requests, r => r.Method == "PUT");
		}

		[Fact]
		public void Placeholder_is_detected_in_question_answers_and_helpers()
		{
			Assert.True(new Question { Text = "[KÉP: térkép]", Answers = new() }.NeedsImage);
			Assert.True(new Question { Text = "x", Answers = new() { new Answer { Text = "[kep: fotó]" } } }.NeedsImage);
			Assert.True(new Question { Text = "x", Answers = new(), Helpers = new() { new AnswerHelper { Text = "[KÉP:ábra]" } } }.NeedsImage);
			Assert.False(new Question { Text = "<p>[1] és [2]</p>", Answers = new() }.NeedsImage);
		}

		private static Question Q(string text, QuestionStatus status = QuestionStatus.Approved, bool pendingHelper = false) => new()
		{
			Id = Guid.NewGuid(), Subject = "Matematika", Title = "Törtek", Text = text, QType = QuestionType.SC, Status = status,
			Origin = status == QuestionStatus.Draft ? "ai" : string.Empty, MinGrade = 5, MaxGrade = 6,
			Answers = new() { new Answer { Id = 1, Sequence = 1, Text = "jó", Right = true } },
			Helpers = pendingHelper ? new() { new AnswerHelper { Text = "javaslat", IsDraft = true } } : new(),
		};

		[Fact]
		public void Waiting_draft_has_a_badge_and_cannot_be_approved_in_the_list()
		{
			var waiting = Q("<p>Melyik város?</p><p>[KÉP: a Lánchíd fotója]</p>", QuestionStatus.Draft);
			var ready = Q("<p>Mennyi 1/2?</p>", QuestionStatus.Draft);
			var cut = Render<TestQuestions>(p => p.Add(c => c.questions, new List<Question> { waiting, ready }).Add(c => c.UserId, Guid.NewGuid()));

			Assert.Single(cut.FindAll("[title^='A [KÉP']"));   // egy „Képre vár” jelvény, a várakozó kérdésen
			var approveButtons = cut.FindAll("[title*='jóváhagy'], [title^='Képre vár']").Where(b => b.TagName.Contains("BUTTON") && !b.GetAttribute("title")!.Contains("Segítség")).ToList();
			Assert.Equal(2, approveButtons.Count);
			Assert.True(approveButtons.Single(b => b.GetAttribute("title")!.StartsWith("Képre vár")).HasAttribute("disabled"));
			Assert.False(approveButtons.Single(b => b.GetAttribute("title")!.StartsWith("Kérdés jóváhagyása")).HasAttribute("disabled"));
		}

		[Theory]
		[InlineData("All", 4)]
		[InlineData("Approved", 2)]
		[InlineData("Draft", 2)]
		[InlineData("NeedsImage", 1)]
		[InlineData("PendingHelpers", 1)]
		public void Question_bank_can_be_filtered_by_state(string state, int expected)
		{
			var all = new List<Question>
			{
				Q("<p>Jóváhagyott</p>"),
				Q("<p>Javaslattal</p>", pendingHelper: true),
				Q("<p>Piszkozat</p>", QuestionStatus.Draft),
				Q("<p>Képre vár [KÉP: fotó]</p>", QuestionStatus.Draft),
			};
			List<Question>? shown = null;
			var cut = Render<QuestionFilter>(p => p
				.Add(c => c.Questions, all)
				.Add(c => c.QuestionsChanged, list => shown = list));

			if (state == "All") cut.Find("#qState").Change("Draft");   // az alapértékre visszaváltás is szűr
			cut.Find("#qState").Change(state);

			Assert.NotNull(shown);
			Assert.Equal(expected, shown!.Count);
		}

		[Fact]
		public void State_filter_combines_with_search_and_ignores_embedded_image_data()
		{
			var all = new List<Question>
			{
				Q($"<p>Kör</p><img src=\"{Png}\">", QuestionStatus.Draft),
				Q("<p>Kör</p>"),
				Q("<p>Négyzet</p>", QuestionStatus.Draft),
			};
			List<Question>? shown = null;
			var cut = Render<QuestionFilter>(p => p.Add(c => c.Questions, all).Add(c => c.QuestionsChanged, list => shown = list));

			cut.Find("#qState").Change("Draft");
			cut.Find("#Search input").Change("kör");
			Assert.StartsWith("<p>Kör</p><img", Assert.Single(shown!).Text);

			cut.Find("#Search input").Change("base64");   // a beágyazott kép adatában nem keres
			Assert.Empty(shown!);
		}
	}
}
