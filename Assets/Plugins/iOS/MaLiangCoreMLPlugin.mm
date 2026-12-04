#import <Foundation/Foundation.h>
#import <CoreML/CoreML.h>
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <mutex>

namespace {
std::mutex g_mutex;
MLModel* g_model = nil;
NSString* g_loadedPath = nil;

void WriteErr(char* errBuf, int errBufLen, const char* msg) {
    if (!errBuf || errBufLen <= 0 || !msg) return;
    snprintf(errBuf, (size_t)errBufLen, "%s", msg);
}

void WriteNSError(char* errBuf, int errBufLen, NSError* error, const char* fallback) {
    if (error && error.localizedDescription) {
        WriteErr(errBuf, errBufLen, error.localizedDescription.UTF8String);
    } else {
        WriteErr(errBuf, errBufLen, fallback);
    }
}
}  // namespace

extern "C" {

__attribute__((visibility("default"))) int MaLiangCoreML_Load(const char* modelDirUtf8, char* errBuf, int errBufLen) {
    if (!modelDirUtf8 || !modelDirUtf8[0]) {
        WriteErr(errBuf, errBufLen, "modelDirUtf8 is empty");
        return 0;
    }

    @autoreleasepool {
        std::lock_guard<std::mutex> lock(g_mutex);
        NSString* path = [NSString stringWithUTF8String:modelDirUtf8];
        if (!path) {
            WriteErr(errBuf, errBufLen, "Invalid UTF-8 model path");
            return 0;
        }

        if (g_model != nil && g_loadedPath != nil && [g_loadedPath isEqualToString:path]) {
            return 1;
        }

        BOOL isDir = NO;
        if (![[NSFileManager defaultManager] fileExistsAtPath:path isDirectory:&isDir] || !isDir) {
            WriteErr(errBuf, errBufLen, "CoreML compiled model directory not found");
            return 0;
        }

        NSURL* url = [NSURL fileURLWithPath:path isDirectory:YES];
        MLModelConfiguration* cfg = [[MLModelConfiguration alloc] init];
        cfg.computeUnits = MLComputeUnitsAll;

        NSError* error = nil;
        MLModel* loaded = [MLModel modelWithContentsOfURL:url configuration:cfg error:&error];
#if !__has_feature(objc_arc)
        [cfg release];
#endif
        if (!loaded) {
            WriteNSError(errBuf, errBufLen, error, "Failed to load MLModel");
            return 0;
        }

#if !__has_feature(objc_arc)
        [loaded retain];
        if (g_model != nil) [g_model release];
        if (g_loadedPath != nil) [g_loadedPath release];
        g_model = loaded;
        g_loadedPath = [path copy];
#else
        g_model = loaded;
        g_loadedPath = [path copy];
#endif
        return 1;
    }
}

__attribute__((visibility("default"))) void MaLiangCoreML_Unload(void) {
    @autoreleasepool {
        std::lock_guard<std::mutex> lock(g_mutex);
#if !__has_feature(objc_arc)
        if (g_model != nil) [g_model release];
        if (g_loadedPath != nil) [g_loadedPath release];
#endif
        g_model = nil;
        g_loadedPath = nil;
    }
}

__attribute__((visibility("default"))) int MaLiangCoreML_IsLoaded(void) {
    std::lock_guard<std::mutex> lock(g_mutex);
    return g_model != nil ? 1 : 0;
}

__attribute__((visibility("default"))) int MaLiangCoreML_EncodeRGB224(
    const uint8_t* rgb224,
    int width,
    int height,
    float* outEmbedding512,
    char* errBuf,
    int errBufLen
) {
    if (!rgb224 || !outEmbedding512 || width != 224 || height != 224) {
        WriteErr(errBuf, errBufLen, "Expected 224x224 RGB buffer and 512-float output");
        return 0;
    }

    @autoreleasepool {
        std::lock_guard<std::mutex> lock(g_mutex);
        if (g_model == nil) {
            WriteErr(errBuf, errBufLen, "MLModel is not loaded");
            return 0;
        }

        NSError* error = nil;
        MLMultiArray* inputArr = [[MLMultiArray alloc]
            initWithShape:@[@1, @3, @224, @224]
            dataType:MLMultiArrayDataTypeFloat32
            error:&error];
        if (!inputArr) {
            WriteNSError(errBuf, errBufLen, error, "Failed to allocate MLMultiArray");
            return 0;
        }

        NSArray<NSNumber*>* strides = inputArr.strides;
        NSInteger sc = strides.count >= 2 ? strides[1].integerValue : (224 * 224);
        NSInteger sy = strides.count >= 3 ? strides[2].integerValue : 224;
        NSInteger sx = strides.count >= 4 ? strides[3].integerValue : 1;

        float* dst = (float*)inputArr.dataPointer;
        const float inv255 = 1.0f / 255.0f;
        for (int y = 0; y < 224; ++y) {
            const uint8_t* rowSrc = rgb224 + (size_t)y * 224 * 3;
            NSInteger rowBase = (NSInteger)y * sy;
            for (int x = 0; x < 224; ++x) {
                NSInteger pixOff = rowBase + (NSInteger)x * sx;
                const uint8_t* px = rowSrc + x * 3;
                dst[0 * sc + pixOff] = (float)px[0] * inv255;
                dst[1 * sc + pixOff] = (float)px[1] * inv255;
                dst[2 * sc + pixOff] = (float)px[2] * inv255;
            }
        }

        MLFeatureValue* inputVal = [MLFeatureValue featureValueWithMultiArray:inputArr];
        MLDictionaryFeatureProvider* provider = [[MLDictionaryFeatureProvider alloc]
            initWithDictionary:@{@"rgb01_chw": inputVal}
            error:&error];
#if !__has_feature(objc_arc)
        [inputArr release];
#endif
        if (!provider) {
            WriteNSError(errBuf, errBufLen, error, "Failed to create MLDictionaryFeatureProvider");
            return 0;
        }

        id<MLFeatureProvider> prediction = [g_model predictionFromFeatures:provider error:&error];
#if !__has_feature(objc_arc)
        [provider release];
#endif
        if (!prediction) {
            WriteNSError(errBuf, errBufLen, error, "CoreML prediction failed");
            return 0;
        }

        MLFeatureValue* feat = [prediction featureValueForName:@"embedding"];
        MLMultiArray* outArr = feat ? feat.multiArrayValue : nil;
        if (!outArr || outArr.count < 512) {
            WriteErr(errBuf, errBufLen, "Missing or invalid 512-dim embedding output");
            return 0;
        }

        double normSq = 0.0;
        if (outArr.dataType == MLMultiArrayDataTypeFloat32 &&
            outArr.strides.count >= 2 &&
            outArr.strides[outArr.strides.count - 1].integerValue == 1) {
            const float* src = (const float*)outArr.dataPointer;
            for (int i = 0; i < 512; ++i) {
                float v = src[i];
                outEmbedding512[i] = v;
                normSq += (double)v * (double)v;
            }
        } else {
            for (int i = 0; i < 512; ++i) {
                float v = [outArr objectAtIndexedSubscript:i].floatValue;
                outEmbedding512[i] = v;
                normSq += (double)v * (double)v;
            }
        }

        double norm = sqrt(normSq);
        if (norm > 1e-8) {
            float invNorm = (float)(1.0 / norm);
            for (int i = 0; i < 512; ++i) {
                outEmbedding512[i] *= invNorm;
            }
        }
        return 1;
    }
}

}  // extern "C"
