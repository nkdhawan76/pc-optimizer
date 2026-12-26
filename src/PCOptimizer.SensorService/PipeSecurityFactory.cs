using System;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

namespace PCOptimizer.SensorService
{
    /// <summary>
    /// Builds the strict named-pipe DACL:
    /// - SYSTEM & Administrators: FullControl
    /// - INTERACTIVE: ReadData | WriteData only (explicitly NO CreateNewInstance)
    /// - NETWORK & ANONYMOUS LOGON: Explicitly Denied
    /// </summary>
    public static class PipeSecurityFactory
    {
        public static PipeSecurity CreateStrictPipeSecurity()
        {
            PipeSecurity security = new PipeSecurity();

            SecurityIdentifier systemSid = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            SecurityIdentifier adminsSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            SecurityIdentifier interactiveSid = new SecurityIdentifier(WellKnownSidType.InteractiveSid, null);
            SecurityIdentifier networkSid = new SecurityIdentifier(WellKnownSidType.NetworkSid, null);
            SecurityIdentifier anonymousSid = new SecurityIdentifier(WellKnownSidType.AnonymousSid, null);

            security.AddAccessRule(new PipeAccessRule(
                systemSid,
                PipeAccessRights.FullControl,
                AccessControlType.Allow));

            security.AddAccessRule(new PipeAccessRule(
                adminsSid,
                PipeAccessRights.FullControl,
                AccessControlType.Allow));

            security.AddAccessRule(new PipeAccessRule(
                interactiveSid,
                PipeAccessRights.ReadData | PipeAccessRights.WriteData,
                AccessControlType.Allow));

            security.AddAccessRule(new PipeAccessRule(
                networkSid,
                PipeAccessRights.FullControl,
                AccessControlType.Deny));

            security.AddAccessRule(new PipeAccessRule(
                anonymousSid,
                PipeAccessRights.FullControl,
                AccessControlType.Deny));

            return security;
        }

        /// <summary>
        /// Builds a test-only PipeSecurity owned by the current user (for non-elevated unit/integration tests)
        /// while preserving the exact INTERACTIVE (no CreateNewInstance) and NETWORK/ANONYMOUS Deny rules.
        /// </summary>
        public static PipeSecurity CreateCurrentUserTestPipeSecurity()
        {
            PipeSecurity security = new PipeSecurity();
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            {
                security.AddAccessRule(new PipeAccessRule(
                    id.User,
                    PipeAccessRights.FullControl,
                    AccessControlType.Allow));
            }

            SecurityIdentifier interactiveSid = new SecurityIdentifier(WellKnownSidType.InteractiveSid, null);
            SecurityIdentifier networkSid = new SecurityIdentifier(WellKnownSidType.NetworkSid, null);
            SecurityIdentifier anonymousSid = new SecurityIdentifier(WellKnownSidType.AnonymousSid, null);

            security.AddAccessRule(new PipeAccessRule(
                interactiveSid,
                PipeAccessRights.ReadData | PipeAccessRights.WriteData,
                AccessControlType.Allow));

            security.AddAccessRule(new PipeAccessRule(
                networkSid,
                PipeAccessRights.FullControl,
                AccessControlType.Deny));

            security.AddAccessRule(new PipeAccessRule(
                anonymousSid,
                PipeAccessRights.FullControl,
                AccessControlType.Deny));

            return security;
        }
    }
}
