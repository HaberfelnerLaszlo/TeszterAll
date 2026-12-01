using System.Reflection;

using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components;
using TeszterLibrary.Components.Teszt;
using TeszterLibrary.Model;

using TeszterTests.Helpers;

namespace TeszterTests.Components
{
	/// <summary>
	/// A teszt szekciói a varázslóban. Régen a szekciópanel a hívó listájába írt (minden megnyitáskor újabb
	/// Elmélet/Gyakorlat, Mégsem esetén is), a hívó pedig a listát önmagával bővítette, így minden szekció duplán
	/// szerepelt; a kérdésnél a szekcióválasztó a mentetlen szekciók 0 azonosítóját írta be, és a meglévő
	/// hozzárendelést nem mutatta.
	/// </summary>
	public class SectionComponentTests : BunitContext
	{
		public SectionComponentTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
			Services.AddSingleton(ToastRecorder.Create(out _));
		}

		private static T Field<T>(object instance, string name)
			=> (T)instance.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(instance)!;

		private static void Call(object instance, string name, params object?[] args)
			=> instance.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(instance, args);

		[Fact]
		public void An_empty_test_gets_the_two_default_sections_without_touching_the_callers_list()
		{
			var callers = new List<Section>();

			var cut = Render<SectionDialog>(p => p.Add(c => c.Content, callers));

			Assert.Equal(["Elmélet", "Gyakorlat"], Field<List<Section>>(cut.Instance, "working").Select(s => s.Name));
			Assert.Empty(callers);
		}

		[Fact]
		public void Existing_sections_are_not_duplicated_and_edits_stay_in_the_copy()
		{
			var callers = new List<Section>
			{
				new() { Id = 1, Name = "Elmélet", TestId = 11 },
				new() { Id = 2, Name = "Gyakorlat", TestId = 11 },
				new() { Id = 3, Name = "Számítási feladatok", TestId = 11, Count = 2 },
			};

			var cut = Render<SectionDialog>(p => p.Add(c => c.Content, callers));
			var working = Field<List<Section>>(cut.Instance, "working");
			cut.InvokeAsync(() =>
			{
				Call(cut.Instance, "OnOpenAdd");
				typeof(SectionDialog).GetField("sectionName", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(cut.Instance, "Gyakorlat");
				Call(cut.Instance, "OnClose");   // már van ilyen nevű: nem kerül be
				typeof(SectionDialog).GetField("sectionName", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(cut.Instance, "Szöveges");
				Call(cut.Instance, "OnClose");
			});

			Assert.Equal([1, 2, 3, 0], working.Select(s => s.Id));
			Assert.Equal(2, working.Single(s => s.Id == 3).Count);
			Assert.Equal(3, callers.Count);
			Assert.DoesNotContain(callers, s => working.Contains(s));   // másolat, nem ugyanazok a példányok
		}

		private static TestQuestion NewTestQuestion(int sectionId = 0) => new()
		{
			Id = 5,
			SectionId = sectionId,
			Question = new Question
			{
				Text = "Mennyi 2+2?",
				QType = QuestionType.SC,
				Answers = [new Answer { Id = 1, Sequence = 1, Text = "4", Right = true }, new Answer { Id = 2, Sequence = 2, Text = "5" }],
			},
		};

		[Fact]
		public void Only_saved_sections_can_be_chosen_and_the_assignment_is_kept()
		{
			var question = NewTestQuestion(sectionId: 20);
			var sections = new List<Section> { new() { Id = 10, Name = "Elmélet" }, new() { Id = 20, Name = "Számítás" }, new() { Id = 0, Name = "Mentetlen" } };

			var cut = Render<QAView>(p => p.Add(c => c.question, question).Add(c => c.sections, sections));
			var options = (IEnumerable<Section>)typeof(QAView).GetProperty("SectionOptions", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cut.Instance)!;

			Assert.Equal(["(nincs)", "Elmélet", "Számítás"], options.Select(s => s.Name));
			Assert.Equal("20", cut.FindComponent<FluentSelect<Section, string>>().Instance.Value);

			cut.InvokeAsync(() => Call(cut.Instance, "SectionChanged", "10"));
			Assert.Equal(10, question.SectionId);
			cut.InvokeAsync(() => Call(cut.Instance, "SectionChanged", "0"));
			Assert.Equal(0, question.SectionId);
			cut.InvokeAsync(() => Call(cut.Instance, "SectionChanged", "99"));   // nem létező szekció
			Assert.Equal(0, question.SectionId);
		}

		[Fact]
		public void Without_sections_there_is_no_selector()
		{
			var cut = Render<QAView>(p => p.Add(c => c.question, NewTestQuestion()).Add(c => c.sections, new List<Section>()));

			Assert.Empty(cut.FindComponents<FluentSelect<Section, string>>());
		}
	}
}
