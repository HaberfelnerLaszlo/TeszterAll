using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.MathLesson;
using TeszterLibrary.ViewModel;

namespace TeszterTests.Components
{
	/// <summary>
	/// A matek-gyakorló témasegítsége visszalépés után: az első alkalommal választható, a második után kötelező,
	/// a segítségek sorrendben nyílnak (a megnyitást a szerver naplózza).
	/// </summary>
	public class TopicHelpTests : BunitContext
	{
		public TopicHelpTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
		}

		private static List<TopicHelperView> Helpers() =>
		[
			new() { Id = 1, Sequence = 1, Text = "<p>Első lépés</p>" },
			new() { Id = 2, Sequence = 2, Text = "<p>Második lépés</p>" },
		];

		/// <summary>A szerver helyett: megjelöli a megnyitottat, és visszaadja a listát.</summary>
		private static Func<int, Task<List<TopicHelperView>?>> Server(List<TopicHelperView> state, List<int> opened) => id =>
		{
			opened.Add(id);
			return Task.FromResult<List<TopicHelperView>?>(state.Select(h => new TopicHelperView
			{
				Id = h.Id, Sequence = h.Sequence, Text = h.Text, Opened = h.Opened || opened.Contains(h.Id),
			}).ToList());
		};

		private static void Click(IRenderedComponent<TopicHelp> cut, string text)
			=> cut.FindAll("fluent-button").First(b => b.TextContent.Contains(text)).Click();

		[Fact]
		public void Optional_help_is_hidden_until_asked_then_opens_in_order()
		{
			var state = Helpers();
			var opened = new List<int>();
			var cut = Render<TopicHelp>(p => p.Add(c => c.Helpers, state).Add(c => c.Open, Server(Helpers(), opened)));

			Assert.Contains("Ha szeretnéd", cut.Markup);
			Assert.DoesNotContain("Első lépés", cut.Markup);

			Click(cut, "Segítség megnézése");
			Assert.Equal([1], opened);
			Assert.Contains("Első lépés", cut.Markup);
			Assert.DoesNotContain("Második lépés", cut.Markup);

			Click(cut, "Következő segítség");
			Assert.Equal([1, 2], opened);
			Assert.Contains("Második lépés", cut.Markup);
			Assert.DoesNotContain(cut.FindAll("fluent-button"), b => b.TextContent.Contains("Következő"));
		}

		[Fact]
		public void Required_help_must_be_opened_before_continuing()
		{
			var state = Helpers();
			var opened = new List<int>();
			bool continued = false;
			var cut = Render<TopicHelp>(p => p
				.Add(c => c.Helpers, state)
				.Add(c => c.Required, true)
				.Add(c => c.Waiting, true)
				.Add(c => c.Open, Server(Helpers(), opened))
				.Add(c => c.OnContinue, () => continued = true));

			Assert.Contains("másodszor", cut.Markup);
			Assert.DoesNotContain(cut.FindAll("fluent-button"), b => b.TextContent.Contains("Indulhatnak"));

			Click(cut, "Segítség megnézése");
			Assert.Contains("Első lépés", cut.Markup);
			Click(cut, "Indulhatnak a feladatok");
			Assert.True(continued);
		}

		[Fact]
		public void Nothing_is_rendered_without_helpers()
		{
			var cut = Render<TopicHelp>(p => p.Add(c => c.Helpers, new List<TopicHelperView>()).Add(c => c.Required, true)
				.Add(c => c.Open, _ => Task.FromResult<List<TopicHelperView>?>(null)));
			Assert.Empty(cut.FindAll(".topicHelp"));
		}
	}
}
