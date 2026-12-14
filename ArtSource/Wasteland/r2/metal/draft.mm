// Offscreen stills adapted from cth9191/cpp-motion-guide (MIT, see LICENSE).
// One mesh, one camera and transform table per frame. Input comes from __init__.py.
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#include <cstdio>
#include <stdexcept>
#include <string>
#include <vector>

struct Camera { float values[32]; };
static_assert(sizeof(Camera) == 128);
constexpr size_t triangleBytes = 44;

namespace {
constexpr NSUInteger scale = 2;
constexpr auto colorFormat = MTLPixelFormatRGBA8Unorm;
constexpr auto depthFormat = MTLPixelFormatDepth32Float;

struct MetalError : std::runtime_error {
    using std::runtime_error::runtime_error;
};
void require(bool ok, const char* message, NSError* error = nil) {
    if (ok) return;
    std::string detail = message;
    if (error) detail += std::string(": ") + error.localizedDescription.UTF8String;
    throw MetalError(detail);
}

class Renderer {
    const NSUInteger width, height;
    const NSUInteger rowBytes = width * 4, frameBytes = rowBytes * height;
    id<MTLDevice> device = nil;
    id<MTLCommandQueue> queue = nil;
    id<MTLRenderPipelineState> background = nil, surface = nil;
    id<MTLDepthStencilState> depthTest = nil;
    id<MTLTexture> color = nil, depth = nil, resolve = nil, atlas = nil;
    id<MTLRenderPipelineState> light = nil;
    id<MTLComputePipelineState> ink = nil;
    id<MTLBuffer> triangles, poses, readback;
    std::vector<unsigned char> rgb = std::vector<unsigned char>(width * height * 3);

    id<MTLRenderPipelineState> pipeline(id<MTLLibrary> library, NSString* vertex, NSString* fragment) {
        auto desc = [MTLRenderPipelineDescriptor new];
        desc.vertexFunction = [library newFunctionWithName:vertex];
        desc.fragmentFunction = [library newFunctionWithName:fragment];
        require(desc.vertexFunction && desc.fragmentFunction, "Missing Metal shader function");
        desc.colorAttachments[0].pixelFormat = colorFormat;
        desc.depthAttachmentPixelFormat = depthFormat;
        NSError* error = nil;
        auto state = [device newRenderPipelineStateWithDescriptor:desc error:&error];
        require(state != nil, "Could not create the rendering pipeline", error);
        return state;
    }

    id<MTLTexture> target(MTLPixelFormat format, NSUInteger w, NSUInteger h, bool output=false) {
        auto desc = [MTLTextureDescriptor texture2DDescriptorWithPixelFormat:format
                     width:w height:h mipmapped:NO];
        desc.usage = output ? MTLTextureUsageShaderWrite : (MTLTextureUsageRenderTarget | MTLTextureUsageShaderRead);
        desc.storageMode = MTLStorageModePrivate;
        auto texture = [device newTextureWithDescriptor:desc];
        require(texture != nil, "Could not allocate the render target");
        return texture;
    }

