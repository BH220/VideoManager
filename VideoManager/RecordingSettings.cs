using Microsoft.Win32;

namespace VideoManager;

/// <summary>
/// 녹화 저장 폴더를 레지스트리에 기억한다.
/// </summary>
/// <remarks>
/// <c>HKEY_LOCAL_MACHINE\SOFTWARE\BH Soft\Video Manger</c> 의 <c>LoadPath</c> 문자열 값을 쓴다.
/// HKLM 쓰기는 관리자 권한이 필요한데, 이 프로그램은 항상 관리자로 실행되므로 문제없다.
/// 읽기는 권한이 없어도 실패하지 않게 처리한다.
/// </remarks>
public static class RecordingSettings
{
    /// <summary>지정된 레지스트리 키 경로. "Manger" 표기는 요청받은 그대로다.</summary>
    private const string KeyPath = @"SOFTWARE\BH Soft\Video Manger";

    private const string SaveFolderValueName = "LoadPath";

    /// <summary>재생 모드 영상 1 (위쪽 화면) 의 마지막 파일.</summary>
    private const string PlayTopValueName = "PlayTop";

    /// <summary>재생 모드 영상 2 (측면 화면) 의 마지막 파일.</summary>
    private const string PlaySideValueName = "PlaySide";

    /// <summary>사람에게 보여 줄 전체 레지스트리 경로.</summary>
    public static string RegistryDisplayPath => $@"HKEY_LOCAL_MACHINE\{KeyPath}";

    /// <summary>처음 실행일 때 쓰는 기본 폴더 — 내 문서\VideoManager.</summary>
    public static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "VideoManager");

    /// <summary>
    /// 사용할 저장 폴더를 돌려준다. 기억된 위치가 있으면 그것을, 없으면 기본 폴더를 만들어 준다.
    /// </summary>
    /// <param name="isFirstRun">기억된 위치가 없어 기본 폴더를 새로 쓰는 경우 <c>true</c>.</param>
    public static string GetOrCreateSaveFolder(out bool isFirstRun)
    {
        string? stored = ReadSaveFolder();
        if (!string.IsNullOrWhiteSpace(stored))
        {
            try
            {
                // 폴더가 지워졌을 수도 있으니 다시 만들어 준다.
                Directory.CreateDirectory(stored);
                isFirstRun = false;
                return stored;
            }
            catch
            {
                // 드라이브가 빠진 등 접근이 안 되면 기본 폴더로 되돌린다.
            }
        }

        isFirstRun = true;
        string fallback = DefaultFolder;
        try { Directory.CreateDirectory(fallback); } catch { /* 만들지 못해도 경로는 돌려준다 */ }
        return fallback;
    }

    /// <summary>기억된 저장 폴더. 없거나 읽지 못하면 <c>null</c>.</summary>
    public static string? ReadSaveFolder() => ReadString(SaveFolderValueName);

    /// <summary>저장 폴더를 기억한다. 실패하면 <c>false</c> — 녹화를 막지는 않는다.</summary>
    public static bool SaveFolder(string folder) => WriteString(SaveFolderValueName, folder);

    /// <summary>재생 모드에서 마지막에 재생한 두 파일. 없으면 각 항목이 <c>null</c>.</summary>
    public static (string? Top, string? Side) ReadLastPlayedFiles() =>
        (ReadString(PlayTopValueName), ReadString(PlaySideValueName));

    /// <summary>재생한 두 파일 경로를 기억한다. 실패하면 <c>false</c> — 재생을 막지는 않는다.</summary>
    public static bool SaveLastPlayedFiles(string? top, string? side)
    {
        bool ok = true;
        if (!string.IsNullOrWhiteSpace(top)) ok &= WriteString(PlayTopValueName, top);
        if (!string.IsNullOrWhiteSpace(side)) ok &= WriteString(PlaySideValueName, side);
        return ok;
    }

    private static string? ReadString(string valueName)
    {
        try
        {
            using RegistryKey baseKey = OpenBaseKey();
            using RegistryKey? key = baseKey.OpenSubKey(KeyPath);
            return key?.GetValue(valueName) as string;
        }
        catch
        {
            return null;
        }
    }

    private static bool WriteString(string valueName, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;

        try
        {
            using RegistryKey baseKey = OpenBaseKey();
            using RegistryKey key = baseKey.CreateSubKey(KeyPath, writable: true)
                                   ?? throw new InvalidOperationException("레지스트리 키를 만들 수 없습니다.");
            key.SetValue(valueName, value, RegistryValueKind.String);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 32비트로 빌드해도 값이 <c>WOW6432Node</c> 로 리다이렉트되지 않도록 64비트 뷰를 명시한다.
    /// 지정받은 경로에 그대로 들어가야 하기 때문이다.
    /// </summary>
    private static RegistryKey OpenBaseKey() => RegistryKey.OpenBaseKey(
        RegistryHive.LocalMachine,
        Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default);
}
