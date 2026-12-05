using Domain.Entities;
using Domain.Interfaces.Repositories;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Common.Services
{
    /// <summary>
    /// Generates sequential document numbers per lab/type/year using DocumentSequences.
    /// The caller should wrap the operation in a transaction and call SaveChangesAsync
    /// once so the counter and the document are committed atomically.
    /// </summary>
    public static class DocumentNumberGenerator
    {
        public static async Task<string> NextAsync(
            IUnitOfWork unitOfWork,
            int labId,
            string documentType,
            string prefix,
            int year)
        {
            var next = await ReserveAsync(unitOfWork, labId, documentType, year, 1);
            return Format(prefix, next);
        }

        /// <summary>
        /// Reserves <paramref name="count"/> consecutive numbers and returns the first one.
        /// Use this when several documents are created in one unit of work, because rows
        /// added to the change tracker are not visible to subsequent FindAsync calls.
        /// </summary>
        public static async Task<int> ReserveAsync(
            IUnitOfWork unitOfWork,
            int labId,
            string documentType,
            int year,
            int count)
        {
            if (count <= 0) count = 1;

            var repository = unitOfWork.Repository<DocumentSequence>();
            var existing = (await repository.FindAsync(s =>
                s.LabID == labId && s.DocumentType == documentType && s.Year == year)).FirstOrDefault();

            int first;
            if (existing == null)
            {
                first = 1;
                await repository.AddAsync(new DocumentSequence
                {
                    LabID = labId,
                    DocumentType = documentType,
                    Year = year,
                    LastNumber = count
                });
            }
            else
            {
                first = existing.LastNumber + 1;
                existing.LastNumber += count;
                await repository.UpdateAsync(existing);
            }

            return first;
        }

        public static string Format(string prefix, int number) => $"{prefix}-{number:D4}";
    }
}
