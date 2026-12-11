namespace Darp.Utils.Assets;

using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using GlobExpressions;

/// <summary> An interface for reading from and writing to a predefined folder </summary>
/// <summary> Instantiate a new <see cref="FolderAssetsService"/> with a given path relative to the <paramref name="folderPath"/> </summary>
/// <param name="folderPath">The path to the folder </param>
/// <param name="relativePath">The path relative to the <paramref name="folderPath"/></param>
public class FolderAssetsService(string folderPath, string relativePath) : IFolderAssetsService
{
    private Regex? _noBasePathRegex;

    /// <inheritdoc />
    public string BasePath { get; } = Path.Join(folderPath, relativePath).Replace('\\', '/').TrimEnd('/');

    /// <inheritdoc />
    public bool Exists([NotNullWhen(true)] string? path) => Path.Exists(Path.Join(BasePath, path));

    /// <inheritdoc />
    public IEnumerable<string> EnumerateFiles(string searchPattern = "*")
    {
        // Lazy initialization of regex. Can be cached as BasePath is constant for each class
        _noBasePathRegex ??= new Regex(@$"^\/*{Regex.Escape(BasePath)}", RegexOptions.Compiled);
        var glob = new Glob($"{BasePath}/{searchPattern}");
        foreach (var filePath in Directory.EnumerateFiles(BasePath, "*", SearchOption.AllDirectories))
        {
            if (!glob.IsMatch(filePath) || ReplaceOnDisposeFileStream.IsTempFile(filePath))
                continue;
            var xx = filePath.Replace('\\', '/');
            xx = _noBasePathRegex.Replace(xx, "");
            if (xx.StartsWith('/'))
                xx = xx[1..];
            yield return xx;
        }
    }

    /// <inheritdoc />
    public Stream GetReadOnlyStream(string path) => File.OpenRead(Path.Join(BasePath, path));

    /// <inheritdoc />
    /// <remarks> The stream starts empty. Its content replaces the file when the stream is disposed. </remarks>
    public Stream GetWriteOnlySteam(string path) => ReplaceOnDisposeFileStream.Open(Path.Join(BasePath, path), null);

    /// <inheritdoc />
    /// <remarks> The stream starts empty. Its content replaces the file when the stream is disposed. </remarks>
    public Stream GetWriteOnlySteam(string path, FileAttributes fileAttributes) =>
        ReplaceOnDisposeFileStream.Open(Path.Join(BasePath, path), fileAttributes);

    /// <summary>
    /// Writes to a temporary file next to the target and moves it over the target on dispose.
    /// Readers of the target see either the old or the new content, never a partial write.
    /// </summary>
    private sealed class ReplaceOnDisposeFileStream(string tempPath, string targetPath, FileAttributes? fileAttributes)
        : FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)
    {
        private const string TempFileExtension = ".tmp";

        private readonly string _tempPath = tempPath;
        private readonly string _targetPath = targetPath;
        private readonly FileAttributes? _fileAttributes = fileAttributes;
        private bool _isDisposed;

        /// <summary> Temporary files are not assets: they disappear on dispose or are left over by a crash </summary>
        public static bool IsTempFile(string path) =>
            Path.GetExtension(path) == TempFileExtension
            && Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _);

        public static ReplaceOnDisposeFileStream Open(string targetPath, FileAttributes? fileAttributes)
        {
            // Resolve now, so a change of the working directory before dispose does not move the file elsewhere
            targetPath = Path.GetFullPath(targetPath);
            var directoryPath =
                Path.GetDirectoryName(targetPath)
                ?? throw new DirectoryNotFoundException("Could not get directory name");
            Directory.CreateDirectory(directoryPath);
            // The temporary file has to be in the same directory, so moving it is a rename on the same volume.
            // Its name does not include the target name, which might already be close to the file name length limit
            var tempPath = Path.Join(directoryPath, $"{Guid.NewGuid():N}{TempFileExtension}");
            return new ReplaceOnDisposeFileStream(tempPath, targetPath, fileAttributes);
        }

        protected override void Dispose(bool disposing)
        {
            if (!disposing || _isDisposed)
            {
                base.Dispose(disposing);
                return;
            }
            _isDisposed = true;
            try
            {
                try
                {
                    Flush(flushToDisk: true);
                }
                finally
                {
                    base.Dispose(disposing);
                }
                ReplaceTarget();
            }
            catch
            {
                File.Delete(_tempPath);
                throw;
            }
        }

        private void ReplaceTarget()
        {
            if (_fileAttributes is not { } fileAttributes)
            {
                File.Move(_tempPath, _targetPath, overwrite: true);
                return;
            }
            // Windows refuses to replace a read-only file
            if (File.Exists(_targetPath))
            {
                FileAttributes currentAttributes = File.GetAttributes(_targetPath);
                if (currentAttributes.HasFlag(FileAttributes.ReadOnly))
                    File.SetAttributes(_targetPath, currentAttributes & ~FileAttributes.ReadOnly);
            }
            File.Move(_tempPath, _targetPath, overwrite: true);
            File.SetAttributes(_targetPath, fileAttributes);
        }
    }
}
