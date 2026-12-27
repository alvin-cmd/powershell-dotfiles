# Run on Windows with .NET Framework 4.8 and PowerShell 7.
[CmdletBinding()]
param([switch]$Test)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    $obj = New-Item -ItemType Directory -Force -Path obj
    $bin = New-Item -ItemType Directory -Force -Path bin
    $package = Join-Path $obj 'newtonsoft.json.13.0.4.nupkg'
    if (!(Test-Path -LiteralPath $package)) {
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/newtonsoft.json/13.0.4/newtonsoft.json.13.0.4.nupkg" -OutFile $package
    }
    if ((Get-FileHash -LiteralPath $package).Hash -ne 'F09081D457405BAF35A973FA0C50D6BF272ED683F2568C5A620A49DA952F6529') {
        throw 'Unexpected Json.NET package. Check the cached NuGet archive in installer\obj.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        foreach ($entry in 'lib/net45/Newtonsoft.Json.dll', 'LICENSE.md') {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry($entry), (Join-Path $obj (Split-Path $entry -Leaf)), $true)
        }
    } finally { $archive.Dispose() }

    # Rasterize the repository's terminal mark into a multi-resolution Windows icon.
    Add-Type -AssemblyName System.Drawing
    $icon = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $obj 'setup.ico')))
    try {
        $sizes = 16, 24, 32, 48, 64, 128, 256
        $icon.Write([uint16]0)
        $icon.Write([uint16]1)
        $icon.Write([uint16]$sizes.Count)
        $offset = 6 + 16 * $sizes.Count
        foreach ($n in $sizes) {
            $bitmap = [Drawing.Bitmap]::new($n, $n)
            $ctx = [Drawing.Graphics]::FromImage($bitmap)
            $ctx.SmoothingMode = 'AntiAlias'
            $ctx.ScaleTransform($n / 64, $n / 64)
            $shape = [Drawing.Drawing2D.GraphicsPath]::new()
            $shape.AddArc(1,1,24,24,180,90)
            $shape.AddArc(39,1,24,24,270,90)
            $shape.AddArc(39,39,24,24,0,90)
            $shape.AddArc(1,39,24,24,90,90)
            $shape.CloseFigure()
            $brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#20252e'))
            $ctx.FillPath($brush, $shape)
            $pen = [Drawing.Pen]::new([Drawing.Color]::White, 6)
            $pen.StartCap = $pen.EndCap = 'Round'
            $ctx.DrawLine($pen,17,18,31,32)
            $ctx.DrawLine($pen,31,32,17,46)
            $pen.Color = [Drawing.ColorTranslator]::FromHtml('#74c7ec')
            $ctx.DrawLine($pen,34,46,48,46)
            $data = [IO.MemoryStream]::new()
            $bitmap.Save($data, [Drawing.Imaging.ImageFormat]::Png)
            $icon.Write([byte]($n % 256))
            $icon.Write([byte]($n % 256))
            $icon.Write([uint16]0)
            $icon.Write([uint16]1)
            $icon.Write([uint16]32)
            $icon.Write([int]$data.Length)
            $icon.Write([int]$offset)
            $next = $icon.BaseStream.Position
            $icon.BaseStream.Position = $offset
            $icon.Write($data.ToArray())
            $offset = $icon.BaseStream.Position
            $icon.BaseStream.Position = $next
            foreach ($item in $ctx,$bitmap,$brush,$pen,$shape,$data) { $item.Dispose() }
        }
    } finally { $icon.Dispose() }

    $common = @(
        '/nologo', '/platform:anycpu', '/optimize+', '/warnaserror+', '/codepage:65001',
        '/win32icon:obj\setup.ico', '/win32manifest:src\app.manifest',
        "/reference:$framework\WPF\PresentationFramework.dll",
        "/reference:$framework\WPF\PresentationCore.dll",
        "/reference:$framework\WPF\WindowsBase.dll",
        '/reference:System.Xaml.dll', '/reference:obj\Newtonsoft.Json.dll',
        '/resource:obj\Newtonsoft.Json.dll,Newtonsoft.Json.dll',
        '/resource:obj\LICENSE.md,JsonLicense', '/resource:..\LICENSE,License',
        '/resource:obj\setup.ico,Icon', '/resource:src\Window.xaml,Window.xaml',
        '/resource:..\docs\images\fjord.png,Fjord',
        '/resource:..\config\Microsoft.PowerShell_profile.ps1,Profile',
        '/resource:..\config\fastfetch\config.jsonc,Fastfetch',
        '/resource:..\config\fastfetch\larp.jsonc,Larp',
        '/resource:..\config\fastfetch\earth.txt,Globe',
        '/resource:..\config\oh-my-posh\star.omp.json,Theme',
        'src\Program.cs', 'src\Wizard.cs', 'src\Packages.cs', 'src\Installer.cs', 'src\Terminal.cs'
    )
    $exe = Join-Path $bin 'PowerShell-Dotfiles-Setup.exe'
    & $compiler /target:winexe "/out:$exe" @common
    if ($LASTEXITCODE) { throw 'Setup build failed.' }
    $hash = (Get-FileHash -LiteralPath $exe).Hash.ToLowerInvariant()
    "$hash  $(Split-Path $exe -Leaf)" | Set-Content -LiteralPath "$exe.sha256" -Encoding ascii
    Write-Host "Built $exe ($hash)"
    if ($Test) {
        & $compiler /target:exe /main:Dotfiles.Tests /out:bin\Tests.exe @common tests\Tests.cs
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        & .\bin\Tests.exe
        if ($LASTEXITCODE) { throw 'Setup tests failed.' }
    }
} finally { Pop-Location }
