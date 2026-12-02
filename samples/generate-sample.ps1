param(
    [int]$Count = 10000,
    [string]$Out = "$PSScriptRoot\sample-$Count.csv"
)

# 9 haneli tabandan algoritmaya uygun 11 haneli T.C. kimlik no üretir
function New-NationalId([int]$n) {
    $base = (100000000 + $n).ToString()
    $d = $base.ToCharArray() | ForEach-Object { [int]$_ - 48 }
    $odd  = $d[0] + $d[2] + $d[4] + $d[6] + $d[8]
    $even = $d[1] + $d[3] + $d[5] + $d[7]
    $d10 = ((($odd * 7) - $even) % 10 + 10) % 10
    $d11 = (($d | Measure-Object -Sum).Sum + $d10) % 10
    return "$base$d10$d11"
}

$firstNames = "Ali", "Ayşe", "Mehmet", "Fatma", "Mustafa", "Zeynep", "Ahmet", "Elif", "Can", "Deniz"
$lastNames  = "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Arslan", "Koç", "Aydın", "Öztürk", "Polat"
$birthBase   = [datetime]"1960-01-01"
$createdBase = [datetime]"2020-01-01"
$firstId = New-NationalId 1

$writer = New-Object System.IO.StreamWriter($Out, $false, (New-Object System.Text.UTF8Encoding($false)))
$writer.WriteLine("Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date")

for ($i = 1; $i -le $Count; $i++) {
    $nid   = New-NationalId $i
    $email = "user$i@example.com"

    if ($i % 97 -eq 0)                  { $email = "user$i.example.com" }   # hatalı e-posta
    elseif ($i % 131 -eq 0)             { $nid = "123" }                    # hatalı T.C.
    elseif ($i % 113 -eq 0 -and $i -gt 113) { $nid = $firstId }             # mükerrer (1. satırın kimliği)

    $fn    = $firstNames[$i % $firstNames.Count]
    $ln = $lastNames[[int][math]::Floor($i / 10) % $lastNames.Count]
    $phone = "5{0:D9}" -f $i
    $birth = $birthBase.AddDays($i % 20000).ToString("yyyy-MM-dd")
    $created = $createdBase.AddDays($i % 1500).ToString("yyyy-MM-dd")

    $writer.WriteLine("C$i,$fn,$ln,$nid,$email,$phone,$birth,$created")
}

$writer.Close()
Write-Host "Oluşturuldu: $Out ($Count satır)"