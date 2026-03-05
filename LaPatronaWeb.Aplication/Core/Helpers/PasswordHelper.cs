using System.Security.Cryptography;
using System.Text;

namespace LaPatronaWeb.Aplication.Core.Helpers
{
    public static class PasswordHelper
    {
        public static string EncryptPassword(string password)
        {
            // Using statement ensures proper disposal of the SHA256 object
            using (SHA256 sha256 = SHA256.Create())
            {
                // Add a salt to the password before hashing
                string saltedPassword = password + "tuSaltSecreto";
                
                // Compute the hash
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
                
                // Convert the byte array to a hexadecimal string
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
                
                // Alternatively, you could return as Base64 string:
                // return Convert.ToBase64String(bytes);
            }
        }
    }
}