using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.Common;
using TeszterLibrary.Components.Teszt;
using TeszterLibrary.Model;
using TeszterLibrary.ViewModel;

namespace TeszterTests.Components
{
	/// <summary>
	/// Segítségek: a tanuló egyenként, sorrendben kéri őket, és egyszerre csak egy látszik (HintPanel); a tanár sorrendet
	/// állíthat (HelperListEditor); a komplex feladat ellenőrzése a szerverrel azonos szabályt követ (KompCheck).
	/// </summary>
	public class HelperComponentTests : BunitContext
	{
		public HelperComponentTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
		}

		private static List<AnswerHelper> Helpers() =>
		[
			new() { Id = 1, Sequence = 1, Text = "<p>Első tipp</p>" },
			new() { Id = 2, Sequence = 2, Text = "<p>Második tipp</p>" },
			new() { Id = 3, Sequence = 1, AnswerId = 10, Text = "<p>Részfeladat tipp</p>" },
		];

		private IRenderedComponent<HintPanel> RenderPanel(List<HelperView> source, List<AnswerHelper> all, int? answerId = null, int? total = null)
			=> Render<HintPanel>(p => p
				.Add(c => c.Source, source)
				.Add(c => c.AnswerId, answerId)
				.Add(c => c.Total, total ?? all.Count(h => h.AnswerId == answerId))
				.Add(c => c.RequestNext, HintPanel.FromList(all, source)));

		private static void ClickButton(IRenderedComponent<HintPanel> cut, string text)
			=> cut.FindAll("fluent-button").First(b => b.TextContent.Contains(text)).Click();

		[Fact]
		public void Nothing_is_shown_until_the_student_asks()
		{
			var cut = RenderPanel([], Helpers());

			Assert.Empty(cut.FindAll(".hint-panel__card"));
			Assert.Contains("(2 db)", cut.Find("fluent-button").TextContent);
		}

		[Fact]
		public void Hints_come_one_at_a_time_in_order()
		{
			var source = new List<HelperView>();
			var cut = RenderPanel(source, Helpers());

			ClickButton(cut, "kérése");
			Assert.Single(cut.FindAll(".hint-panel__card"));
			Assert.Contains("Első tipp", cut.Find(".hint-panel__text").TextContent);

			ClickButton(cut, "Következő segítség");
			Assert.Single(cut.FindAll(".hint-panel__card"));
			Assert.Contains("Második tipp", cut.Find(".hint-panel__text").TextContent);
			Assert.DoesNotContain("Első tipp", cut.Markup);

			// Elfogyott: nincs több kérés gomb.
			Assert.DoesNotContain(cut.FindAll("fluent-button"), b => b.TextContent.Contains("Következő segítség"));
			Assert.Equal([1, 2], source.Select(h => h.Id));
		}

		[Fact]
		public void Opened_hints_can_be_paged_back()
		{
			var source = new List<HelperView> { HelperView.From(Helpers()[0]), HelperView.From(Helpers()[1]) };
			var cut = RenderPanel(source, Helpers());

			Assert.Contains("Második tipp", cut.Find(".hint-panel__text").TextContent);   // az utolsó megnyitott látszik
			cut.Find("fluent-button[aria-label='Előző segítség']").Click();
			Assert.Contains("Első tipp", cut.Find(".hint-panel__text").TextContent);
		}

		[Fact]
		public void Subtask_panel_only_uses_its_own_hints()
		{
			var source = new List<HelperView>();
			var cut = RenderPanel(source, Helpers(), answerId: 10);

			ClickButton(cut, "kérése");

			Assert.Contains("Részfeladat tipp", cut.Find(".hint-panel__text").TextContent);
			Assert.Equal([3], source.Select(h => h.Id));
		}

		[Fact]
		public void No_panel_without_hints()
		{
			var cut = RenderPanel([], [], total: 0);

			Assert.Empty(cut.FindAll(".hint-panel"));
		}

		[Fact]
		public void Editor_reorders_hints_within_the_group()
		{
			var helpers = Helpers();
			var cut = Render<HelperListEditor>(p => p.Add(c => c.Helpers, helpers));

			Assert.Equal(2, cut.FindAll(".helper-editor__item").Count);   // csak a kérdés szintűek
			cut.Find("fluent-button[aria-label='2. segítség feljebb']").Click();

			Assert.Equal(["<p>Második tipp</p>", "<p>Első tipp</p>"], helpers.Where(h => h.AnswerId is null).OrderBy(h => h.Sequence).Select(h => h.Text));
			Assert.Equal(1, helpers.Single(h => h.Id == 3).Sequence);   // a részfeladat csoportja érintetlen
		}

		[Fact]
		public void Editor_marks_suggested_helpers()
		{
			var helpers = Helpers();
			helpers.Add(new() { Id = 9, Sequence = 3, Text = "AI javaslat", IsDraft = true });
			var cut = Render<HelperListEditor>(p => p.Add(c => c.Helpers, helpers));

			var items = cut.FindAll(".helper-editor__item");
			Assert.Equal(3, items.Count);
			Assert.Single(items, i => i.TextContent.Contains("AI javaslat") && i.InnerHtml.Contains("Javaslat"));
			Assert.DoesNotContain("Javaslat", items[0].InnerHtml);
		}

		[Fact]
		public void Editor_delete_renumbers_the_group()
		{
			var helpers = Helpers();
			var cut = Render<HelperListEditor>(p => p.Add(c => c.Helpers, helpers));

			cut.Find("fluent-button[aria-label='1. segítség törlése']").Click();

			var left = Assert.Single(helpers, h => h.AnswerId is null);
			Assert.Equal(2, left.Id);
			Assert.Equal(1, left.Sequence);
		}

		[Theory]
		[InlineData("3,5", "3.5", true)]
		[InlineData("5,0", "5", true)]
		[InlineData("5,01", "5", false)]
		[InlineData("  Derékszögű  háromszög ", "derékszögű háromszög", true)]
		[InlineData("", "", false)]
		[InlineData("4", "5", false)]
		public void Komp_check_matches_the_server_rule(string student, string right, bool expected)
			=> Assert.Equal(expected, KompCheck.IsRight(student, right));

		[Fact]
		public void Komp_view_marks_each_subtask_when_checked()
		{
			List<AnswerView> answers =
			[
				new() { AnswerId = 1, Sequence = 1, Text = "a)", AnswerText = "12", Result = true },
				new() { AnswerId = 2, Sequence = 2, Text = "b)", AnswerText = "7", Result = false },
			];
			var cut = Render<Test_komp>(p => p.Add(c => c.Answers, answers).Add(c => c.Texts, "Feladat").Add(c => c.IsChecked, true));

			Assert.Equal(2, cut.FindAll(".answer-input").Count);
			Assert.Equal(2, cut.FindComponents<AnswerResult>().Count);
			Assert.Empty(cut.FindAll(".hint-panel"));   // Hints = null: nincs segítség (eredménynézet)
		}
	}
}
