using System.Diagnostics;
using System.Runtime.InteropServices;
using VideoManager.Core.Interop;

namespace VideoManager.Core;

/// <summary>
/// 캡처 장치 하나를 읽어서 H.264 MP4 파일로 기록한다 (비디오 전용, 오디오 없음).
/// </summary>
/// <remarks>
/// 캡처는 DirectShow (캡처 필터 → Sample Grabber → Null Renderer), 인코딩/먹싱은
/// Media Foundation 싱크 라이터를 쓴다. 대상 캡처카드(AVerMedia GC573)가 Media Foundation
/// 으로는 열리지 않고 DirectShow 로만 열리기 때문이다.
/// 그래프 구성과 해제는 전용 MTA 스레드에서만 한다.
/// </remarks>
public sealed class VideoRecorder : IDisposable
{
    private readonly CaptureDevice _device;
    private readonly string _outputPath;
    private readonly CaptureFormat _format;

    private Thread? _thread;
    private readonly ManualResetEventSlim _readyEvent = new(false);
    private readonly ManualResetEventSlim _stopEvent = new(false);
    private Exception? _startupError;

    private long _framesWritten;
    private long _framesDropped;

    /// <summary>싱크 라이터를 콜백 스레드와 정리 스레드가 함께 만지므로 잠금이 필요하다.</summary>
    private readonly object _writerGate = new();
    private IMFSinkWriter? _writer;
    private int _writerStreamIndex;
    private bool _writerClosed;

    private OutputLayout? _layout;
    private long _timeOffset = -1;
    private long _frameIndex;
    private readonly Stopwatch _previewClock = new();
    private TimeSpan _nextPreviewAt = TimeSpan.Zero;

    public VideoRecorder(CaptureDevice device, string outputPath, CaptureFormat format)
    {
        _device = device;
        _outputPath = outputPath;
        _format = format;
    }

    public CaptureDevice Device => _device;
    public string OutputPath => _outputPath;
    public CaptureFormat RequestedFormat => _format;

    /// <summary>실제로 연결된 포맷. 초기화가 끝난 뒤부터 값이 있다.</summary>
    public VideoFormatInfo? Format { get; private set; }

    public long FramesWritten => Interlocked.Read(ref _framesWritten);
    public long FramesDropped => Interlocked.Read(ref _framesDropped);

    /// <summary>
    /// 녹화 스레드가 끝난 뒤의 결과. <see cref="Stopped"/> 이벤트보다 먼저 채워지므로
    /// 이벤트 도착 순서에 의존하지 않고 읽을 수 있다.
    /// </summary>
    public RecorderStopped? Result { get; private set; }

    /// <summary>체크박스로 실시간 토글된다. 꺼져 있으면 변환 비용이 전혀 들지 않는다.</summary>
    public bool PreviewEnabled { get; set; }

    /// <summary>미리보기 프레임 간격. 기본 1초에 한 장.</summary>
    public TimeSpan PreviewInterval { get; set; } = TimeSpan.FromSeconds(1);

    public event Action<PreviewFrame>? PreviewFrameReady;
    public event Action<RecorderStopped>? Stopped;

    /// <summary>초기화 단계별 진행 상황. 문제 추적용이며 녹화 스레드에서 올라온다.</summary>
    public event Action<string>? Diagnostic;

    /// <summary>
    /// 그래프를 구성하고 파일을 열어 둔 뒤 <paramref name="startBarrier"/> 를 기다린다.
    /// 두 채널을 같은 순간에 출발시키기 위한 구조다.
    /// </summary>
    public void Start(ManualResetEventSlim startBarrier)
    {
        if (_thread is not null) throw new InvalidOperationException("이미 시작된 recorder 입니다.");

        _thread = new Thread(() => Run(startBarrier))
        {
            Name = $"rec:{Path.GetFileName(_outputPath)}",
            IsBackground = true,
        };
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
    }

