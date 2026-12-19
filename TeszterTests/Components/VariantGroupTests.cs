using System.Reflection;

using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.Teszt;
using TeszterLibrary.Extensions;
using TeszterLibrary.Model;
using TeszterLibrary.ViewModel;
using TeszterLibrary.ViewModel.Test;

using TeszterTests.Helpers;

namespace TeszterTests.Components
{
	/// <summary>
	/// Variánscsoport a kliensen: egy feladat csak egyszer kerülhet a tesztbe, a tesztkérdésnél látszik a változatok
	/// száma, és a tanári eredményben a tanuló által kapott változat szövege jelenik meg.
	/// </summary>
	public class VariantGroupTests : BunitContext
	{
		public VariantGroupTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
			Services.AddSingleton(ToastRecorder.Create(out _));
		}

		private static readonly Guid Group = Guid.NewGuid();

		private static Question Q(string text, Guid? group = null) => new()
		{
			Id = Guid.NewGuid(),
			Text = text,
			QType = QuestionType.SC,
			VariantGroupId = group,
			Answers = [new Answer { Id = 1, Sequence = 1, Text = "jó", Right = true }, new Answer { Id = 2, Sequence = 2, Text = "rossz" }],
		};

		[Fact]
		public void A_task_with_variants_can_be_added_to_a_test_only_once()
		{
			var a = Q("2+2?", Group);
			var b = Q("3+3?", Group);
			var single = Q("Egyedül");
			var inTest = new List<TestQuestion> { new() { QuestionId = a.Id, Question = a } };

			Assert.True(VariantGroups.IsInTest(a, inTest));
			Assert.True(VariantGroups.IsInTest(b, inTest));    // ugyanannak a feladatnak másik változata
			Assert.False(VariantGroups.IsInTest(single, inTest));
			Assert.Equal(2, VariantGroups.Count(a, [a, b, single]));
			Assert.Equal(1, VariantGroups.Count(single, [a, b, single]));
			Assert.Equal(1, VariantGroups.Count(null, [a]));
		}

		[Fact]
		public void Only_the_head_of_a_group_is_listed_and_members_start_with_it()
		{
			var head = Q("2+2?", Group);
			head.Id = Group;
			var b = Q("3+3?", Group);
			var c = Q("4+4?", Group);
			c.Status = QuestionStatus.Draft;
			var single = Q("Egyedül");
			var all = new List<Question> { b, head, c, single };

			Assert.Equal([head, single], all.Where(q => VariantGroups.IsHead(q, all)));
			Assert.Equal([head, b, c], VariantGroups.Members(b, all));
			Assert.Equal([single], VariantGroups.Members(single, all));
			Assert.Equal(1, VariantGroups.DraftCount(head, all));

			// Régi adat (nincs a csoport Id-jával egyező tag): az első tag a főkérdés.
			var orphan = Guid.NewGuid();
			var x = Q("x", orphan);
			var y = Q("y", orphan);
			Assert.Equal([x], new[] { x, y }.Where(q => VariantGroups.IsHead(q, [x, y])));
		}

		[Fact]
		public void Section_warnings_depend_on_variants()
		{
			// Csupa variánsos szekció: eltérő pont mellett sincs eltérés-figyelmeztetés, csak tájékoztatás.
			var all = VariantGroups.SectionWarnings("A", 1, [(2, 30, 3), (3, 30, 2)]).ToList();
			Assert.Single(all);
			Assert.Contains("minden feladatának van változata", all[0]);

			// Vegyes: a variáns nélküli feladat jelzése (és az eltérés, ha csak néhány kerül ki).
			var mixed = VariantGroups.SectionWarnings("B", 1, [(2, 30, 3), (3, 30, 1)]).ToList();
			Assert.Contains(mixed, w => w.Contains("1 feladatnak nincs változata"));
			Assert.Contains(mixed, w => w.Contains("pontszáma vagy ideje eltér"));

			// Variáns nélkül: a régi szabály (mind kiadva → nincs figyelmeztetés).
			Assert.Empty(VariantGroups.SectionWarnings("C", 0, [(2, 30, 1), (3, 30, 1)]));
			Assert.Single(VariantGroups.SectionWarnings("C", 1, [(2, 30, 1), (3, 30, 1)]));
		}

		[Fact]
		public void The_test_question_shows_the_number_of_variants()
		{
			var cut = Render<QAView>(p => p.Add(c => c.question, new TestQuestion { Id = 1, Question = Q("2+2?", Group) }).Add(c => c.VariantCount, 3));
			var none = Render<QAView>(p => p.Add(c => c.question, new TestQuestion { Id = 2, Question = Q("Egyedül") }));

			Assert.Contains("3 változat – véletlen", cut.Markup);
			Assert.DoesNotContain("változat", none.Markup);
		}

		[Fact]
		public void A_pinned_test_question_shows_which_variant_everyone_gets()
		{
			var head = Q("2+2?", Group);
			var second = Q("3+3?", Group);
			var pinned = Render<QAView>(p => p
				.Add(c => c.question, new TestQuestion { Id = 1, QuestionId = second.Id, Question = second, FixedVariant = true })
				.Add(c => c.VariantCount, 2)
				.Add(c => c.Variants, new List<Question> { head, second }));

			Assert.Contains("2. változat – rögzített", pinned.Markup);
		}

		[Fact]
		public void Teacher_results_show_the_variant_each_student_received()
		{
			var tq = new TestQuestion { Id = 5, Score = 2, Question = Q("2+2?", Group) };
			var result = new UserResultToTeacher
			{
				UserName = "Diák",
				NoDecided = [],
				UserAnswers =
				[
					new QuestionResult { Id = 1, TestQuestionId = 5, ReplaceN = 1, QuestionText = "3+3?", Answers = [] },
					new QuestionResult { Id = 2, TestQuestionId = 5, ReplaceN = 2, QuestionText = "4+4?", Answers = [] },
					new QuestionResult { Id = 3, TestQuestionId = 5, ReplaceN = 3, Answers = [] },   // régi válasz: a tesztkérdés szövege
				],
			};
			var cut = Render<UsersResultView>(p => p.Add(c => c.UserResults, [result]).Add(c => c.TestQuestions, [tq]));

			cut.InvokeAsync(() => typeof(UsersResultView).GetMethod("ViewAnswer", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(cut.Instance, [result]));

			// A kártyák szövegei (a renderelés a megjelenítő gombjától függ; itt az összeállított nézetet nézzük).
			var cards = (System.Collections.IEnumerable)typeof(UsersResultView).GetField("questionResult", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cut.Instance)!;
			var texts = cards.Cast<object>().Select(c => (string)c.GetType().GetProperty("QText")!.GetValue(c)!).ToList();
			Assert.Equal(["3+3?", "4+4?", "2+2?"], texts);
		}
	}
}
