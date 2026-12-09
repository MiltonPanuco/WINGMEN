# Voz de la cita con las voces de Windows (sin internet y gratis). El juego lo arranca escondido.
# Entrada:  DI <id>|<velocidad -10..10>|<voz>|<texto en base64 UTF-8>   ·   SALIR
# Salida:   VOZ <nombre>|<idioma>|<genero>  (al arrancar, una por cada voz)  ·  LISTAS
#           LISTO <id>|<ruta del wav>   ·   ERROR <motivo>
param([string]$carpeta = "$env:TEMP\wingmen_habla")
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
try { Add-Type -AssemblyName System.Speech } catch { "ERROR no hay System.Speech"; exit }
New-Item -ItemType Directory -Force -Path $carpeta | Out-Null
Get-ChildItem $carpeta -Filter *.wav -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue

$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
foreach ($v in $s.GetInstalledVoices()) {
    if ($v.Enabled) { "VOZ " + $v.VoiceInfo.Name + "|" + $v.VoiceInfo.Culture.Name + "|" + $v.VoiceInfo.Gender }
}
"LISTAS"
$formato = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
$n = 0
while ($true) {
    $linea = [Console]::In.ReadLine()
    if ($linea -eq $null -or $linea -eq "SALIR") { break }
    if (-not $linea.StartsWith("DI ")) { continue }
    try {
        $p = $linea.Substring(3).Split('|')
        $id = $p[0]
        $texto = [System.Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p[3]))
        $s.SelectVoice($p[2])
        $s.Rate = [int]$p[1]
        $ruta = Join-Path $carpeta ("v" + $id + ".wav")
        $s.SetOutputToWaveFile($ruta, $formato)
        $s.Speak($texto)
        $s.SetOutputToNull()
        "LISTO " + $id + "|" + $ruta
        # Se borran los viejos para no llenar el disco
        $n++
        if ($n % 30 -eq 0) { Get-ChildItem $carpeta -Filter *.wav | Sort-Object LastWriteTime | Select-Object -SkipLast 10 | Remove-Item -Force -ErrorAction SilentlyContinue }
    } catch { "ERROR " + $id + "|" + $_.Exception.Message }
}
$s.Dispose()
