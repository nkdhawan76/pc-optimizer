using System;
using System.Collections.Generic;
using System.IO;

namespace PCOptimizer.Core.Helpers
{
    /// <summary>
    /// Enforces strict path normalization and protected-folder exclusions so personal user data,
    /// browser credentials, and critical Windows system directories are never deleted.
    /// </summary>
    public static class ProtectedPathGuard
    {
        private static readonly string[] ProtectedBrowserFiles =
        {
            "login data",
            "cookies",
            "web data",
            "history",
            "bookmarks",
            "places.sqlite",
            "key4.db",
            "logins.json",
            "cookies.sqlite"
        };

        public static bool IsProtectedPath(string candidatePath)
        {
            if (string.IsNullOrWhiteSpace(candidatePath))
            {
                return true;
            }

            string normalized;
            try
            {
                normalized = Path.GetFullPath(candidatePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return true;
            }

            string fileName = Path.GetFileName(normalized).ToLowerInvariant();
            for (int i = 0; i < ProtectedBrowserFiles.Length; i++)
            {
                if (fileName == ProtectedBrowserFiles[i])
                {
                    return true;
                }
            }

            IList<string> protectedRoots = GetProtectedRoots();
            for (int i = 0; i < protectedRoots.Count; i++)
            {
                string root = protectedRoots[i];
                if (string.Equals(normalized, root, StringComparison.OrdinalIgnoreCase) ||
                    normalized.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsReparsePoint(string path)
        {
            try
            {
                if (File.Exists(path) || Directory.Exists(path))
                {
                    FileAttributes attrs = File.GetAttributes(path);
                    return (attrs & FileAttributes.ReparsePoint) != 0;
                }
            }
            catch
            {
                return true;
            }

            return false;
        }

        private static IList<string> GetProtectedRoots()
        {
            List<string> roots = new List<string>();
            AddSpecialFolder(roots, Environment.SpecialFolder.MyDocuments);
            AddSpecialFolder(roots, Environment.SpecialFolder.Desktop);
            AddSpecialFolder(roots, Environment.SpecialFolder.DesktopDirectory);
            AddSpecialFolder(roots, Environment.SpecialFolder.MyPictures);
            AddSpecialFolder(roots, Environment.SpecialFolder.MyVideos);
            AddSpecialFolder(roots, Environment.SpecialFolder.MyMusic);
            AddSpecialFolder(roots, Environment.SpecialFolder.System);
            AddSpecialFolder(roots, Environment.SpecialFolder.SystemX86);
            AddSpecialFolder(roots, Environment.SpecialFolder.ProgramFiles);
            AddSpecialFolder(roots, Environment.SpecialFolder.ProgramFilesX86);

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                roots.Add(Path.Combine(userProfile, "Downloads"));
            }

            return roots;
        }

        private static void AddSpecialFolder(IList<string> list, Environment.SpecialFolder folder)
        {
            string path = Environment.GetFolderPath(folder);
            if (!string.IsNullOrWhiteSpace(path))
            {
                list.Add(Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            }
        }
    }
}
