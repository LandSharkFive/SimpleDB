namespace SimpleDB;

public static class PersonHelper
{
    public const string HeaderLine = "Id|FirstName|LastName|Address|City|State|Country|PostalCode|Phone";

    public static Person Parse(string input)
    {
        string[] f = input.Split('|');
        if (f.Length != 9)
        {
            throw new FormatException($"Expected 9 fields, got {f.Length}.");
        }

        return new Person
        {
            Id = int.Parse(f[0].Trim()),
            FirstName = f[1].Trim(),
            LastName = f[2].Trim(),
            Address = f[3].Trim(),
            City = f[4].Trim(),
            State = f[5].Trim(),
            Country = f[6].Trim(),
            PostalCode = f[7].Trim(),
            Phone = f[8].Trim()
        };
    }

    public static string Format(Person p) =>
        $"{p.Id}|{p.FirstName}|{p.LastName}|{p.Address}|{p.City}|{p.State}|{p.Country}|{p.PostalCode}|{p.Phone}";
}