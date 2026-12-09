#nullable enable

using System;
using System.IO;
using Qase.Csharp.Commons.Models.Domain;

namespace Qase.Csharp.Commons.Utils
{
    /// <summary>
    /// Turns a file a test attached through its framework's own API into a Qase attachment.
    /// </summary>
    public static class NativeAttachmentReader
    {
        // Larger files are rejected at upload anyway; the client logs why.
        private const long MaxInMemorySize = 32 * 1024 * 1024;

        /// <summary>
        /// Reads the file now and returns an attachment holding its content, or null when the file is gone.
        /// </summary>
        public static Attachment? Read(string? path, string? fileName = null)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                    return null;

                var attachment = new Attachment
                {
                    FileName = string.IsNullOrEmpty(fileName) ? info.Name : fileName
                };

                // MSTest and xUnit v3 hand over copies in directories they delete when the run ends,
                // before results are uploaded, so the content is read while the file still exists.
                if (info.Length > MaxInMemorySize)
                    attachment.FilePath = info.FullName;
                else
                    attachment.ContentBytes = File.ReadAllBytes(info.FullName);

                return attachment;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is ArgumentException || ex is NotSupportedException)
            {
                Console.Error.WriteLine($"[Qase] Failed to read attachment '{path}': {ex.Message}");
                return null;
            }
        }
    }
}
