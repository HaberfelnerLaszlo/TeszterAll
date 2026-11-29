namespace TeszterLibrary.ViewModel
{
	/// <summary>Egy tanuló leckesora (lánc) – a szerver ChainView-jának másolata.</summary>
	public class ChainView
	{
		public int Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public Guid ClassId { get; set; }
		public DateTime StartedAt { get; set; }
		public DateTime? ClosedAt { get; set; }
		public bool CarryXp { get; set; }
		public int LessonCount { get; set; }
		public int CompletedCount { get; set; }
		public bool IsOpen { get; set; }
	}

	/// <summary>Új lánc indítása (a nyitott lezárul).</summary>
	public class ChainRestartRequest
	{
		/// <summary>true: az XP megmarad; false: nulláról indul.</summary>
		public bool CarryXp { get; set; } = true;
		public Guid? ClassId { get; set; }
		public string? Name { get; set; }
	}

	/// <summary>Egy témasegítség.</summary>
	public class TopicHelperView
	{
		public int Id { get; set; }
		public string Text { get; set; } = string.Empty;
		public int Sequence { get; set; }
		/// <summary>A tanuló már megnyitotta (a jelenlegi visszalépés után).</summary>
		public bool Opened { get; set; }
	}

	/// <summary>Egy megnyitott témasegítség a tanári nézethez.</summary>
	public class TopicHelperUsageView
	{
		public int TaskId { get; set; }
		public string Topic { get; set; } = string.Empty;
		public int Sequence { get; set; }
		public byte BackCount { get; set; }
		public DateTime OpenedAt { get; set; }
	}
}
