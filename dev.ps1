# Sobe a API (.NET, porta 5080) em segundo plano e o front (Vite, porta 5173) neste terminal.
$root = $PSScriptRoot

if (-not (Test-Path "$root\web\node_modules")) {
    npm --prefix "$root\web" install
}

$api = Start-Process dotnet -ArgumentList 'watch', '--project', "$root\src\BasicCrm.Host", '--no-hot-reload' -PassThru -NoNewWindow

try {
    npm --prefix "$root\web" run dev
}
finally {
    if (-not $api.HasExited) { Stop-Process -Id $api.Id -Force }
}
