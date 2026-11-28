using System.Reflection;

using Bunit;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.Teszt;
using TeszterLibrary.ViewModel;

namespace TeszterTests.Components
{
	/// <summary>
	/// A párosító feladat: soronként egy pár (hely + fix elem egy sorban), húzás és koppintás, és a párosítás
	/// visszaírása az adatszerződés szerint (fix elem Sequence = partner AnswerId; mozgatható Sequence = fix elem AnswerId).
	/// </summary>
	public class TestPairTests : BunitContext
	{
		public TestPairTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
		}

		/// <summary>Szerveradat (diákteszt): a fix elemek Sign = true, a mozgathatók Sequence-e -1.</summary>
		private static List<AnswerView> ServerAnswers() =>
		[
			new() { AnswerId = 10, Text = "Budapest", Sign = true, Sequence = 1 },
			new() { AnswerId = 11, Text = "Magyarország fővárosa, a Duna két partján elterülő nagyváros", Sign = false, Sequence = -1 },
			new() { AnswerId = 20, Text = "Bécs", Sign = true, Sequence = 2 },
			new() { AnswerId = 21, Text = "Ausztria fővárosa", Sign = false, Sequence = -1 },
		];

		private IRenderedComponent<Test_pair> RenderPair(List<AnswerView> answers, Action<List<AnswerView>>? next = null, bool isChecked = false, bool isCheck = false)
			=> Render<Test_pair>(p =>
			{
				p.Add(c => c.Answers, answers).Add(c => c.IsChecked, isChecked).Add(c => c.IsCheck, isCheck);
				if (next is not null) p.Add(c => c.Next, next);
			});

		private static AnswerView A(List<AnswerView> answers, int id) => answers.Single(a => a.AnswerId == id);

		private static void ClickPoolItem(IRenderedComponent<Test_pair> cut, string text)
			=> cut.FindAll(".pair-pool button.pair-card").Single(b => b.TextContent.Contains(text)).Click();

		private static void ClickSlot(IRenderedComponent<Test_pair> cut, int row)
			=> cut.FindAll(".pair-row")[row].QuerySelector("button.pair-slot, button.pair-card__main")!.Click();

		[Fact]
		public void Each_pair_is_one_row_with_the_slot_and_its_fixed_element()
		{
			var cut = RenderPair(ServerAnswers());

			var rows = cut.FindAll(".pair-row");
			Assert.Equal(2, rows.Count);
			Assert.All(rows, r =>
			{
				Assert.NotNull(r.QuerySelector(".pair-cell .pair-slot"));   // bal: hely
				Assert.NotNull(r.QuerySelector(".pair-fixed"));             // jobb: fix elem, ugyanabban a sorban
			});
			Assert.Equal(["Budapest", "Bécs"], cut.FindAll(".pair-fixed").Select(e => e.TextContent.Trim()));
			Assert.Equal(2, cut.FindAll(".pair-pool button.pair-card").Count);
			Assert.DoesNotContain("Element:", cut.Markup);
		}

		[Fact]
		public void Server_data_never_shows_a_movable_element_as_fixed()
		{
			// Régen Sequence szerint csoportosított: a -1-es mozgathatók egy csoportba estek, és egyikük fix lett.
			var cut = RenderPair(ServerAnswers());
			Assert.DoesNotContain(cut.FindAll(".pair-fixed"), e => e.TextContent.Contains("fővárosa"));
		}

		[Fact]
		public void Tap_places_an_element_and_writes_the_contract_back()
		{
			var answers = ServerAnswers();
			var cut = RenderPair(answers);

			ClickPoolItem(cut, "Ausztria");
			ClickSlot(cut, 1);   // Bécs sora

			Assert.Equal(21, A(answers, 20).Sequence);    // fix: a partner azonosítója
			Assert.Equal(20, A(answers, 21).Sequence);    // mozgatható: a fix elem azonosítója
			Assert.Equal(0, A(answers, 10).Sequence);     // üres hely
			Assert.Equal(-1, A(answers, 11).Sequence);    // még a készletben
			Assert.True(A(answers, 20).Sign);
			Assert.False(A(answers, 21).Sign);
			Assert.Contains("Ausztria", cut.FindAll(".pair-row")[1].TextContent);
		}

