using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Storage
{
    public sealed class DiskAnalyzerService : IDiskAnalyzerService
    {
        private readonly IAppLogger _logger;

        public DiskAnalyzerService(IAppLogger logger)
        {
            if (logger == null) throw new ArgumentNullException("logger");
            _logger = logger;
        }

        public Task<DiskAnalysisReport> AnalyzeFoldersAndLargeFilesAsync(
            string rootPath,
            long largeFileThresholdBytes,
            IProgress<string> progress,
            CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                if (string.IsNullOrWhiteSpace(rootPath) || !Directory.Exists(rootPath))
                {
                    throw new DirectoryNotFoundException("Target path does not exist: " + rootPath);
                }

                List<FolderSizeItem> topFolders = new List<FolderSizeItem>();
                List<LargeFileItem> largeFiles = new List<LargeFileItem>();
                bool cancelled = false;

                try
                {
                    string[] immediateDirs = Directory.GetDirectories(rootPath);
                    for (int i = 0; i < immediateDirs.Length; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        string subDir = immediateDirs[i];
                        if (ProtectedPathGuard.IsReparsePoint(subDir)) continue;

                        if (progress != null) progress.Report("Analyzing " + subDir + "...");

                        long dirBytes = 0;
                        int dirFiles = 0;
                        AccumulateDirectory(subDir, largeFileThresholdBytes, ref dirBytes, ref dirFiles, largeFiles, cancellationToken);

                        topFolders.Add(new FolderSizeItem
                        {
                            FolderPath = subDir,
                            SizeBytes = dirBytes,
                            FileCount = dirFiles
                        });
                    }
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }

                topFolders.Sort(delegate(FolderSizeItem a, FolderSizeItem b)
                {
                    return b.SizeBytes.CompareTo(a.SizeBytes);
                });

                largeFiles.Sort(delegate(LargeFileItem a, LargeFileItem b)
                {
                    return b.SizeBytes.CompareTo(a.SizeBytes);
                });
                if (largeFiles.Count > 100)
                {
                    largeFiles.RemoveRange(100, largeFiles.Count - 100);
                }

                _logger.Info("DiskAnalyzer", string.Format("Analyzed '{0}': {1} folders, {2} large files.", rootPath, topFolders.Count, largeFiles.Count));

                return new DiskAnalysisReport
                {
                    TargetRoot = rootPath,
                    TopFolders = topFolders,
                    LargeFiles = largeFiles,
                    DuplicateGroups = new List<DuplicateGroupItem>(),
                    WasCancelled = cancelled
                };
            }, cancellationToken);
        }

        public Task<IList<DuplicateGroupItem>> FindDuplicateFilesAsync(
            string rootPath,
            long minimumFileSizeBytes,
            IProgress<string> progress,
            CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew<IList<DuplicateGroupItem>>(delegate
            {
                if (string.IsNullOrWhiteSpace(rootPath) || !Directory.Exists(rootPath))
                {
                    throw new DirectoryNotFoundException("Target path does not exist: " + rootPath);
                }

                Dictionary<long, List<string>> sizeBuckets = new Dictionary<long, List<string>>();
                List<DuplicateGroupItem> duplicates = new List<DuplicateGroupItem>();

                try
                {
                    if (progress != null) progress.Report("Indexing file sizes in " + rootPath + "...");
                    CollectSizeBuckets(rootPath, minimumFileSizeBytes, sizeBuckets, cancellationToken);

                    Dictionary<string, List<string>> hashBuckets = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                    foreach (KeyValuePair<long, List<string>> pair in sizeBuckets)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (pair.Value.Count < 2) continue;

                        if (progress != null) progress.Report("Hashing " + pair.Value.Count + " size-matched files...");
                        for (int i = 0; i < pair.Value.Count; i++)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            string path = pair.Value[i];
                            string hash = ComputeSha256Safe(path);
                            if (hash == null) continue;

                            List<string> group;
                            if (!hashBuckets.TryGetValue(hash, out group))
                            {
                                group = new List<string>();
                                hashBuckets[hash] = group;
                            }
                            group.Add(path);
                        }
                    }

                    foreach (KeyValuePair<string, List<string>> pair in hashBuckets)
                    {
                        if (pair.Value.Count >= 2)
                        {
                            long size = new FileInfo(pair.Value[0]).Length;
                            duplicates.Add(new DuplicateGroupItem
                            {
                                Sha256Hash = pair.Key,
                                FileSizeBytes = size,
                                FilePaths = pair.Value
                            });
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // Return partial results on cancellation.
                }

                duplicates.Sort(delegate(DuplicateGroupItem a, DuplicateGroupItem b)
                {
                    return (b.FileSizeBytes * b.FilePaths.Count).CompareTo(a.FileSizeBytes * a.FilePaths.Count);
                });

                _logger.Info("DiskAnalyzer", string.Format("Duplicate scan on '{0}' found {1} duplicate groups.", rootPath, duplicates.Count));
                return duplicates;
            }, cancellationToken);
        }

        private static void AccumulateDirectory(
            string directory,
            long largeThreshold,
            ref long totalBytes,
            ref int totalFiles,
            IList<LargeFileItem> largeFiles,
            CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                string[] files = Directory.GetFiles(directory);
                for (int i = 0; i < files.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        FileInfo fi = new FileInfo(files[i]);
                        totalBytes += fi.Length;
                        totalFiles++;
                        if (fi.Length >= largeThreshold)
                        {
                            largeFiles.Add(new LargeFileItem
                            {
                                FullPath = fi.FullName,
                                SizeBytes = fi.Length,
                                LastModifiedUtc = fi.LastWriteTimeUtc
                            });
                        }
                    }
                    catch
                    {
                        // Skip inaccessible file.
                    }
                }
            }
            catch
            {
                // Skip inaccessible directory.
            }

            try
            {
                string[] subs = Directory.GetDirectories(directory);
                for (int i = 0; i < subs.Length; i++)
                {
                    if (ProtectedPathGuard.IsReparsePoint(subs[i])) continue;
                    AccumulateDirectory(subs[i], largeThreshold, ref totalBytes, ref totalFiles, largeFiles, ct);
                }
            }
            catch
            {
                // Skip inaccessible subdirectories.
            }
        }

        private static void CollectSizeBuckets(
            string directory,
            long minBytes,
            Dictionary<long, List<string>> buckets,
            CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (ProtectedPathGuard.IsProtectedPath(directory) || ProtectedPathGuard.IsReparsePoint(directory)) return;

            try
            {
                string[] files = Directory.GetFiles(directory);
                for (int i = 0; i < files.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        FileInfo fi = new FileInfo(files[i]);
                        if (fi.Length < minBytes) continue;

                        List<string> list;
                        if (!buckets.TryGetValue(fi.Length, out list))
                        {
                            list = new List<string>();
                            buckets[fi.Length] = list;
                        }
                        list.Add(fi.FullName);
                    }
                    catch
                    {
                        // Skip inaccessible file.
                    }
                }
            }
            catch
            {
                // Skip inaccessible folder.
            }

            try
            {
                string[] subs = Directory.GetDirectories(directory);
                for (int i = 0; i < subs.Length; i++)
                {
                    CollectSizeBuckets(subs[i], minBytes, buckets, ct);
                }
            }
            catch
            {
                // Skip inaccessible subfolders.
            }
        }

        private static string ComputeSha256Safe(string filePath)
        {
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder(hash.Length * 2);
                    for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                    return sb.ToString();
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
