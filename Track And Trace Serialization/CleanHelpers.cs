using System;
using System.IO;

public static class CleanupHelper
{
    /// <summary>
    /// Xóa file cũ hơn số ngày chỉ định (tính theo ngày sửa cuối),
    /// và xóa các thư mục con cũ đã rỗng. Không xóa thư mục gốc.
    /// </summary>
    /// <param name="rootPath">Thư mục cần dọn</param>
    /// <param name="days">Số ngày giữ lại</param>
    /// <param name="dryRun">true: chỉ in ra, không xóa thật</param>
    public static void DeleteOldItems(string rootPath, int days = 7, bool dryRun = false)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
            throw new ArgumentException("Đường dẫn rỗng.", nameof(rootPath));
        if (days < 0)
            throw new ArgumentOutOfRangeException(nameof(days));

        var root = new DirectoryInfo(rootPath);
        if (!root.Exists)
            throw new DirectoryNotFoundException(rootPath);

        // Chặn xóa nhầm cả ổ đĩa (C:\, D:\ ...)
        if (root.Parent == null)
            throw new InvalidOperationException("Không cho phép dọn thư mục gốc của ổ đĩa.");

        DateTime cutoff = DateTime.UtcNow.AddDays(-days);
        CleanDirectory(root, cutoff, dryRun);
    }

    // Trả về true nếu thư mục rỗng sau khi dọn
    private static bool CleanDirectory(DirectoryInfo dir, DateTime cutoff, bool dryRun)
    {
        bool isEmpty = true;

        try
        {
            foreach (FileInfo file in dir.GetFiles())
            {
                if (file.LastWriteTimeUtc >= cutoff)
                {
                    isEmpty = false;
                    continue;
                }

                try
                {
                    Console.WriteLine("Xóa file: " + file.FullName);
                    if (!dryRun)
                    {
                        if (file.IsReadOnly) file.IsReadOnly = false;
                        file.Delete();
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    isEmpty = false; // file đang bị khóa hoặc không có quyền
                    Console.WriteLine($"Lỗi: {file.FullName} - {ex.Message}");
                }
            }

            foreach (DirectoryInfo sub in dir.GetDirectories())
            {
                // Bỏ qua junction/symlink để không xóa lan ra ngoài
                if ((sub.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    isEmpty = false;
                    continue;
                }

                // Lấy thời gian TRƯỚC khi dọn, vì xóa file sẽ làm đổi ngày sửa thư mục
                DateTime subTime = sub.LastWriteTimeUtc;
                bool subEmpty = CleanDirectory(sub, cutoff, dryRun);

                if (!subEmpty || subTime >= cutoff)
                {
                    isEmpty = false;
                    continue;
                }

                try
                {
                    Console.WriteLine("Xóa folder: " + sub.FullName);
                    if (!dryRun) sub.Delete(); // chỉ xóa được khi rỗng
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    isEmpty = false;
                    Console.WriteLine($"Lỗi: {sub.FullName} - {ex.Message}");
                }
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            isEmpty = false;
            Console.WriteLine($"Không đọc được: {dir.FullName} - {ex.Message}");
        }

        return isEmpty;
    }
}