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
            var repository = unitOfWork.Repository<DocumentSequence>();
            var existing = (await repository.FindAsync(s =>
                s.LabID == labId && s.DocumentType == documentType && s.Year == year)).FirstOrDefault();

            int next;
            if (existing == null)
            {
                next = 1;
                await repository.AddAsync(new DocumentSequence
                {
                    LabID = labId,
                    DocumentType = documentType,
                    Year = year,
                    LastNumber = next
                });
            }
            else
            {
                next = existing.LastNumber + 1;
                existing.LastNumber = next;
                await repository.UpdateAsync(existing);
            }

            return $"{prefix}-{next:D4}";
        }
    }
}
