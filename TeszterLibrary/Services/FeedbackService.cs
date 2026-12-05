using TeszterLibrary.ViewModel;

namespace TeszterLibrary.Services
{
	/// <summary>
	/// Visszajelzések (TeszterData: FeedbackController). Áramkörönként (felhasználónként) egy példány: a fejléc
	/// jelzője (olvasatlan válaszok) és az admin-jog itt van, a <see cref="Changed"/> esemény frissíti a fejlécet,
	/// ha a felhasználó megnézi a válaszokat.
	/// </summary>
	public class FeedbackService(TeszterApiService api)
	{
		private bool? _isAdmin;

		/// <summary>Az utolsó sikertelen hívás hibaüzenete.</summary>
		public string ErrorMessage { get; private set; } = string.Empty;

		/// <summary>Ennyi saját visszajelzésre jött még nem látott válasz (a legutóbbi lekérdezés szerint).</summary>
		public int UnreadCount { get; private set; }

		/// <summary>Az olvasatlan válaszok száma megváltozott.</summary>
		public event Action? Changed;

		public async Task<FeedbackView?> SendAsync(FeedbackCreateRequest request)
		{
			var created = Remember(await api.PostAs<FeedbackView>("Feedback", request));
			if (created is null && api.LastStatusCode == System.Net.HttpStatusCode.TooManyRequests)
			{
				ErrorMessage = "Rövid idő alatt túl sok visszajelzés érkezett tőled. Kérjük, próbáld újra egy óra múlva.";
			}
			return created;
		}

		public async Task<List<FeedbackView>> MineAsync()
			=> Remember(await api.Get<List<FeedbackView>>("Feedback/Mine")) ?? [];

		/// <summary>Az olvasatlan válaszok számának frissítése (hiba esetén a régi marad, a fejléc ne villogjon).</summary>
		public async Task<int> RefreshUnreadAsync()
		{
			var count = await api.Get<int?>("Feedback/Mine/Unread");
			if (count is int c) SetUnread(c);
			return UnreadCount;
		}

		/// <summary>A saját válaszok olvasottnak jelölése (a „Visszajelzéseim” oldal megnyitásakor).</summary>
		public async Task MarkSeenAsync()
		{
			if (await api.PutEmpty("Feedback/Mine/Seen")) SetUnread(0);
		}

		/// <summary>Kezelheti-e a hívó a visszajelzéseket. Áramkörönként egyszer kérdezi le (hibánál nem admin).</summary>
		public async Task<bool> IsAdminAsync()
		{
			if (_isAdmin is bool known) return known;
			var result = await api.Get<bool?>("Feedback/IsAdmin");
			if (result is bool b) _isAdmin = b;
			return result ?? false;
		}

		/// <summary>Az összes visszajelzés (admin), opcionálisan állapotra szűrve.</summary>
		public async Task<List<FeedbackView>?> AllAsync(FeedbackStatus? status = null)
			=> Remember(await api.Get<List<FeedbackView>>(status is FeedbackStatus s ? $"Feedback?status={s}" : "Feedback"));

		public async Task<FeedbackView?> UpdateAsync(int id, FeedbackUpdateRequest request)
			=> Remember(await api.PutAs<FeedbackView>($"Feedback/{id}", request));

		public async Task<bool> DeleteAsync(int id)
		{
			var ok = await api.Delete($"Feedback/{id}");
			ErrorMessage = ok ? string.Empty : api.ErrorMessage;
			return ok;
		}

		private T? Remember<T>(T? value)
		{
			ErrorMessage = value is null ? api.ErrorMessage : string.Empty;
			return value;
		}

		private void SetUnread(int count)
		{
			if (count == UnreadCount) return;
			UnreadCount = count;
			Changed?.Invoke();
		}
	}
}
