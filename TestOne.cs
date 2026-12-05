using SimpleDB;

namespace UnitTestOne
{
    [TestClass]
    public sealed class TestOne
    {

        [TestMethod]
        public void InsertById_RejectsDuplicateUnlessAllowed()
        {
            string path = "items.csv";
            File.Delete(path);

            bool first = FileUtil.InsertById(path, "10", "10|Alpha", allowDuplicate: false, headerLine: PersonHelper.HeaderLine);
            bool duplicate = FileUtil.InsertById(path, "10", "10|Beta", allowDuplicate: false, headerLine: PersonHelper.HeaderLine);
            bool allowedDuplicate = FileUtil.InsertById(path, "10", "10|Gamma", allowDuplicate: true, headerLine: PersonHelper.HeaderLine);

            Assert.IsTrue(first);
            Assert.IsFalse(duplicate);
            Assert.IsTrue(allowedDuplicate);
            Assert.AreEqual(2, FileUtil.GetCount(path));
        }

        [TestMethod]
        public void MergeSortAuto_SortsNumericIdsNumerically_NotAsStrings()
        {
            string input = "unsorted.csv";
            string output = "sorted.csv";
            File.Delete(input);
            File.Delete(output);

            File.WriteAllLines(input, ["Id|Name", "100|Hundred", "2|Two", "20|Twenty", "1|One"]);

            string header = "Id|Name";
            SortUtil.MergeSortAuto(input, output, header, chunkRows: 2);

            string[] lines = File.ReadAllLines(output);
            CollectionAssert.AreEqual(
                new[] { "Id|Name", "1|One", "2|Two", "20|Twenty", "100|Hundred" },
                lines);
        }

        [TestMethod]
        public void PersonHelper_ParseAndFormat_RoundTripsFields()
        {
            string raw = "1|Bob|Barker|123 Windy Hill Rd|Salt Lake|NV|US|21343|(212) 432-8333";

            Person person = PersonHelper.Parse(raw);
            string formatted = PersonHelper.Format(person);

            Assert.AreEqual(1, person.Id);
            Assert.AreEqual("Barker", person.LastName);
            Assert.AreEqual(raw, formatted);
        }


        [TestMethod]
        public void UpdateById_And_DeleteById_ModifyRowsAsExpected()
        {
            string file = "crud.csv";
            File.Delete(file);

            FileUtil.AppendLine(file, "Id|Name|Status");
            FileUtil.AppendLine(file, "1|Alice|Active");
            FileUtil.AppendLine(file, "2|Bob|Active");

            FileUtil.UpdateById(file, "2", [2], ["Paused"]);
            Assert.AreEqual("2|Bob|Paused", FileUtil.FindLineById(file, "2"));

            FileUtil.DeleteById(file, "1");
            Assert.IsFalse(FileUtil.FindById(file, "1"));
            Assert.AreEqual(1, FileUtil.GetCount(file));
        }

        [TestMethod]
        public void MissingInputFile_DoesNotThrow()
        {
            string missingIn = "does_not_exist.csv";
            string outFile = "missing_out.csv";
            File.Delete(missingIn);
            File.Delete(outFile);

            Assert.AreEqual(0, FileUtil.GetCount(missingIn));
            Assert.IsFalse(FileUtil.FindById(missingIn, "1"));
            string header = "Id|Name";
            SortUtil.MergeSortAuto(missingIn, outFile, header);
            Assert.IsFalse(File.Exists(outFile));
        }
    }
}
