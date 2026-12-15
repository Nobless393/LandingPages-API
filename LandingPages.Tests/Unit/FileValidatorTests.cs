using System.Text;
using LandingPages.Application.Common;
using LandingPages.Contracts.Landings.Errors;
using Microsoft.AspNetCore.Http;

namespace LandingPages.Tests.Unit
{
    public class FileValidatorTests
    {
        private readonly FileValidator _validator = new();

        internal static IFormFile File(byte[] content, string fileName)
            => new FormFile(new MemoryStream(content), 0, content.Length, "Image", fileName);

        internal static IFormFile Png(int width, int height, string fileName = "foto.png")
            => File(TestImages.Png(width, height), fileName);

        [Fact]
        public void No_image_is_allowed()
        {
            Assert.True(_validator.ValidateImage(null).IsSuccess);
            Assert.True(_validator.ValidateImage(File([], "vacia.png")).IsSuccess);
        }

        [Theory]
        [InlineData("foto.png")]
        [InlineData("FOTO.PNG")]
        public void Valid_png_passes(string fileName)
            => Assert.True(_validator.ValidateImage(Png(200, 100, fileName)).IsSuccess);

        [Theory]
        [InlineData("foto.jpg")]
        [InlineData("foto.jpeg")]
        public void Valid_jpeg_passes(string fileName)
            => Assert.True(_validator.ValidateImage(File(TestImages.Jpeg(640, 480), fileName)).IsSuccess);

        [Fact]
        public void Valid_webp_passes()
            => Assert.True(_validator.ValidateImage(File(TestImages.WebP(300, 200), "foto.webp")).IsSuccess);

        [Theory]
        [InlineData("foto.gif")]
        [InlineData("script.exe")]
        [InlineData("foto.png.exe")]
        [InlineData("sin-extension")]
        public void Rejects_other_extensions(string fileName)
            => Assert.Equal(LandingErrors.ImageExtensionNotAllowed, _validator.ValidateImage(Png(10, 10, fileName)).Error);

        [Fact]
        public void Rejects_file_that_is_not_really_an_image()
        {
            var fake = File(Encoding.UTF8.GetBytes("<script>alert(1)</script>"), "foto.png");
            Assert.Equal(LandingErrors.InvalidImageFile, _validator.ValidateImage(fake).Error);
        }

        [Fact]
        public void Rejects_extension_that_does_not_match_content()
        {
            Assert.Equal(LandingErrors.InvalidImageFile, _validator.ValidateImage(Png(10, 10, "foto.jpg")).Error);
            Assert.Equal(LandingErrors.InvalidImageFile, _validator.ValidateImage(File(TestImages.Jpeg(10, 10), "foto.webp")).Error);
        }

        [Theory]
        [InlineData(1200, 10)]
        [InlineData(10, 1200)]
        [InlineData(4000, 3000)]
        public void Rejects_images_of_1200_pixels_or_more(int width, int height)
            => Assert.Equal(LandingErrors.ImageDimensionsNotAllowed, _validator.ValidateImage(Png(width, height)).Error);

        [Fact]
        public void Accepts_1199_pixels()
            => Assert.True(_validator.ValidateImage(File(TestImages.Jpeg(1199, 1199), "limite.jpg")).IsSuccess);

        [Fact]
        public void Rejects_files_over_3MB()
        {
            var big = File(new byte[3 * 1024 * 1024 + 1], "grande.jpg");
            Assert.Equal(LandingErrors.ImageWeightNotAllowed, _validator.ValidateImage(big).Error);
        }
    }

    public class ImageHeaderReaderTests
    {
        private static ImageHeader? Read(byte[] bytes) => ImageHeaderReader.Read(new MemoryStream(bytes));

        [Fact]
        public void Reads_png_jpeg_and_webp_dimensions()
        {
            Assert.Equal(new ImageHeader(ImageFormat.Png, 321, 123), Read(TestImages.Png(321, 123)));
            Assert.Equal(new ImageHeader(ImageFormat.Jpeg, 800, 600), Read(TestImages.Jpeg(800, 600)));
            Assert.Equal(new ImageHeader(ImageFormat.WebP, 1024, 768), Read(TestImages.WebP(1024, 768)));
        }

        [Theory]
        [InlineData(new byte[0])]
        [InlineData(new byte[] { 0xFF, 0xD8 })]                     // JPEG truncado
        [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47 })]         // PNG truncado
        [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 })] // GIF
        public void Returns_null_for_unknown_or_truncated_data(byte[] bytes)
            => Assert.Null(Read(bytes));

        [Fact]
        public void Png_with_zero_size_is_invalid()
        {
            var png = TestImages.Png(1, 1);
            png[16] = png[17] = png[18] = png[19] = 0; // ancho = 0
            Assert.Null(Read(png));
        }
    }
}
