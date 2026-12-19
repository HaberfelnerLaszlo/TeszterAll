using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.Teszt;
using TeszterLibrary.ViewModel.Test;

using TeszterTests.Helpers;

namespace TeszterTests.Components
{
	/// <summary>Lezárt teszt kártyája: a „Másolat új tesztként” gomb a lezárt tesztet adja vissza a szülőnek.</summary>
	public class ClosedTestCardTests : BunitContext
	{
		public ClosedTestCardTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
			Services.AddSingleton(ToastRecorder.Create(out _));
		}

		[Fact]
		public void Copy_button_returns_the_closed_test()
		{
			TestResultToTeacher? copied = null;
			var item = new TestResultToTeacher { TestId = 7, Title = "Témazáró" };
			var cut = Render<ClosedTestCard>(p => p
				.Add(c => c.TestItem, item)
				.Add(c => c.Copy, EventCallback.Factory.Create<TestResultToTeacher>(this, t => copied = t)));

			cut.FindAll("fluent-button, button").First(b => b.TextContent.Contains("Másolat új tesztként")).Click();

			Assert.Same(item, copied);
		}

		[Fact]
		public void Without_a_copy_handler_there_is_no_copy_button()
		{
			var cut = Render<ClosedTestCard>(p => p.Add(c => c.TestItem, new TestResultToTeacher { TestId = 7, Title = "Témazáró" }));

			Assert.DoesNotContain("Másolat új tesztként", cut.Markup);
		}
	}
}
