using Domain.Interfaces.Repositories;
using System.Threading.Tasks;

namespace Application.Common.Services
{
    /// <summary>
    /// Generates sequential document numbers per lab/type/year using DocumentSequences.
    /// The reservation is performed with an atomic SQL update (UPDLOCK/HOLDLOCK) so
    /// concurrent requests can never receive the same number, even inside an ambient
    /// MediatR transaction.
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
        /// Use this when several documents are created in one unit of work.
        /// </summary>
        public static Task<int> ReserveAsync(
            IUnitOfWork unitOfWork,
            int labId,
            string documentType,
            int year,
            int count)
        {
            if (count <= 0) count = 1;
            return unitOfWork.ReserveDocumentNumberAsync(labId, documentType, year, count);
        }

        public static string Format(string prefix, int number) => $"{prefix}-{number:D4}";
    }
}
