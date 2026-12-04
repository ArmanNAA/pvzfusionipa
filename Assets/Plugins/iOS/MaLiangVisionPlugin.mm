#import <CoreGraphics/CoreGraphics.h>
#import <Foundation/Foundation.h>
#import <Vision/Vision.h>

#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <vector>

namespace {
constexpr int kFeatureDimension = 2048;
constexpr int kInputLimit = 2048;
constexpr int kCanvas = 224;
constexpr int kContent = 184;
template <typename T> T Clamp(T value, T lower, T upper) {
    return std::max(lower, std::min(value, upper));
}

struct SketchSource {
    const uint8_t *rgba;
    int width;
    int height;
    bool topDown;
    bool transparent = false;
    bool removePaper = false;
    int paper[3] = {255, 255, 255};

    SketchSource(const uint8_t *pixels, int imageWidth, int imageHeight, bool rowsTopDown)
        : rgba(pixels), width(imageWidth), height(imageHeight), topDown(rowsTopDown) {}

    const uint8_t *Pixel(int x, int y) const {
        int row = topDown ? y : height - 1 - y;
        return rgba + (size_t(row) * width + x) * 4;
    }

    int Contrast(const uint8_t *pixel) const {
        return std::max({std::abs(int(pixel[0]) - paper[0]),
                         std::abs(int(pixel[1]) - paper[1]),
                         std::abs(int(pixel[2]) - paper[2])});
    }

    bool DetectBackground() {
        int paperMin[3] = {255, 255, 255};
        int paperMax[3] = {0, 0, 0};
        int paperSum[3] = {0, 0, 0};
        int sampleCount = 0;
        int clearCount = 0;
        int sampleWidth = Clamp(width / 24, 1, 12);
        int sampleHeight = Clamp(height / 24, 1, 12);
        for (int corner = 0; corner < 4; ++corner) {
            for (int dy = 0; dy < sampleHeight; ++dy) {
                for (int dx = 0; dx < sampleWidth; ++dx) {
                    const auto *pixel = Pixel((corner & 1) ? width - 1 - dx : dx,
                                              (corner & 2) ? height - 1 - dy : dy);
                    ++sampleCount;
                    if (pixel[3] < 32) ++clearCount;
                    for (int channel = 0; channel < 3; ++channel) {
                        paperMin[channel] = std::min(paperMin[channel], int(pixel[channel]));
                        paperMax[channel] = std::max(paperMax[channel], int(pixel[channel]));
                        paperSum[channel] += pixel[channel];
                    }
                }
            }
        }

        transparent = clearCount * 4 >= sampleCount;
        removePaper = !transparent;
        for (int channel = 0; channel < 3; ++channel) {
            paper[channel] = paperSum[channel] / sampleCount;
            removePaper &= paperMax[channel] - paperMin[channel] <= 36;
        }
        return transparent || removePaper;
    }

    bool IsInk(const uint8_t *pixel) const {
        return pixel[3] >= 20 && (!removePaper || Contrast(pixel) >= 24);
    }

