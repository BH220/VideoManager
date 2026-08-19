namespace VideoManager.Core;

/// <summary>
/// 캡처 버퍼 한 장을 미리보기용 축소 BGRA 데이터로 바꾼다.
/// 1초에 한 번만 호출되는 경로라 최근접 이웃 샘플링으로 충분하다.
/// </summary>
internal static class PreviewConverter
{
    private const int MaxWidth = 480;
    private const int MaxHeight = 270;

    // OutputLayout.Subtype 은 Media Foundation 서브타입으로 정규화되어 들어온다.
    private static readonly Guid Nv12 = new("3231564E-0000-0010-8000-00aa00389b71");
    private static readonly Guid Yuy2 = new("32595559-0000-0010-8000-00aa00389b71");
    private static readonly Guid Uyvy = new("59565955-0000-0010-8000-00aa00389b71");
    private static readonly Guid Rgb24 = new("00000014-0000-0010-8000-00aa00389b71");
    private static readonly Guid Rgb32 = new("00000016-0000-0010-8000-00aa00389b71");

    public static unsafe PreviewFrame? Convert(OutputLayout layout, IntPtr data, int length)
    {
        int w = layout.Format.Width;
        int h = layout.Format.Height;
        if (w <= 0 || h <= 0 || data == IntPtr.Zero) return null;

        int absStride = Math.Abs(layout.Stride);
        if (absStride < 1) return null;

        int step = Math.Max(1, Math.Max(CeilDiv(w, MaxWidth), CeilDiv(h, MaxHeight)));
        int outW = Math.Max(1, w / step);
        int outH = Math.Max(1, h / step);

        var dst = new byte[outW * outH * 4];
        byte* src = (byte*)data;
        Guid subtype = layout.Subtype;

        if (subtype == Nv12)
        {
            if (length < absStride * h * 3 / 2) return null;
            ConvertNv12(src, absStride, h, dst, outW, outH, step);
        }
        else if (subtype == Yuy2 || subtype == Uyvy)
        {
            if (length < absStride * h) return null;
            ConvertPackedYuv(src, absStride, dst, outW, outH, step, uyvy: subtype == Uyvy);
        }
        else if (subtype == Rgb24 || subtype == Rgb32)
        {
            if (length < absStride * h) return null;
            int bytesPerPixel = subtype == Rgb24 ? 3 : 4;
            // DirectShow RGB 는 기본이 bottom-up 이다. stride 가 음수면 명시적으로 그렇다는 뜻.
            byte* row0 = layout.Stride < 0 ? src + (long)absStride * (h - 1) : src;
            int rowStep = layout.Stride < 0 ? layout.Stride : absStride;
            ConvertRgb(row0, rowStep, bytesPerPixel, dst, outW, outH, step);
        }
        else
        {
            // P010(10비트) 이나 MJPG(압축) 등은 미리보기를 지원하지 않는다.
            return null;
        }

        return new PreviewFrame(dst, outW, outH);
    }

    private static int CeilDiv(int a, int b) => (a + b - 1) / b;

    private static unsafe void ConvertNv12(byte* src, int stride, int height,
                                           byte[] dst, int outW, int outH, int step)
    {
        byte* uvPlane = src + (long)stride * height;

        fixed (byte* d = dst)
        {
            for (int y = 0; y < outH; y++)
            {
                int sy = y * step;
                byte* yRow = src + (long)stride * sy;
                byte* uvRow = uvPlane + (long)stride * (sy >> 1);
                byte* dRow = d + (long)y * outW * 4;

                for (int x = 0; x < outW; x++)
                {
                    int sx = x * step;
                    int uvIndex = sx & ~1;
                    WriteBgra(dRow + x * 4, yRow[sx], uvRow[uvIndex], uvRow[uvIndex + 1]);
                }
            }
        }
    }

    /// <summary>YUY2 는 Y0 U Y1 V, UYVY 는 U Y0 V Y1 순서다.</summary>
    private static unsafe void ConvertPackedYuv(byte* src, int stride,
                                                byte[] dst, int outW, int outH, int step, bool uyvy)
    {
        int yOffset0 = uyvy ? 1 : 0;
        int uOffset = uyvy ? 0 : 1;
        int yOffset1 = uyvy ? 3 : 2;
        int vOffset = uyvy ? 2 : 3;

        fixed (byte* d = dst)
        {
            for (int y = 0; y < outH; y++)
            {
                byte* sRow = src + (long)stride * (y * step);
                byte* dRow = d + (long)y * outW * 4;

                for (int x = 0; x < outW; x++)
                {
                    int sx = x * step;
                    // 픽셀 두 개가 4바이트를 공유한다.
                    byte* pair = sRow + (sx >> 1) * 4;
                    byte luma = (sx & 1) == 0 ? pair[yOffset0] : pair[yOffset1];
                    WriteBgra(dRow + x * 4, luma, pair[uOffset], pair[vOffset]);
                }
            }
        }
    }

    private static unsafe void ConvertRgb(byte* row0, int rowStep, int bytesPerPixel,
                                          byte[] dst, int outW, int outH, int step)
    {
        fixed (byte* d = dst)
        {
            for (int y = 0; y < outH; y++)
            {
                byte* sRow = row0 + (long)rowStep * (y * step);
                byte* dRow = d + (long)y * outW * 4;

                for (int x = 0; x < outW; x++)
                {
                    byte* s = sRow + (long)x * step * bytesPerPixel;
                    dRow[x * 4 + 0] = s[0];
                    dRow[x * 4 + 1] = s[1];
                    dRow[x * 4 + 2] = s[2];
                    dRow[x * 4 + 3] = 255;
                }
            }
        }
    }

    /// <summary>BT.601 정수 근사 YUV → BGRA.</summary>
    private static unsafe void WriteBgra(byte* p, int y, int u, int v)
    {
        int c = y - 16;
        int d = u - 128;
        int e = v - 128;

        p[0] = Clamp8((298 * c + 516 * d + 128) >> 8);            // B
        p[1] = Clamp8((298 * c - 100 * d - 208 * e + 128) >> 8);  // G
        p[2] = Clamp8((298 * c + 409 * e + 128) >> 8);            // R
        p[3] = 255;
    }

    private static byte Clamp8(int v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
}
