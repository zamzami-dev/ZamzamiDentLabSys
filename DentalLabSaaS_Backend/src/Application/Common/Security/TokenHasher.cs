using System.Security.Cryptography;
using System.Text;

namespace Application.Common.Security
{
    /// <summary>Hashes refresh tokens before they are persisted; only hashes are stored.</summary>
    public static class TokenHasher
    {
        public static string Hash(string token)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(bytes);
        }
    }
}
