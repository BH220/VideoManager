using System.Runtime.InteropServices;

namespace VideoManager.Core.Interop;

/// <summary>
/// DirectShow COM 인터롭. AVerMedia GC573 처럼 Media Foundation 으로 열리지 않는
/// 전문가용 캡처카드를 다루기 위해 필요하다.
/// </summary>
/// <remarks>
/// 인터페이스는 실제로 호출하는 메서드까지만 선언한다. COM vtable 은 앞에서부터
/// 순서가 맞으면 되고 뒤쪽 메서드는 생략해도 안전하다.
/// </remarks>
internal static class DsGuids
{
    // 필터 / 열거자 CLSID
    public static Guid CLSID_SystemDeviceEnum = new("62BE5D10-60EB-11d0-BD3B-00A0C911CE86");
    public static Guid CLSID_VideoInputDeviceCategory = new("860BB310-5D01-11d0-BD3B-00A0C911CE86");
    public static Guid CLSID_FilterGraph = new("e436ebb3-524f-11ce-9f53-0020af0ba770");
    public static Guid CLSID_CaptureGraphBuilder2 = new("BF87B6E1-8C27-11d0-B3F0-00AA003761C5");
    public static Guid CLSID_SampleGrabber = new("C1F400A0-3F08-11d3-9F0B-006008039E37");
    public static Guid CLSID_NullRenderer = new("C1F400A4-3F08-11d3-9F0B-006008039E37");

    // 인터페이스 IID
    public static Guid IID_IPropertyBag = new("55272A00-42CB-11CE-8135-00AA004BB851");
    public static Guid IID_IBaseFilter = new("56a86895-0ad4-11ce-b03a-0020af0ba770");
    public static Guid IID_IAMStreamConfig = new("C6E13340-30AC-11d0-A18C-00A0C9118956");

    // 미디어 타입.
    // FOURCC 계열은 손으로 적지 않고 계산해서 오타 가능성을 없앤다.
    public static Guid MEDIATYPE_Video = MfGuids.FourCc("vids");
    public static Guid MEDIASUBTYPE_YUY2 = MfGuids.FourCc("YUY2");
    public static Guid MEDIASUBTYPE_NV12 = MfGuids.FourCc("NV12");
    public static Guid MEDIASUBTYPE_UYVY = MfGuids.FourCc("UYVY");
    public static Guid MEDIASUBTYPE_MJPG = MfGuids.FourCc("MJPG");

    // RGB 계열은 DirectShow 고유 GUID 체계다 (e436eb78~7e 연속 번호).
    // RGB24(...7d) 는 GC573 이 보고한 포맷과 실제로 매칭되어 검증되었다.
    public static Guid MEDIASUBTYPE_RGB24 = new("e436eb7d-524f-11ce-9f53-0020af0ba770");
    public static Guid MEDIASUBTYPE_RGB32 = new("e436eb7e-524f-11ce-9f53-0020af0ba770");

    public static Guid FORMAT_VideoInfo = new("05589f80-c356-11ce-bf01-00aa0055595a");
    public static Guid FORMAT_VideoInfo2 = new("F72A76A0-EB0A-11d0-ACE4-0000C0CC16BA");

    // 핀 카테고리
    public static Guid PIN_CATEGORY_CAPTURE = new("fb6c4281-0353-11d1-905f-0000c0cc16ba");

    /// <summary>DirectShow 서브타입 GUID 를 읽기 쉬운 이름으로.</summary>
    public static string DescribeSubtype(Guid subtype)
    {
        if (subtype == MEDIASUBTYPE_YUY2) return "YUY2";
        if (subtype == MEDIASUBTYPE_NV12) return "NV12";
        if (subtype == MEDIASUBTYPE_UYVY) return "UYVY";
        if (subtype == MEDIASUBTYPE_MJPG) return "MJPG";
        if (subtype == MEDIASUBTYPE_RGB24) return "RGB24";
        if (subtype == MEDIASUBTYPE_RGB32) return "RGB32";
        // FOURCC 규약이면 네 글자로 보여 준다.
        return MfGuids.DescribeSubtype(subtype);
    }
}

