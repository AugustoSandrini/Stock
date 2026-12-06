# Gera o executável único do Stock (Windows x64, não precisa instalar o .NET no computador de destino).
# Uso: clique com o botão direito > "Executar com o PowerShell", ou no terminal: .\publicar.ps1
$ErrorActionPreference = 'Stop'
$saida = Join-Path $PSScriptRoot 'publish'
dotnet publish (Join-Path $PSScriptRoot 'src\Stock\Stock.csproj') -c Release -r win-x64 -o $saida
Write-Host ""
Write-Host "Pronto! Executável gerado em: $saida\Stock.exe" -ForegroundColor Green
