using System.Runtime.InteropServices;
using VideoManager.Core.Interop;

namespace VideoManager.Core;

/// <summary>
/// DirectShow 로 비디오 캡처 장치를 열거하고 포맷을 조회한다.
/// GC573 처럼 Media Foundation 으로 열리지 않는 카드를 위한 경로.
/// </summary>
public static class DirectShowDevices
{
    /// <summary>
    /// 그래프 구성에 필요한 COM 컴포넌트가 이 시스템에 등록되어 있는지 확인한다.
    /// Sample Grabber / Null Renderer 는 qedit.dll 에 들어 있고, 없는 환경이 있을 수 있다.
    /// </summary>
    public static string CheckComponents()
    {
        var lines = new List<string>();
        (string Name, Guid Clsid)[] items =
        {
            ("FilterGraph", DsGuids.CLSID_FilterGraph),
            ("CaptureGraphBuilder2", DsGuids.CLSID_CaptureGraphBuilder2),
            ("SampleGrabber (qedit)", DsGuids.CLSID_SampleGrabber),
            ("NullRenderer (qedit)", DsGuids.CLSID_NullRenderer),
        };

        foreach ((string name, Guid clsid) in items)
        {
            Guid id = clsid;
            try
            {
                Guid unknown = new("00000000-0000-0000-C000-000000000046"); // IID_IUnknown
                int hr = DsApi.CoCreateInstance(ref id, IntPtr.Zero, 1, ref unknown, out object? obj);
                if (hr < 0 || obj is null)
                {
                    lines.Add($"  {name}: 없음 (0x{hr:X8})");
                }
                else
                {
                    lines.Add($"  {name}: OK");
                    Marshal.ReleaseComObject(obj);
                }
            }
            catch (Exception ex)
            {
                lines.Add($"  {name}: 실패 — {ex.Message}");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>비디오 입력 장치를 모두 열거한다.</summary>
    public static List<CaptureDevice> Enumerate()
    {
        var result = new List<CaptureDevice>();

        var devEnum = DsApi.Create<ICreateDevEnum>(ref DsGuids.CLSID_SystemDeviceEnum, "SystemDeviceEnum");
        try
        {
            int hr = devEnum.CreateClassEnumerator(ref DsGuids.CLSID_VideoInputDeviceCategory, out IEnumMoniker? monikers, 0);
            // S_FALSE(1) 는 "장치 없음" 이다. 이때 monikers 는 null.
            if (hr != 0 || monikers is null) return result;

            try
            {
                var one = new IMoniker?[1];
                while (monikers.Next(1, one, IntPtr.Zero) == 0 && one[0] is not null)
                {
                    IMoniker moniker = one[0]!;
                    try
                    {
                        string name = ReadBagString(moniker, "FriendlyName") ?? "이름 없는 장치";
                        // DevicePath 는 장치를 다시 찾기 위한 고유 키다 (MF 의 심볼릭 링크에 대응).
                        string? path = ReadBagString(moniker, "DevicePath");
                        if (string.IsNullOrEmpty(path)) continue;
                        result.Add(new CaptureDevice(name, path));
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(moniker);
                        one[0] = null;
                    }
                }
            }
            finally { Marshal.ReleaseComObject(monikers); }
        }
        finally { Marshal.ReleaseComObject(devEnum); }

        return result;
    }

    /// <summary>
    /// 장치의 캡처 필터를 만든다. 호출자가 <see cref="Marshal.ReleaseComObject"/> 로 해제한다.
    /// </summary>
    internal static IBaseFilter CreateFilter(string devicePath)
    {
        var devEnum = DsApi.Create<ICreateDevEnum>(ref DsGuids.CLSID_SystemDeviceEnum, "SystemDeviceEnum");
        try
        {
            int hr = devEnum.CreateClassEnumerator(ref DsGuids.CLSID_VideoInputDeviceCategory, out IEnumMoniker? monikers, 0);
            if (hr != 0 || monikers is null)
                throw new InvalidOperationException("비디오 캡처 장치를 찾지 못했습니다.");

            try
            {
                var one = new IMoniker?[1];
                while (monikers.Next(1, one, IntPtr.Zero) == 0 && one[0] is not null)
                {
                    IMoniker moniker = one[0]!;
                    try
                    {
                        if (ReadBagString(moniker, "DevicePath") != devicePath) continue;

                        DsApi.Check(moniker.BindToObject(IntPtr.Zero, IntPtr.Zero, ref DsGuids.IID_IBaseFilter,
                            out object? filter), "캡처 필터 바인딩");
                        return (IBaseFilter)filter!;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(moniker);
                        one[0] = null;
                    }
                }
            }
            finally { Marshal.ReleaseComObject(monikers); }
        }
        finally { Marshal.ReleaseComObject(devEnum); }

        throw new InvalidOperationException("해당 장치가 목록에 없습니다. 장치가 분리되었을 수 있습니다.");
    }

    /// <summary>필터에서 첫 번째 출력 핀을 찾는다. 호출자가 해제한다.</summary>
    internal static IPin FindOutputPin(IBaseFilter filter)
    {
        DsApi.Check(filter.EnumPins(out IEnumPins? pins), "핀 열거");
        try
        {
            var one = new IPin?[1];
            while (pins!.Next(1, one, IntPtr.Zero) == 0 && one[0] is not null)
            {
                IPin pin = one[0]!;
                one[0] = null;
                if (pin.QueryDirection(out PinDirection dir) == 0 && dir == PinDirection.Output)
                    return pin;
                Marshal.ReleaseComObject(pin);
            }
        }
        finally { Marshal.ReleaseComObject(pins!); }

        throw new InvalidOperationException("캡처 필터에 출력 핀이 없습니다.");
    }

    /// <summary>장치가 제공하는 캡처 포맷 전체.</summary>
    public static List<CaptureFormat> ListFormats(CaptureDevice device)
    {
        IBaseFilter filter = CreateFilter(device.SymbolicLink);
        try
        {
            IPin pin = FindOutputPin(filter);
            try { return ListFormats(pin); }
            finally { Marshal.ReleaseComObject(pin); }
        }
        finally { Marshal.ReleaseComObject(filter); }
    }

    internal static List<CaptureFormat> ListFormats(IPin capturePin)
    {
        var config = (IAMStreamConfig)capturePin;
        DsApi.Check(config.GetNumberOfCapabilities(out int count, out int capsSize), "포맷 개수 조회");

        var formats = new List<CaptureFormat>(count);
        IntPtr caps = Marshal.AllocCoTaskMem(Math.Max(capsSize, 512));
        try
        {
            for (int i = 0; i < count; i++)
            {
                if (config.GetStreamCaps(i, out IntPtr pmt, caps) != 0 || pmt == IntPtr.Zero) continue;
                try
                {
                    var mt = Marshal.PtrToStructure<AmMediaType>(pmt);
                    if (mt.MajorType != DsGuids.MEDIATYPE_Video) continue;
                    if (!DsApi.TryReadVideoFormat(mt, out int w, out int h, out double fps)) continue;
                    formats.Add(new CaptureFormat(i, w, h, fps, DsGuids.DescribeSubtype(mt.Subtype)));
                }
                finally { DsApi.FreeMediaType(pmt); }
            }
        }
        finally { Marshal.FreeCoTaskMem(caps); }

        return formats;
    }

    /// <summary>
    /// 목표 프레임레이트를 만족하는 포맷 중 기본값을 고른다.
    /// 4K 를 2채널로 돌리면 대부분의 PC 가 못 버티므로 1080p 를 우선하고,
    /// 1080p 가 없으면 목표 fps 를 만족하는 가장 작은 해상도를 쓴다.
    /// </summary>
    public static CaptureFormat? PickDefaultFormat(IReadOnlyList<CaptureFormat> formats, int targetFps = 60)
    {
        List<CaptureFormat> usable = formats
            .Where(f => f.CanPreview || f.IsPreferredForEncoding)
            .ToList();
        if (usable.Count == 0) usable = formats.ToList();
        if (usable.Count == 0) return null;

        List<CaptureFormat> atTargetFps = usable.Where(f => f.FrameRate >= targetFps - 0.5).ToList();
        List<CaptureFormat> pool = atTargetFps.Count > 0 ? atTargetFps : usable;

        // 인코더가 바로 먹는 NV12 > 그 외, 1080p 정확히 일치 > 그 외, 작은 해상도 우선
        return pool
            .OrderByDescending(f => f.IsPreferredForEncoding)
            .ThenByDescending(f => f.Width == 1920 && f.Height == 1080)
            .ThenBy(f => f.PixelCount)
            .ThenByDescending(f => f.FrameRate)
            .First();
    }

    /// <summary>캡처 핀에 <paramref name="format"/> 을 적용한다.</summary>
    internal static void ApplyFormat(IPin capturePin, CaptureFormat format)
    {
        var config = (IAMStreamConfig)capturePin;
        IntPtr caps = Marshal.AllocCoTaskMem(512);
        try
        {
            DsApi.Check(config.GetStreamCaps(format.Index, out IntPtr pmt, caps),
                $"포맷 조회(index {format.Index})");
            if (pmt == IntPtr.Zero) throw new InvalidOperationException("포맷 정보를 가져오지 못했습니다.");
            try
            {
                DsApi.Check(config.SetFormat(pmt), $"포맷 적용({format})");
            }
            finally { DsApi.FreeMediaType(pmt); }
        }
        finally { Marshal.FreeCoTaskMem(caps); }
    }

    private static string? ReadBagString(IMoniker moniker, string property)
    {
        int hr = moniker.BindToStorage(IntPtr.Zero, IntPtr.Zero, ref DsGuids.IID_IPropertyBag, out object? bagObj);
        if (hr < 0 || bagObj is null) return null;

        var bag = (IPropertyBag)bagObj;
        try
        {
            return bag.Read(property, out object? value, IntPtr.Zero) == 0 ? value as string : null;
        }
        finally { Marshal.ReleaseComObject(bag); }
    }
}
