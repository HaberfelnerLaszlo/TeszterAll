using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.MathLesson;
using TeszterLibrary.Services.Html;
using TeszterLibrary.ViewModel;

namespace TeszterTests.Components
{
	/// <summary>
	/// Az új törtes feladatok a tanulói felületen: összehasonlításnál relációjel-gombok, rajznál/számegyenesnél törtmezők,
	/// és a szerver által rajzolt SVG átmegy a szűrőn (SafeHtml.MarkupWithSvg).
	/// </summary>
	public class FractionTaskTests : BunitContext
	{
		public FractionTaskTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
		}

		/// <summary>A TeszterData FractionSkillGenerator kimenetének mintája (kör, csík/rács, számegyenes elemei).</summary>
		private const string PictureHtml =
			"<p>Az egész hányad részét színeztük be? Add meg törtben!</p>" +
			"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"150\" height=\"150\" viewBox=\"0 0 150 150\"><title>Tört rajza</title>" +
			"<g transform=\"translate(0 0)\"><path d=\"M 75 75 L 75 3 A 72 72 0 0 1 143.48 52.75 Z\" fill=\"#4f8fda\" stroke=\"currentColor\" stroke-width=\"2\"/>" +
			"<rect x=\"2\" y=\"2\" width=\"30\" height=\"30\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\"/></g></svg> Ł = Ł";

		private const string NumberLineHtml =
			"<p>Melyik törtet jelöltük a számegyenesen?</p>" +
			"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"520\" height=\"90\" viewBox=\"0 0 520 90\"><title>Számegyenes</title>" +
			"<line x1=\"20\" y1=\"55\" x2=\"508\" y2=\"55\" stroke=\"currentColor\" stroke-width=\"2\"/>" +
			"<polygon points=\"514,55 504,50 504,60\" fill=\"currentColor\"/>" +
			"<text x=\"30\" y=\"85\" font-size=\"18\" text-anchor=\"middle\" fill=\"currentColor\">0</text>" +
			"<circle cx=\"260\" cy=\"55\" r=\"6\" fill=\"#4f8fda\" stroke=\"currentColor\" stroke-width=\"1\"/></svg> Ł = Ł";

		[Fact]
		public void Generated_pictures_survive_the_sanitizer()
		{
			var picture = SafeHtml.SanitizeWithSvg(PictureHtml);
			Assert.Contains("<path", picture);
			Assert.Contains("A 72 72 0 0 1", picture);
			Assert.Contains("fill=\"#4f8fda\"", picture);
			Assert.Contains("<rect", picture);
			Assert.Contains("<p>", picture);

			var line = SafeHtml.SanitizeWithSvg(NumberLineHtml);
			Assert.Contains("<line", line);
			Assert.Contains("<polygon", line);
			Assert.Contains("<circle", line);
			Assert.Contains(">0</text>", line);
		}

		[Fact]
		public void Compare_shows_relation_buttons_and_sends_the_choice()
		{
			var sent = new List<string>();
			var op = new OperationView
			{
				OperationId = 3, Sequence = "<svg>a</svg> Ł ? Ł<svg>b</svg>", AnswerKind = 3, Choices = ["<", "=", ">"],
			};
			var cut = Render<MathLesson>(p => p
				.Add(c => c.Assignment, op)
				.Add(c => c.Send, (OperationView o) => sent.Add(o.Result)));

			var buttons = cut.FindAll("button.choice");
			Assert.Equal(["<", "=", ">"], buttons.Select(b => b.TextContent));
			Assert.Empty(cut.FindAll("input.valasz"));                 // nincs beírós mező
			Assert.DoesNotContain("Küldés", cut.Markup);                // a gomb maga a küldés

			buttons[0].Click();
			Assert.Equal(["<"], sent);
			Assert.Contains("selected", cut.FindAll("button.choice")[0].ClassName);
		}

		[Fact]
		public void Picture_task_asks_for_a_fraction_even_in_a_mixed_lesson()
		{
			var sent = new List<string>();
			var op = new OperationView { OperationId = 4, Sequence = PictureHtml, AnswerKind = 2 };
			var cut = Render<MathLesson>(p => p
				.Add(c => c.Assignment, op)
				.Add(c => c.IsFraction, false)
				.Add(c => c.Send, (OperationView o) => sent.Add(o.Result)));

			var inputs = cut.FindAll("input.valasz");
			Assert.Equal(2, inputs.Count);                              // számláló és nevező
			Assert.Contains("<path", cut.Markup);
		}

		[Fact]
		public void Missing_number_task_has_a_single_number_field()
		{
			var op = new OperationView { OperationId = 5, Sequence = "<svg>3/4 = □/8   □</svg> Ł = Ł", AnswerKind = 1 };
			var cut = Render<MathLesson>(p => p.Add(c => c.Assignment, op).Add(c => c.Send, (OperationView _) => { }));
			Assert.Single(cut.FindAll("input.valasz"));
		}
	}
}
