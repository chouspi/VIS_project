using System.IO;

namespace ServisniEvidence.Connections
{
    public static class EnvFile
    {
        public static Dictionary<string, string> Read()
        {
            string path = Path.Combine(AppContext.BaseDirectory, ".env");
            Dictionary<string, string> values = new Dictionary<string, string>();

            foreach (string line in File.ReadLines(path))
            {
                string text = line.Trim();
                if (text.Length == 0 || text.StartsWith('#'))
                {
                    continue;
                }

                int separatorIndex = text.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                string key = text.Substring(0, separatorIndex).Trim();
                string value = text.Substring(separatorIndex + 1).Trim();
                value = value.Trim('"', '\'');
                values[key] = value;
            }

            return values;
        }
    }
}
