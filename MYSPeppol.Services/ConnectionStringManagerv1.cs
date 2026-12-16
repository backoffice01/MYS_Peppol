using Common.Security;

namespace MYSPeppol.Services
{
    public class ConnectionStringManagerv1
    {
        private string? _connectionString;
        public string? GetConnectionString()
        {
            return _connectionString;
        }

        public void SetConnectionString(string connectionString)
        {
            var encPassword = connectionString.Split(';')[3].Substring(9);
            var password = SecurityHelper.DecryptWithEmbedKey(encPassword);
            connectionString = connectionString.Replace(encPassword, password);

            _connectionString = connectionString;
        }

        /// <summary>
        /// Sets an already decrypted connection string (from GetConnectionString of another request scope), e.g. to send
        /// an email in the background in the same tenant database as the request that queued it.
        /// </summary>
        public void SetPlainConnectionString(string plainConnectionString)
        {
            _connectionString = plainConnectionString;
        }
    }
}
