using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Search.App.WebKit;

/// <summary>
/// WebKit's own C API (WebKit2.dll, the Windows port), the same one WebKit's MiniBrowser uses:
/// Source/WebKit/UIProcess/API/C. The DLLs come from Playwright's Windows build of WebKit and sit in the webkit folder
/// beside Search.exe; WebKit starts its own WebKitWebProcess.exe and WebKitNetworkProcess.exe from that folder.
/// </summary>
static unsafe class WK
{
    const string Lib = "WebKit2.dll";

    /// <summary>Where WebKit lives: SEARCH_WEBKIT_DIR, or the webkit folder beside Search.exe.</summary>
    public static string Dir { get; } =
        Environment.GetEnvironmentVariable("SEARCH_WEBKIT_DIR") is { Length: > 0 } d ? d : Path.Combine(AppContext.BaseDirectory, "webkit");

    public static bool Installed => File.Exists(Path.Combine(Dir, Lib));

    /// <summary>The WebKit version the build is of (written by the build into webkit\VERSION), for the user agent and Settings.</summary>
    public static string Version
    {
        get
        {
            try { var f = Path.Combine(Dir, "VERSION"); if (File.Exists(f)) return File.ReadAllText(f).Trim(); } catch (IOException) { }
            return "27.2";
        }
    }

    static IntPtr module;
    static bool tried;

    /// <summary>Loads WebKit2.dll from its folder, with that folder searched for what it needs (ICU, curl, cairo...).</summary>
    public static bool Load()
    {
        if (tried) return module != IntPtr.Zero;
        tried = true;
        if (!Installed) return false;
        const uint LOAD_WITH_ALTERED_SEARCH_PATH = 0x8;
        module = LoadLibraryExW(Path.Combine(Dir, Lib), IntPtr.Zero, LOAD_WITH_ALTERED_SEARCH_PATH);
        if (module == IntPtr.Zero) { App.Log(new Exception($"WebKit didn't load from {Dir}: error {Marshal.GetLastWin32Error()}")); return false; }
        NativeLibrary.SetDllImportResolver(typeof(WK).Assembly, (name, _, _) => name == Lib ? module : IntPtr.Zero);
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);

    // MARK: - strings and URLs

    [DllImport(Lib)] static extern IntPtr WKStringCreateWithUTF8CString(byte* s);
    [DllImport(Lib)] static extern nuint WKStringGetMaximumUTF8CStringSize(IntPtr s);
    [DllImport(Lib)] static extern nuint WKStringGetUTF8CString(IntPtr s, byte* buffer, nuint size);
    [DllImport(Lib)] public static extern uint WKStringGetTypeID();
    [DllImport(Lib)] static extern IntPtr WKURLCreateWithUTF8CString(byte* s);
    [DllImport(Lib)] static extern IntPtr WKURLCopyString(IntPtr url);
    [DllImport(Lib)] public static extern uint WKGetTypeID(IntPtr type);
    [DllImport(Lib)] public static extern void WKRelease(IntPtr type);

    static byte[] Utf8(string s) { var b = Encoding.UTF8.GetBytes(s + "\0"); return b; }

    /// <summary>A new WKString; the caller releases it.</summary>
    public static IntPtr Str(string s) { fixed (byte* p = Utf8(s)) return WKStringCreateWithUTF8CString(p); }
    public static IntPtr Url(string s) { fixed (byte* p = Utf8(s)) return WKURLCreateWithUTF8CString(p); }

    public static string Read(IntPtr wkString)
    {
        if (wkString == IntPtr.Zero) return "";
        var max = (int)WKStringGetMaximumUTF8CStringSize(wkString);
        if (max <= 0) return "";
        var buffer = new byte[max];
        fixed (byte* p = buffer)
        {
            var n = (int)WKStringGetUTF8CString(wkString, p, (nuint)max);
            return Encoding.UTF8.GetString(buffer, 0, Math.Max(0, n - 1));
        }
    }

    /// <summary>Reads and releases a copied WKString.</summary>
    public static string Take(IntPtr wkString) { try { return Read(wkString); } finally { if (wkString != IntPtr.Zero) WKRelease(wkString); } }

    /// <summary>Reads and releases a copied WKURL.</summary>
    public static string TakeUrl(IntPtr wkUrl)
    {
        if (wkUrl == IntPtr.Zero) return "";
        try { return Take(WKURLCopyString(wkUrl)); } finally { WKRelease(wkUrl); }
    }

    // MARK: - context, data store, configuration