internal enum PinDirection
{
    Input = 0,
    Output = 1,
}

[StructLayout(LayoutKind.Sequential)]
internal struct AmMediaType
{
    public Guid MajorType;
    public Guid Subtype;
    public int FixedSizeSamples;      // BOOL
    public int TemporalCompression;   // BOOL
    public int SampleSize;
    public Guid FormatType;
    public IntPtr Unk;                // IUnknown*
    public int FormatSize;
    public IntPtr Format;             // 보통 VIDEOINFOHEADER 또는 VIDEOINFOHEADER2
}

[StructLayout(LayoutKind.Sequential)]
internal struct DsRect
{
    public int Left, Top, Right, Bottom;
}

[StructLayout(LayoutKind.Sequential)]
internal struct BitmapInfoHeader
{
    public int Size;
    public int Width;
    public int Height;
    public short Planes;
    public short BitCount;
    public int Compression;
    public int SizeImage;
    public int XPelsPerMeter;
    public int YPelsPerMeter;
    public int ClrUsed;
    public int ClrImportant;
}

[StructLayout(LayoutKind.Sequential)]
internal struct VideoInfoHeader
{
    public DsRect Source;
    public DsRect Target;
    public int BitRate;
    public int BitErrorRate;
    public long AvgTimePerFrame; // 100ns 단위
    public BitmapInfoHeader BmiHeader;
}

[StructLayout(LayoutKind.Sequential)]
internal struct VideoInfoHeader2
{
    public DsRect Source;
    public DsRect Target;
    public int BitRate;
    public int BitErrorRate;
    public long AvgTimePerFrame;
    public int InterlaceFlags;
    public int CopyProtectFlags;
    public int PictAspectRatioX;
    public int PictAspectRatioY;
    public int ControlFlags;
    public int Reserved2;
    public BitmapInfoHeader BmiHeader;
}

