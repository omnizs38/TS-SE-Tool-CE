param(
    [Parameter(Mandatory = $true)][string[]]$Path,
    [Parameter(Mandatory = $true)][string]$ApiKey,
    [string]$OutputFile
)

$ErrorActionPreference = 'Stop'
$headers = @{ 'x-apikey' = $ApiKey }
$lines = @()

foreach ($file in $Path) {
    $item = Get-Item -LiteralPath $file
    $uploadUrl = 'https://www.virustotal.com/api/v3/files'

    if ($item.Length -gt 32MB) {
        $uploadUrl = (Invoke-RestMethod -Method Get -Uri 'https://www.virustotal.com/api/v3/files/upload_url' -Headers $headers).data
    }

    $response = curl.exe -s -S --retry 3 --retry-delay 20 -X POST $uploadUrl -H "x-apikey: $ApiKey" -F "file=@$($item.FullName)"
    $analysis = $response | ConvertFrom-Json

    if (-not $analysis.data.id) {
        throw "VirusTotal upload failed for $($item.Name): $response"
    }

    $analysisId = $analysis.data.id
    $sha256 = $null
    $stats = $null

    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        Start-Sleep -Seconds 20

        try {
            $result = Invoke-RestMethod -Method Get -Uri "https://www.virustotal.com/api/v3/analyses/$analysisId" -Headers $headers
        }
        catch {
            continue
        }

        if ($result.data.attributes.status -eq 'completed') {
            $sha256 = $result.meta.file_info.sha256
            $stats = $result.data.attributes.stats
            break
        }
    }

    if (-not $sha256) {
        throw "VirusTotal analysis timed out for $($item.Name)"
    }

    $report = "https://www.virustotal.com/gui/file/$sha256"
    $detected = [int]$stats.malicious + [int]$stats.suspicious
    $total = $detected + [int]$stats.undetected

    $lines += ('- `{0}` - [{1}/{2}]({3})' -f $item.Name, $detected, $total, $report)
}

$text = $lines -join "`r`n"

if ($OutputFile) {
    Add-Content -Path $OutputFile -Value $text
}

Write-Output $text
