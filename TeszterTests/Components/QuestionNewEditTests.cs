using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

using TeszterLibrary.Components.Teszt;
using TeszterLibrary.Model;

using TeszterTests.Helpers;

namespace TeszterTests.Components
{
	/// <summary>
	/// A kérdésszerkesztő válaszai. Régen az első kirajzolás után minden kérdéshez két üres válasz került, így egy
	/// meglévő kérdés mentésekor üres válaszszöveg is elment, és a szerver 400-zal elutasította.
	/// </summary>
	public class QuestionNewEditTests : BunitContext
	{
		public QuestionNewEditTests()
		{
			JSInterop.Mode = JSRuntimeMode.Loose;
			Services.AddFluentUIComponents();
			Services.AddSingleton(ToastRecorder.Create(out _));
			Services.AddSingleton<TeszterLibrary.Services.Images.IImageStorage>(new NoImages());   // a szövegszerkesztőhöz
		}

		/// <summary>A szövegszerkesztő képtárolója: itt nem használjuk.</summary>
		private sealed class NoImages : TeszterLibrary.Services.Images.IImageStorage
		{
			public string RequestPath => "/uploads";
			public Task<TeszterLibrary.Services.Images.ImageSaveResult> SaveDataUriAsync(string dataUri, CancellationToken ct = default) => throw new NotSupportedException();
			public Task<TeszterLibrary.Services.Images.SanitizedHtml> ProcessEditorHtmlAsync(string html, CancellationToken ct = default) => throw new NotSupportedException();
			public bool TryResolve(string fileName, out string physicalPath, out string contentType) { physicalPath = contentType = string.Empty; return false; }
		}

		private IRenderedComponent<QuestionNewEdit> RenderEditor(Question question, bool isNew)
			=> Render<QuestionNewEdit>(p => p.Add(c => c.newQuestion, question).Add(c => c.New, isNew));

		[Fact]
		public void Editing_keeps_only_the_questions_own_answers()
		{
			var id = Guid.NewGuid();
			var question = new Question
			{
				Id = id, Title = "Geometria", Text = "Háromszög külső szögeinek összege?", QType = QuestionType.SC, Score = 2,
				Answers = [new Answer { Id = 1, QuestionId = id, Sequence = 1, Right = true, Text = "360°" }, new Answer { Id = 2, QuestionId = id, Sequence = 2, Text = "180°" }],
				Helpers = [new AnswerHelper { Id = 5, QuestionId = id, Sequence = 1, Text = "Tipp" }],
			};

			var cut = RenderEditor(question, isNew: false);
			cut.Render();   // újrarajzolás után sem jön be új elem

			Assert.Equal([1, 2], cut.Instance.newAnswers.Select(a => a.Id));
			Assert.All(cut.Instance.newAnswers, a => Assert.False(string.IsNullOrEmpty(a.Text)));
		}

		[Fact]
		public void A_new_question_starts_with_two_empty_answers()
		{
			var cut = RenderEditor(new Question(), isNew: true);
			cut.Render();

			Assert.Equal([1, 2], cut.Instance.newAnswers.Select(a => a.Sequence));
		}

		[Fact]
		public void Open_answer_is_also_saved_as_the_expected_answer()
		{
			// A kiértékelés a RightAnswer-t hasonlítja; a szerkesztő csak a Text mezőt mutatja.
			var open = QuestionNewEdit.PrepareAnswers(QuestionType.Open, [new Answer { Sequence = 1, Text = " 42 " }]);
			Assert.Equal("42", Assert.Single(open).RightAnswer);

			// Más típusnál a RightAnswer nem változik.
			var sc = QuestionNewEdit.PrepareAnswers(QuestionType.SC, [new Answer { Text = "a", Right = true }, new Answer { Text = "b" }]);
			Assert.All(sc, a => Assert.Equal(string.Empty, a.RightAnswer));
		}
	}
}
