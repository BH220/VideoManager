using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace VideoManager;

/// <summary>
/// 프로그램은 항상 관리자 권한으로 동작해야 한다. 권한이 없으면 스스로 UAC 승격을
/// 요청해 재시작한다.
/// </summary>
internal static class AdminElevation
{
    private const int ERROR_CANCELLED = 1223;

    /// <summary>승격 재시작 후에도 권한이 없을 때 무한 루프를 막기 위한 표시 인자.</summary>
    private const string ElevationAttemptedFlag = "--elevation-attempted";

    public static bool IsElevated()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>
    /// 관리자 권한을 확보한다.
    /// </summary>
    /// <returns>
    /// 이미 관리자면 <c>true</c> (그대로 진행).
    /// 승격 프로세스를 새로 띄웠거나 승격에 실패하면 <c>false</c> — 호출자는 즉시 종료해야 한다.
    /// </returns>
    public static bool EnsureElevated(string[] args)
    {
        if (IsElevated()) return true;

        if (args.Contains(ElevationAttemptedFlag))
        {
            // 승격을 시도했는데도 여전히 일반 권한이다. 정책상 승격이 불가능한 환경.
            MessageBox.Show(
                "관리자 권한으로 승격하지 못했습니다.\n\n" +
                "이 프로그램은 관리자 권한이 필요합니다. 실행 파일을 마우스 오른쪽 버튼으로 클릭한 뒤 " +
                "[관리자 권한으로 실행]을 선택해 주세요.",
                "권한 부족", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath))
        {
            MessageBox.Show("실행 파일 경로를 확인할 수 없어 관리자 권한으로 재시작할 수 없습니다.",
                "승격 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            UseShellExecute = true, // runas 를 쓰려면 반드시 true 여야 한다
            Verb = "runas",
            WorkingDirectory = AppContext.BaseDirectory,
        };
        foreach (string arg in args) startInfo.ArgumentList.Add(arg);
        startInfo.ArgumentList.Add(ElevationAttemptedFlag);

        try
        {
            Process.Start(startInfo);
            return false; // 승격된 프로세스가 이어받는다. 현재 프로세스는 종료.
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ERROR_CANCELLED)
        {
            MessageBox.Show(
                "관리자 권한 요청이 취소되었습니다.\n\n" +
                "이 프로그램은 관리자 권한 없이 실행할 수 없습니다.",
                "권한 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"관리자 권한으로 재시작하지 못했습니다.\n\n{ex.Message}",
                "승격 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }
}
