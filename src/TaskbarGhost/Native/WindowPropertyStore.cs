using System.Runtime.InteropServices;

namespace TaskbarGhost.Native;

internal static class WindowPropertyStore
{
    private static readonly Guid IidPropertyStore = new("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
    private static readonly Guid FmtIdAppUserModel = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    private const uint PidAppUserModelRelaunchDisplayName = 4;
    private const uint PidAppUserModelId = 5;
    private const ushort VtLpwstr = 31;

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey
    {
        public Guid FmtId;
        public uint Pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort Vt;
        public ushort Reserved1;
        public ushort Reserved2;
        public ushort Reserved3;
        public nint PointerValue;
        public nint ReservedPointer;
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig]
        int GetCount(out uint propertyCount);

        [PreserveSig]
        int GetAt(uint index, out PropertyKey key);

        [PreserveSig]
        int GetValue(ref PropertyKey key, out PropVariant value);

        [PreserveSig]
        int SetValue(ref PropertyKey key, ref PropVariant value);

        [PreserveSig]
        int Commit();
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(
        nint windowHandle,
        ref Guid riid,
        out IPropertyStore? propertyStore);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant propVariant);

    internal static (string AppUserModelId, string ProfileName) ReadAppIdentity(nint windowHandle)
    {
        if (windowHandle == nint.Zero)
        {
            return (string.Empty, string.Empty);
        }

        IPropertyStore? store = null;
        try
        {
            var iid = IidPropertyStore;
            var hr = SHGetPropertyStoreForWindow(windowHandle, ref iid, out store);
            if (hr != 0 || store is null)
            {
                return (string.Empty, string.Empty);
            }

            var aumid = ReadStringProperty(store, PidAppUserModelId);
            var relaunchDisplay = ReadStringProperty(store, PidAppUserModelRelaunchDisplayName);
            var profile = ExtractFriendlyProfileName(relaunchDisplay, aumid);
            return (aumid, profile);
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or SEHException)
        {
            return (string.Empty, string.Empty);
        }
        finally
        {
            if (store is not null && Marshal.IsComObject(store))
            {
                Marshal.ReleaseComObject(store);
            }
        }
    }

    internal static string ExtractFriendlyProfileName(string relaunchDisplayName, string appUserModelId)
    {
        if (!string.IsNullOrWhiteSpace(relaunchDisplayName))
        {
            var trimmed = relaunchDisplayName.Trim();
            var dashIndex = trimmed.LastIndexOf(" - ", StringComparison.Ordinal);
            if (dashIndex > 0)
            {
                return trimmed[..dashIndex].Trim();
            }

            return trimmed;
        }

        if (!string.IsNullOrWhiteSpace(appUserModelId))
        {
            var dotIndex = appUserModelId.LastIndexOf('.');
            if (dotIndex >= 0 && dotIndex < appUserModelId.Length - 1)
            {
                var segment = appUserModelId[(dotIndex + 1)..].Trim();
                if (segment.StartsWith("Profile", StringComparison.OrdinalIgnoreCase) ||
                    segment.Equals("Default", StringComparison.OrdinalIgnoreCase))
                {
                    return segment;
                }
            }
        }

        return string.Empty;
    }

    private static string ReadStringProperty(IPropertyStore store, uint pid)
    {
        var key = new PropertyKey { FmtId = FmtIdAppUserModel, Pid = pid };
        if (store.GetValue(ref key, out var propVariant) != 0)
        {
            return string.Empty;
        }

        try
        {
            if (propVariant.Vt == VtLpwstr && propVariant.PointerValue != nint.Zero)
            {
                return Marshal.PtrToStringUni(propVariant.PointerValue) ?? string.Empty;
            }

            return string.Empty;
        }
        finally
        {
            PropVariantClear(ref propVariant);
        }
    }
}
