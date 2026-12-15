using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace LandingPages.Tests
{
    /// <summary>Genera imágenes válidas en memoria para las pruebas (sin librerías externas).</summary>
    internal static class TestImages
    {
        /// <summary>PNG real y decodificable (RGBA transparente).</summary>
        public static byte[] Png(int width, int height)
        {
            using var output = new MemoryStream();
            output.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

            var ihdr = new byte[13];
            BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0), width);
            BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), height);
            ihdr[8] = 8;  // bits por canal
            ihdr[9] = 6;  // RGBA
            WriteChunk(output, "IHDR", ihdr);

            using (var raw = new MemoryStream())
            {
                using (var zlib = new ZLibStream(raw, CompressionLevel.Fastest, leaveOpen: true))
                {
                    var row = new byte[1 + width * 4]; // byte de filtro + píxeles
                    for (var y = 0; y < height; y++)
                        zlib.Write(row);
                }
                WriteChunk(output, "IDAT", raw.ToArray());
            }

            WriteChunk(output, "IEND", []);
            return output.ToArray();
        }

        /// <summary>Cabecera JPEG con marcadores SOI, APP0 y SOF0 (suficiente para leer tipo y medidas).</summary>
        public static byte[] Jpeg(int width, int height)
        {
            var bytes = new List<byte> { 0xFF, 0xD8 };
            bytes.AddRange([0xFF, 0xE0, 0x00, 0x10, .. "JFIF\0"u8.ToArray(), 1, 1, 0, 0, 1, 0, 1, 0, 0]);
            bytes.AddRange([0xFF, 0xC0, 0x00, 0x11, 0x08,
                (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width,
                0x03, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1]);
            bytes.AddRange([0xFF, 0xD9]);
            return [.. bytes];
        }

        /// <summary>Cabecera WebP sin pérdida (VP8L).</summary>
        public static byte[] WebP(int width, int height)
        {
            var bits = (uint)(width - 1) | (uint)(height - 1) << 14;
            var payload = new byte[5 + 8];
            payload[0] = 0x2F;
            BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(1), bits);

            using var output = new MemoryStream();
            output.Write("RIFF"u8);
            output.Write(BitConverter.GetBytes(4 + 8 + payload.Length));
            output.Write("WEBP"u8);
            output.Write("VP8L"u8);
            output.Write(BitConverter.GetBytes(payload.Length));
            output.Write(payload);
            return output.ToArray();
        }

        private static void WriteChunk(Stream output, string type, byte[] data)
        {
            Span<byte> length = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
            output.Write(length);

            var typeAndData = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
            output.Write(typeAndData);

            Span<byte> crc = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(typeAndData));
            output.Write(crc);
        }

        private static uint Crc32(byte[] bytes)
        {
            var crc = 0xFFFFFFFFu;
            foreach (var b in bytes)
            {
                crc ^= b;
                for (var k = 0; k < 8; k++)
                    crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
            }
            return ~crc;
        }
    }
}
