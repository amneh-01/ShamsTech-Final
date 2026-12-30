param(
    [string]$Model = "bge-m3",
    [string]$OllamaUrl = "http://localhost:11434"
)

$ErrorActionPreference = "Stop"
$source = Join-Path $PSScriptRoot "site-assistant-qa.json"
$destination = Join-Path $PSScriptRoot "site-assistant-vectors.json"
$entries = Get-Content -LiteralPath $source -Raw -Encoding utf8 | ConvertFrom-Json
$documents = @($entries | Group-Object -Property topic,language | ForEach-Object {
    $entry = $_.Group | Select-Object -First 1
    [pscustomobject]@{
        topic = $entry.topic
        language = $entry.language
        input = "$($entry.question) $($entry.answer)"
    }
})
$indexed = [System.Collections.Generic.List[object]]::new()
for ($start = 0; $start -lt $documents.Count; $start += 8) {
    $end = [Math]::Min($start + 7, $documents.Count - 1)
    $batch = @($documents[$start..$end])
    $body = @{ model = $Model; input = @($batch | ForEach-Object { $_.input }); keep_alive = "5m" } |
        ConvertTo-Json -Depth 5 -Compress
    $response = Invoke-RestMethod -Uri "$OllamaUrl/api/embed" -Method Post -ContentType "application/json" `
        -Body ([Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 180
    if ($response.embeddings.Count -ne $batch.Count) { throw "Unexpected embedding count." }
    for ($i = 0; $i -lt $batch.Count; $i++) {
        $indexed.Add(@{ topic = $batch[$i].topic; language = $batch[$i].language; vector = $response.embeddings[$i] })
    }
}
$index = @{
    model = $Model
    sourceHash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
    documents = $indexed.ToArray()
}
$json = ConvertTo-Json -InputObject $index -Depth 8 -Compress
$json | Set-Content -LiteralPath $destination -Encoding utf8
Write-Output "Indexed $($indexed.Count) topic-language documents."




