$ErrorActionPreference = 'Stop'
$stableTag = '^v(\d+\.\d+\.\d+)$'
$atHead = git tag --points-at HEAD
if ($LASTEXITCODE) { throw 'Unable to read tags at HEAD.' }
$existing = $atHead | Where-Object { $_ -cmatch $stableTag } |
    ForEach-Object { [version]$_.Substring(1) } | Sort-Object -Descending | Select-Object -First 1
if ($existing) { return $existing.ToString(3) }

[xml]$project = Get-Content UmamusumeExplorer/UmamusumeExplorer.csproj -Raw
$baseline = [version]$project.Project.PropertyGroup.FileVersion
$tags = git tag --list 'v*'
if ($LASTEXITCODE) { throw 'Unable to read version tags.' }
foreach ($tag in $tags) {
    if ($tag -cmatch $stableTag) {
        $version = [version]$Matches[1]
        if ($version -gt $baseline) { $baseline = $version }
    }
}
return "$($baseline.Major).$($baseline.Minor).$($baseline.Build + 1)"