    void draw(const Camera& c, NSUInteger size, NSUInteger offset, unsigned step, unsigned iridescent) {
        auto command = [queue commandBuffer];
        require(command != nil, "No Metal command buffer");
        auto z = [MTLRenderPassDescriptor renderPassDescriptor];
        z.depthAttachment.texture = atlas;
        z.depthAttachment.clearDepth = 0.0;
        z.depthAttachment.loadAction = MTLLoadActionClear;
        z.depthAttachment.storeAction = MTLStoreActionStore;
        auto sh = [command renderCommandEncoderWithDescriptor:z];
        require(sh != nil, "No shadow encoder");
        [sh setRenderPipelineState:light];
        [sh setDepthStencilState:depthTest];
        [sh setVertexBuffer:triangles offset:0 atIndex:0];
        [sh setVertexBuffer:poses offset:offset atIndex:2];
        [sh setVertexBytes:&c length:sizeof(c) atIndex:1];
        [sh drawPrimitives:MTLPrimitiveTypeTriangle vertexStart:0 vertexCount:NSUInteger(size)*3];
        [sh endEncoding];
        auto pass = [MTLRenderPassDescriptor renderPassDescriptor];
        pass.colorAttachments[0].texture = color;
        pass.colorAttachments[0].loadAction = MTLLoadActionDontCare;
        pass.colorAttachments[0].storeAction = MTLStoreActionStore;
        pass.depthAttachment.texture = depth;
        pass.depthAttachment.clearDepth = 0.0;
        pass.depthAttachment.loadAction = MTLLoadActionClear;
        pass.depthAttachment.storeAction = MTLStoreActionStore;

        auto draw = [command renderCommandEncoderWithDescriptor:pass];
        require(draw != nil, "No Metal render encoder");
        [draw setRenderPipelineState:background];
        [draw setFragmentBytes:&c length:sizeof(c) atIndex:1];
        [draw drawPrimitives:MTLPrimitiveTypeTriangle vertexStart:0 vertexCount:3];
        {
            [draw setRenderPipelineState:surface];
            [draw setDepthStencilState:depthTest];
            [draw setCullMode:MTLCullModeNone];
            [draw setVertexBuffer:triangles offset:0 atIndex:0];
            [draw setVertexBuffer:poses offset:offset atIndex:2];
            const NSUInteger vertices = NSUInteger(size)*3;
            [draw setFragmentTexture:atlas atIndex:0];
            [draw setFragmentBytes:&iridescent length:sizeof(iridescent) atIndex:0];
            [draw setVertexBytes:&c length:sizeof(c) atIndex:1];
            [draw drawPrimitives:MTLPrimitiveTypeTriangle vertexStart:0 vertexCount:vertices];
        }
        [draw endEncoding];
        auto post = [command computeCommandEncoder];
        require(post != nil, "No ink encoder");
        [post setComputePipelineState:ink];
        [post setTexture:color atIndex:0];
        [post setTexture:depth atIndex:1];
        [post setTexture:resolve atIndex:2];
        [post setBytes:&iridescent length:sizeof(iridescent) atIndex:0];
        [post dispatchThreads:MTLSizeMake(width,height,1) threadsPerThreadgroup:MTLSizeMake(16,8,1)];
        [post endEncoding];

        // Keep render targets private. Only the completed image crosses to host memory.
        auto copy = [command blitCommandEncoder];
        require(copy != nil, "No Metal readback encoder");
        [copy copyFromTexture:resolve sourceSlice:0 sourceLevel:0
                 sourceOrigin:MTLOriginMake(0,0,0) sourceSize:MTLSizeMake(width,height,1)
                     toBuffer:readback destinationOffset:0
       destinationBytesPerRow:rowBytes destinationBytesPerImage:frameBytes];
        [copy endEncoding];
        [command commit];
        [command waitUntilCompleted];
        require(command.status == MTLCommandBufferStatusCompleted, "Metal command failed", command.error);
        const auto* rgba = static_cast<const unsigned char*>(readback.contents);
        if (step == 1) {
            for (NSUInteger i=0;i<width*height;++i) {
                rgb[3*i]   = rgba[4*i];
                rgb[3*i+1] = rgba[4*i+1];
                rgb[3*i+2] = rgba[4*i+2];
            }
        } else {
            // For the motion sheet average 4x4 blocks before the pipe.
            for (NSUInteger y=0;y<height;y+=4) for (NSUInteger x=0;x<width;x+=4) {
                unsigned sum[3] = {};
                for (unsigned j=0;j<4;++j) for (unsigned i=0;i<4;++i) {
                    const auto* pixel = rgba + ((y+j)*width+x+i)*4;
                    for (int k=0;k<3;++k) sum[k] += pixel[k];
                }
                for (int k=0;k<3;++k) rgb[3*(y/4*(width/4)+x/4)+k] = sum[k] >> 4;
            }
        }
        const auto bytes = rgb.size() / (step*step);
        if (std::fwrite(rgb.data(),1,bytes,stdout) != bytes)
            throw std::runtime_error("Could not return RGB pixels");
    }

public:
    explicit Renderer(bool hd) : width(hd ? 1280 : 768), height(hd ? 720 : 450) {
        device = MTLCreateSystemDefaultDevice() ?: MTLCopyAllDevices().firstObject;
        require(device != nil, "No Metal device");
        queue = [device newCommandQueue];
        require(queue != nil, "No Metal command queue");

        // Compile the shader at runtime without the Xcode offline shader tools.
        NSError* error = nil;
        auto source = [NSString stringWithContentsOfFile:@"draft.metal"
                       encoding:NSUTF8StringEncoding error:&error];
        require(source != nil, "Cannot read draft.metal", error);
        auto library = [device newLibraryWithSource:source options:nil error:&error];
        require(library != nil, "Shader compilation failed", error);
        background = pipeline(library, @"backgroundVertex", @"backgroundPixel");
        surface = pipeline(library, @"sceneVertex", @"scenePixel");
        auto shadow = [MTLRenderPipelineDescriptor new];
        shadow.vertexFunction = [library newFunctionWithName:@"sunVertex"];
        shadow.depthAttachmentPixelFormat = depthFormat;
        light = [device newRenderPipelineStateWithDescriptor:shadow error:&error];
        require(light != nil,"Shadow pipeline",error);
        ink = [device newComputePipelineStateWithFunction:[library newFunctionWithName:@"finish"] error:&error];
        require(ink != nil,"Ink pipeline",error);
        color = target(colorFormat,width*scale,height*scale);
        depth = target(depthFormat,width*scale,height*scale);
        resolve = target(colorFormat,width,height,true);
        atlas = target(depthFormat,2048,2048);
        auto desc = [MTLDepthStencilDescriptor new];
        desc.depthCompareFunction = MTLCompareFunctionGreater;
        desc.depthWriteEnabled = YES;
        depthTest = [device newDepthStencilStateWithDescriptor:desc];
        require(depthTest != nil, "Cannot configure depth testing");
        readback = [device newBufferWithLength:frameBytes options:MTLResourceStorageModeShared];
        require(readback != nil, "Could not allocate a readback buffer");
        std::fprintf(stderr,"Hardware adapter: Metal / %s\n",device.name.UTF8String);
    }

