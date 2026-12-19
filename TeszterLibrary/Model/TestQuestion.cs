
namespace TeszterLibrary.Model
{
    /// <summary>
    /// A tesztben használt kérdések. A pontszámot és az időt lehet módosítani. Külön mentődik az eredetitől.
    /// </summary>
    public class TestQuestion
    {
        public int Id { get; set; }
        public int TestId { get; set; }
        public Guid QuestionId { get; set; }
        public int Score { get; set; }
        public int Time { get; set; }
        //public Test Test { get; set; }
        public Question Question { get; set; }
        /// <summary>
        /// A szakasz azonosítója 0 esetén teszt nincs szakaszolva. A 0 az alapéertelmezett érték.
        /// </summary>
        public int SectionId { get; set; } = 0;
        /// <summary>
        /// Ebben a tesztben a tanuló képen csatolja a megoldását (kézi pontozás). Tesztbe tételkor a kérdés
        /// RequiresSolutionImage értékét kapja, a tanár tesztenként átállíthatja.
        /// </summary>
        public bool SolutionImage { get; set; }
        /// <summary>
        /// Variánscsoportba tartozó kérdésnél: true = minden tanuló pontosan ezt a változatot (QuestionId) kapja;
        /// false (alapértelmezett) = tanulónként véletlen változat a csoport jóváhagyott tagjai közül.
        /// </summary>
        public bool FixedVariant { get; set; } = false;

    }
}
