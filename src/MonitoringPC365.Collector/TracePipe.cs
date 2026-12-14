using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

namespace MonitoringPC365.Collector;

public static class TracePipe
{
    // CurrentUserOnly compares token owners. UAC can change the default owner
    // to Administrators even though the user SID remains the same.
    private static SecurityIdentifier CurrentUser()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User ?? throw new UnauthorizedAccessException();
    }

    public static NamedPipeServerStream CreateServer(Guid id)
    {
        var user = CurrentUser();
        var security = new PipeSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.SetOwner(user);
        security.AddAccessRule(new PipeAccessRule(user, PipeAccessRights.FullControl, AccessControlType.Allow));
        return NamedPipeServerStreamAcl.Create(TraceProtocol.PipeName(id), PipeDirection.In, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.FirstPipeInstance, 0, 0, security);
    }

    internal static NamedPipeClientStream CreateClient(Guid id) =>
        new(".", TraceProtocol.PipeName(id), PipeDirection.Out, PipeOptions.Asynchronous,
            TokenImpersonationLevel.Identification);

    internal static bool IsOwnedByCurrentUser(NamedPipeClientStream pipe) =>
        pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) == CurrentUser();
}
