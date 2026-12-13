namespace TeszterLibrary.ViewModel.Test
{
    /// <summary>Egy feltöltött megoldás-kép (a szerver SolutionImageView-ja).</summary>
    public class SolutionImageView
    {
        public int Id { get; set; }
        public int TestQuestionId { get; set; }
        public int Attempt { get; set; }
        public string Url { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
    /// <summary>Megoldás-kép regisztrálása (a kép már a webes tárban van).</summary>
    public class SolutionImageUpload
    {
        public int TestQuestionId { get; set; }
        public string Url { get; set; } = string.Empty;
    }
    /// <summary>A tanuló megoldás-képei és a feltöltés határideje (időkorlátos tesztnél).</summary>
    public class SolutionImageState
    {
        public List<SolutionImageView> Images { get; set; } = new();
        /// <summary>Utólagos csatolás határideje; üres = időkorlát nélküli teszt.</summary>
        public DateTime? Deadline { get; set; }
        /// <summary>Időkorlátos tesztnél: a legutóbbi próbálkozás képet kérő, megválaszolt tesztkérdései.</summary>
        public List<int> PendingQuestionIds { get; set; } = new();
    }
}
