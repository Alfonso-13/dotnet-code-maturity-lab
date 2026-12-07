[CmdletBinding()]
param(
    [ValidateRange(4, 200)]
    [int]$Requests = 20,
    [ValidateRange(2, 16)]
    [int]$ConcurrentWorkers = 4
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$artifactRoot = [System.IO.Path]::GetFullPath((Join-Path $root 'artifacts'))
$runRoot = [System.IO.Path]::GetFullPath((Join-Path $artifactRoot ("senior-load-" + [guid]::NewGuid().ToString('N'))))
$server = $null
$completed = $false

dotnet build (Join-Path $root 'DotnetCodeMaturityLab.csproj') -c Release --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'The local server build failed.' }

New-Item -ItemType Directory -Path $runRoot | Out-Null
$listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
$listener.Start()
$port = $listener.LocalEndpoint.Port
$listener.Stop()
$baseUrl = "http://127.0.0.1:$port"

try {
    # This probe owns one process and an isolated database. It does not use
    # production data or imply that a single SQLite file can serve replicas.
    $server = Start-Process -FilePath 'dotnet' `
        -ArgumentList ('"{0}" --urls {1}' -f (Join-Path $root 'bin/Release/net10.0/DotnetCodeMaturityLab.dll'), $baseUrl) `
        -WorkingDirectory $root -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $runRoot 'server.out.log') `
        -RedirectStandardError (Join-Path $runRoot 'server.err.log') `
        -Environment @{
            ASPNETCORE_ENVIRONMENT = 'Development'
            ConnectionStrings__Orders = "Data Source=$(Join-Path $runRoot 'orders.db')"
            HttpsRedirection__Enabled = 'false'
            AI__Provider = 'Simulated'
            OrderOutbox__WorkerEnabled = 'false'
        }

    $client = [System.Net.Http.HttpClient]::new()
    $client.Timeout = [TimeSpan]::FromSeconds(10)
    $client.BaseAddress = [uri]$baseUrl
    try {
        $ready = $false
        for ($attempt = 0; $attempt -lt 100; $attempt++) {
            if ($server.HasExited) { throw "Local server exited; see $runRoot" }
            try {
                $health = $client.GetAsync('/health/ready').GetAwaiter().GetResult()
                $ready = $health.IsSuccessStatusCode
                $health.Dispose()
                if ($ready) { break }
            }
            catch [System.Net.Http.HttpRequestException] { }
            Start-Sleep -Milliseconds 200
        }
        if (-not $ready) { throw "Local server did not become ready; see $runRoot" }
    }
    finally { $client.Dispose() }

    dotnet run --project (Join-Path $root 'tools/SeniorLoadProbe/SeniorLoadProbe.csproj') `
        -c Release -- $baseUrl $Requests $ConcurrentWorkers
    if ($LASTEXITCODE -ne 0) { throw "The load probe failed; see $runRoot" }
    $completed = $true
}
finally {
    if ($server -and -not $server.HasExited) {
        Stop-Process -Id $server.Id -Force
        $server.WaitForExit(5000) | Out-Null
    }
    if ($completed -and $runRoot.StartsWith($artifactRoot + [System.IO.Path]::DirectorySeparatorChar,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $runRoot -Recurse -Force
    }
}
