param([switch]$Apply)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function Read-SourceText([string]$Path) {
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $offset = 0
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        $encoding = [System.Text.UTF8Encoding]::new($true)
        $offset = 3
    } elseif ($bytes.Length -ge 2 -and $bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) {
        $encoding = [System.Text.Encoding]::Unicode
        $offset = 2
    } elseif ($bytes.Length -ge 2 -and $bytes[0] -eq 0xFE -and $bytes[1] -eq 0xFF) {
        $encoding = [System.Text.Encoding]::BigEndianUnicode
        $offset = 2
    } else {
        $encoding = [System.Text.UTF8Encoding]::new($false)
    }
    return [pscustomobject]@{ Text = $encoding.GetString($bytes, $offset, $bytes.Length - $offset); Encoding = $encoding }
}

function Write-SourceText([string]$Path, [string]$Text, [System.Text.Encoding]$Encoding) {
    [System.IO.File]::WriteAllText($Path, $Text, $Encoding)
}

function Mask-NonCode([string]$Text) {
    $chars = $Text.ToCharArray()
    $length = $chars.Length
    $i = 0
    while ($i -lt $length) {
        if ($chars[$i] -eq '/' -and $i + 1 -lt $length -and $chars[$i + 1] -eq '/') {
            $end = $i + 2
            while ($end -lt $length -and $chars[$end] -ne "`r" -and $chars[$end] -ne "`n") { $end++ }
            for ($j = $i; $j -lt $end; $j++) { $chars[$j] = ' ' }
            $i = $end
            continue
        }
        if ($chars[$i] -eq '/' -and $i + 1 -lt $length -and $chars[$i + 1] -eq '*') {
            $close = $Text.IndexOf('*/', $i + 2, [System.StringComparison]::Ordinal)
            if ($close -lt 0) { throw 'Unterminated block comment.' }
            $end = $close + 2
            for ($j = $i; $j -lt $end; $j++) { if ($chars[$j] -ne "`r" -and $chars[$j] -ne "`n") { $chars[$j] = ' ' } }
            $i = $end
            continue
        }
        if ($chars[$i] -eq '"') {
            $quoteCount = 1
            while ($i + $quoteCount -lt $length -and $chars[$i + $quoteCount] -eq '"') { $quoteCount++ }
            if ($quoteCount -ge 3) {
                $delimiter = '"' * $quoteCount
                $close = $Text.IndexOf($delimiter, $i + $quoteCount, [System.StringComparison]::Ordinal)
                if ($close -lt 0) { throw 'Unterminated raw string literal.' }
                $end = $close + $quoteCount
                for ($j = $i; $j -lt $end; $j++) { if ($chars[$j] -ne "`r" -and $chars[$j] -ne "`n") { $chars[$j] = ' ' } }
                $i = $end
                continue
            }
            $verbatim = ($i -gt 0 -and $chars[$i - 1] -eq '@') -or ($i -gt 1 -and $chars[$i - 1] -eq '$' -and $chars[$i - 2] -eq '@')
            $end = $i + 1
            while ($end -lt $length) {
                if ($verbatim -and $chars[$end] -eq '"' -and $end + 1 -lt $length -and $chars[$end + 1] -eq '"') { $end += 2; continue }
                if ($chars[$end] -eq '"') { $end++; break }
                if (-not $verbatim -and $chars[$end] -eq '\') { $end += 2; continue }
                $end++
            }
            if ($end -gt $length) { throw 'Unterminated string literal.' }
            for ($j = $i; $j -lt [Math]::Min($end, $length); $j++) { if ($chars[$j] -ne "`r" -and $chars[$j] -ne "`n") { $chars[$j] = ' ' } }
            $i = $end
            continue
        }
        if ($chars[$i] -eq "'") {
            $end = $i + 1
            while ($end -lt $length) {
                if ($chars[$end] -eq '\') { $end += 2; continue }
                if ($chars[$end] -eq "'") { $end++; break }
                $end++
            }
            for ($j = $i; $j -lt [Math]::Min($end, $length); $j++) { if ($chars[$j] -ne "`r" -and $chars[$j] -ne "`n") { $chars[$j] = ' ' } }
            $i = $end
            continue
        }
        $i++
    }
    return -join $chars
}

function Get-TypeEnd([string]$Masked, [int]$Start, [int]$BaseDepth) {
    $depth = $BaseDepth
    $opened = $false
    for ($i = $Start; $i -lt $Masked.Length; $i++) {
        $c = $Masked[$i]
        if ($c -eq '{') {
            if (-not $opened -and $depth -eq $BaseDepth) { $opened = $true }
            $depth++
        } elseif ($c -eq '}') {
            $depth--
            if ($opened -and $depth -eq $BaseDepth) { return ($i + 1) }
        } elseif ($c -eq ';' -and -not $opened -and $depth -eq $BaseDepth) {
            return ($i + 1)
        }
    }
    throw 'Unable to find the end of a top-level type declaration.'
}

function Get-PreambleStart([string[]]$Lines, [int[]]$LineStarts, [int]$DeclarationLine) {
    $startLine = $DeclarationLine
    $seenTrivia = $false
    $insideAttribute = $false
    for ($i = $DeclarationLine - 1; $i -ge 0; $i--) {
        $trim = $Lines[$i].Trim()
        if ([string]::IsNullOrWhiteSpace($trim)) {
            if ($seenTrivia) { $startLine = $i; continue }
            continue
        }
        $isComment = $trim.StartsWith('///') -or $trim.StartsWith('//') -or $trim.StartsWith('/*') -or $trim.StartsWith('*') -or $trim.StartsWith('*/')
        $isDirective = $trim.StartsWith('#')
        $hasCloseBracket = $trim.Contains(']')
        $hasOpenBracket = $trim.Contains('[')
        if ($insideAttribute -or $isComment -or $isDirective -or $trim.StartsWith('[') -or ($hasCloseBracket -and -not $hasOpenBracket)) {
            $startLine = $i
            $seenTrivia = $true
            if ($hasCloseBracket -and -not $hasOpenBracket) { $insideAttribute = $true }
            if ($hasOpenBracket) { $insideAttribute = $false }
            continue
        }
        break
    }
    return $LineStarts[$startLine]
}

$projects = @('Gears\Gears.csproj', 'GearsUI\GearsUI.csproj', 'GearsAddOn\GearsAddOn.csproj')
$sourcePaths = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$sourceProjects = @{}
foreach ($projectRelative in $projects) {
    $projectPath = Join-Path $root $projectRelative
    $projectDirectory = Split-Path -Parent $projectPath
    $projectText = Read-SourceText $projectPath
    foreach ($match in [regex]::Matches($projectText.Text, '<Compile\s+Include="(?<path>[^"]+)"\s*/>')) {
        $include = [System.Net.WebUtility]::HtmlDecode($match.Groups['path'].Value)
        $source = [System.IO.Path]::GetFullPath((Join-Path $projectDirectory $include))
        if (-not [System.IO.File]::Exists($source)) { continue }
        if ($source -match '\.Designer\.cs$|\\(bin|obj|UnitTests)\\') { continue }
        if ($source -match '\\NodePropertiesFactory\.cs$') { continue }
        [void]$sourcePaths.Add($source)
        if (-not $sourceProjects.ContainsKey($source)) { $sourceProjects[$source] = [System.Collections.Generic.List[string]]::new() }
        $sourceProjects[$source].Add($projectRelative)
    }
}

$declarationRegex = [regex]::new('^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|abstract|sealed|static|partial|readonly|ref|file|unsafe|new)\s+)*(?<keyword>class|struct|interface|enum|record|delegate)(?:\s+(?:class|struct))?\s+(?<name>@?[A-Za-z_]\w*)')
$candidates = [System.Collections.Generic.List[object]]::new()
$namespaceSkipped = [System.Collections.Generic.List[string]]::new()
foreach ($path in $sourcePaths) {
    $sourceData = Read-SourceText $path
    $text = $sourceData.Text
    $masked = Mask-NonCode $text
    $namespaceMatches = [regex]::Matches($masked, '\bnamespace\s+[A-Za-z_][A-Za-z0-9_.]*\s*(?<term>[;{])')
    if ($namespaceMatches.Count -gt 1) { $namespaceSkipped.Add($path); continue }
    $baseDepth = 0
    if ($namespaceMatches.Count -eq 1 -and $namespaceMatches[0].Groups['term'].Value -eq '{') { $baseDepth = 1 }

    $lineStartsList = [System.Collections.Generic.List[int]]::new()
    $lineStartsList.Add(0)
    for ($i = 0; $i -lt $text.Length; $i++) { if ($text[$i] -eq "`n" -and $i + 1 -lt $text.Length) { $lineStartsList.Add($i + 1) } }
    $lineStarts = $lineStartsList.ToArray()
    $lines = [System.Collections.Generic.List[string]]::new()
    $lineMasks = [System.Collections.Generic.List[string]]::new()
    for ($i = 0; $i -lt $lineStarts.Length; $i++) {
        $end = if ($i + 1 -lt $lineStarts.Length) { $lineStarts[$i + 1] } else { $text.Length }
        $length = $end - $lineStarts[$i]
        $lines.Add($text.Substring($lineStarts[$i], $length).TrimEnd([char[]]@("`r", "`n")))
        $lineMasks.Add($masked.Substring($lineStarts[$i], $length).TrimEnd([char[]]@("`r", "`n")))
    }

    $depth = 0
    $types = [System.Collections.Generic.List[object]]::new()
    for ($lineIndex = 0; $lineIndex -lt $lineStarts.Length; $lineIndex++) {
        $lineMask = $lineMasks[$lineIndex]
        $declaration = $declarationRegex.Match($lineMask)
        if ($depth -eq $baseDepth -and $declaration.Success) {
            $name = $declaration.Groups['name'].Value.TrimStart('@')
            $keywordOffset = $lineStarts[$lineIndex] + $declaration.Groups['keyword'].Index
            $endOffset = Get-TypeEnd $masked $keywordOffset $baseDepth
            $preambleOffset = Get-PreambleStart $lines.ToArray() $lineStarts $lineIndex
            $types.Add([pscustomobject]@{ Name = $name; Start = $preambleOffset; Keyword = $keywordOffset; End = $endOffset; Line = $lineIndex })
        }
        $lineStart = $lineStarts[$lineIndex]
        $lineEnd = if ($lineIndex + 1 -lt $lineStarts.Length) { $lineStarts[$lineIndex + 1] } else { $text.Length }
        for ($i = $lineStart; $i -lt $lineEnd; $i++) {
            if ($masked[$i] -eq '{') { $depth++ }
            elseif ($masked[$i] -eq '}') { $depth-- }
        }
    }
    if ($types.Count -lt 2) { continue }

    $namespaceClose = $text.Length
    if ($baseDepth -eq 1) {
        $depth = 0
        for ($i = 0; $i -lt $masked.Length; $i++) {
            if ($masked[$i] -eq '{') { $depth++ }
            elseif ($masked[$i] -eq '}') {
                if ($depth -eq 1) { $namespaceClose = $i; break }
                $depth--
            }
        }
        if ($namespaceClose -eq $text.Length) { throw "Could not locate namespace end in $path" }
    }

    $types = @($types | Sort-Object Start)
    if ($types[0].Start -ge $namespaceClose) { throw "Invalid first type boundary in $path" }
    $header = $text.Substring(0, $types[0].Start)
    $footer = $text.Substring($namespaceClose)
    $blocks = [System.Collections.Generic.List[string]]::new()
    for ($i = 0; $i -lt $types.Count; $i++) {
        $blockEnd = if ($i + 1 -lt $types.Count) { $types[$i + 1].Start } else { $namespaceClose }
        if ($types[$i].End -gt $blockEnd) { throw "Overlapping type boundaries in $path ($($types[$i].Name))" }
        $block = $text.Substring($types[$i].Start, $blockEnd - $types[$i].Start)
        $blockMask = $masked.Substring($types[$i].Start, $blockEnd - $types[$i].Start)
        $balance = 0
        foreach ($c in $blockMask.ToCharArray()) { if ($c -eq '{') { $balance++ } elseif ($c -eq '}') { $balance-- } }
        if ($balance -ne 0) { throw "Unbalanced type block in $path ($($types[$i].Name)): $balance" }
        $blocks.Add($block)
    }
    $originalBody = $text.Substring($types[0].Start, $namespaceClose - $types[0].Start)
    if ([string]::Concat($blocks.ToArray()) -cne $originalBody) { throw "Type blocks do not reconstruct the original source body: $path" }

    $sourceName = [System.IO.Path]::GetFileNameWithoutExtension($path)
    $keptTypes = @($types | Where-Object { $_.Name -ceq $sourceName })
    if ($keptTypes.Count -gt 1) { throw "More than one type matches the file name: $path" }
    $candidate = [pscustomobject]@{ Path = $path; Text = $text; Encoding = $sourceData.Encoding; Header = $header; Footer = $footer; Types = $types; Blocks = $blocks.ToArray(); KeptName = if ($keptTypes.Count -eq 1) { $keptTypes[0].Name } else { $null }; Projects = $sourceProjects[$path] }
    $candidates.Add($candidate)
}

$missingKeep = @($candidates | Where-Object { -not $_.KeptName } | ForEach-Object { [System.IO.Path]::GetFileNameWithoutExtension($_.Path) } | Sort-Object)
Write-Host "Discovered $($candidates.Count) candidate source files from $($sourcePaths.Count) project Compile items."
foreach ($candidate in $candidates) { Write-Host ("  " + $candidate.Path + ': ' + (($candidate.Types | ForEach-Object Name) -join ', ')) }
if ($namespaceSkipped.Count -gt 0) { Write-Host ('Skipped multiple-namespace files: ' + ($namespaceSkipped -join ', ')) }
if ($candidates.Count -ne 35) { throw "Expected 35 confirmed multi-type production files; discovered $($candidates.Count). Names without a matching type: $($missingKeep -join ', ')" }
if ($missingKeep.Count -ne 2 -or $missingKeep[0] -cne 'CycloidalSketch' -or $missingKeep[1] -cne 'PropertyLayout') { throw "Unexpected filenames without a matching type: $($missingKeep -join ', ')" }

$pendingWrites = [System.Collections.Generic.List[object]]::new()
$pendingDeletes = [System.Collections.Generic.List[string]]::new()
$projectEdits = @{}
foreach ($candidate in $candidates) {
    $directory = Split-Path -Parent $candidate.Path
    $compileNames = [System.Collections.Generic.List[string]]::new()
    for ($i = 0; $i -lt $candidate.Types.Count; $i++) {
        $typeName = $candidate.Types[$i].Name
        $newPath = Join-Path $directory ($typeName + '.cs')
        if ($typeName -cne $candidate.KeptName -and [System.IO.File]::Exists($newPath)) { throw "Target file already exists: $newPath" }
        if ($typeName -ceq $candidate.KeptName) {
            $compileNames.Add([System.IO.Path]::GetFileName($candidate.Path))
            $content = $candidate.Header + $candidate.Blocks[$i] + $candidate.Footer
            $pendingWrites.Add([pscustomobject]@{ Path = $candidate.Path; Text = $content; Encoding = $candidate.Encoding })
        } else {
            $compileNames.Add([System.IO.Path]::GetFileName($newPath))
            $content = $candidate.Header + $candidate.Blocks[$i] + $candidate.Footer
            $pendingWrites.Add([pscustomobject]@{ Path = $newPath; Text = $content; Encoding = $candidate.Encoding })
        }
    }
    if (-not $candidate.KeptName) { $pendingDeletes.Add($candidate.Path) }
    foreach ($projectRelative in $candidate.Projects) {
        if (-not $projectEdits.ContainsKey($projectRelative)) { $projectEdits[$projectRelative] = @{} }
        $projectEdits[$projectRelative][$candidate.Path] = [pscustomobject]@{ Names = $compileNames.ToArray(); KeepOriginal = [bool]$candidate.KeptName }
    }
}

$projectWrites = [System.Collections.Generic.List[object]]::new()
foreach ($projectRelative in $projectEdits.Keys) {
    $projectPath = Join-Path $root $projectRelative
    $projectData = Read-SourceText $projectPath
    $projectDirectory = Split-Path -Parent $projectPath
    $newlineMatch = [regex]::Match($projectData.Text, '\r\n|\n|\r')
    $newline = if ($newlineMatch.Success) { $newlineMatch.Value } else { "`r`n" }
    $compileRegex = [regex]::new('(?m)^(?<indent>[ \t]*)<Compile\s+Include="(?<path>[^"]+)"\s*/>')
    $seen = @{}
    $builder = [System.Text.StringBuilder]::new()
    $cursor = 0
    foreach ($match in $compileRegex.Matches($projectData.Text)) {
        [void]$builder.Append($projectData.Text.Substring($cursor, $match.Index - $cursor))
        $include = [System.Net.WebUtility]::HtmlDecode($match.Groups['path'].Value)
        $source = [System.IO.Path]::GetFullPath((Join-Path $projectDirectory $include))
        if ($projectEdits[$projectRelative].ContainsKey($source)) {
            $edit = $projectEdits[$projectRelative][$source]
            if (-not $seen.ContainsKey($source)) {
                $seen[$source] = $true
                $indent = $match.Groups['indent'].Value
                $lines = [System.Collections.Generic.List[string]]::new()
                if ($edit.KeepOriginal) { $lines.Add($indent + '<Compile Include="' + $include + '" />') }
                foreach ($name in $edit.Names) {
                    if ($edit.KeepOriginal -and [System.IO.Path]::GetFileName($include) -ceq $name) { continue }
                    $relativeDirectory = [System.IO.Path]::GetDirectoryName($include)
                    $newInclude = if ([string]::IsNullOrEmpty($relativeDirectory)) { $name } else { $relativeDirectory.TrimEnd('\') + '\' + $name }
                    $lines.Add($indent + '<Compile Include="' + $newInclude + '" />')
                }
                [void]$builder.Append([string]::Join($newline, $lines.ToArray()))
            } elseif ($edit.KeepOriginal) {
                [void]$builder.Append($match.Value)
            }
        } else {
            [void]$builder.Append($match.Value)
        }
        $cursor = $match.Index + $match.Length
    }
    [void]$builder.Append($projectData.Text.Substring($cursor))
    foreach ($source in $projectEdits[$projectRelative].Keys) {
        if (-not $seen.ContainsKey($source)) { throw "No Compile Include found for $source in $projectRelative" }
    }
    $projectWrites.Add([pscustomobject]@{ Path = $projectPath; Text = $builder.ToString(); Encoding = $projectData.Encoding })
}

$allTargets = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($write in $pendingWrites) {
    if (-not $allTargets.Add($write.Path)) { throw "Duplicate planned output: $($write.Path)" }
}
foreach ($write in $projectWrites) {
    foreach ($include in [regex]::Matches($write.Text, '<Compile\s+Include="(?<path>[^"]+)"\s*/>')) {
        $target = [System.IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $write.Path) ([System.Net.WebUtility]::HtmlDecode($include.Groups['path'].Value))))
        if ($allTargets.Contains($target)) { continue }
        if ($sourcePaths.Contains($target)) { continue }
    }
}

Write-Host "Validated $($candidates.Count) source files; $($pendingWrites.Count) file writes; $($pendingDeletes.Count) source deletions; $($projectWrites.Count) project files."

if ($Apply) {
    foreach ($write in $pendingWrites) { Write-SourceText $write.Path $write.Text $write.Encoding }
    foreach ($write in $projectWrites) { Write-SourceText $write.Path $write.Text $write.Encoding }
    foreach ($path in $pendingDeletes) { [System.IO.File]::Delete($path) }
    Write-Host 'Type splitting completed.'
} else {
    Write-Host 'Preflight complete; no project files were changed. Re-run with -Apply to write the validated split.'
}
