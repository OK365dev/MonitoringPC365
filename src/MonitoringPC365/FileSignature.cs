using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32.SafeHandles;

namespace MonitoringPC365;

internal readonly record struct FileSignature(bool Verified, string? Signer, string Status)
{
    public static FileSignature Verify(string path, SafeFileHandle handle)
    {
        const uint noUi = 2, fileChoice = 1, verify = 1, close = 2, cacheOnly = 0x1000;
        var policy = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE"); // WINTRUST_ACTION_GENERIC_VERIFY_V2
        var file = new TrustFile { Size = Marshal.SizeOf<TrustFile>(), Handle = handle.DangerousGetHandle() };
        var data = new TrustData
        {
            Size = Marshal.SizeOf<TrustData>(), UiChoice = noUi, UnionChoice = fileChoice,
            StateAction = verify, ProviderFlags = cacheOnly
        };
        try
        {
            file.Path = Marshal.StringToCoTaskMemUni(path);
            data.File = Marshal.AllocHGlobal(file.Size);
            Marshal.StructureToPtr(file, data.File, false);
            int result = WinVerifyTrust(-1, ref policy, ref data);
            const int noSignature = unchecked((int)0x800B0100);
            return result switch
            {
                0 => new(true, ReadSigner(data.State), UiText.Get("Dialogs.Verified")),
                noSignature => new(false, null, UiText.Get("Dialogs.Unsigned")),
                _ => new(false, null, UiText.Format("Dialogs.SignatureError", result))
            };
        }
        finally
        {
            if (data.State != 0)
            {
                data.StateAction = close;
                WinVerifyTrust(-1, ref policy, ref data);
            }
            Marshal.FreeHGlobal(data.File);
            Marshal.FreeCoTaskMem(file.Path);
            GC.KeepAlive(handle);
        }
    }

    private static string? ReadSigner(nint state)
    {
        // Read the certificate from the chain verified above, while Windows owns the trust state.
        var provider = WTHelperProvDataFromStateData(state);
        var signer = provider == 0 ? 0 : WTHelperGetProvSignerFromChain(provider, 0, false, 0);
        var cert = signer == 0 ? 0 : WTHelperGetProvCertFromChain(signer, 0);
        if (cert == 0)
            return null;
        var context = Marshal.PtrToStructure<ProviderCertificateHeader>(cert).Context;
        if (context == 0)
            return null;
        using var certificate = new X509Certificate2(context);
        return certificate.GetNameInfo(X509NameType.SimpleName, false);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustFile
    {
        public int Size;
        public nint Path, Handle, KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public int Size;
        public nint PolicyCallback, SipClient;
        public uint UiChoice, RevocationChecks, UnionChoice;
        public nint File;
        public uint StateAction;
        public nint State, UrlReference;
        public uint ProviderFlags, UiContext;
        public nint SignatureSettings;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProviderCertificateHeader
    {
        public uint Size;
        public nint Context;
    }

    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern int WinVerifyTrust(nint window, ref Guid policy, ref TrustData data);

    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern nint WTHelperProvDataFromStateData(nint state);

    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern nint WTHelperGetProvSignerFromChain(nint provider, uint index, bool counterSigner, uint counterIndex);

    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern nint WTHelperGetProvCertFromChain(nint signer, uint index);
}
