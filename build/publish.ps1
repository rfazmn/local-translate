[CmdletBinding()]
param(
    [string]$Runtime = 'win-x64',
    [string]$Output
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $Output) { $Output = Join-Path $root 'artifacts' }
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$project = Join-Path $root 'src\LocalTranslate.App\LocalTranslate.App.csproj'
$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
$name = "LocalTranslate-$version-$Runtime"
$folder = Join-Path $Output $name
$installer = Join-Path $Output "LocalTranslate-$version-setup.exe"

if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
if (Test-Path $installer) { Remove-Item $installer -Force }

dotnet publish $project --configuration Release --runtime $Runtime --self-contained true --output $folder --verbosity quiet -p:DebugType=none -p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

Get-ChildItem $folder -Recurse -Include *.pdb, *.lib | Remove-Item -Force

$packages = (dotnet nuget locals global-packages --list) -replace '^global-packages:\s*', ''
[xml]$versions = Get-Content (Join-Path $root 'Directory.Packages.props') -Raw
$onnxVersion = ($versions.Project.ItemGroup.PackageVersion | Where-Object Include -eq 'Microsoft.ML.OnnxRuntime').Version
$licenses = New-Item -ItemType Directory -Force (Join-Path $folder 'licenses')
Copy-Item (Join-Path $root 'LICENSE') $folder
Copy-Item (Join-Path $root 'licenses\THIRD_PARTY_NOTICES.md') $folder
Copy-Item (Join-Path $packages "microsoft.ml.onnxruntime\$onnxVersion\ThirdPartyNotices.txt") (Join-Path $licenses 'onnxruntime-ThirdPartyNotices.txt')
$angle = Get-ChildItem (Join-Path $packages 'avalonia.angle.windows.natives') -Directory | Sort-Object Name | Select-Object -Last 1
Copy-Item (Join-Path $angle.FullName 'LICENSE') (Join-Path $licenses 'angle-LICENSE.txt')

$tool = Join-Path $PSScriptRoot 'Installer.csproj'
dotnet restore $tool --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE." }

$innoVersion = ([xml](Get-Content $tool -Raw)).Project.ItemGroup.PackageDownload.Version.Trim('[', ']')
$compiler = Join-Path $packages "tools.innosetup\$innoVersion\tools\ISCC.exe"
& $compiler /Qp "/DVersion=$version" "/DSource=$folder" "/DOutput=$Output" (Join-Path $PSScriptRoot 'installer.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE." }

$size = [math]::Round((Get-Item $installer).Length / 1MB)
Write-Output "Created $installer ($size MB)"