[StructLayout(LayoutKind.Sequential)]
internal struct FilterInfo
{
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string Name;
    [MarshalAs(UnmanagedType.IUnknown)]
    public object? FilterGraph;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PinInfo
{
    [MarshalAs(UnmanagedType.IUnknown)]
    public object? Filter;
    public PinDirection Direction;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string Name;
}

[ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICreateDevEnum
{
    [PreserveSig] int CreateClassEnumerator(ref Guid deviceClass, out IEnumMoniker? enumMoniker, int flags);
}

[ComImport, Guid("00000102-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IEnumMoniker
{
    [PreserveSig] int Next(int count, [Out, MarshalAs(UnmanagedType.LPArray)] IMoniker?[] monikers, IntPtr fetched);
    [PreserveSig] int Skip(int count);
    [PreserveSig] int Reset();
}

[ComImport, Guid("0000000f-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMoniker
{
    // --- IPersist ---
    [PreserveSig] int GetClassID(out Guid classId);
    // --- IPersistStream ---
    [PreserveSig] int IsDirty();
    [PreserveSig] int Load(IntPtr stream);
    [PreserveSig] int Save(IntPtr stream, [MarshalAs(UnmanagedType.Bool)] bool clearDirty);
    [PreserveSig] int GetSizeMax(out long size);
    // --- IMoniker ---
    [PreserveSig] int BindToObject(IntPtr bindCtx, IntPtr moniker, ref Guid riid,
        [MarshalAs(UnmanagedType.IUnknown)] out object? result);
    [PreserveSig] int BindToStorage(IntPtr bindCtx, IntPtr moniker, ref Guid riid,
        [MarshalAs(UnmanagedType.IUnknown)] out object? result);
}

[ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyBag
{
    [PreserveSig] int Read([MarshalAs(UnmanagedType.LPWStr)] string name,
        [MarshalAs(UnmanagedType.Struct)] out object? value, IntPtr errorLog);
    [PreserveSig] int Write([MarshalAs(UnmanagedType.LPWStr)] string name,
        [MarshalAs(UnmanagedType.Struct)] ref object value);
}

[ComImport, Guid("56a86895-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IBaseFilter
{
    // --- IPersist ---
    [PreserveSig] int GetClassID(out Guid classId);
    // --- IMediaFilter ---
    [PreserveSig] int Stop();
    [PreserveSig] int Pause();
    [PreserveSig] int Run(long start);
    [PreserveSig] int GetState(int msTimeout, out int state);
    [PreserveSig] int SetSyncSource(IntPtr clock);
    [PreserveSig] int GetSyncSource(out IntPtr clock);
    // --- IBaseFilter ---
    [PreserveSig] int EnumPins(out IEnumPins? pins);
    [PreserveSig] int FindPin([MarshalAs(UnmanagedType.LPWStr)] string id, out IPin? pin);
    [PreserveSig] int QueryFilterInfo(out FilterInfo info);
    [PreserveSig] int JoinFilterGraph(IntPtr graph, [MarshalAs(UnmanagedType.LPWStr)] string? name);
}

[ComImport, Guid("56a86892-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IEnumPins
{
    [PreserveSig] int Next(int count, [Out, MarshalAs(UnmanagedType.LPArray)] IPin?[] pins, IntPtr fetched);
    [PreserveSig] int Skip(int count);
    [PreserveSig] int Reset();
}

[ComImport, Guid("56a86891-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPin
{
    [PreserveSig] int Connect(IPin receivePin, IntPtr mediaType);
    [PreserveSig] int ReceiveConnection(IPin connector, IntPtr mediaType);
    [PreserveSig] int Disconnect();
    [PreserveSig] int ConnectedTo(out IPin? pin);
    [PreserveSig] int ConnectionMediaType(IntPtr mediaType);
    [PreserveSig] int QueryPinInfo(out PinInfo info);
    [PreserveSig] int QueryDirection(out PinDirection direction);
}

[ComImport, Guid("C6E13340-30AC-11d0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAMStreamConfig
{
    [PreserveSig] int SetFormat(IntPtr mediaType);
    [PreserveSig] int GetFormat(out IntPtr mediaType);
    [PreserveSig] int GetNumberOfCapabilities(out int count, out int size);
    [PreserveSig] int GetStreamCaps(int index, out IntPtr mediaType, IntPtr streamConfigCaps);
}

[ComImport, Guid("56a868a9-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IGraphBuilder
{
    // --- IFilterGraph ---
    [PreserveSig] int AddFilter(IBaseFilter filter, [MarshalAs(UnmanagedType.LPWStr)] string? name);
    [PreserveSig] int RemoveFilter(IBaseFilter filter);
    [PreserveSig] int EnumFilters(out IntPtr enumFilters);
    [PreserveSig] int FindFilterByName([MarshalAs(UnmanagedType.LPWStr)] string name, out IBaseFilter? filter);
    [PreserveSig] int ConnectDirect(IPin output, IPin input, IntPtr mediaType);
    [PreserveSig] int Reconnect(IPin pin);
    [PreserveSig] int Disconnect(IPin pin);
    [PreserveSig] int SetDefaultSyncSource();
    // 재생(RenderFile)은 쓰지 않는다. 최신 Windows 에서 DirectShow 는 MP4/H.264 를
    // 디먹싱하지 못해 VFW_E_UNSUPPORTED_STREAM 이 난다. 재생은 Media Engine 이 담당한다.
}

/// <summary>
/// 필터 그래프의 기준 클럭 제어용. 캡처 그래프에서 클럭을 떼면 렌더러가 샘플의 표시 시각을
/// 기다리지 않고 소스가 주는 대로 흘려보낸다.
/// </summary>
[ComImport, Guid("56a86899-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMediaFilter
{
    // --- IPersist ---
    [PreserveSig] int GetClassID(out Guid classId);
    // --- IMediaFilter ---
    [PreserveSig] int Stop();
    [PreserveSig] int Pause();
    [PreserveSig] int Run(long start);
    [PreserveSig] int GetState(int msTimeout, out int state);
    [PreserveSig] int SetSyncSource(IntPtr clock);
    [PreserveSig] int GetSyncSource(out IntPtr clock);
}

[ComImport, Guid("93E5A4E0-2D50-11d2-ABFA-00A0C9C6E38D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICaptureGraphBuilder2
{
    [PreserveSig] int SetFiltergraph(IGraphBuilder graph);
    [PreserveSig] int GetFiltergraph(out IGraphBuilder? graph);
    [PreserveSig] int SetOutputFileName(ref Guid type, [MarshalAs(UnmanagedType.LPWStr)] string name,
        out IBaseFilter? filter, out IntPtr sink);
    [PreserveSig] int FindInterface(ref Guid category, ref Guid type, IBaseFilter filter, ref Guid riid,
        [MarshalAs(UnmanagedType.IUnknown)] out object? result);
    [PreserveSig] int RenderStream(ref Guid category, ref Guid type,
        [MarshalAs(UnmanagedType.IUnknown)] object source, IBaseFilter? compressor, IBaseFilter? renderer);
}

[ComImport, Guid("6B652FFF-11FE-4fce-92AD-0266B5D7C78F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISampleGrabber
{
    [PreserveSig] int SetOneShot([MarshalAs(UnmanagedType.Bool)] bool oneShot);
    [PreserveSig] int SetMediaType([In] ref AmMediaType mediaType);
    [PreserveSig] int GetConnectedMediaType(out AmMediaType mediaType);
    [PreserveSig] int SetBufferSamples([MarshalAs(UnmanagedType.Bool)] bool bufferThem);
    [PreserveSig] int GetCurrentBuffer(ref int bufferSize, IntPtr buffer);
    [PreserveSig] int GetCurrentSample(out IntPtr sample);
    [PreserveSig] int SetCallback(ISampleGrabberCB? callback, int whichMethod);
}

/// <summary>Sample Grabber 가 프레임마다 호출하는 콜백. DirectShow 스트리밍 스레드에서 불린다.</summary>
[ComImport, Guid("0579154A-2B53-4994-B0D0-E773148EFF85"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISampleGrabberCB
{
    [PreserveSig] int SampleCB(double sampleTime, IMediaSample sample);
    [PreserveSig] int BufferCB(double sampleTime, IntPtr buffer, int bufferLength);
}

[ComImport, Guid("56a8689a-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMediaSample
{
    [PreserveSig] int GetPointer(out IntPtr buffer);
    [PreserveSig] int GetSize();
    [PreserveSig] int GetTime(out long start, out long end);
    [PreserveSig] int SetTime(IntPtr start, IntPtr end);
    [PreserveSig] int IsSyncPoint();
    [PreserveSig] int SetSyncPoint([MarshalAs(UnmanagedType.Bool)] bool syncPoint);
    [PreserveSig] int IsPreroll();
    [PreserveSig] int SetPreroll([MarshalAs(UnmanagedType.Bool)] bool preroll);
    [PreserveSig] int GetActualDataLength();
}

[ComImport, Guid("56a868b1-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMediaControl
{
    // --- IDispatch (vtable 자리 확보용, 호출하지 않는다) ---
    [PreserveSig] int GetTypeInfoCount(out int count);
    [PreserveSig] int GetTypeInfo(int index, int lcid, out IntPtr typeInfo);
    [PreserveSig] int GetIDsOfNames(ref Guid riid, IntPtr names, int count, int lcid, IntPtr dispIds);
    [PreserveSig] int Invoke(int dispIdMember, ref Guid riid, int lcid, short flags, IntPtr dispParams,
        IntPtr varResult, IntPtr excepInfo, IntPtr argErr);
    // --- IMediaControl ---
    [PreserveSig] int Run();
    [PreserveSig] int Pause();
    [PreserveSig] int Stop();
    [PreserveSig] int GetState(int msTimeout, out int filterState);
}

internal static class DsApi
{
    [DllImport("ole32.dll", ExactSpelling = true)]
    public static extern int CoCreateInstance(ref Guid clsid, IntPtr unkOuter, int context,
        ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object? instance);

    private const int CLSCTX_INPROC_SERVER = 1;

    /// <summary>인프로세스 COM 객체를 만든다.</summary>
    public static T Create<T>(ref Guid clsid, string what)
    {
        Guid iid = typeof(T).GUID;
        int hr = CoCreateInstance(ref clsid, IntPtr.Zero, CLSCTX_INPROC_SERVER, ref iid, out object? obj);
        if (hr < 0 || obj is null)
            throw new COMException($"{what} 생성 실패 (HRESULT 0x{hr:X8})", hr);
        return (T)obj;
    }

    public static void Check(int hr, string what)
    {
        if (hr < 0) throw new COMException($"{what} 실패 (HRESULT 0x{hr:X8})", hr);
    }

    /// <summary>GetStreamCaps / GetFormat 이 돌려준 AM_MEDIA_TYPE 을 해제한다.</summary>
    public static void FreeMediaType(IntPtr pmt)
    {
        if (pmt == IntPtr.Zero) return;
        var mt = Marshal.PtrToStructure<AmMediaType>(pmt);
        if (mt.FormatSize != 0 && mt.Format != IntPtr.Zero) Marshal.FreeCoTaskMem(mt.Format);
        if (mt.Unk != IntPtr.Zero) Marshal.Release(mt.Unk);
        Marshal.FreeCoTaskMem(pmt);
    }

    /// <summary>AM_MEDIA_TYPE 의 포맷 블록에서 해상도와 프레임레이트를 읽는다.</summary>
    public static bool TryReadVideoFormat(AmMediaType mt, out int width, out int height, out double fps)
    {
        width = height = 0; fps = 0;
        if (mt.Format == IntPtr.Zero || mt.FormatSize <= 0) return false;

        BitmapInfoHeader bmi;
        long avgTimePerFrame;

        int vihSize = Marshal.SizeOf<VideoInfoHeader>();
        int vih2Size = Marshal.SizeOf<VideoInfoHeader2>();

        // FORMAT_VideoInfo 를 먼저 본다. 알 수 없는 formattype 이면 크기로 판단한다.
        // (formattype GUID 하나에만 의존하지 않도록 크기 기준 폴백을 둔다.)
        bool isVih2 = mt.FormatType == DsGuids.FORMAT_VideoInfo2
                      || (mt.FormatType != DsGuids.FORMAT_VideoInfo && mt.FormatSize >= vih2Size);

        if (isVih2 && mt.FormatSize >= vih2Size)
        {
            var vih2 = Marshal.PtrToStructure<VideoInfoHeader2>(mt.Format);
            bmi = vih2.BmiHeader;
            avgTimePerFrame = vih2.AvgTimePerFrame;
        }
        else if (mt.FormatSize >= vihSize)
        {
            var vih = Marshal.PtrToStructure<VideoInfoHeader>(mt.Format);
            bmi = vih.BmiHeader;
            avgTimePerFrame = vih.AvgTimePerFrame;
        }
        else
        {
            return false;
        }

        width = bmi.Width;
        height = Math.Abs(bmi.Height); // 음수는 top-down 배치를 뜻한다
        if (width <= 0 || height <= 0) return false;

        // AvgTimePerFrame 은 100ns 단위 프레임 간격이다.
        if (avgTimePerFrame > 0) fps = 10_000_000.0 / avgTimePerFrame;
        return true;
    }
}
