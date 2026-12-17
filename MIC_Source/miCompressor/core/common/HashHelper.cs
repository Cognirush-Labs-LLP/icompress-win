using System;
using System.Security.Cryptography;
using System.Text;

namespace miCompressor.core.common
{
    public static class HashHelper
    {
        /// <summary>
        /// Hashes strings, primitives and enums (as their number). Other values are skipped, as there is no reflection-based JSON in native AOT.
        /// </summary>
        public static string ComputeStableHash(params object[] values)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                StringBuilder sb = new StringBuilder();
                foreach (var value in values)
                {
                    if (value == null)
                    {
                        sb.Append("null|");
                    }
                    else if (value is string || value.GetType().IsPrimitive)
                    {
                        sb.Append(value.ToString());
                        sb.Append("|");
                    }
                    else if (value is Enum)
                    {
                        // The number, as JSON wrote it before, so hashes don't change.
                        sb.Append(Convert.ToInt64(value));
                        sb.Append("|");
                    }
                }

                byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
