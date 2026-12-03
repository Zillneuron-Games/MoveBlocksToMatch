using System;

namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>A cloud record was changed by another writer after it was read (write-lock mismatch).</summary>
    public sealed class CloudWriteConflictException : Exception
    {
        public CloudWriteConflictException(string key, Exception innerException)
            : base("Cloud record '" + key + "' was changed by another writer.", innerException)
        {
        }
    }
}
