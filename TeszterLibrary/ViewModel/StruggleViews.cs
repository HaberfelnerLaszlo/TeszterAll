namespace TeszterLibrary.ViewModel
{
	/// <summary>A nehézségjelző jelentése (API: GET Struggle): elakadt tanulók osztályonként.</summary>
	public class StruggleReportView
	{
		public DateTime From { get; set; }
		public DateTime To { get; set; }
		public List<StruggleClassView> Classes { get; set; } = new();
	}

	public class StruggleClassView
	{
		public string ClassId { get; set; } = string.Empty;
		public string ClassName { get; set; } = string.Empty;
		public int StudentCount { get; set; }
		public List<StruggleStudentView> Students { get; set; } = new();
	}

	public class StruggleStudentView
	{
		public Guid StudentId { get; set; }
		public string Name { get; set; } = string.Empty;
		/// <summary>Az álnév, amellyel a tanuló a mesterséges intelligencia jelentésében szerepel (pl. T-4F2A9C).</summary>
		public string Pseudonym { get; set; } = string.Empty;
		/// <summary>1 = figyelem, 2 = kritikus.</summary>
		public byte Severity { get; set; }
		public List<StruggleSignalView> Signals { get; set; } = new();
	}

	public class StruggleSignalView
	{
		/// <summary>RepeatedBack, FailsAfterHelp, Abandoned, LowAccuracy, LowPracticeTest, NoImprovement.</summary>
		public string Kind { get; set; } = string.Empty;
		public byte Severity { get; set; }
		public string Topic { get; set; } = string.Empty;
		public string Detail { get; set; } = string.Empty;
		public int? TaskId { get; set; }
		public int? TestId { get; set; }
	}
}
