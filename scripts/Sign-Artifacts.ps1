<#
.SYNOPSIS
    Signs PC Optimizer binaries and installers using Windows SDK SignTool (SHA-256 + RFC 3161 timestamp)
    and verifies every signature after signing.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]]$Files,

    [string]$PfxPath = $env:SIGNING_PFX_PATH,
    [SecureString]$PfxPassword,
    [string]$CertThumbprint = $env:SIGNING_CERT_THUMBPRINT,
    [string]$TimestampUrl = $(if ($env:TIMESTAMP_URL) { $env:TIMESTAMP_URL } else { "http://timestamp.digicert.com" }),
    [string]$Description = "PC Optimizer"
)

$ErrorActionPreference = "Stop"

function Find-SignTool {
    $cmd = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $sdkRoot = "${env:ProgramFiles(x86)}\Windows Kits\10\bin"
    if (Test-Path $sdkRoot) {
        $found = Get-ChildItem $sdkRoot -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match "\\x64\\signtool\.exe$" } |
            Sort-Object FullName -Descending |
            Select-Object -First 1
        if ($found) { return $found.FullName }
    }

    throw "Windows SDK signtool.exe not found."
}

$signTool = Find-SignTool
Write-Output "Using SignTool: $signTool"

foreach ($file in $Files) {
    if (-not (Test-Path $file)) {
        throw "Target file not found: $file"
    }

    $signArgs = @("sign", "/fd", "SHA256", "/tr", $TimestampUrl, "/td", "SHA256", "/d", $Description)
    if ($CertThumbprint) {
        $signArgs += @("/sha1", $CertThumbprint, "/sm")
    }
    elseif ($PfxPath) {
        $signArgs += @("/f", $PfxPath)
        $bstr = [IntPtr]::Zero
        $plainSecret = $env:SIGNING_CERT_PASSWORD
        try {
            if ($PfxPassword) {
                $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($PfxPassword)
                $plainSecret = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
            }
            if ($plainSecret) {
                $signArgs += @("/p", $plainSecret)
            }
        }
        finally {
            if ($bstr -ne [IntPtr]::Zero) {
                [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
            }
        }
    }
    else {
        throw "No signing certificate configured. Provide SIGNING_CERT_THUMBPRINT or SIGNING_PFX_PATH."
    }

    $signArgs += $file
    & $signTool @signArgs
    if ($LASTEXITCODE -ne 0) {
        throw "SignTool sign failed for $file (exit code $LASTEXITCODE)."
    }

    & $signTool verify /pa /v $file
    if ($LASTEXITCODE -ne 0) {
        throw "SignTool signature verification failed for $file (exit code $LASTEXITCODE)."
    }

    Write-Output "Signed and verified: $file"
}
