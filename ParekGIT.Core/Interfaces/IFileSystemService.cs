namespace ParekGIT.Core.Interfaces
{
	public interface IFileSystemService
	{
		// Exist
		bool FileExists(string path);
		bool DirectoryExists(string path);

		// Create
		Task CreateDirectoryAsync(string path);

		// Read
		Task<string> ReadAllTextAsync(string path);
		Task<string[]> ReadAllLinesAsync(string path);
		Task<byte[]> ReadBytesAsync(string path, int maxCount);

		// Write
		Task WriteAllTextAsync(string path, string content);
		Task WriteAllTextAtomicAsync(string path, string content);
		Task AppendAllTextAsync(string path, string content);

		// Getters
		Task<IEnumerable<string>> GetFileSystemEntriesAsync(string path, string searchPattern, SearchOption searchOption);
		Task<IEnumerable<string>> EnumerateFilesAsync(string dir, string pattern);
		Task<long> GetFileSizeAsync(string path);
		Task<DateTime> GetDirectoryLastAccessTimeUtcAsync(string path);

		// Delete/RecycleBin
		Task MoveDirectoryToRecycleBinAsync(string path);
		Task DeleteFileAsync(string path);
	}
}
