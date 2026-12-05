using System;
using System.Collections.Generic;
using System.Text;

// Shared/Options/OnBaseOptions.cs
namespace Shared.Options;

public sealed class OnBaseOptions
{
    public string UploadHandlerUrl { get; set; } = string.Empty;      // "OnBase-UploadHandlerURL"
    public string DownloadHandlerUrl { get; set; } = string.Empty;    // "OnBase-DownloadHandlerURL"
    public bool InterfaceTesting { get; set; } = false;               // "OnBase-InterfaceTesting"

    // File processing/archival paths
    public string ImportLocalPath { get; set; } = string.Empty;       // "OnBaseDocUpload-ImportLocalPath"
    public string ImportArchivePath { get; set; } = string.Empty;     // "OnBaseDocUpload-ImportLocalPathArchive"
    public string FileWildcard { get; set; } = "*.*";                 // "OnBaseDocUpload-FileWildcardEXT"

    // Optional: location to drop temp XML if you still want filesystem staging
    public string? XmlTempDirectory { get; set; }                     // "OnBase-UploadDocumentXMLLocalPath"
    public bool UseFileSystemStaging { get; set; } = false;           // if true, we write XML to disk before POST

    // Networking
    public TimeSpan HttpTimeout { get; set; } = TimeSpan.FromSeconds(100);

    // Retry policy (transient faults)
    public int RetryCount { get; set; } = 3;
    public double RetryBackoffSeconds { get; set; } = 2.0;
}
