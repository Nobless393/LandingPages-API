using System.Buffers.Binary;

namespace LandingPages.Application.Common
{
    public enum ImageFormat
    {
        Png,
        Jpeg,
        WebP
    }

    public sealed record ImageHeader(ImageFormat Format, int Width, int Height);

    /// <summary>
    /// Lee el formato real y las dimensiones de una imagen a partir de su cabecera (PNG, JPEG y WebP),
    /// sin decodificarla. Así se comprueba que el archivo es de verdad una imagen sin depender de
    /// librerías externas.
    /// </summary>
    public static class ImageHeaderReader
    {
        private const int MaxBytesToScan = 512 * 1024;

        public static ImageHeader? Read(Stream stream)
        {
            var buffer = new byte[MaxBytesToScan];
            var length = ReadUpTo(stream, buffer);
            var data = buffer.AsSpan(0, length);

            return TryReadPng(data) ?? TryReadWebP(data) ?? TryReadJpeg(data);
        }

        private static int ReadUpTo(Stream stream, byte[] buffer)
        {
            var total = 0;
            int read;
            while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0)
                total += read;
            return total;
        }

        // PNG: firma de 8 bytes + bloque IHDR con ancho y alto (big endian).
        private static ImageHeader? TryReadPng(ReadOnlySpan<byte> data)
        {
            ReadOnlySpan<byte> signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
            if (data.Length < 24 || !data[..8].SequenceEqual(signature) || !data.Slice(12, 4).SequenceEqual("IHDR"u8))
                return null;

            var width = BinaryPrimitives.ReadInt32BigEndian(data.Slice(16, 4));
            var height = BinaryPrimitives.ReadInt32BigEndian(data.Slice(20, 4));
            return Valid(ImageFormat.Png, width, height);
        }

        // WebP: contenedor RIFF con un bloque VP8 (con pérdida), VP8L (sin pérdida) o VP8X (extendido).
        private static ImageHeader? TryReadWebP(ReadOnlySpan<byte> data)
        {
            if (data.Length < 30 || !data[..4].SequenceEqual("RIFF"u8) || !data.Slice(8, 4).SequenceEqual("WEBP"u8))
                return null;

            var chunk = data.Slice(12, 4);
            var payload = data[20..];

            if (chunk.SequenceEqual("VP8 "u8) && payload.Length >= 10
                && payload[3] == 0x9D && payload[4] == 0x01 && payload[5] == 0x2A)
            {
                var width = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(6, 2)) & 0x3FFF;
                var height = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(8, 2)) & 0x3FFF;
                return Valid(ImageFormat.WebP, width, height);
            }

            if (chunk.SequenceEqual("VP8L"u8) && payload.Length >= 5 && payload[0] == 0x2F)
            {
                var bits = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(1, 4));
                var width = (int)(bits & 0x3FFF) + 1;
                var height = (int)((bits >> 14) & 0x3FFF) + 1;
                return Valid(ImageFormat.WebP, width, height);
            }

            if (chunk.SequenceEqual("VP8X"u8) && payload.Length >= 10)
            {
                var width = (payload[4] | payload[5] << 8 | payload[6] << 16) + 1;
                var height = (payload[7] | payload[8] << 8 | payload[9] << 16) + 1;
                return Valid(ImageFormat.WebP, width, height);
            }

            return null;
        }

        // JPEG: empieza por FFD8 y las dimensiones están en el primer marcador SOF (Start Of Frame).
        private static ImageHeader? TryReadJpeg(ReadOnlySpan<byte> data)
        {
            if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8)
                return null;

            var position = 2;
            while (position + 4 <= data.Length)
            {
                if (data[position] != 0xFF)
                    return null;

                var marker = data[position + 1];

                if (marker == 0xFF) { position++; continue; }      // relleno
                if (marker is 0xD8 or 0x01 or (>= 0xD0 and <= 0xD7)) { position += 2; continue; } // sin longitud
                if (marker is 0xD9 or 0xDA) return null;            // fin o datos de imagen sin SOF previo

                var segmentLength = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 2, 2));
                if (segmentLength < 2)
                    return null;

                var isStartOfFrame = marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;
                if (isStartOfFrame)
                {
                    if (position + 9 > data.Length)
                        return null;
                    var height = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 5, 2));
                    var width = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 7, 2));
                    return Valid(ImageFormat.Jpeg, width, height);
                }

                position += 2 + segmentLength;
            }

            return null;
        }

        private static ImageHeader? Valid(ImageFormat format, int width, int height)
            => width > 0 && height > 0 ? new ImageHeader(format, width, height) : null;
    }
}
