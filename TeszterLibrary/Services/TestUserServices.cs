using Microsoft.Extensions.Logging;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TeszterLibrary.Model;
using TeszterLibrary.ViewModel;
using TeszterLibrary.ViewModel.Test;

namespace TeszterLibrary.Services
{
	public class TestUserServices
	{
		private readonly TeszterApiService _service;
		private readonly ILogger<TestUserServices> _logger;
		public string ErrorMessage=string.Empty;
        public TestUserServices(TeszterApiService service, ILogger<TestUserServices> logger)
        {
            _service = service;
            _logger = logger;
        }
        public async Task<TestUser?> GetTestUser(int id)
		{
			var tu = await _service.Get<TestUser?>($"TUser/{id}");
			return tu;
		}
		/// <summary>
		/// Visszaadd egy testUser objectumot egy teszt, egy felhasználó alapján
		/// </summary>
		/// <param name="userId">Felhasználó azonosító</param>
		/// <param name="testId">Teszt azonosító</param>
		/// <returns></returns>
		public async Task<TestUser?> GetTestUser(Guid userId, int testId)
		{
			var tu = await _service.Get<TestUser?>($"TUser/TU/{userId}/{testId}");
			return tu;
		}
		/// <summary>
		/// Visszaadja egy adott teszt résztvevőinek tesztUser adatait.
		/// </summary>
		/// <param name="tId">Teszt azonosítója</param>
		/// <returns></returns>
		public async Task<List<TestUser>?> GetTestUsers(int tId)
		{
			// A TUser/Member a kitöltők számát adja (int[2]); a lista a TUser/TUsers végponton van (üresnél 404 → null).
			var list = await _service.Get<List<TestUser>?>($"TUser/TUsers/{tId}");
			return list;
		}
		/// <summary>
		/// Megaddja egy felhasználó összes még nem kész tesztjét.
		/// </summary>
		/// <param name="userId">Felhasználó azonosító</param>
		/// <returns></returns>
		public async Task<List<TestView>?> GetTests(Guid userId)
		{
			var tests = await _service.Get<List<TestView>?>($"TUser/Tests/{userId}");
			if ( tests == null ) { ErrorMessage = _service.ErrorMessage; return null; }
			return tests;
		}
		/// <summary>
		/// A tanuló által megválaszolt kérdések (a kapott változattal) az eredmény-nézethez.
		/// </summary>
		public async Task<List<QuestionView>?> GetAnsweredQuestions(int tUserId)
		{
			var response = await _service.Get<List<QuestionView>?>($"TUser/Answered/{tUserId}");
			if (response is null) ErrorMessage = _service.ErrorMessage;
			return response;
		}
		public async Task<List<QuestionView>?> GetTestQuestions(int tUserId)
		{
			var response = await _service.Get<List<QuestionView>?>($"TUser/Test/{tUserId}");
			if (response is null)
			{
				ErrorMessage = _service.ErrorMessage; 
				return null;
			}
			return response;
		}
		/// <summary>
		/// A tanuló kész tesztjeit adja vissza.
		/// </summary>
		/// <param name="tId">TUserId</param>
		/// <returns>TestResultToStudent</returns>
		public async Task<List<TestResultToStudent>?> GetReadyTests(Guid userId)
		{
			var response = await _service.Get<List<TestResultToStudent>?>($"TUser/Ready/{userId}");
			if (response is null)
			{
				ErrorMessage = _service.ErrorMessage; 
				return null;
			}
			return response;
		}
		/// <summary>
		/// A tesztet írok száma.
		/// </summary>
		/// <param name="testId">Teszt azonosítója</param>
		/// <returns></returns>
		public async Task<int[]?> GetActiveTestMemberCount(int testId)
		{
			var m = await _service.Get<int[]?>($"Tuser/Member/{testId}");
			return m;
		}
		/// <summary>
		/// Egy adott felhasznló összes tesztje.
		/// </summary>
		/// <param name="userId">Felhasználó azonosító</param>
		/// <returns></returns>
		public async Task<List<TestUser>?> GetAllUserTests(Guid userId)
		{
			var list = await _service.Get<List<TestUser>?>($"TUser/All/{userId}");
			return list;
		}
		public async Task<QuestionView?> GetQuestionResult(QuestionView questionView,int tUserId)
		{
			var response = await _service.Post<QuestionView>($"TUser/Result/{tUserId}",questionView);
			if (response is null) return null;
			return response;
		}
		public async Task<QuestionView?> GetQuestionCheck(QuestionView questionView,int tUserId)
		{
			// A tanuló azonosítójával a szerver a neki kiadott változattal ellenőriz (variánscsoport).
			var response = await _service.Post<QuestionView>(tUserId > 0 ? $"TUser/Check?tu={tUserId}" : "TUser/Check", questionView);
			if (response is null) return null;
			return response;
		}
		/// <summary>
		/// A következő segítség kérése gyakorló tesztben (a szerver rögzíti a megnyitást).
		/// </summary>
		/// <param name="tUserId">TestUser azonosító</param>
		/// <param name="testQuestionId">Tesztkérdés azonosító</param>
		/// <param name="answerId">Komplex feladatnál a részfeladat; üres = kérdés szintű segítség</param>
		/// <returns>A segítség, vagy null, ha nincs több / nem kérhető.</returns>
		public async Task<HelperView?> RequestHint(int tUserId, int testQuestionId, int? answerId)
		{
			var uri = $"TUser/Hint/{tUserId}/{testQuestionId}" + (answerId is int a ? $"?answerId={a}" : string.Empty);
			return await _service.PostAs<HelperView>(uri);
		}
		/// <summary>A tanuló megoldás-képei és (időkorlátos tesztnél) a csatolás határideje.</summary>
		/// <param name="allAttempts">Igaz: minden próbálkozás képe (az eredményoldalnak; a befejezés után már a következő próbálkozás az aktuális).</param>
		public async Task<SolutionImageState?> GetSolutionImages(int tUserId, bool allAttempts = false)
		{
			var response = await _service.Get<SolutionImageState?>($"TUser/SolutionImages/{tUserId}" + (allAttempts ? "?all=true" : string.Empty));
			if (response is null) ErrorMessage = _service.ErrorMessage;
			return response;
		}
		/// <summary>A webes tárba már elmentett kép csatolása egy tesztkérdéshez.</summary>
		public async Task<SolutionImageView?> AddSolutionImage(int tUserId, int testQuestionId, string url)
		{
			var response = await _service.PostAs<SolutionImageView>($"TUser/SolutionImages/{tUserId}", new SolutionImageUpload { TestQuestionId = testQuestionId, Url = url });
			if (response is null) ErrorMessage = _service.ErrorMessage;
			return response;
		}
		public async Task<bool> DeleteSolutionImage(int tUserId, int imageId)
		{
			var ok = await _service.Delete($"TUser/SolutionImages/{tUserId}/{imageId}");
			if (!ok) ErrorMessage = _service.ErrorMessage;
			return ok;
		}
		public async Task<TestUser?> AddTestUser(TestUser testUser)
		{
			try
			{
				var u = await _service.Post<TestUser?>("TUser",testUser);
				return u;
			}
			catch (Exception e)
			{
				ErrorMessage = e.Message;
				return null;
			}
		}
		public async Task<TestUser?> UpdateTestUser(TestUser testUser)
		{
			try
			{
				var u = await _service.Put<TestUser?>($"TUser/{testUser.Id}", testUser);
				return u;
			}
			catch (Exception e)
			{
				ErrorMessage=e.Message;
				return null;
			}
		}
	}
}
