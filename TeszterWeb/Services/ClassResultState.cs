using TeszterLibrary.ViewModel;

namespace TeszterWeb.Services
{
	/// <summary>
	/// A Matek eredmények (/ClassResult) lap állapota a kapcsolat (circuit) idejére: a kiválasztott csoport, a két tanulólista és
	/// a lekért eredmények. Egy tanuló eredményét megnézve és visszalépve így megmarad, mi volt kiválasztva (régen újraindult).
	/// </summary>
	public sealed class ClassResultState
	{
		public string GroupId { get; set; } = string.Empty;
		public List<ClassResultMember> Members { get; } = new();
		public List<ClassResultMember> ResultMembers { get; } = new();
		public List<ResultClassView> Results { get; set; } = new();
		/// <summary>Mindenki a jobb oldali listában van (a „Mindenki” gomb tiltva).</summary>
		public bool AllSelected { get; set; }
	}

	public sealed class ClassResultMember
	{
		public Guid Id { get; set; }
		public string DisplayName { get; set; } = string.Empty;
		/// <summary>"HasLesson" vagy "NoLesson".</summary>
		public string Style { get; set; } = "NoLesson";
	}
}
