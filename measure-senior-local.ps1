[CmdletBinding()]
param(
    [ValidateRange(3, 100)]
    [int]$Samples = 12
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$artifactRoot = [System.IO.Path]::GetFullPath((Join-Path $root 'artifacts'))
$runRoot = [System.IO.Path]::GetFullPath((Join-Path $artifactRoot ("senior-measure-" + [guid]::NewGuid().ToString('N'))))
$databasePath = Join-Path $runRoot 'orders.db'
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
    # Run the real ASP.NET Core host against an isolated SQLite database. The
    # fixed loopback port is reserved only long enough to discover a free one.
    $serverOptions = @{
        FilePath = 'dotnet'
        ArgumentList = ('"{0}" --urls {1}' -f (Join-Path $root 'bin/Release/net10.0/DotnetCodeMaturityLab.dll'), $baseUrl)
        WorkingDirectory = $root
        WindowStyle = 'Hidden'
        PassThru = $true
        RedirectStandardOutput = Join-Path $runRoot 'server.out.log'
        RedirectStandardError = Join-Path $runRoot 'server.err.log'
        Environment = @{
            ASPNETCORE_ENVIRONMENT = 'Development'
            ConnectionStrings__Orders = "Data Source=$databasePath"
            HttpsRedirection__Enabled = 'false'
            AI__Provider = 'Simulated'
            OrderOutbox__WorkerEnabled = 'false'
        }
    }
    $server = Start-Process @serverOptions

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

        $latencies = @{
            Create = [System.Collections.Generic.List[double]]::new()
            Replay = [System.Collections.Generic.List[double]]::new()
            Update = [System.Collections.Generic.List[double]]::new()
            Stale = [System.Collections.Generic.List[double]]::new()
            Read = [System.Collections.Generic.List[double]]::new()
        }

        function Send-Request([string]$method, [string]$path, [string]$body, [string]$key) {
            $message = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), $path)
            try {
                if ($body) {
                    $message.Content = [System.Net.Http.StringContent]::new($body, [System.Text.Encoding]::UTF8, 'application/json')
                }
                if ($key) { $message.Headers.Add('Idempotency-Key', $key) }
                $watch = [System.Diagnostics.Stopwatch]::StartNew()
                $response = $client.SendAsync($message).GetAwaiter().GetResult()
                $watch.Stop()
                try {
                    $responseBody = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    return [pscustomobject]@{
                        Status = [int]$response.StatusCode
                        Milliseconds = $watch.Elapsed.TotalMilliseconds
                        Body = $responseBody
                        Replayed = $response.Headers.Contains('Idempotency-Replayed')
                    }
                }
                finally { $response.Dispose() }
            }
            finally { $message.Dispose() }
        }

        # Exclude one complete warmup scenario so first-use JIT and EF model
        # initialization do not masquerade as steady-state request latency.
        for ($sample = 0; $sample -le $Samples; $sample++) {
            $key = 'senior-measure-' + [guid]::NewGuid().ToString('N')
            $body = '{"productCode":"MEASURE-' + $sample + '","quantity":1,"unitPrice":10}'
            $created = Send-Request 'POST' '/api/orders' $body $key
            if ($created.Status -ne 201) { throw "Create returned $($created.Status): $($created.Body)" }
            $order = $created.Body | ConvertFrom-Json
            if ($sample -gt 0) { $latencies.Create.Add($created.Milliseconds) }

            $replayed = Send-Request 'POST' '/api/orders' $body $key
            if ($replayed.Status -ne 201 -or -not $replayed.Replayed -or
                ($replayed.Body | ConvertFrom-Json).id -ne $order.id) {
                throw 'Idempotent replay did not preserve the order identity.'
            }
            if ($sample -gt 0) { $latencies.Replay.Add($replayed.Milliseconds) }

            $route = "/api/orders/$($order.id)/quantity"
            $updated = Send-Request 'PATCH' $route '{"quantity":2,"expectedRevision":1}' ''
            if ($updated.Status -ne 200) { throw "Update returned $($updated.Status): $($updated.Body)" }
            if ($sample -gt 0) { $latencies.Update.Add($updated.Milliseconds) }

            $stale = Send-Request 'PATCH' $route '{"quantity":3,"expectedRevision":1}' ''
            if ($stale.Status -ne 409) { throw "Stale update returned $($stale.Status): $($stale.Body)" }
            if ($sample -gt 0) { $latencies.Stale.Add($stale.Milliseconds) }

            $read = Send-Request 'GET' "/api/orders/$($order.id)" '' ''
            $saved = $read.Body | ConvertFrom-Json
            if ($read.Status -ne 200 -or $saved.quantity -ne 2 -or $saved.revision -ne 2) {
                throw 'SQLite readback did not preserve the accepted update.'
            }
            if ($sample -gt 0) { $latencies.Read.Add($read.Milliseconds) }
        }

        Write-Output "Samples: $Samples (one warmup scenario excluded; isolated local process and SQLite database)"
        Write-Output 'Operation       Status  Median ms  P95 ms'
        foreach ($row in @(
            @('Create', 201), @('Replay', 201), @('Update', 200), @('Stale', 409), @('Read', 200))) {
            $values = @($latencies[$row[0]] | Sort-Object)
            $median = $values[[int][math]::Ceiling($Samples * .5) - 1]
            $p95 = $values[[int][math]::Ceiling($Samples * .95) - 1]
            Write-Output ('{0,-15} {1,3} {2,10:N2} {3,7:N2}' -f $row[0], $row[1], $median, $p95)
        }
        Write-Output 'Verified: replay kept one order ID; stale update returned 409; SQLite readback retained quantity 2 and revision 2.'
        $completed = $true
    }
    finally { $client.Dispose() }
}
finally {
    if ($server -and -not $server.HasExited) {
        Stop-Process -Id $server.Id -Force
        $server.WaitForExit(5000) | Out-Null
    }
    # Only remove the newly created run directory after a successful run.
    # Failed runs keep their ignored logs and database for diagnosis.
    if ($completed -and $runRoot.StartsWith($artifactRoot + [System.IO.Path]::DirectorySeparatorChar,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $runRoot -Recurse -Force
    }
}
