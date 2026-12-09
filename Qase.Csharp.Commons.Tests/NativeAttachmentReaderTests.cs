using System.IO;
using FluentAssertions;
using Qase.Csharp.Commons.Utils;
using Xunit;

namespace Qase.Csharp.Commons.Tests
{
    public class NativeAttachmentReaderTests
    {
        [Fact]
        public void Read_ExistingFile_ReadsContentNow()
        {
            var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".txt");
            File.WriteAllText(path, "native");

            var attachment = NativeAttachmentReader.Read(path);
            File.Delete(path);

            attachment.Should().NotBeNull();
            attachment!.FileName.Should().Be(Path.GetFileName(path));
            attachment.ContentBytes.Should().Equal(System.Text.Encoding.UTF8.GetBytes("native"));
            attachment.FilePath.Should().BeNull();
        }

        [Fact]
        public void Read_WithFileName_UsesIt()
        {
            var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            File.WriteAllText(path, "native");

            var attachment = NativeAttachmentReader.Read(path, "report.html");
            File.Delete(path);

            attachment!.FileName.Should().Be("report.html");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("/no/such/dir/missing.txt")]
        public void Read_MissingFile_ReturnsNull(string? path)
        {
            NativeAttachmentReader.Read(path).Should().BeNull();
        }
    }
}
