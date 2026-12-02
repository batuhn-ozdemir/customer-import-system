using System.Text;

var count = args.Length > 0 ? int.Parse(args[0]) : 10000;
var path = args.Length > 1 ? args[1] : $"sample-{count}.csv";

string[] firstNames = { "Ali", "Ayşe", "Mehmet", "Fatma", "Mustafa", "Zeynep", "Ahmet", "Elif", "Can", "Deniz" };
string[] lastNames = { "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Arslan", "Koç", "Aydın", "Öztürk", "Polat" };
var birthBase = new DateTime(1960, 1, 1);
var createdBase = new DateTime(2020, 1, 1);
var firstId = NationalId(1);

using var w = new StreamWriter(path, false, new UTF8Encoding(false), 1 << 16);
w.WriteLine("Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date");

for (var i = 1; i <= count; i++)
{
    var nid = NationalId(i);
    var email = $"user{i}@example.com";

    if (i % 97 == 0) email = $"user{i}.example.com";        // hatalı e-posta
    else if (i % 131 == 0) nid = "123";                     // hatalı T.C.
    else if (i % 113 == 0 && i > 113) nid = firstId;        // mükerrer

    var fn = firstNames[i % 10];
    var ln = lastNames[(i / 10) % 10];
    var phone = "5" + i.ToString("D9");
    var birth = birthBase.AddDays(i % 20000).ToString("yyyy-MM-dd");
    var created = createdBase.AddDays(i % 1500).ToString("yyyy-MM-dd");

    w.WriteLine($"C{i},{fn},{ln},{nid},{email},{phone},{birth},{created}");
}

Console.WriteLine($"Oluşturuldu: {path} ({count} satır)");

static string NationalId(int n)
{
    var b = (100000000 + n).ToString();
    var d = b.Select(c => c - '0').ToArray();
    var odd = d[0] + d[2] + d[4] + d[6] + d[8];
    var even = d[1] + d[3] + d[5] + d[7];
    var d10 = (((odd * 7) - even) % 10 + 10) % 10;
    var d11 = (d.Sum() + d10) % 10;
    return b + d10 + d11;
}