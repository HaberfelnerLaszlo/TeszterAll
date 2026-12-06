using TeszterLibrary.Model;

namespace TeszterLibrary.Extensions
{
    /// <summary>
    /// Variánscsoport (ugyanannak a feladatnak a változatai) a kliensen: a tesztbe a feladat csak egyszer kerülhet,
    /// a tanuló a csoport egyik változatát kapja (a szerver választ).
    /// Főkérdés: az a tag, amelynek Id-ja a csoport azonosítója (a szerver így képzi); ha ilyen nincs a listában
    /// (régi adat), a csoport első tagja.
    /// </summary>
    public static class VariantGroups
    {
        /// <summary>A kérdés (vagy a variánscsoportjának egy tagja) már a tesztben van-e.</summary>
        public static bool IsInTest(Question question, IEnumerable<TestQuestion> testQuestions)
            => testQuestions.Any(t => t.QuestionId == question.Id
                || (question.VariantGroupId is Guid g && t.Question?.VariantGroupId == g));

        /// <summary>A kérdés variánscsoportjának mérete a megadott kérdések között (1, ha nincs csoportja).</summary>
        public static int Count(Question? question, IEnumerable<Question> all)
            => question?.VariantGroupId is Guid g ? Math.Max(1, all.Count(q => q.VariantGroupId == g)) : 1;

        /// <summary>Főkérdés-e (csoport nélküli kérdés is az): a listákban csak ezek jelennek meg önálló sorként.</summary>
        public static bool IsHead<T>(T question, IEnumerable<T> all) where T : Question
        {
            if (question.VariantGroupId is not Guid g || question.Id == g) return true;
            var members = all.Where(q => q.VariantGroupId == g).ToList();
            return !members.Any(q => q.Id == g) && members.FirstOrDefault()?.Id == question.Id;
        }

        /// <summary>A kérdés variánscsoportjának tagjai, a főkérdés elöl (csoport nélkül: csak maga a kérdés).</summary>
        public static List<T> Members<T>(T question, IEnumerable<T> all) where T : Question
        {
            if (question.VariantGroupId is not Guid g) return [question];
            var members = all.Where(q => q.VariantGroupId == g).ToList();
            if (members.Count == 0) return [question];
            return members.OrderBy(q => q.Id == g ? 0 : 1).ToList();   // stabil: a többi a lista sorrendjében
        }

        /// <summary>A csoport piszkozat tagjai (jóváhagyásig a tanulók nem kapják).</summary>
        public static int DraftCount<T>(T question, IEnumerable<T> all) where T : Question
            => question.VariantGroupId is null ? 0 : Members(question, all).Count(q => q.IsDraft);

        /// <summary>
        /// Szekció figyelmeztetései a variánsok szerint. <paramref name="variantCounts"/>: feladatonként a (jóváhagyott)
        /// változatok száma (1 = nincs variánsa). <paramref name="count"/>: tanulónként kiadott feladat (0 = mind).
        /// Csupa variánsos szekcióban nincs pont-/időeltérés figyelmeztetés (a változatok a tesztkérdés pontját kapják);
        /// vegyesnél jelzi a variáns nélküli feladatokat.
        /// </summary>
        public static IEnumerable<string> SectionWarnings(string name, int count, IReadOnlyList<(int Score, int Time, int Variants)> tasks)
        {
            if (tasks.Count == 0) yield break;
            var withVariants = tasks.Count(t => t.Variants > 1);
            var allVariants = withVariants == tasks.Count;
            if (withVariants > 0 && !allVariants)
            {
                yield return $"A(z) {name} szekcióban {tasks.Count - withVariants} feladatnak nincs változata: ezt minden tanuló ugyanúgy kapja.";
            }
            if (allVariants)
            {
                yield return $"A(z) {name} szekció minden feladatának van változata: a tanulók eltérő változatokat kapnak.";
                yield break;
            }
            if (count > 0 && count < tasks.Count
                && (tasks.Select(t => t.Score).Distinct().Count() > 1 || tasks.Select(t => t.Time).Distinct().Count() > 1))
            {
                yield return $"A(z) {name} szekció kérdéseinek pontszáma vagy ideje eltér: a tanulók eltérő maximális pontszámot kaphatnak.";
            }
        }
    }
}
