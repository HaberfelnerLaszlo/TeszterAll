namespace TeszterLibrary.ViewModel
{
	/// <summary>A visszajelzés fajtája (API: TeszterData.Data.FeedbackCategory; a számértékek egyeznek).</summary>
	public enum FeedbackCategory : byte
	{
		Bug = 1,
		Idea = 2,
		Question = 3,
	}

	/// <summary>A visszajelzés feldolgozási állapota (API: TeszterData.Data.FeedbackStatus; a számértékek egyeznek).</summary>
	public enum FeedbackStatus : byte
	{
		New = 1,
		InProgress = 2,
		Resolved = 3,
		Rejected = 4,
	}

	/// <summary>Új visszajelzés (API: POST Feedback). A beküldő a tokenből jön, nem innen.</summary>
	public class FeedbackCreateRequest
	{
		public FeedbackCategory Category { get; set; } = FeedbackCategory.Bug;
		public string Message { get; set; } = string.Empty;
		/// <summary>A képernyőkép címe a webszerveren (/uploads/...), ha a felhasználó csatolta.</summary>
		public string? ScreenshotUrl { get; set; }
		public string PageUrl { get; set; } = string.Empty;
		public string PageTitle { get; set; } = string.Empty;
		public string AppVersion { get; set; } = string.Empty;
		public string UserAgent { get; set; } = string.Empty;
		public string Viewport { get; set; } = string.Empty;
	}

	/// <summary>Állapotváltás és válasz (API: PUT Feedback/{id}, csak adminnak).</summary>
	public class FeedbackUpdateRequest
	{
		public FeedbackStatus Status { get; set; }
		public string? Reply { get; set; }
	}

	/// <summary>Egy visszajelzés (API: GET Feedback, GET Feedback/Mine).</summary>
	public class FeedbackView
	{
		public int Id { get; set; }
		public Guid UserId { get; set; }
		public string UserName { get; set; } = string.Empty;
		public string Role { get; set; } = string.Empty;
		public FeedbackCategory Category { get; set; }
		public string Message { get; set; } = string.Empty;
		public string? ScreenshotUrl { get; set; }
		public string PageUrl { get; set; } = string.Empty;
		public string PageTitle { get; set; } = string.Empty;
		public string AppVersion { get; set; } = string.Empty;
		public string UserAgent { get; set; } = string.Empty;
		public string Viewport { get; set; } = string.Empty;
		public DateTime CreatedAt { get; set; }
		public FeedbackStatus Status { get; set; }
		public string? Reply { get; set; }
		public DateTime? RepliedAt { get; set; }
		public bool ReplySeen { get; set; }
		public DateTime? UpdatedAt { get; set; }
	}

	/// <summary>A visszajelzések magyar feliratai (egy helyen, a dialógus és a listák közösen használják).</summary>
	public static class FeedbackText
	{
		/// <summary>Az üzenet leghosszabb engedett hossza (az API is ennyit enged).</summary>
		public const int MaxMessageLength = 4000;

		public static string Label(this FeedbackCategory category) => category switch
		{
			FeedbackCategory.Bug => "Hiba",
			FeedbackCategory.Idea => "Ötlet",
			FeedbackCategory.Question => "Kérdés",
			_ => category.ToString(),
		};

		public static string Label(this FeedbackStatus status) => status switch
		{
			FeedbackStatus.New => "Új",
			FeedbackStatus.InProgress => "Folyamatban",
			FeedbackStatus.Resolved => "Megoldva",
			FeedbackStatus.Rejected => "Elutasítva",
			_ => status.ToString(),
		};

		public static string RoleLabel(string role) => role switch
		{
			"Teacher" => "tanár",
			"Student" => "diák",
			_ => "ismeretlen szerepkör",
		};
	}
}
