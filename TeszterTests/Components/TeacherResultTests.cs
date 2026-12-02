using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.Common;
using TeszterLibrary.Components.MathLesson;
using TeszterLibrary.ViewModel;

namespace TeszterTests.Components
{
	/// <summary>
	/// Tanári eredménynézetek. Régen: a tanulósorban nem látszott a szint és az XP; a „Vissza” a PageHistoryState-ből rossz
	/// lapra (vagy sehová) vitt; az idő „mp” jelölését a böngésző fordítója (lang="en") megapixelnek fordította.
	/// </summary>
	public class TeacherResultTests : BunitContext
	{
		public TeacherResultTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
		}

		[Fact]
		public void Class_result_row_shows_level_and_xp()
		{
			var cut = Render<ClassResult>(p => p.Add(c => c.classViews, [
				new ResultClassView { StudentId = Guid.NewGuid(), StudentName = "Anna", Total = 8, Position = 4, Level = 3, Xp = 345, LastActive = 1 },
			]));

			Assert.Contains("3. szint · 345 XP", cut.Markup);
		}

		/// <summary>A régi API nem küld szintet (0): ilyenkor nincs „0. szint” jelvény.</summary>
		[Fact]
		public void Class_result_row_hides_level_from_old_api()
		{
			var cut = Render<ClassResult>(p => p.Add(c => c.classViews, [
				new ResultClassView { StudentId = Guid.NewGuid(), StudentName = "Anna", Total = 8, Position = 4, LastActive = 1 },
			]));

			Assert.DoesNotContain("szint", cut.Markup);
		}

		[Fact]
		public void Back_link_goes_back_in_browser_history_with_fallback()
		{
			var module = JSInterop.SetupModule(BackLink.ModulePath);
			var cut = Render<BackLink>(p => p.Add(c => c.Fallback, "/ClassResult"));

			var link = cut.Find("a");
			Assert.Equal("/ClassResult", link.GetAttribute("href"));   // JS nélkül (új lapon nyitva) is működik
			link.Click();

			var call = module.VerifyInvoke("goBack");
			Assert.Equal("/ClassResult", call.Arguments[0]);
		}
	}
}