    void render() {
        unsigned views, count, slots, step;
        Camera cameras[144];
        require(std::fread(&views, sizeof(views), 1, stdin) && views && views <= 144 &&
                std::fread(&count, sizeof(count), 1, stdin) && count &&
                std::fread(&slots, sizeof(slots), 1, stdin) && slots && slots <= 65536 &&
                std::fread(&step, sizeof(step), 1, stdin) && (step == 1 || (step == 4 && height == 720)) &&
                std::fread(cameras, sizeof(Camera), views, stdin) == views, "Invalid preview header");
        const size_t stride = slots * 16 * sizeof(float);
        poses = [device newBufferWithLength:stride*views options:MTLResourceStorageModeShared];
        require(poses && std::fread(poses.contents,stride,views,stdin) == views,"Invalid pose buffer");
        size_t bytes = count * triangleBytes;
        require(bytes <= device.maxBufferLength, "Too many triangles for Metal");
        triangles = [device newBufferWithLength:bytes options:MTLResourceStorageModeShared];
        require(triangles != nil, "Could not allocate the triangle buffer");
        require(std::fread(triangles.contents, 1, bytes, stdin) == bytes, "Incomplete triangle data");
        const auto* words = static_cast<const unsigned*>(triangles.contents);
        unsigned iridescent = 0;
        for (size_t i=0; i<count; ++i) {
            require((words[i*11+7] >> 2) < slots, "Unknown transform slot");
            iridescent |= words[i*11+3] >> 31;
        }
        std::fprintf(stderr, "GPU geometry uploads=1 bytes=%zu matrices=%zu frames=%u\n", bytes, stride*views, views);
        for (unsigned i = 0; i < views; ++i) {
            @autoreleasepool { draw(cameras[i],count,i*stride,step,iridescent); }
        }
        require(!std::fflush(stdout), "Preview pipe closed");
    }
};
} // namespace

int main(int argc, char** argv) {
    @autoreleasepool {
        try {
            Renderer renderer(argc == 2 && std::string(argv[1]) == "720p");
            // One bounded authoring session owns stdin. EOF releases all GPU resources.
            while (true) {
                int ch = std::getc(stdin);
                if (ch == EOF) break;
                std::ungetc(ch, stdin);
                @autoreleasepool { renderer.render(); }
            }
            return 0;
        } catch (const MetalError& e) {
            std::fprintf(stderr,"Metal unavailable: %s\n",e.what());
            return 2;
        } catch (const std::exception& e) {
            std::fprintf(stderr,"%s\n",e.what());
            return 1;
        }
    }
}
