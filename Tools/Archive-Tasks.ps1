#requires -Version 5.1
[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateRange(1,1000)][int]$Threshold = 3,
    [string]$Board = ''
)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Board)) { $Board = Join-Path $PSScriptRoot '../TASKS.md' }
$path = (Resolve-Path -LiteralPath $Board).ProviderPath
$root = Split-Path -Parent $path
$utf8 = [Text.UTF8Encoding]::new($false, $true)
$original = [IO.File]::ReadAllText($path,$utf8)
$nl = if ($original.Contains("`r`n")) { "`r`n" } else { "`n" }
$sections = [regex]::Split($original,'(?m)(?=^## )')
$table = @($sections | Where-Object { $_ -match '^## Hàng việc\r?\n' })
$journal = @($sections | Where-Object { $_ -match '^## Nhật ký\r?\n' })
if ($table.Count -ne 1 -or $journal.Count -ne 1) { throw 'Unexpected TASKS.md headings' }
$taskIdPattern = '(?=[A-Z0-9-]*[0-9])[A-Z]+(?:-[A-Z0-9]+)+'
$rowPattern = '(?m)^\|[ \t]*(' + $taskIdPattern + ')[ \t]*\|[ \t]*([^|\r\n]+)\|[^\r\n]*\|[ \t]*(?:\r?\n|$)'
$journalPattern = '^- \d{4}-\d\d-\d\d\s[^|\r\n]*\|\s*(' + $taskIdPattern + ')\s*\|'
$rows = [regex]::Matches($table[0],$rowPattern)
$seen = @{}
$done = [ordered]@{}
foreach ($row in $rows) {
    $id = $row.Groups[1].Value
    if ($seen.ContainsKey($id)) { throw "Duplicate task $id" }
    $seen[$id] = $true
    if ($row.Groups[2].Value.Trim() -ceq 'DONE') { $done[$id] = $row.Value }
}
if ($done.Count -lt $Threshold) { Write-Output "DONE $($done.Count)/$Threshold"; return }
$newTable = $table[0]
foreach ($line in $done.Values) { $newTable = $newTable.Replace($line,'') }
$keep = [Text.StringBuilder]::new()
$history = [Text.StringBuilder]::new()
# Only move entire dated entries whose ID column matches. Mentions in prose stay put.
foreach ($entry in [regex]::Split($journal[0],'(?m)(?=^- )')) {
    if ($entry -cmatch $journalPattern -and $done.Contains($Matches[1])) {
        [void]$history.Append($entry)
    } else { [void]$keep.Append($entry) }
}
$next = $original.Replace($table[0],$newTable).Replace($journal[0],$keep.ToString()).TrimEnd() + $nl
$payload = @('# HaremSeeker Lite · Archive','','| ID | Trạng thái | Phạm vi và điều kiện nghiệm thu |','|---|---|---|',(-join $done.Values).TrimEnd(),'','## Nhật ký','',$history.ToString()) -join $nl
$hash = (Get-FileHash -InputStream ([IO.MemoryStream]::new($utf8.GetBytes($payload)))).Hash.Substring(0,12)
$dir = Join-Path $root 'Archive'
$target = Join-Path $dir ("{0}-{1}.md" -f @($done.Keys)[0],$hash)
if (!$PSCmdlet.ShouldProcess($path,"Move $($done.Keys -join ', ') to $target")) { return }
$tmp = "$path.$([guid]::NewGuid()).tmp"
$stage = "$tmp.archive"
$guard = [IO.File]::Open($path,'Open','Read',([IO.FileShare]::Read -bor [IO.FileShare]::Delete))
try {
    if ([IO.File]::ReadAllText($path,$utf8) -cne $original) { throw 'Board changed. Retry later.' }
    [void][IO.Directory]::CreateDirectory($dir)
    if (![IO.File]::Exists($target)) {
        [IO.File]::WriteAllText($stage,$payload,$utf8)
        [IO.File]::Move($stage,$target)
    }
    if ([IO.File]::ReadAllText($target,$utf8) -cne $payload) { throw 'Archive verification failed' }
    [IO.File]::WriteAllText($tmp,$next,$utf8)
    $guard.Dispose()
    if ([IO.File]::ReadAllText($path,$utf8) -cne $original) { throw 'Board changed. Retry later.' }
    [IO.File]::Replace($tmp,$path,[NullString]::Value)
    Write-Output "Archived $($done.Keys -join ', ') to $target"
} finally {
    $guard.Dispose()
    foreach ($file in @($tmp,$stage)) { if ([IO.File]::Exists($file)) { [IO.File]::Delete($file) } }
}
