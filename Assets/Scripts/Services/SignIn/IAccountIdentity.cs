using System.Threading.Tasks;

namespace Zillneuron.Blockmates.Services.SignIn
{
    /// <summary>
    /// The platform/Unity Authentication identity AccountService works with (implemented by SignInService).
    /// Exists so account flows can be tested with a fake identity; it adds no behavior.
    /// </summary>
    internal interface IAccountIdentity
    {
        bool IsAuthorized { get; }

        string PlayerId { get; }

        Task RestoreSessionAsync(string expectedPlayerId);

        /// <summary>Returns whether the platform identity needed a new Blockmates account.</summary>
        Task<bool> SignInAsync();

        void SignOut();
    }
}
