using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Infrastructure.Security
{
    /// <summary>
    /// Verifies Windows Authenticode digital signatures using wintrust.dll!WinVerifyTrust
    /// and validates the signer certificate subject against an expected publisher identity.
    /// </summary>
    public sealed class AuthenticodeSignatureVerifier : ISignatureVerifier
    {
        private static readonly Guid WinTrustActionGenericVerifyV2 = new Guid("{00AAC56B-CD44-11d0-8CC2-00C04FC295EE}");

        private const uint WTD_UI_NONE = 2;
        private const uint WTD_REVOKE_WHOLECHAIN = 1;
        private const uint WTD_CHOICE_FILE = 1;
        private const uint WTD_STATEACTION_VERIFY = 1;
        private const uint WTD_STATEACTION_CLOSE = 2;
        private const uint WTD_SAFER_FLAG = 0x00000100;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_FILE_INFO
        {
            public uint cbStruct;
            public string pcwszFilePath;
            public IntPtr hFile;
            public IntPtr pgKnownSubject;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_DATA
        {
            public uint cbStruct;
            public IntPtr pPolicyCallbackData;
            public IntPtr pSIPClientData;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public string pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
        }

        [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = false, CharSet = CharSet.Unicode)]
        private static extern int WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID, ref WINTRUST_DATA pWVTData);

        public SignatureVerificationResult VerifyFileSignature(string filePath, string expectedPublisherSubstring)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return new SignatureVerificationResult
                {
                    IsValid = false,
                    ErrorMessage = "File does not exist."
                };
            }

            IntPtr fileInfoPtr = IntPtr.Zero;
            WINTRUST_DATA trustData = new WINTRUST_DATA();

            try
            {
                WINTRUST_FILE_INFO fileInfo = new WINTRUST_FILE_INFO();
                fileInfo.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_FILE_INFO));
                fileInfo.pcwszFilePath = Path.GetFullPath(filePath);
                fileInfo.hFile = IntPtr.Zero;
                fileInfo.pgKnownSubject = IntPtr.Zero;

                fileInfoPtr = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(WINTRUST_FILE_INFO)));
                Marshal.StructureToPtr(fileInfo, fileInfoPtr, false);

                trustData.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_DATA));
                trustData.dwUIChoice = WTD_UI_NONE;
                trustData.fdwRevocationChecks = WTD_REVOKE_WHOLECHAIN;
                trustData.dwUnionChoice = WTD_CHOICE_FILE;
                trustData.pFile = fileInfoPtr;
                trustData.dwStateAction = WTD_STATEACTION_VERIFY;
                trustData.dwProvFlags = WTD_SAFER_FLAG;

                int status = WinVerifyTrust(IntPtr.Zero, WinTrustActionGenericVerifyV2, ref trustData);
                if (status != 0)
                {
                    return new SignatureVerificationResult
                    {
                        IsValid = false,
                        ErrorMessage = string.Format("Authenticode trust verification failed (WinVerifyTrust=0x{0:X8}).", status)
                    };
                }

                X509Certificate cert = X509Certificate.CreateFromSignedFile(filePath);
                X509Certificate2 cert2 = new X509Certificate2(cert);
                string subject = cert2.Subject ?? string.Empty;
                string issuer = cert2.Issuer ?? string.Empty;
                string thumbprint = cert2.Thumbprint ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(expectedPublisherSubstring) &&
                    subject.IndexOf(expectedPublisherSubstring, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return new SignatureVerificationResult
                    {
                        IsValid = false,
                        SubjectName = subject,
                        IssuerName = issuer,
                        Thumbprint = thumbprint,
                        ErrorMessage = "Signer publisher identity does not match expected publisher."
                    };
                }

                return new SignatureVerificationResult
                {
                    IsValid = true,
                    SubjectName = subject,
                    IssuerName = issuer,
                    Thumbprint = thumbprint
                };
            }
            catch (Exception ex)
            {
                return new SignatureVerificationResult
                {
                    IsValid = false,
                    ErrorMessage = "Signature verification error: " + ex.Message
                };
            }
            finally
            {
                if (trustData.hWVTStateData != IntPtr.Zero)
                {
                    trustData.dwStateAction = WTD_STATEACTION_CLOSE;
                    WinVerifyTrust(IntPtr.Zero, WinTrustActionGenericVerifyV2, ref trustData);
                }

                if (fileInfoPtr != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(fileInfoPtr);
                }
            }
        }
    }
}
