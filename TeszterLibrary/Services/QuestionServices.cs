using TeszterLibrary.Model;
using TeszterLibrary.Services.Images;

namespace TeszterLibrary.Services
{
	public class QuestionServices
	{
		#region Private members
		private readonly TeszterApiService _service;
		private readonly IImageStorage? _images;
		public string Error = string.Empty;
		#endregion
		#region Constructor
		/// <param name="images">A képtár (a webszerveren); a jóváhagyáskor ide kerülnek a beágyazott képek. Nélküle (pl. tesztben) a jóváhagyás képmentés nélkül fut.</param>
		public QuestionServices(TeszterApiService service, IImageStorage? images = null)
		{
			_service = service;
			_images = images;
		}
		#endregion
		#region Public methods
		public async Task<Question> GetQuestion(Guid id)
		{
			var q = await _service.Get<Question>($"Question/{id}");
			return q;
		}
		/// <summary>
		/// This method returns the list of product
		/// </summary>
		/// <returns></returns>
		public async Task<List<Question>?> GetQuestions()
		{
			var list = await _service.Get<List<Question>>("Question");
			if (list == null) { Error = _service.ErrorMessage; return default; }
			return list;
		}
		public async Task<List<Question>?> GetQuestions(Guid UserId)
		{
			var list = await _service.Get<List<Question>>("Question");
			if (list == null) { Error = _service.ErrorMessage; return default; }
			return list.Where(q => q.CreatedBy == UserId).ToList();
		}
		/// <summary>
		/// Piszkozat kérdés jóváhagyása (csak a saját kérdés); utána tesztbe tehető. Előtte a beágyazott (data:image) képeket –
		/// pl. az AI által rajzolt ábrákat – a képtárba menti és a kérdésben a /uploads/… címükre cseréli, ahogy a szerkesztő
		/// mentése is. Képre váró ([KÉP: …]) kérdést nem hagy jóvá. Siker esetén a friss kérdést adja vissza, különben null-t
		/// (az ok az <see cref="Error"/>-ban).
		/// </summary>
		public async Task<Question?> ApproveAsync(Guid id)
		{
			Error = string.Empty;
			var question = await _service.Get<Question>($"Question/{id}");
			if (question is null)
			{
				Error = _service.ErrorMessage;
				return null;
			}
			if (question.NeedsImage)
			{
				Error = "A kérdés képre vár: illeszd be a képet a szerkesztőben a [KÉP: …] jelölő helyére, és töröld a jelölőt.";
				return null;
			}
			if (!await StoreEmbeddedImagesAsync(question)) return null;
			if (!await _service.PutEmpty($"Question/{id}/Approve"))
			{
				Error = _service.ErrorMessage;
				return null;
			}
			question.Status = QuestionStatus.Approved;
			return question;
		}

