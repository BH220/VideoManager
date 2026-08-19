using System.Runtime.InteropServices;

namespace VideoManager.Core.Interop;

/// <summary>Media Foundation 에서 사용하는 GUID 상수.</summary>
internal static class MfGuids
{
    // 디바이스 열거용 특성
    public static Guid MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE = new("c60ac5fe-252a-478f-a0ef-bc8fa5f7cad3");
    public static Guid MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP = new("8ac3587a-4ae7-42d8-99e0-0a6013eef90f");
    public static Guid MF_DEVSOURCE_ATTRIBUTE_FRIENDLY_NAME = new("60d0e559-52f8-4fa2-bbce-acdb34a8ec01");
    public static Guid MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_SYMBOLIC_LINK = new("58f0aad8-22bf-4f8a-bb3d-d2c4978c6e2f");

    // 미디어 타입 특성
    public static Guid MF_MT_MAJOR_TYPE = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    public static Guid MF_MT_SUBTYPE = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    public static Guid MF_MT_FRAME_SIZE = new("1652c33d-d6b2-4012-b834-72030849a37d");
    public static Guid MF_MT_FRAME_RATE = new("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
    public static Guid MF_MT_PIXEL_ASPECT_RATIO = new("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
    public static Guid MF_MT_INTERLACE_MODE = new("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
    public static Guid MF_MT_AVG_BITRATE = new("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
    public static Guid MF_MT_ALL_SAMPLES_INDEPENDENT = new("c9173739-5e56-461c-b713-46fb995cb95f");
    public static Guid MF_MT_DEFAULT_STRIDE = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");

    // 소스 리더 / 싱크 라이터 특성
    public static Guid MF_SOURCE_READER_ENABLE_VIDEO_PROCESSING = new("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
    public static Guid MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS = new("a634a91c-822b-41b9-a494-4de4643612b0");
    public static Guid MF_SINK_WRITER_DISABLE_THROTTLING = new("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");

    // 메이저 타입
    public static Guid MFMediaType_Video = new("73646976-0000-0010-8000-00aa00389b71");

    // 서브 타입
    public static Guid MFVideoFormat_NV12 = FourCc("NV12");
    public static Guid MFVideoFormat_YUY2 = FourCc("YUY2");
    public static Guid MFVideoFormat_MJPG = FourCc("MJPG");
    public static Guid MFVideoFormat_H264 = FourCc("H264");

    /// <summary>FOURCC 기반 미디어 서브타입 GUID를 만든다.</summary>
    public static Guid FourCc(string cc)
    {
        uint v = (uint)(cc[0] | (cc[1] << 8) | (cc[2] << 16) | (cc[3] << 24));
        return new Guid(v, 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71);
    }

    /// <summary>FOURCC 기반 GUID 이면 네 글자 코드를, 아니면 알려진 이름이나 GUID 문자열을 돌려준다.</summary>
    public static string DescribeSubtype(Guid subtype)
    {
        Span<byte> b = stackalloc byte[16];
        subtype.TryWriteBytes(b);
        // 뒤쪽 12바이트가 FOURCC 규약과 같으면 앞 4바이트가 네 글자 코드다.
        Guid probe = new(BitConverter.ToUInt32(b[..4]), 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71);
        if (probe == subtype)
        {
            char[] cc = { (char)b[0], (char)b[1], (char)b[2], (char)b[3] };
            if (Array.TrueForAll(cc, c => c >= 32 && c < 127))
                return new string(cc).TrimEnd();
        }
        return subtype == new Guid("00000016-0000-0010-8000-00aa00389b71") ? "RGB32" : subtype.ToString();
    }
}

/// <summary>Media Foundation HRESULT 및 열거 상수.</summary>
internal static class MfConst
{
    public const int S_OK = 0;
    public const int MF_E_NO_MORE_TYPES = unchecked((int)0xC00D36B9);
    public const int MF_E_INVALIDMEDIATYPE = unchecked((int)0xC00D36B4);

    public const int MF_VERSION = 0x00020070; // MF_SDK_VERSION(2) << 16 | MF_API_VERSION(0x70)
    public const int MFSTARTUP_FULL = 0;

    public const int MF_SOURCE_READER_FIRST_VIDEO_STREAM = unchecked((int)0xFFFFFFFC);
    public const int MF_SOURCE_READER_ALL_STREAMS = unchecked((int)0xFFFFFFFE);

    public const int MF_SOURCE_READERF_ERROR = 0x00000001;
    public const int MF_SOURCE_READERF_ENDOFSTREAM = 0x00000002;
    public const int MF_SOURCE_READERF_NEWSTREAM = 0x00000004;
    public const int MF_SOURCE_READERF_CURRENTMEDIATYPECHANGED = 0x00000010;
    public const int MF_SOURCE_READERF_STREAMTICK = 0x00000100;

    public const int MFVideoInterlace_Progressive = 2;
}

internal static class MfApi
{
    [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFStartup(int version, int flags);

    [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFShutdown();

    [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFCreateAttributes(out IMFAttributes attributes, int initialSize);

    [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFCreateMediaType(out IMFMediaType mediaType);

    [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFCreateSample(out IMFSample sample);

    [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFCreateMemoryBuffer(int maxLength, out IMFMediaBuffer buffer);

    [DllImport("mf.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFEnumDeviceSources(IMFAttributes attributes, out IntPtr activateArray, out int count);

    /// <summary>심볼릭 링크만으로 캡처 디바이스 소스를 만든다. IMFActivate 를 들고 다니지 않아도 된다.</summary>
    [DllImport("mf.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFCreateDeviceSource(IMFAttributes attributes, out IMFMediaSource mediaSource);

    [DllImport("mfreadwrite.dll", ExactSpelling = true, PreserveSig = false)]
    public static extern void MFCreateSourceReaderFromMediaSource(
        IMFMediaSource mediaSource, IMFAttributes? attributes, out IMFSourceReader sourceReader);

    [DllImport("mfreadwrite.dll", ExactSpelling = true, PreserveSig = false, CharSet = CharSet.Unicode)]
    public static extern void MFCreateSourceReaderFromURL(
        string url, IMFAttributes? attributes, out IMFSourceReader sourceReader);

    [DllImport("mfreadwrite.dll", ExactSpelling = true, PreserveSig = false, CharSet = CharSet.Unicode)]
    public static extern void MFCreateSinkWriterFromURL(
        string outputUrl, IntPtr byteStream, IMFAttributes? attributes, out IMFSinkWriter sinkWriter);

    /// <summary>UINT64 로 저장되는 두 개의 32비트 값을 묶는다 (상위=high, 하위=low).</summary>
    public static long Pack2UInt32(uint high, uint low) => (long)(((ulong)high << 32) | low);

    public static void Unpack2UInt32(long packed, out uint high, out uint low)
    {
        ulong v = (ulong)packed;
        high = (uint)(v >> 32);
        low = (uint)(v & 0xFFFFFFFF);
    }

    public static void Check(int hr, string what)
    {
        if (hr < 0) throw new COMException($"{what} 실패 (HRESULT 0x{hr:X8})", hr);
    }
}

[ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFAttributes
{
    [PreserveSig] int GetItem(ref Guid key, IntPtr value);
    [PreserveSig] int GetItemType(ref Guid key, out int type);
    [PreserveSig] int CompareItem(ref Guid key, IntPtr value, out int result);
    [PreserveSig] int Compare(IMFAttributes theirs, int matchType, out int result);
    [PreserveSig] int GetUINT32(ref Guid key, out int value);
    [PreserveSig] int GetUINT64(ref Guid key, out long value);
    [PreserveSig] int GetDouble(ref Guid key, out double value);
    [PreserveSig] int GetGUID(ref Guid key, out Guid value);
    [PreserveSig] int GetStringLength(ref Guid key, out int length);
    [PreserveSig] int GetString(ref Guid key, IntPtr value, int bufSize, IntPtr length);
    [PreserveSig] int GetAllocatedString(ref Guid key, out IntPtr value, out int length);
    [PreserveSig] int GetBlobSize(ref Guid key, out int size);
    [PreserveSig] int GetBlob(ref Guid key, IntPtr buf, int bufSize, IntPtr size);
    [PreserveSig] int GetAllocatedBlob(ref Guid key, out IntPtr buf, out int size);
    [PreserveSig] int GetUnknown(ref Guid key, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int SetItem(ref Guid key, IntPtr value);
    [PreserveSig] int DeleteItem(ref Guid key);
    [PreserveSig] int DeleteAllItems();
    [PreserveSig] int SetUINT32(ref Guid key, int value);
    [PreserveSig] int SetUINT64(ref Guid key, long value);
    [PreserveSig] int SetDouble(ref Guid key, double value);
    [PreserveSig] int SetGUID(ref Guid key, ref Guid value);
    [PreserveSig] int SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
    [PreserveSig] int SetBlob(ref Guid key, IntPtr buf, int bufSize);
    [PreserveSig] int SetUnknown(ref Guid key, [MarshalAs(UnmanagedType.IUnknown)] object? unknown);
    [PreserveSig] int LockStore();
    [PreserveSig] int UnlockStore();
    [PreserveSig] int GetCount(out int count);
    [PreserveSig] int GetItemByIndex(int index, out Guid key, IntPtr value);
    [PreserveSig] int CopyAllItems(IMFAttributes dest);
}

[ComImport, Guid("7fee9e9a-4a89-47a6-899c-b6a53a70fb67"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFActivate : IMFAttributes
{
    // --- IMFAttributes (vtable 순서 유지용 재선언) ---
    [PreserveSig] new int GetItem(ref Guid key, IntPtr value);
    [PreserveSig] new int GetItemType(ref Guid key, out int type);
    [PreserveSig] new int CompareItem(ref Guid key, IntPtr value, out int result);
    [PreserveSig] new int Compare(IMFAttributes theirs, int matchType, out int result);
    [PreserveSig] new int GetUINT32(ref Guid key, out int value);
    [PreserveSig] new int GetUINT64(ref Guid key, out long value);
    [PreserveSig] new int GetDouble(ref Guid key, out double value);
    [PreserveSig] new int GetGUID(ref Guid key, out Guid value);
    [PreserveSig] new int GetStringLength(ref Guid key, out int length);
    [PreserveSig] new int GetString(ref Guid key, IntPtr value, int bufSize, IntPtr length);
    [PreserveSig] new int GetAllocatedString(ref Guid key, out IntPtr value, out int length);
    [PreserveSig] new int GetBlobSize(ref Guid key, out int size);
    [PreserveSig] new int GetBlob(ref Guid key, IntPtr buf, int bufSize, IntPtr size);
    [PreserveSig] new int GetAllocatedBlob(ref Guid key, out IntPtr buf, out int size);
    [PreserveSig] new int GetUnknown(ref Guid key, ref Guid riid, out IntPtr ppv);
    [PreserveSig] new int SetItem(ref Guid key, IntPtr value);
    [PreserveSig] new int DeleteItem(ref Guid key);
    [PreserveSig] new int DeleteAllItems();
    [PreserveSig] new int SetUINT32(ref Guid key, int value);
    [PreserveSig] new int SetUINT64(ref Guid key, long value);
    [PreserveSig] new int SetDouble(ref Guid key, double value);
    [PreserveSig] new int SetGUID(ref Guid key, ref Guid value);
    [PreserveSig] new int SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
    [PreserveSig] new int SetBlob(ref Guid key, IntPtr buf, int bufSize);
    [PreserveSig] new int SetUnknown(ref Guid key, [MarshalAs(UnmanagedType.IUnknown)] object? unknown);
    [PreserveSig] new int LockStore();
    [PreserveSig] new int UnlockStore();
    [PreserveSig] new int GetCount(out int count);
    [PreserveSig] new int GetItemByIndex(int index, out Guid key, IntPtr value);
    [PreserveSig] new int CopyAllItems(IMFAttributes dest);

    // --- IMFActivate ---
    [PreserveSig] int ActivateObject(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
    [PreserveSig] int ShutdownObject();
    [PreserveSig] int DetachObject();
}

[ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaType : IMFAttributes
{
    // --- IMFAttributes (vtable 순서 유지용 재선언) ---
    [PreserveSig] new int GetItem(ref Guid key, IntPtr value);
    [PreserveSig] new int GetItemType(ref Guid key, out int type);
    [PreserveSig] new int CompareItem(ref Guid key, IntPtr value, out int result);
    [PreserveSig] new int Compare(IMFAttributes theirs, int matchType, out int result);
    [PreserveSig] new int GetUINT32(ref Guid key, out int value);
    [PreserveSig] new int GetUINT64(ref Guid key, out long value);
    [PreserveSig] new int GetDouble(ref Guid key, out double value);
    [PreserveSig] new int GetGUID(ref Guid key, out Guid value);
    [PreserveSig] new int GetStringLength(ref Guid key, out int length);
    [PreserveSig] new int GetString(ref Guid key, IntPtr value, int bufSize, IntPtr length);
    [PreserveSig] new int GetAllocatedString(ref Guid key, out IntPtr value, out int length);
    [PreserveSig] new int GetBlobSize(ref Guid key, out int size);
    [PreserveSig] new int GetBlob(ref Guid key, IntPtr buf, int bufSize, IntPtr size);
    [PreserveSig] new int GetAllocatedBlob(ref Guid key, out IntPtr buf, out int size);
    [PreserveSig] new int GetUnknown(ref Guid key, ref Guid riid, out IntPtr ppv);
    [PreserveSig] new int SetItem(ref Guid key, IntPtr value);
    [PreserveSig] new int DeleteItem(ref Guid key);
    [PreserveSig] new int DeleteAllItems();
    [PreserveSig] new int SetUINT32(ref Guid key, int value);
    [PreserveSig] new int SetUINT64(ref Guid key, long value);
    [PreserveSig] new int SetDouble(ref Guid key, double value);
    [PreserveSig] new int SetGUID(ref Guid key, ref Guid value);
    [PreserveSig] new int SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
    [PreserveSig] new int SetBlob(ref Guid key, IntPtr buf, int bufSize);
    [PreserveSig] new int SetUnknown(ref Guid key, [MarshalAs(UnmanagedType.IUnknown)] object? unknown);
    [PreserveSig] new int LockStore();
    [PreserveSig] new int UnlockStore();
    [PreserveSig] new int GetCount(out int count);
    [PreserveSig] new int GetItemByIndex(int index, out Guid key, IntPtr value);
    [PreserveSig] new int CopyAllItems(IMFAttributes dest);

    // --- IMFMediaType ---
    [PreserveSig] int GetMajorType(out Guid majorType);
    [PreserveSig] int IsCompressedFormat(out int compressed);
    [PreserveSig] int IsEqual(IMFMediaType mediaType, out int flags);
    [PreserveSig] int GetRepresentation(Guid representation, out IntPtr ppv);
    [PreserveSig] int FreeRepresentation(Guid representation, IntPtr pv);
}

[ComImport, Guid("279a808d-aec7-40c8-9c6b-a6b492c78a66"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaSource
{
    // --- IMFMediaEventGenerator ---
    [PreserveSig] int GetEvent(int flags, out IntPtr ev);
    [PreserveSig] int BeginGetEvent(IntPtr callback, IntPtr state);
    [PreserveSig] int EndGetEvent(IntPtr result, out IntPtr ev);
    [PreserveSig] int QueueEvent(int met, ref Guid extendedType, int status, IntPtr value);

    // --- IMFMediaSource ---
    [PreserveSig] int GetCharacteristics(out int characteristics);
    [PreserveSig] int CreatePresentationDescriptor(out IntPtr presentationDescriptor);
    [PreserveSig] int Start(IntPtr presentationDescriptor, ref Guid timeFormat, IntPtr startPosition);
    [PreserveSig] int Stop();
    [PreserveSig] int Pause();
    [PreserveSig] int Shutdown();
}

[ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFSourceReader
{
    [PreserveSig] int GetStreamSelection(int streamIndex, out int selected);
    [PreserveSig] int SetStreamSelection(int streamIndex, int selected);
    [PreserveSig] int GetNativeMediaType(int streamIndex, int mediaTypeIndex, out IMFMediaType? mediaType);
    [PreserveSig] int GetCurrentMediaType(int streamIndex, out IMFMediaType? mediaType);
    [PreserveSig] int SetCurrentMediaType(int streamIndex, IntPtr reserved, IMFMediaType mediaType);
    [PreserveSig] int SetCurrentPosition(ref Guid timeFormat, IntPtr position);
    [PreserveSig] int ReadSample(int streamIndex, int controlFlags, out int actualStreamIndex,
        out int streamFlags, out long timestamp, out IMFSample? sample);
    [PreserveSig] int Flush(int streamIndex);
    [PreserveSig] int GetServiceForStream(int streamIndex, ref Guid guidService, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetPresentationAttribute(int streamIndex, ref Guid guidAttribute, IntPtr value);
}

[ComImport, Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFSinkWriter
{
    [PreserveSig] int AddStream(IMFMediaType targetMediaType, out int streamIndex);
    [PreserveSig] int SetInputMediaType(int streamIndex, IMFMediaType inputMediaType, IMFAttributes? encodingParameters);
    [PreserveSig] int BeginWriting();
    [PreserveSig] int WriteSample(int streamIndex, IMFSample sample);
    [PreserveSig] int SendStreamTick(int streamIndex, long timestamp);
    [PreserveSig] int PlaceMarker(int streamIndex, IntPtr context);
    [PreserveSig] int NotifyEndOfSegment(int streamIndex);
    [PreserveSig] int Flush(int streamIndex);
    /// <summary>IMFSinkWriter::Finalize. object.Finalize 와 충돌하지 않도록 이름만 바꿨다 (vtable 위치는 동일).</summary>
    [PreserveSig] int FinalizeWriting();
    [PreserveSig] int GetServiceForStream(int streamIndex, ref Guid guidService, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetStatistics(int streamIndex, IntPtr stats);
}

[ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFSample : IMFAttributes
{
    // --- IMFAttributes (vtable 순서 유지용 재선언) ---
    [PreserveSig] new int GetItem(ref Guid key, IntPtr value);
    [PreserveSig] new int GetItemType(ref Guid key, out int type);
    [PreserveSig] new int CompareItem(ref Guid key, IntPtr value, out int result);
    [PreserveSig] new int Compare(IMFAttributes theirs, int matchType, out int result);
    [PreserveSig] new int GetUINT32(ref Guid key, out int value);
    [PreserveSig] new int GetUINT64(ref Guid key, out long value);
    [PreserveSig] new int GetDouble(ref Guid key, out double value);
    [PreserveSig] new int GetGUID(ref Guid key, out Guid value);
    [PreserveSig] new int GetStringLength(ref Guid key, out int length);
    [PreserveSig] new int GetString(ref Guid key, IntPtr value, int bufSize, IntPtr length);
    [PreserveSig] new int GetAllocatedString(ref Guid key, out IntPtr value, out int length);
    [PreserveSig] new int GetBlobSize(ref Guid key, out int size);
    [PreserveSig] new int GetBlob(ref Guid key, IntPtr buf, int bufSize, IntPtr size);
    [PreserveSig] new int GetAllocatedBlob(ref Guid key, out IntPtr buf, out int size);
    [PreserveSig] new int GetUnknown(ref Guid key, ref Guid riid, out IntPtr ppv);
    [PreserveSig] new int SetItem(ref Guid key, IntPtr value);
    [PreserveSig] new int DeleteItem(ref Guid key);
    [PreserveSig] new int DeleteAllItems();
    [PreserveSig] new int SetUINT32(ref Guid key, int value);
    [PreserveSig] new int SetUINT64(ref Guid key, long value);
    [PreserveSig] new int SetDouble(ref Guid key, double value);
    [PreserveSig] new int SetGUID(ref Guid key, ref Guid value);
    [PreserveSig] new int SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
    [PreserveSig] new int SetBlob(ref Guid key, IntPtr buf, int bufSize);
    [PreserveSig] new int SetUnknown(ref Guid key, [MarshalAs(UnmanagedType.IUnknown)] object? unknown);
    [PreserveSig] new int LockStore();
    [PreserveSig] new int UnlockStore();
    [PreserveSig] new int GetCount(out int count);
    [PreserveSig] new int GetItemByIndex(int index, out Guid key, IntPtr value);
    [PreserveSig] new int CopyAllItems(IMFAttributes dest);

    // --- IMFSample ---
    [PreserveSig] int GetSampleFlags(out int flags);
    [PreserveSig] int SetSampleFlags(int flags);
    [PreserveSig] int GetSampleTime(out long time);
    [PreserveSig] int SetSampleTime(long time);
    [PreserveSig] int GetSampleDuration(out long duration);
    [PreserveSig] int SetSampleDuration(long duration);
    [PreserveSig] int GetBufferCount(out int count);
    [PreserveSig] int GetBufferByIndex(int index, out IMFMediaBuffer buffer);
    [PreserveSig] int ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
    [PreserveSig] int AddBuffer(IMFMediaBuffer buffer);
    [PreserveSig] int RemoveBufferByIndex(int index);
    [PreserveSig] int RemoveAllBuffers();
    [PreserveSig] int GetTotalLength(out int totalLength);
    [PreserveSig] int CopyToBuffer(IMFMediaBuffer buffer);
}

[ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaBuffer
{
    [PreserveSig] int Lock(out IntPtr buffer, out int maxLength, out int currentLength);
    [PreserveSig] int Unlock();
    [PreserveSig] int GetCurrentLength(out int currentLength);
    [PreserveSig] int SetCurrentLength(int currentLength);
    [PreserveSig] int GetMaxLength(out int maxLength);
}