    float WhiteComposite(const uint8_t *pixel, int channel) const {
        if (removePaper && Contrast(pixel) < 24) return 255.f;
        float opacity = pixel[3] / 255.f;
        return pixel[channel] * opacity + 255.f * (1.f - opacity);
    }
};

bool RenderSketch(SketchSource source, std::vector<uint8_t> &color, std::vector<uint8_t> *coverage) {
    source.DetectBackground();
    int left = source.width;
    int right = -1;
    int top = source.height;
    int bottom = -1;
    int inkCount = 0;
    for (int y = 0; y < source.height; ++y) {
        for (int x = 0; x < source.width; ++x) {
            if (!source.IsInk(source.Pixel(x, y))) continue;
            left = std::min(left, x);
            top = std::min(top, y);
            right = std::max(right, x);
            bottom = std::max(bottom, y);
            ++inkCount;
        }
    }
    int cropWidth = right - left + 1;
    int cropHeight = bottom - top + 1;
    if (inkCount < 8 || cropWidth < 3 || cropHeight < 3) return false;

    color.assign(kCanvas * kCanvas * 4, 255);
    if (coverage != nullptr) coverage->assign(kCanvas * kCanvas, 0);
    float scale = kContent / float(std::max(cropWidth, cropHeight));
    int drawWidth = std::max(1, int(std::lround(cropWidth * scale)));
    int drawHeight = std::max(1, int(std::lround(cropHeight * scale)));
    int offsetX = (kCanvas - drawWidth) / 2;
    int offsetY = (kCanvas - drawHeight) / 2;
    for (int y = 0; y < drawHeight; ++y) {
        float sy = Clamp(top + (y + 0.5f) * cropHeight / drawHeight - 0.5f,
                              float(top), float(bottom));
        int y0 = int(sy);
        int y1 = std::min(y0 + 1, bottom);
        float fy = sy - y0;
        for (int x = 0; x < drawWidth; ++x) {
            float sx = Clamp(left + (x + 0.5f) * cropWidth / drawWidth - 0.5f,
                                  float(left), float(right));
            int x0 = int(sx);
            int x1 = std::min(x0 + 1, right);
            float fx = sx - x0;
            const uint8_t *neighbors[] = {source.Pixel(x0, y0), source.Pixel(x1, y0),
                                          source.Pixel(x0, y1), source.Pixel(x1, y1)};
            const float weights[] = {(1.f - fx) * (1.f - fy), fx * (1.f - fy),
                                     (1.f - fx) * fy, fx * fy};
            int destination = (y + offsetY) * kCanvas + x + offsetX;
            for (int channel = 0; channel < 3; ++channel) {
                float value = 0;
                for (int i = 0; i < 4; ++i)
                    value += weights[i] * source.WhiteComposite(neighbors[i], channel);
                color[destination * 4 + channel] = static_cast<uint8_t>(std::lround(value));
            }
            if (coverage != nullptr) {
                float value = 0;
                for (int i = 0; i < 4; ++i) {
                    if (source.IsInk(neighbors[i])) value += 255.f * weights[i];
                }
                (*coverage)[destination] = static_cast<uint8_t>(std::lround(value));
            }
        }
    }
    return true;
}

int Sobel(const std::vector<uint8_t> &image, int i) {
    int x = image[i - kCanvas + 1] + 2 * image[i + 1] + image[i + kCanvas + 1]
          - image[i - kCanvas - 1] - 2 * image[i - 1] - image[i + kCanvas - 1];
    int y = image[i + kCanvas - 1] + 2 * image[i + kCanvas] + image[i + kCanvas + 1]
          - image[i - kCanvas - 1] - 2 * image[i - kCanvas] - image[i - kCanvas + 1];
    return std::abs(x) + std::abs(y);
}

std::vector<uint8_t> RenderEdges(const std::vector<uint8_t> &color, const std::vector<uint8_t> &coverage) {
    std::vector<uint8_t> luma(kCanvas * kCanvas);
    for (int i = 0; i < kCanvas * kCanvas; ++i)
        luma[i] = (54 * color[4 * i] + 183 * color[4 * i + 1] + 19 * color[4 * i + 2]) >> 8;

    std::vector<uint8_t> edge(color.size(), 255);
    for (int y = 1; y < kCanvas - 1; ++y) {
        for (int x = 1; x < kCanvas - 1; ++x) {
            int i = y * kCanvas + x;
            int magnitude = std::max(Sobel(luma, i), Sobel(coverage, i) / 2);
            int value = 255 - Clamp((magnitude - 62) * 255 / 306, 0, 255);
            edge[4 * i] = edge[4 * i + 1] = edge[4 * i + 2] = value;
        }
    }
    return edge;
}

int NormalizeObservation(VNFeaturePrintObservation *print, float *output, int capacity) {
    NSUInteger count = print.elementCount;
    if (print == nil || count != kFeatureDimension || count > NSUInteger(capacity)) return 0;

    size_t stride = 0;
    if (print.elementType == VNElementTypeFloat) stride = sizeof(float);
    else if (print.elementType == VNElementTypeDouble) stride = sizeof(double);
    NSData *data = print.data;
    if (stride == 0 || data.length != count * stride) return 0;

    double squareSum = 0;
    const auto *bytes = static_cast<const uint8_t *>(data.bytes);
    for (NSUInteger i = 0; i < count; ++i) {
        if (stride == sizeof(float)) {
            std::memcpy(output + i, bytes + i * stride, stride);
        } else {
            double value;
            std::memcpy(&value, bytes + i * stride, stride);
            output[i] = float(value);
        }
        if (!std::isfinite(output[i])) return 0;
        squareSum += double(output[i]) * output[i];
    }
    if (squareSum <= 0 || !std::isfinite(squareSum)) return 0;
    const float inverseLength = float(1.0 / std::sqrt(squareSum));
    for (NSUInteger i = 0; i < count; ++i) output[i] *= inverseLength;
    return int(count);
}

int FeaturePrint(const std::vector<uint8_t> &pixels, float *output, int capacity) {
    if (@available(iOS 13.0, macOS 10.15, *)) {
        static const bool supported = [[VNGenerateImageFeaturePrintRequest supportedRevisions]
                                        containsIndex:VNGenerateImageFeaturePrintRequestRevision1];
        if (!supported) return 0;

        CGDataProviderRef provider = CGDataProviderCreateWithData(nullptr, pixels.data(), pixels.size(), nullptr);
        if (provider == nullptr) return 0;
        CGColorSpaceRef space = CGColorSpaceCreateWithName(kCGColorSpaceSRGB);
        CGImageRef image = space == nullptr ? nullptr : CGImageCreate(kCanvas, kCanvas, 8, 32, kCanvas * 4, space,
            CGBitmapInfo(kCGImageAlphaNoneSkipLast | kCGBitmapByteOrder32Big), provider, nullptr, false,
            kCGRenderingIntentDefault);
        CGDataProviderRelease(provider);
        if (space != nullptr) CGColorSpaceRelease(space);
        if (image == nullptr) return 0;

        auto *request = [[VNGenerateImageFeaturePrintRequest alloc] init];
        request.revision = VNGenerateImageFeaturePrintRequestRevision1;
        request.imageCropAndScaleOption = VNImageCropAndScaleOptionScaleFill;
        auto *handler = [[VNImageRequestHandler alloc] initWithCGImage:image options:@{}];
        int count = [handler performRequests:@[request] error:nil]
            ? NormalizeObservation(request.results.firstObject, output, capacity) : 0;
#if !__has_feature(objc_arc)
        [handler release];
        [request release];
#endif
        CGImageRelease(image);
        return count;
    }
    return 0;
}

bool ValidInput(const uint8_t *rgba, int width, int height, const float *out, int capacity) {
    return rgba != nullptr && out != nullptr && capacity >= kFeatureDimension
        && width >= 3 && height >= 3 && width <= kInputLimit && height <= kInputLimit;
}
} // namespace

extern "C" __attribute__((visibility("default")))
int MaLiangVision_ExtractFeaturePrint(const unsigned char *rgba, int width, int height, int topDown,
                                     float *output, int capacity) {
    @autoreleasepool {
        if (!ValidInput(rgba, width, height, output, capacity)) return 0;
        std::vector<uint8_t> color;
        if (!RenderSketch({rgba, width, height, topDown != 0}, color, nullptr)) return 0;
        return FeaturePrint(color, output, capacity);
    }
}

extern "C" __attribute__((visibility("default")))
int MaLiangVision_ExtractFeaturePrintPair(const unsigned char *rgba, int width, int height, int topDown,
                                         float *outColor, float *outEdge, int capacity) {
    @autoreleasepool {
        if (!ValidInput(rgba, width, height, outColor, capacity) || outEdge == nullptr) return 0;
        std::vector<uint8_t> color;
        std::vector<uint8_t> coverage;
        if (!RenderSketch({rgba, width, height, topDown != 0}, color, &coverage)) return 0;
        int count = FeaturePrint(color, outColor, capacity);
        if (count == 0) return 0;
        auto edges = RenderEdges(color, coverage);
        return FeaturePrint(edges, outEdge, capacity) == count ? count : 0;
    }
}