		[Fact]
		public void Placing_onto_a_filled_slot_swaps_the_two_elements()
		{
			var answers = ServerAnswers();
			var cut = RenderPair(answers);
			ClickPoolItem(cut, "Magyarország");
			ClickSlot(cut, 1);
			ClickPoolItem(cut, "Ausztria");
			ClickSlot(cut, 0);

			// A Bécs sorában lévő elemet kijelölve és a Budapest sorára koppintva helyet cserélnek.
			cut.FindAll(".pair-row")[1].QuerySelector("button.pair-card__main")!.Click();
			cut.FindAll(".pair-row")[0].QuerySelector("button.pair-card__main")!.Click();

			Assert.Equal(11, A(answers, 10).Sequence);
			Assert.Equal(21, A(answers, 20).Sequence);
			Assert.Empty(cut.FindAll(".pair-pool button.pair-card"));
			Assert.Contains("Minden elem a helyén van.", cut.Markup);
		}

		[Fact]
		public void The_remove_button_and_the_pool_put_an_element_back()
		{
			var answers = ServerAnswers();
			var cut = RenderPair(answers);
			ClickPoolItem(cut, "Ausztria");
			ClickSlot(cut, 1);

			cut.Find(".pair-row button.pair-card__remove").Click();
			Assert.Equal(0, A(answers, 20).Sequence);
			Assert.Equal(-1, A(answers, 21).Sequence);

			// Koppintással is: kijelölés a helyen, majd a készletre koppintás.
			ClickPoolItem(cut, "Ausztria");
			ClickSlot(cut, 1);
			cut.FindAll(".pair-row")[1].QuerySelector("button.pair-card__main")!.Click();
			cut.Find(".pair-pool").Click();
			Assert.Equal(-1, A(answers, 21).Sequence);
		}

		[Fact]
		public void Escape_clears_the_selection()
		{
			var cut = RenderPair(ServerAnswers());
			Assert.All(cut.FindAll(".pair-pool button.pair-card"), b => Assert.Equal("false", b.GetAttribute("aria-pressed")));
			ClickPoolItem(cut, "Ausztria");
			Assert.Single(cut.FindAll(".pair-card--selected"));
			Assert.Equal("true", cut.Find(".pair-card--selected").GetAttribute("aria-pressed"));   // képernyőolvasónak is látszik
			cut.Find(".pair").KeyDown(new KeyboardEventArgs { Key = "Escape" });
			Assert.Empty(cut.FindAll(".pair-card--selected"));
		}

		[Fact]
		public async Task Dragging_from_the_pool_to_a_slot_and_back_works()
		{
			var answers = ServerAnswers();
			var cut = RenderPair(answers);
			var drop = typeof(Test_pair).GetMethod("HandleDrop", BindingFlags.NonPublic | BindingFlags.Instance)!;

			await cut.InvokeAsync(() => drop.Invoke(cut.Instance, ["pool-11", "slot-10"]));
			Assert.Equal(11, A(answers, 10).Sequence);

			await cut.InvokeAsync(() => drop.Invoke(cut.Instance, ["slot-10", "slot-20"]));   // helyről helyre
			Assert.Equal(0, A(answers, 10).Sequence);
			Assert.Equal(11, A(answers, 20).Sequence);

			await cut.InvokeAsync(() => drop.Invoke(cut.Instance, ["slot-20", "pool"]));      // vissza a készletbe
			Assert.Equal(0, A(answers, 20).Sequence);
			Assert.Equal(-1, A(answers, 11).Sequence);
		}

		[Fact]
		public void Next_waits_until_every_slot_is_filled()
		{
			var answers = ServerAnswers();
			List<AnswerView>? sent = null;
			var cut = RenderPair(answers, next: a => sent = a);

			cut.FindAll("fluent-button").Single(b => b.TextContent.Contains("Következő")).Click();
			Assert.Null(sent);
			Assert.Contains("Még nem tettél minden elemet a helyére.", cut.Markup);

			ClickPoolItem(cut, "Magyarország");
			ClickSlot(cut, 0);
			ClickPoolItem(cut, "Ausztria");
			ClickSlot(cut, 1);
			cut.FindAll("fluent-button").Single(b => b.TextContent.Contains("Következő")).Click();

			Assert.Same(answers, sent);
			Assert.Equal(11, A(answers, 10).Sequence);
			Assert.Equal(21, A(answers, 20).Sequence);
		}

