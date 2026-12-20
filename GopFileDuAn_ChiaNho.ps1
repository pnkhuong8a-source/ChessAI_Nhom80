$ErrorActionPreference = 'Stop'

# Chay script tai thu muc goc cua solution (thu muc chua file .sln).
$root = (Get-Location).Path
$outputDir = Join-Path $root 'ChessAI_TongHop'
$maxChars = 100000   # Gioi han ky tu moi file tong hop; khong cat ngang file nguon.

# Cac dinh dang van ban thuong gap trong du an.
$extensions = @(
    '.cs', '.csproj', '.sln', '.slnx', '.resx', '.config', '.settings', '.json', '.xml',
    '.md', '.txt', '.sql', '.yml', '.yaml', '.props', '.targets', '.editorconfig',
    '.csx', '.xaml', '.razor', '.html', '.css', '.js', '.ts', '.py', '.cpp', '.h',
    '.hpp', '.c', '.asm', '.s', '.v', '.sv', '.vh', '.svh', '.hex', '.mem', '.ini',
    '.toml', '.sh', '.ps1'
)

# Bo qua thu muc build, cache va thu vien ben ngoai.
$excludedDirectories = @('.git', '.vs', 'bin', 'obj', 'packages', 'node_modules', 'TestResults', 'ChessAI_TongHop')
$knownNames = @('README', 'LICENSE', '.gitignore', '.gitattributes', 'Dockerfile')
$generatedNames = @('ChessAI_AllFiles.txt', 'GopFileDuAn.ps1', 'GopFileDuAn_ChiaNho.ps1')
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

