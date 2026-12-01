using TeszterLibrary.Model;

namespace TeszterLibrary.Services
{
	public class QuestionServices
	{
		#region Private members
		private readonly TeszterApiService _service;
		public string Error = string.Empty;
		#endregion
		#region Constructor
		public QuestionServices(TeszterApiService service)
		{
			_service = service;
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
		/// <summary>Piszkozat kérdés jóváhagyása (csak a saját kérdés); utána tesztbe tehető.</summary>
		public async Task<bool> ApproveAsync(Guid id)
		{
			var ok = await _service.PutEmpty($"Question/{id}/Approve");
			if (!ok) Error = _service.ErrorMessage;
			return ok;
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