    /// <summary>초기화가 끝나기를 기다린다. 실패했으면 그 예외를 다시 던진다.</summary>
    public void WaitUntilReady(TimeSpan timeout)
    {
        if (!_readyEvent.Wait(timeout))
            throw new TimeoutException($"'{_device.DisplayName}' 초기화가 {timeout.TotalSeconds:0}초 안에 끝나지 않았습니다.");
        if (_startupError is not null)
            throw new InvalidOperationException($"'{_device.DisplayName}' 준비 실패: {_startupError.Message}", _startupError);
    }

    public void RequestStop() => _stopEvent.Set();

    public void WaitForExit(TimeSpan timeout) => _thread?.Join(timeout);

    public void Dispose()
    {
        RequestStop();
        WaitForExit(TimeSpan.FromSeconds(15));
        _readyEvent.Dispose();
        _stopEvent.Dispose();
    }

    // ------------------------------------------------------------------ 녹화 스레드

    private void Run(ManualResetEventSlim startBarrier)
    {
        IGraphBuilder? graph = null;
        ICaptureGraphBuilder2? builder = null;
        IBaseFilter? capture = null;
        IBaseFilter? grabberFilter = null;
        IBaseFilter? nullRenderer = null;
        ISampleGrabber? grabber = null;
        IMediaControl? control = null;
        SampleGrabberCallback? callback = null;
        Exception? error = null;
        bool running = false;

        try
        {
            MediaFoundationRuntime.EnsureStarted();

            graph = DsApi.Create<IGraphBuilder>(ref DsGuids.CLSID_FilterGraph, "FilterGraph");
            builder = DsApi.Create<ICaptureGraphBuilder2>(ref DsGuids.CLSID_CaptureGraphBuilder2, "CaptureGraphBuilder2");
            DsApi.Check(builder.SetFiltergraph(graph), "SetFiltergraph");

            capture = MfCapture.Step("캡처 필터 생성", () => DirectShowDevices.CreateFilter(_device.SymbolicLink));
            DsApi.Check(graph.AddFilter(capture, "Capture"), "캡처 필터 추가");
            Report("캡처 필터 준비 완료");

            MfCapture.Step($"입력 포맷 적용({_format})", () =>
            {
                IPin pin = DirectShowDevices.FindOutputPin(capture!);
                try { DirectShowDevices.ApplyFormat(pin, _format); }
                finally { Marshal.ReleaseComObject(pin); }
            });
            Report($"입력 포맷 적용: {_format}");

            // --- Sample Grabber ---
            grabberFilter = DsApi.Create<IBaseFilter>(ref DsGuids.CLSID_SampleGrabber, "SampleGrabber");
            grabber = (ISampleGrabber)grabberFilter;
            var desired = new AmMediaType
            {
                MajorType = DsGuids.MEDIATYPE_Video,
                Subtype = SubtypeGuid(_format.Subtype),
                FormatType = Guid.Empty, // 와일드카드
            };
            DsApi.Check(grabber.SetMediaType(ref desired), "그래버 미디어 타입 지정");
            DsApi.Check(grabber.SetBufferSamples(false), "SetBufferSamples");
            DsApi.Check(grabber.SetOneShot(false), "SetOneShot");
            DsApi.Check(graph.AddFilter(grabberFilter, "Grabber"), "그래버 추가");

            nullRenderer = DsApi.Create<IBaseFilter>(ref DsGuids.CLSID_NullRenderer, "NullRenderer");
            DsApi.Check(graph.AddFilter(nullRenderer, "NullRenderer"), "널 렌더러 추가");

            MfCapture.Step("그래프 연결", () => DsApi.Check(
                builder!.RenderStream(ref DsGuids.PIN_CATEGORY_CAPTURE, ref DsGuids.MEDIATYPE_Video,
                                      capture!, grabberFilter, nullRenderer),
                "RenderStream"));
            Report("그래프 연결 완료");

            // 기준 클럭을 뗀다. 붙어 있으면 Null Renderer 가 각 샘플의 표시 시각까지 기다리고,
            // 그 대기가 업스트림 전달 스레드를 막아 프레임이 초당 한 장 수준으로 떨어진다.
            DsApi.Check(((IMediaFilter)graph).SetSyncSource(IntPtr.Zero), "기준 클럭 해제");
            Report("기준 클럭 해제 (소스 속도대로 수신)");

            _layout = MfCapture.Step("연결된 포맷 확인", () => ReadConnectedLayout(grabber!));
            Format = _layout.Format;
            Report($"연결된 포맷 {_layout.Format}, stride {_layout.Stride}");

            // --- MF 인코더 / MP4 먹서 ---
            (IMFSinkWriter writer, int streamIndex) = MfCapture.Step("MP4 싱크 라이터 생성",
                () => MfCapture.CreateSinkWriter(_outputPath, _layout!));
            lock (_writerGate)
            {
                _writer = writer;
                _writerStreamIndex = streamIndex;
            }
            MfApi.Check(writer.BeginWriting(), "BeginWriting");
            Report("기록 준비 완료");

            // 콜백은 여기서 붙인다. 아직 그래프가 Run 상태가 아니라 프레임은 오지 않는다.
            callback = new SampleGrabberCallback(OnFrame);
            DsApi.Check(grabber.SetCallback(callback, 0 /* SampleCB */), "콜백 등록");

            control = (IMediaControl)graph;
        }
        catch (Exception ex)
        {
            _startupError = ex;
            error = ex;
        }
        finally
        {
            _readyEvent.Set();
        }

        if (error is null && control is not null)
        {
            startBarrier.Wait();
            try
            {
                _previewClock.Restart();
                DsApi.Check(control.Run(), "그래프 Run");
                running = true;
                Report("녹화 시작");

                // 중지 요청이 올 때까지 대기한다. 프레임은 콜백 스레드가 처리한다.
                _stopEvent.Wait();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        }

        // ---- 정리: 프레임 유입을 먼저 끊고, 그다음 파일을 닫는다 ----
        try { if (running && control is not null) DsApi.Check(control.Stop(), "그래프 Stop"); }
        catch (Exception ex) { error ??= ex; }

        try { grabber?.SetCallback(null, 0); }
        catch { /* 무시 */ }

        try { CloseWriter(); }
        catch (Exception ex) { error ??= ex; }

        // COM 해제는 만든 역순으로.
        ReleaseIfAny(nullRenderer);
        ReleaseIfAny(grabberFilter); // grabber 는 같은 객체의 다른 인터페이스다
        ReleaseIfAny(capture);
        ReleaseIfAny(builder);
        ReleaseIfAny(graph);
        callback?.Detach();

        var result = new RecorderStopped(_outputPath, FramesWritten, FramesDropped, error);
        Result = result;
        Stopped?.Invoke(result);
    }

    private static void ReleaseIfAny(object? comObject)
    {
        if (comObject is null) return;
        try { Marshal.ReleaseComObject(comObject); }
        catch { /* 무시 */ }
    }

    /// <summary>moov 를 써서 재생 가능한 mp4 로 닫는다. 두 번 불려도 안전하다.</summary>
    private void CloseWriter()
    {
        IMFSinkWriter? writer;
        lock (_writerGate)
        {
            if (_writerClosed) return;
            _writerClosed = true;
            writer = _writer;
            _writer = null;
        }

        if (writer is null) return;
        try { MfApi.Check(writer.FinalizeWriting(), "FinalizeWriting"); }
        finally { Marshal.ReleaseComObject(writer); }
    }

    private void Report(string message) => Diagnostic?.Invoke($"[{_device.DisplayName}] {message}");

    // ------------------------------------------------------------------ 프레임 콜백

    /// <summary>
    /// DirectShow 스트리밍 스레드에서 프레임마다 불린다. 여기서 블로킹하면 프레임이 유실되므로
    /// 버퍼 복사 → WriteSample 만 하고 즉시 빠져나온다.
    /// </summary>
    private unsafe void OnFrame(double sampleTimeSeconds, IMediaSample sample)
    {
        OutputLayout? layout = _layout;
        if (layout is null) return;

        int length = sample.GetActualDataLength();
        if (length <= 0) return;
        if (sample.GetPointer(out IntPtr data) < 0 || data == IntPtr.Zero) return;

        long frameDuration = (long)Math.Round(10_000_000.0 / Math.Max(1.0, layout.Format.FrameRate));

        // 타임스탬프. 필터가 시각을 주지 않으면 프레임 번호로 만든다.
        long timestamp;
        if (sample.GetTime(out long start, out _) >= 0)
        {
            if (_timeOffset < 0) _timeOffset = start;
            timestamp = start - _timeOffset;
        }
        else
        {
            timestamp = _frameIndex * frameDuration;
        }
        _frameIndex++;

        lock (_writerGate)
        {
            if (_writerClosed || _writer is null) return;

            try
            {
                MfApi.MFCreateMemoryBuffer(length, out IMFMediaBuffer buffer);
                try
                {
                    MfApi.Check(buffer.Lock(out IntPtr dst, out _, out _), "MF 버퍼 Lock");
                    try
                    {
                        Buffer.MemoryCopy((void*)data, (void*)dst, length, length);
                    }
                    finally { buffer.Unlock(); }
                    MfApi.Check(buffer.SetCurrentLength(length), "MF 버퍼 길이 설정");

                    MfApi.MFCreateSample(out IMFSample mfSample);
                    try
                    {
                        mfSample.AddBuffer(buffer);
                        mfSample.SetSampleTime(timestamp);
                        mfSample.SetSampleDuration(frameDuration);

                        if (_writer.WriteSample(_writerStreamIndex, mfSample) < 0)
                            Interlocked.Increment(ref _framesDropped);
                        else
                            Interlocked.Increment(ref _framesWritten);
                    }
                    finally { Marshal.ReleaseComObject(mfSample); }
                }
                finally { Marshal.ReleaseComObject(buffer); }
            }
            catch
            {
                // 한 프레임 실패로 녹화를 끊지 않는다. 누락으로 집계만 한다.
                Interlocked.Increment(ref _framesDropped);
            }
        }

        if (PreviewEnabled && _previewClock.Elapsed >= _nextPreviewAt)
        {
            _nextPreviewAt = _previewClock.Elapsed + PreviewInterval;
            EmitPreview(layout, data, length);
        }
    }

    private void EmitPreview(OutputLayout layout, IntPtr data, int length)
    {
        Action<PreviewFrame>? handler = PreviewFrameReady;
        if (handler is null) return;
        try
        {
            PreviewFrame? frame = PreviewConverter.Convert(layout, data, length);
            if (frame is not null) handler(frame);
        }
        catch
        {
            // 미리보기는 부가 기능이므로 실패해도 녹화를 멈추지 않는다.
        }
    }

    // ------------------------------------------------------------------ 포맷 해석

    private static Guid SubtypeGuid(string name) => name switch
    {
        "NV12" => DsGuids.MEDIASUBTYPE_NV12,
        "YUY2" => DsGuids.MEDIASUBTYPE_YUY2,
        "UYVY" => DsGuids.MEDIASUBTYPE_UYVY,
        "RGB24" => DsGuids.MEDIASUBTYPE_RGB24,
        "RGB32" => DsGuids.MEDIASUBTYPE_RGB32,
        "MJPG" => DsGuids.MEDIASUBTYPE_MJPG,
        _ => Guid.Empty, // 와일드카드 — 그래버가 연결되는 대로 따른다
    };

    /// <summary>그래버에 실제로 연결된 미디어 타입에서 해상도·프레임레이트·stride 를 읽는다.</summary>
    private static OutputLayout ReadConnectedLayout(ISampleGrabber grabber)
    {
        DsApi.Check(grabber.GetConnectedMediaType(out AmMediaType mt), "연결된 미디어 타입 조회");
        try
        {
            if (!DsApi.TryReadVideoFormat(mt, out int width, out int height, out double fps))
                throw new InvalidOperationException("연결된 미디어 타입에서 해상도를 읽을 수 없습니다.");

            string subtypeName = DsGuids.DescribeSubtype(mt.Subtype);
            int stride = ComputeStride(mt, width, subtypeName);

            return new OutputLayout(
                new VideoFormatInfo(width, height, fps, subtypeName),
                MfSubtypeFor(subtypeName, mt.Subtype),
                stride);
        }
        finally
        {
            // GetConnectedMediaType 은 포맷 블록을 CoTaskMemAlloc 으로 할당해 준다.
            if (mt.Format != IntPtr.Zero) Marshal.FreeCoTaskMem(mt.Format);
            if (mt.Unk != IntPtr.Zero) Marshal.Release(mt.Unk);
        }
    }

    private static int ComputeStride(AmMediaType mt, int width, string subtypeName)
    {
        // DirectShow 는 biWidth 에 정렬된 폭(=stride 기준 픽셀 수)을 담는다.
        int strideWidth = width;
        if (mt.Format != IntPtr.Zero && mt.FormatSize >= Marshal.SizeOf<VideoInfoHeader>())
        {
            var vih = Marshal.PtrToStructure<VideoInfoHeader>(mt.Format);
            if (vih.BmiHeader.Width > 0) strideWidth = vih.BmiHeader.Width;
        }

        return subtypeName switch
        {
            "NV12" => strideWidth,
            "YUY2" or "UYVY" => strideWidth * 2,
            "RGB24" => strideWidth * 3,
            _ => strideWidth * 4,
        };
    }

    /// <summary>DirectShow 서브타입을 Media Foundation 인코더 입력 서브타입으로 옮긴다.</summary>
    private static Guid MfSubtypeFor(string subtypeName, Guid dsSubtype) => subtypeName switch
    {
        // YUV 계열은 FOURCC 기반이라 두 API 에서 GUID 가 같다.
        "NV12" or "YUY2" or "UYVY" or "MJPG" => dsSubtype,
        // RGB 계열은 GUID 체계가 달라 MF 쪽 값으로 바꿔야 한다.
        "RGB24" => new Guid("00000014-0000-0010-8000-00aa00389b71"), // MFVideoFormat_RGB24
        "RGB32" => new Guid("00000016-0000-0010-8000-00aa00389b71"), // MFVideoFormat_RGB32
        _ => dsSubtype,
    };

    /// <summary>
    /// 관리 객체를 COM 콜백으로 넘기기 위한 얇은 래퍼. 그래버가 프레임마다 <c>SampleCB</c> 를 부른다.
    /// </summary>
    private sealed class SampleGrabberCallback : ISampleGrabberCB
    {
        private Action<double, IMediaSample>? _onSample;

        public SampleGrabberCallback(Action<double, IMediaSample> onSample) => _onSample = onSample;

        /// <summary>그래프 해제 후 콜백이 남아 들어오는 것을 막는다.</summary>
        public void Detach() => _onSample = null;

        public int SampleCB(double sampleTime, IMediaSample sample)
        {
            try { _onSample?.Invoke(sampleTime, sample); }
            catch { /* 콜백에서 예외를 COM 경계 밖으로 던지지 않는다 */ }
            finally
            {
                // 필수: 마셜러가 RCW 를 만들 때 AddRef 한 참조를 여기서 놓아 준다.
                // 놓지 않으면 샘플이 할로케이터로 돌아가지 않아, 버퍼 개수(보통 4장)만큼
                // 받은 뒤 소스가 굶어서 스트림이 멈춘다.
                try { Marshal.ReleaseComObject(sample); }
                catch { /* 무시 */ }
            }
            return 0;
        }

        public int BufferCB(double sampleTime, IntPtr buffer, int bufferLength) => 0;
    }
}
