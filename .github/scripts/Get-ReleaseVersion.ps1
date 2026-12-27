param(
    [Parameter(Mandatory)][ValidateSet('major', 'minor', 'patch')][string]$Bump,
    [Parameter(Mandatory)][ValidateSet('none', 'alpha', 'beta', 'rc')][string]$Channel
)

$ErrorActionPreference = 'Stop'
$tags = @(git tag --list)
if ($LASTEXITCODE) { throw 'Could not read release tags.' }

$stable = $tags | Where-Object { $_ -cmatch '^\d+\.\d+\.\d+$' } |
    ForEach-Object { [version]$_ } | Sort-Object -Descending | Select-Object -First 1
if (!$stable) { throw 'No stable tag found. Check out the full repository history.' }

$next = switch ($Bump) {
    'major' { "$($stable.Major + 1).0.0" }
    'minor' { "$($stable.Major).$($stable.Minor + 1).0" }
    'patch' { "$($stable.Major).$($stable.Minor).$($stable.Build + 1)" }
}
if ($Channel -ne 'none') {
    $prefix = "$next-$Channel."
    $highest = 0
    foreach ($tag in $tags) {
        if ($tag -cmatch ('^' + [regex]::Escape($prefix) + '([1-9]\d*)$')) {
            $highest = [Math]::Max($highest, [int]$Matches[1])
        }
    }
    $next = $prefix + ($highest + 1)
}
if ($tags -contains $next) { throw "Tag $next already exists." }
$next