    [DllImport(Lib)] public static extern IntPtr WKContextConfigurationCreate();
    [DllImport(Lib)] public static extern IntPtr WKContextCreateWithConfiguration(IntPtr configuration);
    [DllImport(Lib)] public static extern IntPtr WKWebsiteDataStoreConfigurationCreate();
    [DllImport(Lib)] public static extern void WKWebsiteDataStoreConfigurationSetCookieStorageFile(IntPtr conf, IntPtr path);
    [DllImport(Lib)] public static extern void WKWebsiteDataStoreConfigurationSetGeneralStorageDirectory(IntPtr conf, IntPtr path);
    [DllImport(Lib)] public static extern void WKWebsiteDataStoreConfigurationSetLocalStorageDirectory(IntPtr conf, IntPtr path);
    [DllImport(Lib)] public static extern void WKWebsiteDataStoreConfigurationSetIndexedDBDatabaseDirectory(IntPtr conf, IntPtr path);
    [DllImport(Lib)] public static extern void WKWebsiteDataStoreConfigurationSetNetworkCacheDirectory(IntPtr conf, IntPtr path);
    [DllImport(Lib)] public static extern void WKWebsiteDataStoreConfigurationSetCacheStorageDirectory(IntPtr conf, IntPtr path);
    [DllImport(Lib)] public static extern void WKWebsiteDataStoreConfigurationSetServiceWorkerRegistrationDirectory(IntPtr conf, IntPtr path);
    [DllImport(Lib)] public static extern IntPtr WKWebsiteDataStoreCreateWithConfiguration(IntPtr conf);
    [DllImport(Lib)] public static extern IntPtr WKPreferencesCreate();
    [DllImport(Lib)] public static extern IntPtr WKPageConfigurationCreate();
    [DllImport(Lib)] public static extern void WKPageConfigurationSetContext(IntPtr conf, IntPtr context);
    [DllImport(Lib)] public static extern void WKPageConfigurationSetPreferences(IntPtr conf, IntPtr preferences);
    [DllImport(Lib)] public static extern void WKPageConfigurationSetWebsiteDataStore(IntPtr conf, IntPtr store);

    // MARK: - the view (win/WKView.h)

    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport(Lib)] public static extern IntPtr WKViewCreate(RECT rect, IntPtr pageConfiguration, IntPtr parentWindow);
    [DllImport(Lib)] public static extern IntPtr WKViewGetWindow(IntPtr view);
    [DllImport(Lib)] public static extern IntPtr WKViewGetPage(IntPtr view);
    [DllImport(Lib)] public static extern void WKViewSetIsInWindow(IntPtr view, [MarshalAs(UnmanagedType.U1)] bool isInWindow);
    [DllImport(Lib)] public static extern void WKViewSetParentWindow(IntPtr view, IntPtr parent);

    // MARK: - the page (WKPage.h)

    [DllImport(Lib)] public static extern void WKPageLoadURL(IntPtr page, IntPtr url);
    [DllImport(Lib)] public static extern void WKPageReload(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageReloadFromOrigin(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageStopLoading(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageClose(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageGoBack(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageGoForward(IntPtr page);
    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.U1)] public static extern bool WKPageCanGoBack(IntPtr page);
    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.U1)] public static extern bool WKPageCanGoForward(IntPtr page);
    [DllImport(Lib)] public static extern IntPtr WKPageCopyTitle(IntPtr page);
    [DllImport(Lib)] public static extern IntPtr WKPageCopyActiveURL(IntPtr page);
    [DllImport(Lib)] public static extern double WKPageGetEstimatedProgress(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageSetPageZoomFactor(IntPtr page, double zoom);
    [DllImport(Lib)] public static extern double WKPageGetPageZoomFactor(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageSetApplicationNameForUserAgent(IntPtr page, IntPtr name);
    [DllImport(Lib)] public static extern IntPtr WKPageCopyUserAgent(IntPtr page);
    [DllImport(Lib)] public static extern void WKPageSetPageStateClient(IntPtr page, StateClient* client);
    [DllImport(Lib)] public static extern void WKPageSetPageUIClient(IntPtr page, UIClient* client);
    [DllImport(Lib)] public static extern void WKPageEvaluateJavaScriptInMainFrame(IntPtr page, IntPtr script, IntPtr context, delegate* unmanaged<IntPtr, IntPtr, IntPtr, void> done);
    [DllImport(Lib)] public static extern IntPtr WKNavigationActionCopyRequest(IntPtr action);
    [DllImport(Lib)] public static extern IntPtr WKURLRequestCopyURL(IntPtr request);

    /// <summary>WKPageStateClientV0 (WKPageStateClient.h): the version, the client's pointer, then 21 callbacks.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct StateClient
    {
        public int Version;
        public IntPtr ClientInfo;
        public fixed long Callbacks[21];
        // Indexes into Callbacks, in the header's order.
        public const int DidChangeIsLoading = 1, DidChangeTitle = 3, DidChangeActiveURL = 5, DidChangeEstimatedProgress = 9, DidChangeCanGoBack = 11, DidChangeCanGoForward = 13;
    }

    /// <summary>WKPageUIClientV6 (WKPageUIClient.h): the version, the client's pointer, then 56 callbacks; createNewPage at 52 and close at 2, counted from 0.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct UIClient
    {
        public int Version;
        public IntPtr ClientInfo;
        public fixed long Callbacks[56];
        public const int Close = 2, CreateNewPage = 52;
    }
}
