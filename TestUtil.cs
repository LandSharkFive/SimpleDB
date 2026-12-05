using System.Text;

namespace SimpleDB
{
    public class TestUtil
    {
        private static Random random = new Random();

        public static int GetRandomInt(int a)
        {
            return random.Next(a);
        }

        public static string GetRandomString(int minLength, int maxLength)
        {
            int length = random.Next(minLength, maxLength + 1);
            return GetRandomString(length);
        }

        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

        public static string GetRandomString(int length)
        {
            string chars = Alphabet;

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < length; i++)
            {
                sb.Append(chars[random.Next(chars.Length)]);
            }
            return sb.ToString();
        }


        /// <summary>
        /// Writes a file containing an optional header line followed by length />
        /// randomly generated rows with column columns.
        /// </summary>
        public static void GetRandomFile(string outFile, int column, int length, string headerLine = "")
        {
            using StreamWriter writer = new StreamWriter(outFile);
            writer.WriteLine(headerLine);
            for (int i = 0; i < length; i++)
            {
                writer.WriteLine(GetRandomLine(column));
            }
        }

        /// <summary>
        /// Writes a file containing an optional header line followed by length />
        /// randomly generated integer rows with column columns.
        /// </summary>
        public static void GetRandomFileInt(string outFile, int column, int length, string headerLine = "")
        {
            using StreamWriter writer = new StreamWriter(outFile);
            writer.WriteLine(headerLine);
            for (int i = 0; i < length; i++)
            {
                writer.WriteLine(GetRandomLineInt(column));
            }
        }


        /// <summary>
        /// Builds a pipe-delimited string containing random string values.
        /// </summary>
        public static string GetRandomLine(int column)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < column - 1; i++)
            {
                sb.Append(GetRandomString(4, 8));
                sb.Append('|');
            }
            sb.Append(GetRandomString(1, 10));
            return sb.ToString();
        }

        /// <summary>
        /// Builds a pipe-delimited string containing random integers.
        /// </summary>
        public static string GetRandomLineInt(int column)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < column - 1; i++)
            {
                sb.Append(GetRandomInt(10000));
                sb.Append('|');
            }
            sb.Append(GetRandomInt(10000));
            return sb.ToString();
        }


        /// <summary>
        /// Writes a file containing headerLine followed by pipe-delimited 3-column rows 
        /// sampled from random strings.
        /// </summary>
        public static void GetDistinctFile(string outFile, int length, string headerLine)
        {
            List<string> list = new List<string>();
            for (int i = 0; i < length; i++)
            {
                list.Add(GetRandomString(1, 2));
            }

            using StreamWriter writer = new StreamWriter(outFile);
            writer.WriteLine(headerLine);
            for (int i = 0; i < length; i++)
            {
                string a = list[GetRandomInt(10)];
                string b = list[GetRandomInt(20)];
                string c = list[GetRandomInt(30)];
                string value = string.Format("{0}|{1}|{2}", a, b, c);
                writer.WriteLine(value);
            }
        }


        /// <summary>
        /// Writes a file with a blank first line followed by pipe-delimited
        /// 3-column rows of random integers.
        public static void GetDistinctFileInt(string outFile, int length, string headerLine)
        {
            using StreamWriter writer = new StreamWriter(outFile);
            writer.WriteLine(headerLine);
            for (int i = 0; i < length; i++)
            {
                int a = random.Next(15);
                int b = random.Next(19);
                int c = random.Next(27);
                string value = string.Format("{0}|{1}|{2}", a, b, c);
                writer.WriteLine(value);
            }
        }


    }
}
