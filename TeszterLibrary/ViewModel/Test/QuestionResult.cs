namespace TeszterLibrary.ViewModel.Test
{
    public class QuestionResult
    {
        /// <summary>
        /// A TestQuestionUserId a beazonosításhoz módosítás esetén.
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// A teszt kérdés azonosítója
        /// </summary>
        public int TestQuestionId { get; set; }
        /// <summary>
        /// Kérdésre kapható pontok. Vagy viszza fele a kérdésre kapott pontok.
        /// </summary>
        public int Score { get; set; }
        /// <summary>
        /// A kérdésre fordítható idő
        /// </summary>
        public int Time { get; set; }
        /// <summary>
        /// A válaszok melyik próbálkozásnál voltak.
        /// </summary>
        public int ReplaceN {  get; set; }
        /// <summary>
        /// A válaszok.
        /// </summary>
        public List<AnswerView>? Answers { get; set; }
        /// <summary>
        /// A kérdéshez tartozó összes segítség száma.
        /// </summary>
        public int HelperCount { get; set; }
        /// <summary>
        /// A tanuló által megnyitott segítségek (gyakorló tesztben), a megnyitás sorrendjében.
        /// </summary>
        public List<HelperView> OpenedHelpers { get; set; } = new();
        /// <summary>
        /// A tanulónak kiadott kérdés azonosítója (variánscsoportnál a kapott változat).
        /// </summary>
        public Guid? QuestionId { get; set; }
        /// <summary>
        /// A tanulónak kiadott kérdés szövege (variánscsoportnál eltérhet a tesztkérdésétől); üres = a tesztkérdésé.
        /// </summary>
        public string? QuestionText { get; set; }
        /// <summary>
        /// A tesztkérdésnél képes megoldás kérve (kézi pontozás).
        /// </summary>
        public bool SolutionImage { get; set; }
        /// <summary>
        /// A tanuló ehhez a próbálkozáshoz feltöltött megoldás-képei.
        /// </summary>
        public List<SolutionImageView> SolutionImages { get; set; } = new();

    }
}
