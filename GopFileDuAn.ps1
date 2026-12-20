$ErrorActionPreference = 'Stop'

# Chay script tai thu muc goc cua solution (thu muc chua file .sln).
$root = (Get-Location).Path
$output = Join-Path $root 'ChessAI_AllFiles.txt'

# Cac dinh dang van ban thuong gap trong du an.
$extensions = @(
    '.cs', '.csproj', '.sln', '.slnx', '.resx', '.config', '.settings', '.json', '.xml',
    '.md', '.txt', '.sql', '.yml', '.yaml', '.props', '.targets', '.editorconfig',
    '.csx', '.xaml', '.razor', '.html', '.css', '.js', '.ts', '.py', '.cpp', '.h',
    '.hpp', '.c', '.asm', '.s', '.v', '.sv', '.vh', '.svh', '.hex', '.mem', '.ini',
    '.toml', '.sh', '.ps1'
)

# Bo qua thu muc build, cache va thu vien ben ngoai.
$excludedDirectories = @('.git', '.vs', 'bin', 'obj', 'packages', 'node_modules', 'TestResults')
$knownNames = @('README', 'LICENSE', '.gitignore', '.gitattributes', 'Dockerfile')

$files = Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object {
    $relative = $_.FullName.Substring($root.Length).TrimStart('\', '/')
    $parts = $relative -split '[\\/]'
    $hasExcludedDirectory = @($parts | Where-Object { $excludedDirectories -contains $_ }).Count -gt 0
    $isTextFile = ($extensions -contains $_.Extension.ToLowerInvariant()) -or ($knownNames -contains $_.Name)
    (-not $hasExcludedDirectory) -and $isTextFile -and ($_.FullName -ne $output)
} | Sort-Object FullName

if (-not $files -or $files.Count -eq 0) {
    Write-Host 'Khong tim thay file van ban nao de gop.' -ForegroundColor Yellow
    exit 1
}

$builder = [System.Text.StringBuilder]::new()
[void]$builder.AppendLine('CHESSAI - TONG HOP MA NGUON VA TAI LIEU DU AN')
[void]$builder.AppendLine("Thu muc goc: $root")
[void]$builder.AppendLine("So file: $($files.Count)")
[void]$builder.AppendLine('Luu y: Cac thu muc .git, .vs, bin, obj, packages, node_modules va TestResults da duoc bo qua.')

foreach ($file in $files) {
    $relativePath = $file.FullName.Substring($root.Length).TrimStart('\', '/')
    [void]$builder.AppendLine()
    [void]$builder.AppendLine(('=' * 100))
    [void]$builder.AppendLine("FILE: $relativePath")
    [void]$builder.AppendLine(('=' * 100))

    try {
        $content = [System.IO.File]::ReadAllText($file.FullName)
        [void]$builder.AppendLine($content)
    }
    catch {
        [void]$builder.AppendLine("[KHONG DOC DUOC FILE: $($_.Exception.Message)]")
    }
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($output, $builder.ToString(), $utf8NoBom)

Write-Host "Da gop $($files.Count) file vao:" -ForegroundColor Green
Write-Host $output -ForegroundColor Cyan
Write-Host 'Mo file ChessAI_AllFiles.txt de kiem tra.'