		[Fact]
		public void The_result_view_shows_the_stored_pairing_with_results()
		{
			// Tárolt / ellenőrzött válaszok az adatszerződés szerint: Budapest mellett a jó, Bécs mellett üres.
			List<AnswerView> stored =
			[
				new() { AnswerId = 10, Text = "Budapest", Sign = true, Sequence = 11, Result = true },
				new() { AnswerId = 11, Text = "Magyarország fővárosa", Sign = false, Sequence = 10, Result = true },
				new() { AnswerId = 20, Text = "Bécs", Sign = true, Sequence = 0, Result = false },
				new() { AnswerId = 21, Text = "Ausztria fővárosa", Sign = false, Sequence = -1, Result = false },
			];
			var cut = RenderPair(stored, isChecked: true);

			var rows = cut.FindAll(".pair-row");
			Assert.Contains("Magyarország", rows[0].TextContent);
			Assert.Contains("Nincs párja", rows[1].TextContent);
			Assert.NotNull(rows[0].QuerySelector(".answer-result--ok"));
			Assert.NotNull(rows[1].QuerySelector(".answer-result--wrong"));
			Assert.Empty(cut.FindAll(".pair-pool"));            // nincs húzás, nincs készlet
			Assert.Empty(cut.FindAll("button.pair-card__remove"));
		}
	}

	/// <summary>A párosító felépítése és ellenőrzése (PairLayout).</summary>
	public class PairLayoutTests
	{
		[Fact]
		public void Raw_preview_data_is_normalised_one_fixed_element_per_pair()
		{
			// Tanári előnézet: valódi Sequence-ek; régi adatnál mindkét tag Right = true → a kisebb azonosítójú a fix.
			List<AnswerView> raw =
			[
				new() { AnswerId = 5, Text = "a", Sign = true, Sequence = 1 },
				new() { AnswerId = 6, Text = "a'", Sign = true, Sequence = 1 },
				new() { AnswerId = 8, Text = "b'", Sign = false, Sequence = 2 },
				new() { AnswerId = 7, Text = "b", Sign = true, Sequence = 2 },
				new() { AnswerId = 9, Text = "c", Sign = false, Sequence = 3 },
				new() { AnswerId = 10, Text = "c'", Sign = false, Sequence = 3 },
			];
			var board = PairLayout.ForPlay(raw, shuffle: false);

			Assert.Equal([5, 7, 9], board.Fixed.Select(f => f.AnswerId));
			Assert.Equal([6, 8, 10], board.Movable.Select(m => m.AnswerId).Order());
			Assert.All(board.Fixed, f => Assert.Equal(0, f.Sequence));     // még üres
			Assert.All(board.Movable, m => Assert.Equal(-1, m.Sequence));
		}

		[Fact]
		public void Evaluate_follows_the_contract_and_never_throws()
		{
			var stored = new Dictionary<int, int> { [10] = 1, [11] = 1, [20] = 2, [21] = 2, [30] = 3, [31] = 3 };
			List<AnswerView> answers =
			[
				new() { AnswerId = 10, Sign = true, Sequence = 11 },    // jó
				new() { AnswerId = 11, Sign = false, Sequence = 10 },
				new() { AnswerId = 20, Sign = true, Sequence = 31 },    // rossz pár
				new() { AnswerId = 31, Sign = false, Sequence = 20 },
				new() { AnswerId = 30, Sign = true, Sequence = 0 },     // üres hely
				new() { AnswerId = 21, Sign = false, Sequence = -1 },
			];

			Assert.Equal(1, PairLayout.Evaluate(answers, stored));
			Assert.True(answers.Single(a => a.AnswerId == 10).Result);
			Assert.True(answers.Single(a => a.AnswerId == 11).Result);
			Assert.False(answers.Single(a => a.AnswerId == 20).Result);
			Assert.False(answers.Single(a => a.AnswerId == 31).Result);
			Assert.False(answers.Single(a => a.AnswerId == 30).Result);

			// Ismeretlen azonosító: hibás, de nincs kivétel.
			Assert.Equal(0, PairLayout.Evaluate([new() { AnswerId = 99, Sign = true, Sequence = 12345 }], stored));
		}
	}
}
