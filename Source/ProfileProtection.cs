using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace BudgetDesk
{
    // One opaque Windows DPAPI blob per file, with an explicit format marker.
    // Only the JSON export is intended to move between Windows profiles.
    internal static class ProfileProtection
    {
        private static readonly byte[] Marker = Encoding.ASCII.GetBytes("BudgetDesk.DPAPI.1\n");
        internal const int MaxOverhead = 64 * 1024;

        internal static bool IsProtected(byte[] bytes)
        {
            if (bytes.Length < Marker.Length) return false;
            for (int i = 0; i < Marker.Length; i++) if (bytes[i] != Marker[i]) return false;
            return true;
        }

        internal static byte[] Seal(byte[] bytes)
        {
            BudgetStore.CheckLength(bytes.Length);
            try
            {
                var cipher = ProtectedData.Protect(bytes, Marker, DataProtectionScope.CurrentUser);
                if (cipher.Length + Marker.Length > bytes.Length + MaxOverhead)
                    throw new CryptographicException();
                byte[] result = new byte[Marker.Length + cipher.Length];
                Buffer.BlockCopy(Marker, 0, result, 0, Marker.Length);
                Buffer.BlockCopy(cipher, 0, result, Marker.Length, cipher.Length);
                if (!Open(result).SequenceEqual(bytes)) throw new CryptographicException();
                return result;
            }
            catch (CryptographicException)
            { throw new BudgetException("Windows could not protect this file. No changes were saved."); }
        }

        internal static byte[] Open(byte[] bytes)
        {
            if (!IsProtected(bytes)) return bytes;
            try
            {
                byte[] cipher = new byte[bytes.Length - Marker.Length];
                Buffer.BlockCopy(bytes, Marker.Length, cipher, 0, cipher.Length);
                return ProtectedData.Unprotect(cipher, Marker, DataProtectionScope.CurrentUser);
            }
            catch (CryptographicException)
            { throw new BudgetException("Windows cannot open this protected file. Use the original Windows profile or a separate JSON export."); }
        }

        internal static bool HasMarker(string path)
        {
            if (!File.Exists(path)) return false;
            using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var reader = new BinaryReader(input))
                return IsProtected(reader.ReadBytes(Marker.Length));
        }
    }
}
