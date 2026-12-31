using System.Drawing;

namespace FixScreenshotHDR.Imaging;

/// <summary>
/// Records which canvas pixels are brighter than their monitor's SDR white level. Windows places SDR content
/// at or below that level (the "SDR content brightness" slider), so only HDR content can exceed it.
/// </summary>
public sealed class HdrContentMask
{
    // Absorbs FP16 / 10-bit PQ rounding of pure SDR white.
    private const float SdrWhiteTolerance = 1.02f;

    private readonly byte[] _flags;
    private readonly int _width;
    private readonly int _height;

    public HdrContentMask(int width, int height)
    {
        _width = width;
        _height = height;
        _flags = new byte[checked(width * height)];
    }

    /// <summary>
    /// Flags the pixels of one monitor. Takes the same source layout as <see cref="HdrToneMapper.ConvertToBgra32"/>.
    /// </summary>
    public unsafe void Mark(
        IntPtr srcPtr,
        int srcPitch,
        int texWidth,
        int texHeight,
        uint dxgiFormat,
        int colorSpace,
        int dxgiRotation,
        float whiteScale,
        int dstOffsetX,
        int dstOffsetY,
        int logicalWidth,
        int logicalHeight)
    {
        bool isFp16 = dxgiFormat == 10;
        bool isPq10 = dxgiFormat == 24 && colorSpace == 12;
        if (!isFp16 && !isPq10)
        {
            return; // 8-bit and SDR 10-bit frames cannot carry values above SDR white.
        }

        int rotation = HdrToneMapper.ResolveEffectiveRotation(dxgiRotation, texWidth, texHeight, logicalWidth, logicalHeight);
        float threshold = Math.Clamp(whiteScale, 0.25f, 20.0f) * SdrWhiteTolerance;
        ushort thresholdBits = BitConverter.HalfToUInt16Bits((Half)threshold);
        float thresholdNits = threshold * 80.0f;
        float[]? pqNits = isPq10 ? HdrToneMapper.BuildPq10ToNitsLut() : null;
        byte* srcBase = (byte*)srcPtr;

        Parallel.For(0, texHeight, sy =>
        {
            byte* row = srcBase + (long)sy * srcPitch;
            for (int sx = 0; sx < texWidth; sx++)
            {
                bool above;
                if (isFp16)
                {
                    ushort* px = (ushort*)row + sx * 4;
                    above = IsAbove(px[0], thresholdBits) || IsAbove(px[1], thresholdBits) || IsAbove(px[2], thresholdBits);
                }
                else
                {
                    uint packed = ((uint*)row)[sx];
                    HdrToneMapper.Rec2020ToRec709(
                        pqNits![packed & 0x3FFu],
                        pqNits[(packed >> 10) & 0x3FFu],
                        pqNits[(packed >> 20) & 0x3FFu],
                        out float r, out float g, out float b);
                    above = r > thresholdNits || g > thresholdNits || b > thresholdNits;
                }

                HdrToneMapper.MapRotatedCoord(sx, sy, texWidth, texHeight, rotation, out int dx, out int dy);
                _flags[(dstOffsetY + dy) * _width + dstOffsetX + dx] = above ? (byte)1 : (byte)0;
            }
        });
    }

    public bool ContainsHdr(Rectangle region)
    {
        region.Intersect(new Rectangle(0, 0, _width, _height));
        for (int y = region.Top; y < region.Bottom; y++)
        {
            if (_flags.AsSpan(y * _width + region.Left, region.Width).Contains((byte)1))
            {
                return true;
            }
        }

        return false;
    }

    // Positive half-floats sort by their bit pattern. 0x7C00 is +infinity; NaN and negative values lie above it.
    private static bool IsAbove(ushort halfBits, ushort thresholdBits) => halfBits > thresholdBits && halfBits <= 0x7C00;
}
