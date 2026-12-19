using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;

using TeszterLibrary.Extensions;
using TeszterLibrary.Model;

namespace TeszterLibrary.Services
{
    /// <summary>
    /// Teszt közzététele: a tesztírók felvétele (a már felvettek kihagyásával), a szekciók és a teszt mentése
    /// <see cref="Test.IsPublished"/> = true értékkel, kérésre Teams-feladat létrehozása.
    /// A piszkozatból indított közzététel (PublicTest) és az új teszt varázslója is ezt használja: régen a varázsló
    /// „Publikálás” lépése csak a teszt mezőit mentette, így a teszt a tesztírók nélkül a piszkozatok közé került.
    /// </summary>
    public class TestPublishService(
        TestServices tService,
        TestUserServices tuService,
        EduUserServices uService,
        SectionServices seService,
        GraphService gService,
        ILogger<TestPublishService> logger)
    {
        public sealed record Result(Test? Test, List<string> Warnings)
        {
            public bool Ok => Test is not null;
        }

        /// <param name="test">A közzéteendő (mentett) teszt.</param>
        /// <param name="members">A tesztet író diákok (Graph).</param>
        /// <param name="sections">A teszt szekciói (a darabszámok mentéséhez), ha van felosztás.</param>
        /// <param name="assignment">Teams-feladat: a csoport azonosítója és hogy az egész csoport írja-e. null: nincs.</param>
        public async Task<Result> PublishAsync(Test test, IReadOnlyCollection<EducationUser> members,
            IEnumerable<TeszterLibrary.Model.Section>? sections = null, (string ClassId, bool WholeClass)? assignment = null)
        {
            var warnings = new List<string>();
            if (test.Id <= 0) return new(null, ["A tesztet előbb menteni kell."]);
            if (test.StartTime > test.EndTime) (test.StartTime, test.EndTime) = (test.EndTime, test.StartTime);
            var active = test.StartTime <= DateTime.Now;

            var existing = (test.TestUsers ?? new()).Select(tu => tu.UserId).Where(id => id != Guid.Empty).ToHashSet();
            foreach (var item in members)
            {
                if (item.Id.ToGuidOrNull() is not Guid memberId)
                {
                    warnings.Add($"{item.DisplayName}: érvénytelen azonosító, kimaradt.");
                    continue;
                }
                if (!existing.Add(memberId)) continue;   // már tesztíró: újra közzétételnél se duplázódjon
                if (await tuService.AddTestUser(new TestUser { TestId = test.Id, UserId = memberId, ReplaceNumber = 0, IsActive = active, EndTime = test.EndTime }) is null)
                {
                    warnings.Add($"{item.DisplayName} felvétele sikertelen: {tuService.ErrorMessage}");
                    continue;
                }
                if (!await uService.UserExits(memberId))
                {
                    await uService.AddUser(new EduUser { DisplayName = item.DisplayName ?? string.Empty, Id = memberId, Role = item.PrimaryRole?.ToString() ?? "Student" });
                }
            }

            foreach (var s in sections ?? [])
            {
                s.TestId = test.Id;
                if (s.Id > 0 && await seService.UpdateSectionAsync(s) is null)
                {
                    warnings.Add($"{s.Name} szekció mentése sikertelen, hiba: {seService.ErrorMessage}");
                }
            }

            test.IsPublished = true;
            var saved = await tService.UpdateTestAsync(test);
            if (saved is null)
            {
                test.IsPublished = false;
                logger.LogWarning("A(z) {TestId} teszt közzététele sikertelen: {Error}", test.Id, tService.ErrorMessage);
                warnings.Add("Mentés nem sikerült! Hiba: " + tService.ErrorMessage);
                return new(null, warnings);
            }

            if (assignment is { } a && !string.IsNullOrEmpty(a.ClassId))
            {
                if (!await CreateAssignmentAsync(saved, members, a.ClassId, a.WholeClass))
                {
                    warnings.Add("A Teams feladatot nem sikerült létrehozni.");
                }
            }
            return new(saved, warnings);
        }

        private Task<bool> CreateAssignmentAsync(Test test, IEnumerable<EducationUser> members, string classId, bool wholeClass)
        {
            var body = new EducationAssignment
            {
                DueDateTime = (DateTimeOffset)test.EndTime.ToUniversalTime(),
                DisplayName = test.Title,
                Instructions = new EducationItemBody { ContentType = BodyType.Text, Content = "A mellékelt tesztet végezd el" },
                Grading = new EducationAssignmentPointsGradeType
                {
                    OdataType = "#microsoft.graph.educationAssignmentPointsGradeType",
                    MaxPoints = test.Summa,
                },
                Status = EducationAssignmentStatus.Draft,
                AllowStudentsToAddResourcesToSubmission = true,
                AssignTo = wholeClass
                    ? new EducationAssignmentClassRecipient { OdataType = "#microsoft.graph.educationAssignmentClassRecipient" }
                    : new EducationAssignmentIndividualRecipient
                    {
                        OdataType = "#microsoft.graph.educationAssignmentIndividualRecipient",
                        Recipients = members.Select(u => u.Id).ToList(),
                    },
            };
            return gService.CreateAssignments(body, classId, "https://haberfelner.eu/start/" + test.Id);
        }
    }
}
