using System.Text;

namespace SimpleDB;

internal static class Program
{
    private static void Main()
    {
        string peopleFile = "people.csv";
        string sortedFile = "people_sorted.csv";
        File.Delete(peopleFile);
        File.Delete(sortedFile);

        try
        {
            Person[] people =
            [
                new(3, "Barbera", "Walters", "148 Hulbert Fields", "Dalewood", "VA", "US", "34331", "(833) 341-1243"),
                new(1, "Bob", "Barker", "123 Windy Hill Rd", "Salt Lake", "NV", "US", "21343", "(212) 432-8333"),
                new(2, "Sam", "Smith", "42 Albemarle Way", "Washington", "DC", "US", "23912", "(433) 933-9343")
            ];

            foreach (Person p in people)
            {
                FileUtil.InsertById(peopleFile, p.Id.ToString(), PersonHelper.Format(p), allowDuplicate: false, headerLine: PersonHelper.HeaderLine);
            }

            bool duplicateInserted = FileUtil.InsertById(
                peopleFile,
                "1",
                PersonHelper.Format(new Person(1, "Dup", "User", "", "", "", "", "", "")),
                allowDuplicate: false,
                headerLine: PersonHelper.HeaderLine);

            Console.WriteLine($"Row count: {FileUtil.GetCount(peopleFile)} (duplicate rejected: {!duplicateInserted})");

            FileUtil.UpdateById(peopleFile, "2", [4], ["New York"]);
            Console.WriteLine($"Updated row 2: {FileUtil.FindLineById(peopleFile, "2")}");

            string header = PersonHelper.HeaderLine;
            SortUtil.MergeSortAuto(peopleFile, sortedFile, header);
            Console.WriteLine("Sorted by ID:");
            using var reader = new StreamReader(sortedFile, Encoding.UTF8);
            string? skippedHeader = reader.ReadLine();
            Console.WriteLine($"Skipped line 1: [{skippedHeader}]");
            while (reader.ReadLine() is { } line)
            {
                Person parsed = PersonHelper.Parse(line);
                Console.WriteLine($"  {parsed.Id}: {parsed.FirstName} {parsed.LastName} ({parsed.City})");
            }

            FileUtil.DeleteById(peopleFile, "3");
            Console.WriteLine($"Count after deleting ID 3: {FileUtil.GetCount(peopleFile)}");
        }
        finally
        {
            File.Delete(peopleFile);
            File.Delete(sortedFile);
        }
    }
}