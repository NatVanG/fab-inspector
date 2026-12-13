namespace Ric.Core
{
    /// <summary>
    /// Provides access to the files and paths used during an inspection.
    /// </summary>
    public interface IFileSystem
    {
        string RootPath { get; }
        string GetRelativePath(string fullPath);
        bool FileExists(string path);
        bool DirectoryExists(string path);
        byte[] ReadAllBytes(string path);
        string ReadAllText(string path);
        void WriteAllText(string path, string contents);
        IEnumerable<string> GetFiles(string path, string searchPattern, SearchOption searchOption);
        IEnumerable<string> GetFiles(string path);
        IEnumerable<string> GetDirectories(string path);
        string GetFileName(string path);
        string GetDirectoryName(string path);
        string GetExtension(string path);
        string PathCombine(params string[] paths);
        long GetFileSize(string path);
        string GetFileNameWithoutExtension(string path);
    }
}
