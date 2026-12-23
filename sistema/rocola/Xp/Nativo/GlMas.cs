// LO DE OPENGL ES 2 QUE NO ESTA EN Gl.cs (port nativo de XP). Gl.cs es del programa de Linux de ahora (sistema/rocola/Consola/Pantalla) y no
// se toca: lo que le falta a la tarjeta de XP (Nativo/SombreadoresTarjeta.cs, TexturasGl.cs, el dispositivo), al anfitrion y al video va
// aqui, por P/Invoke a la libGLESv2 de Mesa (en el A4, r600 por KMS; en las pruebas, llvmpipe).
using System;
using System.Runtime.InteropServices;

namespace Rocola
{
    internal static unsafe class GlMas
    {
        private const string L = "libGLESv2.so.2";
        internal const uint ZERO = 0, SRC_COLOR = 0x0300, ONE_MINUS_SRC_COLOR = 0x0301, DST_ALPHA = 0x0304, ONE_MINUS_DST_ALPHA = 0x0305,
            DST_COLOR = 0x0306, ONE_MINUS_DST_COLOR = 0x0307, SRC_ALPHA_SATURATE = 0x0308, CONSTANT_COLOR = 0x8001, ONE_MINUS_CONSTANT_COLOR = 0x8002,
            FUNC_ADD = 0x8006, MIN = 0x8007, MAX = 0x8008, FUNC_SUBTRACT = 0x800A, FUNC_REVERSE_SUBTRACT = 0x800B,
            NEAREST = 0x2600, REPEAT = 0x2901, MIRRORED_REPEAT = 0x8370, CLAMP_TO_BORDER = 0x812D, MIRROR_CLAMP_TO_EDGE = 0x8743,
            TEXTURE_BORDER_COLOR = 0x1004, CULL_FACE = 0x0B44, FRONT = 0x0404, BACK = 0x0405, CCW = 0x0901,
            DYNAMIC_DRAW = 0x88E8, MAX_TEXTURE_SIZE = 0x0D33, POINTS = 0, LINES = 1,
            LINE_STRIP = 3, TRIANGLE_STRIP = 5, TRIANGLE_FAN = 6, OUT_OF_MEMORY = 0x0505, INFO_LOG_LENGTH = 0x8B84, DEPTH_TEST = 0x0B71,
            DITHER = 0x0BD0, STENCIL_TEST = 0x0B90, POLYGON_OFFSET_FILL = 0x8037, SAMPLE_ALPHA_TO_COVERAGE = 0x809E, SAMPLE_COVERAGE = 0x80A0,
            EXTENSIONS = 0x1F03, ELEMENT_ARRAY_BUFFER = 0x8893, UNSIGNED_SHORT = 0x1403,
            // (lo que pregunta la traza de los dibujos, ROCOLA_TRAZA_DIBUJOS)
            BLEND_SRC_RGB = 0x80C9, BLEND_DST_RGB = 0x80C8, TEXTURE_BINDING_2D = 0x8069, CURRENT_PROGRAM = 0x8B8D, COLOR_WRITEMASK = 0x0C23;
        [DllImport(L, EntryPoint = "glDisableVertexAttribArray")] internal static extern void DisableVertexAttribArray(uint i);
        [DllImport(L, EntryPoint = "glVertexAttrib4f")] internal static extern void VertexAttrib4f(uint i, float x, float y, float z, float w);
        [DllImport(L, EntryPoint = "glBufferSubData")] internal static extern void BufferSubData(uint d, IntPtr desp, IntPtr tam, void* datos);
        [DllImport(L, EntryPoint = "glDeleteBuffers")] internal static extern void DeleteBuffers(int n, uint* b);
        [DllImport(L, EntryPoint = "glDeleteFramebuffers")] internal static extern void DeleteFramebuffers(int n, uint* f);
        [DllImport(L, EntryPoint = "glDeleteShader")] internal static extern void DeleteShader(uint s);
        [DllImport(L, EntryPoint = "glDeleteProgram")] internal static extern void DeleteProgram(uint p);
        [DllImport(L, EntryPoint = "glGetProgramInfoLog")] internal static extern void GetProgramInfoLog(uint p, int max, int* largo, byte* texto);
        [DllImport(L, EntryPoint = "glGetError")] internal static extern uint GetError();
        [DllImport(L, EntryPoint = "glColorMask")] internal static extern void ColorMask(byte r, byte g, byte b, byte a);
        [DllImport(L, EntryPoint = "glFlush")] internal static extern void Flush();
        [DllImport(L, EntryPoint = "glBlendFuncSeparate")] internal static extern void BlendFuncSeparate(uint s, uint d, uint sa, uint da);
        [DllImport(L, EntryPoint = "glBlendEquation")] internal static extern void BlendEquation(uint e);
        [DllImport(L, EntryPoint = "glBlendEquationSeparate")] internal static extern void BlendEquationSeparate(uint c, uint a);
        [DllImport(L, EntryPoint = "glBlendColor")] internal static extern void BlendColor(float r, float g, float b, float a);
        [DllImport(L, EntryPoint = "glCullFace")] internal static extern void CullFace(uint m);
        [DllImport(L, EntryPoint = "glFrontFace")] internal static extern void FrontFace(uint m);
        [DllImport(L, EntryPoint = "glUniform4f")] internal static extern void Uniform4f(int l, float a, float b, float c, float d);
        [DllImport(L, EntryPoint = "glTexParameterfv")] internal static extern void TexParameterfv(uint d, uint p, float* v);
        [DllImport(L, EntryPoint = "glIsEnabled")] internal static extern byte IsEnabled(uint c);
        [DllImport(L, EntryPoint = "glGetBooleanv")] internal static extern void GetBooleanv(uint p, byte* v);
        // (la 55, PG: la malla G de la aurora con indices, DispositivoTarjeta.RocolaOsDrawMeshAddIdx) DrawIndexedPrimitiveUP de Direct3D 9: los indices u16
        [DllImport(L, EntryPoint = "glDrawElements")] internal static extern void DrawElements(uint modo, int n, uint tipo, void* indices);
        // (la 59, el cielo nuevo, RocolaOs.Cn59Motor*.cs) lo de OpenGL ES 3 que usa (Mesa entrega ES 3.x a un contexto ES 2 en el A4)
        internal const uint TEXTURE_3D = 0x806F, TEXTURE_WRAP_R = 0x8072, R8 = 0x8229, RED = 0x1903, RGBA8 = 0x8058, RGBA16F = 0x881A,
            UNPACK_ROW_LENGTH = 0x0CF2, STATIC_DRAW = 0x88E4, CONSTANT_ALPHA = 0x8003, ONE_MINUS_CONSTANT_ALPHA = 0x8004,
            TIME_ELAPSED_EXT = 0x88BF, QUERY_RESULT = 0x8866, QUERY_RESULT_AVAILABLE = 0x8867, GPU_DISJOINT_EXT = 0x8FBB;
        [DllImport(L, EntryPoint = "glTexImage3D")] internal static extern void TexImage3D(uint d, int nivel, int interno, int w, int h, int p, int borde, uint formato, uint tipo, void* datos);
        [DllImport(L, EntryPoint = "glUniform3f")] internal static extern void Uniform3f(int l, float a, float b, float c);
        [DllImport(L, EntryPoint = "glUniform4fv")] internal static extern void Uniform4fv(int l, int n, float* v);
        [DllImport(L, EntryPoint = "glUniformMatrix3fv")] internal static extern void UniformMatrix3fv(int l, int n, byte trasponer, float* v);
        [DllImport(L, EntryPoint = "glGenQueries")] internal static extern void GenQueries(int n, uint* q);
        [DllImport(L, EntryPoint = "glDeleteQueries")] internal static extern void DeleteQueries(int n, uint* q);
        [DllImport(L, EntryPoint = "glBeginQuery")] internal static extern void BeginQuery(uint destino, uint q);
        [DllImport(L, EntryPoint = "glEndQuery")] internal static extern void EndQuery(uint destino);
        [DllImport(L, EntryPoint = "glGetQueryObjectuiv")] internal static extern void GetQueryObjectuiv(uint q, uint p, uint* v);
    }
}
