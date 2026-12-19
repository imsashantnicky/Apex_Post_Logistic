using System.Runtime.InteropServices;

// Every P/Invoke in the Windows build, including the Windows App SDK's generated bootstrap initializer, loads native
// DLLs only from the safe default directories (LOAD_LIBRARY_SEARCH_DEFAULT_DIRS: the application folder, System32 and
// folders added with AddDllDirectory), never from the current directory or PATH (DLL planting).
// This is what the security analyzer CA5392 asks for; it is enforced since AnalysisLevelSecurity=latest-all.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
