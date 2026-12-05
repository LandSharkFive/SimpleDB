using SimpleDB;
using System.Text;

namespace UnitTestOne;

[TestClass]
public sealed class TestTwo
{
    [TestMethod]
    public void WriteSamplePeople_WritesFiveFormattedPersonRows()
    {
        string path = "sample_people.csv";
        File.Delete(path);

        try
        {
            Person[] people =
            [
                new(1, "Bob", "Barker", "123 Windy Hill Rd", "Salt Lake", "NV", "US", "21343", "(212) 432-8333"),
                new(2, "Sam", "Smith", "42 Albemarle Way", "Washington", "DC", "US", "23912", "(433) 933-9343"),
                new(3, "Barbera", "Walters", "148 Hulbert Fields", "Dalewood", "VA", "US", "34331", "(833) 341-1243"),
                new(4, "Homer", "Simpson", "5301 Simpson Way", "Las Vegas", "NV", "US", "39393", "(813) 421-4201"),
                new(5, "Sam", "Donaldson", "1103 Shady lane", "Binford", "VT", "US", "31313", "(401) 201-2402")
            ];

            using (var writer = new StreamWriter(path, append: true, Encoding.UTF8))
            {
                writer.WriteLine(PersonHelper.HeaderLine);
                foreach (Person person in people)
                {
                    writer.WriteLine(PersonHelper.Format(person));
                }
            }

            string[] lines = File.ReadAllLines(path);
            Assert.IsTrue(File.Exists(path));
            Assert.AreEqual(6, lines.Length);
            Assert.AreEqual(1, PersonHelper.Parse(lines[1]).Id);
            Assert.AreEqual("Donaldson", PersonHelper.Parse(lines[5]).LastName);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void SortById_RandomStringRows_PreservesRowCountAndSortsById()
    {
        string input = "rand_str_in.csv";
        string output = "rand_str_out.csv";
        File.Delete(input);
        File.Delete(output);

        try
        {
            string header = "Id|a|b|c";
            TestUtil.GetRandomFile(input, column: 4, length: 100, header);
            int inputLines = FileUtil.GetCount(input);

            FileUtil.SortById(input, output, header);

            Assert.AreEqual(100, inputLines);
            Assert.IsTrue(File.Exists(output));

            string[] outLines = File.ReadAllLines(output);
            string[] sortedIds = File.ReadAllLines(output)
              .Skip(1)
              .Select(FileUtil.GetId)
              .ToArray();
            string[] expectedIds = sortedIds.OrderBy(static id => id, StringComparer.Ordinal).ToArray();

            CollectionAssert.AreEqual(expectedIds, sortedIds);
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

    [TestMethod]
    public void SortById_RandomIntRows_SortsNumericallyByLeadingId()
    {
        string input = "rand_int_in.csv";
        string output = "rand_int_out.csv";
        File.Delete(input);
        File.Delete(output);

        try
        {
            string header = "Id|a|b|c";
            TestUtil.GetRandomFileInt(input, column: 4, length: 100, header);
            FileUtil.SortById(input, output, header);

            Assert.IsTrue(File.Exists(output));
            int[] actualIds = File.ReadAllLines(output)
                .Skip(1)
                .Select(line => int.Parse(FileUtil.GetId(line).Trim()))
                .ToArray();
            int[] expectedIds = actualIds.OrderBy(static id => id).ToArray();

            Assert.IsTrue(actualIds.Length > 0);
            CollectionAssert.AreEqual(expectedIds, actualIds);
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

    [TestMethod]
    public void DistinctByColumnInt_ColumnTwo_WritesSortedDistinctIntegers()
    {
        string input = "distinct_int_in.csv";
        string output = "distinct_int_out.csv";
        File.Delete(input);
        File.Delete(output);

        try
        {
            string header = "Id|a|b";
            TestUtil.GetDistinctFileInt(input, length: 200, header);

            FileUtil.DistinctByColumnInt(input, output, column: 2);

            Assert.IsTrue(File.Exists(output));
            int[] values = File.ReadAllLines(output).Select(int.Parse).ToArray();
            int[] expected = values.Distinct().OrderBy(static n => n).ToArray();

            Assert.IsTrue(values.Length > 0);
            CollectionAssert.AreEqual(expected, values);
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

    [TestMethod]
    public void MergeSortAuto_DistinctStringFile_ProducesSortedOutput()
    {
        string input = "merge_in.csv";
        string output = "merge_out.csv";
        File.Delete(input);
        File.Delete(output);

        try
        {
            string header = "Id|a|b";
            TestUtil.GetDistinctFile(input, length: 200, header);
            SortUtil.MergeSortAuto(input, output, header);

            Assert.IsTrue(File.Exists(output));
            Assert.AreEqual(FileUtil.GetCount(input), FileUtil.GetCount(output));

            string[] actualIds = File.ReadAllLines(output).Select(FileUtil.GetId).Skip(1).ToArray();
            string[] expectedIds = actualIds.OrderBy(static id => id, StringComparer.Ordinal).ToArray();

            CollectionAssert.AreEqual(expectedIds, actualIds);
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

    [TestMethod]
    public void ReplaceById_UpdatesExistingAndAppendsMissing()
    {
        string path = "replace_test.csv";
        File.Delete(path);

        try
        {
            FileUtil.InsertById(path, "1", "1|Alpha|One", headerLine: "Id|Name|Code");
            FileUtil.ReplaceById(path, "1", "1|AlphaUpdated|Two");
            FileUtil.ReplaceById(path, "2", "2|Beta|Three");

            Assert.AreEqual("1|AlphaUpdated|Two", FileUtil.FindLineById(path, "1"));
            Assert.AreEqual("2|Beta|Three", FileUtil.FindLineById(path, "2"));
            Assert.AreEqual(2, FileUtil.GetCount(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void ColumnQueriesAndProjection_WorkAsExpected()
    {
        string path = "query_test.csv";
        string selectedPath = "selected_test.csv";
        string projectedPath = "projected_test.csv";
        File.Delete(path);
        File.Delete(selectedPath);
        File.Delete(projectedPath);

        try
        {
            FileUtil.AppendLine(path, "Id|Name|Score");
            FileUtil.AppendLine(path, "1|Alice|15");
            FileUtil.AppendLine(path, "2|Bob|42");
            FileUtil.AppendLine(path, "3|Alice|9");

            Assert.AreEqual("Bob", FileUtil.GetColumn("2|Bob|42", 1));
            Assert.IsTrue(FileUtil.SearchByColumn(path, "Alice", 1));
            Assert.AreEqual(42, FileUtil.GetMaxInt(path, 2));

            FileUtil.SelectById(path, selectedPath, "1");
            CollectionAssert.AreEqual(new[] { "1|Alice|15" }, File.ReadAllLines(selectedPath));

            FileUtil.SelectByColumn(path, selectedPath, "Alice", 1);
            string[] selectedLines = File.ReadAllLines(selectedPath);
            Assert.AreEqual(2, selectedLines.Length);
            CollectionAssert.AreEqual(new[] { "1|Alice|15", "3|Alice|9" }, selectedLines);

            FileUtil.ExtractColumns(path, projectedPath, [0, 2]);
            CollectionAssert.AreEqual(new[] { "1|15", "2|42", "3|9" }, File.ReadAllLines(projectedPath));
        }
        finally
        {
            File.Delete(path);
            File.Delete(selectedPath);
            File.Delete(projectedPath);
        }
    }


    [TestMethod]
    public void DistinctByColumn_WritesSortedDistinctStrings()
    {
        string input = "distinct_str_in.csv";
        string output = "distinct_str_out.csv";
        File.Delete(input);
        File.Delete(output);

        try
        {
            File.WriteAllLines(input, ["Id|Tag", "1|Zeta", "2|Alpha", "3|Zeta", "4|Beta"]);

            FileUtil.DistinctByColumn(input, output, column: 1);

            CollectionAssert.AreEqual(new[] { "Alpha", "Beta", "Zeta" }, File.ReadAllLines(output));
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

    [TestMethod]
    public void MergeChunks_MergesMultipleChunks_InSortedOrder()
    {
        string input = "multi_chunk_in.csv";
        string output = "multi_chunk_out.csv";
        File.Delete(input);
        File.Delete(output);

        try
        {
            File.WriteAllLines(input,
            [
                "Id|Name",
                "50|Fifty",
                "10|Ten",
                "30|Thirty",
                "20|Twenty",
                "40|Forty",
                "5|Five"
            ]);

            SortUtil.MergeSortAuto(input, output, headerLine: "Id|Name", chunkRows: 2);

            string[] lines = File.ReadAllLines(output);
            CollectionAssert.AreEqual(
                new[] { "Id|Name", "5|Five", "10|Ten", "20|Twenty", "30|Thirty", "40|Forty", "50|Fifty" },
                lines);
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

}