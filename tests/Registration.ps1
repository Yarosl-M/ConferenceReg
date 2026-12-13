# Run with PowerShell 7 after dotnet build.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$dir = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "conference-$([guid]::NewGuid())")
$pwdTest = [guid]::NewGuid().ToString()
$port = Get-Random -Minimum 30000 -Maximum 49000
$url = "http://127.0.0.1:$port"
$start = [Diagnostics.ProcessStartInfo]::new((Get-Command dotnet).Source)
$start.WorkingDirectory = $dir.FullName
$start.ArgumentList.Add((Join-Path $root 'ConferenceReg.Api/bin/Debug/net10.0/ConferenceReg.Api.dll'))
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.Environment['ASPNETCORE_URLS'] = $url
$start.Environment['ASPNETCORE_ENVIRONMENT'] = 'Development'
$start.Environment['ConnectionStrings__Database'] = 'Data Source=test.db'
$start.Environment['Moderator__Password'] = $pwdTest
$start.Environment['Logging__LogLevel__Default'] = 'Warning'
$server = [Diagnostics.Process]::Start($start)

function Invoke-ConferenceRequest($method, $route, $token, $body, $expected = 200) {
    $headers = @{}
    if ($token) { $headers.Authorization = "Bearer $token" }
    $json = if ($null -ne $body) { ConvertTo-Json -InputObject $body -Depth 8 }
    $result = Invoke-WebRequest -Method $method -Uri "$url/api/$route" -Headers $headers -Body $json -ContentType 'application/json; charset=utf-8' -SkipHttpErrorCheck
    if ($result.StatusCode -ne $expected) { throw "$method $route expected $expected, got $($result.StatusCode) $($result.Content)" }
    if ($expected -lt 300 -and $result.Content) { $result.Content | ConvertFrom-Json }
}

try {
    for ($i=0; $i -lt 60; $i++) {
        if ($server.HasExited) { throw 'Test API stopped' }
        try { $sections = Invoke-ConferenceRequest GET sections; break } catch { Start-Sleep -Milliseconds 250 }
    }
    if (!$sections) { throw 'No sections' }
    $tokens = @{}
    foreach ($role in 'Speaker','CoSpeaker','Listener','Moderator') {
        $login = @{ email = "$role@conference.local"; password = $pwdTest }
        $form = @{ login = $login; role = $role; name = "Test $role"; workplace = 'University'; phone = '+79001234567' }
        if ($role -eq 'Moderator') { Invoke-ConferenceRequest POST accounts/register $null $form 400 }
        else { Invoke-ConferenceRequest POST accounts/register $null $form }
        $tokens[$role] = (Invoke-ConferenceRequest POST accounts/login $null $login).accessToken
    }
    $s = $tokens.Speaker; $g = $tokens.CoSpeaker; $l = $tokens.Listener; $m = $tokens.Moderator
    Invoke-ConferenceRequest GET applications $null $null 401
    $me = Invoke-ConferenceRequest GET accounts/me $s
    if ($me.role -ne 'Speaker' -or $me.email -ne 'speaker@conference.local') { throw 'Profile mismatch' }
    $draft = @{ sectionId = $sections[0].id; guests = @() }
    $listener = Invoke-ConferenceRequest POST applications $l $draft 201
    Invoke-ConferenceRequest DELETE "applications/$($listener.id)" $l $null 204
    Invoke-ConferenceRequest GET "applications/$($listener.id)" $l $null 404
    $draft.title = 'First'
    $discard = Invoke-ConferenceRequest POST applications $s $draft 201
    Invoke-ConferenceRequest DELETE "applications/$($discard.id)" $s $null 204
    $draft.guests = @(@{name='Guest';email='cospeaker@conference.local'})
    $a = Invoke-ConferenceRequest POST applications $s $draft 201
    $path = "applications/$($a.id)"
    $invite = "applications/invitations/$($a.invitations[0].code)/confirm"
    Invoke-ConferenceRequest GET $path $l $null 404
    Invoke-ConferenceRequest POST $invite $g $null 404
    $null = Invoke-ConferenceRequest POST "$path/submit" $s
    Invoke-ConferenceRequest POST "$path/submit" $s $null 409
    Invoke-ConferenceRequest POST $invite $g $null 204
    Invoke-ConferenceRequest GET $path $g $null 404
    Invoke-ConferenceRequest POST "$path/review" $s $null 403
    $null = Invoke-ConferenceRequest POST "$path/review" $m
    Invoke-ConferenceRequest POST "$path/decision?accept=false" $m @{} 400
    $null = Invoke-ConferenceRequest POST "$path/decision?accept=false" $m @{comment='Fix title'}
    $draft.title = 'Revised'
    $null = Invoke-ConferenceRequest PUT $path $s $draft
    $null = Invoke-ConferenceRequest POST "$path/submit" $s
    $null = Invoke-ConferenceRequest POST "$path/review" $m
    $null = Invoke-ConferenceRequest POST "$path/decision?accept=true" $m @{}
    $result = Invoke-ConferenceRequest GET $path $s
    if (!$result.certificate -or $result.decisions.Count -ne 2 -or $result.status -ne 'Accepted') { throw 'Review history lost' }
    $paper = Invoke-ConferenceRequest GET $path $g
    if ($paper.title -ne 'Revised' -or $paper.decisions -or $paper.invitations -or $paper.certificate) { throw 'Guest access' }
    if (@(Invoke-ConferenceRequest GET applications $g).Count -ne 1) { throw 'Guest list' }
    Invoke-ConferenceRequest PUT $path $g $draft 403
    Invoke-ConferenceRequest DELETE $path $s $null 409
    'PASS: registration, authorization, CRUD, invitations, moderation, corrections, certificate'
}
finally {
    if (!$server.HasExited) { $server.Kill(); $server.WaitForExit() }
    $server.Dispose()
    foreach ($file in 'test.db','test.db-shm','test.db-wal') {
        $testFile = Join-Path $dir.FullName $file
        if (Test-Path -LiteralPath $testFile) { Remove-Item -LiteralPath $testFile }
    }
    [IO.Directory]::Delete($dir.FullName)
}