# Tao thu muc dau ra; thu muc nay duoc loai khoi lan quet tiep theo.
if (-not (Test-Path -LiteralPath $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir | Out-Null
}

# Xoa cac file ket qua cu do chinh script tao ra, khong xoa file khac.
Get-ChildItem -LiteralPath $outputDir -File -Filter 'ChessAI_Part_*.txt' -ErrorAction SilentlyContinue | Remove-Item -Force
if (Test-Path -LiteralPath (Join-Path $outputDir '00_HUONG_DAN.txt')) {
    Remove-Item -LiteralPath (Join-Path $outputDir '00_HUONG_DAN.txt') -Force
}

$files = @(Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object {
    $relative = $_.FullName.Substring($root.Length).TrimStart('\', '/')
    $parts = $relative -split '[\\/]'
    $hasExcludedDirectory = @($parts | Where-Object { $excludedDirectories -contains $_ }).Count -gt 0
    $isTextFile = ($extensions -contains $_.Extension.ToLowerInvariant()) -or ($knownNames -contains $_.Name)
    (-not $hasExcludedDirectory) -and $isTextFile -and ($generatedNames -notcontains $_.Name)
} | Sort-Object FullName)

if ($files.Count -eq 0) {
    Write-Host 'Khong tim thay file van ban nao de gop.' -ForegroundColor Yellow
    exit 1
}

$partsInfo = New-Object System.Collections.Generic.List[object]
$builder = [System.Text.StringBuilder]::new()
$partNumber = 1
$fileCountInPart = 0
$oversizedFiles = New-Object System.Collections.Generic.List[string]

function Save-CurrentPart {
    param(
        [System.Text.StringBuilder]$TextBuilder,
        [int]$Number,
        [int]$FileCount,
        [System.Collections.Generic.List[object]]$InfoList,
        [string]$Destination,
        [System.Text.UTF8Encoding]$Encoding
    )

    if ($TextBuilder.Length -eq 0) { return }

    $name = ('ChessAI_Part_{0:D3}.txt' -f $Number)
    $path = Join-Path $Destination $name
    [System.IO.File]::WriteAllText($path, $TextBuilder.ToString(), $Encoding)
    $InfoList.Add([pscustomobject]@{
        Name = $name
        Characters = $TextBuilder.Length
        Files = $FileCount
    })
}

foreach ($file in $files) {
    $relativePath = $file.FullName.Substring($root.Length).TrimStart('\', '/')
    $pathParts = $relativePath -split '[\\/]'

    # Nhom theo project + toi da 2 cap thu muc con.
    # Vi du: ChessGame.App/Views/Game, ChessGame.Core/AI.
    if ($pathParts.Count -eq 1) {
        $group = '_ROOT'
    }
    elseif ($pathParts.Count -eq 2) {
        $group = "$($pathParts[0])/_ROOT"
    }
    else {
        $depth = [Math]::Min(3, $pathParts.Count - 1)
        $group = ($pathParts[0..($depth - 1)] -join '/')
    }

    try {
        $content = [System.IO.File]::ReadAllText($file.FullName)
    }
    catch {
        $content = "[KHONG DOC DUOC FILE: $($_.Exception.Message)]"
    }

    $blockBuilder = [System.Text.StringBuilder]::new()
    [void]$blockBuilder.AppendLine()
    [void]$blockBuilder.AppendLine(('=' * 100))
    [void]$blockBuilder.AppendLine("NHOM: $group")
    [void]$blockBuilder.AppendLine("FILE: $relativePath")
    [void]$blockBuilder.AppendLine(('=' * 100))
    [void]$blockBuilder.AppendLine($content)
    $block = $blockBuilder.ToString()

    # Neu them file nay se vuot nguong, luu phan hien tai va bat dau phan moi.
    # Moi file nguon luon duoc giu tron ven, khong cat ngang noi dung.
    if (($builder.Length -gt 0) -and (($builder.Length + $block.Length) -gt $maxChars)) {
        Save-CurrentPart -TextBuilder $builder -Number $partNumber -FileCount $fileCountInPart -InfoList $partsInfo -Destination $outputDir -Encoding $utf8NoBom
        $partNumber++
        $builder = [System.Text.StringBuilder]::new()
        $fileCountInPart = 0
    }

    if ($block.Length -gt $maxChars) {
        $oversizedFiles.Add("$relativePath ($($block.Length) ky tu)")
    }

    [void]$builder.Append($block)
    $fileCountInPart++
}

# Luu phan cuoi cung.
Save-CurrentPart -TextBuilder $builder -Number $partNumber -FileCount $fileCountInPart -InfoList $partsInfo -Destination $outputDir -Encoding $utf8NoBom

# Tao file huong dan va muc luc cac phan.
$guide = [System.Text.StringBuilder]::new()
[void]$guide.AppendLine('CHESSAI - CAC FILE TONG HOP DA DUOC CHIA NHO')
[void]$guide.AppendLine("Thu muc goc: $root")
[void]$guide.AppendLine("Tong so file nguon: $($files.Count)")
[void]$guide.AppendLine("So file tong hop: $($partsInfo.Count)")
[void]$guide.AppendLine("Muc tieu moi phan: toi da $maxChars ky tu")
[void]$guide.AppendLine('Luu y: Script khong cat ngang file nguon. Neu mot file nguon rieng le da vuot nguong, phan chua file do co the vuot muc tieu.')
[void]$guide.AppendLine('Da bo qua: .git, .vs, bin, obj, packages, node_modules, TestResults va ChessAI_TongHop.')
[void]$guide.AppendLine()
[void]$guide.AppendLine('DANH SACH CAC PHAN:')
foreach ($info in $partsInfo) {
    [void]$guide.AppendLine(('{0} | {1} ky tu | {2} file nguon' -f $info.Name, $info.Characters, $info.Files))
}
if ($oversizedFiles.Count -gt 0) {
    [void]$guide.AppendLine()
    [void]$guide.AppendLine('CAC FILE NGUON RIENG LE VUOT NGUONG 100.000 KY TU:')
    foreach ($item in $oversizedFiles) { [void]$guide.AppendLine("- $item") }
}
[System.IO.File]::WriteAllText((Join-Path $outputDir '00_HUONG_DAN.txt'), $guide.ToString(), $utf8NoBom)

Write-Host "Da tong hop $($files.Count) file nguon thanh $($partsInfo.Count) file nho." -ForegroundColor Green
Write-Host "Thu muc ket qua: $outputDir" -ForegroundColor Cyan
Write-Host 'Mo 00_HUONG_DAN.txt de xem muc luc, sau do gui cac file ChessAI_Part_*.txt de duoc danh gia.'
if ($oversizedFiles.Count -gt 0) {
    Write-Host 'Can chu y: Co file nguon rieng le vuot 100.000 ky tu; xem muc canh bao trong 00_HUONG_DAN.txt.' -ForegroundColor Yellow
}