		/// <summary>A kérdés szövegeiben lévő beágyazott képek mentése a képtárba (és a kérdés frissítése a szerveren).</summary>
		private async Task<bool> StoreEmbeddedImagesAsync(Question question)
		{
			if (_images is null) return true;
			var warnings = new List<string>();
			var changed = false;
			async Task<string> Store(string text)
			{
				if (string.IsNullOrEmpty(text) || !text.Contains("data:image", StringComparison.OrdinalIgnoreCase)) return text;
				var result = await _images.ProcessEditorHtmlAsync(text);
				if (result.IsRejected || result.Warnings.Count > 0)
				{
					warnings.AddRange(result.Warnings);
					return text;
				}
				changed = true;
				return result.Html;
			}
			question.Text = await Store(question.Text);
			foreach (var a in question.Answers ?? new()) a.Text = await Store(a.Text);
			foreach (var h in question.Helpers ?? new()) h.Text = await Store(h.Text);
			if (warnings.Count > 0)
			{
				Error = "A kérdés képeit nem sikerült menteni: " + string.Join(" ", warnings.Distinct());
				return false;
			}
			if (!changed) return true;
			var updated = await UpdateQuestionAsync(question);
			if (updated is null) return false;
			question.Text = updated.Text;
			question.Answers = updated.Answers;
			question.Helpers = updated.Helpers;
			return true;
		}
		/// <summary>A kérdés segítség-javaslatainak jóváhagyása (csak a saját kérdés); utána a tanulók is kérhetik őket.</summary>
		public async Task<bool> ApproveHelpersAsync(Guid id)
		{
			var ok = await _service.PutEmpty($"Question/{id}/ApproveHelpers");
			if (!ok) Error = _service.ErrorMessage;
			return ok;
		}
		/// <summary>
		/// Variáns (másolat) készítése a kérdésből: a két kérdés egy variánscsoportba kerül, a tesztben a tanuló az egyiket
		/// kapja. Az új kérdést adja vissza (utána szerkeszthető), vagy null-t.
		/// </summary>
		public async Task<Question?> CreateVariantAsync(Guid id)
		{
			var copy = await _service.PostAs<Question>($"Question/{id}/Variant");
			if (copy is null) Error = _service.ErrorMessage;
			return copy;
		}
		/// <summary>A kérdés kivétele a variánscsoportjából (csak a saját kérdés).</summary>
		public async Task<bool> LeaveVariantGroupAsync(Guid id)
		{
			var ok = await _service.PutEmpty($"Question/{id}/LeaveVariant");
			if (!ok) Error = _service.ErrorMessage;
			return ok;
		}
		/// <summary>Csoport nélküli saját kérdés felvétele a <paramref name="targetId"/> kérdés variánscsoportjába (azonos típus).</summary>
		public async Task<bool> JoinVariantGroupAsync(Guid id, Guid targetId)
		{
			var ok = await _service.PutEmpty($"Question/{id}/JoinVariant/{targetId}");
			if (!ok) Error = _service.ErrorMessage;
			return ok;
		}
		public async Task<List<Question>> SearchQuestion(string search)
		{
			var list = await _service.Get<List<Question>>("Question");
			return list.Where(q => q.Title.Contains(search) || q.Text.Contains(search)).ToList();
		}
		/// <summary>
		/// This method add a new product to the DbContext and saves it
		/// </summary>
		/// <param name="product"></param>
		/// <returns></returns>
		public async Task<Question> AddQuestionAsync(Question question)
		{
			try
			{
				// A szerver a mentett kérdést adja vissza (a válaszok és segítők valódi azonosítóival); régen a bemenet
				// ment vissza, így a kliens ideiglenes azonosítókkal dolgozott tovább.
				var v = await _service.Post("Question",question);
				if (v is null)
				{
					Error = _service.ErrorMessage;
					return default;
				}
				return v;
			}
			catch (Exception)
			{
				throw;
			}
		}
		/// <summary>
		/// This method update and existing product and saves the changes
		/// </summary>
		/// <param name="question"></param>
		/// <returns></returns>
		public async Task<Question?> UpdateQuestionAsync(Question question)
		{
			try
			{
				var q =await _service.Put($"Question/{question.Id}",question);
				if (q is null) Error = _service.ErrorMessage;
				return q;
			}
			catch (Exception)
			{
				return null;
			}
		}
		/// <summary>
		/// This method removes and existing product from the DbContext and saves it
		/// </summary>
		/// <param name="question"></param>
		/// <returns></returns>
		public async Task DeleteQuestionAsync(Question question)
		{
			try
			{
				var v = await _service.Delete($"Question/{question.Id}");
			}
			catch (Exception)
			{
				throw;
			}
		}
		public async Task DeleteAnswer(int answerId)
        {
            try
            {
                var v = await _service.Delete($"Question/Answer/{answerId}");
            }
            catch (Exception)
            {
                throw;
            }
        }
		public async Task DeleteAnswerHelper(int Id)
        {
            try
            {
                var v = await _service.Delete($"Question/helper/{Id}");
            }
            catch (Exception)
            {
                throw;
            }
        }
        #endregion
    }
}
